using System;

namespace Tunek
{
    // Orthogonal, zero-mean projections of the visible footprint.
    // L and T split the patch into two equal halves on their axes.
    // X and Y contrast the outer quarters with the central half.
    // Multiplying both signs on one axis alternates its quarters.
    // Colour and the position in the frame are absent.
    internal static class FormOutline {
        internal const int Width=8,CrossWidth=2,DetailWidth=3;
        internal static double[] Project(int[] area,int pixels,out double[] cross,out double[] detail){
            var value=new double[Width];
            cross=new double[CrossWidth];detail=new double[DetailWidth];
            for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                int l=i<2?1:-1,t=j<2?1:-1;
                int x=i==0||i==3?1:-1,y=j==0||j==3?1:-1;
                int n=area[4*j+i];
                value[0]+=n*l;value[1]+=n*t;
                value[2]+=n*l*t;value[3]+=n*l*y;
                value[4]+=n*x*t;value[5]+=n*x*y;
                value[6]+=n*l*x;value[7]+=n*t*y;
                // Do alternating columns change polarity between top
                // and bottom? And alternating rows between left and right?
                cross[0]+=n*l*x*t;cross[1]+=n*t*y*l;
                // Compare alternating rows in the outer and inner
                // columns, then transpose. The last response compares
                // alternating rows in alternating columns.
                detail[0]+=n*x*t*y;detail[1]+=n*y*l*x;
                detail[2]+=n*l*x*t*y;
            }
            // Quarter-pixel lengths give sixteen area units per pixel.
            // Normalize by the entire box, including its empty regions.
            for(int k=0;k<Width;k++)value[k]=.5+value[k]/(16.0*pixels);
            for(int k=0;k<CrossWidth;k++)cross[k]=.5+cross[k]/(16.0*pixels);
            for(int k=0;k<DetailWidth;k++)detail[k]=.5+detail[k]/(16.0*pixels);
            return value;
        }
        internal static double Squared(double[] a,double[] b,double[] crossA=null,double[] crossB=null,
            double[] detailA=null,double[] detailB=null){
            if(a==null||b==null)return 0;
            double sum=0;
            for(int k=0;k<Width;k++){
                double d=a[k]-b[k];
                sum+=d*d;
            }
            if(crossA!=null&&crossB!=null)for(int k=0;k<CrossWidth;k++){
                double d=crossA[k]-crossB[k];
                sum+=d*d;
            }
            if(detailA!=null&&detailB!=null)for(int k=0;k<DetailWidth;k++){
                double d=detailA[k]-detailB[k];
                sum+=d*d;
            }
            return sum;
        }
        // For either choice of polarity the two signs are positive
        // together on one quarter of the box and cancel on half.
        // Their signed sum can therefore contribute at most one half.
        // Check these channels independently of older visit counts.
        internal static bool ValidCross(double[] value){
            return value!=null&&value.Length==CrossWidth&&
                value[0]>=0&&value[0]<=1&&value[1]>=0&&value[1]<=1&&
                Math.Abs(value[0]-.5)+Math.Abs(value[1]-.5)<=.5+1e-12;
        }
        // Each pair of signs agrees on half the grid. Even when
        // averaged across visits their combined magnitude is bounded.
        internal static bool ValidDetail(double[] value){
            if(value==null||value.Length!=DetailWidth)return false;
            for(int i=0;i<DetailWidth;i++){
                if(!(value[i]>=0&&value[i]<=1))return false;
                for(int j=0;j<i;j++)
                    if(Math.Abs(value[i]-.5)+Math.Abs(value[j]-.5)>.5+1e-12)return false;
            }
            return true;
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
