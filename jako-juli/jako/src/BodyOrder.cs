using System;
using System.Collections.Generic;

namespace Tunek
{
    // Session-local comparisons for the observation panel. Score each
    // competing pair on the same later outcomes. No access to actions.
    internal sealed class BodyOrder
    {
        const int Pairs=BodyCoupling.Pairs;
        struct Row {
            internal double Same,Opposite,Total;
            internal void Add(int sign,double amount=1){
                double keep=1-(1-BodyDirections.Keep)*amount;
                Same=keep*Same+(sign>0?amount:0);
                Opposite=keep*Opposite+(sign<0?amount:0);
                Total=keep*Total+amount;
            }
            internal BodyDirections.Distribution Estimate(){
                return new BodyDirections.Distribution(Same,Opposite,Total);
            }
            internal BodyDirections.Distribution AtMass(double mass){
                return new BodyDirections.Distribution(mass*(Same/Total),mass*(Opposite/Total),mass);
            }
        }

        // The same cue may always follow a short pause. Learn what the
        // pause alone predicts, measured from the previous completed
        // observation to this onset. No cue or future duration enters here.
        sealed class Intervals {
            // Until this interval follows two different signs, the pooled
            // and conditional rows coincide. Split before the first update
            // with a different predecessor. No episode log is needed.
            internal struct Bin {
                Row pooled;
                int first;
                Row[] separate;
                internal Row Read(int? previous){
                    if(!previous.HasValue)return pooled;
                    if(separate!=null)return separate[previous.Value+1];
                    return first==previous.Value?pooled:new Row();
                }
                internal void Add(int previous,int sign,double amount){
                    if(pooled.Total==0)first=previous;
                    if(previous!=first&&separate==null){
                        separate=new Row[3];
                        separate[first+1]=pooled;
                    }
                    if(separate!=null)separate[previous+1].Add(sign,amount);
                    pooled.Add(sign,amount);
                }
            }
            readonly Dictionary<double,Bin[]> repeated=new Dictionary<double,Bin[]>();
            readonly Dictionary<int,Bin[]> nearby=new Dictionary<int,Bin[]>();
            internal struct Neighbours {
                internal Bin[] Exact,Lower,Upper;
                internal double Fraction;
                internal Row Read(int pair,int? previous=null){
                    if(Exact!=null)return Exact[pair].Read(previous);
                    Row a=Lower==null?new Row():Lower[pair].Read(previous);
                    Row b=Upper==null?new Row():Upper[pair].Read(previous);
                    return new Row{
                        Same=(1-Fraction)*a.Same+Fraction*b.Same,
                        Opposite=(1-Fraction)*a.Opposite+Fraction*b.Opposite,
                        Total=(1-Fraction)*a.Total+Fraction*b.Total};
                }
                internal void Record(int pair,int previous,int sign){
                    Exact[pair].Add(previous,sign,1);
                    Lower[pair].Add(previous,sign,1-Fraction);
                    if(Fraction>0)Upper[pair].Add(previous,sign,Fraction);
                }
            }
            static Bin[] Cell<T>(Dictionary<T,Bin[]> cells,T index,bool create){
                Bin[] values;
                if(!cells.TryGetValue(index,out values)&&create)cells.Add(index,values=new Bin[Pairs]);
                return values;
            }
            internal Neighbours At(double seconds,bool create){
                // A fixed schedule can distinguish two close durations
                // that share a broad cell. Prefer repeats at millisecond
                // precision. Interpolate only for a novel duration.
                double location=8*Math.Log(seconds,2);
                int i=(int)Math.Floor(location);
                double f=location-i;
                var match=Cell(repeated,Math.Round(seconds,3),create);
                if(!create&&match!=null)return new Neighbours{Exact=match};
                return new Neighbours{Exact=match,Lower=Cell(nearby,i,create),
                    Upper=f==0?null:Cell(nearby,i+1,create),Fraction=f};
            }
        }

