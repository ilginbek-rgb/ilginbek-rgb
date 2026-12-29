using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // Two polls 250 ms apart. ApproachSetup creates the already airborne
        // geometry. Advancing its clock does not run the decision model.
        internal double[] FineRail(Bird b,int side,double step,double speed,int axis,bool repeat){
            var goal=new Point(side*800,0);
            ApproachSetup(goal,0,side);
            b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;
            b.Duration=5;b.Elapsed=2;b.Fraction=.325;
            outbound=true;perchStation=b.Target;supportSession="test-fine";gripFraction=.5;
            to=goal-HomeAnchor(b.Target);lastSupport=goal;
            homeFeet=new Point();routeStart=footTurn=LegProgress(b);
            Peer=new NeighbourHabitat{Session=supportSession,Body=Rect.Empty,Scale=1,Fixtures=new Rect[0]};
            ReplanClearance(goal,new Vector(side*speed,0),2);
            var seed=b.Seed;var intent=b.Mind.Intention;
            double jump=0,advance=0,incomingSpeed=0,revised=0,start=0,phaseError=0,peak=0;
            for(int i=1;i<=2;i++){
                double age=1.35+.25*i;
                b.Elapsed=2+(int)(.325+age);b.Fraction=.325+age-(b.Elapsed-2);
                double phase=LegProgress(b);
                var shown=OnPath(goal,AirProgress(phase));
                displayed=shown-homeFeet;
                var prior=OnPath(goal,AirProgress(phase-.025/5));
                var velocity=(shown-prior)/.025;
                double direction,reach;FootApproach(b,phase,out direction,out reach);
                double turns=StrokeTurns(b,phase);
                goal+=axis==0?new Vector(side*step,0):new Vector(0,step);
                for(int pass=repeat?0:1;pass<=1;pass++){
                    var reported=pass==0?goal+new Vector(.25*side,-.125):goal;
                    Peer.Left=reported-new Vector(100,0);Peer.Right=reported+new Vector(100,0);
                    CheckSupport(b);
                }
                var end=FlightGoal(b);
                if(!Travelling||!outbound||Blocked||incoming.HasValue||!ClearSweep(end,phase)||
                    (end-goal).Length>1e-8||b.Seed!=seed||b.Mind.Intention!=intent||b.Action!=Act.Ucuyor||
                    b.Target!=Place.Suluk||b.Duration!=5||LegProgress(b)!=phase)
                    throw new Exception("Fine update changed the selected grip or clock");
                double after,offset;FootApproach(b,phase,out after,out offset);
                phaseError=Math.Max(phaseError,Math.Abs(StrokeTurns(b,phase)-turns)+
                    Math.Abs(direction-after)+Math.Abs(reach-offset));
                start=shown.X*side;incomingSpeed=velocity.Length;
                var now=OnPath(end,AirProgress(phase));
                var next=OnPath(end,AirProgress(phase+.010/5));
                jump=(now.X-shown.X)*side;advance=(next.X-shown.X)*side;
                peak=Math.Max(peak,(now-shown).Length);
                revised=entryRate*pathLength[PathSegments]/((FlightPath.Contact-routeStart)*5);
            }
            return new[]{(double)side,step,speed,axis,repeat?1:0,start,goal.X*side,incomingSpeed,
                jump,advance,peak,phaseError,revised};
        }
    }

    public static partial class Checks
    {
        static double[][] FineRailRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})
            foreach(double step in new[]{-1.0,1,-1.5,1.5,-.25,.25})
            foreach(double speed in new[]{400.0,250,525})
            for(int axis=0;axis<2;axis++)
            foreach(bool repeat in new[]{false,true}){
                var b=Fresh();
                rows.Add(b.Room.FineRail(b,side,step,speed,axis,repeat));
            }
            return rows.ToArray();
        }
        static void FineRailChecks(){
            var rows=FineRailRows();
            int backwards=0,changed=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(!(r[9]>0))backwards++;
                if(!(r[10]<1e-8&&r[11]<1e-8))changed++;
                if(i%2!=0)for(int j=5;j<r.Length;j++)
                    if(!(Math.Abs(r[j]-rows[i-1][j])<1e-8))throw new Exception("Repeated fine update "+i+" field "+j);
            }
            Check(rows.Length==144&&changed==0&&backwards==0,
                "144 küçük dal güncellemesinde yer, kanat ve ayak evresi sıçramıyor, sonraki adım ileri");
            // The first update at 1.6 s fits a smooth correction, the
            // second at 1.85 s needs the measured approach and brake cap.
            var example=rows[0];
            Func<double,double> at=d=>800-d*d*d*(1100-1200*d+400*d*d)-EndCorrection(1-d/.4);
            double x=at(.15),v=(x-at(.175))/.025,t=.01/.15;
            double advance=(798-x)*(t*t*(3-2*t)+2.8*t*(1-t)*(1-t));
            Check(Near(example[5],x)&&Near(example[7],v)&&v*.15>2.8*(798-x)&&
                Near(example[12],2.8*(798-x)/.15)&&Near(example[9],advance),
                "İki rapor arası 250 ms olunca yaklaşma hızı ve 10 ms sonraki yer bağımsız hesapla aynı");
            int late=0,quiet=0;
            foreach(int side in new[]{-1,1}){
                foreach(double shift in new[]{-1.0,1.0,-1.5,1.5}){
                    var b=Fresh();
                    var last=b.Room.RailPacket(b,side,1.999,new[]{800+shift});
                    if(Near(last[4],800+shift))late++;
                }
                var still=Fresh();
                var fixedPoint=still.Room.RailPacket(still,side,1.85,new[]{800.0,800.0});
                var noise=Fresh();
                var tiny=noise.Room.RailPacket(noise,side,1.85,new[]{800.0+1e-12});
                if(Near(fixedPoint[14],800)&&Near(tiny[14],800))quiet++;
            }
            Check(late==8&&quiet==2,"Son milisaniyedeki küçük kayma dönüş başlatmıyor, aynı nokta yeni uçuş parçası üretmiyor");
        }
    }
}
