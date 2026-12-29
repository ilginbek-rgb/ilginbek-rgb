using System;
using System.Windows;

namespace Tunek
{
    // The original 3D arc is read-only. Retargeting can rebuild the
    // planner's length table without changing this reference.
    internal sealed class GripDepth
    {
        readonly double[] arc;
        readonly double origin,delta;
        internal readonly double MinScale,MaxScale;
        internal GripDepth(double[] lengths,double from,double to){
            arc=(double[])lengths.Clone();
            origin=from;delta=to-from;
            MinScale=double.PositiveInfinity;
            for(int i=1;i<arc.Length;i++){
                double scale=Scale(i);
                MinScale=Math.Min(MinScale,scale);
                MaxScale=Math.Max(MaxScale,scale);
            }
        }
        double Knot(int i){
            double t=i/(double)(arc.Length-1);
            return t*t*(3-2*t);
        }
        // du/ds on the same piecewise arc as the original flight,
        // for s measured in fractions of the total spatial distance.
        double Scale(int i){
            return arc[arc.Length-1]*(Knot(i)-Knot(i-1))/(arc[i]-arc[i-1]);
        }
        internal double Position(double gap,out double scale,bool boundTangent=false){
            double distance=arc[arc.Length-1]*Life.Unit(1-gap);
            int i=Array.BinarySearch(arc,distance);
            i=i<0?~i:Math.Min(arc.Length-1,i+1);
            scale=Scale(i);
            if(boundTangent){
                // Only segments touching the sample can set its tangent.
                // Include both one-sided slopes at a knot, even if timing
                // roundoff put the sample just to one side of it.
                double margin=1e-9+64*2.2204460492503131e-16*arc[arc.Length-1];
                for(int j=i-1;j>0&&distance-arc[j]<=margin;j--)scale=Math.Max(scale,Scale(j));
                for(int j=i+1;j<arc.Length&&arc[j-1]-distance<=margin;j++)scale=Math.Max(scale,Scale(j));
            }
            return AviaryGeometry.Mix(Knot(i-1),Knot(i),(distance-arc[i-1])/(arc[i]-arc[i-1]));
        }
        internal double At(double u){return origin+delta*u*u*(3-2*u);}
        internal double Tangent(double u){return 6*delta*u*(1-u);}
    }

    // Continuation of an already revised, clear, straight approach.
    // The chosen grip, elapsed time and touchdown time are external inputs.
    internal struct GripClock
    {
        double length,rate,fraction,a,b,c,span;
        GripDepth depth;
        // Keep the original basis when the new chord points elsewhere.
        // This is the distance still to travel across the approach line.
        double sideA,sideB,sideC;
        internal Vector Axis {get;private set;}
        internal bool Lateral {get{return sideA!=0||sideB!=0||sideC!=0;}}
        internal bool Projected {get{return HasDepth||Lateral;}}
        internal double SideSlope {get{return 3*sideA+4*sideB+5*sideC;}}
        double SideGap(double d){return d*d*d*(sideA+d*(sideB+d*sideC));}
        internal Vector Offset(double u,double time){
            // The straight chord already includes u times the net shift.
            return new Vector(-Axis.Y,Axis.X)*((1-u)*SideGap(1)-SideGap(1-time));
        }
        internal double SideTravelBound {
            get {
                // In the quadratic Bernstein basis, Q'(d)/d² has these
                // three coefficients. Integrate their absolute values
                // with weights d²(1-d)², 2d³(1-d), d⁴ to cover reversals.
                return Math.Abs(3*sideA)/30+Math.Abs(3*sideA+2*sideB)/10+Math.Abs(SideSlope)/5;
            }
        }
        internal GripClock Redirect(Vector axis,Vector shift,Vector chord,double lengthBefore,
            double rateBefore,double fractionLeft,GripDepth profile){
            double across=Vector.CrossProduct(axis,shift);
            if(!Lateral&&Math.Abs(across)<1e-10)across=0;
            var next=Shift(lengthBefore,rateBefore,fractionLeft,Vector.Multiply(axis,shift),
                Vector.Multiply(axis,chord),profile);
            if(!next.Active)return next;
            double f=fractionLeft,f3=f*f*f;
            next.Axis=axis;
            next.sideA=sideA*f3+10*across;
            next.sideB=sideB*f3*f-15*across;
            next.sideC=sideC*f3*f*f+6*across;
            if(!(Math.Abs(next.SideGap(1)-Vector.CrossProduct(axis,chord))<=1e-8))
                return default(GripClock);
            return next;
        }
        internal bool HasDepth {get{return depth!=null;}}
        internal double DepthSlope {get;private set;}
        internal bool Active {get{return span>0;}}
        internal double EntryRate {get;private set;}

