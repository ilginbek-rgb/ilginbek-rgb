using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // A planning measure in pixel-equivalent units. Keep the geometric arc
    // length separate: a tight bend can take longer without moving the grip.
    internal static class FlightPace
    {
        struct Effort
        {
            readonly Vector3D bend;
            readonly double grade,norm;
            internal Effort(Point3D before,Point3D centre,Point3D after,double half){
                bend=((after-centre)-(centre-before))*(2/half);
                grade=(after.Y-before.Y)/(2*half);
                norm=Math.Sqrt(1+2*grade*grade+bend.LengthSquared);
            }
            // On one interval the vector (1, sqrt(2)*grade, bend) is affine.
            // Integrate its length, not the line joining its endpoint lengths.
            // For endpoint lengths a,b and chord d, r=d/(a+b). Integrating
            // sqrt(h^2+x^2) along the chord gives the factor below. The
            // series avoids cancellation for nearly constant effort.
            internal double Mean(Effort other){
                double sum=norm+other.norm,diff=norm-other.norm,g=grade-other.grade;
                double d2=2*g*g+(bend-other.bend).LengthSquared;
                double r2=d2/(sum*sum);
                double factor;
                if(r2<.0001)factor=1.0/3+r2*(1.0/15+r2*(1.0/35+r2/63));
                else{
                    double r=Math.Sqrt(r2);
                    factor=r>=1?.5:(1-(1-r2)*.5*Math.Log((1+r)/(1-r))/r)/(2*r2);
                }
                return .5*(sum-factor*Math.Max(0,d2-diff*diff)/sum);
            }
        }

        internal static double[] Measure(Point3D[] arc,double[] distance,double height){
            if(arc==null||distance==null||arc.Length!=distance.Length||arc.Length<2||
                distance[0]!=0||!(height>0)||!SensoryTrace.Finite(height))return null;
            for(int i=1;i<distance.Length;i++)
                if(!(distance[i]>distance[i-1])||!SensoryTrace.Finite(distance[i]))return null;

            // Three points slide along the same polyline. Split whenever
            // any one crosses a corner, even in the middle of a long edge.
            // Each cursor makes one forward pass. Only the original knots
            // receive clock values, so no geometry or waypoint is inserted.
            int last=distance.Length-1,left=1,right=1;
            double half=.5*height,s=0,elapsed=0;
            if(!(half>0))return null;
            while(right<last&&distance[right]<=half)right++;
            var prior=new Effort(At(arc,distance,left,-half),arc[0],At(arc,distance,right,half),half);
            var clock=new double[distance.Length];
            for(int i=1;i<=last;i++){
                while(s<distance[i]){
                    while(left<last&&distance[left]+half<=s)left++;
                    while(right<last&&distance[right]-half<=s)right++;
                    double next=distance[i];
                    if(left<last)next=Math.Min(next,distance[left]+half);
                    if(right<last)next=Math.Min(next,distance[right]-half);
                    var current=new Effort(At(arc,distance,left,next-half),At(arc,distance,i,next),
                        At(arc,distance,right,next+half),half);
                    elapsed+=(next-s)*prior.Mean(current);
                    prior=current;s=next;
                }
                if(!(elapsed>clock[i-1])||!SensoryTrace.Finite(elapsed))return null;
                clock[i]=elapsed;
            }
            return clock;
        }
        // Extend the terminal tangents for the estimate only. Clamping the
        // samples to the endpoints would invent a turn on a straight path.
        static Point3D At(Point3D[] arc,double[] distance,int i,double s){
            if(s==distance[i])return arc[i];
            double f=(s-distance[i-1])/(distance[i]-distance[i-1]);
            return arc[i-1]+(arc[i]-arc[i-1])*f;
        }
    }
}
