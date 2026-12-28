using System;
using System.Xml.Serialization;

namespace Tunek
{
    // Frozen during loading, before the first quiet interval. Only the two
    // contact measurements enter the prediction. The receptor outcome does
    // not become a training example until the whole encounter is complete.
    internal struct FeatherForecast
    {
        internal double Broad,Value,Alternative;
        internal bool Compared;
    }

    public sealed class FeatherResponse
    {
        const int Inputs=5,Size=(Inputs+1)*(Inputs+2)/2;
        [XmlAttribute] public double Mass;
        [XmlAttribute] public double[] Products=new double[Size];
        public ContactConfidence Confidence;
        public ContactCalibration Calibration;
        // A single discrepancy can make a prediction about the next
        // independent contact. This comparison never crosses a session.
        double[] previous;
        double discrepancy,certainty;
        internal void Interrupt(){previous=null;}

        static double Bound(double value){return Math.Max(-1,Math.Min(1,value));}
        static double[] Signals(double hold,double slip,double outcome){
            // Stagger sensitivity around the original slide channel. The
            // amplitudes and signs are estimated separately on each wing.
            var x=new double[Inputs+1];
            x[0]=hold;x[Inputs]=outcome;
            double width=.05/4;
            for(int i=1;i<Inputs;i++,width*=4)x[i]=1-Math.Exp(-slip/width);
            return x;
        }
        static int At(int row,int column){return row*(row+1)/2+column;}
        // Packed lower triangle of the joint second moments. Factor only
        // the input block for prediction, and the full matrix for validation.
        bool Factor(double[] lower,int count,double ridge){
            for(int i=0;i<count;i++)for(int j=0;j<=i;j++){
                double v=Products[At(i,j)];
                for(int k=0;k<j;k++)v-=lower[At(i,k)]*lower[At(j,k)];
                if(i==j){
                    if(!(v+ridge>0))return false;
                    lower[At(i,i)]=Math.Sqrt(v+ridge);
                }else lower[At(i,j)]=v/lower[At(j,j)];
            }
            return true;
        }
        internal void Forecast(double hold,double slip,ref FeatherForecast trial){
            if(Mass<3)return;
            var lower=new double[Size];
            if(!Factor(lower,Inputs,.001))return;
            var x=Signals(hold,slip,0);
            double leverage=0,estimate=0;
            // Solve the two triangular systems together. The final row is
            // scratch space for the projected outcome correlation.
            for(int i=0;i<Inputs;i++){
                double z=Products[At(Inputs,i)];
                for(int j=0;j<i;j++){
                    x[i]-=lower[At(i,j)]*x[j];
                    z-=lower[At(i,j)]*lower[At(Inputs,j)];
                }
                x[i]/=lower[At(i,i)];
                lower[At(Inputs,i)]=z/lower[At(i,i)];
                leverage+=x[i]*x[i];
                estimate+=x[i]*lower[At(Inputs,i)];
            }
            // Large leverage signals an untested combination, for instance
            // a sliding contact after only stationary pressure.
            if(leverage>1)return;
            trial.Compared=true;trial.Alternative=Bound(estimate);
            if(Confidence==null)return;
            double weight=Confidence.Influence*(1-Calibration.Discount);
            trial.Value+=weight*(trial.Alternative-trial.Value);
        }
        internal void Learn(double hold,double slip,FeatherForecast trial,double signal,double confidence){
            double value=Bound(signal);
            var x=Signals(hold,slip,value);
            double weight=confidence,change=0;
            if(trial.Compared){
                if(Confidence==null){Confidence=new ContactConfidence();Calibration=new ContactCalibration();}
                double baseline=Bound(trial.Broad);
                double a=baseline-value,b=trial.Alternative-value;
                double scatter=.0001+.04*Products[At(Inputs,Inputs)]/Mass;
                if(previous!=null){
                    double cross=0,prior=.001,current=.001;
                    for(int i=0;i<Inputs;i++){
                        cross+=x[i]*previous[i];
                        prior+=previous[i]*previous[i];current+=x[i]*x[i];
                    }
                    double miss=b-discrepancy*cross/prior;
                    change=certainty*cross*cross/(prior*current)*
                        Math.Max(0,(b*b-miss*miss)/(scatter+b*b+miss*miss));
                }
                previous=x;discrepancy=b;certainty=confidence;
                // Bound an isolated surprise in an established response.
                // Always score the full measured miss, even when its
                // influence on the weights is reduced.
                double limit=Math.Sqrt(scatter/(scatter+b*b));
                weight*=1-Confidence.Influence*(1-change)*(1-limit);
                double scale=.0001+a*a+b*b;
                Confidence.Score(.04*confidence,a*a/scale,b*b/scale);
                Calibration.Observe(.16*confidence,.5*(trial.Alternative-baseline),.5*(value-baseline));
            }else Interrupt();
            // One update, regardless of the duration or rate of contact.
            // Uncertain endpoints carry less weight even in the decay term.
            double keep=1-(.05+.3*change)*weight;
            Mass=keep*Mass+weight;
            for(int i=0;i<=Inputs;i++)for(int j=0;j<=i;j++){
                int k=At(i,j);
                Products[k]=keep*Products[k]+weight*x[i]*x[j];
            }
        }
        internal bool Valid(long bouts){
            if(!(Mass>0&&Mass<=20+1e-9&&Mass<=bouts+1e-9)||Products==null||Products.Length!=Size)return false;
            for(int i=0;i<=Inputs;i++)for(int j=0;j<=i;j++){
                double v=Products[At(i,j)];
                if(!(Math.Abs(v)<=Mass+1e-10)||v<0&&(i<Inputs||i==j))return false;
                // A broader slide channel cannot respond more than the
                // preceding one to the same non-negative displacement.
                if(i<Inputs&&j>1&&v>Products[At(i,j-1)]+1e-10)return false;
            }
            if(!Factor(new double[Size],Inputs+1,1e-9))return false;
            int n=(int)Math.Min(int.MaxValue,bouts);
            return Confidence==null?Calibration==null:n>=4&&Confidence.Positive==null&&Confidence.Negative==null&&
                Confidence.Evidence>0&&Confidence.Valid(n)&&Calibration!=null&&Calibration.Valid(n,Mass);
        }
    }
}
