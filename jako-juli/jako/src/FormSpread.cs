using System;

namespace Tunek
{
    // At fixed colour means and centroids, a colour can lie near the
    // middle or split across the borders. On a diagonal its horizontal
    // and vertical centroids can both stay fixed while its slope changes.
    internal static class FormSpread
    {
        const int C=FormSignal.Channels;
        internal const int Width=3*C;
        internal static void Add(double[] values,int channel,double weight,double u,double v){
            double x=2*u-1,y=2*v-1;
            values[channel]+=weight*x*x;
            values[C+channel]+=weight*y*y;
            values[2*C+channel]+=weight*x*y;
        }
        // On the continuous square [-1,1]^2 the variances of x², y²
        // and xy are 4/45, 4/45 and 1/9. As with the linear terms,
        // use inverse variance. Give this more edge-sensitive, second
        // order comparison half amplitude (one quarter squared weight).
        internal static double Weight(int i){return .25*(i<2*C?11.25:9);}
        internal static bool Valid(double[] values){
            if(values==null||values.Length!=Width)return false;
            for(int k=0;k<Width;k+=C){
                double sum=0;
                for(int j=0;j<C;j++){
                    double value=values[k+j]-.5;
                    if(!(Math.Abs(value)<=(k==2*C?.5:.25)+1e-8))return false;
                    if(j<FormSignal.Bins)sum+=value;
                }
                // The ten votes partition the same visible surface.
                if(Math.Abs(sum)>1e-6)return false;
            }
            return true;
        }
    }
}
