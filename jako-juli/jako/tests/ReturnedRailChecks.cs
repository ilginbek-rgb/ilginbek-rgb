using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // An airborne geometry only. Compare a stationary support with
        // repeated coordinates corrected before any flight time elapses.
        internal double[] ReturnedRail(Bird b,int side,double speed,int mode,int count,bool depth){
            var goal=new Point(side*800,0);
            ApproachSetup(goal,0,side);
            b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;
            b.Duration=5;b.Elapsed=2;b.Fraction=.325;
            outbound=true;perchStation=b.Target;supportSession="test-return";gripFraction=.5;
            to=goal-HomeAnchor(b.Target);lastSupport=goal;
            homeFeet=new Point();routeStart=footTurn=LegProgress(b);toDepth=depth?150:0;
            Peer=new NeighbourHabitat{Session=supportSession,Body=Rect.Empty,Scale=1,Fixtures=new Rect[0]};
            ReplanClearance(goal,new Vector(side*speed,0),2);
            var seed=b.Seed;var decision=b.Mind.Intention;
            double first=0,advance=0,atSix=0;
            var samples=new List<double>();
            for(int i=1;i<=7;i++){
                double age=.25*i;
                b.Elapsed=2+(int)(.325+age);b.Fraction=.325+age-(b.Elapsed-2);
                double phase=LegProgress(b);
                var pos=OnPath(goal,AirProgress(phase));
                displayed=pos-homeFeet;
                if(i==6)atSix=pos.X*side;
                double dir,reach;FootApproach(b,phase,out dir,out reach);
                double stroke=StrokeTurns(b,phase);
                var expected=goal;
                if(mode==2)expected.X+=side*(i%2==1?1:-1);
                for(int pass=0;pass<=count;pass++){
                    var reported=pass==count?expected:goal+new Vector(side*(pass==0?1:-1),mode==1?.5:0);
                    Peer.Left=reported-new Vector(100,0);Peer.Right=reported+new Vector(100,0);
                    if(mode==3&&pass==count){
                        double y=StripEdge(lastSupport,side*430,44,PathSegments)-8;
                        Peer.Fixtures=new[]{new Rect(side*430-22,y,44,BoxSide)};
                    }
                    CheckSupport(b);
                }
                goal=expected;
                double after,offset;FootApproach(b,phase,out after,out offset);
                if(!Travelling||!outbound||Blocked||incoming.HasValue||(FlightGoal(b)-goal).Length>1e-8||
                    !ClearSweep(goal,phase)||b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Ucuyor||
                    b.Target!=Place.Suluk||b.Duration!=5||LegProgress(b)!=phase||
                    Math.Abs(after-dir)+Math.Abs(offset-reach)+Math.Abs(StrokeTurns(b,phase)-stroke)>1e-8)
                    throw new Exception("Changed grip, movement or clock");
                if(mode==3){
                    if(crossings.Count==0||plannedSolids.Length==0||routeStart!=phase)
                        throw new Exception("New solid lost when endpoint returned");
                    return new[]{(double)crossings.Count};
                }
                var now=OnPath(goal,AirProgress(phase));
                if((now-pos).Length>1e-8)throw new Exception("Discontinuous report");
                var next=OnPath(goal,AirProgress(phase+.010/5));
                if(i==1){first=next.X*side;advance=(next.X-pos.X)*side;}
                for(int j=1;j<=25;j++){
                    double u=AirProgress(phase+j*.01/5);
                    var p=OnPath(goal,u);
                    samples.Add(p.X*side);samples.Add(p.Y);samples.Add(DepthAt(u));
                }
            }
            samples.InsertRange(0,new[]{(double)side,speed,mode,count,depth?1:0,first,advance,atSix,
                entryRate,routeStart,carriedTravel.X,footTurn,fromDepth});
            return samples.ToArray();
        }
    }

    public static partial class Checks
    {
        static double[][] ReturnedRailRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})
            foreach(double speed in new[]{400.0,250,475})
            foreach(bool depth in new[]{false,true})
            foreach(int mode in new[]{0,1,2})
            for(int count=0;count<=2;count++){
                var b=Fresh();
                rows.Add(b.Room.ReturnedRail(b,side,speed,mode,count,depth));
            }
            return rows.ToArray();
        }
        static void ReturnedRailChecks(){
            var rows=ReturnedRailRows();
            for(int i=0;i<rows.Length;i++){
                var reference=rows[i-i%3];
                for(int j=5;j<reference.Length;j++)
                    if(!(Math.Abs(rows[i][j]-reference[j])<1e-7))
                        throw new Exception("Return drift "+i+" field "+j);
            }
            foreach(int side in new[]{1,-1}){
                var b=Fresh();
                b.Room.ReturnedRail(b,side,400,3,1,false);
            }
            Check(rows.Length==108&&Near(rows[0][7],725)&&Math.Abs(rows[0][7]-rows[6][7])>.1,
                "Aynı andaki geçici dal bilgisi yedi güncellemede birikmiyor, gerçek kayma korunuyor");
        }
    }
}
