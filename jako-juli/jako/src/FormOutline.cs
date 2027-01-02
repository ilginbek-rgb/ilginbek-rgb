namespace Tunek
{
    // Eight orthogonal, zero-mean projections of the visible footprint.
    // L and T split the patch into two equal halves on their axes.
    // X and Y contrast the outer quarters with the central half.
    // Multiplying both signs on one axis alternates its quarters.
    // Colour and the position in the frame are absent.
    internal static class FormOutline {
        internal const int Width=8;
        internal static double[] Project(int[] area,int pixels){
            var value=new double[Width];
            for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                int l=i<2?1:-1,t=j<2?1:-1;
                int x=i==0||i==3?1:-1,y=j==0||j==3?1:-1;
                int n=area[4*j+i];
                value[0]+=n*l;value[1]+=n*t;
                value[2]+=n*l*t;value[3]+=n*l*y;
                value[4]+=n*x*t;value[5]+=n*x*y;
                value[6]+=n*l*x;value[7]+=n*t*y;
            }
            // Quarter-pixel lengths give sixteen area units per pixel.
            // Normalize by the entire box, including its empty regions.
            for(int k=0;k<Width;k++)value[k]=.5+value[k]/(16.0*pixels);
            return value;
        }
        internal static double Squared(double[] a,double[] b){
            if(a==null||b==null)return 0;
            double sum=0;
            for(int k=0;k<Width;k++){
                double d=a[k]-b[k];
                sum+=d*d;
            }
            return sum;
        }
        internal static bool Valid(double[] value){
            if(value==null||value.Length!=Width)return false;
            double power=0;
            foreach(double x in value){
                if(!(x>=0&&x<=1))return false;
                power+=(x-.5)*(x-.5);
            }
            // These projections cannot carry more than the variance of
            // a binary mask. The bound also holds for a learned average.
            return power<=.25+1e-12;
        }
    }
}
