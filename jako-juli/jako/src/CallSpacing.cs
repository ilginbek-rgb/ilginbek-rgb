using System;

namespace Tunek
{
    internal sealed partial class CallShift
    {
        internal struct TimingTrial {
            internal long Prior;
            internal double Contrast,Share,CandidateError,Error;
        }

        // Two intervals already complete at issue. No duration or
        // onset from the sound being predicted enters this comparison.
        internal sealed partial class SpacingMemory
        {
            const double Ridge=.1;
            partial struct Row {
                internal double Mass,Sum,Square,Third,Fourth;
                double duration,duration2,durationX,durationXX;
                double magnitude,magnitudeX,magnitudeXX,magnitudeD;
                double fill,fill2,fillX,fillXX,fillD,fillA;
                internal bool Slopes(double x,out double mean,out double mean2,out double linear,out double quadratic){
                    mean=mean2=linear=quadratic=0;
                    if(Mass<=0)return false;
                    mean=Sum/Mass;mean2=Square/Mass;
                    double variance=Square-mean*Sum;
                    if(variance<=1e-12*Mass)return false;
                    // Scale the ridge by Var(x²)/Var(x) for a uniform
                    // reference on [-1,1]. No reference tempo is needed.
                    double a=variance+Ridge,b=Fourth-mean2*Square+Ridge*4/15;
                    double c=Third-mean*Square,det=a*b-c*c;
                    linear=((x-mean)*b-(x*x-mean2)*c)/det;
                    quadratic=((x*x-mean2)*a-(x-mean)*c)/det;
                    return true;
                }
                internal void Fade(){
                    Mass*=Retain;Sum*=Retain;Square*=Retain;Third*=Retain;Fourth*=Retain;
                    FadeLengths();
                    fill*=Retain;fill2*=Retain;fillX*=Retain;fillXX*=Retain;fillD*=Retain;fillA*=Retain;
                }
                internal void Include(double w,double x,double length,double fraction){
                    Mass+=w;Sum+=w*x;Square+=w*x*x;Third+=w*x*x*x;Fourth+=w*x*x*x*x;
                    AddLength(w,x,length);
                    double v=w*fraction;
                    fill+=v;fill2+=v*fraction;fillX+=v*x;fillXX+=v*x*x;
                    fillD+=v*length;fillA+=v*Math.Abs(length);
                }
            }
            readonly Row[] moments=new Row[Parts*Offsets];
            readonly double[] moves=new double[Parts*Offsets*Offsets],timed=new double[Parts*Offsets*Offsets];
            readonly double[] curvature=new double[Parts*Offsets*Offsets];
            readonly double[] original=new double[Size],correction=new double[Size];
            Gate blend;
            TimingTrial issued;
            bool pending;
            internal long Observations {get;private set;}

            internal void Interrupt(){
                pending=false;ForgetLength();
                Array.Clear(original,0,Size);Array.Clear(correction,0,Size);
            }

            internal void Issue(double[] first,double[] middle,double[] baseline,double before,double recent,
                double length=0,double fraction=0){
                pending=true;BeginLength(length,fraction);
                double x=(recent-before)/(recent+before);
                issued=new TimingTrial{Prior=Observations,Contrast=x,Share=blend.Share};
                if(Observations==0)return;
                Array.Copy(baseline,original,Size);
                Array.Clear(correction,0,Size);
                for(int p=0;p<Parts;p++){
                    int start=p*Bands;
                    double included=0;
                    bool changed=false;
                    for(int i=0;i<Bands;i++)for(int j=0;j<Bands;j++){
                        double pair=first[start+i]*middle[start+j];
                        if(pair==0)continue;
                        int index=p*Offsets+Zero+j-i;
                        double mean,mean2,slope,curve;
                        LengthCorrection(start,j,index,pair,x);
                        FillCorrection(start,j,index,pair,x);
                        if(!moments[index].Slopes(x,out mean,out mean2,out slope,out curve))continue;
                        for(int k=0;k<Bands;k++){
                            int q=index*Offsets+Zero+k-j;
                            double delta=pair*(slope*(timed[q]-mean*moves[q])+
                                curve*(curvature[q]-mean2*moves[q]));
                            correction[start+k]+=delta;included+=delta;
                            changed|=delta!=0;
                        }
                    }
                    if(!changed)continue;
                    // Across all offsets the correction sums to zero.
                    // Return any out-of-range difference to the original
                    // distribution before rectifying and normalizing.
                    double total=0;
                    for(int k=start;k<start+Bands;k++){
                        double value=Math.Max(0,original[k]*(1-included)+correction[k]);
                        correction[k]=value;total+=value;
                    }
                    for(int k=start;k<start+Bands;k++)correction[k]=correction[k]/total-original[k];
                }
                FinishLengthPrediction();
            }

            void Learn(double[] first,double[] middle,double[] end){
                double x=issued.Contrast;
                for(int i=0;i<moments.Length;i++)moments[i].Fade();
                for(int i=0;i<moves.Length;i++){
                    moves[i]*=Retain;timed[i]*=Retain;curvature[i]*=Retain;
                    byLength[i]*=Retain;byMagnitude[i]*=Retain;byFill[i]*=Retain;
                }
                for(int p=0;p<Parts;p++){
                    int start=p*Bands;
                    for(int i=0;i<Bands;i++)for(int j=0;j<Bands;j++){
                        double pair=first[start+i]*middle[start+j];
                        if(pair==0)continue;
                        int index=p*Offsets+Zero+j-i;
                        moments[index].Include(pair,x,lengthTrial.Contrast,fillTrial.Contrast);
                        for(int k=0;k<Bands;k++){
                            int q=index*Offsets+Zero+k-j;
                            double vote=pair*end[start+k];
                            moves[q]+=vote;timed[q]+=x*vote;curvature[q]+=x*x*vote;
                            byLength[q]+=lengthTrial.Contrast*vote;
                            byMagnitude[q]+=magnitudeTrial.Contrast*vote;
                            byFill[q]+=fillTrial.Contrast*vote;
                        }
                    }
                }
                if(Observations<long.MaxValue)Observations++;
            }

            internal TimingTrial? Complete(double[] first,double[] middle,double[] end){
                if(!pending)return null;
                pending=false;
                var t=issued;
                if(t.Prior>0){
                    double xx=0,xy=0;
                    for(int k=0;k<Size;k++){
                        double y=end[k]-original[k],d=correction[k];
                        t.CandidateError+=Math.Abs(y-d)/(2*Parts);
                        t.Error+=Math.Abs(y-t.Share*d)/(2*Parts);
                        xx+=d*d;xy+=y*d;
                    }
                    blend.Observe(xx,xy);
                    ScoreLength(end);
                }
                Learn(first,middle,end);
                return t.Prior==0?(TimingTrial?)null:t;
            }
        }
    }
}
