using System;

namespace Tunek
{
    // A second estimate of the next delivered load, issued later than
    // the full-window forecast. Both estimates survive for comparison.
    internal sealed class GripRevision
    {
        const int Toes=GripRelay.Toes;
        const double Early=.050,Late=.025;
        internal struct Trial {
            internal long Prior;
            internal bool Clipped;
            internal double Lead,Elapsed,FastGain,RateGain,FirstFoot;
            internal double OriginalError,PressureError,StrainError,ContrastError,Error;
        }

        readonly double[] original=new double[Toes],pressure=new double[Toes],rate=new double[Toes];
        readonly double[] fast=new double[Toes],slow=new double[Toes];
        readonly double[] prediction=new double[Toes],contrast=new double[Toes];
        GripForecast.Fit fit;
        double target,observed;
        Trial? issued;

        internal void Clear(){
            issued=null;fit=default(GripForecast.Fit);
        }
        internal void Begin(double deadline,GripHistory history){
            target=deadline;issued=null;
            for(int i=0;i<Toes;i++)original[i]=history.Estimate(i);
        }

        // A sample covering this interval can be delivered too late.
        // Check the actual delivery time, never an interpolated timestamp.
        internal void Observe(double now,PlantarAfferents units,double[] before,double[] pads){
            double lead=target-now;
            if(lead>Early+SensoryTrace.TimeTolerance||lead<Late-SensoryTrace.TimeTolerance)return;
            double f=0,s=0,p=0;
            for(int i=0;i<Toes;i++){
                double a=0,b=0;
                for(int k=3*i;k<3*i+3;k++){a+=units.Strain(k);b+=units.Reference(k);}
                fast[i]=a;slow[i]=b;f+=a;s+=b;p+=before[i];
                // Direct pressure serves only as a control.
                pressure[i]=GripRelay.Share(pads,i);
            }
            issued=null;
            if(!(f>1e-8&&s>1e-8&&p>1e-8))return;
            var t=new Trial{Prior=fit.Examples,Lead=lead};
            fit.SolveChanges(out t.FastGain,out t.RateGain);
            double sum=0,comparison=0;
            for(int i=0;i<Toes;i++){
                fast[i]/=f;slow[i]/=s;
                // Express the last change in units of 25 ms.
                rate[i]=(fast[i]-before[i]/p)*(Late/PlantarAfferents.Step);
                double share=fast[i]+t.FastGain*(fast[i]-slow[i])+t.RateGain*rate[i];
                if(share<0)t.Clipped=true;
                prediction[i]=Math.Max(0,share);
                // Same informative rows with the rate coefficient fixed at zero.
                contrast[i]=Math.Max(0,fast[i]+fit.SingleChange*(fast[i]-slow[i]));
                sum+=prediction[i];comparison+=contrast[i];
            }
            // Both contrasts have zero sum. Clipping only adds mass.
            for(int i=0;i<Toes;i++){
                prediction[i]/=sum;contrast[i]/=comparison;
                if(i<Toes/2)t.FirstFoot+=prediction[i];
            }
            observed=now;issued=t;
        }

        // Only the last eligible estimate is scored. Use the actual
        // endpoint, including when a packet crossed the nominal deadline.
        internal Trial? Score(double now,double[] pads){
            if(!issued.HasValue)return null;
            var t=issued.Value;issued=null;
            t.Elapsed=now-observed;
            var observation=new GripForecast.Fit();
            for(int i=0;i<Toes;i++){
                double y=GripRelay.Share(pads,i);
                t.OriginalError+=.5*Math.Abs(y-original[i]);
                t.PressureError+=.5*Math.Abs(y-pressure[i]);
                t.StrainError+=.5*Math.Abs(y-fast[i]);
                t.ContrastError+=.5*Math.Abs(y-contrast[i]);
                t.Error+=.5*Math.Abs(y-prediction[i]);
                observation.Include(fast[i]-slow[i],rate[i],y-fast[i]);
            }
            fit.Learn(observation);
            return t;
        }
    }
}
