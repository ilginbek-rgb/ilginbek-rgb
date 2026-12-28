using System;
using System.Collections.Generic;

namespace Tunek
{
    // At retrieval the distance to the speaker prototype is already known.
    // Store only this scalar alongside the session's existing cue record.
    // The following comparison never sees the speech vector or the image.
    internal struct CueMatch
    {
        internal bool Measured,Compared,Supported;
        internal double Distance,Reference,WithoutMatch,Conditional,Since,Weight;

        enum Overlap { None,Partial,Independent }
        struct ObservedRange
        {
            double min,max;
            bool present;
            internal bool HasPair {get;private set;}
            internal void Include(double x){
                if(!present){present=true;min=max=x;return;}
                HasPair=true;
                min=Math.Min(min,x);max=Math.Max(max,x);
            }
            internal bool Contains(double x){return present&&x>=min&&x<=max;}
        }

        // Removing a cue also removes its use as a comparison. A duration
        // cannot extend either range if its only partner was withheld.
        static bool DurationCoverage(List<VoiceConfidence.Sample> past,double[] weights,int[] sole,int drop){
            var near=new ObservedRange();var far=new ObservedRange();
            for(int i=0;i<weights.Length;i++){
                if(drop>=0&&(i==drop||sole[i]==drop))continue;
                if(weights[i]>0)near.Include(past[i].X);
                else if(weights[i]<0)far.Include(past[i].X);
            }
            if(drop<0&&(!near.HasPair||!far.HasPair))return false;
            bool insideNear=false,insideFar=false;
            for(int i=0;i<weights.Length;i++){
                if(drop>=0&&(i==drop||sole[i]==drop))continue;
                if(weights[i]>0&&far.Contains(past[i].X))insideFar=true;
                if(weights[i]<0&&near.Contains(past[i].X))insideNear=true;
                if(insideNear&&insideFar)return true;
            }
            return false;
        }

        // A pair remains after dropping any one observation precisely
        // when no single row belongs to every pair. Remember distinct
        // endpoints so one observation cannot count for many partners.
        struct PairEvidence
        {
            int firstA,firstB;
            bool seen,anotherA,anotherB;
            internal bool Present {get{return seen;}}
            internal bool Independent {get{return anotherA&&anotherB;}}
            internal void Add(int a,int b){
                if(!seen){firstA=a;firstB=b;seen=true;return;}
                anotherA|=firstA!=a;anotherB|=firstB!=b;
            }
        }

        // A duration group may have only low and high distances from
        // the template, while the other has only intermediate ones.
        // Require comparable distances to the template in both
        // orders. A tie supports both orders, once per row.
        internal struct LengthSupport
        {
            List<double> first,second;
            PairEvidence below,above,either;
            internal bool Independent {get{return below.Independent&&above.Independent;}}
            // Older observations may corroborate a recent crossing but
            // cannot supply a missing direction or a second participant.
            internal bool CanConfirm {get{return below.Present&&above.Present&&either.Independent;}}
            internal void Add(double distance,bool upper){
                if(Independent||!SensoryTrace.Finite(distance)||distance<0)return;
                if(first==null){first=new List<double>();second=new List<double>();}
                var group=upper?second:first;
                var others=upper?first:second;
                int index=group.Count;
                group.Add(distance);
                for(int i=0;i<others.Count;i++){
                    double delta=upper?others[i]-distance:distance-others[i];
                    if(Math.Abs(delta)>Nearby)continue;
                    int a=upper?i:index,b=upper?index:i;
                    either.Add(a,b);
                    if(delta<=0)below.Add(a,b);
                    if(delta>=0)above.Add(a,b);
                    if(Independent)break;
                }
            }
            internal void Include(VoiceConfidence.Sample sample,double gain,double centre){
                // Failed predictions count against skill. Only a successful
                // forecast with a measured distance can support transfer.
                if(!sample.Match.Measured||!(gain>0))return;
                // Keep the original forecasts but use one duration centre
                // so the same length cannot appear on both sides.
                if(sample.X<centre)Add(sample.Match.Distance,false);
                else if(sample.X>centre)Add(sample.Match.Distance,true);
            }
        }

        struct Group
        {
            double mass,squares,sum;
            internal double Mean {get{return sum/mass;}}
            internal bool Supported {get{return mass*mass>1.5*squares;}}
            internal void Add(double weight,double value){
                mass+=weight;squares+=weight*weight;sum+=weight*value;
            }
        }

