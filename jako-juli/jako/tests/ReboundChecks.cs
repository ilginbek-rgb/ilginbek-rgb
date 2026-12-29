using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void ReboundChecks(){
            int retained=0,rejected=0;double worst=0;
            foreach(int side in new[]{1,-1})foreach(int advance in new[]{40,60,80,100,120})
            foreach(int hz in new[]{17,25,60}){
                var b=Fresh();var room=b.Room;b.Time=1000;b.Station=b.Target=side==1?Place.Yemlik:Place.Suluk;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
                double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
                var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
                Func<Point,Point> project=p=>origin+(Vector)p*scale;
                Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
                var profile=scene.BranchProfile().Select(project).ToArray();
                room.SetRail(profile,new Rect[0],true);
                var obstacle=new Rect(side==1?1548:1500,863,124,108);
                room.Peer=new NeighbourHabitat{Session="second",Scale=1,Body=obstacle,
                    Left=new Point(807,942),Right=new Point(1217,942)};
                Rect sole=Rect.Empty;
                Func<Point> frame=()=>{
                    scene.Pose(b);var body=box(scene.BirdBounds());var feet=project(scene.GroundBelowFeet());
                    var parts=scene.ContactParts().Select(box).ToArray();
                    scene.MeasureFlightLayout(room,body,feet,parts,scale);
                    var shift=room.Position(b,body);
                    sole=parts[BodyProjection.Feet];sole.Offset(shift);
                    return feet+shift;
                };
                var foot=frame();
                b.Target=side==1?Place.Suluk:Place.Yemlik;b.Action=Act.Ucuyor;b.Elapsed=0;
                b.Duration=room.ResidentOverflight(b);
                if(b.Duration<=0)throw new Exception("Missing crossing");
                for(int n=0;n<=b.Duration*hz;n++){
                    double at=n/(double)hz;b.Elapsed=(int)at;b.Time=1000+b.Elapsed;b.Fraction=at-b.Elapsed;
                    var next=obstacle;next.Offset(side*advance*Life.Unit((at/b.Duration-.76)/.22),0);room.Peer.Body=next;
                    foot=frame();
                }
                var grip=RoomTravel.OnRail(profile,foot.X);
                if(!room.Blocked||!sole.Contains(grip))throw new Exception("Missing loaded contact");
                var seed=b.Seed;var intention=b.Mind.Intention;
                b.Fraction=1.0/hz;
                if(b.Duration>1){
                    b.Elapsed--;
                    if(room.RetainResidentGrip(b))throw new Exception("Premature capture");
                    b.Elapsed++;
                }
                b.Fraction=0;
                if(room.RetainResidentGrip(b)){
                    if(room.Travelling||room.Abroad||room.Blocked||!b.Mind.Travel.RestGrip.HasValue||
                       seed!=b.Seed||intention!=b.Mind.Intention)throw new Exception("Unstable support");
                    retained++;
                    b.Action=Act.Bakiniyor;b.Elapsed=0;
                    var planted=frame();
                    worst=Math.Max(worst,(planted-foot).Length);
                }else{
                    if(side!=-1||advance!=120||!room.Travelling)throw new Exception("Unexpected release");
                    rejected++;
                }
            }
            Console.WriteLine("    Tutuş {0}, uygun olmayan uç {1}, en büyük düzeltme {2:F4} px",retained,rejected,worst);
            Check(retained==27&&rejected==3&&worst<5,
                "Hareketli komşuyla aynı dala inişte doğrulanmış tutuş korunuyor, sığmayan uç iniş sayılmıyor");
        }
    }
}
