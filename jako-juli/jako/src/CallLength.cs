using System;

namespace Tunek
{
    internal sealed partial class CallShift
    {
        internal sealed partial class SpacingMemory
        {
            // Clip boundaries can include padding. Compare the lengths
            // of two finished clips, never that of the predicted clip.
            // Signed change and its magnitude share the same second moment.
            struct LengthFit {
                internal double Constant,Linear,Quadratic,Direction,Energy,Factor;
                internal double Expected(double x,double d){
                    return Constant+x*(Linear+x*Quadratic)+Direction*d;
                }
            }
            partial struct Row {
                // All accumulated fields are declared together in CallSpacing.
                internal void FadeLengths(){
                    duration*=Retain;duration2*=Retain;durationX*=Retain;durationXX*=Retain;
                    magnitude*=Retain;magnitudeX*=Retain;magnitudeXX*=Retain;magnitudeD*=Retain;
                }
                internal void AddLength(double w,double x,double d){
                    duration+=w*d;duration2+=w*d*d;durationX+=w*d*x;durationXX+=w*d*x*x;
                    double a=w*Math.Abs(d);
                    magnitude+=a;magnitudeX+=a*x;magnitudeXX+=a*x*x;magnitudeD+=a*d;
                }

                // Project d or |d| onto 1, x, x² by centring and
                // orthogonalizing x² against x. A deficient column is
                // harmless if the query obeys the same constraint.
                bool Project(double x,double y,double yx,double yxx,out LengthFit fit){
                    fit=default(LengthFit);
                    if(Mass<=0)return false;
                    double u=Sum/Mass,v=Square/Mass,z=y/Mass;
                    double a=Square-u*Sum,b=Fourth-v*Square,c=Third-u*Square;
                    double p=yx-z*Sum,q=yxx-z*Square;
                    double remaining=duration2-z*y;
                    const double tolerance=1e-10;
                    if(a>tolerance*Mass){
                        double slope=c/a;
                        fit.Linear=p/a;remaining-=fit.Linear*p;
                        b-=slope*c;q-=slope*p;
                        if(b>tolerance*Mass){
                            fit.Quadratic=q/b;remaining-=fit.Quadratic*q;
                            fit.Linear-=fit.Quadratic*slope;
                        }else if(Math.Abs(x*x-v-slope*(x-u))>1e-5)return false;
                    }else if(Math.Abs(x-u)>1e-5)return false;
                    if(!(remaining>1e-9*Mass))return false;
                    fit.Constant=z-fit.Linear*u-fit.Quadratic*v;
                    fit.Energy=remaining;
                    return true;
                }
                internal bool LengthResidual(double x,double d,out LengthFit fit){
                    if(!Project(x,duration,durationX,durationXX,out fit))return false;
                    double expected=fit.Expected(x,d);
                    if(!(Math.Abs(expected)<=1+1e-9))return false;
                    fit.Factor=(d-expected)/(Ridge+fit.Energy);
                    return true;
                }
                internal bool MagnitudeResidual(double x,double d,LengthFit signed,out LengthFit fit){
                    if(!Project(x,magnitude,magnitudeX,magnitudeXX,out fit))return false;
                    // Remove the signed contrast after onset timing.
                    // Two distinct d values cannot identify another slope.
                    double dot=magnitudeD-signed.Constant*magnitude-signed.Linear*magnitudeX-
                        signed.Quadratic*magnitudeXX;
                    fit.Direction=dot/signed.Energy;
                    fit.Energy-=fit.Direction*dot;
                    if(!(fit.Energy>1e-9*Mass))return false;
                    fit.Constant-=fit.Direction*signed.Constant;
                    fit.Linear-=fit.Direction*signed.Linear;
                    fit.Quadratic-=fit.Direction*signed.Quadratic;
                    double expected=fit.Expected(x,d);
                    if(!(expected>=-1e-9&&expected<=1+1e-9))return false;
                    fit.Factor=(Math.Abs(d)-expected)/(Ridge+fit.Energy);
                    return true;
                }
            }

            readonly double[] byLength=new double[Parts*Offsets*Offsets],byMagnitude=new double[Parts*Offsets*Offsets];
            readonly double[] lengthDelta=new double[Size],magnitudeDelta=new double[Size];
            Gate durationGate,magnitudeGate;
            TimingTrial lengthTrial,magnitudeTrial;
            bool supported,independent;
            internal TimingTrial? Duration {get;private set;}
            internal TimingTrial? Magnitude {get;private set;}