        // At a new duration, the pooled error and the pooled group sign
        // are evaluated on the same basis. Removing the latter's share
        // of the acoustic contrast gives the common level at that length.
        struct DurationFit
        {
            internal double Error,Sign;
            internal double Baseline(double delta){
                // Constrain the common level without changing the contrast.
                double margin=Math.Abs(delta);
                return Math.Max(margin,Math.Min(1-margin,Error-Sign*delta));
            }
        }

        static bool Comparable(VoiceConfidence.Sample a,VoiceConfidence.Sample b){
            return Math.Abs(a.X-b.X)<=PairRange&&Math.Abs(a.Match.Distance-b.Match.Distance)>=.14;
        }

        // A duration fit can discard every partner of a surviving cue.
        // Opposite signs are the two acoustic groups. Pairing is symmetric,
        // so removing a stranded row cannot break a pair found in this pass.
        const double ShareTolerance=1e-8;
        static bool DropUnpaired(List<VoiceConfidence.Sample> past,double[] weights,double[] share){
            bool changed=false;
            for(int i=0;i<weights.Length;i++){
                if(weights[i]==0||share!=null&&share[i]<=ShareTolerance)continue;
                bool paired=false;
                for(int j=0;j<weights.Length;j++){
                    if(weights[i]*weights[j]>=0||share!=null&&share[j]<=ShareTolerance)continue;
                    if(Comparable(past[i],past[j])){paired=true;break;}
                }
                if(!paired){weights[i]=0;changed=true;}
            }
            return changed;
        }

        // Orthogonalise the group sign against duration and its square.
        // The two groups then have equal weighted mass, mean and spread.
        // Only durations and the acoustic grouping enter this projection.
        static bool Balance(List<VoiceConfidence.Sample> past,double[] weights,double query,out DurationFit? fit){
            fit=null;
            var share=new double[weights.Length];
            // Each refit removes one record from the bounded session buffer.
            while(true){
                double mass=0,centre=0,group=0;
                for(int i=0;i<weights.Length;i++){
                    double w=Math.Abs(weights[i]);
                    mass+=w;centre+=w*past[i].X;group+=weights[i];
                }
                if(mass<=0||Math.Abs(group)>=mass)return false;
                centre/=mass;group/=mass;
                double xx=0,xxx=0,xy=0;
                for(int i=0;i<weights.Length;i++){
                    double t=(past[i].X-centre)/Window,wt=Math.Abs(weights[i])*t;
                    xx+=wt*t;xxx+=wt*t*t;xy+=weights[i]*t;
                }
                // One or two distinct durations leave no independent
                // quadratic term. Never divide by their rounding residue.
                double mean=xx/mass,bend=0,slope=0,curve=0,zz=0;
                if(mean>1e-14){
                    bend=xxx/xx;slope=xy/xx;
                    double zy=0;
                    for(int i=0;i<weights.Length;i++){
                        double t=(past[i].X-centre)/Window,z=t*(t-bend)-mean;
                        zz+=Math.Abs(weights[i])*z*z;zy+=weights[i]*z;
                    }
                    if(zz>1e-12*xx)curve=zy/zz;
                }
                // A negative contribution would extrapolate a cue's error.
                // Remove the most negative term, then rebalance instead of
                // clipping it and silently losing the duration match.
                double lowest=-ShareTolerance,scale=1;int trim=-1;
                bool inactive=false;
                for(int i=0;i<weights.Length;i++){
                    if(weights[i]==0)continue;
                    double t=(past[i].X-centre)/Window,z=t*(t-bend)-mean;
                    share[i]=1-Math.Sign(weights[i])*(group+slope*t+curve*z);
                    if(share[i]<=ShareTolerance)inactive=true;
                    if(share[i]<lowest){lowest=share[i];trim=i;}
                    scale=Math.Max(scale,share[i]);
                }
                if(trim>=0){
                    weights[trim]=0;
                    DropUnpaired(past,weights,null);
                    continue;
                }
                // Refit from original recency weights. Dropping terms only
                // after scaling would leave the duration moments unequal.
                if(inactive&&DropUnpaired(past,weights,share))continue;
                // The contrasts are now frozen. Use the same orthogonal
                // columns to interpolate error from earlier outcomes only.
                double low=1,high=-1,ss=0,baseError=0,tiltError=0,bendError=0;
                for(int i=0;i<weights.Length;i++){
                    if(weights[i]==0)continue;
                    var s=past[i];
                    low=Math.Min(low,s.X);high=Math.Max(high,s.X);
                    double t=(s.X-centre)/Window,z=t*(t-bend)-mean;
                    double error=Math.Abs(weights[i])*s.Outcome.Mean;
                    ss+=weights[i]*weights[i];
                    baseError+=error;tiltError+=error*t;bendError+=error*z;
                }
                // Fall back to the balanced means for a sparse fit or
                // high leverage. Keep the query inside the measured range.
                if(zz>1e-12*xx&&xx>1e-14*mass&&mass*mass>=5*ss){
                    double x=(Math.Max(low,Math.Min(high,query))-centre)/Window,q=x*(x-bend)-mean;
                    if(mass*(x*x/xx+q*q/zz)<=6){
                        fit=new DurationFit{Error=baseError/mass+x*tiltError/xx+q*bendError/zz,
                            Sign=group+x*slope+q*curve};
                    }
                }
                // Use a common scale so no record gains absolute weight.
                for(int i=0;i<weights.Length;i++)
                    weights[i]=share[i]>ShareTolerance?weights[i]*share[i]/scale:0;
                return true;
            }
        }

