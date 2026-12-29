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
            readonly double grade;
            internal readonly double Norm;
            internal Effort(Point3D before,Point3D centre,Point3D after,double half){
                bend=((after-centre)-(centre-before))*(2/half);
                grade=(after.Y-before.Y)/(2*half);
                Norm=Math.Sqrt(1+2*grade*grade+bend.LengthSquared);
            }
            // On one interval the vector (1, sqrt(2)*grade, bend) is affine.
            // Integrate its length, not the line joining its endpoint lengths.
            // For endpoint lengths a,b and chord d, r=d/(a+b). Integrating
            // sqrt(h^2+x^2) along the chord gives the factor below. The
            // series avoids cancellation for nearly constant effort.
            internal double Mean(Effort other){
                double sum=Norm+other.Norm,diff=Norm-other.Norm,g=grade-other.grade;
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
            return Integrate(arc,distance,height,null);
        }
        internal static double[] Integrate(Point3D[] arc,double[] distance,double height,double[] rates){
            if(arc==null||distance==null||arc.Length!=distance.Length||arc.Length<2||
                (rates!=null&&rates.Length!=arc.Length)||distance[0]!=0||
                !(height>0)||!SensoryTrace.Finite(height))return null;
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
                if(rates!=null)rates[i]=1/prior.Norm;
            }
            if(rates!=null){
                // Keep the existing impulse of the planted push and the
                // final approach, also when the same path is traversed in reverse.
                rates[0]=distance[1]/clock[1];
                rates[last]=(distance[last]-distance[last-1])/(clock[last]-clock[last-1]);
            }
            return clock;
        }
        // Parameterize the physical distance inside a timed edge. End
        // slopes are shared by neighbouring edges in distance/clock units.
        // For r=1-q the derivative has numerator a*r*r+2*q*r+b*q*q.
        // Positive slopes keep the bird inside the edge without clipping.
        internal static double Within(double q,int i,double[] distance,double[] clock,double[] rates,bool inverse){
            if(q<=0||q>=1)return q;
            double scale=(clock[i]-clock[i-1])/(distance[i]-distance[i-1]);
            double a=scale*rates[i-1],b=scale*rates[i],r=1-q;
            if(!inverse){
                double total=q*q+(a+b)*q*r+r*r;
                return q<=.5?q*(q+a*r)/total:1-r*(r+b*q)/total;
            }
            // Solve for the positive time ratio t/(1-t). Choose the
            // equivalent root with no subtraction of nearly equal terms.
            double m=a*r-b*q,d=Math.Sqrt(m*m+4*q*r);
            return m>=0?2*q/(2*q+d+m):(d-m)/(2*r+d-m);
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
