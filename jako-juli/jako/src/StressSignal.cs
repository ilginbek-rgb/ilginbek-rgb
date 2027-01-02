using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        // Within one selected sensory channel, does the stronger of the
        // two existing auditory inputs help predict the later stress step?
        // The channel itself need not be auditory. No input identifiers,
        // sounds or words are retained. Only the internal alert and the
        // rise attributed by StressWindow at the second reading enter.
        // A body-only prediction can still be supported in a band
        // where the two auditory inputs have never traded places.
        internal struct PeakForecast {
            internal double Body;
            internal Forecast? Source,Blend;
            internal double Local {get{return Source.HasValue?Source.Value.Adaptive:Body;}}
        }

        sealed class SignalFit {
            const int Source=3,Target=4,N=5;
            sealed class Band {
                internal readonly double[] Mean=new double[N];
                internal double Sound,Word,SoundSquares,WordSquares;
                internal double Mass {get{return Sound+Word;}}
                internal bool Mixed {get{return Ready(Sound,SoundSquares)&&Ready(Word,WordSquares);}}
                internal void Advance(double rise,double weight){
                    Sound=Keep*Sound+(rise>0?weight:0);Word=Keep*Word+(rise<0?weight:0);
                    SoundSquares=Keep*Keep*SoundSquares+(rise>0?weight*weight:0);
                    WordSquares=Keep*Keep*WordSquares+(rise<0?weight*weight:0);
                }
            }

            // One band reproduces the pooled model. With seven bands
            // each has its own intercept. Only within-band deviations
            // enter the shared slopes. Age all bands on the same clock.
            readonly Band[] bands;
            readonly double[] delta=new double[N];
            readonly double[,] sums=new double[N,N],work=new double[N,N];
            double mass;
            Errors errors;
            double products;

            internal SignalFit(int count){bands=new Band[count];}
            void Input(double[] mean,double level,double first,double rise,double last){
                delta[0]=level-mean[0];
                delta[1]=Math.Abs(rise)-mean[1];
                delta[2]=first-Math.Abs(rise)-mean[2];
                delta[Source]=(rise<0?1:0)-mean[Source];
                delta[Target]=last-mean[Target];
            }
            internal PeakForecast? Predict(int index,double level,double first,double rise){
                var band=bands[index];
                if(band==null||!Ready(band.Mass,band.SoundSquares+band.WordSquares))return null;
                Input(band.Mean,level,first,rise,0);
                Array.Copy(sums,work,sums.Length);
                // Residualize both the source indicator and outcome on
                // initial level, size of auditory rise and the remainder
                // of step 1->2. The remainder can duplicate the level.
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
                double baseline=-delta[Target];
                var result=new PeakForecast{Body=BoundChange(baseline)};
                if(!band.Mixed||power<=1e-10*mass)return result;
                double extra=delta[Source]*work[Source,Target]/(1+power);
                double a=result.Body,b=BoundChange(baseline+extra);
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
                result.Source=new Forecast{Start=a,WithCue=b,Share=share,Adaptive=a+share*(b-a),Comparable=ready,
                    StartError=ready?Math.Sqrt(errors.Base/errors.Mass):0,
                    AdaptiveError=ready?Math.Sqrt(errors.Learned/errors.Mass):0};
                return result;
            }
            internal void Add(int index,double level,double first,double rise,double last,double w,Forecast? before){
                if(bands[index]==null)bands[index]=new Band();
                var band=bands[index];var mean=band.Mean;
                Input(mean,level,first,rise,last);
                double old=Keep*band.Mass,fraction=w/(old+w);
                for(int i=0;i<N;i++){
                    mean[i]+=fraction*delta[i];
                    for(int j=0;j<N;j++)
                        sums[i,j]=Keep*sums[i,j]+old*fraction*delta[i]*delta[j];
                }
                mass=0;
                foreach(var group in bands)if(group!=null){
                    group.Advance(rise,group==band?w:0);
                    mass+=group.Mass;
                }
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
        readonly SignalFit[] peaks=new SignalFit[SensoryCircuit.Channels];
        readonly Errors[] peakScores=new Errors[SensoryCircuit.Channels];
        double signedRise,signalPeak;
        internal Forecast? PendingSignal {get;private set;}
        internal PeakForecast? PendingPeak {get;private set;}
        // The life equation gives a positive rise only above .65.
        // Width .05, lower boundary included. The final band includes 1.
        static int PeakIndex(double peak){
            // Compare the stored value directly. Multiplying by 20
            // can round a peak one representable step below a boundary up.
            if(peak<.8)return peak<.7?0:peak<.75?1:2;
            return peak<.85?3:peak<.9?4:peak<.95?5:6;
        }
        void FreezeSignal(double rise,double peak){
            if(!(Math.Abs(rise)>0&&Math.Abs(rise)<=1))return;
            signedRise=rise;
            var model=signals[cue];
            if(model!=null)PendingSignal=model.Predict(0,initial,firstChange,rise).GetValueOrDefault().Source;
            if(!(peak>.65&&peak<=1))return;
            signalPeak=peak;
            if(peaks[cue]==null)return;
            var next=peaks[cue].Predict(PeakIndex(peak),initial,firstChange,rise);
            if(!next.HasValue)return;
            var p=next.Value;
            if(PendingSignal.HasValue&&PendingSignal.Value.Comparable){
                // Compare only forecasts made on the same examples.
                // Sparse bands can lose a genuine association shared
                // across levels. Estimate a mixture from earlier errors.
                double start=PendingSignal.Value.Adaptive;
                var e=peakScores[cue];
                bool ready=Ready(e.Mass,e.Squares);
                double ridge=1e-12*e.Mass;
                double share=ready?Life.Unit((e.Cross+.5*ridge)/(e.Power+ridge)):.5;
                p.Blend=new Forecast{Start=start,WithCue=p.Local,Share=share,
                    Adaptive=start+share*(p.Local-start),Comparable=ready,
                    StartError=ready?Math.Sqrt(e.Base/e.Mass):0,
                    AdaptiveError=ready?Math.Sqrt(e.Learned/e.Mass):0};
            }
            PendingPeak=p;
        }
        void ConfirmSignal(double change){
            if(signedRise==0)return;
            if(signals[cue]==null)signals[cue]=new SignalFit(1);
            signals[cue].Add(0,initial,firstChange,signedRise,change,weight,PendingSignal);
            if(signalPeak==0)return;
            peakScores[cue].Add(PendingPeak.GetValueOrDefault().Blend,change,weight);
            if(peaks[cue]==null)peaks[cue]=new SignalFit(7);
            peaks[cue].Add(PeakIndex(signalPeak),initial,firstChange,signedRise,change,weight,
                PendingPeak.GetValueOrDefault().Source);
        }
        void CancelPeak(){signalPeak=0;PendingPeak=null;}
        void CancelSignal(){signedRise=0;PendingSignal=null;CancelPeak();}
    }
}