            void ForgetLength(){
                ForgetFill();
                Duration=Magnitude=null;supported=independent=false;
                lengthTrial=magnitudeTrial=default(TimingTrial);
                Array.Clear(lengthDelta,0,Size);Array.Clear(magnitudeDelta,0,Size);
            }
            void BeginLength(double d,double fraction){
                ForgetLength();
                fillTrial=new TimingTrial{Prior=Observations,Contrast=fraction,Share=fillGate.Share};
                lengthTrial=new TimingTrial{Prior=Observations,Contrast=d,Share=durationGate.Share};
                magnitudeTrial=new TimingTrial{Prior=Observations,Contrast=Math.Abs(d),Share=magnitudeGate.Share};
            }
            void LengthCorrection(int start,int j,int index,double pair,double x){
                LengthFit signed,size;
                if(!moments[index].LengthResidual(x,lengthTrial.Contrast,out signed))return;
                supported=true;
                bool extra=moments[index].MagnitudeResidual(x,lengthTrial.Contrast,signed,out size);
                independent|=extra;
                for(int k=0;k<Bands;k++){
                    int q=index*Offsets+Zero+k-j;
                    double residual=byLength[q]-signed.Constant*moves[q]-signed.Linear*timed[q]-signed.Quadratic*curvature[q];
                    lengthDelta[start+k]+=pair*signed.Factor*residual;
                    if(!extra)continue;
                    double remaining=byMagnitude[q]-size.Constant*moves[q]-size.Linear*timed[q]-
                        size.Quadratic*curvature[q]-size.Direction*byLength[q];
                    magnitudeDelta[start+k]+=pair*size.Factor*remaining;
                }
            }
            enum Stage { Direction, Magnitude, Fill }
            double BeforeLength(int k,Stage stage){
                double timed=original[k]+issued.Share*correction[k];
                if(stage==Stage.Direction)return timed;
                double signed=timed+lengthTrial.Share*lengthDelta[k];
                return stage==Stage.Magnitude?signed:signed+magnitudeTrial.Share*magnitudeDelta[k];
            }
            void FinishLengthPrediction(){
                if(supported)NormalizeLength(lengthDelta,Stage.Direction);
                if(independent)NormalizeLength(magnitudeDelta,Stage.Magnitude);
                if(hasFill)NormalizeLength(fillDelta,Stage.Fill);
            }
            // Give missing offsets to the frozen preceding forecast.
            // Rectify and normalize each third before weighting it.
            void NormalizeLength(double[] delta,Stage stage){
                for(int p=0;p<Size;p+=Bands){
                    double included=0,total=0;
                    for(int k=p;k<p+Bands;k++)included+=delta[k];
                    for(int k=p;k<p+Bands;k++){
                        delta[k]=Math.Max(0,BeforeLength(k,stage)*(1-included)+delta[k]);
                        total+=delta[k];
                    }
                    for(int k=p;k<p+Bands;k++)delta[k]=delta[k]/total-BeforeLength(k,stage);
                }
            }
            void ScoreLength(double[] end){
                Duration=ScoreDelta(end,lengthDelta,Stage.Direction,supported,lengthTrial,ref durationGate);
                Magnitude=ScoreDelta(end,magnitudeDelta,Stage.Magnitude,independent,magnitudeTrial,ref magnitudeGate);
                Fill=ScoreDelta(end,fillDelta,Stage.Fill,hasFill,fillTrial,ref fillGate);
            }
            TimingTrial? ScoreDelta(double[] end,double[] delta,Stage stage,bool use,TimingTrial trial,ref Gate gate){
                double power=0,cross=0;
                if(use){
                    for(int k=0;k<Size;k++){
                        double error=end[k]-BeforeLength(k,stage),d=delta[k];
                        trial.CandidateError+=Math.Abs(error-d)/(2*Parts);
                        trial.Error+=Math.Abs(error-trial.Share*d)/(2*Parts);
                        power+=d*d;cross+=error*d;
                    }
                }
                // Weights were fixed on issue. Age each set of errors
                // once, including trials with no independent correction.
                gate.Observe(power,cross);
                return use?(TimingTrial?)trial:null;
            }
        }
    }
}
