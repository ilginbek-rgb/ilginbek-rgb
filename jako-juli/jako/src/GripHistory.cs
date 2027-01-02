using System;

namespace Tunek
{
    // One uninterrupted grip. Predict the next change from the last
    // two measured changes. No fitted value is fed back as a sensation.
    internal sealed class GripHistory
    {
        const int Toes=GripRelay.Toes;
        internal struct Trial {
            internal long Prior;
            internal double Last,Previous,FirstFoot,TrendError,MeanError,Error;
            internal GripForecast.Mixture Weights;
            internal GripPulseProfile.Trial Profile;
        }
        readonly double[] current=new double[Toes],last=new double[Toes],previous=new double[Toes];
        readonly double[] mean=new double[Toes],trend=new double[Toes],baseline=new double[Toes];
        readonly double[] prediction=new double[Toes];
        readonly GripPulseProfile profile=new GripPulseProfile();
        GripForecast.Fit changes,blend;
        Trial issued;
        int filled;
        double mass;

        // The entire fit, including the provisional score from the last
        // delivery, is local to this continuous support. If the boundary
        // is replaced, nothing from it can survive into the next grip.
        internal void Clear(){
            filled=0;mass=0;profile.Clear();
            changes=blend=default(GripForecast.Fit);
        }

        internal void Issue(double[] pads,double[] estimate,int[] pulses){
            issued=new Trial{Prior=changes.Examples,Weights=blend.Solve(preferBaseline:true)};
            changes.SolveChanges(out issued.Last,out issued.Previous);
            mass=GripForecast.Fit.Retain*mass+1;
            double sum=0;
            for(int i=0;i<Toes;i++){
                double share=GripRelay.Share(pads,i);
                previous[i]=filled<2?0:last[i];
                last[i]=filled==0?0:share-current[i];
                current[i]=share;
                baseline[i]=estimate[i];
                mean[i]=filled==0?share:mean[i]+(share-mean[i])/mass;
                trend[i]=Math.Max(0,share+issued.Last*last[i]+issued.Previous*previous[i]);
                sum+=trend[i];
            }
            if(filled<3)filled++;
            // Both changes have zero sum. Clipping can only add mass.
            var w=issued.Weights;
            for(int i=0;i<Toes;i++){
                trend[i]/=sum;
                prediction[i]=w.Hold*baseline[i]+w.Fast*trend[i]+w.Slow*mean[i];
                if(i<Toes/2)issued.FirstFoot+=prediction[i];
            }
            profile.Issue(pulses,prediction);
        }

        internal double Estimate(int toe){return profile.Estimate(toe);}

        internal Trial Score(double[] pads){
            var t=issued;
            t.Profile=profile.Score(pads);
            var step=new GripForecast.Fit();var compared=new GripForecast.Fit();
            for(int i=0;i<Toes;i++){
                double y=GripRelay.Share(pads,i);
                t.Error+=.5*Math.Abs(y-prediction[i]);
                t.MeanError+=.5*Math.Abs(y-mean[i]);
                t.TrendError+=.5*Math.Abs(y-trend[i]);
                if(filled<3)continue;
                step.Include(last[i],previous[i],y-current[i]);
                compared.Include(trend[i]-baseline[i],mean[i]-baseline[i],y-baseline[i]);
            }
            // Compare only predictions frozen before this observation.
            // These weights first become available at the following issue.
            changes.Learn(step);
            blend.Learn(compared);
            return t;
        }
    }
}