        // A run consists of consecutive completed episodes with the same
        // joint sign. Only an observed switch can establish either edge.
        // Keep weighted exits by length, never the episodes themselves.
        sealed class Exits {
            sealed class Bin {internal double Same,Opposite,Total;internal long Count;}
            readonly Dictionary<long,Bin> bins=new Dictionary<long,Bin>();
            internal void End(long length,int next){
                foreach(var b in bins.Values){
                    b.Same*=BodyDirections.Keep;
                    b.Opposite*=BodyDirections.Keep;
                    b.Total*=BodyDirections.Keep;
                }
                Bin row;
                if(!bins.TryGetValue(length,out row))bins.Add(length,row=new Bin());
                if(next>0)row.Same++;
                if(next<0)row.Opposite++;
                row.Total++;row.Count++;
            }
            internal Row After(long length,int prior,out long examples,out long longer){
                var row=new Row();
                examples=longer=0;
                foreach(var item in bins){
                    if(item.Key<length)continue;
                    var b=item.Value;
                    examples+=b.Count;
                    if(item.Key>length)longer+=b.Count;
                    // A longer completed run continued at this age. An
                    // equally long one ended with the recorded replacement.
                    row.Same+=item.Key==length?b.Same:prior>0?b.Total:0;
                    row.Opposite+=item.Key==length?b.Opposite:prior<0?b.Total:0;
                    row.Total+=b.Total;
                }
                return row;
            }
        }
        readonly Row[,] byCue=new Row[SensoryCircuit.Channels,Pairs],byPrior=new Row[3,Pairs];
        // The last two completed changes can predict the next one even
        // when all runs have length one. Count both alternatives only on
        // episodes with both predecessors. Stillness is a third outcome.
        readonly Row[,] byTransition=new Row[9,Pairs],lastOfTwo=new Row[3,Pairs];
        readonly Row[,] withTwo=new Row[SensoryCircuit.Channels,Pairs];
        readonly PairedForecastScore[,] transitionScores=new PairedForecastScore[SensoryCircuit.Channels,Pairs];
        // A past advantage can outlive a reversal. Require recent evidence
        // in the same direction. Only scored outcomes advance this trace.
        struct TimeScore {
            PairedForecastScore past;
            double recent;
            internal bool Supported {get{return Supports(past)&&recent>1e-10;}}
            internal void Record(double gap){
                if(past==null)past=new PairedForecastScore();
                past.Record(gap);
                recent=.5*recent+gap;
            }
        }
        static bool Majority(BodyDirections.Distribution row,int sign){
            return (sign>0?row.Same:sign<0?row.Opposite:row.Still)>.5;
        }
        struct JointScore {
            internal TimeScore Probability;
            double recentWins;
            // Both forecasts may already name the right outcome, while a
            // better calibrated probability keeps winning on squared loss.
            // A claim about the direction needs distinct successes too.
            internal bool Distinct {get{return recentWins>1.0/256;}}
            internal void Record(BodyDirections.Distribution cue,BodyDirections.Distribution joint,int sign){
                Probability.Record(joint.Loss(sign)-cue.Loss(sign));
                int win=(Majority(cue,sign)?1:0)-(Majority(joint,sign)?1:0);
                recentWins=.5*recentWins+win;
            }
        }
        readonly TimeScore[,] intervalScores=new TimeScore[SensoryCircuit.Channels,Pairs];
        readonly JointScore[,] jointScores=new JointScore[SensoryCircuit.Channels,Pairs];
        readonly Intervals intervals=new Intervals();
        readonly PairedForecastScore[,] scores=new PairedForecastScore[SensoryCircuit.Channels,Pairs];
        readonly PairedForecastScore[,] runScores=new PairedForecastScore[SensoryCircuit.Channels,Pairs];
        readonly Exits[,] exits=new Exits[3,Pairs];
        readonly long[] lengths=new long[Pairs];
        int[] older,previous;
        double completed;
        int Transition(int p){return 3*(older[p]+1)+previous[p]+1;}

