using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static Point3D[][] PacePolylines(){
            // The long example uses the room solver's 512-segment spacing.
            var crest=Enumerable.Range(0,513).Select(i=>{
                double t=i/512.0,u=t*t*(3-2*t);
                return new Point3D(7*u,.4*u-36*u*u*(1-u)*(1-u),-1.6*u);
            }).ToArray();
            return new[]{
                new[]{new Point3D(),new Point3D(1,0,0),new Point3D(1,1,0)},
                new[]{new Point3D(),new Point3D(1,0,0),new Point3D(1,0,1)},
                new[]{new Point3D(),new Point3D(.6,-.9,.2),new Point3D(2,-1,.7),new Point3D(2.4,.1,1.3)},
                new[]{new Point3D(),new Point3D(2,-.8,0),new Point3D(2.1,-.8,0),
                    new Point3D(2.3,-1.2,.15),new Point3D(2.4,-1.2,.15),new Point3D(4,0,.4)},
                new[]{new Point3D(),new Point3D(.1,-.05,.05),new Point3D(3,-1.5,1.5)},
                crest
            };
        }
        static double[] KnotLengths(Point3D[] p){
            var s=new double[p.Length];
            for(int i=1;i<p.Length;i++)s[i]=s[i-1]+(p[i]-p[i-1]).Length;
            return s;
        }

        // Independent numerical reference. Uniform midpoint samples per
        // original edge, binary search and no analytic integration formula.
        static Point3D PacePoint(Point3D[] p,double[] s,double x){
            int i=Array.BinarySearch(s,x);
            if(i>=0)return p[i];
            i=Math.Min(p.Length-1,Math.Max(1,~i));
            return p[i-1]+(p[i]-p[i-1])*((x-s[i-1])/(s[i]-s[i-1]));
        }
        static double[] ReferencePace(Point3D[] p,double height){
            var s=KnotLengths(p);
            var reference=new double[p.Length];
            for(int i=1;i<p.Length;i++){
                double length=s[i]-s[i-1],sum=0;
                int n=(int)Math.Ceiling(131072*length/s.Last());
                for(int j=0;j<n;j++){
                    double x=s[i-1]+length*((j+.5)/n);
                    var a=PacePoint(p,s,x-.5*height);
                    var b=PacePoint(p,s,x);
                    var c=PacePoint(p,s,x+.5*height);
                    double rise=(c.Y-a.Y)/height;
                    var curve=(c-b)+(a-b);
                    sum+=Math.Sqrt(1+2*rise*rise+16*curve.LengthSquared/(height*height));
                }
                reference[i]=reference[i-1]+sum*(length/n);
            }
            return reference;
        }

        static double[][] PaceSamples(){
            var paths=PacePolylines();
            var cuts=new[]{new[]{1.0},new[]{.25,.5,.75,1},new[]{.002,.03,.27,.68,.97,.999,1}};
            var rows=new List<double[]>();
            for(int k=0;k<paths.Length;k++)
            foreach(double height in new[]{.55,1,1.9}){
                var reference=ReferencePace(paths[k],height);
                double total=reference.Last();
                foreach(bool reversed in new[]{false,true}){
                    var p=reversed?paths[k].Reverse().ToArray():paths[k];
                    foreach(double scale in new[]{64,113,176})
                    for(int pattern=0;pattern<cuts.Length;pattern++){
                        var points=new List<Point3D>{p[0]};
                        for(int i=1;i<p.Length;i++)foreach(double f in cuts[pattern])
                            points.Add(f==1?p[i]:p[i-1]+(p[i]-p[i-1])*f);
                        var poly=points.Select(a=>new Point3D(scale*a.X,scale*a.Y,scale*a.Z)).ToArray();
                        var clock=FlightPace.Measure(poly,KnotLengths(poly),scale*height);
                        double maximum=0;
                        if(clock==null||clock.Length!=poly.Length||clock[0]!=0)throw new Exception("Invalid pace");
                        for(int j=1;j<clock.Length;j++)
                            if(!(clock[j]>clock[j-1]))throw new Exception("Reversed clock");
                        for(int i=1;i<p.Length;i++){
                            double expected=reversed?total-reference[p.Length-1-i]:reference[i];
                            maximum=Math.Max(maximum,Math.Abs(clock[i*cuts[pattern].Length]/scale-expected));
                        }
                        rows.Add(new[]{(double)k,height,reversed?1.0:0,scale,pattern,clock.Length-1,
                            clock[cuts[pattern].Length]/scale,clock.Last()/scale,total,maximum/total});
                    }
                }
            }
            return rows.ToArray();
        }
    }
}
