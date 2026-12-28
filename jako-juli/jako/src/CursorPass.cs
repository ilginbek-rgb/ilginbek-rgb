using System;

namespace Tunek
{
    // A cursor moves on a pixel grid. A one-pixel change can represent
    // several frames of travel. Bound the possible velocity of a straight
    // pass from its cumulative displacement, including those frames.
    internal sealed class CursorPass
    {
        internal const double FullSpeed=2.4;
        double start,x,y,lowX,highX,lowY,highY;
        internal double Length {get;private set;}
        internal double Speed {get;private set;}
        internal double Rate {get{return Life.Unit(Speed/FullSpeed);}}
        // Zero motion is still compatible with the rounded endpoints.
        internal bool Unresolved {get{return lowX<=0&&highX>=0&&lowY<=0&&highY>=0;}}
        ContactSite region;
        System.Windows.Vector patch;
        internal void Clear(){
            Length=Speed=x=y=0;
            patch=new System.Windows.Vector();region=ContactSite.None;
        }
        // If the whole displacement can still be explained by rounding
        // at a pixel boundary, a stationary observation narrows the speed
        // estimate. Never dilute a resolved pass with a dwell at its end.
        internal void Hold(TouchSense point,double now){
            if(Length==0)return;
            double elapsed=now-start;
            // A repeated integer position still confines the endpoint to
            // its pixel. Later motion must fit this observation as well.
            BoundVelocity(elapsed,point.Pixel+1e-10);
            if(Unresolved)Speed=Length/elapsed;
        }
        internal bool Fits(TouchSense point,double now){
            if(Length==0)return true;
            var step=point.Step;
            double tolerance=point.Pixel+1e-10;
            double elapsed=now-start;
            double dx=x+step.X,dy=y+step.Y;
            // Each endpoint can round by half a pixel per axis.
            // Reject a reversal even if a very short path fits.
            return x*step.X+y*step.Y>=0&&
                dx+tolerance>=lowX*elapsed&&dx-tolerance<=highX*elapsed&&
                dy+tolerance>=lowY*elapsed&&dy-tolerance<=highY*elapsed;
        }
        internal double Add(TouchSense point,double now,double dt,double portion=1){
            var step=point.Step;
            double tolerance=point.Pixel+1e-10;
            if(Length==0){
                start=now-dt;
                lowX=lowY=Double.NegativeInfinity;
                highX=highY=Double.PositiveInfinity;
            }
            // Count the chord within this patch of the same straight
            // pass. A staircase of single pixels is not a longer path.
            if(Length==0||portion<1||region!=point.Site||patch*step<0)patch=new System.Windows.Vector();
            region=point.Site;
            double before=patch.Length;
            // Keep the entire velocity estimate but exclude the approach
            // through air from pressure adaptation on this patch.
            patch+=step*portion;
            double span=now-start;
            x+=step.X;y+=step.Y;
            BoundVelocity(span,tolerance);
            Length=Math.Sqrt(x*x+y*y);
            double vx=(lowX+highX)*.5,vy=(lowY+highY)*.5;
            Speed=Math.Sqrt(vx*vx+vy*vy);
            return patch.Length-before;
        }
        void BoundVelocity(double span,double tolerance){
            lowX=Math.Max(lowX,(x-tolerance)/span);highX=Math.Min(highX,(x+tolerance)/span);
            lowY=Math.Max(lowY,(y-tolerance)/span);highY=Math.Min(highY,(y+tolerance)/span);
        }
    }
}
