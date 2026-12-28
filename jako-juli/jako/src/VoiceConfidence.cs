using System;
using System.Collections.Generic;

namespace Tunek
{
    // Session-local prediction of the error of a retrieved image. The
    // predictor never sees either speaker vector, the audio or the face.
    internal sealed class VoiceConfidence
    {
        internal struct Sample {
            internal double At,X,Centre,Flat,Forecast,Offset,Slope;
            internal TrialError Outcome;
            internal CueMatch Match;
            internal double IntervalError,IntervalStart,IntervalBoundary;
            internal bool InInterval,HighError,UseInterval;
        }
        struct Skill {
            double sum,squares;
            int count;
            internal void Add(double gain){
                count++;sum+=gain;squares+=gain*gain;
            }
            internal bool Useful {
                get{return count>=3&&sum>.01*count&&sum>1.5*Math.Sqrt(squares);}
            }
        }
        const int Capacity=24;
        readonly List<Sample> recent=new List<Sample>(Capacity);
        // Older comparisons can fill gaps in duration coverage. They never
        // vote for a model, score its recent gains or extend the time limit.
        readonly List<Sample> earlier=new List<Sample>(Capacity);
        internal int EarlierCount {get{return earlier.Count;}}
        internal int Count {get{return recent.Count;}}
        internal void Clear(){recent.Clear();earlier.Clear();}
        internal void Expire(double now){
            if(Count>0&&now<recent[Count-1].At)Clear();
            while(earlier.Count>0&&now-earlier[0].At>1800)earlier.RemoveAt(0);
            while(Count>0&&now-recent[0].At>1800)recent.RemoveAt(0);
        }
        // The extractor's frame count is evidence available at recall.
        // Compress its range continuously around the existing quality scale.
        internal Sample Predict(int frames,double at){
            var sample=new Sample{X=(frames-180.0)/(frames+180.0),At=at};
            if(Count<6)return sample;
            // Forget by independent comparisons, never by camera ticks.
            // Weighted online covariance gives a half-life of about six cues.
            double x=0,y=0,lo=1,hi=-1,mass=0,w=1,xx=0,xy=0;
            for(int i=Count-1;i>=0;i--,w*=.89){
                var s=recent[i];
                mass+=w;
                double dx=s.X-x;
                x+=w*dx/mass;y+=w*(s.Outcome.Mean-y)/mass;
                xx+=w*dx*(s.X-x);xy+=w*dx*(s.Outcome.Mean-y);
                lo=Math.Min(lo,s.X);hi=Math.Max(hi,s.X);
            }
            if(xx<.008*mass)return sample;
            sample.Centre=x;
            sample.Slope=xy/(xx+.06);
            sample.Offset=Math.Max(lo,Math.Min(hi,sample.X))-x;
            sample.Flat=y;
            sample.Forecast=Life.Unit(y+sample.Offset*sample.Slope);
            return sample;
        }
        // Called before the outcome is recorded. Replaying a cue can revise
        // its single scalar outcome but cannot add a row or change its length.
        internal void Reserve(TrialError trial,Sample sample){
            if(trial==null||trial.Recorded||!(sample.At>=0)||double.IsInfinity(sample.At))return;
            sample.Outcome=trial;
            if(Count==Capacity){
                if(earlier.Count==Capacity)earlier.RemoveAt(0);
                earlier.Add(recent[0]);recent.RemoveAt(0);
            }
            recent.Add(sample);
        }
        internal Sample Predict(int frames,double at,double cosine,double prior){
            var sample=Predict(frames,at);
            var reference=LengthEstimate(sample,prior,true);
            var match=CueMatch.Predict(recent,sample.X,cosine,reference,earlier);
            if(match.Compared){
                // Scores refer to forecasts frozen before each review.
                // A benefit only on high-error or only on low-error cues
                // cannot displace the existing estimate.
                var high=new Skill();var low=new Skill();
                var nearHigh=new Skill();var nearLow=new Skill();
                double matchedGain=0,bestGain=0;
                bool higher=match.Conditional>match.WithoutMatch;
                double recentGain=0,localHigh=0,localLow=0,localRecent=0;
                foreach(var s in recent){
                    if(!s.Match.Compared||s.Match.Since<match.Since)continue;
                    double gain=s.Match.Advantage(s.Outcome.Mean);
                    recentGain=.7*recentGain+gain;
                    bool greater=s.Match.Conditional>s.Match.WithoutMatch;
                    if(greater)high.Add(gain);else low.Add(gain);
                    if(Math.Abs(s.X-sample.X)<CueMatch.Window){
                        localRecent=.7*localRecent+gain;
                        // Good forecasts at two other acoustic distances
                        // cannot validate a third. Score the same side of
                        // the contrast within the query's own neighbourhood.
                        if(greater==higher&&Math.Abs(s.Match.Distance-match.Distance)<=CueMatch.Nearby){
                            matchedGain=.7*matchedGain+gain;
                            bestGain=Math.Max(.7*bestGain,gain);
                        }
                        if(greater){localHigh+=gain;nearHigh.Add(gain);}
                        else {localLow+=gain;nearLow.Add(gain);}
                    }
                }
                // Local comparisons can establish both directions on their
                // own even when a different duration has become unreliable.
                // Discount both terms on the same independent cues. The
                // local benefit must survive losing its best observation.
                match.Supported=matchedGain>bestGain&&localHigh>0&&localLow>0&&
                    (recentGain>0&&high.Useful&&low.Useful||localRecent>0&&nearHigh.Useful&&nearLow.Useful);
            }
            sample.Match=match;
            if(match.Measured)PredictInterval(ref sample);
            return sample;
        }