        const double Separated=.16,MinContrast=.06,PairRange=.075;
        const int ShortHistory=16;
        internal const double Window=.20,Nearby=.13;

        static double Reversal(VoiceConfidence.Sample s){
            double error=s.Match.Conditional-s.Outcome.Mean;
            double opposite=2*s.Match.WithoutMatch-s.Match.Conditional-s.Outcome.Mean;
            double loss=error*error,rival=opposite*opposite;
            return (loss-rival)/(.04+loss+rival);
        }

        // Simultaneous changes can be detected across durations only if
        // the current range contributes its own contradictory observation.
        // Recompute the run rather than propagating it through other ranges.
        static double SharedChange(List<VoiceConfidence.Sample> past,double x){
            double start=0,since=0,local=0,other=0;
            foreach(var s in past){
                if(!s.Match.Compared||s.Match.Since<since)continue;
                double gap=Reversal(s);
                if(gap<=0){local=other=0;continue;}
                if(local+other==0){
                    if(!s.Match.Supported)continue;
                    start=s.At;
                }
                local*=.90;other*=.90;
                if(Math.Abs(s.X-x)<Window)local+=gap;else other+=gap;
                if(local+other>2&&local>.5&&other>.5){
                    since=start;local=other=0;
                }
            }
            return since;
        }

        // Recompute from independent records, including any correction to
        // a particular cue's single outcome. An established relationship
        // needs several losses to the opposite group before it is retired.
        // This does not alter the duration model or the speaker prototype.
        static double Horizon(List<VoiceConfidence.Sample> past,double x,out double weight){
            double since=SharedChange(past,x),evidence=0,start=0;
            double oldest=past.Count==0?0:past[0].At;
            foreach(var s in past){
                if(Math.Abs(s.X-x)>=Window)continue;
                var previous=s.Match;
                // A reset belongs to the range containing its original cue.
                // A succession of overlapping queries must not relay it into
                // a different duration range via an intermediate sample.
                if(previous.Since>=oldest&&previous.Since>since){
                    foreach(var origin in past)
                        if(origin.At==previous.Since&&Math.Abs(origin.X-x)<Window){
                            since=previous.Since;evidence=0;break;
                        }
                }
                if(!previous.Compared||previous.Since<since)continue;
                if(evidence<=0){
                    if(!previous.Supported)continue;
                    start=s.At;
                }
                evidence=Math.Max(0,.90*evidence+Reversal(s));
                if(evidence>2){
                    since=start;
                    evidence=0;
                }
            }
            // Until the next comparison, uncertainty can attenuate an
            // otherwise useful calibration without removing its evidence.
            weight=.9*(1-evidence/2);
            return since;
        }
        // Consider the same duration neighbourhood and acoustic comparison
        // as the forecast. Ambiguous cues cannot veto or rescue a contrast.
        static bool InRange(VoiceConfidence.Sample s,double x,CueMatch query){
            if(!s.Match.Measured||Math.Abs(s.X-x)>=Window)return false;
            // The duration-only predictor uses the whole neighbourhood.
            if(!query.Measured)return true;
            double gap=Math.Abs(s.Match.Distance-query.Distance);
            return gap<=Nearby||gap>=Separated;
        }

