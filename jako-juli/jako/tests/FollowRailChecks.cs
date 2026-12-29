using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        internal bool RaisedRail(Bird b,int side,bool depth,bool repeated){
            var goal=new Point(side*800,0);
            ApproachSetup(goal,0,side);
            b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;
            b.Duration=5;b.Elapsed=2;b.Fraction=.325;
            outbound=true;perchStation=b.Target;supportSession="test-rail";gripFraction=.5;
            to=goal-HomeAnchor(b.Target);lastSupport=goal;
            homeFeet=new Point();routeStart=footTurn=LegProgress(b);
            toDepth=depth?280:0;
            IntegratePath(goal);
            var initial=new Vector(side*400,0);
            entryRate=ReferenceRate(goal,initial,2);
            double x=side*200,y=StripEdge(goal,x,44,PathSegments)-8;
            var rail=new NeighbourHabitat{Session=supportSession,Body=Rect.Empty,Scale=1,
                Fixtures=new[]{new Rect(x-22,y,44,BoxSide)}};
            Peer=rail;
            ReplanClearance(goal,initial,2);
            if(crossings.Count==0||!ClearSweep(goal,routeStart))return false;
            b.Fraction+=.010;
            double phase=LegProgress(b);
            var position=OnPath(goal,AirProgress(phase));
            var expected=(position-departure)/.010;
            if(!(expected.Y<0))return false;
            displayed=position-homeFeet;
            for(int pass=repeated?0:1;pass<=1;pass++){
                var next=goal+new Vector(side*4,pass==0?-12:0);
                rail.Left=next-new Vector(100,0);rail.Right=next+new Vector(100,0);
                CheckSupport(b);
                if(!outbound||!Travelling||(FlightGoal(b)-next).Length>1e-8||
                    (position-departure).Length>1e-8||!ClearSweep(next,phase)||
                    Math.Abs(entryRate-ReferenceRate(next,expected,1.99))>1e-8)return false;
            }
            return true;
        }

        // Start on a previously revised, level path. The destination rail
        // is the only object in the scene. No life tick or sensor input.
        internal double[] FollowRail(Bird b,int side,int axis,double speed,int hz,bool repeat){
            var goal=new Point(side*800,0);
            ApproachSetup(goal,0,side);
            b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;
            b.Duration=5;b.Elapsed=2;b.Fraction=.325;
            outbound=true;perchStation=b.Target;supportSession="test-rail";gripFraction=.5;
            to=goal-HomeAnchor(b.Target);lastSupport=goal;
            homeFeet=new Point();routeStart=footTurn=LegProgress(b);
            Peer=new NeighbourHabitat{Session=supportSession,Body=Rect.Empty,Scale=1,Fixtures=new Rect[0]};
            var initial=new Vector(side*speed,0);
            ReplanClearance(goal,initial,2);
            var seed=b.Seed;var intent=b.Mind.Intention;
            double first=0,worst=0,forecast=0;
            Vector travel=new Vector(),expected=initial;
            // Independent analytic path in two dimensions, no knot table.
            double available=2,dt=1.0/hz;
            Point reference=new Point();
            int updates=hz==4?3:10;
            for(int i=1;i<=updates;i++){
                double age=i*dt;
                b.Elapsed=2+(int)(.325+age);b.Fraction=.325+age-(b.Elapsed-2);
                double phase=LegProgress(b);
                var position=OnPath(goal,AirProgress(phase));
                displayed=position-homeFeet;
                var before=goal-reference;
                double u=dt/available;
                var step=before*(u*u*(3-2*u))+expected*(dt*(1-u)*(1-u));
                // Clip only the measurement window, never the displacement.
                double window=Math.Min(dt,.025),v=(dt-window)/available;
                var anchor=before*(v*v*(3-2*v))+expected*((dt-window)*(1-v)*(1-v));
                var velocity=(step-anchor)/window;
                reference+=step;
                available=2-age;
                goal+=axis==0?new Vector(2*side,0):axis==1?new Vector(-2*side,0):new Vector(0,2);
                var tangent=goal-reference;tangent.Normalize();
                expected=tangent*Vector.Multiply(tangent,velocity);
                // Repeated reports have the same timestamp and final point.
                // The intermediate vertical displacement lasts zero seconds.
                for(int pass=repeat?0:1;pass<=1;pass++){
                    var reported=pass==0?goal+new Vector(0,-18):goal;
                    Peer.Left=reported-new Vector(100,0);Peer.Right=reported+new Vector(100,0);
                    double turns=StrokeTurns(b,phase);
                    double direction,reach;FootApproach(b,phase,out direction,out reach);
                    CheckSupport(b);
                    double after,reachAfter;FootApproach(b,phase,out after,out reachAfter);
                    if(!Travelling||!outbound||Blocked||incoming.HasValue||!ClearSweep(reported,phase)||
                        (FlightGoal(b)-reported).Length>1e-8||(departure-position).Length>1e-8||
                        Math.Abs(routeStart-phase)>1e-9||Math.Abs(LegProgress(b)-phase)>1e-9||
                        Math.Abs(StrokeTurns(b,phase)-turns)>1e-8||Math.Abs(direction-after)>1e-8||
                        Math.Abs(reach-reachAfter)>1e-8||b.Seed!=seed||b.Mind.Intention!=intent||
                        b.Target!=Place.Suluk||b.Action!=Act.Ucuyor||b.Duration!=5)
                        throw new Exception("Rail revision changed the grip, clock or motor phase");
                }
                travel=goal-position;travel.Normalize();
                travel*=entryRate*pathLength[PathSegments]/available;
                if(i==1)first=travel.Length;
                worst=Math.Max(worst,(travel-expected).Length);
                forecast=Math.Max(forecast,(position-reference).Length);
            }
            return new[]{(double)side,axis,speed,hz,repeat?1:0,first,travel.Length,expected.Length,
                side*departure.X,departure.Y,side*reference.X,reference.Y,worst,forecast,updates};
        }
    }

    public static partial class Checks
    {
        static void FollowRailChecks(){
            RailPacketChecks();
            FineRailChecks();
            ReturnedRailChecks();
            GripResponseChecks();
            var rows=FollowRailRows();
            int fast=0,slow=0,repeated=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(!(r[12]<1e-8&&r[13]<1e-8))throw new Exception("Revised speed "+i);
                if(r[4]==0){
                    if(r[3]>40)fast++;else slow++;
                }else{
                    for(int j=5;j<12;j++)if(Math.Abs(r[j]-rows[i-1][j])>1e-8)
                        throw new Exception("Second report changed incoming speed");
                    repeated++;
                }
            }
            Check(fast==72&&slow==54,"Dal yenilendiğinde hız yalnız geçilen süreyle hesaplanıyor, 250 ms aralığı da korunuyor");
            Check(repeated==126,"Aynı andaki ikinci dal bildirimi eski hızı silmiyor veya iki kez yansıtmıyor");
            int curved=0;
            foreach(int side in new[]{-1,1})foreach(bool depth in new[]{true,false})
            foreach(bool repeatedPose in new[]{false,true}){
                var b=Fresh();
                if(b.Room.RaisedRail(b,side,depth,repeatedPose))curved++;
            }
            Check(curved==8,"Sekiz engelli yaklaşmada yükselti ve derinlik hesaba katılıyor, güncel yol açık kalıyor");
        }
        static double[][] FollowRailRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})
            for(int axis=0;axis<3;axis++)
            foreach(double speed in new[]{250.0,400,525})
            foreach(int hz in new[]{4,25,40,50,60,100,120})
            foreach(bool repeat in new[]{false,true}){
                var b=Fresh();
                rows.Add(b.Room.FollowRail(b,side,axis,speed,hz,repeat));
            }
            return rows.ToArray();
        }
    }
}
