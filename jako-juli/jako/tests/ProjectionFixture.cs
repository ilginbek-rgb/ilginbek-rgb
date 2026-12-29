using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    // Test assembly only. Use positions on a geometric path and compare
    // the clearance estimate with the projection that actually draws it.
    internal sealed partial class RoomTravel
    {
        internal void ProjectionCase(int path,int motion,int side,double scale){
            departure=new Point();
            var end=new Point(side*7*scale,path==1?-2*scale:0);
            toDepth=path==2?-3*scale:0;
            for(int i=1;i<PathSegments;i++){
                double u=Knot(i),arch=4*u*(1-u);
                pathRise[i]=path==1?1.8*arch*scale:path==2?2.25*arch*arch*scale:0;
            }
            if(motion>=3){
                footTurn=0;
                Travelling=true;
                if(motion<=5){
                    routeStart=.31;
                    entryRate=(motion-3)*1.4;
                }else interruptedPhase=motion==6?.93:1;
            }
            IntegratePath(end,motion==2?scale:0);
            if(motion==1)releaseRate=FlightPath.ReleaseRate/Math.Sqrt(3);
            if((motion==2)!=(turnTime!=null)||FreshLaunch!=(motion<3))
                throw new Exception("Wrong projection case");
        }
        internal double[] ProjectionErrors(int path,int motion,int side,double scale){
            ProjectionCase(path,motion,side,scale);
            double push=Math.Max(PushOff,routeStart);
            double previous=-1,delay=0,error=0,at=0;
            int plateau=0,edges=0;
            // Keep the 80 intervals in the first sweep distinct from the
            // 512 used for the corridor. Also sample between their points.
            double first=0,second=0;
            foreach(int n in new[]{80,PathSegments,4096}){
                previous=-1;
                for(int i=0;i<=n;i++){
                    double u=i/(double)n;
                    double t=TimeAtDistance(u);
                    if(!(t>=0&&t<=1&&t>=previous))throw new Exception("Non-monotone phase");
                    if(t==previous)plateau++;
                    if((i==0&&t!=0)||(i==n&&t!=1))edges++;
                    double roundTrip=AirProgress(push+t*(FlightPath.Contact-push));
                    double delta=Math.Abs(SamplePath(pathLength,roundTrip)-SamplePath(pathLength,u));
                    if(!(delta>=0))throw new Exception("Invalid distance");
                    if(n==80)first=Math.Max(first,delta);
                    if(n==PathSegments)second=Math.Max(second,delta);
                    if(delta>error){error=delta;at=u;}
                    previous=t;
                }
            }
            // Use the ordinary arc before adding any obstacle clearance.
            // Compare the top of the same rectangle at the same path position
            // against a reference phase from a separate 52-step bisection.
            projectedRise=scale;
            localFlight=new FlightPath(new FlightPlan{From=Place.Tunek,To=Place.Suluk,Mass=380},7);
            var arrival=new Point(side*7*scale,path==1?-2*scale:0);
            var box=new Rect(-scale/2,-scale,scale,scale);
            double firstTop=0,secondTop=0;
            foreach(int n in new[]{80,PathSegments,-PathSegments})
            for(int i=0;i<=Math.Abs(n);i++){
                double u=n<0?Knot(i):i/(double)n;
                double target=SamplePath(TravelClock,u)/TravelClock[PathSegments];
                double a=0,b=1;
                for(int j=0;j<52;j++){
                    double m=.5*(a+b);
                    if(DistanceAtTime(m)<target)a=m;else b=m;
                }
                double expected=u==0?0:u==1?1:(a+b)*.5;
                delay=Math.Max(delay,Math.Abs(TimeAtDistance(u)-expected));
                if(n<0)continue;
                double t=push+expected*(FlightPath.Contact-push);
                double predicted=UnraisedBody(arrival,box,0,push,u).Top;
                double delta=Math.Abs(predicted-(box.Top+arrival.Y*u+ForecastOffset(t,u).Y));
                if(!(delta>=0))throw new Exception("Invalid silhouette");
                if(n==80)firstTop=Math.Max(firstTop,delta);
                else secondTop=Math.Max(secondTop,delta);
            }
            return new double[]{path,motion,side,scale,first,second,error,at,delay,plateau,edges,firstTop,secondTop,TimeAtDistance(.37)};
        }
    }

    public static partial class Checks
    {
        static double[][] ProjectionSweep(){
            var rows=new List<double[]>();
            for(int path=0;path<3;path++)
            for(int motion=0;motion<8;motion++)
            foreach(int side in new[]{-1,1})
            foreach(double scale in new[]{64,113,176})
                rows.Add(new RoomTravel().ProjectionErrors(path,motion,side,scale));
            return rows.ToArray();
        }
    }
}
