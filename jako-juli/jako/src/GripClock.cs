using System;

namespace Tunek
{
    // Continuation of an already revised, level, unobstructed approach.
    // The chosen grip, elapsed time and touchdown time are external inputs.
    internal struct GripClock
    {
        double length,rate,fraction,a,b,c,span;
        internal bool Active {get{return span>0;}}
        internal double EntryRate {get;private set;}

        // d is the fraction of this segment's time still available. Keep
        // the original two-part clock and add only the remaining distance
        // from the changes in endpoint. Each change starts and ends with
        // zero added velocity and acceleration.
        double Gap(double d){
            double x=d*fraction;
            double prior=x>=.5?length*x*x*(3-rate+(rate-2)*x):
                length*x*x*x*(16-5*rate-(3-rate)*x*(12-8*x));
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
        bool Forward(){
            double f=fraction,s=length*f*f*f;
            double A=a+s*(16-5*rate),B=b-12*s*f*(3-rate),C=c+8*s*f*f*(3-rate);
            // During braking, the speed divided by d² and the magnitude
            // of deceleration divided by d are both quadratic. Checking
            // the interval between samples matters near touchdown.
            double end=Math.Min(1,.5/f);
            if(!(Minimum(3*A,4*B,5*C,0,end)>0&&Minimum(6*A,12*B,20*C,0,end)>=0))return false;
            double slope=3*A+4*B+5*C;
            if(f>.5){
                // On the earlier part, bound the two velocity terms
                // separately. An inconclusive lower bound falls back to
                // the ordinary measured approach.
                double baseMin=length*f*Math.Min(rate,1.5-.25*rate);
                if(!(baseMin+Math.Min(0,Minimum(3*a,4*b,5*c,end,1))>0))return false;
                slope=length*f*f*(2*(3-rate)+3*(rate-2)*f)+3*a+4*b+5*c;
            }
            EntryRate=slope/span;
            return EntryRate>0&&EntryRate<=2.8;
        }
        internal GripClock Shift(double previousLength,double previousRate,double remainingFraction,
            double change,double distance){
            if(!(previousLength>0&&previousRate>=0&&previousRate<=2.8&&remainingFraction>0&&
                remainingFraction<1&&distance>=1&&Math.Abs(change)<=1.5))return default(GripClock);
            double f=remainingFraction,f3=f*f*f;
            // Each previous correction is a polynomial in time left.
            // Rebase three coefficients instead of keeping a report list.
            var next=new GripClock{
                length=Active?length:previousLength,rate=Active?rate:previousRate,
                fraction=Active?fraction*f:f,
                a=a*f3+10*change,b=b*f3*f-15*change,c=c*f3*f*f+6*change
            };
            next.span=next.Gap(1);
            if(!(Math.Abs(next.span-distance)<=1e-8&&next.Forward()))return default(GripClock);
            return next;
        }
    }
}
