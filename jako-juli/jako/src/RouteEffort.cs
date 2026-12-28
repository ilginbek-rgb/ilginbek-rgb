using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Tunek
{
    // Consecutive physical samples of an unreached motor command. Sliding past
    // an obstacle and repeated reads of a single frame are not a stalled flight.
    internal sealed class FlightContact
    {
        const double ContactWindow=.40;
        double last=Double.NegativeInfinity,since,startHeight;
        bool resisting;
        Point start;
        Vector clockwise,counterclockwise;
        internal bool Stalled {get;private set;}
        // Subtracting two screen coordinates leaves subpixel roundoff.
        // Bound its effect on the dot product in squared screen units.
        static bool SameSide(Vector a,Vector b,double slack){
            double error=slack*(Math.Abs(a.X)+Math.Abs(a.Y)+Math.Abs(b.X)+Math.Abs(b.Y));
            return Vector.Multiply(a,b)>error;
        }
        internal void Observe(double now,Point actual,Point requested,bool blocked,double bodyHeight){
            if(!SensoryTrace.Finite(now)){resisting=Stalled=false;return;}
            if(now<=last)return;
            bool continuous=CameraTimeline.WithinGap(now,last,ContactWindow);last=now;
            Vector load=requested-actual;
            double separation=load.Length;
            // Keep the equality cases invariant under rotation or translation.
            // This tolerance never enters the position or the recorded load.
            double slack=1e-9*Math.Min(1,bodyHeight);
            if(!blocked||!(bodyHeight>0)||!SensoryTrace.Finite(bodyHeight)||
                !SensoryTrace.Finite(separation)||separation<.06*bodyHeight-slack){resisting=Stalled=false;return;}
            // Contact on a second side can follow the first without a free
            // frame. Keep the two extreme directions so a turn through a
            // corner cannot borrow elapsed time from the previous load.
            // Screen displacements on opposite sides of a projection change
            // cannot establish one continuous interval of bodily resistance.
            if(!resisting||!continuous||Math.Abs(startHeight-bodyHeight)>1e-6*bodyHeight||
                (actual-start).Length>.12*bodyHeight+slack||
                !SameSide(load,clockwise,slack)||!SameSide(load,counterclockwise,slack)){
                resisting=true;start=actual;startHeight=bodyHeight;since=now;clockwise=counterclockwise=load;
            }else{
                if(Vector.CrossProduct(clockwise,load)<0)clockwise=load;
                if(Vector.CrossProduct(counterclockwise,load)>0)counterclockwise=load;
            }
            Stalled=now-since>=ContactWindow-VisualClock.CaptureSlackLimit&&VisualClock.By(since+ContactWindow,now);
        }
    }

    // Short-term motor memory of time spent on a route that did not reach its support.
    // Geometry belongs to this desktop session; social and identity memories are independent.
    internal sealed class RouteEffort
    {
        sealed class Trace
        {
            public string Support;
            public Point From,To;
            public double Stamp,Seconds;
            public double At(double now){return now<Stamp?0:Seconds*Math.Exp(-(now-Stamp)/90);}
            public double Overlap(Point from,Point to,double scale){
                return Math.Exp(-((from-From).LengthSquared+(to-To).LengthSquared)/(scale*scale));
            }
        }
        readonly List<Trace> attempts=new List<Trace>();
        internal double Estimate(string session,Point from,Point to,double scale,double now){
            if(scale<1)return 0;
            double seconds=0;
            foreach(var attempt in attempts)if(attempt.Support==session)
                seconds+=attempt.At(now)*attempt.Overlap(from,to,scale);
            return Math.Min(40,seconds);
        }
        internal void Record(string session,Point from,Point to,double scale,double now,double seconds,bool completed){
            if(String.IsNullOrEmpty(session)||scale<1||attempts.Any(a=>a.Stamp>now))return;
            if(completed){
                foreach(var attempt in attempts.Where(a=>a.Support==session)){
                    attempt.Seconds=attempt.At(now)*(1-.55*attempt.Overlap(from,to,scale));
                    attempt.Stamp=now;
                }
                return;
            }
            if(seconds<=0)return;
            var nearest=attempts.Where(a=>a.Support==session).OrderByDescending(a=>a.Overlap(from,to,scale)).FirstOrDefault();
            if(nearest==null||nearest.Overlap(from,to,scale)<.98){
                if(attempts.Count>=24)attempts.Remove(attempts.OrderBy(a=>a.At(now)).First());
                nearest=new Trace{Support=session,From=from,To=to,Stamp=now};attempts.Add(nearest);
            }
            nearest.Seconds=Math.Min(40,nearest.At(now)+Math.Min(16,seconds));nearest.Stamp=now;
        }
    }
}
