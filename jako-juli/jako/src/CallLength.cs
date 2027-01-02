using System;

namespace Tunek
{
    internal sealed partial class CallShift
    {
        internal sealed partial class SpacingMemory
        {
            // Clip boundaries can include padding. Compare the lengths
            // of two finished clips, never that of the predicted clip.
            // Remove the part already predictable from the two onset
            // intervals, separately for each phase and incoming shift.
            partial struct Row {
                internal void FadeLengths(){
                    duration*=Retain;duration2*=Retain;durationX*=Retain;durationXX*=Retain;
                }
                internal void AddLength(double w,double x,double d){
                    duration+=w*d;duration2+=w*d*d;durationX+=w*d*x;durationXX+=w*d*x*x;
                }

                // Project d onto 1, x, x² by centring and orthogonalizing
                // x² against x. A deficient column is harmless if the
                // query obeys the same constraint as the history.
                internal bool LengthResidual(double x,double d,out double intercept,out double linear,
                    out double quadratic,out double factor){
                    intercept=linear=quadratic=factor=0;
                    if(Mass<=0)return false;
                    double u=Sum/Mass,v=Square/Mass,z=duration/Mass;
                    double a=Square-u*Sum,b=Fourth-v*Square,c=Third-u*Square;
                    double p=durationX-z*Sum,q=durationXX-z*Square;
                    double remaining=duration2-z*duration;
                    const double tolerance=1e-10;
                    if(a>tolerance*Mass){
                        double slope=c/a;
                        linear=p/a;remaining-=linear*p;
                        b-=slope*c;q-=slope*p;
                        if(b>tolerance*Mass){
                            quadratic=q/b;remaining-=quadratic*q;
                            linear-=quadratic*slope;
                        }else if(Math.Abs(x*x-v-slope*(x-u))>1e-5)return false;
                    }else if(Math.Abs(x-u)>1e-5)return false;
                    if(!(remaining>1e-9*Mass))return false;
                    intercept=z-linear*u-quadratic*v;
                    double expected=intercept+x*(linear+x*quadratic);
                    if(!(Math.Abs(expected)<=1+1e-9))return false;
                    factor=(d-expected)/(Ridge+remaining);
                    return true;
                }
            }

            readonly double[] byLength=new double[Parts*Offsets*Offsets];
            readonly double[] lengthDelta=new double[Size];
            Gate durationGate;
            TimingTrial lengthTrial;
            bool supported;
            internal TimingTrial? Duration {get;private set;}

            void ForgetLength(){
                Duration=null;supported=false;lengthTrial=default(TimingTrial);
                Array.Clear(lengthDelta,0,Size);
            }
            void BeginLength(double d){
                ForgetLength();
                lengthTrial=new TimingTrial{Prior=Observations,Contrast=d,Share=durationGate.Share};
            }
            void LengthCorrection(int start,int j,int index,double pair,double x){
                double a,b,c,factor;
                if(!moments[index].LengthResidual(x,lengthTrial.Contrast,out a,out b,out c,out factor))return;
                supported=true;
                for(int k=0;k<Bands;k++){
                    int q=index*Offsets+Zero+k-j;
                    double residual=byLength[q]-a*moves[q]-b*timed[q]-c*curvature[q];
                    lengthDelta[start+k]+=pair*factor*residual;
                }
            }
            double WithSpacing(int k){return original[k]+issued.Share*correction[k];}
            void FinishLengthPrediction(){
                if(!supported)return;
                // Give missing offsets to the frozen timing forecast.
                // Rectify and normalize each third before weighting it.
                for(int p=0;p<Size;p+=Bands){
                    double included=0,total=0;
                    for(int k=p;k<p+Bands;k++)included+=lengthDelta[k];
                    for(int k=p;k<p+Bands;k++){
                        lengthDelta[k]=Math.Max(0,WithSpacing(k)*(1-included)+lengthDelta[k]);
                        total+=lengthDelta[k];
                    }
                    for(int k=p;k<p+Bands;k++)lengthDelta[k]=lengthDelta[k]/total-WithSpacing(k);
                }
            }
            void ScoreLength(double[] end){
                double power=0,cross=0;
                if(supported){
                    for(int k=0;k<Size;k++){
                        double error=end[k]-WithSpacing(k),d=lengthDelta[k];
                        lengthTrial.CandidateError+=Math.Abs(error-d)/(2*Parts);
                        lengthTrial.Error+=Math.Abs(error-lengthTrial.Share*d)/(2*Parts);
                        power+=d*d;cross+=error*d;
                    }
                    Duration=lengthTrial;
                }
                // The gate ages once per scored sequence, even if this
                // example supplied no independent length information.
                durationGate.Observe(power,cross);
            }
        }
    }
}
