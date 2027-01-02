using System;

namespace Tunek
{
    internal sealed partial class ReliefHistory
    {
        // A second time scale for this cue. Fit the part of relief that
        // was not predicted by total load and the preceding outcome.
        // Six session-local slopes, independent of the slower regression.
        internal sealed class RecentFit {
            readonly double[] slope=new double[6];
            static readonly double Leak=-Math.Log(.995),Rate=Math.Log(2);

            internal double Read(double[] row,int first){
                double sum=0;
                for(int i=0;i<6;i++)sum+=slope[i]*row[first+i];
                return sum;
            }

            // Integral of exp(-rate*t) from 0 to credit, including the
            // zero-rate limit for a completely uninformative input.
            static double Area(double rate,double credit){
                double a=rate*credit;
                return a<1e-5?credit*(1-a*(.5-a/6)):(1-Math.Exp(-a))/rate;
            }

            // For a fixed residual vector x and outcome y, integrate
            // db/dc = -Leak*b + k*x*(y - x.b) over the earned credit c.
            // Directions perpendicular to x only decay. Applying the same
            // observation in smaller portions must give the same slopes.
            internal void Update(double[] row,int first,double target,double credit){
                double retain=Math.Exp(-Leak*credit);
                if(row==null){
                    for(int i=0;i<6;i++)slope[i]*=retain;
                    return;
                }
                double norm=0;
                for(int i=0;i<6;i++)norm+=row[first+i]*row[first+i];
                double k=Rate/(.01+norm),parallel=k*norm;
                double change=k*(target*Area(Leak+parallel,credit)
                    -Read(row,first)*retain*Area(parallel,credit));
                for(int i=0;i<6;i++)
                    slope[i]=retain*slope[i]+change*row[first+i];
            }
        }
    }
}