        // d is the fraction of this segment's time still available. Keep
        // the original two-part clock and add only the remaining distance
        // from the changes in endpoint. Each change starts and ends with
        // zero added velocity and acceleration.
        double ArcGap(double x){
            return x>=.5?x*x*(3-rate+(rate-2)*x):
                x*x*x*(16-5*rate-(3-rate)*x*(12-8*x));
        }
        internal double DepthAtTime(double time){
            double scale;
            return depth.At(depth.Position(ArcGap((1-time)*fraction),out scale));
        }
        double Gap(double d){
            double scale,gap=ArcGap(d*fraction);
            double prior=length*(depth==null?gap:1-depth.Position(gap,out scale));
            return prior+d*d*d*(a+d*(b+c*d));
        }
        internal double Progress(double time){
            return time<=0?0:time>=1?1:Life.Unit(1-Gap(1-time)/span);
        }
        static double Minimum(double p,double q,double r,double low,double high){
            double end=Math.Min(p+low*(q+r*low),p+high*(q+r*high));
            if(r<=0)return end;
            double x=-q/(2*r);
            return x>low&&x<high?Math.Min(end,p+x*(q+r*x)):end;
        }
        bool Forward(double projected){
            double f=fraction,s=projected*f*f*f;
            double A=a+s*(16-5*rate),B=b-12*s*f*(3-rate),C=c+8*s*f*f*(3-rate);
            // During braking, the speed divided by d² and the magnitude
            // of deceleration divided by d are both quadratic. Checking
            // the interval between samples matters near touchdown.
            double end=Math.Min(1,.5/f);
            if(!(Minimum(3*A,4*B,5*C,0,end)>0&&Minimum(6*A,12*B,20*C,0,end)>=0))return false;

            if(f>.5){
                // On the earlier part, bound the two velocity terms
                // separately. An inconclusive lower bound falls back to
                // the ordinary measured approach.
                double baseMin=projected*f*Math.Min(rate,1.5-.25*rate);
                if(!(baseMin+Math.Min(0,Minimum(3*a,4*b,5*c,end,1))>0))return false;
            }
            return true;
        }
        double ArcSlope(){
            double f=fraction;
            return f>.5?f*f*(2*(3-rate)+3*(rate-2)*f):
                f*f*f*(3*(16-5*rate)-f*(3-rate)*(48-40*f));
        }
        // A 25 ms secant can overstate the current speed late in braking.
        // Each added correction has zero initial derivative. Thus the
        // new segment starts on the previous curve's tangent. Bound both
        // one-sided derivatives even at a depth interpolation knot.
        internal bool BoundedTangent(double chordSquared){
            double slope=ArcSlope(),z=0;
            if(depth!=null){
                double scale;
                double u=depth.Position(ArcGap(fraction),out scale,true);
                slope*=scale;
                z=depth.Tangent(u)*slope;
            }
            double along=length*slope+3*a+4*b+5*c;
            return along>0&&along<=2.8*span&&
                along*along+SideSlope*SideSlope+z*z<=2.8*2.8*chordSquared;
        }
        bool Entry(){
            double slope=ArcSlope();
            double scale=1;
            if(depth!=null){
                // Between knots both tests are linear in the projection
                // scale. Check its extrema rather than a sampled speed.
                if(!Forward(length*depth.MinScale)||!Forward(length*depth.MaxScale))return false;
                double u=depth.Position(ArcGap(fraction),out scale);
                DepthSlope=depth.Tangent(u)*scale*slope;
            }else if(!Forward(length))return false;
            EntryRate=(length*scale*slope+3*a+4*b+5*c)/span;
            return EntryRate>0&&EntryRate<=2.8;
        }
        internal GripClock Shift(double previousLength,double previousRate,double remainingFraction,
            double change,double distance,GripDepth profile=null){
            if(!(previousLength>0&&previousRate>=0&&previousRate<=2.8&&remainingFraction>0&&
                remainingFraction<1&&distance>=1&&Math.Abs(change)<=1.5))return default(GripClock);
            double f=remainingFraction,f3=f*f*f;
            // Each previous correction is a polynomial in time left.
            // Rebase three coefficients instead of keeping a report list.
            var next=new GripClock{
                length=Active?length:previousLength,rate=Active?rate:previousRate,
                fraction=Active?fraction*f:f,depth=Active?depth:profile,
                a=a*f3+10*change,b=b*f3*f-15*change,c=c*f3*f*f+6*change
            };
            next.span=next.Gap(1);
            if(!(Math.Abs(next.span-distance)<=1e-8&&next.Entry()))return default(GripClock);
            return next;
        }
    }
}