        // Two error levels may be explained by duration alone. The separating
        // interval may cover either end or the middle of the observed lengths.
        static bool DurationStep(List<VoiceConfidence.Sample> past,double x,CueMatch query,int limit,double separation){
            double unused;
            return DurationStep(past,x,query,limit,separation,out unused);
        }

        static bool DurationStep(List<VoiceConfidence.Sample> past,double x,CueMatch query,int limit,double separation,out double mid){
            mid=0;
            double min=1,max=0;
            int start=past.Count,count=0;
            while(start>0&&count<limit){
                var s=past[start-1];
                if(s.At<query.Since)break;
                start--;
                if(!InRange(s,x,query))continue;
                double y=s.Outcome.Mean;
                min=Math.Min(min,y);max=Math.Max(max,y);count++;
            }
            if(count<6||max-min<=MinContrast)return false;
            mid=(min+max)/2;
            double lowPeak=min,highFloor=max;
            var low=new ObservedRange();var high=new ObservedRange();
            for(int i=start;i<past.Count;i++){
                var s=past[i];
                if(!InRange(s,x,query))continue;
                double y=s.Outcome.Mean;
                if(y<=mid){
                    low.Include(s.X);lowPeak=Math.Max(lowPeak,y);
                }else{
                    high.Include(s.X);highFloor=Math.Min(highFloor,y);
                }
            }
            if(!low.HasPair||!high.HasPair||highFloor-lowPeak<=separation*(max-min))return false;
            // Restricting the time span is justified only by an actual
            // shift in the error levels. If older errors still fit, keep
            // the crossings that distinguished sound from duration.
            if(limit<past.Count){
                int shifted=0;
                for(int i=start-1;i>=0;i--){
                    var s=past[i];
                    if(s.At<query.Since)break;
                    if(!InRange(s,x,query))continue;
                    double y=s.Outcome.Mean;
                    if(y<min-MinContrast||y>max+MinContrast||
                        (y>lowPeak+MinContrast&&y<highFloor-MinContrast))shifted++;
                }
                if(shifted<2)return false;
            }
            // One of the two spans must contain no opposite observations.
            // A shared duration rules out both possible intervals.
            bool lowOnly=true,highOnly=true;
            for(int i=start;i<past.Count;i++){
                var s=past[i];
                if(!InRange(s,x,query))continue;
                if(s.Outcome.Mean<=mid){
                    if(high.Contains(s.X))highOnly=false;
                }else if(low.Contains(s.X))lowOnly=false;
                if(!lowOnly&&!highOnly)return false;
            }
            return true;
        }

        // Keep the nearest two observations on one side of the query.
        struct Bracket {
            int count;
            double first,second;
            internal bool High;
            bool nextHigh;
            internal void Add(double gap,bool high){
                if(count==0||gap<first){
                    second=first;nextHigh=High;
                    first=gap;High=high;
                }else if(count==1||gap<second){second=gap;nextHigh=high;}
                count++;
            }
            internal bool AgreesWith(Bracket other){
                return count>0&&other.count>0&&first+other.first<=PairRange&&High==other.High;
            }
            internal bool StableWith(Bracket other){
                if(count<2||other.count<2||High!=nextHigh||other.High!=other.nextHigh)return false;
                // An exact hit contributes to both sides, so dropping it
                // requires two replacements. Otherwise dropping a single
                // cue leaves the nearest observation on the opposite side.
                if(first==0&&other.first==0)return second+other.second<=PairRange;
                return second+other.first<=PairRange&&first+other.second<=PairRange;
            }
        }

        // Older reviews can corroborate an existing duration bracket or
        // distance overlap. They cannot provide a missing recent side,
        // change the split or contribute to the mean and predictive skill.
        static bool ConfirmBracket(List<VoiceConfidence.Sample> past,List<VoiceConfidence.Sample> earlier,
            double x,double mid,Bracket left,Bracket right,ref LengthSupport distances){
            if(earlier==null||earlier.Count==0||IntervalHorizon(earlier,x,0)>0)return false;
            var all=new List<VoiceConfidence.Sample>(past.Count+earlier.Count);
            all.AddRange(earlier);all.AddRange(past);
            double split,unused;
            var query=new CueMatch();
            if(!DurationStep(all,x,query,all.Count,.5,out split)||Horizon(all,x,out unused)>0)return false;
            bool high=left.High;
            foreach(var s in all){
                if(!InRange(s,x,query))continue;
                double y=s.Outcome.Mean;
                if((y>mid)!=(y>split))return false;
            }
            foreach(var s in earlier){
                if(!InRange(s,x,query))continue;
                bool upper=s.Outcome.Mean>mid;
                distances.Add(s.Match.Distance,upper);
                if(s.X<=x)left.Add(x-s.X,upper);
                if(s.X>=x)right.Add(s.X-x,upper);
            }
            return left.High==high&&left.AgreesWith(right)&&left.StableWith(right)&&distances.Independent;
        }

