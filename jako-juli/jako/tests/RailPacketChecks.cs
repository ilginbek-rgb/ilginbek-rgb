using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // Already in flight on a straight, revised path. No life step.
        // Each line of coordinates is delivered before the next draw.
        internal double[] RailPacket(Bird b,int side,double age,double[] reports){
            var goal=new Point(side*800,0);
            ApproachSetup(goal,0,side);
            b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;
            b.Duration=5;b.Elapsed=2;b.Fraction=.325;
            outbound=true;perchStation=b.Target;supportSession="test-packet";gripFraction=.5;
            to=goal-HomeAnchor(b.Target);lastSupport=goal;
            homeFeet=new Point();routeStart=footTurn=LegProgress(b);
            Peer=new NeighbourHabitat{Session=supportSession,Body=Rect.Empty,Scale=1,Fixtures=new Rect[0]};
            ReplanClearance(goal,new Vector(side*400,0),2);
            var seed=b.Seed;var decision=b.Mind.Intention;
            b.Elapsed=2+(int)(.325+age);b.Fraction=.325+age-(b.Elapsed-2);
            double phase=LegProgress(b);
            var shown=OnPath(goal,AirProgress(phase));
            displayed=shown-homeFeet;
            var old=OnPath(goal,AirProgress(phase-.025/5));
            double turns=StrokeTurns(b,phase);
            double direction,reach;FootApproach(b,phase,out direction,out reach);
            foreach(double x in reports){
                Peer.Left=new Point(x*side-100,0);Peer.Right=new Point(x*side+100,0);
                CheckSupport(b);
            }
            var end=FlightGoal(b);
            if(!Travelling||!outbound||Blocked||incoming.HasValue||!ClearSweep(end,phase)||
                Math.Abs(end.X*side-reports[reports.Length-1])>1e-8||b.Seed!=seed||b.Mind.Intention!=decision||
                b.Target!=Place.Suluk||b.Action!=Act.Ucuyor||b.Duration!=5||LegProgress(b)!=phase)
                throw new Exception("Packet changed the grip or flight");
            double after,offset;FootApproach(b,phase,out after,out offset);
            var now=OnPath(end,AirProgress(phase));
            var later=OnPath(end,AirProgress(phase+.010/5));
            return new[]{(double)side,age,reports.Length,reports[0],end.X*side,shown.X*side,
                (shown.X-old.X)*side/.025,(now.X-shown.X)*side,side*(later.X-shown.X),
                (end.X-departure.X)*entryRate/((FlightPath.Contact-routeStart)*5)*side,
                Math.Abs(StrokeTurns(b,phase)-turns),Math.Abs(after-direction),Math.Abs(offset-reach),
                (carriedTravel-TravelSinceRelease(end,AirProgress(phase))).Length,
                pathLength[PathSegments],carriedTravel.X};
        }
    }

    public static partial class Checks
    {
        static double[][] RailPacketRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})
            foreach(double age in new[]{.25,1.855}){
                double end=age==.25?802:798.25;
                double sign=age==.25?1:-1;
                foreach(var series in new[]{
                    new[]{end},new[]{end+1.25*sign,end},new[]{800+sign,end},
                    new[]{800+.5*sign,800+sign,800+1.5*sign,end},
                    new[]{end-sign*.5,end+sign*1.5,end,end},
                    new[]{end,end},new[]{end+sign*2,end}}){
                    var b=Fresh();
                    rows.Add(b.Room.RailPacket(b,side,age,series));
                }
            }
            return rows.ToArray();
        }
        static void RailPacketChecks(){
            var rows=RailPacketRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];var reference=rows[i-i%7];
                for(int j=4;j<r.Length;j++)
                    if(!(Math.Abs(r[j]-reference[j])<1e-8))
                        throw new Exception("Packet mismatch at "+i+" field "+j);
                if(Math.Abs(r[7])+r[10]+r[11]+r[12]+r[13]>1e-8||
                    !Near(r[9],r[1]==.25?478.0625:21.21561325)||r[8]<=0)
                    throw new Exception("Pose or velocity mismatch at "+i);
            }
            Check(rows.Length==28,"Dalın aynı andaki küçük düzeltmeleri hızı, çizilen konumu veya ayak uzanımını değiştirmiyor");
        }
    }
}