        internal sealed class Forecast {
            internal readonly BodyDirections.Distribution[] Cue=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] History=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] Matched=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] Run=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] Transition=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] TransitionCue=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] Interval=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] IntervalCue=new BodyDirections.Distribution[Pairs];
            internal int IntervalComparable,IntervalSupported;
            internal readonly BodyDirections.Distribution[] Joint=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] JointCue=new BodyDirections.Distribution[Pairs];
            internal int JointComparable,JointSupported,Distinct;
            internal bool BroadInterval;
            internal readonly double Onset;
            // Report the raw counts separately from the discounted estimates.
            internal readonly long[] Length=new long[Pairs],Examples=new long[Pairs],Longer=new long[Pairs];
            internal int Comparable,Supported;
            internal int RunComparable,RunSupported,BackedOff;
            internal int TransitionComparable,TransitionSupported,UnseenTransition;
            internal readonly int Channel;
            internal readonly int[] Previous;
            internal Forecast(int cue,int[] prior,double onset){Channel=cue;Previous=prior;Onset=onset;}
            internal bool BeyondPrevious(int p,int sign){
                return (Supported&(1<<p))!=0&&Majority(Cue[p],sign);
            }
            internal bool BeyondRun(int p,int sign){
                return BeyondPrevious(p,sign)&&(RunSupported&(1<<p))!=0;
            }
            internal bool BeyondTransition(int p,int sign){
                return BeyondRun(p,sign)&&(TransitionSupported&(1<<p))!=0&&Majority(TransitionCue[p],sign);
            }
            internal bool BeyondInterval(int p,int sign){
                return BeyondTransition(p,sign)&&(IntervalSupported&(1<<p))!=0&&Majority(IntervalCue[p],sign);
            }
            internal bool BeyondJoint(int p,int sign){
                return BeyondInterval(p,sign)&&(JointSupported&(1<<p))!=0&&Majority(JointCue[p],sign);
            }
            internal bool Confirms(int p,int sign){
                return BeyondJoint(p,sign)&&(Distinct&(1<<p))!=0;
            }
        }

        static bool Supports(PairedForecastScore score){
            return score!=null&&score.Checks>2&&OutcomeCalibration.PairedAdvantage(score.Checks,
                score.WeightSquares,score.Advantage,score.GapSecond)>1e-10;
        }

        // The confirmation frame can arrive after another outcome. Never
        // use an episode that completed inside the cue collection window.
        bool Follows(double onset){
            return previous!=null&&onset-completed>SensoryTrace.TimeTolerance&&SensoryTrace.Finite(onset-completed);
        }
        internal Forecast Freeze(int cue,double onset){
            if(cue<0||cue>=SensoryCircuit.Channels||!SensoryTrace.Finite(onset)||!Follows(onset))return null;
            var f=new Forecast(cue,previous,onset);
            var timing=intervals.At(onset-completed,false);
            f.BroadInterval=timing.Exact==null&&timing.Read(0).Total>0;
            for(int p=0;p<Pairs;p++){
                var a=byCue[cue,p];var b=byPrior[previous[p]+1,p];
                f.Cue[p]=a.Estimate();
                f.History[p]=b.Estimate();
                var elapsed=timing.Read(p);
                double match=Math.Min(a.Total,elapsed.Total);
                if(match>0){
                    f.IntervalComparable|=1<<p;
                    f.Interval[p]=elapsed.AtMass(match);
                    f.IntervalCue[p]=a.AtMass(match);
                    if(intervalScores[cue,p].Supported)f.IntervalSupported|=1<<p;
                }
                // A short gap may preserve the previous relation, a long
                // one may reverse it. Neither predictor alone captures
                // that dependency. Learn all three outcomes without labels.
                var joint=timing.Read(p,previous[p]);
                double paired=Math.Min(a.Total,joint.Total);
                if(paired>0){
                    f.JointComparable|=1<<p;
                    f.Joint[p]=joint.AtMass(paired);
                    f.JointCue[p]=a.AtMass(paired);
                    if(jointScores[cue,p].Probability.Supported)f.JointSupported|=1<<p;
                    if(jointScores[cue,p].Distinct)f.Distinct|=1<<p;
                }
                if(a.Total==0||b.Total==0)continue;
                f.Comparable|=1<<p;
                if(Supports(scores[cue,p]))f.Supported|=1<<p;
                if(older!=null){
                    var aligned=withTwo[cue,p];
                    var transition=byTransition[Transition(p),p];
                    // A first encounter is informative about transfer.
                    // Score against the previous sign alone on that trial,
                    // using only episodes with two valid predecessors.
                    // Do not display a majority on an unseen transition.
                    bool unseen=transition.Total==0;
                    if(unseen){
                        f.UnseenTransition|=1<<p;
                        transition=lastOfTwo[previous[p]+1,p];
                    }
                    double common=Math.Min(aligned.Total,transition.Total);
                    if(common>0){
                        f.TransitionComparable|=1<<p;
                        f.TransitionCue[p]=aligned.AtMass(common);
                        f.Transition[p]=transition.AtMass(common);
                        if(!unseen&&Supports(transitionScores[cue,p]))f.TransitionSupported|=1<<p;
                    }
                }
                var runs=exits[previous[p]+1,p];
                if(lengths[p]==0||runs==null)continue;
                if(Supports(runScores[cue,p]))f.RunSupported|=1<<p;
                f.Length[p]=lengths[p];
                var r=runs.After(lengths[p],previous[p],out f.Examples[p],out f.Longer[p]);
                // The run can outlast all known examples. In that case the
                // order-only predictor still has the preceding observation.
                if(r.Total<=0){r=b;f.BackedOff|=1<<p;}
                // Equal smoothing prevents a cue seen every episode
                // winning just because runs end less frequently.
                double mass=Math.Min(a.Total,r.Total);
                f.Matched[p]=a.AtMass(mass);f.Run[p]=r.AtMass(mass);
                f.RunComparable|=1<<p;
            }
            return f;
        }
        internal void Interrupt(){older=previous=null;Array.Clear(lengths,0,Pairs);}
        internal void Observe(int cue,double onset,double now,Forecast frozen,double[] before,double[] after){
            if(cue<0||cue>=SensoryCircuit.Channels||!SensoryTrace.Finite(onset)||!SensoryTrace.Finite(now)||
                !BodyOutcomes.Measured(before)||!BodyOutcomes.Measured(after)||!(now>onset)){
                Interrupt();return;
            }
            bool follows=Follows(onset);
            if(!follows)Interrupt();
            bool score=follows&&frozen!=null&&frozen.Channel==cue&&frozen.Previous==previous&&frozen.Onset==onset;
            var timing=follows?intervals.At(onset-completed,true):new Intervals.Neighbours();
            var next=new int[Pairs];
            int p=0;
            for(int i=1;i<before.Length;i++)for(int j=0;j<i;j++,p++){
                int sign=next[p]=Math.Sign(before[i]-after[i])*Math.Sign(before[j]-after[j]);
                if(!follows)continue;
                if(score&&(frozen.IntervalComparable&(1<<p))!=0){
                    double gap=frozen.Interval[p].Loss(sign)-frozen.IntervalCue[p].Loss(sign);
                    intervalScores[cue,p].Record(gap);
                }
                if(score&&(frozen.JointComparable&(1<<p))!=0)
                    jointScores[cue,p].Record(frozen.JointCue[p],frozen.Joint[p],sign);
                timing.Record(p,previous[p],sign);
                if(score&&(frozen.Comparable&(1<<p))!=0){
                    double gap=frozen.History[p].Loss(sign)-frozen.Cue[p].Loss(sign);
                    if(scores[cue,p]==null)scores[cue,p]=new PairedForecastScore();
                    scores[cue,p].Record(gap);
                }
                if(score&&(frozen.RunComparable&(1<<p))!=0){
                    double gap=frozen.Run[p].Loss(sign)-frozen.Matched[p].Loss(sign);
                    if(runScores[cue,p]==null)runScores[cue,p]=new PairedForecastScore();
                    runScores[cue,p].Record(gap);
                }
                if(older!=null){
                    if(score&&(frozen.TransitionComparable&(1<<p))!=0){
                        double gap=frozen.Transition[p].Loss(sign)-frozen.TransitionCue[p].Loss(sign);
                        if(transitionScores[cue,p]==null)transitionScores[cue,p]=new PairedForecastScore();
                        transitionScores[cue,p].Record(gap);
                    }
                    byTransition[Transition(p),p].Add(sign);
                    lastOfTwo[previous[p]+1,p].Add(sign);
                    withTwo[cue,p].Add(sign);
                }
                if(previous[p]!=sign){
                    if(lengths[p]>0){
                        int row=previous[p]+1;
                        if(exits[row,p]==null)exits[row,p]=new Exits();
                        exits[row,p].End(lengths[p],sign);
                    }
                    lengths[p]=1;
                }else if(lengths[p]>0)lengths[p]++;
                byCue[cue,p].Add(sign);
                byPrior[previous[p]+1,p].Add(sign);
            }
            older=previous;previous=next;completed=now;
        }
    }
}
