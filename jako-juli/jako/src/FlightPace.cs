using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // A planning measure in pixel-equivalent units. Keep the geometric arc
    // length separate: a tight bend can take longer without moving the grip.
    internal static class FlightPace
    {
        internal static double[] Measure(Point3D[] arc,double[] distance,double height){
            if(arc==null||distance==null||arc.Length!=distance.Length||arc.Length<2||
                distance[0]!=0||!(height>0)||!SensoryTrace.Finite(height))return null;
            for(int i=1;i<distance.Length;i++)
                if(!(distance[i]>distance[i-1])||!SensoryTrace.Finite(distance[i]))return null;

            // Estimate the tangent change from two half-body spans. Using
            // physical distance keeps this estimate independent of knot
            // spacing and how often the renderer requests a pose.
            double half=.5*height,prior=0;
            var clock=new double[distance.Length];
            for(int i=0;i<distance.Length;i++){
                double s=distance[i];
                var before=At(arc,distance,s-half);
                var after=At(arc,distance,s+half);
                var bend=((after-arc[i])-(arc[i]-before))*(2/half);
                double vertical=(after.Y-before.Y)/height;
                // Dimensionless model weights for grade and turning. Allow
                // time both to gain vertical speed and to arrest it.
                double weight=Math.Sqrt(1+2*vertical*vertical+bend.LengthSquared);
                if(!SensoryTrace.Finite(weight))return null;
                if(i>0){
                    clock[i]=clock[i-1]+(s-distance[i-1])*.5*(prior+weight);
                    if(!(clock[i]>clock[i-1])||!SensoryTrace.Finite(clock[i]))return null;
                }
                prior=weight;
            }
            return clock;
        }
        // Extend the terminal tangents for the estimate only. Clamping the
        // samples to the endpoints would invent a turn on a straight path.
        static Point3D At(Point3D[] arc,double[] distance,double s){
            int i=Array.BinarySearch(distance,s);
            if(i>=0)return arc[i];
            i=Math.Max(1,Math.Min(arc.Length-1,~i));
            double f=(s-distance[i-1])/(distance[i]-distance[i-1]);
            return arc[i-1]+(arc[i]-arc[i-1])*f;
        }
    }
}
