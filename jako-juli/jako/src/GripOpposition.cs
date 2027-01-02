using System;

namespace Tunek
{
    // A rise and a fall can both reach the same toe relay group
    // without changing any signed sum. Count the smaller channel
    // over a full window. This does not imply synchronous spikes.
    internal sealed class GripOpposition
    {
        const int Toes=GripRelay.Toes;
        internal struct Trial {
            internal bool Distinct;
            internal long Prior;
            internal double SlowGain,RecentGain,SlowShare,RecentShare;
            internal double SlowError,RecentError,Error;
        }
        struct Slope {
            double xx,xy;
            internal void Add(double power,double cross,double keep){
                xx=keep*xx+power;xy=keep*xy+cross;
            }
            internal double Gain {get{return xy/(xx+1);}}
        }
        // Value fields only. Like the signed fit, this update remains
        // provisional until the next valid observation of the support.
        internal struct Fit {
            Slope slow,recent;
            GripForecast.Fit blend;
            internal long Examples {get;private set;}
            internal Trial Issue(){
                var shares=blend.Solve(preferBaseline:true);
                return new Trial{Prior=Examples,SlowGain=slow.Gain,RecentGain=recent.Gain,
                    SlowShare=shares.Slow,RecentShare=shares.Fast};
            }
            internal void Learn(double xx,double xy,GripForecast.Fit outcome){
                if(xx==0)return;
                slow.Add(xx,xy,.95);recent.Add(xx,xy,.75);
                // Only errors of previously issued, normalized forecasts
                // determine the relative contribution of recent experience.
                blend.Learn(outcome);
                if(Examples<long.MaxValue)Examples++;
            }
        }

        readonly double[] contrast=new double[Toes],slow=new double[Toes],recent=new double[Toes];
        internal readonly double[] Forecast=new double[Toes];
        Trial issued;
        // When timing is available for just a subset of toes, preserve
        // every other share exactly, even after clipping a negative fit.
        void Project(double[] baseline,double gain,double[] target,int[] eligible,double mass){
            double sum=0;
            for(int i=0;i<Toes;i++){
                if(eligible!=null&&eligible[i]==0){target[i]=baseline[i];continue;}
                target[i]=Math.Max(0,baseline[i]+gain*contrast[i]);
                sum+=target[i];
            }
            for(int i=0;i<Toes;i++)if(eligible==null||eligible[i]>0)
                target[i]=sum>0?mass*(target[i]/sum):baseline[i];
        }
        void Predict(double[] baseline,int[] eligible,double mass){
            if(!issued.Distinct){
                Array.Copy(baseline,Forecast,Toes);
                return;
            }
            Project(baseline,issued.SlowGain,slow,eligible,mass);
            Project(baseline,issued.RecentGain,recent,eligible,mass);
            double hold=1-(issued.SlowShare+issued.RecentShare);
            for(int i=0;i<Toes;i++)Forecast[i]=eligible!=null&&eligible[i]==0?baseline[i]:
                hold*baseline[i]+issued.SlowShare*slow[i]+issued.RecentShare*recent[i];
        }
        internal void Issue(int[] counts,double[] baseline,Fit fit){
            issued=fit.Issue();
            double total=0;
            for(int i=0;i<Toes;i++)total+=counts[i];
            for(int i=0;i<Toes;i++){
                contrast[i]=counts[i]-total/Toes;
                issued.Distinct|=contrast[i]!=0;
            }
            Predict(baseline,null,1);
        }

        // Compare timing only among toes reporting both directions.
        // A common delay cancels. No order is inferred from silence.
        internal void IssueTiming(int[] counts,double[] centres,double[] baseline,Fit fit){
            issued=fit.Issue();
            int n=0;
            double sum=0,mass=0;
            for(int i=0;i<Toes;i++)if(counts[i]>0){
                n++;sum+=centres[i];mass+=baseline[i];
            }
            if(n>=2&&mass>0){
                for(int i=0;i<Toes;i++){
                    contrast[i]=counts[i]>0?centres[i]-sum/n:0;
                    issued.Distinct|=Math.Abs(contrast[i])>1e-12;
                }
            }
            Predict(baseline,counts,mass);
        }

        // Learn only what the preceding forecast missed. One
        // eight-toe observation gives at most one update to each fit.
        internal Trial Score(double[] pads,double[] baseline,double baselineError,ref Fit fit){
            var t=issued;
            if(!t.Distinct){t.SlowError=t.RecentError=t.Error=baselineError;return t;}
            double xx=0,xy=0;
            var outcome=new GripForecast.Fit();
            for(int i=0;i<Toes;i++){
                double y=pads[3*i]+pads[3*i+1]+pads[3*i+2];
                double x=contrast[i],s=slow[i]-baseline[i],f=recent[i]-baseline[i],r=y-baseline[i];
                xx+=x*x;xy+=x*r;
                outcome.Include(f,s,r);
                t.SlowError+=.5*Math.Abs(y-slow[i]);
                t.RecentError+=.5*Math.Abs(y-recent[i]);
                t.Error+=.5*Math.Abs(y-Forecast[i]);
            }
            fit.Learn(xx,xy,outcome);
            return t;
        }
    }
}
