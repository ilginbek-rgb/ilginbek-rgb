using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void CloseFlightChecks(){
            ChangedFlightSurface();
            ProjectedCornerChecks();
            ClimbPitchChecks();
            var solid=new Rect(100,20,30,80);
            var touch=new Rect(80,25,20,20);
            Check(!NeighbourHabitat.Blocks(touch,new Rect(80,65,20,20),solid)&&
                !NeighbourHabitat.Blocks(new Rect(10,25,20,20),touch,solid)&&
                NeighbourHabitat.Blocks(touch,new Rect(80.01,25,20,20),solid)&&
                NeighbourHabitat.Blocks(touch,new Rect(180,30,20,20),solid),
                "Kenar boyunca temas ve ayrılma serbest, küçük bir iç içe geçme ve hızlı kesişme engelleniyor");
            foreach(int x in new[]{982,883,746})CloseFlight(x,25);
            CloseFlight(982,16);
            CloseFlight(746,16);
        }
        static void ClimbPitchChecks(){
            var path=new FlightPath();
            double push=FlightPath.Push,end=FlightPath.DriveEnd;
            double normal=path.TrunkPitch(push),previous=normal;
            bool continuous=true,bounded=true;
            for(int i=0;i<=20;i++){
                double grade=i/20.0;
                Func<double,double> pitch=p=>path.TrunkPitch(p,grade);
                double angle=pitch(push);
                bounded&=angle<=previous&&angle>=normal-5&&pitch(0)==0&&
                    pitch(end)==path.TrunkPitch(end)&&pitch(FlightPath.Contact)==path.TrunkPitch(FlightPath.Contact);
                previous=angle;
                const double h=.00001;
                foreach(double p in new[]{push,end}){
                    double before=(3*pitch(p)-4*pitch(p-h)+pitch(p-2*h))/(2*h);
                    double after=(-3*pitch(p)+4*pitch(p+h)-pitch(p+2*h))/(2*h);
                    continuous&=Math.Abs(before-after)<.001;
                }
            }
            Check(bounded&&previous<normal-4,"Dik kalkışta gövde daha az öne eğiliyor, seyir ve tutuş açısı aynı");
            Check(continuous,"Gövdenin açısal hızı ayak ayrılırken ve seyir açısına dönerken kesilmiyor");
        }
        static void ProjectedCornerChecks(){
            int seen=0;
            foreach(int sign in new[]{-1,1})foreach(double origin in new[]{-1200.0,0,850.0}){
                Func<double,double,Rect> box=(x,y)=>new Rect(origin+(sign<0?-x-10:x),y,10,10);
                var previous=box(0,0);var end=box(1.94,-2);
                var core=box(-20,5);var corner=box(11,9);
                // At half time the bottom clears the obstacle. Pairing
                // opposite coordinate systems invents a hit in the first
                // case and misses the real pixel sweep in the second.
                foreach(bool hit in new[]{false,true}){
                    var old=new Vector(sign*(hit?.35:-.35),0);
                    var next=new Vector(sign*(hit?0:.20),0);
                    var drawn=Rect.Offset(end,next);
                    var neck=new FlightNeck();
                    double offset=neck.Fit(previous,end,next,origin,core,core,new[]{corner},1,1,1,old);
                    double again=neck.Fit(end,end,next,origin,core,core,new[]{corner},1,1,1,next);
                    if(NeighbourHabitat.Blocks(previous,end,corner)||
                        NeighbourHabitat.Blocks(previous,drawn,corner)==hit||
                        NeighbourHabitat.Blocks(Rect.Offset(previous,old),drawn,corner)!=hit||
                        RoomTravel.WingBlocked(previous,end,drawn,corner,old)!=hit||
                        !Near(offset,again)||(hit?offset*sign>=0:offset!=0))
                        throw new Exception("Köşe taramasında iki farklı izdüşüm birleştirildi");
                    seen++;
                }
            }
            Check(seen==12,"İki yönde kanat ve boyun ayrı piksel taramasını koruyor, ara köşede sahte temas üretmiyor");
        }
        static void ChangedFlightSurface(){
            int cases=0;
            foreach(int sign in new[]{-1,1})foreach(bool vertical in new[]{false,true})foreach(double scale in new[]{.75,1.5}){
                Func<double,double,double,double,Rect> rect=(x,y,w,h)=>{
                    if(sign<0)x=-x-w;
                    return vertical?new Rect(240+y*scale,-86+x*scale,h*scale,w*scale):
                        new Rect(-86+x*scale,240+y*scale,w*scale,h*scale);
                };
                var start=rect(0,0,4,8);var end=rect(48,0,4,8);
                var thin=rect(31,1,1,3);var old=rect(24,5,12,3);
                var wide=rect(24,1,12,7);var upper=rect(24,1,12,4);
                var clear=new Rect[0];
                Func<Rect[],Rect[],bool> enters=(solids,prior)=>RoomTravel.EntersChangedSpace(start,end,solids,prior);
                if(!enters(new[]{thin},clear)||enters(new[]{rect(25,8,2,2)},clear)||
                    enters(new[]{rect(52,1,4,2)},clear)||!enters(new[]{rect(51.5,1,4,2)},clear))
                    throw new Exception("Uçuş aralığında ince engel ve teğet temas ayrılmadı");
                if(!enters(new[]{old,thin},new[]{old})||!enters(new[]{wide},new[]{old})||
                    enters(new[]{wide},new[]{old,upper})||enters(new[]{old,upper},new[]{wide})||
                    enters(new[]{rect(27,5.5,4,1)},new[]{old}))
                    throw new Exception("Katı yüzeyin bölünmesi, daralması veya genişlemesi yanlış yorumlandı");
                cases++;
            }
            Check(cases==8,"Sekiz yön ve ölçekte, iki uçuş örneği arasındaki ince engel ölçülüyor, teğet veya yeniden bölünmüş yüzey yolu kesmiyor");
            var random=new Random(710);
            Func<Rect> shape=()=>new Rect(random.Next(18),random.Next(18),random.Next(1,9),random.Next(1,9));
            int blocked=0,clearPaths=0;
            for(int i=0;i<180;i++){
                var from=shape();var to=shape();
                var known=Enumerable.Range(0,6).Select(k=>shape()).ToArray();
                var current=known.Take(i%6).Concat(new[]{shape(),shape()}).ToArray();
                bool expected=false;
                for(int y=0;y<25&&!expected;y++)for(int x=0;x<25&&!expected;x++){
                    var centre=new Point(x+.5,y+.5);
                    if(current.Any(s=>s.Contains(centre))&&!known.Any(s=>s.Contains(centre)))
                        expected=NeighbourHabitat.Blocks(from,to,new Rect(x,y,1,1));
                }
                if(RoomTravel.EntersChangedSpace(from,to,current,known)!=expected||
                    RoomTravel.EntersChangedSpace(to,from,current.Reverse().ToArray(),known.Reverse().ToArray())!=expected)
                    throw new Exception("Değişen katı cisim sınırı bağımsız alan ölçümünden ayrıldı · "+i);
                if(expected)blocked++;else clearPaths++;
            }
            Check(blocked>0&&clearPaths>0,"180 çapraz ve boyutu değişen geçişte yeni engel hesabı tek tek dolu hücrelerle iki yönde de eşleşiyor");
        }
        // Reproduce measured layouts with the renderer, including an
        // actual turnaround, a second takeoff and the final load-bearing frame.
        // This is a synthetic individual. Never steer the running simulation.
        static void CloseFlight(int peerX,int hz,NeighbourHabitat measured=null,bool steep=false,double firstFrame=0,
                                int expectedSeconds=0,double speedLimit=320,double verticalLimit=double.PositiveInfinity,
                                double climbLimit=double.PositiveInfinity){
            var b=Fresh();b.ScreenBird=true;b.ScreenLeft=true;b.Time=1000;
            b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Meet;b.Action=Act.Izliyor;
            var room=b.Room;var scene=new AviaryScene{Width=490,Height=268};
            ArrangeView(scene,490,268);scene.Pose(b);
            double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
            var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
            Func<Point,Point> project=p=>origin+(Vector)p*scale;
            Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
            foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
            var peer=measured??new NeighbourHabitat{Session="rail",Scale=1,Body=new Rect(peerX,804,183,183),
                Left=new Point(807,942),Right=new Point(1217,942),
                Fixtures=new[]{new Rect(741,933,62,25),new Rect(1222,933,60,25)}};
            room.UpdatePeer(peer);room.Seen=peer.Body;room.SeenAt=DateTime.UtcNow;
            var blockedRail=peer.OccupiedBody.Where(p=>p.Top<=peer.Left.Y&&p.Bottom>=peer.Left.Y).ToArray();
            var obstacles=peer.OccupiedBody.Concat(peer.Fixtures).ToArray();
            room.Sights=new[]{
                new PerchSight{Surface=peer,Start=0,End=(blockedRail.Min(p=>p.Left)-808.0)/410,Captured=room.SeenAt},
                new PerchSight{Surface=peer,Start=(blockedRail.Max(p=>p.Right)+1-807)/410,End=1,Captured=room.SeenAt}
            }.Where(s=>s.End>s.Start).ToArray();
            int hits=0,blocks=0;
            double headGap=0;
            var trunk=new Point();
            var wrist=new double[2];
            Func<Point> draw=()=>{
                scene.Pose(b);var feet=project(scene.GroundBelowFeet());var body=box(scene.BirdBounds());
                var parts=scene.ContactParts().Select(box).ToArray();scene.MeasureFlightLayout(room,body,feet,parts,scale);
                var offset=room.Position(b,body);
                var core=parts[0];
                trunk=new Point(core.X+.5*core.Width,core.Y+.5*core.Height)+offset;
                headGap=parts[BodyProjection.Head].Left+offset.X-peer.Body.Right;
                if(room.Blocked)blocks++;
                foreach(var part in parts){
                    if(part.IsEmpty)continue;
                    var p=Shift(part,offset);
                    var displayed=Shift(part,new Vector(Math.Round(offset.X),Math.Round(offset.Y)));
                    if(obstacles.Any(q=>NeighbourHabitat.Penetrates(p,q)||
                        measured!=null&&NeighbourHabitat.Penetrates(displayed,q)))hits++;
                }
                // Measure the real distal bands relative to the projected trunk
                // so mere vertical transport never passes for a wingbeat.
                for(int side=0;side<2;side++){
                    var band=parts[(side==0?BodyProjection.LeftWing:BodyProjection.RightWing)+2];
                    wrist[side]=.5*(band.Top+band.Bottom-parts[0].Top-parts[0].Bottom);
                }
                return feet+offset;
            };
            var start=draw();var last=start;var goal=room.Candidate(room.SeenAt);
            if(goal==null)throw new Exception("Görünür dalda kavrama bulunamadı");
            double middleSum=0,nearSum=0;
            for(int leg=0;leg<2;leg++){
                var target=leg==0?Place.Yemlik:Place.Tunek;
                var intention=b.Mind.Intention;var seed=b.Seed;
                double started=b.Time;
                b.Fraction=firstFrame/hz;
                int duration=room.Begin(b,target,leg==0?Act.Izliyor:Act.Dinleniyor);
                if(duration<=0)throw new Exception("Uçuş ayağı açılamadı");
                b.Target=target;b.Duration=duration;b.Action=Act.Ucuyor;b.Elapsed=0;
                double reverse=0,step=0,hold=0,longest=0,high=-1e6,low=1e6;
                double launchY=last.Y,earlyRise=double.NaN,previousTime=0;
                var previousSpeed=new Vector();
                double peakTurn=0;
                var lastTrunk=trunk;
                var trunkSpeed=new Vector();
                double trunkTurn=0,drop=0,vertical=0,longestDrop=0;
                double steepRise=0,grade=room.LaunchGrade;
                // Replay the displayed positions into a separate sensory
                // trace. The second read of each pose must add no evidence.
                var memory=new FlightTiming();
                var endpoint=leg==0?goal.Value:start;
                double unit=(project(scene.Support(Place.Suluk))-project(scene.Support(Place.Tunek))).Length;
                var trace=steep?new FlightTimingTrace(last,endpoint,unit,0,memory,duration):null;
                for(int i=0;i<=duration*hz;i++){
                    double time=Math.Min(duration,(i+firstFrame)/hz),phase=time/duration;
                    b.Elapsed=(int)time;b.Time=started+b.Elapsed;b.Fraction=time-b.Elapsed;
                    if(i%Math.Max(1,hz/4)==0)room.CheckSupport(b);
                    var p=draw();
                    var movement=(trunk-lastTrunk)*hz;
                    if(phase>=FlightPath.Push&&phase<=FlightPath.Contact&&Math.Abs(movement.X)<25&&movement.Y< -80)
                        steepRise-=movement.Y/hz;
                    if(phase>.5&&phase<=FlightPath.Contact){
                        trunkTurn=Math.Max(trunkTurn,(movement-trunkSpeed).Length*hz);
                        drop=Math.Max(drop,(p.Y-last.Y)*hz);
                        // The trunk can still look as if it fell straight down
                        // when the toes are already reaching across the rail.
                        if(Math.Abs(movement.X)<25&&movement.Y>100)vertical+=movement.Y/hz;
                        else vertical=0;
                        longestDrop=Math.Max(longestDrop,vertical);
                    }
                    trunkSpeed=movement;lastTrunk=trunk;
                    if(trace!=null){
                        trace.Observe(p,endpoint,time,room.Touchdown);
                        trace.Observe(p,endpoint,time,room.Touchdown);
                        var speed=(p-last)*hz;
                        if(phase>.16&&phase<FlightPath.FootDescent)
                            peakTurn=Math.Max(peakTurn,(speed-previousSpeed).Length*hz);
                        previousSpeed=speed;
                    }
                    if(steep&&leg==1&&previousTime<.4&&time>=.4)
                        earlyRise=launchY-AviaryGeometry.Mix(last.Y,p.Y,(.4-previousTime)/(time-previousTime));
                    previousTime=time;
                    double dx=p.X-last.X;
                    step=Math.Max(step,Math.Abs(p.Y-last.Y)*hz);
                    if(phase<FlightPath.Contact)reverse+=Math.Max(0,leg==0?dx:-dx);
                    if(phase>.22&&phase<.79&&Math.Abs(dx)*hz<25)hold+=1.0/hz;else hold=0;
                    longest=Math.Max(longest,hold);
                    if(leg==0?phase>=.72&&phase<=.86:phase>=.10&&phase<=.26){
                        double relative=(wrist[0]+wrist[1])*.5;
                        high=Math.Max(high,relative);low=Math.Min(low,relative);
                    }
                    last=p;
                }
                double error=(last-(leg==0?goal.Value:start)).Length;
                // This projection includes torso pitch and leg extension.
                // A smooth foot trajectory alone can still hide a body snap.
                if(steep&&leg==0){
                    Console.WriteLine("    Gövde ivmesi {0:F1} px/s², alçalma {1:F1} px/s",trunkTurn,drop);
                    Check(trunkTurn>0&&trunkTurn<4250&&drop>0&&drop<390&&error<.01,
                        "Aynı kavrama noktasına yaklaşırken gövde ivmesi ve ayağın alçalma hızı sınırlı · "+peerX+" / "+hz);
                }
                if(trace!=null){
                    trace.Finish(memory,duration,1);
                    Check(memory.Valid()&&Near(memory.Evidence.Sum(),1)&&memory.Midflight!=null&&
                        memory.Midflight.Arc!=null&&Near(memory.Midflight.Arc.Moments.Mass,1),
                        "Aynı gövde konumunun iki okumasında tek süre ve tek yay deneyimi · "+peerX+" / "+hz+" / "+leg);
                    Console.WriteLine("    Yön değişiminde en yüksek ivme {0:F1} px/s²",peakTurn);
                    Check(peakTurn>0&&peakTurn<5200&&(leg==0||step<284),
                        "Dik geçişte erken itişi izleyen hız ve inişe dönüş ivmesi sınırlı · "+peerX+" / "+hz+" / "+leg);
                }
                // Regression limits for this projection only. At 400 ms
                // measure the moving frame separately from the wrist stroke.
                if(steep&&leg==1){
                    Console.WriteLine("    İlk 400 ms · yükselme {0:F2} px, telek hareketi {1:F2} px",earlyRise,high-low);
                    Check(earlyRise>15&&earlyRise<28&&high-low>65,
                        "Dar kalkışta ilk itiş sınırlı, serbest kanadın gövdeye göre vuruşu korunuyor · "+peerX+" / "+hz);
                }
                if(peerX==746&&leg==0){
                    Console.WriteLine("    Açık dalda baş ile komşu sınırı arası {0:F1} px",headGap);
                    Check(headGap>=0&&headGap<peer.Body.Width*.20,
                        "Yönelinen noktaya kadar açık dal varken kalkışa en yakın uçta kalınmıyor · "+hz);
                }
                Console.WriteLine("    x={0} · {1} Hz · ayak {2} · geri {3:F2} px, yavaş bölüm {4:F2} s, dikey {5:F1} px/s, telek aralığı {6:F1} px, kavrama farkı {7:F2} px, engel {8}, kesişme {9}",
                    peerX,hz,leg,reverse,longest,step,high-low,error,blocks,hits);
                Check(room.Touchdown&&blocks==0&&hits==0&&reverse<.05&&step<470&&longest<.34&&high-low>7&&error<=2&&
                    b.Seed==seed&&b.Mind.Intention==intention,
                    "Dar alanda gövdeyi geri itmeden telek hareketi ve destek teması korunuyor · "+peerX+" / "+hz+" / "+leg);
                Life.AfterRoomFrame(b);
                if(room.Travelling||room.Abroad!=(leg==0))throw new Exception("Temas geri uçuşa dönüştü");
                if(leg==1&&!double.IsInfinity(climbLimit)){
                    var timing=b.Mind.Travel.Timing;
                    Console.WriteLine("    Kalkış eğimi {0:F3}, dike yakın yükseliş {1:F2} px, zaman kanıtı {2:F3}",
                        grade,steepRise,timing.Evidence.Sum());
                    Check(grade>.9&&grade<=1&&steepRise<climbLimit&&high-low>75&&error<.01&&duration==5,
                        "Dik kalkışta gövde başa takılmadan ilerliyor, kanat ve kavrama korunuyor · "+hz);
                    Check(timing.Valid()&&timing.Touchdown!=null&&Near(timing.Evidence.Sum(),2*b.Traits.LearningRate),
                        "Dar alandaki iki temiz tutuş zaman belleğine birer kez geçti · "+hz);
                }
                if(leg==0&&expectedSeconds>0){
                    var timing=b.Mind.Travel.Timing.Touchdown;
                    Check(duration==expectedSeconds&&trunkTurn<3500&&drop<speedLimit&&error<.01&&timing!=null&&
                        Math.Abs(timing.Moments.Age+timing.Moments.Delay-duration*FlightPath.Contact)<.0005,
                        "Aynı uçuş süresinde dala dönüş yumuşuyor ve ilk ayak hizası belleğe geçiyor · "+hz+" Hz");
                    if(!double.IsInfinity(verticalLimit)){
                        Console.WriteLine("    Gövde ivmesi {0:F1} px/s², ayak hızı {1:F1} px/s, dik iniş {2:F2} px",
                            trunkTurn,drop,longestDrop);
                        Check(longestDrop<verticalLimit,
                            "Komşunun son iki kenarını geçerken gövdenin dik inişi sınırlı · "+peerX+" / "+hz);
                    }
                }
                if(steep){
                    // The isolated trace above and the actual sensory pathway
                    // must agree after each leg, not just on a clean takeoff.
                    var stored=b.Mind.Travel.Timing;
                    double weight=Math.Min(1,b.Traits.LearningRate)*(leg+1);
                    middleSum+=memory.Midflight.Relation.Middle;
                    nearSum+=memory.Midflight.Relation.Arrival;
                    Check(stored.Valid()&&stored.Midflight!=null&&stored.Midflight.Arc!=null&&stored.Touchdown!=null&&
                        Near(stored.Evidence.Sum(),b.Traits.LearningRate*(leg+1))&&
                        Near(stored.Midflight.Arc.Moments.Mass,weight)&&Near(stored.Touchdown.Moments.Mass,weight)&&
                        Near(stored.Midflight.Relation.Middle,middleSum/(leg+1))&&
                        Near(stored.Touchdown.Moments.Age,nearSum/(leg+1)),
                        "Ölçülen geçişle aynı orta nokta ve ayak yaklaşma zamanı belleğe bir kez geçti · "+
                        peerX+" / "+hz+" / "+leg+" / "+firstFrame);
                }
                if(leg==1)break;
                b.ScreenLeft=false;b.Action=Act.Izliyor;b.Time=1008;b.Elapsed=0;
                for(int i=0;i<hz;i++){b.Fraction=i/(double)hz;last=draw();}
                b.Time=1009;b.Fraction=0;
            }
        }
    }
}
