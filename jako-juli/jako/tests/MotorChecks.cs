using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double ContactError(Bird bird,BirdMotion pose)
        {
            PoseAt(bird,FlightPath.Contact);
            pose.Sample(bird,bird.Time+bird.Fraction,false);
            double src=AviaryGeometry.WorldX(Life.X(bird.Station)),dst=AviaryGeometry.WorldX(Life.X(bird.Target));
            return (pose.Feet[0].X+FlightPath.FootOffset-dst)/(dst-src);
        }
        static double ProbeLanding(Bird bird,Place from,Place to,double fatigue,double water,BirdMotion motion)
        {
            bird.Station=from;bird.Target=to;bird.Fatigue=fatigue;bird.Water=water;
            bird.Action=Act.Ucuyor;bird.Duration=TravelLearning.Duration(Act.Ucuyor,Math.Abs(Life.X(from)-Life.X(to)));
            bird.Mind.Travel.Motor.Launch(bird);
            return Math.Abs(ContactError(bird,motion));
        }
        static void UnpractisedPerch(BirdMotion motion)
        {
            var sites=(Place[])Enum.GetValues(typeof(Place));
            int cases=0;double totalBefore=0,totalAfter=0;
            for(int id=1;id<=4;id++){
                var b=Fresh();var control=Fresh();b.Id=control.Id=new Guid(id,0,0,new byte[8]).ToString("N");
                var training=(from takeoff in sites where takeoff!=Place.Bulusma
                              from landing in sites where landing!=takeoff&&landing!=Place.Bulusma
                              from fatigue in new[]{.08,.48,.92} from water in new[]{10.0,26.0}
                              select new {takeoff,landing,fatigue,water}).ToArray();
                var order=new Random(710+id);
                for(int pass=0;pass<6;pass++)foreach(var trip in training.OrderBy(trip=>order.Next())){
                    ProbeLanding(b,trip.takeoff,trip.landing,trip.fatigue,trip.water,motion);
                    PoseAt(b,1);b.Mind.Travel.Motor.Complete(b);
                }
                double before=0,after=0;
                foreach(var src in sites)foreach(var dst in sites)if(src!=dst&&(src==Place.Bulusma||dst==Place.Bulusma))
                    foreach(double fatigue in new[]{.15,.37,.65,.82,.96})foreach(double water in new[]{13.0,23.0}){
                        // Measure frozen weights. Each test route includes a perch excluded from training.
                        before+=ProbeLanding(control,src,dst,fatigue,water,motion);
                        after+=ProbeLanding(b,src,dst,fatigue,water,motion);cases++;
                    }
                if(after>.45*before)throw new Exception("Yeni bir tünekte motor öğrenimi aktarılamadı");
                totalBefore+=before;totalAfter+=after;
            }
            Console.WriteLine("    Ayrı tutulan tünek, {0} karşılaştırmada ortalama mutlak sapma: {1:F3}% / {2:F3}%",
                cases,100*totalBefore/cases,100*totalAfter/cases);
            Check(cases==320,"Dört bireyin her biri öğrendiklerini hiç çalışmadıkları tüneğe iki yönde aktarıyor");
        }
        static void FootLoadTransfer(){
            double largestJump=0;int cases=0;
            foreach(bool reversed in new[]{false,true})foreach(double fatigue in new[]{.08,.40,.80,1.0}){
                var b=Fresh();var m=new BirdMotion();
                ProbeLanding(b,reversed?Place.Suluk:Place.Yemlik,reversed?Place.Yemlik:Place.Suluk,fatigue,21,m);
                var seed=b.Seed;var samples=b.Mind.Travel.Motor.Landings;
                double prior=0;
                for(int i=0;i<=1000;i++){
                    double phase=.8+i*.0002;PoseAt(b,phase);m.Sample(b,b.ObservationTime,reversed);
                    var left=m.Feet[0];var right=m.Feet[1];double total=left.Load+right.Load;
                    if(total+1e-10<prior||total>1+1e-10||left.Load<0||right.Load<0||right.Load>right.Grip+1e-8||
                        phase<FlightPath.Contact&&total>1e-9||phase>=FlightPath.Contact+.075&&!Near(total,1))
                        throw new Exception("İnişte ayak yükü kavramadan önce arttı veya iki ayak arasında kayboldu · "+phase);
                    prior=total;
                }
                foreach(double phase in new[]{FlightPath.Contact,.887,.940,.944,.962,.995}){
                    PoseAt(b,phase-1e-8);m.Sample(b,b.ObservationTime,reversed);double old=m.Feet[1].Load;
                    PoseAt(b,phase+1e-8);m.Sample(b,b.ObservationTime,reversed);
                    largestJump=Math.Max(largestJump,Math.Abs(m.Feet[1].Load-old));
                }
                if(b.Seed!=seed||b.Mind.Travel.Motor.Landings!=samples)throw new Exception("Çizim iniş belleğini değiştirdi");
                cases++;
            }
            Check(cases==8&&largestJump<1e-5,"Sekiz inişte dala aktarılan yük iki ayak arasında kesintisiz paylaşılıyor");
        }
        static void LandingGripRelease(){
            int paths=0,large=0,small=0;
            foreach(bool reversed in new[]{false,true})foreach(double radius in new[]{0.0,.055,.16})
            foreach(int practice in new[]{0,2,6,12}){
                var b=Fresh();var motion=new BirdMotion();var motor=b.Mind.Travel.Motor;
                ProbeLanding(b,reversed?Place.Suluk:Place.Yemlik,reversed?Place.Yemlik:Place.Suluk,.82,21,motion);
                for(int trial=0;trial<practice;trial++){PoseAt(b,1);motor.Complete(b);motor.Launch(b);}
                var path=motor.Path(b);double offset=Math.Abs(path.FirstFootX-path.TargetFootX);
                double previous=path.FirstFootX,peak=0;bool released=false,closed=false;
                for(int i=0;i<=600;i++){
                    double phase=.940+i*.0001;PoseAt(b,phase);motion.Sample(b,b.ObservationTime,reversed);
                    var foot=motion.Feet[0];var support=motion.Feet[1];
                    if(radius>0){foot.RemoteWeight=1;foot.RemoteRadius=radius;foot.RemoteSlope=reversed?-.12:.12;foot.RemoteX=path.TargetFootX;}
                    bool moves=Math.Abs(foot.X-previous)>1e-10;
                    if(offset>=.010&&moves&&(foot.Grip>.001||foot.Load>.001||support.Load<.999))
                        throw new Exception("İlk ayak ikinci kavrama tamamlanmadan dal üzerinde kaydı");
                    if(offset>=.010&&!moves&&foot.Grip>.05&&foot.Grip<.95){
                        if(Near(foot.X,path.FirstFootX))released=true;
                        if(Near(foot.X,path.TargetFootX))closed=true;
                    }
                    for(int toe=0;toe<4;toe++)for(int k=1;k<=8;k++){
                        var p=foot.Toe(toe,k/8.0);
                        double clearance=PerchSurface.RadialError(p);
                        if(radius>0){
                            double y=p.Y-PerchSurface.Surface(foot.RemoteX,0).Y+radius-(p.X-foot.RemoteX)*foot.RemoteSlope;
                            double z=p.Z-PerchSurface.CentreZ(foot.RemoteX);
                            clearance=Math.Sqrt(y*y+z*z)-radius;
                        }
                        if(clearance<.005)throw new Exception("Düzeltilen ayak dalın içine girdi");
                    }
                    peak=Math.Max(peak,foot.Lift);previous=foot.X;
                }
                if(offset>=.010){
                    if(!released||!closed||peak<.03)throw new Exception("İniş düzeltmesinde yerinde açılma veya kapanma eksik");
                    large++;
                }else{if(offset<.001&&peak>.001)throw new Exception("Küçük sapma tam bir adıma büyüdü");small++;}
                paths++;
            }
            Check(paths==24&&large>0&&small>0,"24 inişte ilk ayak dalı yerinde bırakıp yeni yerde kavrıyor, küçük sapmalar tam yüksekliğe kaldırılmıyor");
        }
        static void LandingDigitContinuity(){
            int joins=0,spreads=0;
            double jump=0,speedGap=0;
            double rate=0,acceleration=0;
            foreach(bool left in new[]{false,true})foreach(double radius in new[]{0.0,.055,.16}){
                var b=Fresh();var m=new BirdMotion();var motor=b.Mind.Travel.Motor;
                ProbeLanding(b,left?Place.Suluk:Place.Yemlik,left?Place.Yemlik:Place.Suluk,.4,21,m);
                var plan=motor.Pending;plan.Mass=left?344:410;plan.Command=left?.31:-.31;
                var path=motor.Path(b);var seed=b.Seed;var decision=b.Mind.Intention;
                Action<double> sample=p=>{
                    PoseAt(b,p);m.Sample(b,b.ObservationTime,left);
                    if(radius>0)foreach(var foot in m.Feet){
                        foot.RemoteWeight=1;foot.RemoteX=path.TargetFootX;
                        foot.RemoteRadius=radius;foot.RemoteSlope=left?-.12:.12;
                    }
                };
                // Compare left and right second derivatives at each join,
                // including the two ends of the unloaded adjustment.
                foreach(double p in new[]{FlightPath.Contact,FlightPath.SecondContact,.940,.944,.962,.981,.995})
                for(int foot=0;foot<2;foot++){
                    const double h=.000005;
                    var gap=new Vector3D[6];
                    foreach(int sign in new[]{-1,1}){
                        int j=0;
                        foreach(int weight in new[]{-104,114,-56,11}){
                            sample(p+sign*(++j)*h);
                            var f=m.Feet[foot];
                            for(int d=0;d<4;d++)gap[d]+=sign*weight*(Vector3D)f.Toe(d,1);
                            gap[4]+=sign*weight*(Vector3D)f.Palm;
                            gap[5]+=sign*weight*new Vector3D(f.Load,f.Grip,0);
                        }
                    }
                    foreach(var delta in gap)jump=Math.Max(jump,delta.Length/(12*h*h));
                    joins++;
                }
                // Locate where each inner joint runs out of lateral travel.
                // Comparing only the two ends of the step misses this kink.
                for(int i=0;i<2;i++)foreach(double u in new[]{FootPose.FirstJoint,FootPose.SecondJoint,FootPose.LastJoint,1}){
                    var f=m.Feet[i];int digit=i==0?1:2;
                    sample(1);double free=Math.Abs(f.Toe(digit,u).X-f.X);
                    double lo=.962,hi=.981;
                    sample(lo);
                    if(f.InwardRoom>=free)throw new Exception("Dar ilk kavrayış oluşmadı");
                    for(int n=0;n<36;n++){
                        double middle=.5*(lo+hi);sample(middle);
                        if(f.InwardRoom<free)lo=middle;else hi=middle;
                    }
                    const double h=1e-6;
                    sample(lo-h);var before=f.Toe(digit,u);
                    sample(lo);var point=f.Toe(digit,u);
                    if(Math.Abs(point.X-f.X)>Math.Min(free,f.InwardRoom)+1e-9||
                        m.Feet[0].Load!=0||m.Feet[1].Load!=1||m.Feet[1].Lift!=0)
                        throw new Exception("İç parmak boşluğu veya destek yükü aşıldı");
                    sample(lo+h);var after=f.Toe(digit,u);
                    speedGap=Math.Max(speedGap,((after-point)-(point-before)).Length/h);
                    spreads++;
                }
                // Separately check the strokes of the adjusting foot.
                // Normalise horizontal, vertical and angular excursion to
                // one, each in its own time window, including the rest ends.
                const double up=.962,down=.981,crest=(up+down)*.5;
                var start=new[]{.944,up,up,crest,down};
                var end=new[]{up,down,crest,down,.995};
                var palm=m.Feet[0];
                Func<double>[] signal={()=>1-palm.Grip,
                    ()=> (palm.X-path.FirstFootX)/(path.TargetFootX-path.FirstFootX),
                    ()=>palm.Lift/.037,()=>1-palm.Lift/.037,()=>palm.Grip};
                for(int channel=0;channel<signal.Length;channel++){
                    double prior=0,v=0;
                    for(int n=0;n<=1000;n++){
                        sample(start[channel]+(end[channel]-start[channel])*n/1000);
                        double value=signal[channel](),next=1000*(value-prior);
                        if(next< -1e-8||n==1000&&!Near(value,1))throw new Exception("Düzeltme geçişi tersine döndü veya yarım kaldı");
                        rate=Math.Max(rate,next);acceleration=Math.Max(acceleration,1000*Math.Abs(next-v));
                        prior=value;v=next;
                    }
                }
                sample(1);
                if(m.Feet.Any(f=>f.Repositioning!=0)||motor.Pending!=plan||seed!=b.Seed||decision!=b.Mind.Intention)
                    throw new Exception("İniş düzeltmesi sonraki duruşa veya karara taşındı");
            }
            Check(joins==84&&jump<.05,"84 geçişte ayağın yükü, kavrama, taban ve parmak uçları ivme sıçraması olmadan birleşiyor");
            Check(spreads==48&&speedGap<.03,"48 iç parmak ölçümünde yüzey daralması çözülürken iki ayakta da hız sürekli kalıyor");
            Check(rate<1.32&&acceleration<5.9,"Düzeltme adımında beş ayrı hareketin tepe hızı ve ivmesi eski kübik profilin altında kalıyor");
        }
        static void StrideSupport(){
            int poses=0,paths=0,lead=0;
            double peak=0,min=1;
            foreach(Act gait in new[]{Act.Yuruyor,Act.Tirmaniyor})foreach(int hz in new[]{16,25,60})
            foreach(Place from in Enum.GetValues(typeof(Place)))foreach(Place to in Enum.GetValues(typeof(Place))){
                if(from==to)continue;
                var b=Fresh();var m=new BirdMotion();var neck=new CervicalMotor();
                b.Station=b.Target=from;b.Action=Act.Bakiniyor;
                bool left=Life.X(to)<Life.X(from);
                m.Sample(b,0,!left);neck.Body(m,0);neck.Head(m,b);
                b.Action=gait;b.Target=to;b.Duration=TravelLearning.Duration(gait,Math.Abs(Life.X(to)-Life.X(from)));
                var seed=b.Seed;var intent=b.Mind.Intention;
                bool started=false;
                for(int n=0;n<=hz*b.Duration;n++){
                    double t=n/(double)hz;
                    PoseAt(b,t/b.Duration);m.Sample(b,t,left);neck.Body(m,t);neck.Head(m,b);poses++;
                    var tr=FeedingPose.BodyTransform(m);
                    double gap=m.Feet[1].X-m.Feet[0].X;
                    min=Math.Min(min,gap);
                    if(!Near(m.Feet[0].Load+m.Feet[1].Load,1))throw new Exception("Adımda destek yükü değişti");
                    for(int i=0;i<2;i++){
                        var f=m.Feet[i];var hip=tr.Transform(AviaryGeometry.P((i==0?-1:1)*.153,.125,.01));
                        peak=Math.Max(peak,(hip-f.Palm).Length);
                        if(f.Load>1e-8&&(f.Grip<1-1e-8||f.Lift>1e-8))throw new Exception("Destek ayağı kalktı");
                        if(!started&&f.Lift>1e-6){if(i==(left?0:1))lead++;started=true;}
                    }
                }
                if(!Near(m.X,AviaryGeometry.WorldX(Life.X(to)))||b.Action!=gait||b.Target!=to||
                    b.Seed!=seed||b.Mind.Intention!=intent)throw new Exception("Ayak aktarımı hedefi veya hareketi değiştirdi");
                paths++;
            }
            Console.WriteLine("    Dalda adım · {0} poz · en dar ayak aralığı {1:F6} · en uzun bacak {2:F6}",poses,min,peak);
            Check(paths==120&&lead==paths&&min>=2*FlightPath.FootOffset-1e-8,
                "120 yürüyüş ve tırmanışta ayaklar çaprazlanmadan yük aktarıyor");
            // Both links in LegRig.Hock measure .13 in the model.
            Check(peak<=2*.13+1e-8,"Üç kare hızında kalça ve taban arasındaki uzaklık iki bacak parçasının boyunu aşmıyor");
        }
        static void LandingPadSupport(){
            int poses=0,lifted=0,loaded=0,partial=0,failed=0;
            foreach(Place from in Enum.GetValues(typeof(Place)))foreach(Place to in Enum.GetValues(typeof(Place))){
                if(from==to)continue;
                foreach(double fatigue in new[]{.02,.35,.76,.98}){
                    var b=Fresh();var m=new BirdMotion();ProbeLanding(b,from,to,fatigue,21,m);
                    var path=b.Mind.Travel.Motor.Path(b);
                    double error=Math.Abs(path.FirstFootX-path.TargetFootX);
                    if(error>.5*FootPose.TipPad&&error<FootPose.TipPad)partial++;
                    for(int n=0;n<=400;n++){
                        PoseAt(b,.8+.2*n/400.0);m.Sample(b,b.ObservationTime,Life.X(to)<Life.X(from));poses++;
                        var foot=m.Feet[0];var other=m.Feet[1];
                        if(m.Progress>.94&&foot.Lift>1e-8){
                            lifted++;
                            if(foot.Load>1e-8||foot.Grip>1e-8||!Near(other.Load,1)||!Near(other.Grip,1))loaded++;
                        }
                        if(m.Progress>=.94&&!Near(foot.Load+other.Load,1))failed++;
                    }
                }
            }
            Check(poses==32080&&partial>0&&lifted>0&&loaded==0&&failed==0,
                "80 inişte küçük kavrama düzeltmesi dahil, havadaki ayak yük taşımıyor ve destek dalda kalıyor");
        }
        static void WalkingGripRelease(){
            int paths=0;
            foreach(var action in new[]{Act.Yuruyor,Act.Tirmaniyor})foreach(bool reverse in new[]{false,true})
            foreach(var place in new[]{Place.Yemlik,Place.Suluk,Place.Oyuncak}){
                var b=Fresh();var m=new BirdMotion();b.Action=action;b.Duration=6;
                b.Station=reverse?place:Place.Tunek;b.Target=reverse?Place.Tunek:place;
                var previous=new double[2];var lastGrip=new double[2];var peak=new double[2];
                var stationaryRelease=new bool[2];var stationaryGrip=new bool[2];
                for(int i=0;i<=1000;i++){
                    PoseAt(b,i/1000.0);m.Sample(b,b.ObservationTime,reverse);
                    for(int side=0;side<2;side++){
                        var f=m.Feet[side];peak[side]=Math.Max(peak[side],f.Lift);
                        bool translated=i>0&&Math.Abs(f.X-previous[side])>1e-8;
                        if(f.Grip>.05&&f.Grip<.95&&f.Lift<1e-10&&!translated&&f.Load<1e-8){
                            if(f.Grip<lastGrip[side])stationaryRelease[side]=true;
                            if(f.Grip>lastGrip[side])stationaryGrip[side]=true;
                        }
                        for(int digit=0;digit<4;digit++)for(int k=1;k<=8;k++){
                            var toe=f.Toe(digit,k/8.0);
                            if(PerchSurface.RadialError(toe)<.005||
                                toe.Y<PerchSurface.CentreY(toe.X)&&(translated||f.Lift>1e-7))
                                throw new Exception("Parmak dalın altına sarılıyken ayak taşındı: "+action+" / "+side+" / "+i);
                        }
                        previous[side]=f.X;lastGrip[side]=f.Grip;
                    }
                }
                if(stationaryRelease.Any(f=>!f)||stationaryGrip.Any(f=>!f)||peak.Any(h=>h<.085))
                    throw new Exception("Adımda kavrama veya taşıma evresi eksik");
                paths++;
            }
            Check(paths==12,"On iki yürüyüş ve tırmanış yolunda sekiz parmak yerinde açılıyor, ayağın taşınması dala sarılıyken başlamıyor");
        }
        static void LaunchImpulseChecks(){
            int paths=0;
            foreach(double span in new[]{.04,.10,.21,.38,.54})foreach(int direction in new[]{-1,1})
            foreach(double command in new[]{-.32,0,.32}){
                var b=Fresh();var m=new BirdMotion();
                b.Station=Place.Tunek;b.Target=Place.Bulusma;
                var travel=b.Mind.Travel;
                travel.RestGrip=.5-direction*span*.5;travel.GoalGrip=.5+direction*span*.5;
                b.Action=Act.Ucuyor;b.Duration=FlightMotor.ResidentSeconds(span);
                var plan=FlightPlan.Capture(b,b.Target);plan.Command=command;
                travel.Motor.Pending=plan;var path=travel.Motor.Path(b);
                double push=FlightPath.Push,step=1e-6;
                double before=(path.Travel(push)-path.Travel(push-step))/step;
                double after=(path.Travel(push+step)-path.Travel(push))/step;
                if(before<.3||Math.Abs(before-after)>.0001||!Near(path.Travel(0),0)||!Near(path.Travel(1),1))
                    throw new Exception("Parmaklar dalı bıraktığında ileri hız kesildi");
                double previous=0;
                for(int i=1;i<=200;i++){
                    double phase=FlightPath.Contact*i/200.0;
                    double at=path.Travel(phase);
                    if(at<previous)throw new Exception("Kalkıştan ilk temasa kadar geri kayma");
                    previous=at;
                }
                PoseAt(b,push);m.Sample(b,b.ObservationTime,direction<0);
                if((m.X-path.Source)*direction<=0||m.Pitch<5||m.Spread<.75||m.Beat<30||m.HandBeat<40||
                    !Near(m.Feet[0].X,path.Source-FlightPath.FootOffset)||!Near(m.Feet[1].X,path.Source+FlightPath.FootOffset))
                    throw new Exception("İtiş anında gövde, ayak ve kanat fazları ayrıştı");
                if(span<.2&&(path.Height(.48)>.33||b.Duration!=1))
                    throw new Exception("Kısa geçiş uzun bir uçuşla aynı yayı izledi");
                paths++;
            }
            Check(paths==30,"30 kalkışta pençeler yerinde, kanat yukarıda ve gövde bırakıştan önce ve sonra kesintisiz ilerliyor");
        }
        static void DeflectedFootChecks(string dir){
            int paths=0;
            foreach(int side in new[]{-1,1})foreach(int repeats in new[]{1,5})
            foreach(double phase in new[]{.809,.81,.865,.90,.94,.941}){
                var b=Fresh();var motor=b.Mind.Travel.Motor;var room=b.Room;
                b.Action=Act.Ucuyor;b.Duration=2;b.Fatigue=.73;b.Station=Place.Tunek;
                b.Target=side==-1?Place.Yemlik:Place.Suluk;
                int seed=b.Seed;var intention=b.Mind.Intention;
                motor.Launch(b);
                var command=motor.Pending;
                var bounds=new Rect(50,90,100,86);var feet=new Point(100,176);
                PoseAt(b,.75);room.Layout(bounds,feet);room.Position(b,bounds);
                room.Peer=new NeighbourHabitat{Session="intercept",Body=new Rect(side>0?145:34,104,21,30)};
                PoseAt(b,phase);
                for(int i=0;i<repeats;i++){
                    room.Layout(bounds,feet);var shift=room.Position(b,bounds);
                    if(!room.Blocked||shift.X*side>=0)throw new Exception("Yanal temas oluşmadı");
                }
                room.Peer=null;PoseAt(b,.97);room.Layout(bounds,feet);room.Position(b,bounds);
                bool disturbed=phase>=.81&&phase<=.94;
                if(room.Blocked||motor.Pending!=command||command.ContactDeflected!=disturbed||
                    b.Seed!=seed||intention!=b.Mind.Intention)throw new Exception("Temas uçuşu değiştirdi veya ilk ayağın baskısı kayboldu");
                if(phase==.865&&repeats==5){
                    var store=new Store(Path.Combine(dir,"temasli-inis"));store.Save(b);
                    b=Store.Read(store.FileName);motor=b.Mind.Travel.Motor;
                    if(!motor.Pending.ContactDeflected)throw new Exception("Kayıttan dönüşte engel izi kayboldu");
                }
                PoseAt(b,1);motor.Complete(b);motor.Complete(b);
                if(motor.Landings!=(disturbed?0:1)||motor.BrakeWeights.Any(v=>v!=0)==disturbed||
                    motor.MissWeights.Any(v=>v!=0)==disturbed)throw new Exception("Fren geri bildirimi yanlış temasa bağlandı · "+phase);
                if(disturbed){
                    motor.Launch(b);PoseAt(b,1);motor.Complete(b);
                    if(motor.Landings!=1||motor.BrakeWeights.All(v=>v==0))throw new Exception("Önceki baskı yeni inişin öğrenilmesini engelledi");
                }
                paths++;
            }
            Check(paths==24,"24 geçişte ilk ayağa dışarıdan gelen düzeltme fren hatası sayılmıyor, komut ve sonraki bağımsız iniş korunuyor");
            foreach(bool changeOrigin in new[]{false,true}){
                var b=Fresh();var trip=b.Mind.Travel;b.Station=b.Target=Place.Tunek;
                b.Action=Act.Ucuyor;b.Duration=1;trip.RestGrip=.42;trip.GoalGrip=.54;trip.Motor.Launch(b);
                if(changeOrigin)trip.RestGrip=.39;else trip.GoalGrip=.51;
                PoseAt(b,1);trip.Motor.Complete(b);
                Check(trip.Motor.Landings==0&&trip.Motor.Pending==null,
                    "İstasyon adı aynı olsa da değişen tutuş eski yola öğrenme yazmıyor");
            }
        }
        static void LocalLandingGeometry(){
            var sites=(Place[])Enum.GetValues(typeof(Place));
            int paths=0,narrow=0;
            var pose=new BirdMotion();
            foreach(var from in sites)foreach(var to in sites)if(from!=to)
            foreach(double fatigue in new[]{.02,.35,.76,.98}){
                var b=Fresh();
                ProbeLanding(b,from,to,fatigue,21,pose);
                bool left=Life.X(to)<Life.X(from);
                for(int n=0;n<=400;n++){
                    PoseAt(b,.8+.2*n/400.0);pose.Sample(b,b.ObservationTime,left);
                    var body=FeedingPose.BodyTransform(pose);
                    for(int i=0;i<2;i++){
                        var hip=body.Transform(FootPose.Hip(i));
                        if((pose.Feet[i].Palm-hip).Length>2*FootPose.LegLink+1e-9)
                            throw new Exception("İnişte bacak eklemlerinin erişimi aşıldı · "+pose.Progress);
                    }
                    var a=pose.Feet[0];var z=pose.Feet[1];
                    if(z.X-a.X<2*(FootPose.DigitSpan+FootPose.DigitRadius))narrow++;
                    for(int digit=0;digit<4;digit+=2)
                        if(z.Toe(digit,1).X-a.Toe(digit+1,1).X<2*FootPose.DigitRadius-1e-9)
                            throw new Exception("İnişte karşılıklı parmaklar iç içe geçti · "+pose.Progress);
                }
                if(pose.HipSupport!=0||pose.Feet.Any(f=>f.InwardScale!=1))
                    throw new Exception("İniş bittiğinde dar tutuş kaldı");
                paths++;
            }
            Check(paths==80&&narrow>0,"80 yerel inişte kalça ve taban arası bacak boyunu aşmıyor, dar tutuşta parmaklar ayrılıyor");

            int grips=0;
            foreach(double start in new[]{0.0,.38,.95})foreach(double end in new[]{0.0,.38,.95})
            if(start!=end)foreach(double command in new[]{-.32,.32}){
                var b=Fresh();var trip=b.Mind.Travel;var motor=trip.Motor;
                b.Station=b.Target=Place.Tunek;b.Action=Act.Ucuyor;b.Duration=2;
                trip.RestGrip=start;trip.GoalGrip=end;motor.Launch(b);motor.Pending.Command=command;
                int seed=b.Seed;
                PoseAt(b,FlightPath.Contact);pose.Sample(b,b.ObservationTime,end<start);
                var path=motor.Path(b);var first=pose.Feet[0];
                double error=(first.X-path.TargetFootX)/(path.Destination-path.Source);
                if(!Near(first.X,path.FirstFootX)||!Near(first.X+FlightPath.FootOffset,pose.X)||
                    first.Toe(0,1).X < -PerchSurface.HalfLength-1e-9||Math.Abs(error)<1e-6||
                    motor.Pending.Command!=command||trip.GoalGrip!=end||b.Seed!=seed||motor.Landings!=0)
                    throw new Exception("İlk temas, dal ucu veya korunması gereken uçuş kaydı hatalı");
                PoseAt(b,1);motor.Complete(b);
                if(motor.Landings!=1||!Near(motor.MissWeights.Max(),.45*Math.Abs(error)))
                    throw new Exception("Motor belleği ilk ayağın gerçek temas sapmasından ayrıldı");
                grips++;
            }
            Check(grips==12,"Dal uçları dahil 12 tutuşta hedef ve fren komutu korunuyor, bellek fiziksel temas sapmasını alıyor");
        }
        static void EndGripChecks(){
            // Same sample grid as PerchSight.Resident, including the last
            // right-hand support for which both palms fit on the wood.
            int paths=0;
            foreach(int site in new[]{5,6,64,124,125})foreach(double command in new[]{-.32,0,.32}){
                var b=Fresh();var trip=b.Mind.Travel;var pose=new BirdMotion();
                double x=PerchSurface.HalfLength*(2.0*site/128-1);
                double goal=(x-AviaryGeometry.WorldX(0))/(AviaryGeometry.WorldX(1)-AviaryGeometry.WorldX(0));
                b.Station=b.Target=Place.Tunek;b.Action=Act.Ucuyor;b.Duration=2;
                trip.RestGrip=goal<.5?.96:0;trip.GoalGrip=goal;trip.Motor.Launch(b);
                trip.Motor.Pending.Command=command;
                for(int n=0;n<=200;n++){
                    PoseAt(b,.8+.2*n/200);pose.Sample(b,b.ObservationTime,goal<.5);
                    foreach(var f in pose.Feet)if(f.Load>0){
                        for(int d=0;d<4;d++){
                            var prev=f.Palm;
                            foreach(double u in new[]{FootPose.FirstJoint,FootPose.SecondJoint,FootPose.LastJoint,.94,1.0}){
                                var p=f.Toe(d,u);
                                if(Math.Abs(p.X)>PerchSurface.HalfLength-FootPose.TipPad+1e-9||
                                    PerchSurface.RadialError(prev+.5*(p-prev))<0)
                                    throw new Exception("Parmak merkez çizgisi dal ucunu veya kabuğu geçti");
                                prev=p;
                            }
                        }
                    }
                }
                if(!Near(pose.Feet[1].X,x+FlightPath.FootOffset)||trip.GoalGrip!=goal||trip.Motor.Pending.Command!=command)
                    throw new Exception("Parmak uyumu tutuş hedefini veya fren komutunu değiştirdi");
                paths++;
            }
            Check(paths==15,"Dal uçlarına inişte parmaklar ahşaba sığıyor, taban ve seçilmiş hedef yerinde kalıyor");
        }
        static void PlantarChecks(){
            var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;
            b.Room.Abroad=true;
            foreach(var f in m.Feet){
                f.X=f.RemoteX=f.RightSide?.105:-.105;f.RemoteWeight=1;f.RemoteRadius=.085;
                f.RemoteLeft=-.5;f.RemoteRight=.5;f.Load=.5;f.Grip=1;
            }
            var foot=m.Feet[1];soles.Observe(b,m);
            double outer=soles.Signal(1,1,1),inner=soles.Signal(1,0,1);
            // At the palm centre the distal pad still has a sliver of wood.
            // Moving the cut in by .002 model units leaves only the nearer pads.
            foot.RemoteRight=foot.X-.002;soles.Observe(b,m);
            Check(outer>soles.Signal(1,1,1)&&soles.Signal(1,1,1)>0&&soles.Signal(1,1,2)==0&&
                inner>0&&Near(inner,soles.Signal(1,0,1)),
                "Dal bitiminde dış parmağın orta yastığında basınç azalıyor, boşta kalan uçtan sinyal gelmiyor");
            foot.RemoteRight=foot.X-.01;soles.Observe(b,m);
            Check(soles.BearingDigits(0)==4&&soles.BearingDigits(1)==2,"Desteksiz iki parmak, diğer ayağın yükünü değiştirmiyor");
            b.Room.Blocked=true;soles.Observe(b,m);
            bool missing=!soles.Current(b.ObservationTime);
            foreach(var f in m.Feet)f.Load=0;
            soles.Observe(b,m);
            Check(missing&&soles.Current(b.ObservationTime)&&soles.BearingDigits(0)+soles.BearingDigits(1)==0,
                "Çözülemeyen temas ile havada ölçülen sıfır yük ayrılıyor");

            var scene=new AviaryScene();var bird=Fresh();var signal=bird.Attention.Soles;
            var now=DateTime.UtcNow;var inputs=new CareSignals();
            Func<bool,string> read=fresh=>CareReading.Read(bird,now,inputs,fresh,false,now,0,false,false,now,0).FootContact;
            bird.Action=Act.Uyuyor;var seed=bird.Seed;
            bird.Mind.Sleep.SleepCell.RateHz=30;
            for(int i=0;i<=120;i++){
                At(bird,100+i/20.0);scene.Pose(bird);scene.SenseFeathers(bird);
            }
            int bearing=signal.BearingDigits(0)>0?0:1;
            double pressure=signal.Signal(bearing,0,0);
            for(int i=0;i<32;i++){scene.SenseFeathers(bird);read(true);}
            string current=read(true);
            Check(pressure>0&&pressure==signal.Signal(bearing,0,0)&&current.Contains("0/4")&&current.Contains("4/4")&&
                !read(false).Contains("/4")&&bird.Seed==seed&&bird.Action==Act.Uyuyor,
                "Tek ayak yükü sahneden çalışma belleğine ve panele geçiyor, yinelenen okumalar sinyali büyütmüyor");
            bird.Time++;
            bool expired=!read(true).Contains("/4");
            scene.SenseFeathers(bird);
            bool stale=!signal.Current(bird.ObservationTime);
            scene.Pose(bird);scene.SenseFeathers(bird);
            bool newPose=signal.Current(bird.ObservationTime);
            bird.Attention.Clear();
            Check(expired&&stale&&newPose&&!signal.Current(bird.ObservationTime)&&signal.Signal(1,0,0)==0,
                "Önceki kare ve kapanan oturum güncel parmak duyusu sayılmıyor");
        }
        static void MotorLearning(string dir)
        {
            LandingTouchChecks(Path.Combine(dir,"inis-duyusu"));
            DeflectedFootChecks(dir);
            LaunchImpulseChecks();
            FreeFlightChecks();
            var motion=new BirdMotion();
            FootLoadTransfer();
            LandingGripRelease();
            LandingDigitContinuity();
            LandingPadSupport();
            LocalLandingGeometry();
            EndGripChecks();
            PlantarChecks();
            PlantarAfferentChecks();
            PlantarRangeChecks();
            DigitWindowChecks();
            ToeSequenceChecks();
            ToeBoundaryChecks();
            MetabolicWaterChecks();
            HeatStorageChecks();
            SpeedEstimateChecks();
            RestingExchangeChecks();
            EvaporationChecks();
            MissingPadChecks();
            HeatWaterChecks();
            MovingSupportChecks();
            VariableSpeedChecks();
            RestingBalanceChecks();
            GripPredictionChecks(Path.Combine(dir,"tutus"));
            WalkingGripRelease();
            StrideSupport();
            UnpractisedPerch(motion);
            foreach(bool reversed in new[]{false,true}){
                var b=Fresh();var motor=b.Mind.Travel.Motor;
                b.Action=Act.Ucuyor;b.Duration=3;b.Fatigue=.76;b.Crop[0]=4;
                b.Station=reversed?Place.Suluk:Place.Yemlik;b.Target=reversed?Place.Yemlik:Place.Suluk;
                double first=0,last=0;
                for(int trial=0;trial<=12;trial++){
                    motor.Launch(b);
                    last=ContactError(b,motion);
                    if(trial==0)first=last;
                    if(trial==12)break;
                    PoseAt(b,1);motor.Complete(b);
                }
                Console.WriteLine("    {0} ilk ayak hedef sapması, başlangıç / 12 iniş sonrası: {1:F3}% / {2:F3}%",reversed?"Dönüş":"Gidiş",100*first,100*last);
                Check(Math.Abs(first)>.03&&Math.Abs(last)<.12*Math.Abs(first)&&motor.Landings==12,
                    (reversed?"Dönüşte":"Gidişte")+" ilk ayağın ölçülen temas hatası sonraki fren komutuyla küçülüyor");
                var fresh=Fresh();fresh.Station=b.Station;fresh.Target=b.Target;fresh.Action=Act.Ucuyor;fresh.Fatigue=.70;fresh.Crop[0]=3;
                b.Fatigue=fresh.Fatigue;b.Crop[0]=3;motor.Launch(b);fresh.Mind.Travel.Motor.Launch(fresh);
                Check(Math.Abs(ContactError(b,motion))<.30*Math.Abs(ContactError(fresh,motion)),
                    "Öğrenilen frenleme yakın fakat denenmemiş beden koşuluna aktarılıyor");
                int seed=b.Seed;var weights=(double[])motor.BrakeWeights.Clone();
                for(int frame=0;frame<=200;frame++){
                    PoseAt(b,frame/200.0);motion.Sample(b,b.Time+b.Fraction,false);
                    if(!Near(motion.X,AviaryGeometry.WorldX(Life.Position(b,b.Fraction))))throw new Exception("Gövde ve yaşam döngüsü konumu ayrıştı");
                }
                Check(seed==b.Seed&&motor.Landings==12&&weights.SequenceEqual(motor.BrakeWeights),
                    "Kare çizimi yaşam konumunu izliyor ve deneyimi değiştirmiyor");
                // Save at mid-flight, change live fatigue, then finish the same transition twice.
                PoseAt(b,.52);b.Fatigue=.18;
                var store=new Store(dir);store.Save(b);var restored=Store.Read(store.FileName);
                var oldPlan=motor.Pending;var loaded=restored.Mind.Travel.Motor;
                Check(Near(loaded.Pending.Command,oldPlan.Command)&&Near(loaded.Pending.Fatigue,.70)&&
                    Near(ContactError(restored,motion),ContactError(b,motion)),
                    "Uçuş ortası kaydında kalkış koşulu ve ilk temas noktası korunuyor");
                PoseAt(b,1);PoseAt(restored,1);motor.Complete(b);loaded.Complete(restored);loaded.Complete(restored);
                Check(loaded.Landings==13&&loaded.BrakeWeights.SequenceEqual(motor.BrakeWeights)&&loaded.MissWeights.SequenceEqual(motor.MissWeights),
                    "Yeniden açılan uçuş ağırlıkları bir kez güncelliyor");
                var legacy=XDocument.Load(store.FileName);legacy.Root.Element("Mind").Element("Travel").Element("Motor").Remove();
                string path=Path.Combine(dir,"eski.xml");legacy.Save(path);var older=Store.Read(path);
                Life.Advance(older,older.Duration);
                Check(older.Id==b.Id&&older.Mind.Travel.Motor.Landings==0,"Eski uçuş kaydı korunuyor, kayıtsız kalkıştan deneyim türetilmiyor");
                motor.Launch(b);PoseAt(b,.4);motor.Complete(b);
                Check(motor.Pending==null&&motor.Landings==13,"Yarım kalan uçuş ağırlıkları değiştirmiyor");
            }
            var walking=Fresh();walking.Action=Act.Yuruyor;walking.Duration=6;walking.Target=Place.Yemlik;
            int swings=0;
            for(int i=1;i<200;i++){
                PoseAt(walking,i/200.0);motion.Sample(walking,i/25.0,true);
                if(!Near(motion.Feet[0].Load+motion.Feet[1].Load,1))throw new Exception("Adımda toplam yük");
                foreach(var foot in motion.Feet)if(foot.Lift>.001){swings++;if(foot.Load>.00001)throw new Exception("Havada yük taşıyan ayak");}
            }
            Check(swings>110,"Adım boyunca gövde yükü basan ayakta kalıyor");
            var flight=Fresh();flight.Action=Act.Ucuyor;flight.Station=Place.Yemlik;flight.Target=Place.Suluk;
            flight.Duration=3;flight.Fatigue=.78;
            var circuit=flight.Mind.Travel.Motor;circuit.Launch(flight);
            ContactError(flight,motion);double touch=motion.Feet[0].X;
            PoseAt(flight,.938);motion.Sample(flight,0,false);
            Check(Near(motion.Feet[0].X,touch)&&motion.Feet[0].Lift==0&&motion.Feet[1].Grip>.70,"İlk ayak ikinci ayağın kavraması boyunca dalda sabit");
            PoseAt(flight,.969);motion.Sample(flight,0,false);
            Check(motion.Feet[0].Lift>.02&&motion.Feet[1].Grip>.99&&motion.Feet[1].Load>.85,"Hedefi aşan ilk ayak ikinci ayağın desteğiyle düzeltiliyor");
            PoseAt(flight,1);motion.Sample(flight,0,false);
            Check(Near(motion.Feet[0].X,circuit.Path(flight).TargetFootX)&&motion.Feet.All(f=>Near(f.Grip,1)&&Near(f.Lift,0)),
                "İniş hedefinde iki ayak yeniden kavramış durumda");
            circuit.Complete(flight);
            double caution=circuit.ExpectedMiss(flight,Place.Suluk);
            var naive=Fresh();naive.Station=flight.Station;naive.Fatigue=flight.Fatigue;
            int fewer=0;var random=new Random(407);
            for(int i=0;i<2048;i++){
                flight.Seed=naive.Seed=random.Next();
                var untrained=naive.Mind.Travel.Begin(naive,Place.Suluk);
                var experienced=flight.Mind.Travel.Begin(flight,Place.Suluk);
                if(untrained==Act.Ucuyor&&experienced!=untrained)fewer++;
                if(experienced==Act.Ucuyor&&experienced!=untrained)throw new Exception("Hata maliyetinin işareti");
            }
            Check(caution>.005&&fewer>10,"Aynı koşullarda yakın geçmişteki iniş sapması uçuş seçimini etkiliyor");
            var light=Fresh();light.Station=Place.Yemlik;light.Target=Place.Suluk;light.Action=Act.Ucuyor;
            light.Duration=3;light.Water=9;light.Fatigue=.02;
            var controller=light.Mind.Travel.Motor;controller.Launch(light);
            double shortfall=ContactError(light,motion);
            for(int i=0;i<12;i++){
                PoseAt(light,1);controller.Complete(light);controller.Launch(light);
            }
            Check(shortfall<-.005&&controller.Pending.Command<0&&Math.Abs(ContactError(light,motion))<.15*Math.Abs(shortfall),
                "Hedefe kısa düşen dinç birey frenini ters yönde ayarlıyor");
            var travel=light.Mind.Travel;
            double prior=travel.ExpectedSeconds(light.Station,light.Target);
            travel.Experience[2]=30;travel.Seconds[2]=7;
            Check(travel.ExpectedSeconds(light.Station,light.Target)>prior+3&&Near(travel.ExpectedSeconds(light.Station,light.Station),0),
                "İleriye dönük süre hesabı aynı istasyon ile uzun sürmüş bir yolu ayırıyor");
        }
    }
}