        // A length-only prediction must improve on the previous estimate
        // on later independent trials at both high and low error levels.
        void PredictInterval(ref Sample sample){
            bool stable;
            sample.IntervalStart=CueMatch.IntervalHorizon(recent,sample.X,sample.Match.Since);
            double since=Math.Max(sample.IntervalStart,sample.Match.Since);
            if(!CueMatch.TryInterval(recent,earlier,sample.X,since,
                out sample.IntervalError,out sample.HighError,out stable,out sample.IntervalBoundary))return;
            sample.InInterval=true;
            if(!stable||sample.Match.Supported)return;
            var high=new Skill();var low=new Skill();
            double recentGain=0;
            foreach(var s in recent){
                // Forecasts fitted across an earlier break cannot certify
                // the new relationship, even if they recently scored well.
                if(!s.InInterval||s.IntervalStart<sample.IntervalStart||
                    s.Match.Since<sample.Match.Since||Math.Abs(s.X-sample.X)>=CueMatch.Window)continue;
                double before=s.Match.Reference-s.Outcome.Mean,after=s.IntervalError-s.Outcome.Mean;
                double gain=before*before-after*after;
                recentGain=.7*recentGain+gain;
                if(s.HighError)high.Add(gain);else low.Add(gain);
            }
            sample.UseInterval=recentGain>0&&high.Useful&&low.Useful;
        }
        internal double Estimate(Sample prediction,double prior){
            var match=prediction.Match;
            if(!match.Measured)return LengthEstimate(prediction,prior,false);
            if(match.Supported)return match.Reference+match.Weight*(match.Conditional-match.Reference);
            return prediction.UseInterval?match.Reference+.9*(prediction.IntervalError-match.Reference):match.Reference;
        }
        double LengthEstimate(Sample prediction,double prior,bool checkDistance){
            if(prediction.Slope==0)return prior;
            // Both sides must have beaten a length-blind estimate on later
            // cues. Evidence for the opposite relationship cannot qualify.
            var left=new Skill();var right=new Skill();
            var support=new CueMatch.LengthSupport();
            double recentGain=0;
            foreach(var s in recent){
                if(s.Slope*prediction.Slope<=0||Math.Abs(s.Offset)<.06)continue;
                double flat=s.Flat-s.Outcome.Mean,delta=s.Forecast-s.Outcome.Mean;
                double gain=flat*flat-delta*delta;
                recentGain=.7*recentGain+gain;
                if(s.Offset<0)left.Add(gain);else right.Add(gain);
                if(checkDistance)support.Include(s,gain,prediction.Centre);
            }
            if(recentGain<=0||!left.Useful||!right.Useful)return prior;
            // A successful length forecast is not necessarily evidence
            // for transfer when the acoustic distance changes. Keep the
            // unadjusted reference for both sides until they separate.
            if(checkDistance&&!support.Independent)return prior;
            return prior+.9*(prediction.Forecast-prior);
        }
    }
}
