using System;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        internal void CheckClockSweep(Bird bird,int side,double age,double shift,bool expected){
            var packet=RailPacket(bird,side,age,new[]{800+shift});
            if(gripClock.Active!=expected||packet[7]!=0)
                throw new Exception("Wrong correction mode at "+age+" / "+shift);
            double previous=0;
            for(int i=1;i<=1000;i++){
                double time=i/1000.0;
                double u=AirProgress(routeStart+time*(FlightPath.Contact-routeStart));
                if(!(u>previous&&u<=1&&Math.Abs(TimeAtDistance(u)-time)<1e-6))
                    throw new Exception("Clock reversed or inconsistent at "+i);
                previous=u;
            }
        }
    }

    public static partial class Checks
    {
        // Compare the three-coefficient update against independent full
        // histories on the isolated 800 px, two-second approach.
        static void GripClockChecks(){
            int verified=0;
            foreach(double speed in new[]{250.0,400,475}){
                var b=Fresh();
                var basePath=b.Room.ReturnedRail(b,1,speed,0,0,false);
                var clock=new GripClock();
                double length=800,rate=speed/400,previous=0;
                for(int step=1;step<=7;step++){
                    double start=.25*step,change=step%2==1?1:-1;
                    double gap=step==1?800-basePath[5]+basePath[6]:
                        length*(1-clock.Progress(.25/(2-previous)));
                    clock=clock.Shift(length,rate,(2-start)/(2-previous),change,gap+change);
                    if(!clock.Active)throw new Exception("Clear segment rejected "+speed+" at "+start);
                    length=gap+change;previous=start;rate=clock.EntryRate;
                    for(int j=1;j<=25;j++){
                        double time=start+.01*j,x=basePath[13+3*(25*(step-1)+j-1)];
                        for(int i=1;i<=step;i++)x+=(i%2==1?1:-1)*EndCorrection((time-.25*i)/(2-.25*i));
                        double actual=800+(step%2)-length*(1-clock.Progress(.01*j/(2-start)));
                        if(!(Math.Abs(x-actual)<1e-8))throw new Exception("Reference mismatch "+actual+" / "+x);
                        verified++;
                    }
                }
            }
            foreach(int side in new[]{1,-1}){
                foreach(var test in new[]{new[]{.25,1.0,1.0},new[]{1.6,-1.0,1},new[]{1.8,-1.0,0},
                    new[]{.25,2.0,0},new[]{1.6,1.5,1}}){
                    var b=Fresh();
                    b.Room.CheckClockSweep(b,side,test[0],test[1],test[2]>0);
                }
            }
            var empty=new GripClock();
            var first=empty.Shift(800,1,.20,-1,42.776);
            double lateGap=42.776*(1-first.Progress(.625));
            Check(verified==525&&first.Active&&Near(lateGap,2.86016748046875)&&
                !first.Shift(42.776,first.EntryRate,.375,-1,lateGap-1).Active&&
                !empty.Shift(800,1,.1,-1,6.008).Active,
                "525 konumda birikimli dal düzeltmesi tam geçmişle aynı, son anda geri dönen eğri kabul edilmiyor");
        }
    }
}
