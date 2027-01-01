using System;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static FlightTimingTrace.NearChange EntryObservation(Point first,Point second,Point third,double firstAt,
            bool repeat=false,bool exit=false){
            var goal=new Point(101,0);
            var t=new FlightTimingTrace.MovingSupport(new Point(),new Point(100,0),20,0,"sample");
            if(firstAt>0)t.Observe(first,goal,firstAt,"sample");
            t.Observe(second,goal,.275,"sample");
            if(repeat)t.Observe(second,goal,.275,"sample");
            t.Observe(third,goal,.300,"sample");
            if(exit)t.Observe(new Point(94,0),goal,.325,"sample");
            t.Observe(goal,goal,.350,"sample");
            FlightTimingTrace.NearChange? entry;
            if(!t.TakeNear(goal,.350,"sample",out entry).HasValue||!entry.HasValue)
                throw new Exception("Lost observed entry");
            return entry.Value;
        }

        static void ApproachResidualChecks(){
            var a=new Point(93,0);var b=new Point(95,0);var c=new Point(97,0);
            foreach(double y in new[]{-2.4,0,2.4}){
                var p=EntryObservation(a,b,new Point(y==0?97:97.8,y),.25,true);
                var miss=p.Residual.Value;
                if(!NearToe(p.Closing,80)||!NearToe(p.Anchor,80)||p.Goal!=0||
                    !NearToe(miss.ExpectedGap,4)||!NearToe(miss.ObservedGap,4)||miss.Goal.Length!=0||
                    !NearToe(miss.Anchor.X,y==0?0:.8)||!NearToe(miss.Relative.Y,y))
                    throw new Exception("Equal range hid a turn");
            }
            Check(true,"Üç yaklaşmada da açıklık 4 piksel ve kapanma hızı 80 piksel/sn. İki ters yönlü sapma ayrı ölçülüyor");
            if(EntryObservation(a,b,c,0).Residual.HasValue||
                EntryObservation(a,b,c,.275-1e-8).Residual.HasValue||
                EntryObservation(a,b,c,.275-.180001).Residual.HasValue||
                !EntryObservation(a,b,c,.275-.18).Residual.HasValue||
                EntryObservation(a,b,c,.25,false,true).Residual.HasValue)
                throw new Exception("Lost or reused outside interval");

            // A whole-pixel grid can produce a two-pixel second difference
            // from uniform motion. The recorded coordinates alone cannot
            // show whether this came from rounding or a real speed change.
            var raw=EntryObservation(new Point(91.5,0),new Point(94.5,0),new Point(97.5,0),.25);
            var rounded=EntryObservation(new Point(Math.Round(91.5),0),new Point(Math.Round(94.5),0),
                new Point(Math.Round(97.5),0),.25);
            Check(NearToe(raw.Residual.Value.Anchor.X,0)&&NearToe(rounded.Residual.Value.Anchor.X,2)&&
                NearToe(rounded.Residual.Value.UnitGridBound,2),
                "Sabit hızda bile tam piksele yuvarlama iki piksel sapma gösterebiliyor");
            RoundingResidualChecks();
            ShiftedSpeedChecks();
        }

        static void RoundingResidualChecks(){
            int corners=0;
            foreach(double first in new[]{.01,.025,.04})
            foreach(double next in new[]{.01,.025,.04}){
                // Constant motion. Exhaust the independent half-pixel
                // bounds at each of the three readings of each point.
                double largest=0,combined=0,limit=0;
                for(int mask=0;mask<64;mask++){
                    Func<int,double> error=i=>(mask&(1<<i))==0?-.5:.5;
                    double a=1+error(0),b=1+80*first+error(1),c=1+80*(first+next)+error(2);
                    double x=20+error(3),y=20+5*first+error(4),z=20+5*(first+next)+error(5);
                    var old=new FlightTimingTrace.OutsideMotion(new Vector(b-a,0),new Vector(y-x,0),first);
                    var r=new FlightTimingTrace.ApproachResidual(old,new Vector(y-b,0),new Vector(z-c,0),
                        new Vector(c-b,0),new Vector(z-y,0),next);
                    limit=r.UnitGridBound;
                    largest=Math.Max(largest,Math.Max(Math.Abs(r.Anchor.X),Math.Abs(r.Goal.X)));
                    combined=Math.Max(combined,Math.Abs(r.Relative.X));
                    corners++;
                }
                if(!NearToe(largest,limit)||!NearToe(combined,2*limit))throw new Exception("Grid bound");
            }
            Check(corners==576,"İki noktanın 576 yuvarlama birleşiminde tek eksen sınırı korunuyor, göreli hatada iki katına çıkabiliyor");
        }

        // Two independent changes AFTER the last outside report. Set the
        // new foot and branch rates directly, without using the observer.
        static void ShiftedSpeedChecks(){
            int n=0,cancelled=0,opposed=0;
            foreach(double epoch in new[]{0.0,1234567.0})
            foreach(var axis in new[]{new Vector(1,0),new Vector(-1,0),new Vector(.6,.8),new Vector(.8,-.6)})
            foreach(double prior in new[]{.01,.025,.04})
            foreach(double dt in new[]{.01,.025,.04})
            foreach(int foot in new[]{-1,0,1})
            foreach(int support in new[]{-1,0,1}){
                var across=new Vector(-axis.Y,axis.X);
                var start=new Point(11520,-2160);var target=start+axis*100;
                var midTarget=target+across*.25;var mid=midTarget-axis*6;
                // At the old rates this gap closes from 6 to 4.5 pixels.
                var oldGoal=axis*(.125/dt);
                var oldFoot=axis*(1.625/dt);
                var extra=axis*4+across*6;
                var goal=midTarget+(oldGoal+support*extra)*dt;
                var point=mid+(oldFoot+foot*extra)*dt;
                var trace=new FlightTimingTrace.MovingSupport(start,target,20,epoch,"drift");
                trace.Observe(mid-oldFoot*prior,midTarget-oldGoal*prior,epoch+.25-prior,"drift");
                trace.Observe(mid,midTarget,epoch+.25,"drift");
                trace.Observe(point,goal,epoch+.25+dt,"drift");
                trace.Observe(goal,goal,epoch+.35,"drift");
                FlightTimingTrace.NearChange? measured;
                trace.TakeNear(goal,epoch+.35,"drift",out measured);
                var r=measured.Value.Residual.Value;
                double change=(foot-support)*dt;
                double observed=Math.Sqrt(Math.Pow(4.5-4*change,2)+Math.Pow(6*change,2));
                if(Math.Abs(r.PriorSeconds-prior)>1e-9||Math.Abs(r.ExpectedGap-4.5)>2e-7||
                    Math.Abs(r.ObservedGap-observed)>1e-9||(r.Anchor-extra*(foot*dt)).Length>2e-7||
                    (r.Goal-extra*(support*dt)).Length>2e-7||(r.Relative-extra*change).Length>2e-7||
                    Math.Abs(measured.Value.Closing-(6-observed)/dt)>1e-5)
                    throw new Exception("Changed entry speed or unequal record intervals");
                if(foot!=0&&foot==support&&r.Relative.Length<2e-7&&r.Anchor.Length>.07)cancelled++;
                if(foot*support<0&&r.Relative.Length>1.99*r.Anchor.Length)opposed++;
                n++;
            }
            Check(n==648&&cancelled==144&&opposed==144,
                "648 ayrı geometride iki hız değişimi 144 kez birbirini dengeliyor, 144 kez göreli sapmayı ikiye katlıyor");
        }
    }
}
