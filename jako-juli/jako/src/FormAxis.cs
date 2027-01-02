using System;

namespace Tunek
{
    // Geometry of the visible footprint in retinal pixel units. No
    // scene axes, motion, colour or object labels. Moments are local to
    // this frame, including when a copy is extended across a gap.
    internal struct FormAxis {
        long count,x,y,xx,xy,yy;
        internal void Add(int u,int v){
            count++;x+=u;y+=v;xx+=u*u;xy+=u*v;yy+=v*v;
        }
        internal double[] Read(){
            if(count==0)return null;
            // Each pixel is a unit square with variance 1/12 per axis.
            // These are 12 times count squared times central moments.
            long a=12*(count*xx-x*x)+count*count,b=12*(count*yy-y*y)+count*count;
            long c=12*(count*xy-x*y);
            double trace=a+b;
            return new[]{a/trace,.5+c/trace};
        }
        // In centred coordinates the two responses form a vector at
        // twice the axis angle. Its length is the normalized eigenvalue
        // gap. Average vectors across visits, never raw angles.
        internal static bool Valid(double[] v){
            if(v==null||v.Length!=2||!(v[0]>=0&&v[0]<=1&&v[1]>=0&&v[1]<=1))return false;
            double a=2*v[0]-1,b=2*v[1]-1;
            return a*a+b*b<=1+1e-12;
        }
        internal static double Squared(double[] first,double[] second){
            if(first==null||second==null)return 0;
            double x=2*first[0]-1,y=2*first[1]-1,u=2*second[0]-1,v=2*second[1]-1;
            // Weight the angle difference by both elongations. A round
            // footprint has no preferred axis. No division at a tie.
            double a=Math.Sqrt(x*x+y*y),b=Math.Sqrt(u*u+v*v);
            double dx=b*x-a*u,dy=b*y-a*v;
            return dx*dx+dy*dy;
        }
    }
}