        // A duration forecast that contributed to recall can later land on
        // the wrong side of its own frozen boundary. Revising that outcome
        // can undo the break without changing the acoustic history.
        internal static double IntervalHorizon(List<VoiceConfidence.Sample> past,double x,double since){
            for(int i=past.Count-1;i>=0;i--){
                var s=past[i];
                if(s.At<=since)break;
                if(!s.UseInterval||s.Match.Since<since||Math.Abs(s.X-x)>=Window)continue;
                double outcome=s.Outcome.Mean;
                if((outcome>s.IntervalBoundary)!=s.HighError&&Math.Abs(outcome-s.IntervalError)>MinContrast)
                    return s.At;
            }
            return 0;
        }

        // Test a length-only forecast without selecting trials by their
        // acoustic distance. Both sides of the query must be observed and
        // agree. Never draw the boundary in the gap between error levels.
        internal static bool TryInterval(List<VoiceConfidence.Sample> past,List<VoiceConfidence.Sample> earlier,
            double x,double since,
            out double expected,out bool high,out bool stable,out double mid){
            expected=0;high=false;stable=false;
            var query=new CueMatch{Since=since};
            if(!DurationStep(past,x,query,past.Count,.5,out mid))return false;
            var left=new Bracket();var right=new Bracket();
            var distances=new LengthSupport();
            var below=new Group();var above=new Group();
            double w=1;
            for(int i=past.Count-1;i>=0;i--,w*=.89){
                var s=past[i];
                if(s.At<since)break;
                if(!InRange(s,x,query))continue;
                double y=s.Outcome.Mean;
                bool upper=y>mid;
                if(s.X<=x)left.Add(x-s.X,upper);
                if(s.X>=x)right.Add(s.X-x,upper);
                distances.Add(s.Match.Distance,upper);
                if(upper)above.Add(w,y);else below.Add(w,y);
            }
            if(!left.AgreesWith(right))return false;
            // Keep the tentative prediction for later scoring, but do
            // not apply it until both the bracket and the local acoustic
            // comparison survive removal of any single observation.
            stable=distances.CanConfirm&&below.Supported&&above.Supported&&
                (left.StableWith(right)&&distances.Independent||
                    since==0&&ConfirmBracket(past,earlier,x,mid,left,right,ref distances));
            high=left.High;
            expected=high?above.Mean:below.Mean;
            return true;
        }

        // Use the distance between two unit vectors. In particular there is
        // no cut between "reliable" and "unreliable" speakers. Both directions
        // of a relationship have to earn their own predictive support.
        internal static CueMatch Predict(List<VoiceConfidence.Sample> past,double x,double cosine,double reference,
            List<VoiceConfidence.Sample> earlier=null){
            if(!(cosine>=0&&cosine<=1.001))return default(CueMatch);
            var result=new CueMatch{Measured=true,Distance=Math.Sqrt(2*(1-Life.Unit(cosine))),Reference=reference};
            result.Since=Horizon(past,x,out result.Weight);
            if(past.Count<6)return result;
            var fit=Compare(past,x,result,earlier);
            if(!fit.Compared)return fit;
            // Require a gap wider than the sum of the two spreads. For
            // the shorter history require three times that width and two
            // independent indications of a change in the error levels.
            if(DurationStep(past,x,result,past.Count,.5)||
                (past.Count>ShortHistory&&DurationStep(past,x,result,ShortHistory,.75)))return result;
            return fit;
        }

