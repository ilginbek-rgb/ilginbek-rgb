using System;

namespace Tunek
{
    internal sealed partial class CallShift
    {
        internal sealed partial class SpacingMemory
        {
            // For clips A, B predicting C, the fraction is length(A)
            // divided by onset(B) - onset(A). Clip padding counts too.
            // Different band pairs can query the same incoming offset.
            struct FillFit {
                internal bool Ready,Supported;
                internal double Constant,Linear,Quadratic,Direction,Magnitude,Factor;
            }
            partial struct Row {
                internal FillFit ProjectFill(double x,double d,double f,double[,] g){
                    var fit=new FillFit{Ready=true};
                    if(Mass<=0||fill2-fill*fill/Mass<=1e-9*Mass)return fit;
                    // Upper triangle of the weighted Gram matrix of
                    // 1, x, x², d, |d|, f. The last column is the query.
                    // It undergoes the same subtractions but has no vote.
                    g[0,0]=Mass;g[0,1]=Sum;g[0,2]=Square;g[0,3]=duration;g[0,4]=magnitude;g[0,5]=fill;g[0,6]=1;
                    g[1,1]=Square;g[1,2]=Third;g[1,3]=durationX;g[1,4]=magnitudeX;g[1,5]=fillX;g[1,6]=x;
                    g[2,2]=Fourth;g[2,3]=durationXX;g[2,4]=magnitudeXX;g[2,5]=fillXX;g[2,6]=x*x;
                    g[3,3]=duration2;g[3,4]=magnitudeD;g[3,5]=fillD;g[3,6]=d;
                    g[4,4]=duration2;g[4,5]=fillA;g[4,6]=Math.Abs(d);
                    g[5,5]=fill2;g[5,6]=f;
                    // A fixed tempo or two equal lengths do not rule out
                    // variation in f. Drop dependent columns only when
                    // the query respects the same dependency.
                    double tolerance=1e-10*Mass;
                    for(int i=0;i<5;i++){
                        if(g[i,i]<=tolerance){
                            if(Math.Abs(g[i,6])>1e-5)return fit;
                            continue;
                        }
                        for(int j=i+1;j<=5;j++){
                            double slope=g[i,j]/g[i,i];
                            for(int k=j;k<=6;k++)g[j,k]-=slope*g[i,k];
                        }
                    }
                    double expected=f-g[5,6];
                    if(!(g[5,5]>1e-9*Mass&&expected>=-1e-9&&expected<=1+1e-9))return fit;
                    // Back-substitute into the last training column to
                    // recover the projection in the original coordinates.
                    for(int i=4;i>=0;i--){
                        if(g[i,i]<=tolerance){g[i,5]=0;continue;}
                        for(int j=i+1;j<5;j++)g[i,5]-=g[i,j]*g[j,5];
                        g[i,5]/=g[i,i];
                    }
                    fit.Constant=g[0,5];fit.Linear=g[1,5];fit.Quadratic=g[2,5];
                    fit.Direction=g[3,5];fit.Magnitude=g[4,5];
                    fit.Factor=g[5,6]/(Ridge+g[5,5]);fit.Supported=true;
                    return fit;
                }
            }

            readonly double[] byFill=new double[Parts*Offsets*Offsets],fillDelta=new double[Size];
            readonly FillFit[] fits=new FillFit[Parts*Offsets];
            readonly double[,] gram=new double[6,7];
            Gate fillGate;
            TimingTrial fillTrial;
            bool hasFill;
            internal TimingTrial? Fill {get;private set;}

            void ForgetFill(){
                Fill=null;hasFill=false;fillTrial=default(TimingTrial);
                Array.Clear(fits,0,fits.Length);Array.Clear(fillDelta,0,Size);
            }
            void FillCorrection(int start,int j,int index,double pair,double x){
                if(!fits[index].Ready)
                    fits[index]=moments[index].ProjectFill(x,lengthTrial.Contrast,fillTrial.Contrast,gram);
                var fit=fits[index];
                if(!fit.Supported)return;
                hasFill=true;
                for(int k=0;k<Bands;k++){
                    int q=index*Offsets+Zero+k-j;
                    double residual=byFill[q]-fit.Constant*moves[q]-fit.Linear*timed[q]-
                        fit.Quadratic*curvature[q]-fit.Direction*byLength[q]-fit.Magnitude*byMagnitude[q];
                    fillDelta[start+k]+=pair*fit.Factor*residual;
                }
            }
        }
    }
}
