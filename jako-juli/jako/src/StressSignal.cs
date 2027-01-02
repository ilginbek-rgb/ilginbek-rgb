using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        // Within one selected sensory channel, does the stronger of the
        // two existing auditory inputs help predict the later stress step?
        // The channel itself need not be auditory. No input identifiers,
        // sounds or words are retained. The model sees only the allocation
        // already made by StressWindow at the second reading.
        sealed class SignalFit {
            const int Source=3,Target=4,N=5;
            readonly double[] mean=new double[N],delta=new double[N];
            readonly double[,] sums=new double[N,N],work=new double[N,N];
            double sound,word,soundSquares,wordSquares;
            Errors errors;
            double products;

            void Input(double level,double first,double rise,double last){
                delta[0]=level-mean[0];
                delta[1]=Math.Abs(rise)-mean[1];
                delta[2]=first-Math.Abs(rise)-mean[2];
                delta[Source]=(rise<0?1:0)-mean[Source];
                delta[Target]=last-mean[Target];
            }
            internal Forecast? Predict(double level,double first,double rise){
                if(!Ready(sound,soundSquares)||!Ready(word,wordSquares))return null;
                Input(level,first,rise,0);
                Array.Copy(sums,work,sums.Length);
                // Residualize both the source indicator and outcome on
                // initial level, size of auditory rise and the remainder
                // of step 1->2. The remainder can duplicate the level.
                double mass=sound+word;
                for(int k=0;k<Source;k++){
                    double floor=1e-20*mass+1e-10*sums[k,k];
                    if(work[k,k]<=floor){
                        // No support for a new independent direction.
                        if(delta[k]*delta[k]*mass>64*floor)return null;
                        continue;
                    }
                    for(int i=k+1;i<N;i++){
                        double slope=work[k,i]/work[k,k];
                        delta[i]-=slope*delta[k];
                        for(int j=k+1;j<N;j++)work[i,j]-=slope*work[k,j];
                    }
                }
                double power=work[Source,Source];
                if(power<=1e-10*mass)return null;
                double baseline=-delta[Target];
                double extra=delta[Source]*work[Source,Target]/(1+power);
                double a=BoundChange(baseline),b=BoundChange(baseline+extra);
                bool ready=Ready(errors.Mass,errors.Squares);
                // Discount a noisy covariance by one weighted standard error.
                // This is a conservative mixing heuristic, not a significance test.
                double share=0;
                if(ready){
                    double meanProduct=errors.Cross/errors.Mass;
                    double spread=Math.Max(0,products/errors.Mass-meanProduct*meanProduct);
                    double margin=Math.Sqrt(spread*errors.Squares);
                    share=Life.Unit((errors.Cross-margin)/(errors.Power+1e-12*errors.Mass));
                }
                return new Forecast{Start=a,WithCue=b,Share=share,Adaptive=a+share*(b-a),Comparable=ready,
                    StartError=ready?Math.Sqrt(errors.Base/errors.Mass):0,
                    AdaptiveError=ready?Math.Sqrt(errors.Learned/errors.Mass):0};
            }
            internal void Add(double level,double first,double rise,double last,double w,Forecast? before){
                Input(level,first,rise,last);
                double old=Keep*(sound+word),fraction=w/(old+w);
                for(int i=0;i<N;i++){
                    mean[i]+=fraction*delta[i];
                    for(int j=0;j<N;j++)
                        sums[i,j]=Keep*sums[i,j]+old*fraction*delta[i]*delta[j];
                }
                sound=Keep*sound+(rise>0?w:0);word=Keep*word+(rise<0?w:0);
                soundSquares=Keep*Keep*soundSquares+(rise>0?w*w:0);
                wordSquares=Keep*Keep*wordSquares+(rise<0?w*w:0);
                products*=Keep;
                if(before.HasValue){
                    var p=before.Value;
                    double product=(p.WithCue-p.Start)*(last-p.Start);
                    products+=w*product*product;
                }
                errors.Add(before,last,w);
            }
        }

        // Separate eligibility clock per channel. A quiet or tied signal
        // cannot supply either a positive or a negative source example.
        readonly SignalFit[] signals=new SignalFit[SensoryCircuit.Channels];
        double signedRise;
        internal Forecast? PendingSignal {get;private set;}
        void FreezeSignal(double rise){
            if(!(Math.Abs(rise)>0&&Math.Abs(rise)<=1))return;
            signedRise=rise;
            var model=signals[cue];
            if(model!=null)PendingSignal=model.Predict(initial,firstChange,rise);
        }
        void ConfirmSignal(double change){
            if(signedRise==0)return;
            if(signals[cue]==null)signals[cue]=new SignalFit();
            signals[cue].Add(initial,firstChange,signedRise,change,weight,PendingSignal);
        }
        void CancelSignal(){signedRise=0;PendingSignal=null;}
    }
}