        static CueMatch Compare(List<VoiceConfidence.Sample> past,double x,CueMatch result,
            List<VoiceConfidence.Sample> earlier){
            // The latest window has priority, including an independently
            // supported null result. Never bridge disjoint groups or a
            // change of relationship with older observations.
            if(Fit(past,x,ref result)!=Overlap.Partial||result.Since!=0||earlier==null||earlier.Count==0)return result;
            var combined=new List<VoiceConfidence.Sample>(earlier.Count+past.Count);
            combined.AddRange(earlier);combined.AddRange(past);
            double unused;
            if(Horizon(combined,x,out unused)>0)return result;
            var pooled=result;
            if(Fit(combined,x,ref pooled)!=Overlap.Independent||!pooled.Compared)return result;
            double direction=pooled.Conditional-pooled.WithoutMatch;
            // A lone crossing can turn a sharp duration effect into an
            // apparent acoustic contrast. Withhold each cue in turn, also
            // as a partner, and keep the original ages of the others.
            for(int i=combined.Count-1;i>=0;i--){
                var s=combined[i];
                if(!s.Match.Measured||Math.Abs(s.X-x)>=Window)continue;
                var test=result;
                Fit(combined,x,ref test,i);
                if(!test.Compared||(test.Conditional-test.WithoutMatch)*direction<=0)return result;
            }
            return pooled;
        }

        static Overlap Fit(List<VoiceConfidence.Sample> past,double x,ref CueMatch result,int omit=-1){
            // A second eligible partner suffices to survive any single
            // omission. Refits already have one cue removed.
            int[] sole=omit<0?new int[past.Count]:null;
            // Magnitude is the original recency/locality weight. Sign marks
            // the group, zero means that the cue had no usable comparison.
            var weights=new double[past.Count];
            double age=1;
            for(int i=past.Count-1;i>=0;i--,age*=.89){
                var s=past[i];
                if(s.At<result.Since)break;
                if(i==omit||!s.Match.Measured)continue;
                double dx=(x-s.X)/Window;
                if(Math.Abs(dx)>=1)continue;
                double gap=Math.Abs(s.Match.Distance-result.Distance);
                if(gap>Nearby&&gap<Separated)continue;
                // Require a contrast within the same duration range. A run
                // of short near cues and long distant ones cannot identify
                // a separate effect of the distance. Count every cue once,
                // regardless of the number of possible partners.
                bool paired=false;
                for(int j=0;j<past.Count;j++){
                    var other=past[j];
                    if(j==omit||other.At<result.Since||!other.Match.Measured||Math.Abs(x-other.X)>=Window||
                        !Comparable(s,other))continue;
                    double opposing=Math.Abs(other.Match.Distance-result.Distance);
                    if(!(gap<=Nearby?opposing>=Separated:opposing<=Nearby))continue;
                    if(paired){sole[i]=-1;break;}
                    paired=true;
                    if(sole==null)break;
                    sole[i]=j;
                }
                if(!paired)continue;
                double weight=age*(1-dx*dx);
                weights[i]=gap<=Nearby?weight:-weight;
            }
            if(!DurationCoverage(past,weights,sole,-1))return Overlap.None;
            DurationFit? fit;
            // The full fit must tolerate a missing cue. The refits already
            // withhold one, so only require overlap and effective support.
            if(omit<0)for(int i=0;i<weights.Length;i++)
                if(weights[i]!=0&&!DurationCoverage(past,weights,sole,i))return Overlap.Partial;
            if(!Balance(past,weights,x,out fit))return Overlap.Partial;
            var near=new Group();var distant=new Group();
            for(int i=past.Count-1;i>=0;i--){
                double w=weights[i];var s=past[i];
                if(w>0)near.Add(w,s.Outcome.Mean);
                else if(w<0)distant.Add(-w,s.Outcome.Mean);
            }
            if(!near.Supported||!distant.Supported)return Overlap.Partial;
            result.WithoutMatch=.5*(near.Mean+distant.Mean);
            result.Conditional=near.Mean;
            result.Compared=Math.Abs(near.Mean-distant.Mean)>MinContrast;
            if(result.Compared&&fit.HasValue){
                double delta=.5*(near.Mean-distant.Mean);
                result.WithoutMatch=fit.Value.Baseline(delta);
                result.Conditional=result.WithoutMatch+delta;
            }
            return Overlap.Independent;
        }

        internal double Advantage(double outcome){
            double a=Reference-outcome,b=WithoutMatch-outcome,c=Conditional-outcome;
            // Bound one very surprising result in either direction. A
            // sustained reversal is handled separately by Horizon.
            double gain=Math.Min(a*a,b*b)-c*c;
            return gain/(.12+Math.Abs(gain));
        }
    }
}
