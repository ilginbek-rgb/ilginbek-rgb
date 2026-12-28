using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Web.Script.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void TurningWingChecks(){
            const double yaw=BirdMotion.FlightYaw,h=.01;
            int joins=0;
            foreach(double amount in new[]{.22,.58,1}){
                Func<double,double> plane=x=>x+FeatherWing.SweepAngle(x,amount);
                foreach(double x in new[]{-yaw,-yaw*.5,0,yaw*.5,yaw}){
                    Func<double,double> velocity=d=>(-3*plane(x)+4*plane(x+d)-plane(x+2*d))/(2*d);
                    Func<double,double> acceleration=d=>(2*plane(x)-5*plane(x+d)+4*plane(x+2*d)-plane(x+3*d))/(d*d);
                    if(!(Math.Abs(velocity(h)-velocity(-h))<1e-6&&Math.Abs(acceleration(h)-acceleration(-h))<1e-6))
                        throw new Exception("Dönüşte kanat düzleminin hızı veya ivmesi kesildi");
                    joins++;
                }
                for(int i=0;i<=540;i++){
                    double x=i*.1;
                    if(!(Near(plane(-x),-plane(x))&&Near(FeatherWing.SweepAngle(x,0),0)&&plane(x)>=x&&
                        plane(x)<=90&&plane(x+h)>=plane(x)-1e-10&&(x<yaw||Near(plane(x),x+(90-x)*amount))))
                        throw new Exception("Dönüşte kanat yönü veya düz uçuştaki omuz kısıtı bozuldu");
                }
            }
            Check(joins==15,"Dar dönüşte 15 birleşimde kanat düzleminin hızı ve ivmesi kesintisiz, düz uçuş açısı korunuyor");

            // Keep the stroke phase fixed to isolate the integrated trunk
            // turn. Compare the same physical vertices on successive frames.
            int crossings=0;
            foreach(int side in new[]{-1,1}){
                var wing=new FeatherWing(side);var mesh=(MeshGeometry3D)wing.Model.Geometry;
                foreach(int direction in new[]{-1,1})foreach(double amount in new[]{.28,.63,1}){
                    var joint=new CervicalMotor();
                    var m=new BirdMotion{Spread=1-.5*amount,ShoulderSweep=amount,Pitch=19,Beat=27,
                        HandBeat=13,Recovery=.3,Fan=.53,Twist=11};
                    Func<double,Point3D[]> pose=x=>{
                        m.Yaw=x;wing.Update(m);
                        var points=mesh.Positions.ToArray();
                        FeedingPose.BodyTransform(m).Transform(points);
                        return points;
                    };
                    var before=pose(-.0001);var after=pose(.0001);
                    for(int i=0;i<before.Length;i++)
                        if(!((before[i]-after[i]).Length<.00002))throw new Exception("Önden geçişte telek yer değiştirdi");
                    m.Yaw=-direction*yaw;joint.Body(m,0);before=pose(m.Yaw);
                    for(int frame=1;frame<=60;frame++){
                        double old=m.Yaw;m.Yaw=direction*yaw;joint.Body(m,frame/60.0);
                        after=pose(m.Yaw);
                        if(direction*old<0&&direction*m.Yaw>=0)crossings++;
                        // Limit travel relative to the measured angular step,
                        // including the small steps near the end of the turn.
                        double limit=2*FeatherWing.SpanMax*Math.Abs(m.Yaw-old)*Math.PI/180+1e-10;
                        for(int i=0;i<before.Length;i++)
                            if(!((before[i]-after[i]).Length<limit&&side*mesh.Positions[i].X>0))
                                throw new Exception("Dönüşte kanat sıçradı veya gövdenin karşı yarısına geçti");
                        before=after;
                    }
                }
            }
            Check(crossings==12,"İki yönde 12 gövde dönüşünde iki kanadın telekleri kendi tarafında kalıyor ve önden geçişte sıçramıyor");
        }

        static void WingTransitionChecks(){
            Func<double,double>[] phases={
                x=>FlightPath.WingSpread(x*FlightPath.OpenWing),
                x=>1-FlightPath.WingSpread(FlightPath.FoldWing+x*FlightPath.OpenWing)
            };
            const double h=.001;
            int joins=0;
            foreach(var value in phases){
                Func<double,double,double> acceleration=(x,d)=>
                    (2*value(x)-5*value(x+d)+4*value(x+2*d)-value(x+3*d))/(d*d);
                foreach(double t in new[]{0,.04,.26,.30,.5,.70,.74,.96,1}){
                    double a=acceleration(t,-h),b=acceleration(t,h);
                    if(!(Math.Abs(a-b)<1e-6&&Math.Abs(a)<5.5&&Math.Abs(b)<5.5))
                        throw new Exception("Kanat geçişinde ivme kesildi "+t);
                    joins++;
                }
                double last=0;
                for(int i=0;i<=1000;i++){
                    double t=i*h,v=value(t);
                    if(!(v>=last&&v<=1&&v-last<=1.43*h&&Near(v+value(1-t),1)))
                        throw new Exception("Kanat geçişinde yön, açıklık veya hız bozuldu");
                    last=v;
                }
            }
            Check(joins==18&&Near(FlightPath.WingSpread(.062),.5)&&FlightPath.WingSpread(FlightPath.Push)<.90&&
                FlightPath.WingSpread(FlightPath.Contact)==1&&FlightPath.WingSpread(FlightPath.SecondContact)>.98&&
                FlightPath.WingSpread(FlightPath.SecondContact)<1,"Açılma ve katlanmada 18 geçişin ivmesi sürekli, ikinci ayak değdiğinde kanat hâlâ açık");

            int paths=0;
            foreach(int seconds in new[]{1,2,3})foreach(bool left in new[]{false,true}){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;b.Duration=seconds;
                t.RestGrip=left?.82:.18;t.GoalGrip=1-t.RestGrip;
                t.Motor.Launch(b);
                var seed=b.Seed;var decision=b.Mind.Intention;var plan=t.Motor.Pending;
                bool released=false,measured=false;
                for(int i=0;i<1000;i++){
                    double p=i/1000.0,age=seconds*p;
                    b.Elapsed=(int)age;b.Fraction=age-b.Elapsed;
                    m.Sample(b,age,left);
                    if(!Near(m.Spread,FlightPath.WingSpread(p)))throw new Exception("İzdüşümle kanat açısı ayrıldı");
                    if(m.Feet.All(f=>f.Load==0))released=true;
                    if(m.Spread>=.90&&m.FreeStroke){
                        if(!released||p>FlightPath.ExtensionStart+1e-9)throw new Exception("Destekli vuruş serbest sayıldı");
                        measured=true;
                    }
                }
                if(released&&measured&&seed==b.Seed&&decision==b.Mind.Intention&&b.Target==Place.Suluk&&
                    b.Action==Act.Ucuyor&&t.Motor.Pending==plan)paths++;
            }
            Check(paths==6,"İki yönde üç sürede serbest kanat ölçümü iki ayak ayrılınca başlıyor ve uçuş planı korunuyor");
        }

        static void SharedGeometry(string dir){
            TurningWingChecks();
            WingTransitionChecks();
            HollowCapacityChecks(dir);
            MeasuredOverflightChecks(dir);
            SharedWaterChecks(dir);
            NamedContactChecks(dir);
            HeadContactChecks(dir);
            FlightTimingChecks(dir);
            var now=DateTime.UtcNow;var json=new JavaScriptSerializer();string file=Path.Combine(dir,"test-neighbour.json");
            var peer=new{version=1,id="test-peer",session="other",utcMs=NeighbourHabitat.Milliseconds(now),
                body=new{x=-550,y=100,width=70,height=100},perch=new{x0=-650,y0=200,x1=-325,y1=199},scaleFactor=1.5};
            File.WriteAllText(file,json.Serialize(peer));
            var live=NeighbourHabitat.Read(file,"test-jako",now);
            Check(live!=null&&live.Left.X==-650&&live.Scale==1.5,"Komşu dal negatif ekran koordinatlarında okunuyor");
            var sample=new HabitatPresence(dir);var geometry=Path.Combine(dir,"jako.json");
            var outer=new System.Drawing.Rectangle(0,0,90,80);
            var segments=new[]{new System.Drawing.Rectangle(0,0,20,80),new System.Drawing.Rectangle(70,0,20,80)};
            sample.Publish(Fresh(),outer,new Point(0,80),new Point(90,80),1,"perched",now,parts:segments);
            var detailed=NeighbourHabitat.Read(geometry,"reader",now);
            var crossing=new RoomTravel{Peer=detailed};var small=new Rect(36,30,18,14);crossing.Position(Fresh(),small);
            Check(detailed!=null&&detailed.OccupiedBody.Count()==2&&!crossing.Blocked,"Yayımlanan parçalar arasındaki gerçek boşluk karşı tarafta açık kalıyor");
            sample.Publish(Fresh(),outer,new Point(0,80),new Point(90,80),1,"perched",now,parts:new[]{segments[0]});
            detailed=NeighbourHabitat.Read(geometry,"reader",now);
            Check(detailed!=null&&detailed.OccupiedBody.Single()==detailed.Body,"Eksik siluette gövdenin fiziksel sınırı korunuyor");
            sample.Withdraw();
            Check(NeighbourHabitat.Read(file,peer.id,now)==null&&NeighbourHabitat.Read(file,"test-jako",now.AddSeconds(4))==null&&
                NeighbourHabitat.Read(file,"test-jako",now.AddSeconds(-1))==null,"Kendi yayını, eskimiş ve gelecek tarihli örnekler dışlanıyor");
            File.WriteAllText(file,"{}");Check(NeighbourHabitat.Read(file,"test-jako",now)==null,"Eksik ortak geometri güvenle bırakılıyor");
            var start=new Rect(-800,137,64,65);var destination=start;destination.Offset(500,0);
            Check(NeighbourHabitat.Blocks(start,destination,live.Body),"Kareler arasında kuş gövdesinden geçiş saptanıyor");
            start.Offset(0,-150);destination.Offset(0,-150);
            Check(!NeighbourHabitat.Blocks(start,destination,live.Body),"Kuşun üstünden açık uçuş yolu kalıyor");
            var bird=Fresh();var room=bird.Room;room.UpdatePeer(live);
            var home=new Point(-810,210);var body=new Rect(home.X-32,home.Y-76,64,84);
            room.SetAnchor(Place.Tunek,home);room.SetAnchor(Place.Suluk,home+new Vector(90,0));room.Layout(body,home);
            Check(!room.Candidate(now).HasValue,"Yalnız dosyadaki kuş bir görsel karşılaşma oluşturmuyor");
            room.SeenAt=now;room.Seen=live.Body;
            Check(!room.Candidate(now).HasValue,"Kuş görünürken örtülü dalın koordinatları iniş için tek başına yeterli olmuyor");
            room.Sights=new[]{new PerchSight{Surface=live,Start=0,End=1,Captured=now}};
            var landing=room.Candidate(now);
            Check(landing.HasValue&&landing.Value.X>live.Left.X&&landing.Value.X<live.Right.X,"İki ayak için komşu dalda boş iniş alanı var");
            bird.ScreenBird=true;bird.Mind.Intention=Intent.Look;
            Check(room.Begin(bird,Place.Tunek,Act.Bakiniyor)==0&&!room.Travelling,"Bir kuş ve boş dal görünce otomatik yaklaşma başlamıyor");
            bird.Mind.Intention=Intent.Meet;
            int duration=room.Begin(bird,Place.Tunek,Act.Izliyor);
            Check(duration>=2&&room.Travelling,"Kuş yaklaşmayı seçtiğinde boş dala fiziksel uçuş mümkün");
            File.WriteAllText(file,json.Serialize(peer));
            bird.Duration=duration;bird.Elapsed=0;bird.Fraction=.5;bird.Action=Act.Ucuyor;
            var beforeRead=room.Position(bird,body);
            using(var locked=new FileStream(file,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                for(int i=1;i<=5;i++){
                    room.UpdatePeer(NeighbourHabitat.Read(file,"reader",()=>now.AddMilliseconds(i*250),room.Peer));
                    room.CheckSupport(bird);
                }
                Check(room.Peer==live&&room.Position(bird,body)==beforeRead&&bird.Duration==duration&&room.Travelling,
                    "Kilitli konum dosyasını yeniden okumak seçilmiş uçuşu çevirmiyor ve ölçümün zamanını ilerletmiyor");
                Check(NeighbourHabitat.Read(file,"reader",()=>now.AddMilliseconds(3001),live)==null,
                    "Tekrarlanan okuma hatasında üç saniyesini dolduran son konum bırakılıyor");
            }
            File.Delete(file);
            Check(NeighbourHabitat.Read(file,"reader",()=>now.AddMilliseconds(250),live)==null,
                "Açıkça geri çekilen dal kilitli dosyayla karışmıyor");
            var vessels=new object[]{new{x=-552,y=203,radius=30,depth=25},new{x=-1100,y=190,radius=22}};
            File.WriteAllText(file,json.Serialize(new{peer.version,peer.id,peer.session,peer.utcMs,peer.body,peer.perch,bowls=vessels}));
            var withBowls=NeighbourHabitat.Read(file,"reader",()=>now,live);
            Check(withBowls!=null&&withBowls.Fixtures.SequenceEqual(new[]{new Rect(-582,203,60,25)}),
                "Komşunun ağız ve derinlikle bildirdiği kap katı, eksik kap ölçüsü geçerli dalı geri çekmiyor");
            Vector offset=beforeRead;
            for(int i=11;i<=duration*20;i++){
                double t=i/20.0;bird.Elapsed=(int)t;bird.Fraction=t-bird.Elapsed;offset=room.Position(bird,body);
            }
            room.Arrive(bird);
            Check((home+offset-landing.Value).Length<.01&&room.Abroad&&!room.CanReachHome,"İniş gerçek dal üzerinde, evdeki mama erişim dışında");
            Check(!room.InHollow,"Bir komşu dalında durmak yuvanın içinde olmak sayılmaz");
            room.Nest=live;live.Hollow=true;
            sample.Publish(bird,outer,new Point(0,80),new Point(90,80),1,"perched",now);
            var placed=json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(geometry));
            Check(room.InHollow&&(bool)placed["inNest"],"İç dal üzerindeki fiziksel duruş diğer okuyucuya aktarılır");
            sample.Withdraw();live.Hollow=false;
            var nextBranch=new NeighbourHabitat{Session="next-branch",Scale=1,Body=new Rect(-275,130,38,64),
                Left=new Point(-365,200),Right=new Point(-180,200)};
            room.Peer=nextBranch;room.Seen=nextBranch.Body;room.SeenAt=DateTime.UtcNow;
            room.Sights=new[]{new PerchSight{Surface=nextBranch,Start=0,End=1,Captured=room.SeenAt}};
            Check(room.Candidate(room.SeenAt).HasValue&&room.ExpectedTravel(bird,bird.Station)>0,
                "Başka bir daldayken de görülen üçüncü desteğe uçmak motor seçenekleri arasında");
            room.Nest=null;
            room.Peer=null;room.CheckSupport(bird);
            Check(room.Travelling&&bird.Mind.Intention==Intent.Meet,"Destek kaybolunca motor geri dönebiliyor ve ilgi kararı korunuyor");

            var obstacle=new RoomTravel{Peer=live};bird=Fresh();var left=new Rect(-780,130,48,60);
            obstacle.Position(bird,left);var right=left;right.Offset(450,0);
            var stop=obstacle.Position(bird,right);right.Offset(stop);
            Check(obstacle.Blocked&&right.Right<live.Body.Left,"Motor geniş zaman adımında da katı gövdenin önünde kalıyor");
            var screen=new System.Drawing.Rectangle(-1600,0,1600,900);
            Check(screen.Contains(QuietCorner.Site(screen,1.5,true,true))&&screen.Contains(QuietCorner.Site(screen,1.5,false,false)),"Yuva farklı ölçekli negatif ekrandaki çalışma alanında kalıyor");
            var hollow=new NestHollow();var size=new Size(270,318);hollow.View.Measure(size);hollow.View.Arrange(new Rect(size));hollow.View.UpdateLayout();
            var hole=hollow.Opening();Check(hole.Width>70&&hole.Height>65&&hollow.Grip(true).Y>hole.Top,"Yuva ağındaki açıklık ve gerçek dal yüzeyi ekrana izdüşüyor");
            var outline=hollow.OuterContour();var aperture=hollow.HoleContour();
            Check(outline.Length>=50&&aperture.Length==32&&hollow.Ceiling().Y<hollow.Floor().Y&&hollow.FloorEnd(false).X<hollow.FloorEnd(true).X,
                "Yuvanın ön duvarı, açık deliği ve iki uçlu iç tabanı ortak çizim için ayrılıyor");
            var bitmap=new RenderTargetBitmap(270,318,96,96,PixelFormats.Pbgra32);bitmap.Render(hollow.View);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using(var output=File.Create(Path.Combine(dir,"ortak-yuva.png")))encoder.Save(output);
        }
        // Request a physical stroke phase rather than assuming a constant
        // number of turns per second while the feet still carry weight.
        static double FirstTurnTime(Bird b,double phase){
            double low=0,high=1;
            for(int i=0;i<42;i++){
                double middle=.5*(low+high);
                if(b.Room.StrokeTurns(b,middle/b.Duration)<phase)low=middle;else high=middle;
            }
            if(Math.Abs(b.Room.StrokeTurns(b,high/b.Duration)-phase)>1e-8)throw new Exception("İlk vuruşun örnekleme saati bulunamadı");
            return high;
        }
        static void WingPhaseSamplingChecks(){
            var memory=new WingSpanMemory();var trace=new WingSpanTrace();
            var parts=new Rect[BodyProjection.PartCount];
            for(int i=0;i<parts.Length;i++)parts[i]=Rect.Empty;
            Action<double,double,double> sample=(at,phase,reach)=>{
                parts[BodyProjection.LeftWing]=new Rect(0,-10,reach*100,10);
                trace.Observe(memory,parts,new Point(),100,false,at,phase,1,1);
            };
            sample(0,0,.4);sample(.1,.25,1.2);
            Check(memory.Evidence[0]==0,"İki uzak ölçüm arasındaki görünmeyen kanat açıklığı belleğe yazılmıyor");
            sample(.14,.375,.7);
            Check(Near(memory.Evidence[1],1)&&Near(memory.Ahead[1],.7),"Çırpış evresinin merkezindeki gerçek ölçüm tam ağırlıkla saklanıyor");
            sample(.14,.375,2);sample(.24,.71875,1.4);
            Check(Near(memory.Evidence[1],1)&&memory.Evidence[2]>0&&memory.Evidence[2]<1&&Near(memory.Ahead[2],1.4),
                "Tek yakın ölçüm kısmi kanıt, yinelenen kare ve uzaktaki diğer ölçüm ek kanıt vermiyor");
            trace.Clear();sample(1,.84375,.6);sample(1.02,.90625,1);
            Check(Near(memory.Ahead[3],.8)&&Near(memory.Evidence[3],1),"İki yakın ölçümün arasındaki kanat açıklığı tam ağırlıkla kestiriliyor");
            WingAcquisitionOrder();
            WingReachEvidence();
            WingScaleChanges();
            WingClearanceScale();
            WingSurfaceContinuity();
            DownstrokeEvidence();
            ShortenedBeatChecks();
            PoseEvidenceChecks();
            WingFlareEvidence();
            WingFlareReadout();
            WingContactReplay();
            PerchedTurnScale();
        }
        static void PoseEvidenceChecks(){
            var b=Fresh();var scene=new AviaryScene{Width=490,Height=268};
            ArrangeView(scene,490,268);
            b.Time=998;b.Station=b.Target=Place.Tunek;b.Action=Act.Bakiniyor;
            var contact=b.Mind.Feathers.Contact;
            scene.Pose(b);b.Time=999;
            for(int i=0;i<=30;i++){
                b.Fraction=i/32.0;scene.SenseFeathers(b);
            }
            Check(contact.Tracking&&!contact.CompleteInterval(),"Tek eski pozun tekrar okunması bir saniyelik tüy duyusu oluşturmuyor");
            contact.Clear();b.Time=1000;
            var other=new Bird{Time=b.Time,Action=b.Action};
            for(int i=0;i<=30;i++){
                b.Fraction=i/32.0;other.Fraction=b.Fraction;
                scene.Pose(other);scene.SenseFeathers(b);
            }
            bool absent=contact.Tracking&&!contact.CompleteInterval();
            for(int i=0;i<=30;i++){
                b.Time=1001;b.Fraction=i/32.0;
                scene.SenseFeathers(b);
                scene.Pose(b);scene.SenseFeathers(b);
            }
            bool present=contact.CompleteInterval();
            Check(absent&&present,"Eski veya başka bireye ait yüzey tüy duyusu sayılmıyor, aynı anda gelen güncel ölçüm korunuyor");

            var room=b.Room;
            foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,scene.Support(p));
            Action layout=()=>{
                var body=scene.BirdBounds();
                scene.MeasureFlightLayout(room,body,scene.GroundBelowFeet(),scene.ContactParts(),1);
                room.Position(b,body);scene.SenseFeathers(b);
            };
            b.Time=1002;b.Fraction=0;scene.Pose(b);layout();
            b.Action=Act.Ucuyor;b.Target=Place.Suluk;b.Duration=4;
            int seed=b.Seed;var intent=b.Mind.Intention;
            var memory=b.Mind.Travel.Motor.Wings;
            int added=0;
            for(int i=0;i<=40;i++){
                b.Elapsed=1;b.Time=1003;b.Fraction=i/50.0;
                double before=memory.Evidence.Sum();
                layout();
                if(memory.Evidence.Sum()!=before)throw new Exception("Eski kanat açıklığı yeni vuruş olarak öğrenildi");
                scene.Pose(b);layout();
                double after=memory.Evidence.Sum();
                if(after>before)added++;
                scene.SenseFeathers(b);
                if(after!=memory.Evidence.Sum())throw new Exception("Aynı kanat vuruşu tekrar sayıldı");
            }
            Check(added>0&&memory.Valid()&&b.Seed==seed&&b.Mind.Intention==intent&&b.Target==Place.Suluk&&b.Action==Act.Ucuyor,
                "Geç kalan sahne okuması aynı andaki serbest kanat ölçümünü tüketmiyor");
        }
        static void WingFlareEvidence(){
            int paths=0;
            foreach(int duration in new[]{2,3,5})foreach(bool left in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Time=1000;b.Action=Act.Bakiniyor;b.Station=b.Target=Place.Tunek;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,scene.Support(p));
                Action frame=()=>{
                    scene.Pose(b);
                    var body=scene.BirdBounds();
                    scene.MeasureFlightLayout(room,body,scene.GroundBelowFeet(),scene.ContactParts(),1);
                    room.Position(b,body);scene.SenseFeathers(b);
                };
                frame();b.Action=Act.Ucuyor;b.Target=left?Place.Yemlik:Place.Suluk;b.Duration=duration;
                var memory=b.Mind.Travel.Motor.Wings;
                for(int i=duration*50;i<=duration*96;i+=2){
                    double t=i/100.0;b.Elapsed=(int)t;b.Time=1000+b.Elapsed;b.Fraction=t-b.Elapsed;
                    double start=memory.Evidence.Sum();frame();
                    if(room.PoseProgress(room.LegProgress(b))>.78&&memory.Evidence.Sum()!=start)
                        throw new Exception("İniş duruşu serbest kanat vuruşu olarak öğrenildi");
                }
                if(!memory.Valid()||memory.Evidence.Sum()<=0)throw new Exception("Serbest çırpış ölçümü kayboldu");
                paths++;
            }
            Check(paths==6,"Altı 3B uçuşta serbest çırpış öğreniliyor, inişte sabitlenen bilek aynı belleği değiştirmiyor");
        }
        static void WingFlareReadout(){
            int cases=0;
            foreach(double scale in new[]{.7,1.0,1.8})foreach(int side in new[]{-1,1}){
                Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
                var feet=new Point(-740,210);
                var body=new Rect(feet.X-23*scale,feet.Y-60*scale,46*scale,65*scale);
                bird.Action=Act.Bakiniyor;room.SetAnchor(Place.Suluk,feet+new Vector(100*scale,0));
                room.Layout(body,feet);room.Position(bird,body);bird.Action=Act.Ucuyor;
                var motor=bird.Mind.Travel.Motor;
                for(int i=0;i<8;i++)motor.Wings.Learn(i,.85+.3*(i%4),1.9-.4*(i%4),1);
                double edge=side>0?body.Right+18*scale:body.Left-36*scale;
                room.Peer.Fixtures=new[]{new Rect(edge,body.Top-22*scale,18*scale,44*scale)};
                // Same feet and fixture. Only the phase clock varies with duration.
                Func<double,double> range=p=>{
                    double lo=1,hi=0;
                    for(int d=2;d<=16;d++){
                        bird.Duration=d;double up;double v=room.WingOpening(bird,p,0,out up);
                        lo=Math.Min(lo,v);hi=Math.Max(hi,v);
                    }
                    return hi-lo;
                };
                if(range(.72)<.05||range(.94)>1e-10)
                    throw new Exception("Sabit iniş duruşunun açıklığı hâlâ çırpış saatine bağlı");
                cases++;
            }
            Check(cases==6,"Üç ölçekte iki yandaki katı yüzeye kalan açıklık, bilek durduğunda çırpış evresinden bağımsız");
            // Integrate the four changes of slope in the acceleration
            // independently of FlightPath. Both the joint signal and the
            // remembered envelope must fade by this same amount.
            var heldFraction=new double[33];
            var probe=Fresh();var motion=new BirdMotion();
            probe.Action=Act.Ucuyor;probe.Station=Place.Yemlik;probe.Target=Place.Suluk;probe.Duration=3;
            Func<double,double> ramp=t=>t<=0?0:t*t*t/6;
            const double rise=1.0/3,width=.04;
            for(int j=0;j<heldFraction.Length;j++){
                double x=j/32.0,u=Math.Min(x,1-x);
                double blend=(ramp(u)-ramp(u-width)-ramp(u-rise+width)+ramp(u-rise))*1.5/(width*(rise-width));
                heldFraction[j]=x<=.5?blend:1-blend;
                double pose=.78+.16*x;
                PoseAt(probe,pose);motion.Sample(probe,probe.ObservationTime,false);
                double angle=2*Math.PI*probe.Room.StrokeTurns(probe,pose)-1;
                if(!Near(motion.Recovery,(.5+.5*Math.Cos(angle))*(1-heldFraction[j])))
                    throw new Exception("Kanat dönüş sinyali iniş sırasında gövde ölçümünden ayrıldı");
            }
            var wings=new WingSpanMemory();var empty=new WingSpanMemory();
            for(int i=0;i<8;i++)wings.Learn(i,.7+.18*i,2-.22*i,1);
            int poses=0;
            foreach(bool left in new[]{false,true})foreach(double height in new[]{65.0,120.0}){
                var folded=new Rect(-.3*height,-height,.6*height,height);
                var prior=new Rect(-(left?1.3:1.1)*height,-height,2.4*height,height);
                for(int i=0;i<16;i++){
                    double phase=i/16.0;
                    var cyclic=wings.Envelope(folded,prior,left,phase,0);
                    var held=empty.Envelope(folded,prior,left,phase,0);
                    for(int j=0;j<=32;j++){
                        double x=j/32.0,mix=heldFraction[j];
                        var box=wings.Envelope(folded,prior,left,phase,FlightPath.WingSettling(.78+.16*x));
                        if(!Near(box.Left,(1-mix)*cyclic.Left+mix*held.Left)||
                            !Near(box.Right,(1-mix)*cyclic.Right+mix*held.Right)||!box.Contains(folded))
                            throw new Exception("Kanat erişimi çırpış ile iniş arasında kesintili veya gövde dışında");
                        poses++;
                    }
                }
            }
            Check(poses==2112,"2.112 pozda iki kanadın erişimi iniş ölçüsüne kesintisiz geçiyor ve gövdeyi kapsıyor");
        }
        static void WingSurfaceContinuity(){
            int views=0;
            double splitError=0,stepError=0;
            foreach(double scale in new[]{.7,1.0,1.8})foreach(int side in new[]{-1,1})
            foreach(bool experienced in new[]{false,true}){
                Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
                var feet=new Point(-740,210);
                var body=new Rect(feet.X-23*scale,feet.Y-60*scale,46*scale,65*scale);
                bird.Action=Act.Bakiniyor;
                room.SetAnchor(Place.Suluk,feet+new Vector(100*scale,0));
                room.Layout(body,feet);room.Position(bird,body);
                bird.Action=Act.Ucuyor;bird.Duration=3;
                if(experienced)for(int i=0;i<8;i++)bird.Mind.Travel.Motor.Wings.Learn(i,1.35,.86,1);
                Func<Rect[],Vector> measure=solids=>{
                    room.Peer.Fixtures=solids;
                    double up;double lateral=room.WingOpening(bird,.5,0,out up);
                    return new Vector(lateral,up);
                };
                // Identical occupied area, reported as either one surface
                // or four neighbouring patches on opposite sides of a seam.
                double edge=side>0?body.Right+12*scale:body.Left-30*scale;
                foreach(var surface in new[]{
                    new Rect(feet.X-22*scale,body.Bottom+.28*body.Height,44*scale,12*scale),
                    new Rect(edge,body.Top-22*scale,18*scale,44*scale),
                    new Rect(feet.X-22*scale,body.Top-50*scale,44*scale,28*scale)}){
                    double w=surface.Width/2,h=surface.Height/2;
                    var whole=measure(new[]{surface});
                    var parts=measure(new[]{new Rect(surface.X,surface.Y,w,h),new Rect(surface.X+w,surface.Y,w,h),
                        new Rect(surface.X,surface.Y+h,w,h),new Rect(surface.X+w,surface.Y+h,w,h)});
                    splitError=Math.Max(splitError,(whole-parts).Length);
                    if(!(Math.Min(whole.X,whole.Y)<.999&&Math.Min(parts.X,parts.Y)<.999))
                        throw new Exception("Yakındaki yüzey farklı bölününce kanat duyusundan kayboldu");
                    views++;
                }
                foreach(bool lower in new[]{false,true}){
                    var previous=new Vector();
                    double travel=0;
                    for(int i=-600;i<=600;i++){
                        double offset=i*.1*scale;
                        var surface=lower?new Rect(feet.X+offset,body.Bottom+.28*body.Height,36*scale,16*scale):
                            new Rect(edge,body.Top-22*scale+offset,18*scale,22*scale);
                        var current=measure(new[]{surface});
                        if(i>-600){
                            double step=(current-previous).Length;
                            stepError=Math.Max(stepError,step);
                            travel+=step;
                        }
                        previous=current;
                    }
                    if(!(travel>.3))throw new Exception("Yüzey kanat aralığına girip çıkarken açıklık değişmedi");
                }
                var distant=measure(new[]{new Rect(feet.X,body.Bottom+2*body.Height,50*scale,50*scale),
                    new Rect(feet.X+side*800*scale,body.Top-30*scale,20*scale,60*scale)});
                if(distant!=new Vector(1,1))throw new Exception("Uzak yüzey serbest kanat ölçümünü kısıtladı");
            }
            Console.WriteLine("    Kanat alanı · {0} karşılaştırma, bölme farkı {1:F8}, en büyük adım {2:F8}",views,splitError,stepError);
            Check(views==36&&splitError<1e-8&&stepError<.02,
                "Aynı yüzeyin parçaları ve kenardaki küçük konum farkları kanat açıklığını sıçratmıyor");
        }
        static void WingContactReplay(){
            int paths=0;
            foreach(int mask in new[]{1,2,3})foreach(int interruption in new[]{0,1,2}){
                var b=Fresh();var room=b.Room;var feet=new Point(-740,210);
                var body=new Rect(feet.X-42,feet.Y-90,84,100);
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(100,0));
                b.Action=Act.Bakiniyor;room.Layout(body,feet);room.Position(b,body);
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                parts[BodyProjection.Head]=new Rect(feet.X+20,feet.Y-75,10,10);
                parts[BodyProjection.Tail]=new Rect(feet.X-32,feet.Y-30,10,10);
                parts[BodyProjection.LeftWing]=parts[BodyProjection.RightWing]=new Rect(feet.X-25,feet.Y-55,95,10);
                b.Action=Act.Ucuyor;b.Duration=3;b.Elapsed=0;
                Action<double,int> sample=(phase,free)=>{
                    b.Fraction=FirstTurnTime(b,phase);room.Layout(body,feet,parts);room.Position(b,body);room.FeelWings(b,1,free);
                };
                sample(.09375,mask);sample(.15625,mask);sample(.3125,mask);
                if(interruption==1)sample(.11,0);
                if(interruption==2){sample(.33,0);sample(.30,mask);sample(.3125,mask);}
                sample(.40625,mask);sample(.58,mask);sample(.65625,mask);
                var evidence=b.Mind.Travel.Motor.Wings.Evidence;
                for(int side=0;side<2;side++)for(int cell=0;cell<3;cell++){
                    bool expected=(mask&(1<<side))!=0&&(cell!=1||interruption!=2);
                    if((evidence[4*side+cell]>0)!=expected)
                        throw new Exception("Gecikmiş kanat teması veya temastan önceki eski poz ölçümü bozdu: "+interruption);
                }
                paths++;
            }
            Check(paths==9,"Dokuz dizide geç temas sağlam ölçümü koruyor, gerçek temasın iki yanı tek vuruş sayılmıyor");
        }
        static void ShortenedBeatChecks(){
            // Hold the body's clearance fixed while each joint traverses
            // its full range. The lower branch must still move. The high
            // point and a completely free excursion must remain unmodified.
            int sweeps=0;
            foreach(double amplitude in new[]{41.0,48,52,62}){
                double centre=amplitude<50?8:6,minimum=centre-amplitude,step=amplitude/200;
                for(int limit=-83;limit<=7;limit++){
                    double previous=0,slope=0;
                    for(int i=0;i<=400;i++){
                        double asked=minimum+i*step;
                        double angle=BirdMotion.ClearStroke(asked,limit,minimum,amplitude);
                        double rate=(angle-previous)/step;
                        if(!(angle>=Math.Max(limit,asked)-1e-10&&angle<=centre+amplitude+1e-10)||
                            (i==400||limit<minimum-.25*amplitude)&&angle!=asked||
                            i>0&&(rate<.2-1e-9||rate>1+1e-9)||
                            i>1&&Math.Abs(rate-slope)*amplitude/step>2.401)
                            throw new Exception("Kanat erişim sınırında hız, ivme veya açı bozuldu");
                        previous=angle;slope=rate;
                    }
                    sweeps++;
                }
            }
            Check(sweeps==364&&BirdMotion.ClearStroke(17,7,17,0)==17,
                "364 açı dizisinde aşağı vuruş yüzeyi aşmıyor, eklem kilitlenmiyor ve üst uç aynı kalıyor");

            const int hz=600;
            double armPeak=0,wristPeak=0;
            var random=new Random(407113);
            for(int k=0;k<16;k++){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                double start=random.NextDouble(),end=random.NextDouble();
                t.RestGrip=start;t.GoalGrip=end;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;
                b.Duration=FlightMotor.ResidentSeconds(Math.Abs(end-start));b.Fatigue=random.NextDouble();
                t.Motor.Launch(b);t.Motor.Pending.Command=.64*random.NextDouble()-.32;
                var seed=b.Seed;var decision=b.Mind.Intention;
                double arm=0,wrist=0,v=0,w=0;
                int frames=0;
                for(int i=0;i<hz*b.Duration;i++){
                    double age=i/(double)hz;b.Elapsed=(int)age;b.Fraction=age-b.Elapsed;
                    m.Sample(b,age,end<start);
                    if(m.Spread<.90||m.Progress>=FlightPath.ExtensionStart)continue;
                    double a=(m.Beat-arm)*hz,h=(m.HandBeat-wrist)*hz;
                    if(frames++>=2){
                        armPeak=Math.Max(armPeak,Math.Abs(a-v)*hz);
                        wristPeak=Math.Max(wristPeak,Math.Abs(h-w)*hz);
                    }
                    arm=m.Beat;wrist=m.HandBeat;v=a;w=h;
                }
                if(frames<300||b.Seed!=seed||b.Mind.Intention!=decision||b.Target!=Place.Suluk||b.Action!=Act.Ucuyor)
                    throw new Exception("Vuruş ölçümünde yetersiz örnek veya değişen uçuş hedefi");
            }
            double frequency=2*Math.PI*3.65;
            Console.WriteLine("    Aşağı vuruş · omuz {0:F0}, bilek {1:F0} derece/s²",armPeak,wristPeak);
            Check(armPeak>0&&wristPeak>0&&armPeak<4*48*frequency*frequency&&wristPeak<4*62*frequency*frequency,
                "16 uçuşta iki eklemin en yüksek açısal ivmesi serbest vuruş tepesinin dört katı altında kalıyor");
        }
        static void DownstrokeEvidence(){
            int free=0,restricted=0,slight=0,incorrect=0;
            foreach(bool left in new[]{false,true})foreach(int duration in new[]{2,3,5}){
                var b=Fresh();b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;b.Duration=duration;
                var motion=new BirdMotion();
                for(int i=1;i<200;i++){
                    double age=duration*i/200.0;b.Elapsed=(int)age;b.Fraction=age-b.Elapsed;
                    motion.Sample(b,age,left);
                    if(motion.Spread<.3||motion.Progress>=.78)continue;
                    double phase=2*Math.PI*b.Room.StrokeTurns(b,motion.Progress)-1;
                    // This open-sided fixture is before the flare. Compare the
                    // shoulder and wrist oscillations to the resulting pose.
                    double shoulder=8+(48-7*motion.Brake)*Math.Sin(phase);
                    double wrist=6+(62-10*motion.Brake)*Math.Sin(phase-.54);
                    double correction=Math.Max(Math.Abs(motion.Beat-shoulder),Math.Abs(motion.HandBeat-wrist));
                    if(correction>2)restricted++;
                    if(correction>0&&correction<.2)slight++;
                    if(correction==0)free++;
                    if((correction==0)!=motion.FreeStroke)incorrect++;
                }
            }
            Console.WriteLine("    Aşağı vuruş · {0} serbest, {1} sınırlı, {2} yanlış ölçüm",free,restricted,incorrect);
            Check(free>100&&restricted>20&&slight>0&&incorrect==0,"Yüzey nedeniyle çok az kısalan vuruş da serbest kanat erişimi olarak öğrenilmiyor");
        }
        static double ScaledPerchedTurn(double before,double after,int side,int separation){
            Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
            var feet=new Point(-740,210);bird.Action=Act.Bakiniyor;
            room.SetAnchor(Place.Suluk,feet+new Vector(100*before,0));
            var body=new Rect(feet.X-49*before,feet.Y-66*before,78*before,72*before);
            room.Layout(body,feet);var origin=feet+room.Position(bird,body);
            room.SetAnchor(Place.Suluk,feet+new Vector(100*after,0));
            double gap=(separation==1?65:34)*after;
            double top=origin.Y-(separation==2?72:22)*after;
            room.Peer.Body=new Rect(origin.X+(side<0?-gap-10*after:gap),top,10*after,12*after);
            return room.SupportedYaw(-side*.91,1);
        }
        static void PerchedTurnScale(){
            int paths=0;
            foreach(double before in new[]{.7,1.8})foreach(double after in new[]{.85,1.45})
            foreach(int side in new[]{-1,1})foreach(int separation in new[]{0,1,2}){
                double expected=ScaledPerchedTurn(after,after,side,separation);
                double measured=ScaledPerchedTurn(before,after,side,separation);
                if(separation==0?!(Math.Abs(expected)>0&&Math.Abs(expected)<.90):Math.Abs(expected+side*.91)>1e-8)
                    throw new Exception("Test gövdesinin kuyrukla aralığı kurulamadı");
                if(Math.Abs(measured-expected)>1e-8)
                    throw new Exception("Tünekteki dönüş, önceki gövde ölçeğine göre kısıtlandı");
                paths++;
            }
            Check(paths==24,"Tünekteki dönüşün fiziksel açıklığı güncel izdüşümle ölçülüyor");
            int samples=0;
            foreach(int side in new[]{-1,1}){
                Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
                var feet=new Point(-740,210);bird.Action=Act.Bakiniyor;
                var body=new Rect(feet.X-49,feet.Y-66,78,72);
                room.Layout(body,feet);room.Position(bird,body);
                var target=room.Candidate(DateTime.UtcNow);
                bird.Duration=room.Begin(bird,Place.Tunek,Act.Izliyor);
                bird.Action=Act.Ucuyor;bird.Elapsed=bird.Duration;room.Position(bird,body);room.Arrive(bird);
                if(!room.Abroad||!target.HasValue)throw new Exception("Dönüş için ortak dal kurulamadı");
                bird.Action=Act.Izliyor;
                room.Peer.Fixtures=new[]{new Rect(target.Value.X+(side>0?35:-45),target.Value.Y-22,10,12)};
                double requested=-side*.91,limited=room.SupportedYaw(requested,1);
                if(!(Math.Abs(limited)>0&&Math.Abs(limited)<.90))throw new Exception("Ortak dalda kısmi dönüş kurulamadı");
                for(int i=0;i<6;i++){
                    var shape=i%2==0?new Rect(feet.X-27,feet.Y-66,56,72):body;
                    room.Layout(shape,feet);room.Position(bird,shape);
                    if(!Near(room.SupportedYaw(requested,1),limited))
                        throw new Exception("Ortak dalda kısalan izdüşüm bir sonraki dönüşü genişletti");
                    samples++;
                }
                room.Peer.Fixtures=new Rect[0];
                if(!Near(room.SupportedYaw(requested,1),requested))throw new Exception("Kaldırılan engel dönüşü sınırladı");
            }
            Check(samples==12,"Ortak dalda 12 değişken gövde izdüşümü aynı dönüş boşluğunu veriyor, engel kalkınca açıklık güncelleniyor");
        }
        static Vector ScaledWingClearance(bool remote,double before,double after,int side,bool ceiling,bool experienced,Act pose=Act.Bakiniyor){
            Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
            var feet=new Point(-740,210);bird.Action=pose;
            room.SetAnchor(Place.Suluk,feet+new Vector(100*before,0));
            var body=new Rect(feet.X-26*before,feet.Y-67*before,56*before,80*before);
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            int bearing=experienced?-1:1;
            parts[BodyProjection.Head]=new Rect(feet.X+bearing*16*before,feet.Y-62*before,8*before,9*before);
            parts[BodyProjection.Tail]=new Rect(feet.X-bearing*16*before,feet.Y-20*before,9*before,8*before);
            if(experienced){
                var wings=bird.Mind.Travel.Motor.Wings;
                for(int i=0;i<8;i++)wings.Learn(i,i<4?1.55:1.04,i<4?.97:1.37,1);
            }
            room.Layout(body,feet,parts);room.Position(bird,body);
            bird.Duration=remote?room.Begin(bird,Place.Tunek,Act.Izliyor):3;
            if(room.Travelling!=remote)throw new Exception("Test uçuşunun başlangıcı ölçülemedi");
            bird.Action=Act.Ucuyor;
            room.SetAnchor(Place.Suluk,feet+new Vector(100*after,0));
            var obstacle=ceiling?new Rect(feet.X-11*after,feet.Y-109*after,22*after,18*after):
                new Rect(feet.X+(side<0?-70:56)*after,feet.Y-48*after,14*after,18*after);
            room.Peer.Fixtures=new[]{obstacle};
            double overhead;double opening=room.WingOpening(bird,0,0,out overhead);
            return new Vector(opening,overhead);
        }
        static void WingClearanceScale(){
            int paths=0,provisional=0;
            foreach(bool remote in new[]{false,true})foreach(double before in new[]{.7,1.8})
            foreach(double after in new[]{.85,1.45})foreach(int obstacle in new[]{-1,0,1})
            foreach(bool experienced in new[]{false,true}){
                bool ceiling=obstacle==0;
                var reference=ScaledWingClearance(remote,after,after,obstacle,ceiling,experienced);
                var measured=ScaledWingClearance(remote,before,after,obstacle,ceiling,experienced);
                double partial=ceiling?reference.Y:reference.X;
                if(!(partial>0&&partial<1))throw new Exception("Kısmi kanat açıklığı için engel kurulamadı · "+obstacle+" / "+partial);
                if((measured-reference).Length>1e-8)
                    throw new Exception("Eski çizim ölçeği kanadın bugünkü hareket alanını değiştirdi · "+obstacle+" / "+before+" / "+after);
                var first=ScaledWingClearance(remote,before,after,obstacle,ceiling,experienced,Act.Iciyor);
                if((first-reference).Length>1e-8)
                    throw new Exception("Sabit boy öğrenilmeden önceki kanat boşluğu yanlış ölçeklendi · "+remote+" / "+obstacle+" / "+before+" / "+after);
                provisional++;
                paths++;
            }
            Check(paths==48,"48 ölçek geçişinde iki gövde yönü ve farklı kanat bellekleriyle yan ve üst boşluk güncel geometriden ölçülüyor");
            Check(provisional==48,"48 ölçek geçişinde ilk görüntüde su içen gövdenin kapladığı alan boy ölçüsü öğrenilmeden korunuyor");
        }
        static void WingScaleChanges(){
            int paths=0;
            foreach(bool remote in new[]{false,true})foreach(bool facingLeft in new[]{false,true})
            foreach(double initialScale in new[]{.75,1.5})foreach(double nextScale in new[]{.65,1.8})
            foreach(bool pendingLayout in new[]{false,true}){
                Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
                var feet=new Point(-740,210);bird.Action=Act.Bakiniyor;
                var folded=new Rect(feet.X-23*initialScale,feet.Y-90*initialScale,46*initialScale,100*initialScale);
                room.SetAnchor(Place.Suluk,feet+new Vector(100*initialScale,0));
                room.Layout(folded,feet);room.Position(bird,folded);
                bird.Duration=remote?room.Begin(bird,Place.Tunek,Act.Izliyor):3;
                if(room.Travelling!=remote)throw new Exception("Kanat ölçümü için uçuş kurulamadı");
                bird.Action=Act.Ucuyor;bird.Elapsed=0;
                int index=0;
                foreach(double phase in new[]{.09375,.15625,.34375,.40625}){
                    double scale=index++==0?initialScale:nextScale;
                    bird.Fraction=FirstTurnTime(bird,phase);
                    room.SetAnchor(Place.Suluk,feet+new Vector(100*scale,0));
                    var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    int sign=facingLeft?-1:1;
                    parts[BodyProjection.Head]=new Rect(feet.X+8*sign*scale,feet.Y-72*scale,6*scale,6*scale);
                    parts[BodyProjection.Tail]=new Rect(feet.X-8*sign*scale,feet.Y-17*scale,6*scale,6*scale);
                    for(int side=0;side<2;side++){
                        double front=side==0?72:101,back=side==0?45:34;
                        parts[side==0?BodyProjection.LeftWing:BodyProjection.RightWing]=
                            new Rect(feet.X-(facingLeft?front:back)*scale,feet.Y-50*scale,(front+back)*scale,8*scale);
                    }
                    var body=new Rect(feet.X-101*scale,feet.Y-92*scale,202*scale,94*scale);
                    room.Layout(body,feet,parts);room.Position(bird,body);
                    if(pendingLayout)room.SetAnchor(Place.Suluk,feet+new Vector(136*scale,0));
                    room.FeelWings(bird,1,3);
                }
                var memory=bird.Mind.Travel.Motor.Wings;
                for(int side=0;side<2;side++)for(int cell=0;cell<2;cell++){
                    int i=side*4+cell;
                    if(!(memory.Evidence[i]>0)||!Near(memory.Ahead[i],side==0?.72:1.01)||!Near(memory.Behind[i],side==0?.45:.34))
                        throw new Exception("Aynı kanat pozu ölçek değişince farklı öğrenildi · "+remote+" / "+initialScale+" / "+nextScale+" / "+i);
                }
                paths++;
            }
            Check(paths==32,"32 yerel ve ortak alan uçuşunda kanat açıklığı, çizimin kendi ölçeğiyle aynı beden ölçüsünü veriyor");
            foreach(bool uprightMeasured in new[]{false,true})foreach(bool loseScale in new[]{false,true}){
                var bird=Fresh();var room=bird.Room;var feet=new Point(-740,210);
                var body=new Rect(feet.X-42,feet.Y-90,84,100);
                room.SetAnchor(Place.Tunek,feet);
                if(uprightMeasured)room.SetAnchor(Place.Suluk,feet+new Vector(100,0));
                bird.Action=Act.Bakiniyor;room.Layout(body,feet);room.Position(bird,body);
                bird.Action=Act.Ucuyor;bird.Duration=3;
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                parts[BodyProjection.Head]=new Rect(feet.X+14,feet.Y-65,8,7);
                parts[BodyProjection.Tail]=new Rect(feet.X-18,feet.Y-14,10,7);
                parts[BodyProjection.LeftWing]=new Rect(feet.X-25,feet.Y-55,95,10);
                foreach(double phase in new[]{.09375,.15625,.34375,.40625}){
                    bird.Fraction=FirstTurnTime(bird,phase);
                    room.SetAnchor(Place.Suluk,loseScale&&phase==.15625?feet:feet+new Vector(100,0));
                    room.Layout(body,feet,parts);room.Position(bird,body);room.FeelWings(bird,1,1);
                }
                var evidence=bird.Mind.Travel.Motor.Wings.Evidence;
                if((evidence[0]>0)!=(uprightMeasured&&!loseScale)||(evidence[1]>0)!=uprightMeasured)
                    throw new Exception("Eksik duran beden veya eksik anlık ölçek kanat belleği oluşturdu");
            }
            Check(true,"Duran bedenin ölçeği eksikken kanat ölçümü yapılmıyor, uçuş içi ölçek boşluğundan sonra sağlam çırpış okunuyor");
            int postures=0;
            foreach(Act pose in new[]{Act.Yiyor,Act.Iciyor,Act.Taranıyor,Act.Uyuyor})
            foreach(bool remote in new[]{false,true})foreach(bool upright in new[]{false,true}){
                Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
                var feet=new Point(-740,210);
                var bent=new Rect(feet.X-42,feet.Y-61,84,66);
                bird.Action=pose;room.Layout(bent,feet);room.Position(bird,bent);
                bird.Action=Act.Dinleniyor;
                if(upright){
                    var standing=new Rect(feet.X-30,feet.Y-90,60,100);
                    room.Layout(standing,feet);room.Position(bird,standing);
                }
                var memory=FirstWingSample(bird,feet,remote);
                if(upright?!(memory.Evidence[0]>0&&Near(memory.Ahead[0],.70)&&Near(memory.Behind[0],.25)):
                    memory.Evidence.Any(e=>e>0))throw new Exception("Kanat ölçümünde yanlış boy kullanıldı · "+pose+" / "+remote+" / "+upright);
                postures++;
            }
            Check(postures==16,"16 yerel ve ortak alan uçuşunda kanat belleği ilk güvenilir dik duruşla ölçü alıyor");
            RenderedPostureChecks();
        }
        static WingSpanMemory FirstWingSample(Bird bird,Point feet,bool remote){
            var room=bird.Room;
            bird.Duration=remote?room.Begin(bird,Place.Tunek,Act.Izliyor):3;
            if(room.Travelling!=remote)throw new Exception("Kanat belleği için uçuş kurulamadı");
            bird.Action=Act.Ucuyor;bird.Elapsed=0;
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            parts[BodyProjection.Head]=new Rect(feet.X+14,feet.Y-65,8,7);
            parts[BodyProjection.Tail]=new Rect(feet.X-18,feet.Y-14,10,7);
            parts[BodyProjection.LeftWing]=new Rect(feet.X-25,feet.Y-55,95,10);
            var body=new Rect(feet.X-30,feet.Y-78,100,81);
            foreach(double phase in new[]{.09375,.15625}){
                bird.Fraction=FirstTurnTime(bird,phase);
                room.Layout(body,feet,parts);room.Position(bird,body);room.FeelWings(bird,1,1);
            }
            return bird.Mind.Travel.Motor.Wings;
        }
        static void RenderedPostureChecks(){
            int samples=0;
            // Compare an ongoing reach interrupted at five seconds with
            // one that has already eased out. Both switch activity at
            // exactly the same instant, with no reset of the neck motor.
            foreach(Act pose in new[]{Act.Yiyor,Act.Iciyor})foreach(bool sustained in new[]{true,false}){
                var model=Fresh();var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);
                model.Station=model.Target=pose==Act.Yiyor?Place.Yemlik:Place.Suluk;model.Duration=sustained?0:5;
                double initialHeight=0;
                for(int i=0;i<=120;i++){
                    model.Action=i<100?pose:Act.Bakiniyor;
                    model.Time=1000+i/20;model.Elapsed=(i<100?i:i-100)/20;model.Fraction=(i%20)/20.0;
                    scene.Pose(model);
                    if(i!=100&&i!=102&&i!=120)continue;
                    var bounds=scene.BirdBounds();var feet=scene.GroundBelowFeet();
                    if(i==100)initialHeight=bounds.Height;
                    if(i==120&&(sustained?bounds.Height<=initialHeight*1.1:Math.Abs(bounds.Height-initialHeight)>1))
                        throw new Exception("Kap geçişinde gövdenin başlangıç yüksekliği yanlış");
                    // Give each observation a fresh memory and the same calibrated wing.
                    var bird=Fresh();bird.Action=model.Action;var room=bird.Room;
                    room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(100,0));
                    scene.MeasureFlightLayout(room,bounds,feet,scene.ContactParts(),1);room.Position(bird,bounds);
                    var memory=FirstWingSample(bird,feet,false);
                    // At this projection the timed grain reach still has
                    // 1.60 px of bill error on its first upright frame.
                    // The timed water reach has 0.02 px. By frame 102
                    // both are within a pixel. Neither sustained reach is.
                    bool unsettled=sustained?i<120:i==100&&pose==Act.Yiyor;
                    if(unsettled?memory.Evidence.Any(e=>e>0):
                        !(memory.Evidence[0]>0&&Near(memory.Ahead[0],70/bounds.Height)&&Near(memory.Behind[0],25/bounds.Height)))
                        throw new Exception("Gövde doğrulurken kanat ölçümü yanlış zamana bağlandı · "+pose+" / "+i);
                    samples++;
                }
            }
            Check(samples==12,"3B yem ve su geçişlerinde eğik duruş boy ölçüsü vermiyor, doğrulmuş duruş beklemeden ölçülebiliyor");
        }
        static void WingReachEvidence(){
            int paths=0;
            foreach(bool facing in new[]{false,true})foreach(int badSide in new[]{0,1})
            foreach(bool rear in new[]{false,true})foreach(bool early in new[]{false,true})
            foreach(double bad in new[]{4.0,4.125,5.5}){
                var memory=new WingSpanMemory();var trace=new WingSpanTrace();
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                Action<int,double,double> put=(phaseIndex,at,phase)=>{
                    for(int side=0;side<2;side++){
                        bool uncertain=side==badSide&&phaseIndex==(early?0:1);
                        double front=uncertain&&!rear?bad:.8,behind=uncertain&&rear?bad:.6;
                        double left=facing?front:behind,right=facing?behind:front;
                        parts[side==0?BodyProjection.LeftWing:BodyProjection.RightWing]=new Rect(-100*left,-10,100*(left+right),10);
                    }
                    trace.Observe(memory,parts,new Point(),100,facing,at,phase,3,1);
                };
                put(0,100,.09375);put(1,100.04,.15625);
                for(int side=0;side<2;side++){
                    int slot=4*side;bool affected=side==badSide,valid=!affected||bad<=4;
                    double expectedFront=affected&&!rear?(bad+.8)*.5:.8;
                    double expectedBehind=affected&&rear?(bad+.6)*.5:.6;
                    if(!Near(memory.Evidence[slot],valid?1:0)||
                        !Near(memory.Ahead[slot],valid?expectedFront:0)||!Near(memory.Behind[slot],valid?expectedBehind:0))
                        throw new Exception("Geçersiz kanat açıklığı iki poz arasında ortalamaya girdi · "+bad+" / "+side);
                }
                put(2,100.10,.34375);put(3,100.14,.40625);
                if(!memory.Valid()||!Near(memory.Evidence[1],1)||!Near(memory.Evidence[5],1))
                    throw new Exception("Yeni ölçülebilir çırpış bellek tarafından alınmadı");
                paths++;
            }
            Check(paths==48,"48 çırpış dizisinde her kanadın iki ölçümü ayrı doğrulanıyor, sınırdaki erişim ve sonraki geçerli çırpış korunuyor");
            foreach(string missing in new[]{"height","zero","feet","parts","incomplete","gain"}){
                var trace=new WingSpanTrace();var memory=new WingSpanMemory();
                var parts=Enumerable.Repeat(new Rect(-50,-10,150,10),BodyProjection.PartCount).ToArray();
                var absent=missing=="parts"?null:missing=="incomplete"?new Rect[2]:parts;
                var feet=new Point(missing=="feet"?double.NaN:0,0);
                double height=missing=="height"?double.PositiveInfinity:missing=="zero"?0:100;
                trace.Observe(memory,parts,new Point(),100,false,100,.09375,3,1);
                trace.Observe(memory,absent,feet,height,false,100.04,.15625,3,missing=="gain"?double.PositiveInfinity:1);
                trace.Observe(memory,parts,new Point(),100,false,100.12,.34375,3,1);
                trace.Observe(memory,parts,new Point(),100,false,100.16,.40625,3,1);
                if(!memory.Valid()||memory.Evidence[0]!=0||memory.Evidence[4]!=0||
                    memory.Evidence[1]!=1||memory.Evidence[5]!=1)
                    throw new Exception("Eksik beden ölçümünden sonra çırpış belleği toparlanmadı · "+missing);
            }
            Check(true,"Altı eksik veya geçersiz beden ölçümünden sonra kanat belleği sağlam iki pozla yeniden öğrenebiliyor");
        }
        static void WingAcquisitionOrder(){
            int cases=0;
            foreach(double origin in new[]{0.0,3000000.0})foreach(bool left in new[]{false,true})
            foreach(int mask in new[]{1,2,3}){
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                var reference=new WingSpanMemory();var delivered=new WingSpanMemory();
                var first=new WingSpanTrace();var second=new WingSpanTrace();
                Action<WingSpanTrace,WingSpanMemory,double,double,double> put=(trace,memory,stamp,phase,width)=>{
                    parts[BodyProjection.LeftWing]=new Rect(-14,-10,width+14,11);
                    parts[BodyProjection.RightWing]=new Rect(-width,-15,width+24,13);
                    trace.Observe(memory,parts,new Point(),100,left,origin+stamp,phase,mask,1);
                };
                foreach(var trace in new[]{first,second}){
                    var state=trace==first?reference:delivered;
                    put(trace,state,0,.08,72);put(trace,state,.06,.125,86);
                    put(trace,state,.12,.18,95);
                    if(trace==second){
                        put(trace,state,.01,.09,140);put(trace,state,.06,.125,160);
                        put(trace,state,double.NaN,.30,180);put(trace,state,double.PositiveInfinity,.325,200);
                    }
                    put(trace,state,.24,.375,110);
                    trace.Clear();
                    put(trace,state,1,.08,52);put(trace,state,1.18,.125,64);
                    put(trace,state,1.361,.375,78);
                }
                for(int i=0;i<8;i++){
                    bool side=(mask&(1<<(i/4)))!=0;
                    double count=side&&i%4==0?2:side&&i%4==1?1:0;
                    if(!Near(reference.Evidence[i],count)||!Near(delivered.Evidence[i],count)||
                        !Near(reference.Ahead[i],delivered.Ahead[i])||!Near(reference.Behind[i],delivered.Behind[i])||
                        !Near(reference.AheadVariance[i],delivered.AheadVariance[i])||
                        !Near(reference.BehindVariance[i],delivered.BehindVariance[i]))
                        throw new Exception("Kanat belleğinde zaman sırasına uymayan ölçüm: "+origin+" / "+mask+" / "+i);
                }
                cases++;
            }
            Check(cases==12,"İki yönde ve üç kanat maskesinde geç veya saatsiz ölçüm yeniden deneyim yazmıyor, zaman sınırındaki taze örnek korunuyor");
        }
        static void ObliqueArrivalTime(){
            int cases=0;
            foreach(double angle in new[]{0.0,37,90,180})foreach(double lateral in new[]{0.0,12,16,19.5})
            foreach(int slices in new[]{1,4,16})foreach(double clock in new[]{100.125,2147483640.125}){
                var axis=new Vector(Math.Cos(angle*Math.PI/180),Math.Sin(angle*Math.PI/180));
                var across=new Vector(-axis.Y,axis.X);var goal=new Point(-1150,210);
                var origin=goal+400*axis;
                double rim=Math.Sqrt(20*20-lateral*lateral);
                var before=goal+(rim+6)*axis+lateral*across;
                var after=before-8*axis;
                var trace=new FlightTimingTrace(origin,goal,100,clock);var memory=new FlightTiming();
                for(int i=1;i<=5;i++)trace.Observe(origin+(before-origin)*(i/5.0),goal,clock+i*.25);
                for(int i=1;i<=slices;i++){
                    var point=before+(after-before)*(i/(double)slices);double t=clock+1.25+.25*i/slices;
                    trace.Observe(point,goal,t);trace.Observe(point,goal,t);
                }
                trace.Observe(goal,goal,clock+1.75);trace.Finish(memory,clock+1.75,1);
                if(Math.Abs(memory.Seconds[2]-1.4375)>1e-8||!Near(memory.Evidence[2],1))
                    throw new Exception("Eğik gelişin hedef çevresine girdiği an yanlış: "+angle+" / "+lateral+" / "+slices+" / "+memory.Seconds[2]);
                cases++;
            }
            Check(cases==96,"96 eğik ve düz inişte hedef çevresine giriş zamanı, yol üzerindeki ek karelerden ve ekran yönünden bağımsız");
            var target=new Point(100,50);
            foreach(string fault in new[]{"iki konum","eksik kuş","eksik hedef","eksik saat"}){
                var trace=new FlightTimingTrace(new Point(0,50),target,50,0);var memory=new FlightTiming();
                for(int i=1;i<=16;i++){
                    double time=i*.125;var at=new Point(100*i/16.0,50);
                    trace.Observe(at,target,time);
                    if(i!=5)continue;
                    if(fault=="iki konum")trace.Observe(at+new Vector(3,0),target,time);
                    if(fault=="eksik kuş")trace.Observe(new Point(double.NaN,50),target,time+.01);
                    if(fault=="eksik hedef")trace.Observe(at,new Point(100,double.NaN),time+.01);
                    if(fault=="eksik saat")trace.Observe(at,target,double.NaN);
                }
                trace.Finish(memory,2,1);
                if(!memory.Valid()||memory.Evidence.Any(v=>v!=0))throw new Exception("Belirsiz uçuş izi belleğe süre yazdı: "+fault);
            }
            var idle=new FlightTiming();
            foreach(double rate in new[]{0.0,double.NaN,double.PositiveInfinity})idle.Learn(2,1.9,rate);
            Check(idle.Valid()&&idle.Evidence.All(v=>v==0),"Eksik veya çelişkili konum, saat ve öğrenme katsayısı uçuş belleğine deneyim yazmıyor");
        }
        static void CrossingBetweenFlightFrames(){
            int cases=0;
            foreach(var axis in new[]{new Vector(1,0),new Vector(-1,0),new Vector(0,1),new Vector(0,-1)})
            foreach(double lateral in new[]{0.0,12,16,20,21})foreach(double exit in new[]{28.0,44.0})
            foreach(int slices in new[]{1,4,16}){
                var across=new Vector(-axis.Y,axis.X);var target=new Point(-1150,210);
                var origin=target+400*axis;var first=target+28*axis+lateral*across;
                var after=target-exit*axis+lateral*across;
                var trace=new FlightTimingTrace(origin,target,100,0);var memory=new FlightTiming();
                for(int i=1;i<=5;i++)trace.Observe(origin+(first-origin)*(i/5.0),target,i*.25);
                for(int i=1;i<=slices;i++)
                    trace.Observe(first+(after-first)*(i/(double)slices),target,1.25+.25*i/slices);
                trace.Observe(target,target,1.75);trace.Finish(memory,1.75,1);
                double finalDistance=(after-target).Length;
                bool earlier=lateral<=20&&finalDistance<=40;
                double expected=earlier?1.25+.25*(28-Math.Sqrt(400-lateral*lateral))/(28+exit):
                    1.5+.25*(1-20/finalDistance);
                if(!Near(memory.Seconds[2],expected)||!Near(memory.Evidence[2],1))
                    throw new Exception("Kareler arasındaki geçişte uçuş süresi · "+lateral+" / "+exit+" / "+slices+" / "+memory.Seconds[2]);
                cases++;
            }
            Check(cases==120,"120 sentetik yolda iki konum arasındaki ilk geçiş, teğet, yakın ıskalama ve yeniden giriş farklı örnek hızlarında ayrılıyor");
            var goal=new Point(-1150,210);
            foreach(int sign in new[]{-1,1}){
                var axis=new Vector(sign,0);var start=goal+400*axis;
                var stop=new FlightTimingTrace(start,goal,100,0);var memory=new FlightTiming();
                for(int i=1;i<=5;i++)stop.Observe(start-368*axis*(i/5.0),goal,i*.25);
                stop.Observe(goal+26*axis,goal,1.5);stop.Observe(goal+26*axis,goal,1.625);
                stop.Observe(goal+32*axis,goal,1.75);stop.Observe(goal,goal,2);
                stop.Finish(memory,2,1);
                if(!Near(memory.Seconds[2],1.84375))throw new Exception("Henüz varılmayan yol uzantısı giriş sayıldı");
            }
            Check(true,"Durup geri çekilen iki yolda yalnızca gözlenen son doğru parçası giriş zamanı veriyor");
        }
        static Bird SharedTimingRoute(out Rect body){
            var bird=Fresh();var room=bird.Room;var anchor=new Point(-740,210);var now=DateTime.UtcNow;
            var peer=new NeighbourHabitat{Body=new Rect(-1320,100,50,80),Left=new Point(-1390,210),
                Right=new Point(-1140,210),Scale=1,Session="timing"};
            room.Peer=peer;room.SeenAt=now;room.Seen=peer.Body;
            room.Sights=new[]{new PerchSight{Surface=peer,Start=0,End=1,Captured=now}};
            room.SetAnchor(Place.Tunek,anchor);room.SetAnchor(Place.Suluk,anchor+new Vector(100,0));
            body=new Rect(anchor.X-23,anchor.Y-60,46,65);room.Layout(body,anchor);
            bird.Station=bird.Target=Place.Tunek;bird.Mind.Intention=Intent.Meet;bird.ScreenBird=true;
            return bird;
        }
        static void BufferedRouteTiming(){
            int paths=0;
            foreach(double origin in new[]{125.0,3000000.0})foreach(double launchQueue in new[]{0.0,2.25})
            foreach(double contactQueue in new[]{0.0,1.35,8.5}){
                Rect body;var b=SharedTimingRoute(out body);var room=b.Room;
                b.Time=origin;b.Fraction=launchQueue;
                double before=room.ExpectedTravel(b,Place.Tunek);
                b.Duration=room.Begin(b,Place.Tunek,Act.Izliyor);b.Action=Act.Ucuyor;
                b.Time+=2;b.Elapsed=2;b.Fraction=contactQueue;
                if(!room.Travelling||!Near(room.LegProgress(b),Life.Unit(2.0/b.Duration)))
                    throw new Exception("Henüz yaşanmayan adım uçuşun gözlenen evresine katıldı");
                room.Recover(b);b.Fraction=0;b.Elapsed=b.Duration;room.Position(b,body);room.Arrive(b);
                foreach(double queue in new[]{0.0,.25,3.25}){
                    b.Fraction=queue;
                    double age=queue<1?queue:0;
                    if(!Near(room.ExpectedTravel(b,Place.Tunek)-before,2*Math.Exp(-age/90)))
                        throw new Exception("Yol deneyimine gelecekteki işlem süresi girdi · "+launchQueue+" / "+contactQueue+" / "+queue);
                }
                paths++;
            }
            Check(paths==12,"12 kalkış ve kesintide bekleyen yaşam adımları ne uçuş evresini ne de harcanan sürenin belleğini ilerletiyor");
            foreach(double origin in new[]{125.0,3000000.0}){
                FlightTiming clean=null;
                foreach(double queue in new[]{0.0,3.25})foreach(bool missedLanding in new[]{false,true}){
                    Rect body;var b=SharedTimingRoute(out body);var room=b.Room;
                    b.Time=origin;b.Fraction=queue;
                    b.Duration=room.Begin(b,Place.Tunek,Act.Izliyor);b.Action=Act.Ucuyor;
                    for(int frame=0;frame<b.Duration*25;frame++){
                        if(missedLanding&&frame>=(b.Duration-.6)*25)break;
                        double age=frame/25.0;b.Elapsed=(int)age;b.Time=origin+b.Elapsed;
                        b.Fraction=frame%25==0?queue:age-b.Elapsed;
                        room.Position(b,body);
                    }
                    b.Time=origin+b.Duration;b.Elapsed=b.Duration;b.Fraction=queue;room.Arrive(b);
                    var timing=b.Mind.Travel.Timing;
                    if(missedLanding){
                        if(timing.Evidence.Sum()!=0)throw new Exception("Görülmemiş konma süre belleğine girdi");
                    }else if(clean==null){
                        if(timing.Evidence.Sum()<=0)throw new Exception("Gözlenen konma süre belleğine ulaşmadı");
                        clean=timing;
                    }else for(int band=0;band<clean.Evidence.Length;band++)
                        if(!Near(timing.Evidence[band],clean.Evidence[band])||!Near(timing.Seconds[band],clean.Seconds[band]))
                            throw new Exception("Gözlenen aynı uçuş, bekleyen adım sayısıyla farklı öğrenildi");
                }
            }
            Check(true,"Sekiz konmada yalnızca görülen yol süre belleği oluşturuyor, bekleyen adımlar süreyi değiştirmiyor");
        }
        static void FlightTimingChecks(string dir){
            DistanceTimingChecks(Path.Combine(dir,"mesafe-sure"));
            BufferedRouteTiming();
            ObliqueArrivalTime();
            CrossingBetweenFlightFrames();
            WingPhaseSamplingChecks();
            StrokeProfileChecks(Path.Combine(dir,"kanat-profili"));
            var origin=new Point(-740,210);var destination=new Point(-1140,210);
            var b=Fresh();var memory=b.Mind.Travel.Timing;
            foreach(int hz in new[]{10,25}){
                var test=new FlightTiming();double prior=test.Estimate(4,4);
                for(int trial=0;trial<8;trial++){
                    var trace=new FlightTimingTrace(origin,destination,100,0);
                    for(int i=1;i<=2*hz;i++)
                        trace.Observe(origin+(destination-origin)*(i/(2.0*hz)),destination,i/(double)hz);
                    trace.Finish(test,2,1);trace.Finish(test,2,1);
                }
                double learned=test.Estimate(4,4);
                Check(Near(test.Seconds[2],1.90)&&Near(test.Evidence[2],8)&&Near(learned,(4+8*1.9)/9)
                    &&learned<prior&&test.Estimate(.5,4)==4,"Görülen yer değiştirmeden bir uçuşa bir süre örneği · "+hz+" kare/sn");
                memory=test;
            }
            foreach(int failure in new[]{0,1,2}){
                var trace=new FlightTimingTrace(origin,destination,100,0);var clean=new FlightTiming();
                for(int i=1;i<=50;i++){
                    if(failure==0&&i>=5&&i<=23)continue;
                    var position=origin+(destination-origin)*(i/(failure==1?100.0:50.0));
                    trace.Observe(position,failure==2&&i==22?destination+new Vector(8,0):destination,i/25.0);
                }
                trace.Finish(clean,2,1);
                Check(clean.Estimate(4,3)==3,"Kesik gözlem, yarım uçuş veya kayan hedef süre belleği oluşturmuyor · "+failure);
            }
            Rect body;var bird=SharedTimingRoute(out body);var room=bird.Room;var now=room.SeenAt;
            double initial=room.ExpectedTravel(bird,Place.Tunek);
            Check(initial>0,"Aynı istasyon adını taşıyan farklı iki dal arasındaki uçuşun başlangıçta da bir zaman maliyeti var");
            var landing=room.Candidate(now).Value;
            bird.Duration=room.Begin(bird,Place.Tunek,Act.Izliyor);bird.Action=Act.Ucuyor;
            for(int i=0;i<bird.Duration*25;i++){
                double age=i/25.0;bird.Elapsed=(int)age;bird.Time=bird.Elapsed;bird.Fraction=age-bird.Elapsed;
                room.Position(bird,body);
            }
            bird.Time=bird.Duration;bird.Fraction=0;room.Arrive(bird);
            double span=(landing-origin).Length/100;
            Check(room.Abroad&&bird.Mind.Travel.Timing.Evidence.Sum()>0&&Math.Abs(bird.Mind.Travel.Timing.Estimate(span,initial)-initial)>.001,
                "Seçilmiş ortak dal uçuşunda gerçekleşen süre sonraki yol tahminine aktarılıyor");
            var peer=room.Peer;room.Reset();room.Peer=peer;room.Layout(body,origin);
            Check(Near(room.ExpectedTravel(bird,Place.Tunek),bird.Mind.Travel.ExpectedSeconds(Place.Tunek,Place.Tunek)),"Güncel görsel destek olmadan eski yol tahmini uygulanmıyor");
            room.Seen=peer.Body;room.SeenAt=DateTime.UtcNow;
            room.Sights=new[]{new PerchSight{Surface=peer,Start=0,End=1,Captured=room.SeenAt}};
            room.SetAnchor(Place.Tunek,origin);
            Check(Near(room.ExpectedTravel(bird,Place.Tunek),bird.Mind.Travel.ExpectedSeconds(Place.Tunek,Place.Tunek)),
                "Tek yer ölçümü önceki sahnenin beden ölçeğini geri getirmiyor");
            room.SetAnchor(Place.Suluk,origin+new Vector(100,0));room.Layout(body,origin);
            Check(Near(room.ExpectedTravel(bird,Place.Tunek),bird.Mind.Travel.Timing.Estimate(span,initial)),
                "Aynı uzaklık görünür olduğunda karar devresi öğrenilmiş süreyi kullanıyor");
            b.Mind.Travel.Timing=memory;var store=new Store(Path.Combine(dir,"ucus-suresi"));store.Save(b);
            var restored=Store.Read(store.FileName);
            Check(Near(restored.Mind.Travel.Timing.Estimate(4,4),memory.Estimate(4,4)),"Uçuş beklentisi yeniden açılışta korunuyor");
        }
    }
}
