using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird RoomSubject(int direction,out AviaryScene scene,out NeighbourHabitat branch){
            var bird=Fresh();var room=bird.Room;bird.Station=bird.Target=Place.Tunek;
            bird.Time=1000;bird.Fraction=0;bird.Mind.Intention=Intent.Look;
            scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(bird);
            foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,scene.Support(p));
            var feet=scene.GroundBelowFeet();scene.MeasureFlightLayout(room,scene.BirdBounds(),feet,scene.ContactParts(),1);
            room.Position(bird,scene.BirdBounds());
            var centre=feet+new Vector(direction*600,0);
            branch=new NeighbourHabitat{Session="landing",Scale=1,Body=Rect.Empty,
                Left=centre-new Vector(60,0),Right=centre+new Vector(60,0)};
            room.Nest=branch;
            room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
            room.ChooseOutside(bird,0);bird.Duration=room.Begin(bird,bird.Station,Act.Bakiniyor);bird.Action=Act.Ucuyor;
            return bird;
        }
        static Point FlightFrame(Bird bird,AviaryScene scene){
            scene.Pose(bird);var feet=scene.GroundBelowFeet();var bounds=scene.BirdBounds();
            scene.MeasureFlightLayout(bird.Room,bounds,feet,scene.ContactParts(),1);
            return feet+bird.Room.Position(bird,bounds);
        }
        static void InterruptedWingbeat(int direction,double at,int hz){
            AviaryScene scene;NeighbourHabitat branch;var b=RoomSubject(direction,out scene,out branch);
            for(int i=1;i<=Math.Floor(at*hz);i++){Life.Advance(b,1.0/hz);FlightFrame(b,scene);}
            Life.Advance(b,at-Math.Floor(at*hz)/hz);
            var before=FlightFrame(b,scene);var motor=new BirdMotion();motor.Sample(b,b.Time+b.Fraction,direction<0);
            double spread=motor.Spread,beat=motor.HandBeat,lift=motor.Height-PerchSurface.Surface(motor.X,0).Y,air=motor.Feet[0].Air;
            double turns=b.Room.StrokeTurns(b,b.Room.LegProgress(b));
            int seed=b.Seed;var intent=b.Mind.Intention;
            b.Room.Nest=null;b.Room.CheckSupport(b);
            var after=FlightFrame(b,scene);motor.Sample(b,b.Time+b.Fraction,b.Room.GoingLeft(b));
            double jump=(after-before).Length,stroke=Math.Abs(motor.HandBeat-beat),altitude=Math.Abs(motor.Height-PerchSurface.Surface(motor.X,0).Y-lift);
            Console.WriteLine("    Yön {0}, t={1:F2}, {2} Hz · aynı anda {3:F2} px, el teleği {4:F2} derece, yükseklik farkı {5:F4}",direction,at,hz,jump,stroke,altitude);
            Check(jump<.02&&Near(turns,b.Room.StrokeTurns(b,b.Room.LegProgress(b)))&&stroke<1&&altitude<.001&&Math.Abs(motor.Spread-spread)<.001&&Math.Abs(motor.Feet[0].Air-air)<.001,
                "Havadaki dal geri çekildiğinde aynı anda gövde konumu, kanat vuruşu, ayak ve uçuş yüksekliği sürekli");
            Check(b.Seed==seed&&b.Mind.Intention==intent,"Desteğin kaybolması tek başına yeni bir sosyal tercih üretmiyor");
            int limit=(b.Duration+2)*hz,frames=0;
            double seconds=Math.Floor(b.Duration-b.Fraction);
            while(frames<limit&&b.Room.Travelling){Life.Advance(b,1.0/hz);FlightFrame(b,scene);Life.AfterRoomFrame(b);frames++;}
            Check(!b.Room.Travelling&&!b.Room.Abroad&&Math.Abs(frames/(double)hz-seconds)<=1.01/hz,
                "Geri dönüş açık tünekte, sonraki tam saniyeyi beklemeden bir kare hassasiyetle tamamlanıyor");
        }
        static void MovingGrip(int direction,bool obstructed){
            AviaryScene scene;NeighbourHabitat branch;var b=RoomSubject(direction,out scene,out branch);
            for(int i=0;i<=(b.Duration+1)*25&&!b.Room.Touchdown;i++){Life.Advance(b,.04);FlightFrame(b,scene);}
            if(!b.Room.Touchdown)throw new Exception("Test inişi tamamlanamadı");
            var before=FlightFrame(b,scene);var shift=new Vector(3*direction,1);
            branch.Left+=shift;branch.Right+=shift;
            if(obstructed)b.Room.Peer=new NeighbourHabitat{Session="solid",Body=new Rect(before-new Vector(210,210),new Size(420,420))};
            int previous=b.Elapsed;b.Room.CheckSupport(b);var after=FlightFrame(b,scene);
            if(obstructed){Check(!b.Room.Touchdown&&b.Elapsed==0,"Kavrama noktasını gerçekten kapatan cisim yeni desteğe taşınmıyor");return;}
            Console.WriteLine("    Kavranmış dal · {0:F2} px yer değiştirme, saat {1} → {2}",(after-before).Length,previous,b.Elapsed);
            Check(b.Elapsed==previous&&b.Room.Touchdown&&(after-before-shift).Length<.02,
                "Kavranmış dal az kayınca ayaklar dalla birlikte gidiyor ve uçuş saati yeniden başlamıyor");
            for(int i=0;i<50&&b.Room.Travelling;i++){Life.Advance(b,.04);FlightFrame(b,scene);Life.AfterRoomFrame(b);}
            Check(b.Room.Abroad&&!b.Room.Travelling,"Hareket eden açık dala iniş tek girişimde bitiyor");
        }
        static void AlternatingRoutes(){
            var memory=new RouteEffort();var from=new Point(50,100);var to=new Point(600,150);
            var far=to+new Vector(460,0);const double scale=75;
            memory.Record("dal",from,to,scale,10,4,false);
            double before=memory.Estimate("dal",from,to,scale,20);
            memory.Record("yuva",from,to,scale,20,2,false);
            memory.Record("dal",from,far,scale,21,6,false);
            double retained=memory.Estimate("dal",from,to,scale,22);
            double unrelated=memory.Estimate("yuva",from,to,scale,22);
            for(int i=0;i<60;i++)memory.Estimate("dal",from,to,scale,22);
            memory.Record("dal",from,to,scale,12,16,false);
            Check(Near(retained,before*Math.Exp(-2.0/90))&&Near(retained,memory.Estimate("dal",from,to,scale,22)),
                "Başka iki rota, sık gözlem ve geçmişten gelen sonuç ilk yolun harcanan süre bilgisini silmiyor");
            memory.Record("dal",from,to,scale,22,0,true);
            Check(Near(memory.Estimate("dal",from,to,scale,22),.45*retained)&&Near(memory.Estimate("yuva",from,to,scale,22),unrelated)
                &&Near(memory.Estimate("dal",from,far,scale,22),6*Math.Exp(-1.0/90)),
                "Gerçek kavrama aynı yolun beklenen zorluğunu düşürüyor ve uzaktaki iki yolun bilgisi korunuyor");
        }
        static void RecoveryFootprint(bool fixture){
            var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
            var home=new Point(140,90);var other=new Point(260,90);var feet=home;
            var folded=new Rect(125,40,30,55);room.Layout(folded,feet);
            room.SetAnchor(Place.Tunek,home);room.SetAnchor(Place.Suluk,other);room.Position(b,folded);
            var branch=new NeighbourHabitat{Session="wood",Left=new Point(300,90),Right=new Point(400,90),Body=Rect.Empty,Scale=1};
            room.Nest=branch;room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
            room.ChooseOutside(b,0);b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
            b.Elapsed=0;b.Fraction=.35;
            var lifted=folded;lifted.Offset(0,-48);room.Layout(lifted,feet);room.Position(b,lifted);
            room.Peer=new NeighbourHabitat{Session="elsewhere",Body=new Rect(560,70,30,30),
                Fixtures=fixture?new[]{new Rect(125,75,35,15)}:new Rect[0]};
            room.Nest=null;room.CheckSupport(b);
            Check(b.Target==(fixture?Place.Suluk:Place.Tunek),
                "Dönüş tüneği seçilirken iniş yüksekliğindeki gerçek kap hesaba katılıyor · kap "+fixture);
        }
        static void ResistedFlight(int hz,bool sustained){
            var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;b.Time=1000;
            var home=new Point(150,160);var body=new Rect(138,130,24,32);
            room.SetAnchor(Place.Tunek,home);room.SetAnchor(Place.Suluk,home+new Vector(40,0));
            room.Layout(body,home);room.Position(b,body);
            var branch=new NeighbourHabitat{Session="wood",Left=new Point(900,160),Right=new Point(960,160),Scale=1,Body=Rect.Empty};
            var overhead=new NeighbourHabitat{Session="obstacle",Body=new Rect(410,40,36,32)};
            room.Nest=branch;room.Peer=overhead;room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
            room.ChooseOutside(b,0);b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
            double first=-1,release=-1;var highWing=new Rect(138,54,24,108);
            int duration=b.Duration;bool overlap=false;
            for(int i=1;i<=duration*hz+1;i++){
                double t=i/(double)hz;Life.Advance(b,1.0/hz);var shape=highWing;
                if(first>=0&&!sustained&&t-first>.15)shape=body;
                room.Layout(shape,home);var offset=room.Position(b,shape);
                overlap|=Shift(shape,offset).IntersectsWith(overhead.Body);
                if(room.Blocked&&first<0)first=t;
                bool stopped=room.Stalled;Life.AfterRoomFrame(b);
                if(stopped){release=t;break;}if(!room.Travelling)break;
            }
            Console.WriteLine("    Direnç {0} Hz, sürekli {1} · ilk temas {2:F2}, yol kesilmesi {3:F2}, yol süresi {4}s",hz,sustained,first,release,duration);
            Check(first>0&&!overlap&&(sustained?release>first&&release-first<=.70&&release<duration&&b.Elapsed==0
                :release<0&&room.Abroad&&!room.Travelling),"Fiziksel sıkışma ve geçici kanat teması farklı motor sonuçları veriyor · "+hz+" Hz / "+sustained);
        }
        static void ContactIntervalTiming(){
            var actual=new Point(150,100);var requested=new Point(240,110);int trials=0;
            foreach(double origin in new[]{.12345,100.13,8191.9,3000000.13})
            foreach(int steps in new[]{1,2,4,10})foreach(double offset in new[]{-.000001,0,.000001}){
                var contact=new FlightContact();
                for(int i=0;i<=steps;i++)contact.Observe(origin+(.4+offset)*i/steps,actual,requested,true,100);
                if(contact.Stalled!=(offset>=0&&(steps>1||offset==0)))
                    throw new Exception("Temas süresi başlangıç saatine göre değişti · "+origin+" / "+steps+" / "+offset);
                trials++;
            }
            Check(trials==48,"48 ölçüm dizisinde süre ve kesinti eşiği bir mikrosaniye arayla ayrılıyor");
            foreach(double origin in new[]{19.1,3000000.1})for(int fault=0;fault<7;fault++){
                var contact=new FlightContact();contact.Observe(origin,actual,requested,true,100);
                contact.Observe(origin+.20,actual,requested,true,100);
                contact.Observe(fault==0?double.NaN:fault==1?double.PositiveInfinity:origin+.30,
                    fault==2?new Point(double.NaN,100):fault==3?new Point(150,double.PositiveInfinity):actual,
                    fault==4?new Point(240,double.NaN):requested,true,
                    fault==5?double.NaN:fault==6?double.PositiveInfinity:100);
                contact.Observe(origin+.40,actual,requested,true,100);
                if(contact.Stalled)throw new Exception("Ölçülemeyen konum veya kuvvet temas süresini tamamladı");
                contact.Observe(origin+.6,actual,requested,true,100);
                contact.Observe(origin+.8,actual,requested,true,100);
                if(!contact.Stalled)throw new Exception("Yeni ölçülen temas kopukluktan sonra toparlanamadı");
            }
        }
        static void MeasuredResistanceChecks(){
            // The decaying displacement belongs only to a currently
            // resisted axis, and only if the new load has the same sign.
            var recoil=new Vector(-17,11);
            Check(RoomTravel.ContactLoad(new Vector(2,0),recoil)==new Vector(19,0)&&
                RoomTravel.ContactLoad(new Vector(0,-3),recoil)==new Vector(0,-14)&&
                RoomTravel.ContactLoad(new Vector(-1,4),recoil)==new Vector(-1,4)&&
                RoomTravel.ContactLoad(new Vector(),recoil)==new Vector(),
                "Önceki temasın kalan yükü boşalan eksene, ters yöne veya serbest kareye taşınmıyor");
            int edges=0;
            foreach(double origin in new[]{-3108.4,-12,0,2541.25})
            foreach(double width in new[]{.7,24,106.34})foreach(int side in new[]{-1,1})
            foreach(double shift in new[]{-248.5,-247.5,-.51,-.5,-.49,0,.49,.5,.51,247.5,248,248.5}){
                double edge=side<0?origin+shift+width:origin+shift;
                double low=side<0?edge:edge-20,high=side<0?edge+20:edge;
                var stop=RoomTravel.StopPixel(origin,width,low,high,side,true);
                var pixel=RoomTravel.StopPixel(origin,width,low,high,side,false);
                Func<double,double> gap=x=>side<0?edge-(origin+x+width):origin+x-edge;
                if(Math.Round(stop)!=pixel||gap(stop)<0||gap(pixel)<0||gap(pixel-side)>=0||
                    gap(stop)>.500001||(shift==Math.Round(shift)&&stop!=shift))
                    throw new Exception("Kesirli temas sınırı tam pikselde kaydı");
                edges++;
            }
            Check(edges==288,"288 kenarda gerçek ve yuvarlanmış konum yüzeyi aşmıyor, tam temas bir piksel geri itilmiyor");

            // One projected contour and one unchanging motor path. Sample
            // only the load signal, without advancing the action controller.
            int held=0,brief=0;
            double latest=0;
            foreach(int side in new[]{-1,1})foreach(double part in new[]{0,.29,.50,.87})
            foreach(int hz in new[]{25,60,144,240,360})foreach(bool sustained in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Time=1000;
                var home=new Point(-1150,160);
                var folded=new Rect(home.X-12,130,24,32);
                var raised=new Rect(home.X-12,54,24,108);
                room.SetAnchor(Place.Tunek,home);room.SetAnchor(Place.Suluk,home+new Vector(40,0));
                room.Layout(folded,home);room.Position(b,folded);
                var branch=new NeighbourHabitat{Session="wood",Left=home+new Vector(side*780-30,0),
                    Right=home+new Vector(side*780+30,0),Scale=1,Body=Rect.Empty};
                room.Nest=branch;
                room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(!room.ChooseOutside(b,0))throw new Exception("Uçuş ölçümü için dal bulunamadı");
                b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
                var outline=MovingContour(new Point(home.X+side*(305+part),56));
                room.Peer=new NeighbourHabitat{Session="outline",Body=outline.Bounds,Outline=outline};
                double first=-1,signal=-1;
                var prior=new Vector();
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                for(int i=1;i<=hz*b.Duration;i++){
                    double t=i/(double)hz;
                    b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=1000+b.Elapsed;
                    var shape=first>=0&&!sustained&&t-first>.15?folded:raised;
                    room.Layout(shape,home);
                    var offset=room.Position(b,shape);
                    var pixel=new Vector(Math.Round(offset.X),Math.Round(offset.Y));
                    foreach(var solid in outline.Strips)
                        if(NeighbourHabitat.Penetrates(Shift(shape,offset),solid)||NeighbourHabitat.Penetrates(Shift(shape,pixel),solid))
                            throw new Exception("Kanat izdüşümü ölçülen yüzeyin içine girdi");
                    if(room.Blocked){
                        if(first<0)first=t;
                        bool resisted=room.Stalled;
                        if((room.Position(b,shape)-offset).Length>.00001||!room.Blocked||resisted!=room.Stalled)
                            throw new Exception("Yeniden çizim temasın yükünü veya süresini değiştirdi");
                    }
                    if(side*(prior.X-offset.X)>1e-6)throw new Exception("Sabit temas yüzeyinde geri sıçrama");
                    prior=offset;
                    if(room.Stalled){signal=t;break;}
                    if(first>=0&&t-first>.65)break;
                }
                if(first<0||seed!=b.Seed||goal!=room.FlightGoal(b)||intent!=b.Mind.Intention)
                    throw new Exception("Temas ölçülemedi veya niyet değişti");
                if(sustained){
                    double duration=signal-first;
                    // 6% of 32 px at the speed here takes under 25 ms.
                    if(duration<.4-1e-7||duration>.425+1.0/hz)throw new Exception("Direnç süresi kare hızına bağlı");
                    latest=Math.Max(latest,duration);held++;
                }else if(signal<0)brief++;
            }
            Console.WriteLine("    Ölçülen siluette en geç direnç sinyali {0:F4} sn",latest);
            Check(held==40&&brief==40,"25–360 Hz arasında 40 sürekli yük ve 40 geçici temas ayrılıyor, tek karede geri sıçrama yok");
        }
        static void ContactSampling(){
            MeasuredResistanceChecks();
            ContactAfterResize();
            ContactIntervalTiming();
            ContactBoundaries();
            ContactLoadDirection();
            var contact=new FlightContact();var feet=new Point(150,100);var desired=feet+new Vector(80,0);
            for(int i=0;i<200;i++)contact.Observe(10,feet,desired,true,60);
            contact.Observe(9,feet,desired,true,60);contact.Observe(10.27,feet,desired,true,60);
            contact.Observe(11,feet,desired,true,60);
            Check(!contact.Stalled,"Tek karenin tekrarları, ters zaman ve kesik gözlemler sıkışma kanıtı biriktirmiyor");
            for(int i=1;i<=25;i++)contact.Observe(11+i*.04,feet+new Vector(0,i*3),desired,true,60);
            Check(!contact.Stalled,"Kanat bir yüzeye değerken gövde ilerliyorsa yolun kesildiği sonucuna varılmıyor");
        }
        static void ContactAfterResize(){
            int cases=0;
            foreach(int side in new[]{-1,1})foreach(double scale in new[]{.5,.93,1.0,1.17,2.0})
            foreach(double depth in new[]{.04,.06,.09}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;b.Time=100;
                var feet=new Point(-230,155);var body=new Rect(feet.X-30,feet.Y-100,60,100);
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(90,0));
                room.Layout(body,feet);room.Position(b,body);
                var target=feet+new Vector(600*side,0);
                room.Nest=new NeighbourHabitat{Session="twig",Scale=1,Body=Rect.Empty,
                    Left=target-new Vector(60,0),Right=target+new Vector(60,0)};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                room.ChooseOutside(b,0);b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                b.Elapsed=1;b.Time++;
                room.SetAnchor(Place.Suluk,feet+new Vector(90*scale,0));
                var shape=new Rect(feet.X-30*scale,feet.Y-100*scale,60*scale,100*scale);
                room.Layout(shape,feet);var free=room.Position(b,shape);var placed=Shift(shape,free);
                double penetration=depth*shape.Height-1;
                double wallX=side>0?placed.Right-penetration:placed.Left+penetration-30;
                room.Peer=new NeighbourHabitat{Session="wall",Body=new Rect(wallX,placed.Top-10,30,placed.Height+20)};
                for(int i=1;i<=6;i++){
                    b.Time=101+.1*i;var held=room.Position(b,shape);
                    if(!room.Blocked||Math.Abs((held-free).Length-depth*shape.Height)>.0001)
                        throw new Exception("Test yükü gövdenin ölçülen oranında oluşmadı");
                }
                if(room.Stalled!=(depth>=.06))throw new Exception("İzdüşüm ölçeği değişince aynı bedensel direnç başka türlü algılandı");
                cases++;
            }
            Check(cases==30,"Kalkıştan sonra beş ölçekte ve iki yönde yük eşiğinin altı, eşik ve üstü tutarlı ölçülüyor");
            foreach(double scale in new[]{.5,2.0})foreach(double origin in new[]{20.0,3000000.25}){
                var contact=new FlightContact();var point=new Point(-1150,210);
                for(int i=0;i<4;i++)contact.Observe(origin+.1*i,point,point+new Vector(30,0),true,100);
                for(int i=4;i<=8;i++){
                    contact.Observe(origin+.1*i,point,point+new Vector(30*scale,0),true,100*scale);
                    if(contact.Stalled!=(i==8))throw new Exception("Farklı izdüşümlerden kesintisiz temas süresi toplandı");
                }
            }
            Check(true,"Basınç altında görüntü ölçeği değiştiğinde temas süresi yeni ölçümle başlıyor");
        }
        static void ContactBoundaries(){
            int trials=0;
            foreach(double origin in new[]{.12345,3000000.13})
            foreach(var at in new[]{new Point(),new Point(-2140.1,150.21),new Point(4300.12,-890.1)})
            foreach(double height in new[]{31.6,118.0,243.0})
            for(int k=0;k<12;k++){
                double angle=k*Math.PI/6;
                var forward=new Vector(Math.Cos(angle),Math.Sin(angle));
                var side=new Vector(-forward.Y,forward.X);
                foreach(double delta in new[]{-1e-7,0,1e-7})
                foreach(string edge in new[]{"load","travel","corner"}){
                    var contact=new FlightContact();
                    for(int i=0;i<=4;i++){
                        Point actual=at;
                        Vector load=forward*(.18*height);
                        if(edge=="load")load=forward*(.06*height+delta);
                        if(edge=="travel")actual+=side*((.12*height+delta)*(i/4.0));
                        if(edge=="corner"&&i==4)load=side*(.20*height)+forward*delta;
                        for(int copy=0;copy<2;copy++)contact.Observe(origin+.1*i,actual,actual+load,true,height);
                    }
                    bool expected=edge=="load"?delta>=0:edge=="travel"?delta<=0:delta>0;
                    if(contact.Stalled!=expected)throw new Exception("Temas sınırı yönle değişti · "+edge+" / "+delta);
                    trials++;
                }
            }
            Check(trials==1944,"1.944 izdüşümde yük, kayma ve köşe sınırları dönüş, ölçek ve ekran konumundan bağımsız ölçülüyor");
        }
        static void ContactLoadDirection(){
            int cases=0;
            foreach(var axis in new[]{new Vector(1,0),new Vector(0,1),new Vector(-1,0),new Vector(0,-1)})
            foreach(bool reversed in new[]{false,true})foreach(string load in new[]{"steady","turn","opposite","corner","split","old extreme"})
            foreach(double scale in new[]{.7,1.8}){
                var contact=new FlightContact();var actual=new Point(-1150,210);
                var side=new Vector(-axis.Y,axis.X)*(reversed?-1:1);
                var first=axis;
                var middle=load=="split"||load=="old extreme"?axis-2*side:axis-.25*side;
                var end=load=="opposite"?-axis:load=="corner"?side:load=="split"||load=="old extreme"?axis+2*side:
                    load=="turn"?axis+.8*side:middle;
                foreach(int i in new[]{0,1,2,3,4}){
                    var direction=i==0?first:i==4?end:load=="old extreme"&&i>=2?first:middle;
                    contact.Observe(30+i*.1,actual,actual+25*scale*direction,true,100*scale);
                }
                bool compatible=load=="steady"||load=="turn";
                if(contact.Stalled!=compatible)throw new Exception("Farklı yöndeki gövde dirençleri aynı kesintisiz temas sayıldı · "+load);
                for(int i=5;i<=8;i++)contact.Observe(30+i*.1,actual,actual+25*scale*end,true,100*scale);
                if(!contact.Stalled)throw new Exception("Yeni yöndeki sürekli direnç ölçülemedi");
                cases++;
            }
            Check(cases==96,"96 temas dizisinde gövdenin aynı tarafa yüklenmesi süreyi dolduruyor, köşe veya ters yön yeni ölçüm başlatıyor");
        }
        static void ResidentContactChecks(){
            int cases=0;
            foreach(int direction in new[]{-1,1})foreach(Act gait in new[]{Act.Yuruyor,Act.Ucuyor})
            foreach(int hz in new[]{17,30,60}){
                var b=Fresh();var room=b.Room;b.Time=1000;b.Station=b.Target=Place.Tunek;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
                double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
                var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
                Func<Point,Point> project=p=>origin+(Vector)p*scale;
                Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
                var profile=scene.BranchProfile().Select(project).ToArray();
                room.SetRail(profile,new[]{new Rect(1335,962,61,32),new Rect(1777,962,61,32)});
                var obstacle=new Rect(direction>0?1699:1346,862,122,110);
                room.Peer=new NeighbourHabitat{Session="second",Scale=1,Body=obstacle,
                    Left=new Point(807,942),Right=new Point(1217,942)};
                Func<Point> frame=()=>{
                    scene.Pose(b);var body=box(scene.BirdBounds());var feet=project(scene.GroundBelowFeet());
                    var parts=scene.ContactParts().Select(box).ToArray();
                    scene.MeasureFlightLayout(room,body,feet,parts,scale);
                    var shift=room.Position(b,body);
                    if(parts.Any(p=>NeighbourHabitat.Penetrates(Shift(p,shift),obstacle)))
                        throw new Exception("Yük aktarırken diğer gövdeye girildi");
                    return feet+shift;
                };
                var start=frame();b.Mind.Intention=Intent.Meet;
                b.Target=direction>0?Place.Suluk:Place.Yemlik;b.Mind.Travel.GoalGrip=Life.X(b.Target);
                double span=Math.Abs(Life.X(b.Target)-Life.X(b.Station));
                b.Action=gait;b.Elapsed=0;b.Duration=gait==Act.Ucuyor?FlightMotor.ResidentSeconds(span):TravelLearning.Duration(gait,span);
                if(gait==Act.Ucuyor)b.Mind.Travel.Motor.Launch(b);
                int count=b.Duration*hz;var final=start;
                for(int n=0;n<count;n++){
                    if(n>0)Life.Advance(b,1.0/hz);
                    final=frame();
                }
                if(!room.Blocked||direction*(final.X-start.X)<10)throw new Exception("Yan temas ölçülemedi");
                Life.Advance(b,1.0/hz+.00001);
                if(room.Travelling||room.Abroad||!b.Mind.Travel.RestGrip.HasValue||
                    b.Mind.Travel.Motor.Landings!=0||b.Station!=Place.Tunek)
                    throw new Exception("Daldaki temas ikinci uçuşa veya yanlış varışa dönüştü · "+direction+" / "+gait+" / "+hz);
                double x=AviaryGeometry.WorldX(b.Mind.Travel.RestGrip.Value);
                double actual=profile[0].X+(.5+.5*x/PerchSurface.HalfLength)*(profile[profile.Length-1].X-profile[0].X);
                if(Math.Abs(actual-final.X)>.1||(frame()-final).Length>12)
                    throw new Exception("Kavranan dal noktası temas sonrası kaydı");
                cases++;
            }
            Check(cases==12,"İki yönde ve üç kare hızında dalda sağlam kalan adım ve inişler zorunlu kurtarma uçuşuna dönüşmüyor");
        }
        // A resident step between a foreground bowl and a visiting body.
        // The tail crosses the bowl in screen pixels while passing behind it.
        static void LoadedDishChecks(){
            int paths=0,overlaps=0;
            double worst=0,jump=0;
            foreach(int side in new[]{1,-1})foreach(int hz in new[]{17,30,60})foreach(bool update in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Time=1000;b.Station=b.Target=side==1?Place.Yemlik:Place.Suluk;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
                double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
                var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
                Func<Point,Point> project=p=>origin+(Vector)p*scale;
                Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
                var profile=scene.BranchProfile().Select(project).ToArray();
                var dishes=new[]{new Rect(1335,962,61,32),new Rect(1777,962,61,32)};
                room.SetRail(profile,dishes,true);
                room.Peer=new NeighbourHabitat{Session="visitor",Scale=1,Left=new Point(807,942),Right=new Point(1217,942)};
                Point? last=null;
                for(int n=-1;n<5*hz;n++){
                    if(n==0){b.Target=Place.Tunek;b.Mind.Travel.GoalGrip=Life.X(b.Target);b.Action=Act.Yuruyor;b.Elapsed=0;b.Duration=5;}
                    if(n>0)Life.Advance(b,1.0/hz);
                    int inset=update&&n>3*hz&&n<4*hz?20:0;
                    room.Peer.Body=new Rect(side==1?1548+inset:1505-inset,863,124,108);
                    scene.Pose(b);var body=box(scene.BirdBounds());var feet=project(scene.GroundBelowFeet());
                    var parts=scene.ContactParts().Select(box).ToArray();
                    scene.MeasureFlightLayout(room,body,feet,parts,scale);
                    var shift=room.Position(b,body);
                    var final=feet+shift;
                    if(last.HasValue)jump=Math.Max(jump,(final-last.Value).Length);
                    last=final;
                    worst=Math.Max(worst,Math.Abs(final.Y-RoomTravel.OnRail(profile,final.X).Y));
                    var tail=Shift(parts[BodyProjection.Tail],shift);
                    if(room.Blocked&&dishes.Any(d=>NeighbourHabitat.Penetrates(tail,d)))overlaps++;
                    if(parts.Any(p=>!p.IsEmpty&&NeighbourHabitat.Penetrates(Shift(p,shift),room.Peer.Body)))
                        throw new Exception("Daldaki gövde sınırı aşıldı");
                }
                if(!room.Blocked)throw new Exception("Dal teması sınanmadı");
                // Inspect the grip before the next free decision. A new
                // decision may itself initiate a legitimate overflight.
                b.Elapsed=b.Duration;b.Time=1000+b.Duration;b.Fraction=0;
                var seed=b.Seed;
                if(!room.RetainResidentGrip(b)||room.Travelling||room.Abroad||!b.Mind.Travel.RestGrip.HasValue||b.Seed!=seed)
                    throw new Exception("Sağlam tutuş kaybedildi");
                paths++;
            }
            Console.WriteLine("    Kap önünde {0} izdüşüm çakışması, dal hatası {1:F4} px, en büyük adım {2:F3} px",overlaps,worst,jump);
            Check(paths==12&&overlaps>0&&worst<.1&&jump<5,
                "İki yönde kap arkasındaki kuyruk ve değişen gövde sınırı, basan ayağı kaldırmıyor veya kurtarma uçuşu üretmiyor");
        }
        static void TrunkContactChecks(NeighbourHabitat peer){
            var head=peer.OccupiedBody.OrderByDescending(r=>r.Right).First();
            var origin=head.TopRight;
            var sites=new[]{(int)ContactSite.Body,(int)ContactSite.LeftWing,(int)ContactSite.RightWing,
                ContactSweep.BodyBands,ContactSweep.BodyBands+1,ContactSweep.BodyBands+2};
            int cases=0;
            foreach(double scale in new[]{.7,1.0,1.8})foreach(int site in sites)
            for(int mode=0;mode<7;mode++){
                var b=Fresh();var room=b.Room;
                var localFeet=new Point(24,38);
                Func<double,double,Rect> patch=(x,y)=>new Rect(localFeet.X+x,localFeet.Y+y,4,4);
                Func<bool,Vector> frame=second=>{
                    var surfaces=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                    for(int i=0;i<sites.Length;i++)
                        surfaces[sites[i]]=i%2==0?patch(-12,-12):patch(8,8);
                    // The upper-left and lower-right patches enclose a vacant
                    // corner. Only the probe ever crosses the solid surface.
                    surfaces[site]=mode==2&&!second?patch(-12,-7):
                        mode==1&&second?patch(-2,6):patch(5,6);
                    var box=Rect.Empty;
                    foreach(int part in sites)box.Union(surfaces[part]);
                    var whole=new Rect(origin+scale*(box.TopLeft-localFeet),origin+scale*(box.BottomRight-localFeet));
                    var regions=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    regions[0]=whole;room.Layout(whole,origin,regions);
                    if(mode==3&&second)surfaces[site]=Rect.Empty;
                    if(!(mode==4&&second||mode==5&&!second))
                        room.LayoutTrunk(surfaces,localFeet,mode==6&&second?scale*1.1:scale);
                    return room.Position(b,whole);
                };
                frame(false);room.Peer=peer;
                var offset=frame(true);
                if(mode==0?room.Blocked||offset.Length>1e-8:!room.Blocked||offset.Length<1e-8)
                    throw new Exception("Gövde bölgesi ve temas yolu ayrışmadı "+scale+" / "+site+" / "+mode);
                cases++;
            }
            Check(cases==126,"126 gövde ölçümünde boş köşe serbest, gerçek temas ve kareler arasındaki geçiş katı, eksik ölçüm korumalı");
        }
        static void MeasuredOverflightChecks(string dir){
            var original=MeasuredVisitor(dir,0,0);
            TrunkContactChecks(original);
            ResidentOverflightChecks(original);
            TailLineChecks();
            CornerSlideChecks();
            ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail);
            ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{34,68,120});
            ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{24,90,144});
            ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{25,40,50});
            // Same elapsed time per pair. A longer frame after a short
            // contact can expose a reversal hidden by the other order.
            foreach(double first in new[]{-.2,.2}){
                ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{24,40,60},first);
                ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{30,50,68},first);
            }
            MovingVisitorChecks(dir);
            ResidentOverflightChecks(MeasuredVisitor(dir,-18,42),LandingEdge.Wrist);
            ResidentOverflightChecks(MeasuredVisitor(dir,-8,68),LandingEdge.Wrist);
            WithdrawalChecks();
            TailSlideChecks();
        }
        static void WithdrawalChecks(){
            int cases=0;
            foreach(double scale in new[]{.72,1.0,1.6})foreach(int side in new[]{-1,1})
            foreach(double x in new[]{-1371.29,0,814.5}){
                Func<double,double,Rect> band=(dx,y)=>new Rect(x+(side>0?dx:-dx-6)*scale,
                    5+y*scale,6*scale,4*scale);
                var solid=new Rect(x+(side>0?-20:0)*scale,5,20*scale,24*scale);
                var raised=band(-2,-6);var folded=band(2,7);
                if(!RoomTravel.Overhang(raised,folded,solid)||RoomTravel.Overhang(band(.2,-6),folded,solid)||
                    RoomTravel.Overhang(raised,band(-2,7),solid)||RoomTravel.Overhang(raised,band(2,-8),solid)||
                    !RoomTravel.Overhang(band(-2,-9),band(2,-5),solid)||RoomTravel.Overhang(band(-2,-9),band(2,-7),solid)||
                    RoomTravel.Overhang(raised,Rect.Empty,solid)||RoomTravel.Overhang(band(-2,2),folded,solid))
                    throw new Exception("Bileğin geri çekilme payı açık aralığa veya gerçek temasa taştı");
                cases++;
            }
            Check(cases==18,"18 yerleşimde alçalan bileğin yana açılma payı dikey boşlukla daralıyor");
        }
        static void TailLineChecks(){
            int cases=0,blocked=0;
            foreach(double scale in new[]{.5,1.0,2.0})
            foreach(int side in new[]{-1,1})
            foreach(int column in new[]{-187,0,254})
            foreach(double slope in new[]{0,.25,1.5,4})
            foreach(double rem in new[]{-.375,0,.25}){
                const double edge=-736.25,top=125.5;
                var wall=new Rect(side>0?edge-33:edge,top,33,40);
                var prior=new Vector(rem,-rem);
                Func<double,double,Point> local=(x,y)=>new Point(edge+side*x*scale,top+y*scale);
                var a=new[]{local(-2,-2*slope)-prior,local(-3,-3*slope-1)-prior,local(1,slope-.5)-prior};
                var shift=new Vector(column,0);
                var b=new[]{local(1,2)-shift,local(4,1)-shift,local(3,-1)-shift};
                RoomTravel.TailLine line;
                if(!RoomTravel.TailLine.Fit(a,b,prior,wall,side,column,out line))
                    throw new Exception("Valid feather tangent rejected");
                foreach(double dx in new[]{0,.25,1.5,3}){
                    // The segment from vertex zero must cross the flank at
                    // the top, even between samples. A lower end would enter.
                    double y=line.Ceiling(dx);
                    var start=a[0]+prior;var end=b[0]+new Vector(column+side*dx,y);
                    double t=(edge-start.X)/(end.X-start.X);
                    if(!(t>0&&t<1)||Math.Abs(start.Y+(end.Y-start.Y)*t-top)>1e-8)
                        throw new Exception("Tail did not graze the projected corner");
                    cases++;
                }
                // Third vertex demands a steeper line than the first allows.
                a[2]=local(1,slope+.25)-prior;
                if(!RoomTravel.TailLine.Fit(a,b,prior,wall,side,column,out line))blocked++;
                a[2]=local(0,.01)-prior;
                if(!RoomTravel.TailLine.Fit(a,b,prior,wall,side,column,out line))blocked++;
            }
            Check(cases==864&&blocked==432,
                "864 köşe geçişinde telek doğru yüksekliği buluyor, ortak teğeti olmayan 432 duruş eleniyor");
        }

        static void TailSlideChecks(){
            int cases=0;
            foreach(double scale in new[]{.7,1.0,1.8})foreach(int side in new[]{-1,1})
            foreach(double shift in new[]{-120.4,0,360.5}){
                const double y=50;
                var solid=new Rect(shift-20*scale,y,40*scale,36*scale);
                Func<double,double,Rect> strip=(gap,top)=>new Rect(shift+
                    (side<0?-28+gap:20-gap)*scale,top,8*scale,4*scale);
                var from=strip(3,y-5*scale);var to=strip(2,y+2*scale);
                var fan=to;fan.Offset(-shift,0);
                double slip=RoomTravel.TailSlide(from,to,fan,solid,shift,6*scale);
                var edge=fan;edge.Offset(shift+slip,0);
                if(!(slip*side>0&&Math.Abs(slip)<=6*scale&&
                    !NeighbourHabitat.Penetrates(edge,solid))||
                    RoomTravel.TailSlide(from,to,fan,solid,shift,scale)!=0||
                    RoomTravel.TailSlide(strip(1,y-5*scale),to,fan,solid,shift,6*scale)!=0||
                    RoomTravel.TailSlide(strip(3,y),to,fan,solid,shift,6*scale)!=0||
                    RoomTravel.TailSlide(from,to,strip(12,y),solid,0,20*scale)!=0)
                    throw new Exception("Köşe kayması dışa hareketi, temas yönünü veya telek genişliğini aştı");
                cases++;
            }
            Check(cases==18,"18 köşe temasında yalnız dışa kayan teleğin basısı ölçülü yatay pay bırakıyor");
        }
        static NeighbourHabitat MeasuredVisitor(string dir,int dx,int dy){
            // Six solid regions from the shared geometry at the failed
            // crossing. The crown was hit by the descending wrist even
            // when the entire trunk passed clear.
            var file=System.IO.Path.Combine(dir,"overflight-visitor.json");
            var stamp=NeighbourHabitat.Milliseconds(DateTime.UtcNow);
            var packet=new{version=1,id="visitor",session="parts",utcMs=stamp,
                body=new{x=1534+dx,y=818+dy,width=183,height=185},perch=new{x0=807,x1=1217,y0=942,y1=942},
                bodyParts=new[]{
                    new{part="body",x=1548+dx,y=863+dy,width=124,height=108},
                    new{part="neck",x=1618+dx,y=845+dy,width=60,height=51},
                    new{part="head",x=1635+dx,y=836+dy,width=57,height=46},
                    new{part="tail",x=1554+dx,y=951+dy,width=59,height=52},
                    new{part="foot",x=1629+dx,y=923+dy,width=25,height=36},
                    new{part="foot",x=1607+dx,y=929+dy,width=30,height=46}}};
            System.IO.File.WriteAllText(file,new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(packet));
            var peer=NeighbourHabitat.Read(file,"local",DateTime.UtcNow);
            if(peer==null||peer.OccupiedBody.Count()!=6)throw new Exception("Gövde alanları eksik");
            return peer;
        }
        static void MovingVisitorChecks(string dir){
            // Same six rectangles, translated together in whole pixels
            // over 240 ms. Keep the final report through grip confirmation.
            foreach(int dx in new[]{-1,-3}){
                var views=Enumerable.Range(0,7).Select(i=>MeasuredVisitor(dir,
                    -18+(int)Math.Round(i*dx/6.0),-8)).ToArray();
                Console.WriteLine("    Visitor displacement {0} px",dx);
                ResidentOverflightChecks(views[0],LandingEdge.Tail,new[]{24,30,60},0,
                    at=>views[(int)Math.Round(6*Life.Unit((at-1.90)/.24))]);
            }
        }
        static void LaterSupportChecks(Bird b,Func<Point> frame,Point landed,int hz,
                                       AviaryScene scene,Func<Rect,Rect> box,Rect[] dishes){
            // Retain the old 8/17 s checkpoint and follow the same grip
            // through a second window of equal duration.
            const double span=8.0/17;
            var room=b.Room;
            var solids=room.Peer.OccupiedBody.Concat(dishes).ToArray();
            var action=b.Action;var seed=b.Seed;var target=b.Target;var intent=b.Mind.Intention;
            bool loaded=false;
            int i=9;
            for(int window=1;window<=2;window++){
                double until=window*span;
                while(b.Fraction<until){
                    b.Fraction=Math.Min(i/(double)hz,until);
                    if(i/(double)hz<=until)i++;
                    var foot=frame();
                    if((foot-landed).Length>1e-6||room.Travelling||room.Blocked||
                       room.RecentRailShift(b.ObservationTime).HasValue)
                        throw new Exception("Lost support after initial hold");
                    var tail=box(scene.ContactParts()[BodyProjection.Tail]);
                    var localFeet=box(new Rect(scene.GroundBelowFeet(),new Size(0,0))).TopLeft;
                    var shift=foot-localFeet;
                    var drawn=tail;
                    tail.Offset(shift);drawn.Offset(Math.Round(shift.X),Math.Round(shift.Y));
                    if(tail.IsEmpty||solids.Any(h=>NeighbourHabitat.Penetrates(tail,h)||
                                                  NeighbourHabitat.Penetrates(drawn,h)))
                        throw new Exception("A planted tail entered a solid");
                    if(scene.TailPanels==null||loaded)continue;
                    var panels=scene.TailPanels.ToArray();
                    if((frame()-landed).Length>1e-6||scene.TailPanels==null||
                       !panels.SequenceEqual(scene.TailPanels))
                        throw new Exception("A repeated frame changed a loaded tail");
                    loaded=true;
                }
            }
            Check(loaded&&b.Action==action&&b.Seed==seed&&b.Target==target&&b.Mind.Intention==intent,
                "İnişten sonra telekler yük alırken ayaklar 16/17 saniye aynı yerde · "+hz+" Hz");
            var grip=scene.Support(Place.Tunek);
            double reference=(grip-scene.Support(Place.Suluk)).Length;
            var feet=scene.GroundBelowFeet();
            var test=room.PlantedTail(b,feet,grip,reference);
            if(test==null||test(new[]{new Rect(-500,-500,1500,1500)},0))
                throw new Exception("A tail spanning the entire peer was accepted");
            var peer=room.Peer;
            room.Peer=null;
            if(room.PlantedTail(b,feet,grip,reference)!=null)throw new Exception("Missing peer loaded tail");
            room.Peer=peer;
            b.Time++;
            if(room.PlantedTail(b,feet,grip,reference)!=null)throw new Exception("Stale tail contact");
            b.Time--;
        }
        enum LandingEdge { None, Tail, Wrist }
        static void ResidentOverflightChecks(NeighbourHabitat measured=null,LandingEdge edge=LandingEdge.None,
                                             int[] rates=null,double alternating=0,Func<double,NeighbourHabitat> visitor=null){
            // Repeat a three-rate series at additional cadences without
            // changing the regression bounds or the original fixture.
            if(rates==null)rates=new[]{17,30,60};
            if(rates.Length!=3||rates.Distinct().Count()!=3||rates.Any(rate=>rate<=0))
                throw new ArgumentException("Expected three different positive rates");
            bool corner=edge==LandingEdge.Tail,wristEdge=edge==LandingEdge.Wrist;
            // Optional cadence probe. Keep total duration and each pair
            // of intervals fixed, changing which of the two comes first.
            if(alternating!=0&&(!corner||!SensoryTrace.Finite(alternating)||
                Math.Abs(alternating)>=1||rates.Any(rate=>rate%2!=0)))
                throw new ArgumentException("Expected paired intervals for the tail fixture");
            if(corner)Console.WriteLine("    First interval ×{0:F2} · {1} / {2} / {3} Hz",
                1+alternating,rates[0],rates[1],rates[2]);
            double fastestTip=0,fastestBody=0;
            int paths=0;
            double minAdvance=Double.PositiveInfinity,maxAdvance=0,peakRetraction=0;
            int held=0;
            var directions=measured==null?new[]{1,-1}:new[]{1};
            foreach(int side in directions)foreach(int hz in rates){
                if(visitor!=null)measured=visitor(0);
                var b=Fresh();var room=b.Room;b.Time=1000;b.Station=b.Target=side==1?Place.Yemlik:Place.Suluk;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
                double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
                var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
                Func<Point,Point> project=p=>origin+(Vector)p*scale;
                Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
                var profile=scene.BranchProfile().Select(project).ToArray();
                var dishes=new[]{new Rect(1335,962,61,32),new Rect(1777,962,61,32)};
                room.SetRail(profile,dishes,true);
                var obstacle=new Rect(side==1?1548:1500,863,124,108);
                room.Peer=measured??new NeighbourHabitat{Session="second",Scale=1,Body=obstacle,
                    Left=new Point(807,942),Right=new Point(1217,942)};
                bool blocked=false,independent=false,firstTouch=false,coarseOverlap=false;
                double peakSpeed=0,repaint=0;
                double peakTime=0;
                var peakMotion=new Vector();
                bool peakBlocked=false;
                Point previousTip=default(Point);
                int contacts=0;
                var vertical=new BendAudit();
                Func<Point> frame=()=>{
                    scene.Pose(b);var body=box(scene.BirdBounds());var feet=project(scene.GroundBelowFeet());
                    var parts=scene.ContactParts().Select(box).ToArray();
                    scene.MeasureFlightLayout(room,body,feet,parts,scale);
                    var shift=room.Position(b,body);
                    if(room.Travelling)vertical.Add(b.ObservationTime,parts[0],shift);
                    if(wristEdge&&b.Moving){
                        double phase=room.LegProgress(b);
                        var tip=parts[BodyProjection.LeftWing+2].TopLeft+shift;
                        if(phase>.70&&phase<FlightPath.Contact){
                            fastestTip=Math.Max(fastestTip,(tip-previousTip).Length*hz);
                            var pixel=new Vector(Math.Round(shift.X),Math.Round(shift.Y));
                            for(int j=BodyProjection.LeftWing;j<BodyProjection.RightWing;j++){
                                var band=parts[j];var drawn=band;
                                band.Offset(shift);drawn.Offset(pixel);
                                if(measured.OccupiedBody.Any(h=>NeighbourHabitat.Penetrates(band,h)||
                                    NeighbourHabitat.Penetrates(drawn,h)))
                                    throw new Exception("Alçalan kanat karşı gövdenin içine girdi");
                            }
                        }
                        previousTip=tip;
                    }
                    if(corner&&b.Moving&&room.LegProgress(b)>=FlightPath.Contact){
                        coarseOverlap|=measured.OccupiedBody.Any(h=>NeighbourHabitat.Penetrates(parts[0],h));
                        if(room.Blocked||!room.Touchdown||shift.Length>1e-6)
                            throw new Exception("Boş gövde köşesi yük taşıyan ayakları kaydırdı");
                    }
                    if(corner&&room.Blocked&&room.LegProgress(b)<FlightPath.FootDescent){
                        contacts++;
                        var firstPass=room.ProjectedBend;
                        repaint=Math.Max(repaint,(room.Position(b,body)-shift).Length);
                        var secondPass=room.ProjectedBend;
                        if(firstPass.Triples!=secondPass.Triples||!NearToe(firstPass.Largest.Carry,secondPass.Largest.Carry)||
                            !NearToe(firstPass.Largest.Solve,secondPass.Largest.Solve))
                            throw new Exception("Aynı kare ikinci kez işlenince temasın kaynağı değişti");
                        if(!room.Blocked)throw new Exception("Aynı anda tekrar çizince kuyruk teması silindi");
                    }
                    blocked|=room.Blocked;
                    if(measured!=null&&room.LegProgress(b)>.60&&room.LegProgress(b)<FlightPath.Contact&&
                        (wristEdge||room.WingExtension(0)<.5)&&room.WingExtension(1)>.95&&
                        parts[BodyProjection.RightWing+1].Width>parts[BodyProjection.LeftWing+1].Width+15)
                        independent=true;
                    return feet+shift;
                };
                var foot=frame();var departure=foot;
                b.Mind.Intention=side==1?Intent.Drink:Intent.Eat;
                var target=side==1?Place.Suluk:Place.Yemlik;
                b.Target=target;b.Action=Act.Ucuyor;b.Elapsed=0;
                var seed=b.Seed;
                int duration=room.ResidentOverflight(b);
                if(duration<=0||b.Target!=target||b.Seed!=seed)throw new Exception("Uçuş rotası veya hedef değişti");
                b.Duration=duration;
                double advance=Double.NaN,previousWrist=Double.NaN;
                double priorTime=0;
                for(int n=0;n<=duration*hz;n++){
                    double at=(n+(n%2==0?0:alternating))/hz;
                    double interval=at-priorTime;priorTime=at;
                    if(visitor!=null)room.Peer=measured=visitor(at);
                    b.Elapsed=(int)at;b.Time=1000+b.Elapsed;b.Fraction=at-b.Elapsed;
                    var previous=foot;
                    foot=frame();
                    if(corner||wristEdge){
                        double phase=room.LegProgress(b);
                        if(phase>.50&&phase<FlightPath.Contact){
                            double speed=(foot-previous).Length/interval;
                            if(speed>peakSpeed){
                                peakTime=at;peakMotion=(foot-previous)/interval;peakBlocked=room.Blocked;
                            }
                            peakSpeed=Math.Max(peakSpeed,speed);
                        }
                        firstTouch|=room.Touchdown;
                    }
                    if(measured!=null&&room.LegProgress(b)>=.50&&room.LegProgress(b)<FlightPath.Contact){
                        double wrist=room.WingExtension(0);
                        if(!Double.IsNaN(previousWrist))
                            peakRetraction=Math.Max(peakRetraction,(previousWrist-wrist)/interval);
                        previousWrist=wrist;
                    }
                    if(measured!=null&&Double.IsNaN(advance)&&departure.Y-foot.Y>=60){
                        // Compare at equal height, interpolating between
                        // displayed frames instead of counting frame numbers.
                        double f=(previous.Y-departure.Y+60)/(previous.Y-foot.Y);
                        advance=previous.X-departure.X+f*(foot.X-previous.X);
                        minAdvance=Math.Min(minAdvance,advance);maxAdvance=Math.Max(maxAdvance,advance);
                    }
                }
                vertical.Verify(b,hz,measured==null?"outline"+side:edge.ToString());
                if(wristEdge){
                    fastestBody=Math.Max(fastestBody,peakSpeed);
                    if(!firstTouch||b.Seed!=seed||b.Target!=target)throw new Exception("Bilek payı hedefi değiştirdi");
                }
                if(corner){
                    vertical.CheckCrossing(hz);
                    Console.WriteLine("    Tail {0} Hz · foot reference peak {1:F6} px/s at {2:F6} s · x {3:F6}, y {4:F6}, blocked {5}",
                        hz,peakSpeed,peakTime,peakMotion.X,peakMotion.Y,peakBlocked);
                    if(!firstTouch||!coarseOverlap||contacts==0||repaint>1e-7||peakSpeed>500||
                        b.Seed!=seed||b.Target!=target)
                        throw new Exception("Kuyruk köşede asılı kaldı veya aynı poz değişti "+hz+" / "+contacts+" / "+peakSpeed+" / "+repaint);
                    Console.WriteLine("    Kuyruk kenarı {0} Hz · tepe {1:F2} px/s, yeniden çizim {2:F6} px",hz,peakSpeed,repaint);
                    var intent=b.Mind.Intention;
                    var end=room.ProjectedBend;
                    Life.AfterRoomFrame(b);
                    if(room.Travelling||room.Abroad||b.Station!=target||b.Seed!=seed||b.Mind.Intention!=intent)
                        throw new Exception("Sabit tutuş yeni bir uçuşa veya hedefe dönüştü");
                    for(int i=1;i<=8;i++){
                        b.Fraction=(i+(i%2==0?0:alternating))/hz;
                        if((frame()-foot).Length>1e-6||room.Blocked)
                            throw new Exception("İlk destekli duruşta boş köşe yeniden engel oldu");
                    }
                    if(visitor!=null)LaterSupportChecks(b,frame,foot,hz,scene,box,dishes);
                    if(room.ProjectedBend.Triples!=end.Triples||room.ProjectedBend.Largest.Screen!=end.Largest.Screen)
                        throw new Exception("Resting poses changed a completed projection");
                    room.Reset();
                    if(room.ProjectedBend.Triples!=0)throw new Exception("Stale flight after room reset");
                    held++;paths++;continue;
                }
                if(blocked||!room.Touchdown||(foot-project(scene.Support(target))).Length>1||
                    measured!=null&&(!independent||!SensoryTrace.Finite(advance)))
                    throw new Exception("Aynı dal üzerinde uçuş "+side+" / "+hz+" · "+blocked+" "+room.Touchdown+" "+(foot-project(scene.Support(target))).Length);
                Life.AfterRoomFrame(b);
                if(room.Travelling||room.Abroad||b.Station!=target||side==1&&(b.Action!=Act.Iciyor||b.DrinkingAway))
                    throw new Exception("İnişten sonra yeni uçuş veya kap seçimi");
                paths++;
            }
            if(corner){
                Check(paths==3,"Kuyruk ucu baş kenarına sürtündüğünde üç kare hızında da ilk ayak teması gerçekleşiyor");
                Check(held==3,"Gövde kutusunun boş köşesi başa denk gelse de üç hızın her birinde inişten sonraki sekiz pozda tutuş korunuyor");
            }
            else if(wristEdge){
                Console.WriteLine("    Bilek kenarı · tepe hız ayak referansı {0:F2}, kanat ucu {1:F2} px/s",fastestBody,fastestTip);
                // Regression limits for this projected scale and descent only.
                Check(paths==3&&fastestBody>0&&fastestBody<500&&fastestTip>0&&fastestTip<1000,
                    "Bilek başın yanına çekilirken üç kare hızında iniş tamamlanıyor, gövde kutusunun üst sınırı "+measured.Body.Top+" px");
            }
            else if(measured==null)Check(paths==6,"Aynı dalda arada kalan gövdenin üstünden iki yönde seçili hedefe iniş, yeniden kalkış yok");
            else{
                Check(paths==3,"Alçalan kanat öteki başı sıyırırken gövdeyi bir kare yukarı itmeden iniş tamamlanıyor");
                // Observed regression bound for this six-part crossing only.
                Console.WriteLine("    İnişte en hızlı sol bilek daralması {0:F3} açıklık/s",peakRetraction);
                Check(peakRetraction>0&&peakRetraction<5,
                    "Üç kare hızında alçalma öngörüsü yandaki başı aşarken bilek payını birden kesmiyor");
                Console.WriteLine("    İlk 60 px yükselmede yatay yol {0:F2}–{1:F2} px",minAdvance,maxAdvance);
                Check(minAdvance>15&&maxAdvance-minAdvance<.5,
                    "Ölçülen boşlukta ileri itiş üç kare hızında da kalkışa katılıyor");
            }
        }
        static void MeasuredRailChecks(){
            foreach(int side in new[]{-1,1}){
                var b=SocialSubject();var room=b.Room;b.Station=b.Target=Place.Tunek;
                Func<double,Point> branch=x=>new Point(500+100*x,774);
                Func<Place,Point> spot=place=>branch(AviaryGeometry.WorldX(Life.X(place)));
                foreach(Place place in Enum.GetValues(typeof(Place)))room.SetAnchor(place,spot(place));
                room.SetRail(new[]{branch(-PerchSurface.HalfLength),branch(PerchSurface.HalfLength)},new Rect[0]);
                var feet=spot(b.Station);
                var body=new Rect(feet.X-42,feet.Y-95,84,100);
                var goal=side==1?Place.Suluk:Place.Yemlik;
                var target=spot(goal);
                room.Peer=new NeighbourHabitat{Session="visitor",Left=new Point(20,760),Right=new Point(134,760),
                    Body=new Rect(target.X-42,679,84,100),Feet=new Rect(target.X-18,767,36,13)};
                room.Layout(body,feet);room.Position(b,body);
                var now=DateTime.UtcNow;room.Seen=room.Peer.Body;room.SeenAt=now;room.ResidentSightAt=now;
                int seed=b.Seed;
                foreach(bool hasVision in new[]{true,false}){
                    room.ResidentSight=hasVision?new double[129]:null;
                    b.Mind.Intention=Intent.Look;
                    var cost=room.ExpectedTravel(b,goal);
                    b.Mind.Intention=Intent.Meet;
                    var grip=room.LocalGrip(b,goal,Act.Izliyor);
                    double delta=grip.Value-Life.X(b.Station);
                    double x=branch(AviaryGeometry.WorldX(grip.Value)).X;
                    Check(side*delta>0&&side*(target.X-x)>=84&&Near(cost,b.Mind.Travel.ExpectedSpan(Math.Abs(delta)))
                        &&b.Seed==seed&&!room.Travelling,"Birlikte kullanılan dalda yol tahmini ile taşımaya uygun yakın tutuş eşleşiyor");
                }
                room.ResidentSight=Enumerable.Range(0,129).Select(i=>
                    side*(branch(PerchSurface.HalfLength*(2.0*i/128-1)).X-target.X)>0?0:double.PositiveInfinity).ToArray();
                var far=room.LocalGrip(b,goal,Act.Izliyor);
                Check(far.HasValue&&side*(branch(AviaryGeometry.WorldX(far.Value)).X-target.X)>=84,
                    "Yalnız uzak tarafta görülen boş tutuş fiziksel seçenek olarak kalıyor");
                room.Peer.Body=new Rect(feet.X+(side>0?43:-127),679,84,100);room.Seen=room.Peer.Body;
                room.Peer.Feet=new Rect(feet.X+side*85-18,767,36,13);room.ResidentSight=new double[129];
                Check(room.ExpectedTravel(b,goal)==0&&room.LocalGrip(b,goal,Act.Izliyor)==Life.X(b.Station)&&b.Seed==seed,
                    "Temas mesafesinde daha yakın tutuş kalmadığında dolu istasyon yeni bir yol oluşturmuyor");
            }
        }
        // A straight, unobstructed crossing isolates the speed along the
        // measured path from curvature, camera scale and the vertical arc.
        static double CrossingAccelerationGap(Bird b,Point origin,Func<double,double> pelvis,double signedUnit){
            var room=b.Room;var goal=room.FlightGoal(b);
            double dx=goal.X-origin.X;
            const double push=FlightPath.Push,span=FlightPath.Contact-push;
            Func<double,double> hip=t=>pelvis(push+t*span)*signedUnit/dx;
            Func<double,double> forecast=t=>{
                var box=room.ForecastBody(goal,push+t*span);
                return ((box.Left+box.Right)*.5-origin.X)/dx;
            };
            double jump=0;
            foreach(var read in new[]{hip,forecast})foreach(double at in new[]{.4,.5,.6}){
                double middle=read(at);
                if(at==.5&&Math.Abs(middle-.5)>1e-8)throw new Exception("Uçuşun zaman ve yol ortası ayrıldı");
                Func<double,double> acceleration=h=>
                    (2*middle-5*read(at+h)+4*read(at+2*h)-read(at+3*h))/(h*h);
                jump=Math.Max(jump,Math.Abs(acceleration(-.0001)-acceleration(.0001)));
            }
            return jump;
        }
        static void CrossingImpulseChecks(){
            int paths=0,strokes=0;
            double midpointJump=0,peakJerk=0,centralJerk=0;
            foreach(int direction in new[]{-1,1})foreach(double scale in new[]{.7,1,1.6})
            foreach(double distance in new[]{145.0,320.0,630.0,1600.0})foreach(double rise in new[]{-15.0,90.0}){
                var b=Fresh();var room=b.Room;b.Time=200;b.Station=Place.Suluk;b.Target=Place.Yemlik;
                b.Mind.Intention=Intent.Look;double unit=100*scale;
                Func<double,Point> support=x=>new Point(-750+unit*AviaryGeometry.WorldX(x),650);
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,support(Life.X(p)));
                Point origin=support(Life.X(b.Station));
                Func<Point,Rect> box=p=>new Rect(p-new Vector(.4,.96)*unit,new Size(.8*unit,unit));
                room.Layout(box(origin),origin);room.Position(b,box(origin));
                var centre=origin+new Vector(direction*distance,rise)*scale;
                var branch=new NeighbourHabitat{Session="measured",Scale=scale,Body=Rect.Empty,
                    Left=centre-new Vector(60,0)*scale,Right=centre+new Vector(60,0)*scale};
                room.Nest=branch;
                room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(!room.ChooseOutside(b,0))throw new Exception("İtiş için dal gözlenemedi");
                b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
                int seed=b.Seed;var m=new BirdMotion();
                Func<double,double> pelvis=phase=>{
                    PoseAt(b,phase);m.Sample(b,b.ObservationTime,direction<0);
                    var hip=FeedingPose.BodyTransform(m).Transform(FeedingPose.Pelvis);
                    var home=new Point(-750+m.X*unit,650);
                    room.Layout(box(home),home);var axis=home+room.Position(b,box(home));
                    if(phase<=FlightPath.Push)for(int i=0;i<2;i++){
                        double palm=axis.X+(m.Feet[i].Palm.X-m.X)*unit;
                        if(!Near(palm,origin.X+(i==0?-1:1)*unit*FlightPath.FootOffset))
                            throw new Exception("Gövde ileri giderken pençe kaydı");
                    }
                    return direction*((axis.X-origin.X)/unit+hip.X-m.X);
                };
                const double push=FlightPath.Push,dt=1e-7;
                double start=pelvis(0),before=pelvis(push-dt),at=pelvis(push),after=pelvis(push+dt);
                if(!Near(start,0)||at<=0||at>.8*FlightPath.FootOffset+1e-8||at<=before||
                    Math.Abs((at-before)-(after-at))>1e-5*(after-at))
                    throw new Exception("İki dal arasındaki itiş hızı kesildi · "+distance+" / "+direction);
                var samples=distance==630?new[]{.59375,.65625}.Select(x=>FirstTurnTime(b,x)/b.Duration).ToArray():new double[0];
                double previous=after;
                foreach(double phase in Enumerable.Range(1,60).Select(i=>push+.005*i).Concat(samples).Distinct().OrderBy(x=>x)){
                    double next=pelvis(phase);
                    if(next<previous)throw new Exception("Tutuş bırakıldıktan sonra kalça geriye kaydı");
                    previous=next;
                    if(!samples.Contains(phase))continue;
                    // Measure a constant span while the next layout scale
                    // is waiting for its own projection.
                    var home=new Point(-750+m.X*unit,650);
                    double x=home.X+unit*m.BodyLead;
                    var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    parts[BodyProjection.Head]=new Rect(x+direction*.2*unit,630,3,7);
                    parts[BodyProjection.Tail]=new Rect(x-direction*.2*unit,630,3,7);
                    parts[BodyProjection.LeftWing]=parts[BodyProjection.RightWing]=
                        new Rect(x-(direction<0?.85:.45)*unit,620,1.30*unit,5);
                    room.Layout(box(home),home,parts);room.Position(b,box(home));
                    room.SetAnchor(Place.Suluk,origin+new Vector(unit,0));
                    room.FeelWings(b,1,3,m.BodyLead);
                    room.SetAnchor(Place.Suluk,origin);
                }
                midpointJump=Math.Max(midpointJump,CrossingAccelerationGap(b,origin,pelvis,direction*unit));
                // Sample the position used by the collision solver over the
                // whole crossing so that a spike cannot just move one frame.
                double dx=room.FlightGoal(b).X-origin.X;
                const int steps=512;
                double last=0,speed=0,accel=0;
                for(int j=1;j<=steps;j++){
                    // Sample just inside the supported interval at the end.
                    // Converting phase to seconds and back can round down.
                    PoseAt(b,j==steps?FlightPath.Contact+1e-10:push+(FlightPath.Contact-push)*j/steps);
                    room.Layout(box(origin),origin);
                    double x=room.Position(b,box(origin)).X/dx;
                    double v=(x-last)*steps,a=(v-speed)*steps;
                    if(room.Blocked||!(v>0&&v<1.54))throw new Exception("Açık geçişte duraklama veya hız sıçraması");
                    if(j>=3){
                        double jerk=Math.Abs(a-accel)*steps;
                        peakJerk=Math.Max(peakJerk,jerk);
                        if(Math.Abs((j-1.5)/steps-.5)<=.10)centralJerk=Math.Max(centralJerk,jerk);
                    }
                    last=x;speed=v;accel=a;
                }
                if(!Near(last,1)||!room.Touchdown)throw new Exception("İlk temasta hedef tutuşa ulaşılamadı");
                if(b.Seed!=seed||b.Mind.Intention!=Intent.Look||b.Target!=Place.Yemlik||m.BodyLead!=0)
                    throw new Exception("İtiş evresinin dışına taşan düzeltme");
                paths++;
                if(samples.Length==0)continue;
                var wings=b.Mind.Travel.Motor.Wings;
                foreach(int i in new[]{2,6})if(wings.Evidence[i]<=0||!Near(wings.Ahead[i],.85)||!Near(wings.Behind[i],.45))
                    throw new Exception("Kalça hareketi kanat uzunluğuna eklendi");
                strokes++;
            }
            Check(paths==48,"48 dal geçişinde gövde hızı pençe bırakışında sürekli, iki ayak itiş bitene kadar sabit");
            Check(paths==48&&midpointJump<.0001,"48 açık geçişte kalça ve öngörülen gövde ivmesi yolun ortasında kesintisiz");
            Check(paths==48&&peakJerk<96&&centralJerk<31,"24.576 aralıkta uçuş doğrultusu korunuyor ve ivme değişimi sınırlı kalıyor");
            Check(strokes==12,"12 kalkışta gövdenin ileri hareketi ve bekleyen ölçek değişimi kanat belleğinden ayrılıyor");
        }
        static void CrossingFootChecks(){
            int paths=0;
            double slip=0,minimumReach=double.PositiveInfinity;
            double? rise=null;
            foreach(int direction in new[]{-1,1})foreach(double scale in new[]{.7,1.0,1.6})
            foreach(Place start in new[]{Place.Yemlik,Place.Suluk})foreach(Place goal in new[]{Place.Yemlik,Place.Suluk})
            foreach(bool shifted in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Station=start;b.Target=goal;b.Time=300;
                b.Mind.Intention=Intent.Look;b.Fatigue=.86;
                if(shifted)b.Mind.Travel.RestGrip=.49;
                double unit=100*scale;
                Func<double,Point> support=x=>new Point(-750+unit*AviaryGeometry.WorldX(x),650);
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,support(Life.X(p)));
                Point origin=support(b.Mind.Travel.From(start));
                Func<Point,Rect> box=p=>new Rect(p-new Vector(40,100)*scale,new Size(80*scale,105*scale));
                room.Layout(box(origin),origin);room.Position(b,box(origin));
                var centre=origin+new Vector(direction*630,-15)*scale;
                var branch=new NeighbourHabitat{Session="wood",Scale=scale,Body=Rect.Empty,
                    Left=centre-new Vector(60,0)*scale,Right=centre+new Vector(60,0)*scale};
                room.Nest=branch;
                room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(!room.ChooseOutside(b,0))throw new Exception("Giriş dalı ölçülemedi");
                b.Duration=room.Begin(b,goal,Act.Bakiniyor);b.Action=Act.Ucuyor;
                int seed=b.Seed;
                var m=new BirdMotion();var anchor=new double[2];
                foreach(double phase in new[]{0,.035,.060,.08,.09,.091,.105,.48,.75,.81,.865,.887,.92,.94,.96,.98,1.0}){
                    PoseAt(b,phase);m.Sample(b,b.ObservationTime,room.GoingLeft(b));room.PlaceFeet(m,.94);
                    var home=new Point(-750+m.X*unit,650);
                    room.Layout(box(home),home);
                    Point position=home+room.Position(b,box(home));
                    if(!room.Travelling||room.Blocked||b.Seed!=seed||b.Mind.Intention!=Intent.Look)
                        throw new Exception("Dış tutuş değerlendirmesi yolu veya seçimi değiştirdi");
                    if(phase==.48){
                        double height=m.Height-PerchSurface.Surface(m.X,0).Y;
                        if(rise.HasValue&&!Near(height,rise.Value))throw new Exception("Yerel istasyon farkı aynı dış yola ek yükseklik kattı");
                        rise=height;
                    }
                    for(int i=0;i<2;i++){
                        var foot=m.Feet[i];double where=position.X+(foot.Palm.X-m.X)*unit;
                        double touchdown=i==0?FlightPath.Contact:.887;
                        if(phase==0||phase==touchdown)anchor[i]=where;
                        if(phase<=FlightPath.Push||phase>=touchdown)slip=Math.Max(slip,Math.Abs(where-anchor[i])/scale);
                        if(phase>=FlightPath.Push&&phase<touchdown&&(foot.Grip>1e-8||foot.Load>1e-8))
                            throw new Exception("Havada kavrama yükü var");
                        if(phase==.81)minimumReach=Math.Min(minimumReach,direction*(foot.Palm.X-m.X-(i==0?-1:1)*FlightPath.FootOffset));
                        if(phase>=.94&&(!Near(m.Feet[0].Load+m.Feet[1].Load,1)||m.Feet[0].Load<.499||
                            phase>=.962&&!Near(foot.Load,.5)))throw new Exception("Kavranan dış dalda yapay fren düzeltmesi");
                    }
                }
                if(!room.Touchdown)throw new Exception("Ölçülen dala konulmadı");
                paths++;
            }
            Check(paths==48&&slip<.001&&minimumReach>0,
                "48 geçişte ayağın uzanma yönü gerçek dalı izliyor, yüklü tutuş noktası yerel istasyon adlarından bağımsız");
        }
        static void BranchPadChecks(){
            int cases=0;
            foreach(double up in new[]{.1,.42,.94,1})foreach(double origin in new[]{-3.0,.2,5.0})
            foreach(int side in new[]{-1,1})foreach(int sign in new[]{-1,1}){
                double at=side*FlightPath.FootOffset;
                var foot=new FootPose{RemoteX=origin,X=origin+at,RemoteSlope=.17*side,RemoteUp=up};
                // Pivot the reported branch around the palm. Its centre
                // stays within a pad width, but one outer digit may not.
                double change=.8*FootPose.TipPad/FootPose.DigitSpan;
                double slope=up*(change-foot.RemoteSlope);
                double height=-at*change;
                if(!foot.OnMeasuredBranch(origin,up*(height+sign*.1*FootPose.TipPad),slope)||
                    foot.OnMeasuredBranch(origin,up*(height+sign*.3*FootPose.TipPad),slope)||
                    foot.OnMeasuredBranch(origin,double.NaN,slope)||
                    foot.OnMeasuredBranch(origin,0,double.PositiveInfinity))
                    throw new Exception("Parmak uçlarındaki dal farkı avuçla karıştı");
                cases++;
            }
            Check(cases==48,"48 izdüşümde eğim ve yükseklik farkı her yüklü ayağın dış parmaklarına kadar birlikte ölçülüyor");
        }
        static void PadCentreChecks(){
            int cases=0;
            foreach(double x in new[]{-.31,0,.24})foreach(double load in new[]{.12,.5,1.0})
            foreach(double radius in new[]{FootPose.DigitRadius,FootPose.MiddleRadius,FootPose.EndRadius}){
                var f=new FootPose{X=x,RemoteX=x,RemoteWeight=1,RemoteRadius=.08,Grip=1,Load=load};
                var point=PerchSurface.Surface(x,0);
                // The centroid of half a unit parabola is 3/8 of its half-width.
                foreach(int sign in new[]{-1,0,1}){
                    f.RemoteLeft=sign==1?x:x-.5;f.RemoteRight=sign==-1?x:x+.5;
                    double moment,force=f.PadSignal(point,point,radius,out moment);
                    if(!Near(force,sign==0?load:load*.5)||!Near(moment/force,sign*.375*radius))
                        throw new Exception("Kesik dal ucundaki basınç merkezi");
                    cases++;
                }
            }
            Check(cases==81,"81 yastık ölçümünde tam ve yarım desteğin basınç merkezi yükten bağımsız, kuvveti yükle orantılı");
        }
        static void PivotGripChecks(){
            int retained=0,broken=0,flexed=0,settled=0;
            foreach(int direction in new[]{-1,1})foreach(double scale in new[]{.7,1.0,1.6})
            foreach(bool peer in new[]{false,true})foreach(int sign in new[]{-1,1})
            foreach(string mode in new[]{"pivot","early","brief","closed","missing","stale","clock","span","radius","solid",
                                         "slide","steep","early steep","unloaded","scale"}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var stamp=DateTime.UtcNow;double unit=100*scale;
                foreach(Place p in Enum.GetValues(typeof(Place)))
                    room.SetAnchor(p,new Point(-750+unit*AviaryGeometry.WorldX(Life.X(p)),650));
                var origin=new Point(-750+unit*AviaryGeometry.WorldX(Life.X(b.Station)),650);
                var body=new Rect(origin-new Vector(22,70)*scale,new Size(44*scale,74*scale));
                room.Layout(body,origin);room.Position(b,body);
                var centre=origin+new Vector(direction*340,-15)*scale;
                int turn=mode=="closed"?189:mode=="early"||mode=="early steep"?182:mode=="unloaded"?174:185;
                Func<int,NeighbourHabitat> rail=n=>{
                    bool rotated=n>=turn&&(mode!="brief"||n==turn);
                    double pitch=sign*(mode=="steep"||mode=="early steep"?.27:.20)*(rotated?-1:1);
                    var axis=new Vector(32,-32*pitch)*scale;
                    return new NeighbourHabitat{Session="wood",Scale=scale,Body=Rect.Empty,Radius=7*scale,
                        PublishedMs=NeighbourHabitat.Milliseconds(stamp)+n*5*b.Duration,Left=centre-axis,Right=centre+axis};
                };
                Action<NeighbourHabitat> deliver=h=>{if(peer)room.UpdatePeer(h);else room.Nest=h;};
                var branch=rail(0);deliver(branch);
                room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=stamp}};
                if(!room.ChooseOutside(b,0))throw new Exception("Eğimli dal ölçülemedi");
                b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
                var motion=new BirdMotion();var soles=b.Attention.Soles;int seed=b.Seed;
                var decision=b.Mind.Intention;var target=b.Target;var last=origin;
                bool keep=mode=="pivot"||mode=="early"||mode=="brief"||mode=="closed";
                for(int n=160;n<=200;n++){
                    var packet=rail(n);
                    if(n==turn){
                        if(!room.Touchdown)throw new Exception("Eğim ölçülmeden tutuş kayboldu");
                        switch(mode){
                            case "missing":soles.Clear();break;
                            case "stale":b.Fraction+=.13;break;
                            case "clock":packet.PublishedMs+=3001;break;
                            case "span":packet.Right.X+=5*scale;break;
                            case "radius":packet.Radius-=scale;break;
                            case "scale":
                                room.SetAnchor(Place.Suluk,origin+new Vector(.65*unit*
                                    (AviaryGeometry.WorldX(Life.X(Place.Suluk))-AviaryGeometry.WorldX(Life.X(Place.Tunek))),0));
                                break;
                            case "slide":packet.Left.X+=11*scale;packet.Right.X+=11*scale;break;
                            case "solid":
                                var solid=new Rect(last-new Vector(100,110)*scale,new Size(200*scale,140*scale));
                                if(peer)packet.Body=solid;else room.Peer=new NeighbourHabitat{Session="other",Body=solid};
                                break;
                        }
                    }
                    deliver(packet);room.CheckSupport(b);
                    if(n==turn&&!keep){
                        if(room.Touchdown)throw new Exception("Ölçülmeyen veya kopan destek tutuşu taşıdı · "+mode);
                        broken++;break;
                    }
                    PoseAt(b,n/200.0);
                    motion.Sample(b,b.ObservationTime,direction<0);room.PlaceFeet(motion,.94);
                    room.Layout(body,origin);var next=origin+room.Position(b,body);
                    var now=stamp.AddMilliseconds(n*5*b.Duration);
                    soles.Observe(b,motion,now);soles.Observe(b,motion,now);
                    if(n==turn){
                        double top=packet.Left.Y+(next.X-packet.Left.X)*(packet.Right.Y-packet.Left.Y)/(packet.Right.X-packet.Left.X);
                        if((next-last).Length<=packet.Radius||Math.Abs(next.Y-top)>1e-6||!soles.Current(b.ObservationTime))
                            throw new Exception("Dönen dalın tepe noktası yükü taşımadı");
                        var trunk=FeedingPose.BodyTransform(motion);
                        double displacement=motion.SupportDeflection;
                        motion.SupportDeflection=0;
                        double absorbed=(trunk.OffsetY-FeedingPose.BodyTransform(motion).OffsetY)*unit*.94;
                        room.PlaceFeet(motion,.94);
                        if(!Near(motion.SupportDeflection,displacement)||!trunk.Equals(FeedingPose.BodyTransform(motion))||
                            !(absorbed/(next.Y-last.Y)>.20&&absorbed/(next.Y-last.Y)<=1+1e-8))
                            throw new Exception("Yük değişimi gövdeye birden veya iki kez aktarıldı");
                        flexed++;
                    }
                    if(n>=turn){
                        var trunk=FeedingPose.BodyTransform(motion);
                        for(int i=0;i<2;i++){
                            var gap=trunk.Transform(FootPose.Hip(i))-motion.Feet[i].Palm;
                            if(gap.Length>2*FootPose.LegLink+1e-8||gap.Y<FootPose.DigitRadius-1e-8)
                                throw new Exception("Dönen dalda bacak açıklığı aşıldı");
                        }
                    }
                    if(room.Blocked||!room.Travelling||b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Ucuyor||
                        b.Target!=target||n>=turn&&!room.Touchdown)throw new Exception("Yük taşıyan ayak desteğini kaybetti · "+mode);
                    last=next;
                }
                if(!keep)continue;
                var map=b.Mind.Travel.Touchdowns[0];
                if(!map.Valid()||map.Contacts!=1||map.Closures!=(mode=="closed"?1:0))
                    throw new Exception("Dönüşten önceki tutuş basıncı · "+mode);
                retained++;
                room.Arrive(b);b.Action=Act.Bakiniyor;b.Elapsed=0;
                var start=stamp.AddSeconds(b.Duration);
                double up=direction<0?.77:.94;
                Func<double,double,Point> rest=(seconds,step)=>{
                    var packet=rail(200);
                    var time=start.AddSeconds(seconds);
                    packet.PublishedMs=NeighbourHabitat.Milliseconds(time);
                    packet.Left.Y+=step;packet.Right.Y+=step;
                    deliver(packet);room.CheckSupport(b);b.Fraction=seconds;
                    motion.Sample(b,b.ObservationTime,direction<0);room.PlaceFeet(motion,up);
                    room.Layout(body,origin);var point=origin+room.Position(b,body);
                    soles.Observe(b,motion,time);
                    if(!soles.Current(b.ObservationTime)||room.Blocked||!room.Abroad||room.Travelling||
                        b.Seed!=seed||b.Mind.Intention!=decision||b.Target!=target)
                        throw new Exception("Sabit tutuş değişti");
                    return point;
                };
                var before=rest(.16,0);
                double rise=sign*.012*unit*up;
                var palm=motion.Feet[0].Palm;
                int steps=mode=="pivot"?2:mode=="early"?4:mode=="brief"?8:16;
                for(int k=0;k<=steps;k++){
                    double time=.16*k/steps;
                    var point=rest(.18+time,rise);
                    double expected=sign*.012*(1+25*time)*Math.Exp(-25*time);
                    if(!Near(point.Y-before.Y,rise)||!Near(motion.SupportDeflection,expected)||
                        (motion.Feet[0].Palm-palm).Length>1e-8)
                        throw new Exception("Yeniden yayımlanan dal hareketi veya zamana bağlı sönüm");
                }
                rest(.50,rise);
                if(motion.SupportDeflection!=0)throw new Exception("Ölçüm kesintisi taşındı");
                soles.Clear();rest(.52,0);
                if(motion.SupportDeflection!=0)throw new Exception("Yüksüz dala tepki oluştu");
                settled++;
            }
            Check(retained==96,"96 eğim değişiminde yük taşıyan ayak dalda kalıyor, ilk temas ve basınç ayrı ölçülüyor");
            Check(broken==264,"264 geçersiz geçişte yük, yayın, engel, ölçek ve dal geometrisi eski tutuşu sınırlandırıyor");
            Check(flexed==96,"96 dönüşte ayaklar dalda kalırken iki bacak gövdenin sıçramasını eklem sınırları içinde azaltıyor");
            Check(settled==96,"96 tutuşta dalın aynı yükseklikte yeniden ölçülmesi sönümü uzatmıyor, veri kesilince eski yük taşınmıyor");
        }

        static void SharedGripFrames(){
            BranchPadChecks();
            PadCentreChecks();
            PivotGripChecks();
            int continuous=0,interrupted=0,carried=0,released=0;
            foreach(int direction in new[]{-1,1})foreach(double scale in new[]{.7,1.0,1.6})
            foreach(bool peer in new[]{false,true})for(int mode=0;mode<16;mode++){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var stamp=DateTime.UtcNow;double unit=100*scale;
                Func<Place,Point> anchor=p=>new Point(-750+unit*AviaryGeometry.WorldX(Life.X(p)),650);
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,anchor(p));
                var origin=anchor(b.Station);
                var body=new Rect(origin-new Vector(22,70)*scale,new Size(44*scale,74*scale));
                room.Layout(body,origin);room.Position(b,body);
                var centre=origin+new Vector(direction*340,-15)*scale;
                Func<int,double,NeighbourHabitat> rail=(dt,x)=>new NeighbourHabitat{
                    Session="wood",Scale=scale,Body=Rect.Empty,Radius=7*scale,
                    Hollow=mode==13,DepthPx=mode==13?-320*scale:0,
                    PublishedMs=NeighbourHabitat.Milliseconds(stamp)+dt,
                    Left=centre+new Vector(x-32,0)*scale,Right=centre+new Vector(x+32,0)*scale};
                Action<NeighbourHabitat> deliver=h=>{if(peer)room.UpdatePeer(h);else room.Nest=h;};
                var branch=rail(0,0);deliver(branch);
                room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=stamp}};
                if(!room.ChooseOutside(b,0))throw new Exception("Test dalı ölçülemedi");
                b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
                var m=new BirdMotion();var soles=b.Attention.Soles;int seed=b.Seed;
                var decision=b.Mind.Intention;var target=b.Target;
                Func<Point> frame=()=>{
                    m.Sample(b,b.ObservationTime,direction<0);room.PlaceFeet(m,.94);
                    room.Layout(body,origin);return origin+room.Position(b,body);
                };
                int step=20*b.Duration;
                for(int n=40;n<=50;n++){
                    int tick=n*step;
                    var packet=rail(tick,0);
                    if(mode==8){packet.Left.Y+=6*scale;packet.Right.Y-=6*scale;}
                    if(n==46)switch(mode){
                        case 1: packet=rail(tick-step-1,0);break; // Reordered
                        case 2: packet=rail(tick-step,0);packet.Radius+=.1;break;
                        case 3: packet=rail(tick+1,0);break; // Future
                        case 4: packet=rail(tick-step,0);break; // Unchanged
                        case 5: packet=rail(tick-step,0);packet.Body=new Rect(201,29,60,40);break;
                        case 7: packet.PublishedMs=0;break; // Missing clock
                    }
                    deliver(packet);room.CheckSupport(b);PoseAt(b,n/50.0);frame();
                    // A correction between drawing and sensing.
                    var now=stamp.AddMilliseconds(tick);
                    if(n==46){
                        if(mode==6)m.Feet[0].RemoteRight+=.03;
                        if(mode==11)m.Feet[0].RemoteSlope+=.20;
                        if(mode==12)m.Feet[0].RemoteX+=.05;
                        if(mode==9||mode==10||mode>=13){
                            var changed=rail(tick+1,0);
                            if(mode==9){changed.Left.Y+=3*scale;changed.Right.Y+=3*scale;}
                            if(mode==10){changed.Left.Y+=6*scale;changed.Right.Y-=6*scale;}
                            if(mode==13||mode==14)changed.DepthPx-=7*scale;
                            if(mode==15){changed.Left.Y+=.001*scale;changed.Right.Y-=.001*scale;}
                            deliver(changed);now=now.AddMilliseconds(1);
                        }
                    }
                    soles.Observe(b,m,now);soles.Observe(b,m,now);
                    if(room.Blocked||!room.Travelling||b.Seed!=seed||b.Mind.Intention!=decision||
                        b.Action!=Act.Ucuyor||b.Target!=target)throw new Exception("Temas uçuşu değiştirdi");
                }
                var map=b.Mind.Travel.Touchdowns[0];
                if(!room.Touchdown||!map.Valid())throw new Exception("Ortak dal inişi eksik");
                if(mode==0||mode==4||mode==5||mode==8||mode==14||mode==15){
                    if(map.Contacts==1&&map.Closures==1&&map.Pressure!=null&&map.Pressure.Closures==1)continuous++;
                }else if(map.Contacts==0&&map.Closures==0&&map.Pressure==null)interrupted++;
                if(mode!=0)continue;
                room.Arrive(b);b.Action=Act.Bakiniyor;b.Elapsed=0;b.Fraction=.01;
                int start=50*step;
                var initial=frame();soles.Observe(b,m,stamp.AddMilliseconds(start+10));
                var prior=Enumerable.Range(0,24).Select(j=>soles.Signal(j/12,j/3%4,j%3)).ToArray();
                var left=m.Feet[0].Toe(0,FootPose.LastJoint);var right=m.Feet[1].Toe(1,FootPose.LastJoint);
                for(int k=1;k<=12;k++){
                    int tick=start+25*k;
                    double shift=direction*(k%3==1?6:k%3==2?-6:0);
                    // Two updates before drawing. The whole displacement
                    // belongs to the branch, not to the sliding sole.
                    deliver(rail(tick-1,shift*.5));room.CheckSupport(b);
                    var next=rail(tick,shift);deliver(next);room.CheckSupport(b);b.Fraction+=.025;
                    var position=frame();soles.Observe(b,m,stamp.AddMilliseconds(tick));
                    if(!soles.Current(b.ObservationTime)||room.Blocked||!room.Abroad||room.Travelling||
                        Math.Abs(position.X-initial.X-shift*scale)>1e-8||
                        Math.Abs((m.Feet[0].RemoteLeft-m.X)*unit+position.X-next.Left.X)>1e-8||
                        (left-m.Feet[0].Toe(0,FootPose.LastJoint)).Length>1e-8||
                        (right-m.Feet[1].Toe(1,FootPose.LastJoint)).Length>1e-8||
                        Enumerable.Range(0,24).Any(j=>Math.Abs(soles.Signal(j/12,j/3%4,j%3)-prior[j])>1e-8))
                        throw new Exception("Taşınan dal parmak altında kaydı");
                    room.PlaceFeet(m,.94);
                    if(Math.Abs((m.Feet[1].RemoteRight-m.X)*unit+position.X-next.Right.X)>1e-8)
                        throw new Exception("Aynı dal hareketi iki defa uygulandı");
                    carried++;
                }
                var publication=stamp.AddMilliseconds(start+300);
                b.Fraction+=.025;soles.Observe(b,m,publication.AddMilliseconds(3000));
                if(!soles.Current(b.ObservationTime))throw new Exception("Dal erkenden bırakıldı");
                b.Fraction+=.025;soles.Observe(b,m,publication.AddMilliseconds(3001));
                if(soles.Current(b.ObservationTime)||!room.Abroad||b.Seed!=seed||b.Mind.Intention!=decision)
                    throw new Exception("Bayat ölçüm ya da istenmeyen karar");
                // The old curve is still visible during push-off. Only the
                // current wood can provide pressure while the toes are loaded.
                int launch=start+3500;
                deliver(rail(launch,0));room.CheckSupport(b);frame();
                b.Target=Place.Suluk;
                b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
                PoseAt(b,.03);frame();
                if(!room.Travelling||room.Blocked||m.Feet[0].Load<=0||m.Feet[0].RemoteWeight<.99)
                    throw new Exception("İtiş sırasında taban yükü ölçülemedi");
                for(int pass=0;pass<4;pass++){
                    var wood=rail(launch+pass+1,0);
                    if(pass==1){wood.Left.Y+=6*scale;wood.Right.Y-=6*scale;}
                    if(pass==2)wood.Body=new Rect(201,29,60,40);
                    deliver(pass==3?null:wood);
                    soles.Observe(b,m,stamp.AddMilliseconds(launch+20));
                    if(soles.Current(b.ObservationTime)!=(pass==0||pass==2))
                        throw new Exception("İtiş basıncı güncel dalı izlemiyor");
                }
                PoseAt(b,.37);frame();soles.Observe(b,m,stamp.AddMilliseconds(launch+1000));
                if(soles.Current(b.ObservationTime)&&m.Feet.All(f=>f.Load==0)&&
                    b.Target==Place.Suluk&&b.Seed==seed&&b.Mind.Intention==decision)released++;
            }
            Check(released==12,"On iki kalkışta yüklü ayak son dalı doğruluyor, havalanınca dalın kaybı yüksüz ölçümü engellemiyor");
            Check(continuous==72,"72 ortak dal inişinde aynı yayın, gövde değişimi ve ölçülen eğim tek kavrayışa izin veriyor");
            Check(interrupted==120,"120 tutarsız dal ölçümünde yükseklik, eğim ve yuva derinliği dahil kesik basınç öğrenilmiyor");
            Check(carried==144,"144 dal hareketinde parmaklar ve 24 basınç noktası ilk çizimde dalla birlikte taşınıyor");
        }

        static void InterruptedFootChecks(){
            int cases=0;
            foreach(int direction in new[]{-1,1})foreach(double phase in new[]{.02,.06,.085,FlightPath.Push}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(direction,out scene,out branch);var room=b.Room;
                PoseAt(b,phase);var origin=FlightFrame(b,scene);
                var m=new BirdMotion();
                Func<double[]> stance=()=>{
                    m.Sample(b,b.ObservationTime,room.GoingLeft(b));room.PlaceFeet(m,.94);
                    return new[]{m.Height-PerchSurface.Surface(m.X,0).Y,m.BodyLead,m.Spread,m.Beat,m.HandBeat,
                        m.Feet[0].Grip,m.Feet[1].Grip,m.Feet[0].Load,m.Feet[1].Load};
                };
                var before=stance();room.Nest=null;room.CheckSupport(b);
                var point=FlightFrame(b,scene);var after=stance();
                if((point-origin).Length>.02||!before.Zip(after,Near).All(x=>x))
                    throw new Exception("Desteğin kaybı itişi başa aldı · "+phase+" / "+direction);
                cases++;
            }
            Check(cases==8,"İtiş sırasında hedef dal kaybolunca gövde, parmak yükü ve kanat evresi kesintisiz kalıyor");
            cases=0;
            foreach(int direction in new[]{-1,1})foreach(double phase in new[]{.11,.18,.40,.70,.79,.85}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(direction,out scene,out branch);var room=b.Room;
                PoseAt(b,phase);var origin=FlightFrame(b,scene);
                var m=new BirdMotion();
                Func<double[]> feet=()=>{
                    m.Sample(b,b.ObservationTime,room.GoingLeft(b));room.PlaceFeet(m,.94);
                    var hip=FeedingPose.BodyTransform(m).Transform(FeedingPose.Pelvis);
                    return m.Feet.Select(f=>f.Palm.X-m.X).Concat(new[]{hip.X-m.X}).ToArray();
                };
                var before=feet();bool left=room.GoingLeft(b);
                room.Nest=null;room.CheckSupport(b);
                var point=FlightFrame(b,scene);var after=feet();
                if(room.GoingLeft(b)==left||(point-origin).Length>.02||!before.Zip(after,Near).All(x=>x))
                    throw new Exception("Havadaki dayanak kaybı iki ayağın konumunu bir karede çevirdi");
                cases++;
            }
            Check(cases==12,"İki yönde altı uçuş evresinde dal kaybolunca iki ayak ve kalça konumlarını koruyor");
        }
        // Locate the end from the measured phase, independently of the
        // analytic inverse. A carried phase need not start at a whole turn.
        static double ReferenceStrokeEnd(Bird b,double leg){
            var room=b.Room;
            double lo=leg,hi=FlightPath.Contact,target=room.StrokeTurns(b,leg)+1;
            if(room.StrokeTurns(b,hi)<=target)return hi;
            for(int i=0;i<48;i++){
                double mid=(lo+hi)*.5;
                if(room.StrokeTurns(b,mid)<target)lo=mid;else hi=mid;
            }
            return hi;
        }
        static void LandingStrokeChecks(){
            int samples=0,edges=0;
            for(int seconds=1;seconds<=16;seconds++){
                var b=Fresh();b.Duration=seconds;
                double last=.50;
                for(int k=500;k<=865;k++){
                    double leg=k/1000.0,end=b.Room.LandingStrokeEnd(b,leg);
                    if(!(end>=leg&&end<=FlightPath.Contact&&end>=last&&
                        Math.Abs(end-ReferenceStrokeEnd(b,leg))<1e-12))
                        throw new Exception("Frenlemede bir sonraki vuruş veya ilk temas zamanı kaçtı");
                    last=end;samples++;
                }
            }
            Check(samples==5856,"5.856 iniş anında açıklık öngörüsü yavaşlayan kanat devrinde veya ayak temasında bitiyor");
            foreach(int direction in new[]{-1,1}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(direction,out scene,out branch);var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                foreach(int seconds in new[]{2,3,7,16})
                foreach(double p in new[]{.68,.72,.74,.78,.825,FlightPath.Contact}){
                    b.Duration=seconds;PoseAt(b,p);
                    var box=room.ForecastBody(goal,p);
                    double height=room.CrossingPath.Height(p);
                    double drop=room.ForecastBody(goal,ReferenceStrokeEnd(b,p)).Top-box.Top;
                    double below=.34*box.Height;
                    double expected=AviaryGeometry.Smooth(0,.35*box.Height+drop,below-drop);
                    Func<Rect,double> read=solid=>{
                        room.Peer=new NeighbourHabitat{Session="edge",Body=Rect.Empty,Fixtures=new[]{solid}};
                        double up;room.WingOpening(b,p,height,out up);
                        room.Peer=null;return up;
                    };
                    // A long ledge stays under the wrist. Its short trailing
                    // edge recedes, but an immediate contact must still count.
                    var ledge=new Rect(box.Left-300,box.Top+below,600,10);
                    double wide=read(ledge),x=direction<0?box.Right:box.Left-10;
                    double trailing=read(new Rect(x,ledge.Top,10,10));
                    double contact=read(new Rect(x,box.Top,10,10));
                    if(!(Math.Abs(wide-expected)<1e-8&&trailing>=wide-1e-10&&contact<.01&&
                        read(ledge)==wide&&room.FlightGoal(b)==goal&&b.Seed==seed&&b.Mind.Intention==intent))
                        throw new Exception("Yatay ve düşey açıklık aynı iniş anına ait değil");
                    if(seconds<=3&&p<=.74&&!(trailing>wide+.1))
                        throw new Exception("Geride kalan kenar sonraki alçalmada bileği gereksiz yere kapattı");
                    edges++;
                }
            }
            Check(edges==48,"48 yaklaşmada geride kalan kenar, geniş yüzey ve mevcut temas ayrı ölçülüyor");
        }
        static void StrokeClockChecks(){
            const double h=1e-6;
            double jump=0,shoulder=0,wrist=0,largest=0,acceleration=0,hopError=0;
            int samples=0;
            for(int duration=1;duration<=16;duration++){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                b.Station=Place.Yemlik;b.Target=Place.Suluk;t.RestGrip=.28;t.GoalGrip=.73;
                b.Action=Act.Ucuyor;b.Duration=duration;t.Motor.Launch(b);
                var plan=t.Motor.Pending;var intent=b.Mind.Intention;int seed=b.Seed;
                Func<double,double> turns=time=>b.Room.StrokeTurns(b,time/duration);
                double push=FlightPath.Push*duration,at=turns(push);
                if(!Near(at,.46)||!Near(turns(0),Math.Max(0,.46-3.65*push)))
                    throw new Exception("İtişle kanat açısı ayrıldı");
                // One-sided derivatives allow the short hop to enter its
                // braking curve with a different acceleration at release.
                double incoming=(3*at-4*turns(push-h)+turns(push-2*h))/(2*h);
                double outgoing=(-3*at+4*turns(push+h)-turns(push+2*h))/(2*h);
                jump=Math.Max(jump,Math.Abs(outgoing-incoming));
                Action<double> pose=time=>{
                    PoseAt(b,time/duration);m.Sample(b,b.ObservationTime,false);
                };
                pose(push-h);double a=m.Beat,c=m.HandBeat;
                pose(push);a-=2*m.Beat;c-=2*m.HandBeat;
                pose(push+h);
                shoulder=Math.Max(shoulder,Math.Abs(a+m.Beat)/h);
                wrist=Math.Max(wrist,Math.Abs(c+m.HandBeat)/h);
                for(int i=1;i<=2000;i++){
                    double time=i*duration/2000.0,dt=.0001;
                    double angle=turns(time),speed=(angle-turns(time-dt))/dt;
                    if(!(speed>0&&speed<=3.65+1e-8)||angle!=turns(time))
                        throw new Exception("Kanat evresi geriledi veya eski bir kare saatini değiştirdi");
                    if(duration==1&&time>=push){
                        double approach=Math.Max(0,time-.58);
                        double prior=3.65*time-2.85*approach*approach+(.46-3.65*push)*(1-AviaryGeometry.Smooth(push,.22,time));
                        hopError=Math.Max(hopError,Math.Abs(angle-prior));
                    }
                    double previous=(turns(time-dt)-turns(time-2*dt))/dt;
                    acceleration=Math.Max(acceleration,Math.Abs(speed-previous)/dt);
                    samples++;
                }
                for(double time=.112*duration;time+1.0/15<.58*duration;time+=1.0/15)
                    largest=Math.Max(largest,turns(time+1.0/15)-turns(time));
                if(!Near((turns(.4*duration)-turns(.3*duration))/(.1*duration),3.65)||
                    !Near((turns(.8*duration)-turns(.6*duration))/(.2*duration),3.65-5.7*.12)||
                    seed!=b.Seed||b.Mind.Intention!=intent||t.Motor.Pending!=plan||b.Target!=Place.Suluk)
                    throw new Exception("Kanat saati uçuş planını veya süzülme ve frenleme hızlarını değiştirdi");
            }
            Check(jump<1e-6&&shoulder<.1&&wrist<.1,
                "16 uçuş süresinde ayaklar ayrılırken çırpış, omuz ve bilek hızları kesintisiz");
            Check(hopError<1e-10,"Kısa uçuşta kanat açılırken hız aşılmıyor, ayak ayrıldıktan sonraki vuruş korunuyor");
            Check(samples==32000&&acceleration<47&&largest<.45,
                "32.000 noktada çırpış hızı yönünü koruyor, 15 Hz örnekler kalkışta faz aralığını aşmıyor");
            var bird=Fresh();bird.Action=Act.Ucuyor;bird.Duration=16;
            var memory=new WingSpanMemory();var trace=new WingSpanTrace();
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            parts[BodyProjection.LeftWing]=new Rect(0,-10,100,10);
            Action<double> sample=time=>trace.Observe(memory,parts,new Point(),100,false,time,
                bird.Room.StrokeTurns(bird,time/bird.Duration),1,1);
            double middle=.155*bird.Duration;
            sample(middle-1.0/30);sample(middle+1.0/30);
            double mass=memory.Evidence.Sum();sample(middle+1.0/30);
            Check(mass>0&&memory.Evidence.Sum()==mass&&memory.Valid(),
                "Uzun uçuşun ilk serbest vuruşlarında iki yakın kare ölçüm veriyor, aynı kare yeni kanıt eklemiyor");
        }

        static void InterruptedStrokeClockChecks(){
            const double dt=1e-6;
            double offset=0,jump=0,drift=0;int cases=0;
            foreach(int direction in new[]{-1,1})
            foreach(double p in new[]{.02,.06,.085,.0899,.09,.0901,.11,.15,.25,.55,.68,.78,.85}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(direction,out scene,out branch);var room=b.Room;
                PoseAt(b,p);FlightFrame(b,scene);
                Func<double> phase=()=>room.StrokeTurns(b,room.LegProgress(b));
                double before=phase(),rate=(before-room.StrokeTurns(b,p-dt/b.Duration))/dt;
                int seed=b.Seed;var intent=b.Mind.Intention;
                room.Nest=null;room.CheckSupport(b);
                double after=phase(),fraction=b.Fraction;
                b.Fraction+=dt;
                double next=(phase()-after)/dt;
                b.Fraction=fraction;
                offset=Math.Max(offset,Math.Abs(before-after));
                jump=Math.Max(jump,Math.Abs(rate-next));
                if(p<FlightPath.Push)drift=Math.Max(drift,Math.Abs(room.StrokeTurns(b,FlightPath.Push)-.46));
                foreach(double leg in new[]{.50,.579,.58,.613,.68,.74,.80,.864})
                    if(!(Math.Abs(room.LandingStrokeEnd(b,leg)-ReferenceStrokeEnd(b,leg))<1e-12))
                        throw new Exception("Yeni dayanağa geçince eski süreden kanat açıklığı hesaplandı");
                double start=room.LegProgress(b),prior=after;
                for(int i=1;i<=500;i++){
                    double angle=room.StrokeTurns(b,start+(1-start)*i/500);
                    if(!(angle>prior))throw new Exception("Destek değişince kanat geri döndü");
                    prior=angle;
                }
                if(seed!=b.Seed||intent!=b.Mind.Intention||phase()!=after)
                    throw new Exception("Tahmini okumak çırpış veya tercih değiştirdi");
                room.Reset();
                if(!Near(room.StrokeTurns(b,FlightPath.Push),.46))throw new Exception("Eski çırpış sonraki kalkışa taşındı");
                cases++;
            }
            Console.WriteLine("    Kanat devri · {0} değişim, evre farkı {1:F8}, hız farkı {2:F6}, bırakış farkı {3:F6}",
                cases,offset,jump,drift);
            Check(cases==26&&offset<1e-8&&jump<.0001&&drift<.02,
                "İtiş, serbest vuruş ve frenlemede dal değişirken kanat evresi ile hızı korunuyor");
        }

        static void InterruptedFlareChecks(){
            int carries=0,open=0;double bodyJump=0,wingJump=0,toeJump=0;
            foreach(int direction in new[]{-1,1})
            foreach(double phase in new[]{.8645,.864999,.8651,.88,.90,.925,.94,.96,.98,.995,1}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(direction,out scene,out branch);var room=b.Room;
                branch.Radius=6;
                PoseAt(b,.60);FlightFrame(b,scene);
                var goal=room.FlightGoal(b);
                bool late=phase>=FlightPath.Contact;
                if(late)room.Peer=new NeighbourHabitat{Session="edge",Body=Rect.Empty,
                    Fixtures=new[]{new Rect(goal.X-58,goal.Y-5,116,22)}};
                PoseAt(b,phase);
                var before=FlightFrame(b,scene);
                if(room.Touchdown||room.Blocked!=late)throw new Exception("Kesinti için beklenen temas oluşmadı");
                Func<Point,Rect[]> bands=x=>scene.ContactParts().Select(box=>Shift(box,x-scene.GroundBelowFeet())).ToArray();
                var original=bands(before);
                var m=new BirdMotion();int seed=b.Seed;var intent=b.Mind.Intention;
                Func<double[]> state=()=>{
                    m.Sample(b,b.ObservationTime,room.GoingLeft(b));room.PlaceFeet(m,.94);
                    return new[]{room.StrokeTurns(b,room.LegProgress(b)),m.Height-PerchSurface.Surface(m.X,0).Y,
                        m.Pitch,m.Spread,m.Beat,m.HandBeat,m.Feet[0].Grip,m.Feet[1].Grip};
                };
                var initial=state();
                room.Nest=null;room.CheckSupport(b);
                var after=FlightFrame(b,scene);var turned=bands(after);
                // Before the shelf appears the hand is still clearing the
                // bark. Its independent height limit can vary with the new
                // local floor, as in InterruptedWingbeat. Compare phase exactly.
                var next=state();
                if(initial.Where((v,i)=>!Near(v,next[i])&&(i!=5||late||Math.Abs(v-next[i])>=1)).Any()||
                    (before-after).Length>.01)
                    throw new Exception("Desteksiz frenlemede açı, yükseklik veya vuruş sıçradı · "+phase);
                if(late){
                    for(int i=0;i<original.Length;i++){
                        if(original[i].IsEmpty&&turned[i].IsEmpty)continue;
                        double delta=Math.Max((original[i].TopLeft-turned[i].TopLeft).Length,
                            (original[i].BottomRight-turned[i].BottomRight).Length);
                        if(i==BodyProjection.Feet)toeJump=Math.Max(toeJump,delta);
                        else if(i>=BodyProjection.LeftWing)wingJump=Math.Max(wingJump,delta);
                        else bodyJump=Math.Max(bodyJump,delta);
                    }
                    carries++;
                }
                var target=b.Target;double start=b.Fraction;var stamp=b.Time;
                double last=initial[0];
                for(int n=0;n<=200;n++){
                    double t=start+n*.004;b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=stamp+b.Elapsed;
                    double leg=room.LegProgress(b),turns=room.StrokeTurns(b,leg);
                    m.Sample(b,b.ObservationTime,room.GoingLeft(b));room.PlaceFeet(m,.94);
                    b.Attention.Soles.Observe(b,m);
                    if(n>0&&turns<=last||m.Progress>phase+1e-9||m.Feet.Any(f=>f.Load!=0||f.RemoteWeight!=0||
                        leg>=FlightPath.OpenWing&&f.ReleasedCurve!=0)||Enumerable.Range(0,24).Any(i=>b.Attention.Soles.Signal(i/12,i/3%4,i%3)!=0))
                        throw new Exception("Desteksiz parmak yüklendi veya kanat geriye döndü · "+phase+" / "+n);
                    last=turns;
                }
                if(b.Seed!=seed||b.Mind.Intention!=intent||b.Target!=target||b.Action!=Act.Ucuyor||
                    b.Mind.Travel.Touchdowns.Any(map=>map.Contacts!=0||map.Closures!=0))
                    throw new Exception("Yarım konma yeni hedef ya da öğrenilmiş kavrama üretti");
                open++;
            }
            Console.WriteLine("    Yarım konma · gövde {0:F6}, kanat {1:F6}, parmak {2:F6} piksel",bodyJump,wingJump,toeJump);
            Check(carries==18&&bodyJump<.01&&wingJump<.01&&toeJump<.01,
                "18 engellenmiş konmada aynı fizik anında gövde, altı kanat bölgesi ve pençeler yer değiştirmiyor");
            Check(open==22,"22 kesintide parmak duruşu ağırlık veya kavrama öğretmiyor, kanat devri ileri gidiyor");
        }

        static void UnsupportedTravelChecks(){
            int paths=0;double peak=0,change=0;
            foreach(int direction in new[]{-1,1})foreach(double phase in new[]{.88,.925,.96,1.0}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(direction,out scene,out branch);var room=b.Room;
                PoseAt(b,.6);FlightFrame(b,scene);var goal=room.FlightGoal(b);
                room.Peer=new NeighbourHabitat{Session="edge",Body=Rect.Empty,
                    Fixtures=new[]{new Rect(goal.X-58,goal.Y-5,116,22)}};
                PoseAt(b,phase);var origin=FlightFrame(b,scene);
                if(!room.Blocked||room.Touchdown)throw new Exception("Geçitte gerçek engel bekleniyordu");
                // Remove the test solids to isolate the re-entry acceleration.
                room.Nest=room.Peer=null;room.CheckSupport(b);
                double start=b.Fraction;var stamp=b.Time;
                b.Elapsed=1;double seconds=1/room.LegProgress(b);
                var end=room.FlightGoal(b);double dx=end.X-origin.X;
                var rect=new Rect(origin-new Vector(10,30),new Size(20,30));
                Func<double,double> travel=u=>{
                    double time=start+seconds*u*FlightPath.Contact;
                    b.Elapsed=(int)time;b.Fraction=time-b.Elapsed;b.Time=stamp+b.Elapsed;
                    room.Layout(rect,origin);
                    return room.Position(b,rect).X/dx;
                };
                const int steps=600;
                double prior=travel(0);
                for(int i=1;i<=steps;i++){
                    double next=travel(i/(double)steps);
                    if(!(next>prior)||room.Blocked||i==steps/2&&!Near(next,.5)||
                        i<=steps/2&&(next-prior)*steps>1.50001)
                        throw new Exception("Yeniden açılırken yol durdu veya orta noktayı atladı");
                    peak=Math.Max(peak,(next-prior)*steps);prior=next;
                }
                if(!Near(prior,1)||!Near(travel(1.00001),1)||!room.Touchdown)throw new Exception("Yeni dala temas eksik");
                foreach(double t in new[]{1.0/3,.5}){
                    double x=travel(t);
                    Func<double,double> accel=h=>(2*x-5*travel(t+h)+4*travel(t+2*h)-travel(t+3*h))/(h*h);
                    change=Math.Max(change,Math.Abs(accel(-.0001)-accel(.0001)));
                }
                if(phase==1&&travel(.01)>1.1e-6)throw new Exception("Katlı kanatla itiş üretildi");
                paths++;
            }
            // The unmodified braking polynomial peaks at t=.60 with speed 1.536.
            Check(paths==8&&peak<=1.53601&&change<.001,
                "Katlı kanadın açılışında sekiz yolda ivme birleşiyor, hız sınırı, yol ortası ve varış korunuyor");
        }

        static void TailLoadChecks(){
            var view=new Viewport3D{Camera=new OrthographicCamera(new Point3D(0,0,6),
                new Vector3D(0,0,-1),new Vector3D(0,1,0),4)};
            var visual=new ModelVisual3D();view.Children.Add(visual);ArrangeView(view,400,320);
            var camera=visual.TransformToAncestor(view);int links=0,settled=0;int panels=0;
            foreach(bool lateral in new[]{false,true})foreach(double spread in new[]{0.0,.38,.96}){
                var m=new BirdMotion{Spread=spread,Brake=.93};var tail=new TailFeathers();
                tail.Pose(m,Matrix3D.Identity);
                var mesh=(MeshGeometry3D)tail.Model.Geometry;
                var matrix=Matrix3D.Identity;
                if(lateral)matrix.Rotate(new Quaternion(new Vector3D(0,1,0),90));
                Action validate=()=>{
                    if(!tail.Projected)throw new Exception("Kuyruk izdüşümü eksik");
                    var positions=mesh.Positions;var viewPlane=new BodyProjection.Plane(camera,matrix);
                    for(int i=0;i<tail.Panels.Length;i++){
                        var expected=Rect.Empty;int start=(i/12)*65+(i%12)*5;
                        for(int j=0;j<10;j++)expected.Union(viewPlane.Project(positions[start+j]));
                        var drawn=tail.Panels[i];
                        if((expected.TopLeft-drawn.TopLeft).Length>1e-8||(expected.BottomRight-drawn.BottomRight).Length>1e-8)
                            throw new Exception("Çizilmeyen deneme teleği yük taşıdı");
                        panels++;
                    }
                };
                Func<Rect,double> edge=rect=>lateral?-rect.Left:rect.Bottom;
                Func<double> bound=()=>{
                    var p=new BodyProjection(camera);p.Add(mesh,matrix,BodyProjection.Tail);
                    return edge(p.Parts[BodyProjection.Tail]);
                };
                double initial=bound();var free=mesh.Positions.ToArray();
                Func<Rect[],int,bool> fit=(parts,first)=>first==BodyProjection.Tail&&edge(parts[first])<=initial-1;
                tail.Fit(100,camera,matrix,fit);validate();
                tail.Fit(100.0001,camera,matrix,fit);
                tail.Fit(100.05,camera,matrix,(parts,part)=>edge(parts[part])<=initial-15);validate();
                if(tail.Flexed||!mesh.Positions.SequenceEqual(free))
                    throw new Exception("Ulaşılamayan açıklık kuyruğu büküp engeli gizledi");
                tail.Fit(100.10,camera,matrix,fit);validate();
                double held=bound();var loaded=mesh.Positions.ToArray();
                if(!tail.Flexed||initial-held<1||initial-held>1.01||(loaded[62].Y>free[62].Y)==lateral)
                    throw new Exception("Kuyruk telekleri yüzeyden ayrılmadı");
                for(int j=0;j<free.Length;j++){
                    int row=j%65/5;
                    if(row<=4&&free[j]!=loaded[j])throw new Exception("Tüy kökü yer değiştirdi");
                    if(row==0)continue;
                    if(Math.Abs((free[j]-free[j-5]).Length-(loaded[j]-loaded[j-5]).Length)>1e-12)
                        throw new Exception("Telek temasta uzadı");
                    links++;
                }
                foreach(double old in new[]{100.10,100.02,double.NaN,double.PositiveInfinity}){
                    tail.Fit(old,camera,matrix,null);validate();
                    if(!loaded.SequenceEqual(mesh.Positions))throw new Exception("Tekrar çizimi teleği gevşetti");
                }
                tail.Fit(100.13,camera,matrix,null);validate();
                double partial=bound();
                for(int k=1;k<=25;k++)tail.Fit(100.13+k*.04,camera,matrix,null);
                validate();
                if(!tail.Flexed&&held<partial&&partial<initial&&mesh.Positions.SequenceEqual(free))settled++;
            }
            Check(links==4320,"Kuyrukta iki bükülme yönü ve üç açıklıkta 4.320 bağın uzunluğu ve telek kökleri korunuyor");
            Check(panels==7776,"7.776 telek kesiti yük, başarısız esneme, tekrar ve gevşemede çizilen ağla örtüşüyor");
            Check(settled==6,"Altı kuyruk temasında eski kare ek süre vermiyor, yük kalkınca telekler ilk biçimine dönüyor");
        }

        static void TailPressureChecks(){
            var view=new Viewport3D{Camera=new OrthographicCamera(new Point3D(0,0,6),
                new Vector3D(0,0,-1),new Vector3D(0,1,0),4)};
            var visual=new ModelVisual3D();view.Children.Add(visual);ArrangeView(view,400,320);
            var camera=visual.TransformToAncestor(view);int saturated=0,restored=0;
            foreach(bool lateral in new[]{false,true})foreach(double spread in new[]{0.0,.38,.96}){
                var tail=new TailFeathers();
                tail.Pose(new BirdMotion{Spread=spread,Brake=.93},Matrix3D.Identity);
                var mesh=(MeshGeometry3D)tail.Model.Geometry;var rest=mesh.Positions.ToArray();
                var matrix=Matrix3D.Identity;
                if(lateral)matrix.Rotate(new Quaternion(new Vector3D(0,1,0),90));
                Func<Rect,double> edge=rect=>lateral?-rect.Left:rect.Bottom;
                Func<double> current=()=>{
                    var p=new BodyProjection(camera);p.Add(mesh,matrix,BodyProjection.Tail);
                    return edge(p.Parts[BodyProjection.Tail]);
                };
                double free=current(),line=free-1;
                Func<Rect[],int,bool> fit=(parts,first)=>{
                    double overlap=edge(parts[first])-line;
                    if(overlap>0)tail.Load.Overlap=overlap;
                    return overlap<=0;
                };
                tail.Fit(20,camera,matrix,fit);
                tail.Fit(20.05,camera,matrix,fit);
                var previous=mesh.Positions.ToArray();
                if(current()>line||previous[5]!=rest[5])throw new Exception("Hafif yükte kuyruk tabanı oynadı");
                line=free-25;double t=20.05;
                foreach(double step in new[]{.025,.011,.077,.037}){
                    t+=step;tail.Fit(t,camera,matrix,fit);
                    var shape=mesh.Positions.ToArray();
                    for(int i=0;i<shape.Length;i++){
                        if(i%65<5){
                            if(shape[i]!=rest[i])throw new Exception("Telek gövdeden ayrıldı");
                            continue;
                        }
                        var start=rest[i]-rest[i-5];var now=shape[i]-shape[i-5];
                        if(Math.Abs(now.Length-start.Length)>1e-12||Vector3D.AngleBetween(now,start)>12.000001||
                            Vector3D.AngleBetween(now,previous[i]-previous[i-5])>180*Math.Min(step,.05)+.000001)
                            throw new Exception("Kuyruk tabanı ile telek ortak eklem sınırını aştı");
                    }
                    previous=shape;
                }
                double compressed=current();
                if(compressed>line&&compressed<free-5&&previous[5]!=rest[5])saturated++;
                foreach(double old in new[]{t,t-.05,double.NaN,double.PositiveInfinity}){
                    tail.Fit(old,camera,matrix,null);
                    if(!previous.SequenceEqual(mesh.Positions))throw new Exception("Eski örnek kuyruğa ek hareket verdi");
                }
                for(int n=1;n<=24;n++)tail.Fit(t+.04*n,camera,matrix,null);
                if(!tail.Flexed&&rest.SequenceEqual(mesh.Positions))restored++;
            }
            Check(saturated==6,"Altı aşırı yükte kuyruk tabanı esniyor, kökler ve telek boyları korunuyor, kalan bası görünür");
            Check(restored==6,"Taban ve telek ortak açı ve hız sınırında kalıyor, baskı kalkınca yüksüz şekil geri geliyor");
        }

        static void TailTransferChecks(){
            var view=new Viewport3D{Camera=new OrthographicCamera(new Point3D(0,0,6),
                new Vector3D(0,0,-1),new Vector3D(0,1,0),4)};
            var visual=new ModelVisual3D();view.Children.Add(visual);ArrangeView(view,400,320);
            var camera=visual.TransformToAncestor(view);int relieved=0,repeated=0,loaded=0;
            foreach(bool lateral in new[]{false,true})foreach(double spread in new[]{.08,.51,.89})
            foreach(int hz in new[]{31,59,113}){
                var tail=new TailFeathers();
                var motion=new BirdMotion{Spread=spread,Brake=.89};
                var matrix=Matrix3D.Identity;
                if(lateral)matrix.Rotate(new Quaternion(new Vector3D(0,1,0),90));
                tail.Pose(motion,Matrix3D.Identity);
                var mesh=(MeshGeometry3D)tail.Model.Geometry;
                Func<Rect,double> edge=rect=>lateral?-rect.Left:rect.Bottom;
                Func<double> current=()=>{
                    var p=new BodyProjection(camera);p.Add(mesh,matrix,BodyProjection.Tail);
                    return edge(p.Parts[BodyProjection.Tail]);
                };
                double free=current(),line=free-2.9;
                var rest=mesh.Positions.ToArray();int samples=0;
                Func<Rect[],int,bool> fit=(parts,first)=>{
                    samples++;
                    double gap=edge(parts[first])-line;
                    if(gap>0)tail.Load.Overlap=gap;
                    return gap<=0;
                };
                // First load only the tips. The next surface is reachable
                // only if the shafts can give some angle back to the base.
                tail.Fit(12,camera,matrix,fit);tail.Fit(12.05,camera,matrix,fit);
                if(current()>line||mesh.Positions[5]!=rest[5])throw new Exception("İlk yük telek ucunda taşınmadı");
                var previous=mesh.Positions.ToArray();
                line=free-10;bool clear=false;
                for(int n=1;n<=12;n++){
                    double t=12.05+n/(double)hz;
                    tail.Pose(motion,Matrix3D.Identity);tail.Fit(t,camera,matrix,fit);
                    var shape=mesh.Positions.ToArray();
                    for(int i=0;i<shape.Length;i++){
                        if(i%65<5){
                            if(shape[i]!=rest[i])throw new Exception("Yük aktarırken telek kökü ayrıldı");
                            continue;
                        }
                        var link=shape[i]-shape[i-5];var original=rest[i]-rest[i-5];
                        if(Math.Abs(link.Length-original.Length)>1e-12||Vector3D.AngleBetween(link,original)>12.000001||
                            Vector3D.AngleBetween(link,previous[i]-previous[i-5])>180.0/hz+.000001)
                            throw new Exception("Kuyruk yük aktarırken açı veya hız sınırını aştı");
                    }
                    double gap=current()-line;
                    if(clear&&gap>0)throw new Exception("Sabit yüzeye yeniden girildi");
                    clear=gap<=0;
                    bool matches=clear?double.IsNaN(tail.Load.Overlap):Math.Abs(tail.Load.Overlap-gap)<1e-8;
                    if(!matches)throw new Exception("Kuyruk yükü son çizilen yüzeyden farklı");
                    int before=samples;tail.Fit(t,camera,matrix,fit);
                    if(before==samples&&shape.SequenceEqual(mesh.Positions))repeated++;
                    previous=shape;
                }
                if(clear&&free-current()<10.05&&previous[5]!=rest[5])relieved++;
                line=free-28;tail.Fit(13,camera,matrix,fit);
                if(current()>line&&Math.Abs(tail.Load.Overlap-(current()-line))<1e-8)loaded++;
            }
            Check(relieved==18,"Uçtan tabana aktarılan yük 18 duruşta ek hız veya açı kullanmadan yüzeyi açıyor");
            Check(repeated==216,"216 yeniden çizimde kuyruk aynı yüke ikinci kez tepki vermiyor");
            Check(loaded==18,"Ulaşılamayan yüzeyde kalan yük yalnızca çizilen teleklerden ölçülüyor");
        }

        static void TailIntervalChecks(){
            int clear=0,stopped=0,brief=0;
            var old=new Point[TailFeathers.VertexCount];var next=new Point[TailFeathers.VertexCount];
            foreach(double scale in new[]{.7,1.0,1.6})foreach(int panel in new[]{0,57,TailFeathers.PanelCount-1}){
                int first=TailFeathers.PanelStart(panel);const int stride=TailFeathers.Stride;
                var origin=new Point(-311.625,157.875);
                Func<double,double,Point> p=(x,y)=>origin+new Vector(x,y)*scale;
                for(int j=0;j<stride;j++){
                    double dx=j*.01;
                    old[first+j]=p(-3+dx,-1);old[first+j+stride]=p(-2+dx,3);
                    next[first+j]=p(11+dx,7);next[first+j+stride]=p(12+dx,-5);
                }
                // The whole-frame hull covers both squares. During the
                // actual passage the first row clears the gap and crosses the second.
                var gap=new Rect(p(-.1,-.1),p(.1,.1));
                var touch=new Rect(p(-.1,.61),p(.1,.81));
                var zero=new Vector();
                if(RoomTravel.ClearTailPanel(panel,old,next,zero,gap)&&
                   RoomTravel.ClearTailPanel(panel,next,old,zero,gap))clear++;
                if(!RoomTravel.ClearTailPanel(panel,old,next,zero,touch)&&
                   !RoomTravel.ClearTailPanel(panel,next,old,zero,touch))stopped++;
                // Contact near t=.505 is absent at both .50 and .51.
                for(int j=0;j<stride;j++){
                    double x=-5.05+j*.0015;
                    old[first+j]=p(x,-.5);old[first+j+stride]=p(x,.5);
                }
                var thin=new Rect(p(-.005,-.015),p(.005,.015));
                if(!RoomTravel.ClearTailPanel(panel,old,old,new Vector(10*scale,0),thin))brief++;
            }
            Check(clear==9&&stopped==9,"Üç ölçekte dönen teleğin boşluğu ve gerçek ara teması iki yönde ayrılıyor");
            Check(brief==9,"Dokuz kısa telek teması yüzde birlik iki örneğin arasında da korunuyor");
        }

        static void TailSweepChecks(){
            int clear=0,stopped=0,rounded=0,guarded=0;
            foreach(double scale in new[]{.8,1.0,1.5})for(int kind=0;kind<5;kind++){
                AviaryScene scene;NeighbourHabitat landing;
                var b=RoomSubject(1,out scene,out landing);var room=b.Room;
                PoseAt(b,.5);var axis=FlightFrame(b,scene);
                var home=axis-new Vector(.4,0);
                var probe=new TailFeathers.Trial();
                var regions=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                var trial=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                // Each sloped strip is narrow, although its box is almost square.
                Func<double,Rect> place=offset=>{
                    for(int i=0;i<probe.Vertices.Length;i++){
                        double px=offset+2*(i%5);
                        probe.Vertices[i]=new Point(px,px+.1*((i%65/5)%2));
                    }
                    var box=new Rect(offset,offset,8,8.1);
                    for(int j=0;j<probe.Panels.Length;j++)probe.Panels[j]=box;
                    trial[BodyProjection.Tail]=box;
                    var screen=new Rect(home+(Vector)box.TopLeft*scale,home+(Vector)box.BottomRight*scale);
                    regions[BodyProjection.Tail]=screen;
                    room.Layout(screen,home,regions);
                    return screen;
                };
                var initial=place(0);
                room.LayoutTail(probe.Panels,new Point(),scale,probe.Vertices);
                room.Position(b,initial);
                double x=axis.X+(kind==2?10:13)*scale;
                double y=axis.Y+(kind==1?13:kind==2?13+.1+.12/scale:8)*scale;
                double w=3*scale;
                var outline=PeerSilhouette.Project(new WireScene{
                    Vertices=new[]{new Point3D(x,y,0),new Point3D(x+w,y,0),
                        new Point3D(x+w,y+w,0),new Point3D(x,y+w,0)},
                    Group=new byte[]{1,1,1,1},Indices=new[]{0,1,2,0,2,3}});
                room.Peer=new NeighbourHabitat{Session="sweep",Outline=outline,Body=outline.Bounds};
                var end=place(16);
                if(kind==3)probe.Vertices[0]=new Point(31,31);
                if(kind==4)probe.Vertices[0]=new Point(double.NaN,16);
                var grip=scene.Support(Place.Tunek);
                var accepts=room.WingTest(b,new Point(),(grip-scene.Support(Place.Suluk)).Length/scale,
                    (Point)((grip-home)/scale),probe);
                if(accepts==null||accepts(trial,BodyProjection.Tail)!=(kind==0))
                    throw new Exception("Telek yüzlerinin geçişi yanlış değerlendirildi · "+kind+" / "+scale);
                room.LayoutTail(probe.Panels,new Point(),scale,probe.Vertices);
                var shift=room.Position(b,end);
                if(kind==0&&!room.Blocked&&(home+shift-axis).Length<1e-6)clear++;
                if(kind==1&&room.Blocked)stopped++;
                if(kind==2&&room.Blocked)rounded++;
                if(kind>=3&&room.Blocked)guarded++;
            }
            var strip=new Point[TailFeathers.VertexCount];
            int last=TailFeathers.PanelCount-1;
            int first=TailFeathers.PanelStart(last);
            for(int j=0;j<TailFeathers.Stride;j++){
                strip[first+j]=new Point(j,0);
                strip[first+j+TailFeathers.Stride]=new Point(j,1);
            }
            var edge=new Rect(3.75,-1,1,3);
            Check(RoomTravel.ClearTailPanel(last,strip,strip,new Vector(-1,0),edge)&&
                !RoomTravel.ClearTailPanel(last,strip,strip,new Vector(6,0),edge),
                "Son teleğin üstüne gelen yüzeyden aynı yana çıkış serbest, karşıya geçiş engelli");
            Check(clear==3&&stopped==3&&rounded==3,"Üç ölçekte eğik teleğin boş köşesi serbest, gerçek ve yuvarlanmış ara geçişler katı");
            Check(guarded==6,"Altı geçersiz veya uyumsuz telek ölçümünde önceki kesit koruması sürüyor");
        }

        static void TailPanelChecks(){
            int clear=0,stopped=0,rounded=0,guarded=0;
            foreach(double scale in new[]{.8,1.0,1.5})for(int kind=0;kind<5;kind++){
                AviaryScene scene;NeighbourHabitat landing;
                var b=RoomSubject(1,out scene,out landing);var room=b.Room;
                PoseAt(b,.5);var axis=FlightFrame(b,scene);
                var home=axis-new Vector(.4,0);
                var coarse=new Rect(home,new Size(36*scale,36*scale));
                var regions=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                regions[BodyProjection.Tail]=coarse;
                var probe=new TailFeathers.Trial();var local=probe.Panels;
                for(int p=0;p<local.Length;p++)local[p]=new Rect(32,32,4,4);
                local[0]=local[1]=new Rect(0,0,4,4);
                room.Layout(coarse,home,regions);room.LayoutTail(local,new Point(),scale);
                room.Position(b,coarse);
                // The gap, a sweep with both endpoints clear, a rounded-only
                // contact, a missing projection and a stale one, respectively.
                double x=kind==2?axis.X-3.2:axis.X+12*scale,y=axis.Y;
                var outline=PeerSilhouette.Project(new WireScene{
                    Vertices=new[]{new Point3D(x,y,0),new Point3D(x+3,y,0),
                        new Point3D(x+3,y+3,0),new Point3D(x,y+3,0)},
                    Group=new byte[]{1,1,1,1},Indices=new[]{0,1,2,0,2,3}});
                room.Peer=new NeighbourHabitat{Session="edge",Outline=outline,Body=outline.Bounds};
                if(kind==1)local[1]=new Rect(24,0,4,4);
                if(kind==4)local[2]=new Rect(52,0,4,4);
                var grip=scene.Support(Place.Tunek);
                var accepts=room.WingTest(b,new Point(),(grip-scene.Support(Place.Suluk)).Length/scale,
                    (Point)((grip-home)/scale),kind==3?null:probe);
                var trial=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                trial[BodyProjection.Tail]=new Rect(0,0,36,36);
                if(accepts==null||accepts(trial,BodyProjection.Tail)!=(kind==0))
                    throw new Exception("Telek esneme denemesi yanlış sınır kullandı · "+kind+" / "+scale);
                if((probe.Overlap>0)!=(kind==2))
                    throw new Exception("Süpürme ile çizilmiş telek teması ayırt edilemedi");
                room.Layout(coarse,home,regions);
                if(kind!=3)room.LayoutTail(local,new Point(),scale);
                var offset=room.Position(b,coarse);
                if(kind==0&&!room.Blocked&&(home+offset-axis).Length<1e-6)clear++;
                if(kind==1&&room.Blocked&&home.X+Math.Round(offset.X)+28*scale<=x+1e-6)stopped++;
                if(kind==2&&room.Blocked&&home.X+Math.Round(offset.X)>=x+3)rounded++;
                if(kind>=3&&room.Blocked)guarded++;
            }
            Check(clear==3&&stopped==3&&rounded==3&&guarded==6,
                "Üç ölçekte boş kuyruk köşesi serbest, geçiş ve piksel teması katı, eksik veya eski kesit korumalı");
        }

        static void TailClearanceChecks(){
            int frames=0;
            foreach(int direction in new[]{-1,1})foreach(int hz in new[]{24,60,90})
            foreach(double phase in new[]{.974,1.0}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(direction,out scene,out branch);var room=b.Room;
                branch.Radius=6;
                foreach(double p in new[]{.5,.68,.74}){PoseAt(b,p);FlightFrame(b,scene);}
                var goal=room.FlightGoal(b);
                var edge=new Rect(goal.X-58,goal.Y-5,116,22);
                room.Peer=new NeighbourHabitat{Session="block",Body=Rect.Empty,Fixtures=new[]{edge}};
                PoseAt(b,phase);
                var point=FlightFrame(b,scene);
                if(!room.Blocked||room.Touchdown)throw new Exception("Kapalı iniş yüzeyi katı kalmadı");
                Func<Rect> tail=()=>scene.ContactParts()[BodyProjection.Tail];
                var before=Shift(tail(),point-scene.GroundBelowFeet());
                room.Nest=null;room.CheckSupport(b);
                var target=b.Target;int seed=b.Seed;var intent=b.Mind.Intention;
                double start=b.Fraction;var stamp=b.Time;
                for(int k=0;k<=hz*.65;k++){
                    double t=start+k/(double)hz;b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=stamp+b.Elapsed;
                    var actual=FlightFrame(b,scene);var delta=actual-scene.GroundBelowFeet();
                    var next=Shift(tail(),delta);var rounded=Shift(tail(),new Vector(Math.Round(delta.X),Math.Round(delta.Y)));
                    if(room.Blocked||NeighbourHabitat.Blocks(before,next,edge)||NeighbourHabitat.Blocks(before,rounded,edge)||
                        scene.ContactParts().Any(part=>NeighbourHabitat.Penetrates(Shift(part,delta),edge)))
                        throw new Exception("Telek kenardan geçerken gövde düzeltmesi veya örtüşme · "+direction+" / "+hz+" / "+k);
                    before=next;frames++;
                }
                if(b.Seed!=seed||b.Mind.Intention!=intent||b.Target!=target||b.Action!=Act.Ucuyor)
                    throw new Exception("Temas hesabı niyeti veya uçuş hedefini değiştirdi");
            }
            Check(frames==460,"460 karede kuyruk teması gövdeyi sıçratmıyor, gerçek ve yuvarlanmış telek sınırları yüzeyi aşmıyor");
        }

        static void FreeLegChecks(){
            int paths=0;
            foreach(double scale in new[]{65.0,100,178})foreach(bool reverse in new[]{false,true}){
                var spring=new LegCompliance();
                var lower=new Rect(0,0,10,.22*scale);
                var higher=new Rect(12,0,10,.16*scale);
                double line=.185*scale;
                Func<Rect[],int,bool> fits=(regions,i)=>i==BodyProjection.Feet&&regions[i].Bottom<=line;
                Action<double> read=t=>spring.Fit(t,1,scale,.17,.17,reverse?higher:lower,reverse?lower:higher,fits);
                read(100);read(100.001);
                if(spring.Left!=0||spring.Right!=0)throw new Exception("Yetersiz sürede eklem engeli gizledi");
                read(100.05);
                double held=spring.Left+spring.Right;
                if(held<.035||held>.0351||(reverse?spring.Left:spring.Right)!=0)
                    throw new Exception("Yüksek ayak alçak ayakla birlikte itildi");
                line=lower.Bottom+1;
                foreach(double old in new[]{100.05,100.02,double.NaN,double.NegativeInfinity})read(old);
                if(spring.Left+spring.Right!=held)throw new Exception("Eski çizim bacağı gevşetti");
                read(100.07);
                if(!(spring.Left+spring.Right>0&&spring.Left+spring.Right<held))
                    throw new Exception("Boşalan ayak tek karede geri sıçradı");
                for(int n=1;n<=24;n++)read(100.07+.04*n);
                line=.10*scale;
                spring.Fit(102,1,scale,.04,.04,lower,higher,fits);
                if(spring.Left==0&&spring.Right==0)paths++;
            }
            Check(paths==6,"Altı yükte boş bacaklar ayrı esniyor, tekrarlı okumada süre eklenmiyor ve aşırı bası gizlenmiyor");
        }

        static void LegLimitChecks(){
            int held=0,isolated=0,released=0;
            foreach(double scale in new[]{65.0,100,178})foreach(bool reverse in new[]{false,true}){
                var spring=new LegCompliance();
                var lower=new Rect(0,0,10,.22*scale);
                var higher=new Rect(12,0,10,.14*scale);
                double line=.192*scale;
                bool side=false;
                Func<Rect[],int,bool> fits=(regions,i)=>!side&&i==BodyProjection.Feet&&regions[i].Bottom<=line;
                Action<double> read=t=>spring.Fit(t,1,scale,.094,.094,reverse?higher:lower,reverse?lower:higher,fits);
                Func<double> low=()=>reverse?spring.Right:spring.Left;
                Func<double> high=()=>reverse?spring.Left:spring.Right;
                read(10);read(10.04);
                double first=low();
                if(first<.028||first>.0281||high()!=0)throw new Exception("İlk esneme yanlış ayakta");
                line=.115*scale;read(10.06);
                if(!Near(low()-first,.02*FootPose.LegLink/.11)||high()!=0)
                    throw new Exception("Temas eklem hızını aşınca ayak ters yönde açıldı");
                read(10.10);read(10.12);
                double limit=.094-FootPose.DigitRadius;
                if(Near(low(),limit)&&high()==0&&lower.Bottom-low()*scale>line)held++;
                foreach(double old in new[]{10.12,10.05,double.NaN,double.PositiveInfinity})read(old);
                read(10.14);
                if(!Near(low(),limit))throw new Exception("Tekrar çizimi basıyı değiştirdi");
                var swap=lower;lower=higher;higher=swap;read(10.16);
                if(low()<limit&&high()==0)isolated++;
                swap=lower;lower=higher;higher=swap;
                foreach(int loss in new[]{0,1,2,3}){
                    spring.Reset();line=.192*scale;read(20);read(20.04);
                    double initial=low();line=.115*scale;
                    if(loss==0){side=true;read(20.06);side=false;}
                    if(loss==1)read(20.16);
                    if(loss==2)spring.Fit(20.06,1,scale,.094,.094,Rect.Empty,Rect.Empty,null);
                    if(loss==3)spring.Reset();
                    read(loss==1?20.18:20.08);
                    if(low()<initial&&high()==0)released++;
                }
            }
            Check(held==6&&isolated==6,"Altı yükte eklem sınırında kalan bası görünür ve bir ayağın esnemesi diğerine aktarılmaz");
            Check(released==24,"24 kesintide yan engel, süre boşluğu, eksik geometri ve sıfırlama eski basıyı taşımıyor");
        }

        static PeerSilhouette MovingContour(Point centre){
            const int count=32;
            var wire=new WireScene{Vertices=new Point3D[count+1],Group=Enumerable.Repeat((byte)1,count+1).ToArray(),
                Indices=new int[3*count]};
            wire.Vertices[0]=new Point3D(centre.X,centre.Y,0);
            for(int i=0;i<count;i++){
                double a=i*(Math.PI*2/count);
                wire.Vertices[i+1]=new Point3D(centre.X+45*Math.Cos(a),centre.Y+39*Math.Sin(a),0);
                wire.Indices[i*3+1]=i+1;wire.Indices[i*3+2]=1+(i+1)%count;
            }
            return PeerSilhouette.Project(wire);
        }
        // Keep the free path fixed. Only the measured silhouette changes
        // between two poses, including the actual whole-pixel projection.
        static void ContourPressureChecks(){
            int sideways=0,vertical=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{16,29,53})
            foreach(int depth in new[]{9,16,24})foreach(int face in new[]{0,-1,1}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Time=1000;
                var home=new Point(-1150,160);
                var body=new Rect(home.X-9,home.Y-8,18,16);
                room.SetAnchor(Place.Tunek,home);room.Layout(body,home);room.Position(b,body);
                var branch=new NeighbourHabitat{Session="wood",Left=home+new Vector(side*780-30,0),
                    Right=home+new Vector(side*780+30,0),Scale=1,Body=Rect.Empty};
                room.Nest=branch;
                room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(!room.ChooseOutside(b,0))throw new Exception("Test dalı bulunamadı");
                b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                PoseAt(b,.36);room.Layout(body,home);var before=room.Position(b,body);
                var centre=home+before+(face==0?new Vector(side*(54-depth),0):new Vector(0,face*(47-depth)));
                var outline=MovingContour(centre);
                room.Peer=new NeighbourHabitat{Session="new",Body=outline.Bounds,Outline=outline};
                PoseAt(b,.36+1.0/(hz*b.Duration));room.Layout(body,home);
                var shift=room.Position(b,body);var delta=shift-before;
                var shown=new Vector(Math.Round(shift.X),Math.Round(shift.Y));
                if(!room.Blocked||room.Touchdown||outline.Strips.Any(s=>
                    NeighbourHabitat.Penetrates(Shift(body,shift),s)||NeighbourHabitat.Penetrates(Shift(body,shown),s)))
                    throw new Exception("İç kesit yüzey sayıldı veya gövde örtüşmesi kaldı");
                if(face==0){
                    if(!Near(delta.Y,0)||Math.Abs(delta.X+side*depth)>.500001)
                        throw new Exception("Yatay baskı dikey itkiye dönüştü");
                    sideways++;
                }else{
                    if(Math.Abs(delta.Y+face*depth)>.500001||side*delta.X<=0)
                        throw new Exception("Dikey basınçta dış sınır veya teğet hareket kayboldu");
                    vertical++;
                }
                if((room.Position(b,body)-shift).Length>.00001||!room.Blocked||
                    seed!=b.Seed||goal!=room.FlightGoal(b)||intent!=b.Mind.Intention)
                    throw new Exception("Aynı yüzey yeniden itki veya niyet üretti");
            }
            Check(sideways==18,"18 yan temasta siluetin iç kesitleri gövdeye dikey itki vermiyor");
            Check(vertical==36,"36 alt ve üst temasta kesirli ve tam piksel sınırlarıyla teğet hareket korunuyor");
        }

        static void AirborneContourChecks(){
            int poses=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{19,41})foreach(double q in new[]{.30,.53}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(side,out scene,out branch);var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                double dt=1.0/(hz*b.Duration);
                PoseAt(b,q-dt);FlightFrame(b,scene);
                PoseAt(b,q);var before=FlightFrame(b,scene);
                var trunk=Shift(scene.ContactParts()[0],before-scene.GroundBelowFeet());
                var outline=MovingContour(new Point(trunk.Left+.5*trunk.Width,trunk.Top-39+9.3));
                room.Peer=new NeighbourHabitat{Session="above",Body=outline.Bounds,Outline=outline};
                PoseAt(b,q+dt);var point=FlightFrame(b,scene);
                var shift=point-scene.GroundBelowFeet();
                var pixel=new Vector(Math.Round(shift.X),Math.Round(shift.Y));
                var parts=scene.ContactParts();
                var change=Shift(parts[0],shift).Top-trunk.Top;
                if(change<=0||change>=trunk.Height*.5||!room.Blocked||room.Touchdown)
                    throw new Exception("Üstten gelen baskı gövdeyi siluetin öbür tarafına sıçrattı");
                foreach(var part in parts.Where((p,i)=>i!=BodyProjection.Tail).Concat(scene.TailPanels).Where(p=>!p.IsEmpty))
                    foreach(var strip in outline.Strips)
                        if(NeighbourHabitat.Penetrates(Shift(part,shift),strip)||NeighbourHabitat.Penetrates(Shift(part,pixel),strip))
                            throw new Exception("Siluet içinde gövde veya kuyruk kaldı");
                if((room.Position(b,scene.BirdBounds())-shift).Length>.00001||
                    seed!=b.Seed||goal!=room.FlightGoal(b)||intent!=b.Mind.Intention||b.Action!=Act.Ucuyor)
                    throw new Exception("Yük tekrarında konum, hedef veya eylem değişti");
                poses++;
            }
            Check(poses==8,"Sekiz uçuş pozunda aynı siluetin kesitleri gövde ve kuyrukta çelişen itki üretmiyor");
        }

        // A constrained frame need not have a feasible way out. Repeating
        // that very frame is not a second collision. A new measurement
        // must still reach the solver, even at the same clock reading.
        static void ContourReplayChecks(){
            int cases=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{19,41})foreach(double q in new[]{.30,.53,.77}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(side,out scene,out branch);var room=b.Room;
                double dt=1.0/(hz*b.Duration);
                PoseAt(b,q-dt);FlightFrame(b,scene);
                PoseAt(b,q);var before=FlightFrame(b,scene);
                var trunk=Shift(scene.ContactParts()[0],before-scene.GroundBelowFeet());
                var outline=MovingContour(new Point(trunk.Left+.5*trunk.Width,trunk.Top-39+2.1));
                room.Peer=new NeighbourHabitat{Session="new",Body=outline.Bounds,Outline=outline};
                PoseAt(b,q+dt);var point=FlightFrame(b,scene);
                var position=point-scene.GroundBelowFeet();
                var bounds=scene.BirdBounds();
                for(int i=0;i<3;i++)
                    if(!room.Blocked||room.Touchdown||(room.Position(b,bounds)-position).Length>.00001)
                        throw new Exception("Aynı uçuş karesi ikinci bir itki üretti");
                room.Peer=null;
                room.Position(b,bounds);
                if(room.Blocked)throw new Exception("Kaldırılan yüzey aynı anda yük taşımaya devam etti");
                cases++;
            }
            Check(cases==12,"12 sıkışık uçuş pozunda aynı kare yeni itki üretmiyor, yüzey değiştiğinde temas yeniden hesaplanıyor");
        }

        // Calibrate the unconstrained translation with the same flight
        // clock. The wall occupies only an empty corner of the head band
        // unless one of the three named surfaces actually crosses its edge.
        static void FlightHeadChecks(){
            var trunk=new[]{(int)ContactSite.Body,(int)ContactSite.LeftWing,(int)ContactSite.RightWing,
                ContactSweep.BodyBands,ContactSweep.BodyBands+1,ContactSweep.BodyBands+2};
            var cranial=new[]{(int)ContactSite.Head,(int)ContactSite.Beak,ContactSweep.Jaw};
            int clear=0,solid=0,guard=0,changed=0;
            foreach(int side in new[]{-1,1}){
                var home=new Point(-1150,160);
                var body=new Rect(home.X-12,130,24,32);
                Func<Bird> launch=()=>{
                    var bird=Fresh();var path=bird.Room;bird.Station=bird.Target=Place.Tunek;
                    path.SetAnchor(Place.Tunek,home);path.SetAnchor(Place.Suluk,home+new Vector(40,0));
                    path.Layout(body,home);path.Position(bird,body);
                    var branch=new NeighbourHabitat{Session="wood",Left=home+new Vector(side*780-30,0),
                        Right=home+new Vector(side*780+30,0),Scale=1,Body=Rect.Empty};
                    path.Nest=branch;
                    path.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                    if(!path.ChooseOutside(bird,0))throw new Exception("Test dalı bulunamadı");
                    bird.Duration=path.Begin(bird,bird.Target,Act.Bakiniyor);bird.Action=Act.Ucuyor;
                    return bird;
                };
                var reference=launch();PoseAt(reference,.44);
                var free=reference.Room.Position(reference,body);
                var wall=new Rect(home+free+new Vector(side>0?20:-32,-35),new Size(12,5));
                var outline=ProjectedWall(wall);
                SlantedHeadChecks(side,home,body,launch,free,trunk,cranial);
                LandingHeadChecks(side,home,body,launch,trunk,cranial);
                foreach(int hz in new[]{19,41})foreach(int probe in cranial)
                for(int mode=0;mode<11;mode++){
                    if(mode==9&&probe!=ContactSweep.Jaw)continue;
                    var b=launch();var room=b.Room;
                    var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                    Func<int,Vector> frame=k=>{
                        PoseAt(b,.44-(k==0?(mode==6?.21:1.0/hz)/b.Duration:0));
                        var patches=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                        Func<double,double,double,double,Rect> piece=(x,y,w,h)=>
                            new Rect(side>0?x+20:-20-x-w,y-35,w,h);
                        foreach(var p in trunk)patches[p]=piece(-35,3,14,20);
                        patches[cranial[0]]=piece(-19,-8,15,16);
                        patches[cranial[1]]=piece(-6,-6,10,4);
                        patches[cranial[2]]=piece(-7,-3,9,2);
                        if(mode==1&&k>0)patches[probe]=piece(-2,1,4,3);
                        if(mode==2)patches[probe]=piece(k==0?-6:22,1,4,3);
                        if(mode==9&&k>0)patches[probe]=piece(-3,1,k==1?4:6,3);
                        if(mode==10){
                            // The old outer band already covers the wall
                            // while the actual patch is still approaching.
                            patches[cranial[0]]=piece(18,-8,4,3);
                            patches[cranial[1]]=piece(54,-7,4,2);
                            patches[cranial[2]]=piece(50,-6,4,2);
                            patches[probe]=piece(k==0?-6:22,-5,4,15);
                        }
                        var head=Rect.Empty;
                        foreach(var p in cranial)head.Union(patches[p]);
                        var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                        parts[0]=Shift(patches[trunk[0]],(Vector)home);
                        parts[BodyProjection.Head]=Shift(head,(Vector)home);
                        parts[BodyProjection.Feet]=Shift(piece(-25,32,12,8),(Vector)home);
                        var whole=Rect.Union(Rect.Union(parts[0],parts[BodyProjection.Head]),parts[BodyProjection.Feet]);
                        room.Layout(whole,home,parts);
                        if(mode==3&&k>0||mode==4&&k==0)patches[probe]=Rect.Empty;
                        if(mode==5&&k>0)patches[cranial[0]].Offset(-side*4,0);
                        room.LayoutTrunk(patches,new Point(),1);
                        return room.Position(b,whole);
                    };
                    frame(0);
                    room.Peer=new NeighbourHabitat{Session="edge",Body=outline.Bounds,Outline=mode==7?null:outline};
                    if(mode==8)room.Peer.Fixtures=outline.Strips;
                    var shift=frame(1);
                    if((mode==0?room.Blocked||(shift-free).Length>1e-6:!room.Blocked||(shift-free).Length<1e-6)||
                       room.Touchdown||b.Seed!=seed||goal!=room.FlightGoal(b)||intent!=b.Mind.Intention||b.Action!=Act.Ucuyor)
                        throw new Exception("Baş teması "+side+" / "+probe+" / "+hz+" / "+mode+" / "+(shift-free)+" / "+room.Blocked);
                    if(mode==0)clear++;
                    else if(mode<=2||mode==10)solid++;
                    else if(mode<9)guard++;
                    else{
                        if((frame(1)-shift).Length>1e-6||side*(frame(2).X-free.X)>-3+1e-6)
                            throw new Exception("Aynı kutudaki yeni çene yüzeyi hesaba katılmadı");
                        changed++;
                    }
                }
            }
            Check(clear==12,"Uçuşta baş ile gaga arasındaki boşlukta temas oluşmuyor");
            Check(solid==36,"Uçuşta baş, gaga ve çenenin teması ve kareler arasındaki geçiş katı kalıyor");
            Check(guard==72,"Eksik, uyumsuz veya aralıklı baş ölçümünde ve sabit yüzeyde dış sınır korunuyor");
            Check(changed==4,"Aynı uçuş anında hareket eden çene baş kutusu değişmese de tekrar ölçülüyor");
        }

        // The support of this diamond ends three pixels short of
        // the corner, although its straight bounds already cover it.
        static void SlantedHeadChecks(int side,Point home,Rect body,Func<Bird> launch,Vector free,int[] trunk,int[] cranial){
            int open=0,stops=0,guards=0;
            var corner=home+free+new Vector(side*20,-35);
            var wall=ProjectedWall(new Rect(corner+new Vector(side<0?-12:0,0),new Size(12,5)));
            foreach(int hz in new[]{19,41})foreach(int probe in cranial)
            foreach(string sample in new[]{"clear","before","after","moved","small","gap","fixed","across","down","up","round"}){
                var b=launch();var room=b.Room;
                var intent=b.Mind.Intention;var goal=room.FlightGoal(b);int seed=b.Seed;
                double prior=.44-(sample=="gap"?.21:1.0/hz)/b.Duration;
                var reference=launch();PoseAt(reference,prior);
                var old=reference.Room.Position(reference,body);
                var origin=new Point(24,-11);
                double scale=hz==19?.8:1.5;
                bool across=sample=="across",vertical=sample=="up"||sample=="down";
                var rounding=new Vector(Math.Round(free.X)-free.X,Math.Round(free.Y)-free.Y);
                double excess=(side*rounding.X+rounding.Y)*.5;
                bool fill=false;
                Func<bool,Vector> frame=now=>{
                    PoseAt(b,now?.44:prior);
                    var patches=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                    // Express both measured patches in the same room coordinates.
                    var anchor=corner-(now?free:old);
                    Func<double,double,double,double,Rect> piece=(x,y,w,h)=>
                        new Rect(anchor+new Vector(side<0?-x-w:x,y),new Size(w,h));
                    var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    foreach(int p in trunk)patches[p]=piece(-35,3,14,20);
                    foreach(int p in cranial)patches[p]=piece(-25,-20,4,4);
                    double left=now&&across?17:now&&sample=="round"?-9-excess:-12;
                    double top=sample=="up"?(now?-26:3):now&&vertical?17:-12;
                    patches[probe]=piece(left,top,14,14);
                    parts[0]=patches[trunk[0]];
                    foreach(int p in cranial)parts[BodyProjection.Head].Union(patches[p]);
                    var whole=Rect.Union(parts[0],parts[BodyProjection.Head]);
                    room.Layout(whole,home,parts);
                    foreach(int p in trunk.Concat(cranial)){
                        var r=patches[p];
                        r=patches[p]=new Rect(origin+(r.TopLeft-home)/scale,origin+(r.BottomRight-home)/scale);
                        var edge=new Rect(r.Left+r.Top,r.Top-r.Right,r.Width+r.Height,r.Width+r.Height);
                        if(p==probe&&!fill){
                            edge.Inflate(-7/scale,-7/scale);
                            if(sample=="before"&&!now||sample=="after"&&now)edge=Rect.Empty;
                            if(sample=="moved")edge.Offset(-8/scale,0);
                            if(sample=="small")edge.Inflate(-1,-1);
                        }
                        patches[p+ContactSweep.Diagonal]=edge;
                    }
                    room.LayoutTrunk(patches,origin,scale);
                    return room.Position(b,whole);
                };
                frame(false);
                room.Peer=new NeighbourHabitat{Session="edge",Body=wall.Bounds,Outline=wall};
                if(sample=="fixed")room.Peer.Fixtures=wall.Strips;
                var actual=frame(true);
                if(room.Touchdown||b.Seed!=seed||goal!=room.FlightGoal(b)||intent!=b.Mind.Intention||b.Action!=Act.Ucuyor||
                    room.Blocked==(sample=="clear")||(frame(true)-actual).Length>1e-6)
                    throw new Exception("Başın çapraz sınırı "+sample+" / "+side+" / "+probe+" / "+hz);
                var step=actual-free;
                if(sample=="clear"){
                    if(step.Length>1e-6)throw new Exception("Boş köşe baskı üretti");
                    open++;
                }
                else if(across||vertical||sample=="round"){
                    double travel=across||vertical?29:3-excess;
                    double advance=travel+(vertical?(sample=="up"?-step.Y:step.Y):side*step.X);
                    double pixel=advance+(vertical?(sample=="up"?-1:1)*(Math.Round(actual.Y)-actual.Y):
                        side*(Math.Round(actual.X)-actual.X));
                    double slide=vertical?side*(Math.Round(actual.X)-actual.X):Math.Round(actual.Y)-actual.Y;
                    if(advance>3.000001||pixel+slide>3.000001||advance<1.49||
                       Math.Abs(vertical?step.X:step.Y)>1e-6)
                        throw new Exception("Başın boş köşeden geçişi "+sample+" / "+advance+" / "+(pixel+slide)+" / "+step);
                    if(sample=="round"){
                        // The Cartesian bounds and clock did not change.
                        // A newly occupied bevel must invalidate the cache.
                        fill=true;
                        if((frame(true)-actual).Length<1e-6)throw new Exception("Yeni köşe ölçümü atlandı");
                    }
                    stops++;
                }
                else guards++;
            }
            Check(open==6&&stops==24&&guards==36,"Kafatası, gaga ve çenede boş köşe, ara geçiş, piksel ve eksik ölçüm ayrılıyor · yön "+side);
        }

        static void HeadIntervalChecks(){
            var wall=new Rect(0,0,2,2);
            Func<double,double,Rect> box=(x,y)=>new Rect(x-1,y-1,2,2);
            Func<double,double,Rect> skew=(x,y)=>box(x+y,y-x);
            double t;
            // Each projection overlaps separately, but the X span
            // leaves before the Y-X span enters. Test both time orders.
            if(!NeighbourHabitat.Blocks(box(2.2,-2),box(3.8,1.5),wall)||
               !NeighbourHabitat.Blocks(skew(2.2,-2),skew(3.8,1.5),new Rect(0,-2,4,4))||
               RoomTravel.HeadInterval(box(2.2,-2),box(3.8,1.5),skew(2.2,-2),skew(3.8,1.5),wall,out t)||
               RoomTravel.HeadInterval(box(3.8,1.5),box(2.2,-2),skew(3.8,1.5),skew(2.2,-2),wall,out t)||
               !RoomTravel.HeadInterval(box(2.2,-2),box(3.8,1.5),Rect.Empty,skew(3.8,1.5),wall,out t))
                throw new Exception("Farklı zamanlarda örtüşen izdüşümler");
            Check(RoomTravel.HeadInterval(box(-3,-.75),box(4,-.75),skew(-3,-.75),skew(4,-.75),wall,out t)&&
                Math.Abs(t-2.75/7)<1e-8,"Çapraz baş ölçümü dört eksenin aynı anda kesiştiği ilk anı buluyor");
        }

        static void WingWithdrawalChecks(){
            // The new outline reaches a wing already withdrawing from it.
            // A change of row must not lift the entire bird by one stroke.
            int poses=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{21,37}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(side,out scene,out branch);var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                const double q=.69;
                double dt=1.0/(hz*b.Duration);
                PoseAt(b,q-dt);FlightFrame(b,scene);
                PoseAt(b,q);var before=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var parts=scene.ContactParts();
                var right=Shift(parts.Where(r=>!r.IsEmpty).OrderByDescending(r=>r.Right).First(),before);
                var trunk=Shift(parts[0],before);
                var outline=MovingContour(new Point(right.Right+45-4.7,right.Top+right.Height*.5));
                room.Peer=new NeighbourHabitat{Session="edge",Body=outline.Bounds,Outline=outline};
                PoseAt(b,q+dt);var shift=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var shown=new Vector(Math.Round(shift.X),Math.Round(shift.Y));
                parts=scene.ContactParts();
                var step=Shift(parts[0],shift).Top-trunk.Top;
                if(Math.Abs(step)>outline.CellHeight||room.Touchdown||b.Seed!=seed||
                   goal!=room.FlightGoal(b)||intent!=b.Mind.Intention||b.Action!=Act.Ucuyor)
                    throw new Exception("Kanat geri çekilirken gövde sıçradı "+side+" / "+hz+" / "+step);
                foreach(var part in parts.Where((p,i)=>i!=BodyProjection.Tail).Concat(scene.TailPanels).Where(p=>!p.IsEmpty))
                    foreach(var strip in outline.Strips)
                        if(NeighbourHabitat.Penetrates(Shift(part,shown),strip))
                            throw new Exception("Kanat geri çekilirken çizilen yüzeyler iç içe geçti");
                poses++;
            }
            Check(poses==4,"Kanat geri çekilirken ardışık kesitlerin sınırı gövdeye dikey itki vermiyor");
        }

        // A newly measured flank covers the wing as it folds during
        // ascent or descent. Neither the rows nor the sampling rate may turn an
        // unsolved contact into a jump above the entire other body.
        static double LoadedFlankStep(int side,int hz,double phase,double depth,double degrees,ref int samples,ref int repeated){
            AviaryScene scene;NeighbourHabitat landing;
            var b=RoomSubject(side,out scene,out landing);var room=b.Room;
            var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
            double dt=1.0/(hz*b.Duration);
            PoseAt(b,phase-dt);FlightFrame(b,scene);
            PoseAt(b,phase);var before=FlightFrame(b,scene)-scene.GroundBelowFeet();
            var trunk=Shift(scene.ContactParts()[0],before);
            var centre=trunk.TopLeft+new Vector(trunk.Width*.5,trunk.Height*.5);
            double angle=degrees*Math.PI/180;
            var span=new Vector((45+trunk.Width*.5-depth)*Math.Cos(angle),(39+trunk.Height*.5-depth)*Math.Sin(angle));
            var surface=MovingContour(centre-span);
            room.Peer=new NeighbourHabitat{Session="edge",Outline=surface,Body=surface.Bounds};
            PoseAt(b,phase+dt);var offset=FlightFrame(b,scene)-scene.GroundBelowFeet();
            var body=Shift(scene.ContactParts()[0],offset);
            var step=((body.TopLeft-trunk.TopLeft)+(body.BottomRight-trunk.BottomRight))*.5;
            if(!room.Blocked||step.X<=0||step.Length>trunk.Width*.5||Math.Abs(step.Y)>surface.CellHeight)
                throw new Exception("Yana gelen yüzey gövdeyi açık yanın dışına itti · "+side+" / "+hz+" / "+step);
            // The enclosing head and trunk rectangles include empty corners.
            var patches=MeasuredFlightPatches(scene);
            foreach(var shift in new[]{offset,new Vector(Math.Round(offset.X),Math.Round(offset.Y))}){
                foreach(var part in patches.Where(p=>!p.IsEmpty))
                    if(surface.Strips.Any(s=>NeighbourHabitat.Penetrates(Shift(part,shift),s)))
                        throw new Exception("Yana ayrılırken komşu yüzeyin içinde kalındı");
                samples++;
            }
            if((room.Position(b,scene.BirdBounds())-offset).Length<1e-6&&room.Blocked&&!room.Touchdown&&
               goal==room.FlightGoal(b)&&b.Mind.Intention==intent&&b.Seed==seed&&b.Action==Act.Ucuyor)repeated++;
            return step.Length/surface.CellHeight;
        }
        static System.Collections.Generic.IEnumerable<Rect> MeasuredFlightPatches(AviaryScene scene){
            var local=scene.TouchParts();
            var sites=new[]{(int)ContactSite.Body,(int)ContactSite.LeftWing,(int)ContactSite.RightWing,
                ContactSweep.BodyBands,ContactSweep.BodyBands+1,ContactSweep.BodyBands+2,
                (int)ContactSite.Head,(int)ContactSite.Beak,ContactSweep.Jaw};
            return scene.ContactParts().Where((p,i)=>i!=0&&i!=BodyProjection.Head&&i!=BodyProjection.Tail)
                .Concat(sites.Select(i=>local[i])).Concat(scene.TailPanels);
        }
        static WireScene ProjectedPeerMesh(){
            var actor=Fresh();actor.Time=1000;actor.Station=actor.Target=Place.Tunek;
            var stage=new AviaryScene{Width=490,Height=268};ArrangeView(stage,490,268);stage.Pose(actor);
            var at=DateTime.UtcNow;var eyes=stage.ReadEyes();eyes.PixelsPerUnit=96;eyes.Desktop=new Point();
            const string id="00010001000100010001000100010001";
            return SceneWire.Decode(SceneWire.Encode(stage.SampleSurfaces(new SurfaceReader(),eyes,at),eyes,id),id,at);
        }
        // The wing chord grazes the incoming flank. Deflecting the whole
        // bird upwards instead can drive the tail into another row.
        static void TipClearanceChecks(){
            int angles=0;
            foreach(double side in new[]{-1.0,1.0}){
                Func<Rect,Rect> mirror=r=>side>0?r:new Rect(-r.Right,r.Top,r.Width,r.Height);
                var edge=mirror(new Rect(-10,0,10,5));
                var open=mirror(new Rect(-2,-6,16,5));
                var folded=mirror(new Rect(3,3,7,5));
                if(RoomTravel.RecedingTip(open,folded,edge,side)&&
                   !RoomTravel.RecedingTip(open,folded,edge,-side)&&
                   !RoomTravel.RecedingTip(open,mirror(new Rect(-3,3,7,5)),edge,side)&&
                   !RoomTravel.RecedingTip(open,mirror(new Rect(3,-7,7,5)),edge,side)&&
                   !RoomTravel.RecedingTip(mirror(new Rect(-13,-6,6,5)),folded,edge,side)&&
                   !RoomTravel.RecedingTip(open,Rect.Empty,edge,side))angles++;
            }
            Check(angles==2,"Daralan kanat ucunda yalnız yakın kenar komşudan uzaklaşırken aynı yandaki alçalma kabul ediliyor");

            var mesh=ProjectedPeerMesh();
            var bounds=PeerSilhouette.Project(mesh).Bounds;
            var points=mesh.Vertices.ToArray();
            int clear=0,repeated=0,loaded=0,airborne=0,bounded=0;
            var traces=new[]{
                new {Hz=29,Phase=.649,Scale=1.0,Gap=3.5,Height=1.05,Speed=356.0,Rise=52.0,Frames=8},
                new {Hz=29,Phase=.723,Scale=1.0,Gap=3.5,Height=1.05,Speed=356.0,Rise=52.0,Frames=8},
                new {Hz=53,Phase=.649,Scale=1.0,Gap=3.5,Height=1.05,Speed=356.0,Rise=52.0,Frames=8},
                new {Hz=26,Phase=.6585,Scale=.934,Gap=3.18,Height=.957,Speed=349.0,Rise=53.5,Frames=9},
                // An incoming surface covers the preceding wrist. In one
                // orientation the coarse sweep exhausts its passes. In
                // the other both sweeps agree on an excessive lift.
                new {Hz=38,Phase=.704,Scale=-1.037,Gap=3.18,Height=.957,Speed=349.0,Rise=-53.5,Frames=9},
                new {Hz=57,Phase=.7141,Scale=.926,Gap=3.81,Height=1.032,Speed=332.5,Rise=47.7,Frames=9},
                // Both sweeps can finish inside the moving flank. A wide
                // withdrawal catches the folding wrist in the first case.
                // In the second the last conflicting push is too small
                // to bound the correction away from the incoming body.
                new {Hz=32,Phase=.7194,Scale=1.022,Gap=4.11,Height=.927,Speed=367.0,Rise=63.1,Frames=9},
                new {Hz=26,Phase=.704,Scale=.934,Gap=3.18,Height=1.08,Speed=349.0,Rise=53.5,Frames=9}
            };
            foreach(var trace in traces){
                int hz=trace.Hz;double q=trace.Phase;
                var origin=trace.Scale>0?bounds.BottomLeft:bounds.BottomRight;
                AviaryScene scene;NeighbourHabitat landing;
                var b=RoomSubject(-1,out scene,out landing);var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                double dt=1.0/(hz*b.Duration);
                PoseAt(b,q-dt);FlightFrame(b,scene);
                PoseAt(b,q);var before=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var trunk=Shift(scene.ContactParts()[0],before);
                double x=scene.ContactParts().Where(s=>!s.IsEmpty).Min(p=>p.Left+before.X)-trace.Gap;
                double y=trunk.Top+trunk.Height*trace.Height;
                bool encountered=false;
                for(int frame=0;frame<trace.Frames;frame++){
                    for(int i=0;i<points.Length;i++){
                        var v=points[i];
                        mesh.Vertices[i]=new Point3D(x+frame*trace.Speed/hz-trace.Scale*(v.X-origin.X),
                            y-frame*trace.Rise/hz+Math.Abs(trace.Scale)*(v.Y-origin.Y),v.Z);
                    }
                    var surface=PeerSilhouette.Project(mesh);
                    room.Peer=new NeighbourHabitat{Session="moving",Outline=surface,Body=surface.Bounds};
                    PoseAt(b,q+(frame+1)*dt);var shift=FlightFrame(b,scene)-scene.GroundBelowFeet();
                    var parts=scene.ContactParts();
                    var body=Shift(parts[0],shift);
                    var step=((body.TopLeft-trunk.TopLeft)+(body.BottomRight-trunk.BottomRight))*.5;
                    // Preserve descent through the initial contact. Later
                    // frames can settle faster as the moving surface clears.
                    if(step.Y<=3*surface.CellHeight&&step.Length<=.3*trunk.Width)bounded++;
                    if(step.Y<0||!encountered&&step.Y>surface.CellHeight)
                        throw new Exception("Kanat ucu gövdeyi dikey sıçrattı · "+hz+" / "+q+" / "+frame+" / "+step);
                    var patches=MeasuredFlightPatches(scene).Where(p=>!p.IsEmpty);
                    foreach(var pose in new[]{shift,new Vector(Math.Round(shift.X),Math.Round(shift.Y))}){
                        if(patches.Any(p=>surface.Strips.Any(s=>NeighbourHabitat.Penetrates(Shift(p,pose),s))))
                            throw new Exception("Kapanan kanat veya kuyruk yüzeyde kaldı · "+hz+" / "+q+" / "+frame);
                        clear++;
                    }
                    bool hit=room.Blocked;
                    double weight=b.Mind.Travel.Motor.Wings.Evidence.Sum();
                    scene.SenseFeathers(b);
                    if(hit){
                        if(weight!=b.Mind.Travel.Motor.Wings.Evidence.Sum())throw new Exception("Yüklü kanat erişimi");
                        if(!encountered)loaded++;
                        encountered=true;
                    }
                    if(Enumerable.Range(0,24).All(i=>b.Attention.Soles.Signal(i/12,i/3%4,i%3)==0))airborne++;
                    if((room.Position(b,scene.BirdBounds())-shift).Length<1e-6&&room.Blocked==hit&&!room.Touchdown&&
                        goal==room.FlightGoal(b)&&b.Mind.Intention==intent&&b.Seed==seed&&b.Action==Act.Ucuyor)repeated++;
                    trunk=body;
                }
            }
            int steps=traces.Sum(t=>t.Frames);
            Check(clear==2*steps,"Hareketli yüzey yaklaşırken kanat ve kuyruk "+steps+" adımda iki izdüşümde de ayrı kalıyor");
            Check(bounded==steps,"Sekiz yaklaşmada gövde adımı genişliğin yüzde 30’unu, alçalma üç kesit yüksekliğini aşmıyor");
            Check(airborne==steps,"Havadaki kanat teması tabanlarda sahte tutunma basıncı oluşturmuyor");
            Check(repeated==steps&&loaded==traces.Length,"Uçuşta kanat yükü erişim belleğine eklenmiyor, tekrar ölçümde konum ve hedef korunuyor");

            // A lateral first contact need not become a whole-body lift
            // when the coarse and detailed head projections disagree.
            int lateral=0;
            foreach(int hz in new[]{20,32,45,60}){
                AviaryScene scene;NeighbourHabitat landing;
                var b=RoomSubject(1,out scene,out landing);
                var room=b.Room;
                double dt=1.0/(hz*b.Duration);
                PoseAt(b,.304-dt);FlightFrame(b,scene);
                PoseAt(b,.304);var before=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var trunk=Shift(scene.ContactParts()[0],before);
                var surface=MovingContour(new Point(trunk.Right+45-8.5,trunk.Top+trunk.Height*.5));
                room.Peer=new NeighbourHabitat{Session="moving",Outline=surface,Body=surface.Bounds};
                PoseAt(b,.304+dt);var shift=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var body=Shift(scene.ContactParts()[0],shift);
                var step=((body.TopLeft-trunk.TopLeft)+(body.BottomRight-trunk.BottomRight))*.5;
                var patches=MeasuredFlightPatches(scene).Where(p=>!p.IsEmpty);
                if(room.Blocked&&Math.Abs(step.Y)<Math.Abs(step.X)&&step.Length<trunk.Height*.5&&
                    new[]{shift,new Vector(Math.Round(shift.X),Math.Round(shift.Y))}.All(pose=>
                        patches.All(p=>!surface.Strips.Any(s=>NeighbourHabitat.Penetrates(Shift(p,pose),s)))))lateral++;
            }
            Check(lateral==4,"Dört kare hızında ilk yan temas gövdeyi yukarı fırlatmadan iki izdüşümde de ayrılıyor");
        }

        static void LoadedCrownChecks(){
            var head=new Rect(0,0,10,10);
            var bevel=new Rect(5,-5,10,10);
            var corner=new Rect(1,1,1.4,1.4);
            var other=new Rect(7.6,1,1.4,1.4);
            var offset=new Vector(-.18,-.18);
            Check(!RoomTravel.CrownLoaded(head,bevel,corner,new Vector())&&
                !RoomTravel.CrownLoaded(head,bevel,other,new Vector())&&
                RoomTravel.CrownLoaded(head,bevel,corner,offset)&&
                RoomTravel.CrownLoaded(head,bevel,other,new Vector(.18,-.18))&&
                !RoomTravel.CrownLoaded(head,Rect.Empty,corner,offset)&&
                !RoomTravel.CrownLoaded(head,bevel,new Rect(-2,4,1,1),offset),
                "Başın düz ve çapraz sınırları aynı şeride değmeden alt kenar yüklü sayılmıyor");

            // In-memory projection of a second bird. The bottom row covers
            // the crown, and the descending hand already touches higher rows.
            var mesh=ProjectedPeerMesh();
            var origin=PeerSilhouette.Project(mesh).Bounds.BottomLeft;
            var points=mesh.Vertices.ToArray();
            int clear=0,repeated=0;
            foreach(int hz in new[]{23,44})foreach(double q in new[]{.754,.7605,.769}){
                if(q==.754&&hz==23)continue;
                AviaryScene scene;NeighbourHabitat landing;
                var b=RoomSubject(-1,out scene,out landing);var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                double dt=1.0/(hz*b.Duration);
                PoseAt(b,q-dt);FlightFrame(b,scene);
                PoseAt(b,q);var before=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var trunk=Shift(scene.ContactParts()[0],before);
                var edge=trunk.TopRight+new Vector(-(q==.754?.48:.54)*trunk.Width,.05*trunk.Height);
                for(int i=0;i<points.Length;i++){
                    var v=points[i];
                    mesh.Vertices[i]=new Point3D(edge.X+(v.X-origin.X),edge.Y+v.Y-origin.Y,v.Z);
                }
                var surface=PeerSilhouette.Project(mesh);
                room.Peer=new NeighbourHabitat{Session="edge",Outline=surface,Body=surface.Bounds};
                PoseAt(b,q+dt);var shift=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var parts=scene.ContactParts();
                var body=Shift(parts[0],shift);
                var step=((body.TopLeft-trunk.TopLeft)+(body.BottomRight-trunk.BottomRight))*.5;
                if(!room.Blocked||step.X>=0||step.Y<=0||step.Length>trunk.Width*.5)
                    throw new Exception("Başın üstüne gelen yüzeyde sıçrama · "+hz+" / "+q+" / "+step);
                var patches=parts.Where((p,i)=>i!=BodyProjection.Tail).Concat(scene.TailPanels).Where(p=>!p.IsEmpty);
                foreach(var pose in new[]{shift,new Vector(Math.Round(shift.X),Math.Round(shift.Y))}){
                    if(patches.Any(p=>surface.Strips.Any(s=>NeighbourHabitat.Penetrates(Shift(p,pose),s))))
                        throw new Exception("Baş veya geri çekilen kanat yüzeyde kaldı");
                    clear++;
                }
                double weight=b.Mind.Travel.Motor.Wings.Evidence.Sum();
                scene.SenseFeathers(b);
                if((room.Position(b,scene.BirdBounds())-shift).Length<1e-6&&room.Blocked&&!room.Touchdown&&
                   weight==b.Mind.Travel.Motor.Wings.Evidence.Sum()&&goal==room.FlightGoal(b)&&
                   b.Mind.Intention==intent&&b.Seed==seed&&b.Action==Act.Ucuyor)repeated++;
            }
            Check(clear==10,"Alçalırken başın üzerindeki 3B yüzeyden aynı yanda ayrılan kanat iki izdüşümde de açık");
            Check(repeated==5,"Yük altındaki kanat serbest erişim öğrenmiyor, uçuş hedefi ve tekrarlanan konum korunuyor");
        }

        static void ShoulderWindowChecks(){
            int poses=0,repeated=0;
            foreach(int hz in new[]{18,29,43,65})foreach(double q in new[]{.759,.761,.763})
                LoadedFlankStep(1,hz,q,15.1,52,ref poses,ref repeated);
            foreach(int hz in new[]{24,53})
                LoadedFlankStep(1,hz,.76,19.5,50,ref poses,ref repeated);
            Check(poses==28&&repeated==14,"14 uçuşta omuz ve el aynı aralıkta çekiliyor, iki izdüşüm de açık ve yeniden çizimde hedef sabit");

            int matches=0;
            foreach(double first in new[]{-.45,.21})foreach(double last in new[]{-.24,.38})
            foreach(bool reversed in new[]{false,true}){
                double low=0,high=.5,rounding=(first+last)/2;
                // The inner band needs a shorter delay, the tip a
                // longer one. The order of the constraints cannot matter.
                for(int i=0;i<2;i++){
                    bool inner=(i==0)!=reversed;
                    if(!RoomTravel.FlankWindow(inner?-22:-5,inner?42:-4,42,rounding,ref low,ref high))
                        throw new Exception("Ortak kanat aralığı kayboldu");
                }
                bool clear=true;
                foreach(double sign in new[]{-1.0,1.0}){
                    Func<Rect,Rect> mirror=r=>sign>0?r:new Rect(-r.Right,r.Top,r.Width,r.Height);
                    foreach(bool pixel in new[]{true,false}){
                        double a=pixel?first:0,b=pixel?last:0;
                        var trunk=new Vector(sign*(42+b-a),2);
                        var inner=RoomTravel.WingHalf(mirror(new Rect(-22+a,4,36,10)),
                            mirror(new Rect(42+b,8,24,8)),trunk,-high);
                        var tip=RoomTravel.WingHalf(mirror(new Rect(-5+a,-30,18,8)),
                            mirror(new Rect(-4+b,24,16,6)),trunk,-low);
                        clear&=mirror(inner).Left>=0&&mirror(tip).Left>=0;
                    }
                }
                if(clear&&Math.Abs(high-(10+Math.Min(0,rounding))/22)<1e-8&&
                    Math.Abs(low-(4.5-Math.Min(0,rounding))/41)<1e-8)matches++;
            }
            Check(matches==8,"Omuz ve uçta belirleyici olan izdüşüm yuvarlamayla değişse de iki yönde aynı gecikme bulunuyor");
            double left=0,right=.5;
            Check(RoomTravel.FlankWindow(-2,4,6,0,ref left,ref right)&&left==0&&right==.5&&
                !RoomTravel.FlankWindow(-3,1,4,0,ref left,ref right)&&
                RoomTravel.FlankWindow(-22,42,42,0,ref left,ref right)&&
                !RoomTravel.FlankWindow(-21,-12,42,0,ref left,ref right),
                "Birlikte hareket eden kapalı kesit ve bağdaşmayan omuz ile uç süreleri açık geçiş sayılmıyor");
        }

        static void VerticalFoldChecks(){
            int poses=0,repeated=0;
            foreach(int degrees in new[]{-2,2})foreach(double depth in new[]{.8,2.4})
                LoadedFlankStep(-1,33,.307,depth,degrees,ref poses,ref repeated);
            foreach(int hz in new[]{17,33})
                LoadedFlankStep(1,hz,.307,2.4,2,ref poses,ref repeated);
            Check(poses==12&&repeated==6,"Yükselirken katlanan kanat yeni kesite girmeden ayrılıyor ve tekrar çizimde sıçramıyor");
            poses=repeated=0;
            foreach(int hz in new[]{24,53})LoadedFlankStep(1,hz,.76,12.4,50,ref poses,ref repeated);
            Check(poses==4&&repeated==2,"Açık kanat ucu son kesitin altına inerken gövdeyi yukarı fırlatmıyor");

            int levels=0;
            foreach(int sign in new[]{-1,1})foreach(bool rounded in new[]{false,true}){
                var a=new Rect(0,0,10,8);
                var trunk=new Vector(4,(rounded?1:1.5)*sign);
                var pixel=new Vector(4,(rounded?1.5:1)*sign);
                var b=Shift(a,trunk+new Vector(12,-10*sign));
                double delay=RoomTravel.LoadedDelay(a,b,trunk,pixel);
                var mid=RoomTravel.WingHalf(a,b,trunk,delay);
                var drawn=RoomTravel.WingHalf(a,Shift(b,pixel-trunk),pixel,delay);
                if(delay>0&&delay<.5&&Math.Abs(Math.Max(sign*mid.Top,sign*drawn.Top))<1e-8&&
                   RoomTravel.LoadedDelay(a,b,trunk,new Vector(4,11*sign))==0&&
                   RoomTravel.LoadedDelay(a,Shift(a,trunk),trunk,pixel)==.5)levels++;
            }
            Check(levels==4,"Daha dar olan izdüşümde kanat kenarı yüksekliğini koruyor, olanaksız gecikme ters harekete dönüşmüyor");
        }

        static void RowFoldChecks(){
            int poses=0,repeated=0;
            foreach(int hz in new[]{24,53})LoadedFlankStep(-1,hz,.76,12.4,0,ref poses,ref repeated);
            foreach(int hz in new[]{21,34,48,62})LoadedFlankStep(-1,hz,.369,11.8,0,ref poses,ref repeated);
            LoadedFlankStep(-1,33,.307,.8,0,ref poses,ref repeated);
            Check(poses==14&&repeated==7,"Temas sırasında katlanan kanat komşu yüzeyden ayrılırken gövde, basınç kaydı ve uçuş hedefi korunuyor");

            int paths=0,stops=0;
            foreach(int side in new[]{-1,1}){
                Func<Rect,Rect> mirror=r=>side>0?r:new Rect(-r.Right,r.Top,r.Width,r.Height);
                var outline=MovingContour(new Point(45*side,39));
                foreach(bool carried in new[]{true,false}){
                    var a=mirror(carried?new Rect(82,-56,44,48):new Rect(5,-52,65,36));
                    var b=mirror(carried?new Rect(92,87,34,37):new Rect(104,52,18,29));
                    var step=new Vector(side*(carried?42:31),1);
                    double phase,reverse;
                    if(!RoomTravel.RowLead(a,b,step,outline.Strips,side,out phase)||
                       !RoomTravel.RowLead(a,b,step,outline.Strips.Reverse().ToArray(),side,out reverse))continue;
                    var mid=RoomTravel.WingHalf(a,b,step,phase);
                    if(phase==reverse&&(carried?phase<0:phase>0)&&Math.Abs(phase)<=.5&&
                       outline.Strips.Any(r=>NeighbourHabitat.Blocks(a,b,r))&&
                       !outline.Strips.Any(r=>NeighbourHabitat.Blocks(a,mid,r)||NeighbourHabitat.Blocks(mid,b,r)))paths++;
                }
                var row=mirror(new Rect(0,0,10,10));
                var inside=mirror(new Rect(1,1,8,8));var exit=mirror(new Rect(12,1,2,8));
                // Shrinking width alone is insufficient if the covered
                // height increases faster. A new row is never a release.
                if(RoomTravel.UnloadingTip(inside,exit,row,side)&&
                   !RoomTravel.UnloadingTip(mirror(new Rect(1,9,8,2)),exit,row,side)&&
                   !RoomTravel.UnloadingTip(mirror(new Rect(1,-4,8,3)),exit,row,side)&&
                   !RoomTravel.UnloadingTip(mirror(new Rect(1,1,3,3)),exit,row,side)&&
                   !RoomTravel.UnloadingTip(inside,exit,row,-side))stops++;
            }
            Check(paths==4,"Gövde kanat ucundan hızlı ya da yavaş çekildiğinde iki yanda da tarama gerçek kesitleri aşmıyor");
            Check(stops==2,"Yeni temas, ters yön ve artan kesişim alanı kanattaki yükün azalması sayılmıyor");
        }

        static void FoldSweepChecks(){
            int poses=0,repeated=0;
            foreach(int hz in new[]{17,33,57}){
                LoadedFlankStep(-1,hz,.282,2.4,0,ref poses,ref repeated);
                LoadedFlankStep(-1,hz,.294,2.4,0,ref poses,ref repeated);
            }
            Check(poses==12&&repeated==6,"Yük altındaki kanat ucu kapanırken gövde komşunun üstüne sıçramıyor ve yeniden çizimde yer değiştirmiyor");

            int turns=0,stops=0;
            foreach(int side in new[]{-1,1}){
                Func<Rect,Rect> mirror=r=>side>0?r:new Rect(-r.Right,r.Top,r.Width,r.Height);
                var box=mirror(new Rect(0,0,10,10));
                var start=mirror(new Rect(5,-9,4,4));var end=mirror(new Rect(13,9,3,3));
                var trunk=new Vector(2*side,0);double lead=0;
                if(!RoomTravel.FoldLead(start,end,trunk,box,side,ref lead))continue;
                var mid=RoomTravel.WingHalf(start,end,trunk,lead);
                if(lead>0&&lead<=.5&&NeighbourHabitat.Blocks(start,end,box)&&
                   !NeighbourHabitat.Blocks(start,mid,box)&&!NeighbourHabitat.Blocks(mid,end,box))turns++;
                // A fixture can cut the bent path while missing the chord.
                var ledge=mirror(new Rect(13.1,-3,.4,1));
                if(!NeighbourHabitat.Blocks(start,end,ledge)&&NeighbourHabitat.Blocks(start,mid,ledge)&&
                   !RoomTravel.FoldLead(start,end,trunk,box,-side,ref lead)&&
                   !RoomTravel.FoldLead(Shift(start,new Vector(0,6)),end,trunk,box,side,ref lead)&&
                   !RoomTravel.FoldLead(start,end,new Vector(7*side,0),box,side,ref lead))stops++;
            }
            Check(turns==2,"Gövde ilerlerken iki yönde de kanat ucunun iki geçişi köşenin dışında kalıyor");
            Check(stops==2,"Ara konum ayrı engeli algılıyor, karşı tarafa geçiş ve erişilemeyen katlanma eleniyor");
        }

        static void LoadedFlankChecks(){
            int samples=0,repeated=0,folded=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{19,41}){
                LoadedFlankStep(side,hz,.77,18.6,45,ref samples,ref repeated);
                if(LoadedFlankStep(side,hz,.30,2.1,0,ref samples,ref repeated)<=2)folded++;
            }
            Check(folded==4,"Kanat katlanırken komşu kesitler arasından ayrılmak gövdeyi iki satırdan fazla taşımıyor");
            Check(samples==16,"Yükselirken ve alçalırken iki yönde de kesirli ve çizilen konumlar yüzey dışında kalıyor");
            Check(repeated==8,"Aynı yan temas yeniden okununca gövde, uçuş hedefi ve temas kaydı değişmiyor");

            // Half a trunk width costs more than the failed correction
            // in these poses. A shorter escape still clears both sweeps.
            samples=repeated=0;
            foreach(int hz in new[]{24,53})
                LoadedFlankStep(-1,hz,.35,12.4,0,ref samples,ref repeated);
            LoadedFlankStep(1,41,.30,18.6,45,ref samples,ref repeated);
            Check(samples==6,"Yarım gövde genişliği fazla geldiğinde daha yakın açık konum her iki izdüşümde doğrulanıyor");
            Check(repeated==3,"Dar aralıktaki yan düzeltmeyi yeniden okumak teması, uçuş hedefini ve niyeti koruyor");
        }

        // An approaching curved surface covers the previous tip. A later
        // side stop can leave the tail above a different, lower row.
        static void LoadedTailSeamChecks(){
            int solved=0,samples=0,repeated=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{35,49,58})
            foreach(int frames in hz==58?new[]{7}:new[]{6,8}){
                bool oblique=frames==7;
                AviaryScene scene;NeighbourHabitat landing;
                var b=RoomSubject(side,out scene,out landing);
                double phase=oblique?.743:.744;
                double dt=1.0/(hz*b.Duration);
                PoseAt(b,phase-dt);FlightFrame(b,scene);
                PoseAt(b,phase);var offset=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var tip=Shift(scene.TailPanels.OrderByDescending(r=>r.Bottom).First(),offset);
                var centre=new Point(tip.Left+.5*tip.Width,tip.Bottom+39-(oblique?15.8:14.4));
                b=RoomSubject(side,out scene,out landing);var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                PoseAt(b,phase-8*dt);FlightFrame(b,scene);
                PoseAt(b,phase-7*dt);offset=FlightFrame(b,scene)-scene.GroundBelowFeet();
                var last=Shift(scene.ContactParts()[0],offset);
                for(int k=1;k<=8;k++){
                    double dx=oblique?(8-k)*.33*side:0;
                    var surface=MovingContour(centre+new Vector(dx,24*Math.Min(1.0,(8-k)/(double)frames)));
                    room.Peer=new NeighbourHabitat{Session="edge",Outline=surface,Body=surface.Bounds};
                    PoseAt(b,phase+(k-7)*dt);offset=FlightFrame(b,scene)-scene.GroundBelowFeet();
                    var pixel=new Vector(Math.Round(offset.X),Math.Round(offset.Y));
                    var body=Shift(scene.ContactParts()[0],offset);
                    var patches=scene.ContactParts().Where((p,i)=>i!=BodyProjection.Tail).Concat(scene.TailPanels);
                    foreach(var shift in new[]{offset,pixel}){
                        foreach(var p in patches.Where(p=>!p.IsEmpty))
                            if(surface.Strips.Any(s=>NeighbourHabitat.Penetrates(Shift(p,shift),s)))
                                throw new Exception("Dikey yük azalırken siluetin içine girildi");
                        samples++;
                    }
                    if(oblique&&k>=5){
                        var step=((body.TopLeft-last.TopLeft)+(body.BottomRight-last.BottomRight))*.5;
                        if(step.Length>=surface.CellHeight)
                            throw new Exception("Eğik temasta tek karede komşu sıranın dış kenarına sıçradı · "+side+" / "+k+" / "+step);
                    }
                    if(k==8){
                        double rise=.5*(last.Top-body.Top+last.Bottom-body.Bottom);
                        if(!room.Blocked||Math.Abs(rise)>=surface.CellHeight)
                            throw new Exception("Yana dayanan telek eski satırın yüksekliğini taşıdı · "+side+" / "+hz+" / "+rise);
                        foreach(var shift in new[]{offset,pixel}){
                            double gap=scene.TailPanels.Select(p=>Shift(p,shift)).SelectMany(p=>
                                surface.Strips.Where(s=>s.Left<p.Right&&s.Right>p.Left).Select(s=>s.Top-p.Bottom)).Min();
                            if(gap<0||gap>1)throw new Exception("Son telek desteği ile çizim arasında yapay boşluk");
                        }
                        if((room.Position(b,scene.BirdBounds())-offset).Length<1e-6&&room.Blocked)repeated++;
                        solved++;
                    }
                    if(room.Touchdown||seed!=b.Seed||goal!=room.FlightGoal(b)||intent!=b.Mind.Intention||b.Action!=Act.Ucuyor)
                        throw new Exception("Kuyruk yükü hedef, niyet veya tutuşu değiştirdi");
                    last=body;
                }
            }
            Check(solved==10&&samples==160,"İki yönde 160 izdüşümde kuyruk ve gövde yüzey dışında, son yükte fazladan bir satır yükselme yok");
            Check(repeated==10,"On yan temasta aynı ölçümün tekrarı ek itki vermiyor ve yükü düşürmüyor");
        }

        static void ContourSeamChecks(){
            // Two solid bands separated by empty rows at the same X.
            var wire=new WireScene{Vertices=new Point3D[8],Group=Enumerable.Repeat((byte)1,8).ToArray(),
                Indices=new[]{0,1,2,0,2,3,4,5,6,4,6,7}};
            for(int i=0;i<8;i++){
                double x=i%4==0||i%4==3?0:96;
                wire.Vertices[i]=new Point3D(x,(i<4?0:46)+(i%4<2?0:14),0);
            }
            var shape=PeerSilhouette.Project(wire);
            var upper=shape.Strips.First();var lower=shape.Strips.Last();
            int retreats=0;
            foreach(bool up in new[]{false,true}){
                var normal=new Vector(0,up?-1:1);
                var start=new Rect(36,up?51:6,12,3);
                var end=Shift(start,normal*60);
                var near=up?shape.Strips[3]:shape.Strips[2];
                foreach(int side in new[]{-1,1}){
                    var flank=new Vector(side,0);
                    var tip=new Rect(side<0?-7:93,start.Y,10,3);
                    var retreat=Shift(tip,flank*5+normal*12);
                    var opposite=up?upper:lower;
                    if(shape.WithdrawingWing(tip,retreat,near,side)&&
                       !shape.WithdrawingWing(tip,retreat,near,-side)&&
                       !shape.WithdrawingWing(tip,Shift(tip,normal*12+flank),near,side)&&
                       !shape.WithdrawingWing(tip,Shift(tip,normal*60+flank*5),opposite,side)&&
                       !shape.WithdrawingWing(Shift(tip,normal*24),Shift(tip,normal*60+flank*5),opposite,side))
                        retreats++;
                    if(!shape.LoadedFace(tip,retreat,near,flank,true)||
                        shape.LoadedFace(tip,retreat,near,flank)||
                        shape.LoadedFace(tip,retreat,near,-flank,true)||
                        shape.LoadedFace(tip,Shift(tip,normal*12),near,flank,true)||
                        shape.LoadedFace(tip,Shift(tip,normal*12-flank*5),near,flank,true)||
                        shape.LoadedFace(tip,Shift(tip,normal*60+flank),up?upper:lower,flank,true))
                        throw new Exception("Geri çekilen kenar yeni yüzeyden ayrılamadı");
                }
                if(!shape.LoadedFace(start,end,near,normal)||shape.LoadedFace(start,end,near,-normal)||
                    shape.LoadedFace(start,end,up?upper:lower,normal)||
                    shape.LoadedFace(start,Shift(start,normal*3+new Vector(200,0)),near,normal)||
                    shape.EscapeAxis(new[]{new Rect(36,26,12,4)},null).LengthSquared!=0)
                    throw new Exception("Siluet aralığı temas sayıldı veya iç kesit kayboldu");
            }
            Check(retreats==4,"Katlanan kanat yalnız yüklü taraftan ayrılabiliyor, aradaki boşluk yeni teması koruyor");
            Check(true,"İç kesitte önceki temasa kadar süreklilik gerekiyor, boş satır ve yandan ayrılma bağı kesiyor");
        }

        static void MovingContourChecks(){
            int frames=0,contacts=0,paths=0;
            double peak=0;
            foreach(int d in new[]{-1,1})foreach(int hz in new[]{25,50})foreach(double q in new[]{.869,.998}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(d,out scene,out branch);var room=b.Room;branch.Radius=6;
                foreach(double p in new[]{.5,.68,.74}){PoseAt(b,p);FlightFrame(b,scene);}
                var goal=room.FlightGoal(b);
                Action<double> sample=time=>{
                    var shape=MovingContour(goal+new Vector(d*5*Math.Sin(time*4),33-9*Math.Sin(time*7)));
                    room.Peer=new NeighbourHabitat{Session="moving",Body=shape.Bounds,Outline=shape};
                };
                sample(0);PoseAt(b,q);var at=FlightFrame(b,scene);
                if(!room.Blocked||room.Touchdown)throw new Exception("Dolu konma alanı açık sayıldı");
                var before=Shift(scene.ContactParts()[0],at-scene.GroundBelowFeet());
                room.Nest=null;room.CheckSupport(b);
                double start=b.Fraction,age=b.Time;var prior=new Vector();
                int seed=b.Seed;var intent=b.Mind.Intention;var target=b.Target;
                for(int n=0;n<=hz*.6;n++){
                    double t=start+n/(double)hz;b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=age+b.Elapsed;
                    sample(n/(double)hz);
                    var point=FlightFrame(b,scene);var delta=point-scene.GroundBelowFeet();
                    var shown=new Vector(Math.Round(delta.X),Math.Round(delta.Y));
                    var shapes=scene.ContactParts();var panels=scene.TailPanels;
                    if(panels==null||panels.Length!=TailFeathers.PanelCount)throw new Exception("Uçuşta telek kesitleri yok");
                    foreach(var part in shapes.Where((p,i)=>i!=BodyProjection.Tail).Concat(panels).Where(p=>!p.IsEmpty))
                    foreach(var strip in room.Peer.Outline.Strips)
                        if(NeighbourHabitat.Penetrates(Shift(part,delta),strip)||NeighbourHabitat.Penetrates(Shift(part,shown),strip))
                            throw new Exception("Hareketli sınırla örtüşme · "+d+" / "+q+" / "+hz+" / "+n);
                    var trunk=Shift(shapes[0],delta);
                    var change=((trunk.TopLeft-before.TopLeft)+(trunk.BottomRight-before.BottomRight))*.5;
                    if(n>0)peak=Math.Max(peak,(change-prior).Length);
                    prior=change;before=trunk;
                    scene.SenseFeathers(b);
                    if(room.Touchdown||Enumerable.Range(0,24).Any(i=>b.Attention.Soles.Signal(i/12,i/3%4,i%3)!=0))
                        throw new Exception("Havadaki yüzeyden kavrama öğrenildi");
                    if(room.Blocked&&n>0){
                        if((FlightFrame(b,scene)-point).Length>.0001||!room.Blocked)
                            throw new Exception("Aynı andaki ikinci temas okumasında geometri ya da yük değişti");
                        contacts++;
                    }
                    frames++;
                }
                if(b.Seed==seed&&b.Mind.Intention==intent&&b.Target==target&&b.Action==Act.Ucuyor)paths++;
            }
            Console.WriteLine("    Hareketli siluet · {0} kare, {1} temas, ardışık yer değiştirme farkı {2:F4} px",frames,contacts,peak);
            Check(frames==188&&contacts>0&&peak<3.5,"188 karede hareketli siluet gövdeyi sıçratmıyor ve çizilen sınırdan geçmiyor");
            Check(paths==8,"Sekiz kesintide havadaki ayak basınç üretmiyor, hedef ve niyet korunuyor");
        }

        // Measure the actual projected support reference, including the
        // collision solver, not just the height array used by planning.
        static double PassageImpulse(Vector travel,int hz,Func<Point,Rect[]> obstacles,out double acceleration,
            Action<Vector> measure=null){
            var b=Fresh();var room=b.Room;b.Time=1000;b.Station=b.Target=Place.Tunek;
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
            foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,scene.Support(p));
            var start=FlightFrame(b,scene);
            var to=start+travel;
            room.Nest=new NeighbourHabitat{Session="beam",Scale=1,Body=Rect.Empty,
                Left=to-new Vector(60,0),Right=to+new Vector(60,0)};
            room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
            var surfaces=obstacles(start);
            room.Peer=new NeighbourHabitat{Session="posts",Body=surfaces[0],Fixtures=surfaces.Skip(1).ToArray(),Scale=1};
            if(!room.ChooseOutside(b,0))throw new Exception("İki yüzeyin ötesindeki dal bulunamadı");
            b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
            var goal=room.FlightGoal(b);var prior=start;
            var intent=b.Mind.Intention;int seed=b.Seed;
            double impulse=0;acceleration=0;
            var last=new Vector();
            for(int i=0;i<=hz*b.Duration;i++){
                double t=i/(double)hz;b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=1000+b.Elapsed;
                var p=FlightFrame(b,scene);var v=(p-prior)*hz;
                if(measure!=null)measure(v);
                if(room.Blocked||Math.Sign(travel.X)*v.X<-.01)throw new Exception("İki yükseklik arasında gövde sıkıştı veya geriye gitti");
                if(t/b.Duration>=.36&&t/b.Duration<=.61){
                    impulse=Math.Max(impulse,last.Y-v.Y);
                    acceleration=Math.Max(acceleration,(last-v).Length*hz);
                }
                last=v;prior=p;
            }
            if(!room.Touchdown||(prior-goal).Length>.01||room.FlightGoal(b)!=goal||
                b.Seed!=seed||b.Mind.Intention!=intent||b.Target!=Place.Tunek)
                throw new Exception("Engel geçişi tutuş veya niyeti değiştirdi");
            return impulse;
        }
        static void SeparateClearanceChecks(){
            double impulse=0,acceleration;
            int paths=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{19,33}){
                const int span=640;
                impulse=Math.Max(impulse,PassageImpulse(new Vector(side*span,0),hz,start=>new[]{
                    new Rect(start.X+side*.24*span-18,start.Y-95,36,110),
                    new Rect(start.X+side*.72*span-18,start.Y-95,36,110)
                },out acceleration));
                paths++;
            }
            Console.WriteLine("    İki yüzey arasında yukarı yönlü en büyük hız değişimi {0:F3} px/s",impulse);
            Check(paths==4&&impulse<1,"İki ayrı engelin arasında dört çizim dizisinde düşüş bir karede yükselişe dönmüyor");
            // Regression bounds only for this projected scale and opening.
            const int distance=1060;
            double peak=0;
            foreach(int rate in new[]{19,38}){
                PassageImpulse(new Vector(distance,27),rate,start=>new[]{
                    new Rect(start.X+.205*distance-24,start.Y-106,48,128),
                    new Rect(start.X+.795*distance-24,start.Y-82,48,128),
                    new Rect(start.X+.51*distance-7,start.Y-177,14,7)
                },out acceleration);
                peak=Math.Max(peak,acceleration);
            }
            Check(peak>0&&peak<2200,"19 ve 38 kare/s ile dar geçişten sonra gövde geriye itilmeden seçilen tutuşa ulaşılıyor");

            // In the same room a low ceiling must rule out the higher path.
            // Test the whole swept span, including the gaps between samples.
            int cases=0,trimmed=0;
            foreach(int side in new[]{-1,1})foreach(double scale in new[]{.7,1,1.3})
            foreach(bool covered in new[]{false,true})foreach(double gap in new[]{248.0,242}){
                var origin=new Point(-117,730);
                var end=origin+new Vector(side*640,0)*scale;
                var b=ClearanceRoom(origin,end,side,scale);var room=b.Room;
                Func<double,Rect> post=x=>new Rect(origin+new Vector(side*x-20,-110)*scale,new Size(40*scale,114*scale));
                var first=post(156.8);var second=post(483.2);
                var ceiling=new Rect(origin+new Vector(side*380-2,-gap-8)*scale,new Size(4*scale,8*scale));
                room.Peer=new NeighbourHabitat{Session="posts",Scale=scale,Body=first,
                    Fixtures=covered?new[]{second,ceiling}:new[]{second}};
                b.Action=Act.Ucuyor;b.Duration=room.ResidentOverflight(b);
                if(b.Duration<1)throw new Exception("İki yüzeyin bulunduğu yol ölçülemedi");
                var before=room.ForecastBody(end,FlightPath.Push);
                bool crosses=false;
                for(int i=1;i<=1024;i++){
                    var after=room.ForecastBody(end,FlightPath.Push+(FlightPath.Contact-FlightPath.Push)*i/1024);
                    if(NeighbourHabitat.Blocks(before,after,first)||NeighbourHabitat.Blocks(before,after,second))
                        throw new Exception("Yükseklik hesabı bir yüzeyin içinden geçti");
                    crosses|=NeighbourHabitat.Blocks(before,after,ceiling);
                    if(gap==242&&covered&&after.Left<ceiling.Right&&after.Right>ceiling.Left&&
                        after.Top<ceiling.Bottom+.5)throw new Exception("Tavana kalan çizim payı tükendi");
                    before=after;
                }
                if(crosses==covered)throw new Exception("Üstteki dar yüzey eklenince geçiş boşluğu değişmedi");
                if(gap==242)trimmed++;else cases++;
            }
            Check(cases==12,"12 geçişte alçak tavanın kapattığı boşluk ile açık yükseklik ayrılıyor");
            Check(trimmed==12,"12 dar geçişte tavan ve iki alt yüzey arasında gövdenin çizim payı korunuyor");
        }
        static Bird ClearanceRoom(Point origin,Point end,int side,double scale){
            var b=Fresh();var room=b.Room;b.Station=Place.Yemlik;b.Target=Place.Suluk;
            room.SetAnchor(Place.Tunek,new Point(end.X-side*200*scale,origin.Y));
            room.SetAnchor(b.Station,origin);room.SetAnchor(b.Target,end);
            room.SetRail(new[]{new Point(Math.Min(origin.X,end.X)-100*scale,origin.Y),
                new Point(Math.Max(origin.X,end.X)+100*scale,origin.Y)},new Rect[0]);
            var body=new Rect(origin-new Vector(40,98)*scale,new Size(80*scale,100*scale));
            room.Layout(body,origin);room.Position(b,body);
            return b;
        }
        static void ClearanceClockChecks(){
            // The first pass grazes the corner. With the extra distance
            // counted, the second pass can just miss it. Check both sides
            // of that boundary and keep a truly clear path unchanged.
            int lifted=0,direct=0;
            foreach(int side in new[]{-1,1})foreach(double scale in new[]{.66,1,1.52})
            foreach(double h in new[]{47.9,48,48.1,48.25,48.34}){
                var origin=new Point(-117,730);
                var end=origin+new Vector(side*1035.4865,-30.1174)*scale;
                var b=ClearanceRoom(origin,end,side,scale);var room=b.Room;
                var edge=new Rect(origin+new Vector(side*266.1773-20,-h)*scale,new Size(40*scale,(h+4)*scale));
                room.Peer=new NeighbourHabitat{Session="corner",Scale=scale,Body=edge};
                var seed=b.Seed;var intent=b.Mind.Intention;
                b.Action=Act.Ucuyor;b.Duration=room.ResidentOverflight(b);
                if(b.Duration<1)throw new Exception("Köşe geçişi başlatılamadı");
                var before=room.ForecastBody(end,FlightPath.Push);
                double rise=0;
                for(int i=1;i<=2000;i++){
                    double phase=FlightPath.Push+(FlightPath.Contact-FlightPath.Push)*i/2000;
                    var after=room.ForecastBody(end,phase);
                    if(NeighbourHabitat.Blocks(before,after,edge))throw new Exception("İkinci hesapta dar temas kayboldu");
                    rise=Math.Max(rise,room.AdditionalHeight(phase));
                    before=after;
                }
                if(b.Seed!=seed||b.Mind.Intention!=intent||b.Target!=Place.Suluk||room.FlightGoal(b)!=end)
                    throw new Exception("Uçuş saatini düzeltmek hedefi veya niyeti değiştirdi");
                if(h<=48&&rise==0)direct++;
                if(h>48&&rise>0)lifted++;
            }
            Check(lifted==18&&direct==12,"30 dar köşede son uçuş saati gerçek kesişmeyi koruyor, açık geçişe yükseklik eklemiyor");
        }
        static void CurvedPassageChecks(){
            // The broad bridge is too high. Some lower profiles already
            // fit but have a sharp inward bend. Others need a lower gap.
            int clear=0;
            double impulse=0;
            foreach(int side in new[]{-1,1})foreach(double scale in new[]{.72,1,1.48})
            foreach(double gap in new[]{268.0,272,276,278,296}){
                var start=new Point(-117,730);var goal=start+new Vector(side*661,0)*scale;
                var b=ClearanceRoom(start,goal,side,scale);var room=b.Room;
                Func<double,double,Rect> post=(x,h)=>new Rect(start+new Vector(side*x-20,-h)*scale,
                    new Size(40*scale,(h+4)*scale));
                var ceiling=new Rect(start+new Vector(side*343-7,-gap-11)*scale,new Size(14*scale,11*scale));
                var solids=new[]{post(122,162),ceiling,post(539,145),post(330,67)};
                room.Peer=new NeighbourHabitat{Session="posts",Scale=scale,Body=solids[0],Fixtures=solids.Skip(1).ToArray()};
                b.Action=Act.Ucuyor;b.Duration=room.ResidentOverflight(b);
                if(b.Duration<1)throw new Exception("Dar geçiş ölçülemedi");
                var before=room.ForecastBody(goal,FlightPath.Push);
                double speed=0;
                bool below=false,hit=false;
                const int samples=1024;
                for(int j=1;j<=samples;j++){
                    var phase=FlightPath.Push+(FlightPath.Contact-FlightPath.Push)*j/samples;
                    var box=room.ForecastBody(goal,phase);
                    foreach(var solid in solids)hit|=NeighbourHabitat.Blocks(before,box,solid);
                    if(box.Left<ceiling.Right&&box.Right>ceiling.Left&&box.Top>=ceiling.Bottom+.5)below=true;
                    double v=(box.Top-before.Top)*samples/(scale*b.Duration*(FlightPath.Contact-FlightPath.Push));
                    if(phase>.35&&phase<.6)impulse=Math.Max(impulse,speed-v);
                    speed=v;before=box;
                }
                if(below&&!hit)clear++;
            }
            Check(clear==30,"30 dar geçişte gövde alttaki üç yüzeyi ve üstteki engeli kesmeden geçiyor");
            Console.WriteLine("    Dar geçişte yukarı yönlü en büyük hız değişimi {0:F3} px/s",impulse);
            Check(impulse<5,"Alçak tavan altında iki yana ve üç ölçekte yükseliş hızı birden değişmiyor");
        }
        static double PassageAcceleration(int hz,Vector travel,double inset,double first,double last,
            double x,double height,Size? size=null,double middle=0,Action<Vector> measure=null){
            int side=Math.Sign(travel.X);
            double acceleration;
            PassageImpulse(travel,hz,start=>{
                Func<double,double,Rect> post=(at,h)=>new Rect(start.X+side*at-25,start.Y-h,50,h+4);
                Size shape=size??new Size(18,10);
                var roof=new Rect(new Point(start.X+side*x-.5*shape.Width,start.Y-height),shape);
                double distance=Math.Abs(travel.X);
                var a=post(inset,first);var b=post(distance-inset,last);
                if(middle>0)return new[]{a,roof,b,post(distance*.45,middle)};
                return new[]{a,roof,b};
            },out acceleration,measure);
            return acceleration;
        }
        static void AsymmetricPassageChecks(){
            double peak=0;
            // Unequal supports and a narrow suspended obstacle. In one
            // direction the old reduced profile clipped the last post by
            // three pixels, reverting to a path through the upper surface.
            foreach(int hz in new[]{19,31}){
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(893,-42),251,150,117,465,254));
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(-964,39),177,71,143,439,220));
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(-851,-39),182,153,155,367,296));
            }
            Console.WriteLine("    Farklı yükseklikteki destekler arasında en yüksek ivme {0:F2} px/s²",peak);
            Check(peak>0&&peak<2200,"Altı dar geçişte tutuş değişmeden gövde sıkışma ve geri itme olmadan dala ulaşıyor");
        }
        static void CorridorChecks(){
            var curve=new ClearanceSpline();
            // The natural cubic through (0,0), (2,1), (4,0) has value
            // 11/16 at x=1. A previously active knot must be releasable.
            bool correct=curve.Fit(new[]{0.0,0,1,0,0},new[]{0.0,2,2,2,0})&&Near(curve.At(1),11.0/16)&&
                Near(curve.At(2),1)&&Near(curve.At(3),11.0/16);
            double[] low={0,0,6,0,0,0,5,0,0},high={0,9,9,9,3,9,9,9,0};
            bool fits=curve.Fit(low,high)&&Enumerable.Range(0,low.Length).All(i=>
                curve.At(i)>=low[i]-.001&&curve.At(i)<=high[i]+.001);
            double[] y=Enumerable.Range(0,81).Select(i=>curve.At(i*.1)).ToArray();
            Array.Reverse(low);Array.Reverse(high);
            Check(correct&&fits&&curve.Fit(low,high)&&Enumerable.Range(0,81).All(i=>Near(curve.At(i*.1),y[80-i])),
                "Alttan ve üstten sınırlı uçuş eğrisi iki yönde aynı boşluğu, kalkış ve son tutuş yüksekliğini koruyor");
            low[4]=4;bool invalid=!curve.Fit(low,high);
            low[4]=0;high[0]=-1;
            invalid&=!curve.Fit(low,high);
            high[0]=0;low[1]=double.NaN;
            Check(invalid&&!curve.Fit(null,high)&&!curve.Fit(new double[1],new double[1])&&
                curve.Fit(new double[9],high)&&Near(curve.At(2),0),
                "Kapalı aralık veya eksik ölçü yeni yol üretmiyor ve sonraki geçişe önceki yükseklik taşınmıyor");

            // The first and last supports differ. A third, shorter one can
            // share the tall one's horizontal interval under the bird.
            double peak=0;
            var cover=new Size(26,15);
            foreach(int hz in new[]{21,37}){
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(1237,9),263,100,153,720,227,cover));
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(-977,16),147,138,139,508,259,cover,67));
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(914,41),218,124,151,407,247,cover,86));
            }
            Console.WriteLine("    Dar aralıkta gövde ivmesi {0:F2} px/s²",peak);
            Check(peak>0&&peak<2200,"Üç dar aralıkta iki çizim hızında gövde geri itilmeden aynı dala ve tutuşa ulaşıyor");
        }
        static void TurnPaceChecks(){
            // Vary spacing independently of grade. Extrapolating the two
            // end tangents must not turn a straight line into a corner.
            double[] s={0,.01,.3,1.4,1.8,4};
            var level=s.Select(u=>new Point3D(.6*u,0,.8*u)).ToArray();
            var ramp=s.Select(u=>new Point3D(0,-.6*u,.8*u)).ToArray();
            var a=FlightPace.Measure(level,s,2);
            var b=FlightPace.Measure(ramp,s,2);
            Check(Enumerable.Range(0,s.Length).All(i=>Near(a[i],s[i])&&Near(b[i],s[i]*Math.Sqrt(1.72))),
                "Düz ve eğimli üç boyutlu yolda düzensiz ölçüm fazladan dönüş üretmiyor");
            double[] span={0,1,2};
            var corner=new[]{new Point3D(),new Point3D(1,0,0),new Point3D(1,1,0)};
            var forward=FlightPace.Measure(corner,span,1);
            var reverse=FlightPace.Measure(corner.Reverse().ToArray(),span,1);
            var larger=FlightPace.Measure(corner.Select(p=>new Point3D(3*p.X,3*p.Y,0)).ToArray(),
                new double[]{0,3,6},3);
            // First half: constant unit cost. The next half integrates
            // sqrt(1+34*x*x) from x=0 to .5, with a closed-form primitive.
            double root=Math.Sqrt(34);
            double reference=.5+.25*Math.Sqrt(9.5)+Math.Log(.5*root+Math.Sqrt(9.5))/(2*root);
            Check(Math.Abs(forward[1]-reference)<1e-12&&Enumerable.Range(0,3).All(i=>
                Near(forward[i]+reverse[2-i],forward[2])&&Near(larger[i],3*forward[i])),
                "Dönüşte ek süre iki yöne simetrik dağılıyor, görünüm ölçeğiyle birlikte değişiyor");
            corner[2]=new Point3D(double.NaN,0,0);
            Check(FlightPace.Measure(corner,span,1)==null&&FlightPace.Measure(level,s,0)==null&&
                FlightPace.Measure(level,new double[]{0,.01,.3,.3,1,2},1)==null,
                "Eksik konum, geçersiz beden boyu ve aynı yol mesafesi geçersiz uçuş saati oluşturmuyor");

            // Projected units for this fixture only. A taller crest at the
            // old speed crossed it at over 400 px/s on the upward leg.
            double peak=0,lift=0;
            foreach(int hz in new[]{18,32,55})
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(1199,-46),309,129,160,700,248,
                    new Size(23,12),0,v=>lift=Math.Max(lift,-v.Y)));
            Console.WriteLine("    Sıkışık dönüşte yükselme {0:F2} px/s, orta bölüm ivmesi {1:F2} px/s²",lift,peak);
            Check(lift>0&&lift<320&&peak>0&&peak<2200,
                "Üç çizim hızında son engeli geçerken gövde geri gitmeden ve hedef değişmeden ayaklar aynı dala ulaşıyor");
        }
        static void BeamClearanceChecks(bool nearGrips){
            // The same obstruction with and without a continuous ceiling.
            // Never infer that a failed lower route makes space above it.
            int open=0,covered=0;
            foreach(int side in new[]{-1,1})foreach(double scale in new[]{.7,1,1.45})
            foreach(bool roof in new[]{false,true}){
                var start=new Point(-117,730);
                double span=nearGrips?597:920;
                var end=start+new Vector(side*span,nearGrips?55:-36)*scale;
                var b=ClearanceRoom(start,end,side,scale);
                var room=b.Room;
                if(nearGrips){
                    var body=new Rect(start-new Vector(43,103)*scale,new Size(86*scale,105*scale));
                    room.Layout(body,start);room.Position(b,body);
                }
                Func<double,double,double,double,Rect> box=(x,y,w,h)=>new Rect(start+new Vector(side*x-w/2,-y)*scale,new Size(w*scale,h*scale));
                var first=nearGrips?box(90,131,48,135):box(250,148,48,152);
                var last=nearGrips?box(507,138,48,142):box(670,106,48,110);
                var beam=nearGrips?box(337,225,21,16):box(390,224,21,16);
                var ceiling=box(span/2,322,span+60,16);
                room.Peer=new NeighbourHabitat{Session="fixture",Scale=scale,Body=first,
                    Fixtures=roof?new[]{last,beam,ceiling}:new[]{beam,last}};
                b.Action=Act.Ucuyor;b.Duration=room.ResidentOverflight(b);
                if(b.Duration<1)throw new Exception("Asılı engelin bulunduğu geçiş ölçülemedi");
                var before=room.ForecastBody(end,FlightPath.Push);
                bool top=false,hit=false,cap=false;
                for(int i=1;i<=1024;i++){
                    var after=room.ForecastBody(end,FlightPath.Push+(FlightPath.Contact-FlightPath.Push)*i/1024);
                    hit|=NeighbourHabitat.Blocks(before,after,first)||NeighbourHabitat.Blocks(before,after,last)||NeighbourHabitat.Blocks(before,after,beam);
                    cap|=NeighbourHabitat.Blocks(before,after,ceiling);
                    top|=after.Right>beam.Left&&after.Left<beam.Right&&after.Bottom<=beam.Top-.5;
                    before=after;
                }
                if(roof){
                    if(top||cap)throw new Exception("Üstteki sürekli tavan korunmadı");
                    covered++;
                }else if(top&&!hit)open++;
            }
            Check(open==6&&covered==6,nearGrips?
                "Tutuşa yakın dikmelerde iki yönde ve üç ölçekte yükseliş yalnızca tavan açıkken mümkün":
                "İki yönde ve üç ölçekte asılı engelin üstünden geçiş yalnızca tavan açıkken mümkün");
        }
        static void RoundedCrestChecks(){
            // Near the grips the old slope-based fit stalled halfway through
            // this passage. Measure projected frame velocities on both sides.
            double peak=0,speed=0,step=0;
            foreach(int side in new[]{-1,1})foreach(int hz in new[]{18,32,55}){
                Vector before=new Vector();
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(side*620,57),93,136,144,350,234,
                    new Size(22,17),0,v=>{
                        step=Math.Max(step,(v-before).Length);
                        speed=Math.Max(speed,v.Length);
                        before=v;
                    }));
            }
            Console.WriteLine("    Dik geçişte hız {0:F2} px/s, hız farkı {1:F2} px/s, orta bölüm ivmesi {2:F2} px/s²",speed,step,peak);
            Check(speed>0&&speed<560&&step<180&&peak>0&&peak<2200,
                "Dik geçişte altı eklemli uçuş da takılmadan ve gerilemeden aynı hedefte tutuşla sonlanıyor");
        }
        static void SuspendedCrossingChecks(){
            BeamClearanceChecks(false);
            BeamClearanceChecks(true);
            RoundedCrestChecks();

            // Check every projected frame, including release from contact
            // and foot descent. A single catch-up jump can span hundreds of
            // pixels even if the final grip is otherwise correct.
            double peak=0,speed=0,step=0;
            foreach(int hz in new[]{18,31,53}){
                Vector before=new Vector();
                Action<Vector> measure=v=>{
                    step=Math.Max(step,(v-before).Length);
                    speed=Math.Max(speed,v.Length);
                    before=v;
                };
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(-780,-32),131,128,136,420,255,
                    new Size(22,16),0,measure));
                before=new Vector();
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(1154,41),293,73,138,688,256,
                    new Size(23,12),0,measure));
            }
            Console.WriteLine("    Asılı yüzey geçişinde hız {0:F2} px/s, hız farkı {1:F2} px/s, orta bölüm ivmesi {2:F2} px/s²",speed,step,peak);
            Check(speed>0&&speed<560&&step<180&&peak>0&&peak<2200,
                "Altı eklemli geçişte asılı yüzeyden sıçramadan, gerilemeden ve hedef değişmeden seçilen dala ulaşılıyor");
        }
        static void FlightNeckReleaseChecks(){
            int sampled=0,steps=0;
            foreach(int side in new[]{-1,1})foreach(double scale in new[]{.7,1,1.45}){
                const double centre=-351;
                double unit=100*scale;
                Func<double,double,Rect> box=(x,width)=>
                    new Rect(centre+(side<0?-x-width:x)*scale,236,width*scale,40*scale);
                var previous=box(6,40);var free=box(10,40);
                var core=box(-12,55);var wall=box(48,20);
                var solids=new[]{wall};var empty=new Rect[0];
                var neck=new FlightNeck();
                Func<Rect,double,double,double> press=(head,offset,dt)=>{
                    neck.Clear();
                    neck.Fit(previous,previous,new Vector(),centre,core,core,solids,0,unit,1);
                    return neck.Fit(previous,head,new Vector(side*scale*offset,0),centre,core,core,solids,dt,unit,1);
                };
                double reference=press(free,0,.05);
                foreach(double phase in new[]{-.25,.25}){
                    double load=press(free,phase,.05);
                    var painted=Shift(free,new Vector(load+side*scale*phase,0));
                    if(!Near(load,reference)||NeighbourHabitat.Blocks(previous,painted,wall))
                        throw new Exception("Piksel fazı sürekli yan basıncı değiştirdi");
                }
                // Only the rounded edge penetrates. Keep the hard stop but
                // don't infer a second source of compression from the pixels.
                double stop=press(box(7.8,40),.4,.025);
                if(Math.Abs(stop/scale+side*.2)>1e-5||reference*side>=-2*scale)
                    throw new Exception("Piksel sınırı ile gerçek basınç ayrılmadı");
                sampled++;

                double start=press(free,0,.05);
                var loaded=Shift(free,new Vector(start,0));
                Func<double,double> release=t=>neck.Fit(loaded,free,new Vector(),centre,core,core,empty,.05+t,unit,1)/start;
                double last=1,velocity=0;
                for(int i=1;i<=150;i++){
                    double t=i*.001,amount=release(t),v=(last-amount)*1000;
                    if(amount<0||amount>last||v>15||Math.Abs(v-velocity)> .45||release(t)!=amount||
                        i>=100&&Math.Abs(amount-Math.Exp(-t/NeckContact.ReleaseTime))>1e-8)
                        throw new Exception("Yük kalkınca boyun hızında sıçrama veya geri tepme oluştu");
                    last=amount;velocity=v;steps++;
                }
                start=press(free,0,.05);
                double once=release(.067);
                start=press(free,0,.05);
                release(.004);release(.023);release(.051);
                if(!Near(once,release(.067))||!Near(release(.13),Math.Exp(-2.6)))
                    throw new Exception("Düzensiz çizim aralığı boynun çözülme süresini değiştirdi");
                // A fresh load during release starts a new relaxation.
                start=press(free,0,.05);
                release(.035);
                double reloaded=neck.Fit(loaded,free,new Vector(),centre,core,core,solids,.09,unit,1);
                double next=neck.Fit(loaded,free,new Vector(),centre,core,core,empty,.091,unit,1);
                if(-side*reloaded<1.99*scale||Math.Abs(next/reloaded-1)>.0001)
                    throw new Exception("İkinci yan yükte ilk temasın geri dönüş hızı taşındı");
            }
            Check(sampled==6,"İki yönde ve üç ölçekte piksel sınırı korunuyor, yuvarlama fazı ek boyun basıncı üretmiyor");
            Check(steps==900,"900 ölçümde boyun yükü sıçramadan çözülüyor, tekrar çizimi ve ikinci temas ayrılıyor");
        }
        static void FlightNeckChecks(){
            FlightNeckReleaseChecks();
            int swept=0,released=0,damped=0;
            foreach(int side in new[]{-1,1})foreach(double scale in new[]{.7,1,1.45}){
                const double centre=-351;
                Func<double,double,double,double,Rect> box=(x,y,w,h)=>
                    new Rect(centre+(side<0?-x-w:x)*scale,236+y*scale,w*scale,h*scale);
                var prior=box(6,10,40,40);
                var free=box(10,10,40,40);
                var wall=box(48,0,20,80);
                var core=box(-12,10,55,80);
                var pixel=new Vector(side*.25*scale,0);
                var solids=new[]{wall};var empty=new Rect[0];
                var neck=new FlightNeck();
                double unit=100*scale;
                var corner=box(48,40,20,45);
                var up=box(14,-10,40,40);
                double dx=neck.Fit(prior,up,new Vector(),centre,core,core,new[]{corner},0,unit,1);
                var shifted=Shift(up,new Vector(dx,0));
                if(Math.Abs(dx/scale+side*4)>1e-5||!NeighbourHabitat.Blocks(prior,up,corner)||
                   NeighbourHabitat.Blocks(prior,shifted,corner)||
                   neck.Fit(shifted,up,new Vector(),centre,core,core,new[]{corner},0,unit,1)!=dx)
                    throw new Exception("Başın köşeden geçişi veya aynı anın tekrar çizimi değişti");
                neck.Clear();
                var across=box(8,10,55,80);
                var top=box(48,48,20,32);
                // The folded trunk will strike the wall. A vertical impact
                // and a large sweep right through it are also rigid contacts.
                if(neck.Fit(prior,free,pixel,centre,core,across,solids,0,unit,1)!=0||
                   neck.Fit(box(6,-40,40,40),free,pixel,centre,core,core,new[]{top},1,unit,1)!=0||
                   neck.Fit(prior,box(75,10,40,40),pixel,centre,core,core,solids,2,unit,1)!=0||
                   neck.Fit(prior,free,pixel,centre+side*60*scale,core,core,solids,3,unit,1)!=0)
                    throw new Exception("Gövde yükü veya düşey temas boyna aktarıldı");
                double capped=neck.Fit(prior,box(20,10,40,40),pixel,centre,core,core,solids,4,unit,1);
                if(Math.Abs(capped/scale+side*4.8)>1e-5||
                   !NeighbourHabitat.Blocks(prior,Shift(box(20,10,40,40),new Vector(capped,0)),wall))
                    throw new Exception("Boyun sınırının ötesindeki direnç gövdeden kayboldu");
                // The top edge of the second strip can be inside the wall,
                // or its side can be buried under the top of the first strip.
                var highStart=box(7.8,40,40,40);
                var highEnd=box(10,-20,40,40);
                var strips=new[]{box(48,0,20,24),box(48,24,20,56)};
                double whole=neck.Fit(highStart,highEnd,pixel,centre,core,core,solids,5,unit,1);
                double tiled=neck.Fit(highStart,highEnd,pixel,centre,core,core,strips,5,unit,1);
                var down=box(12,30,40,40);
                var columns=new[]{box(51,60,17,20),box(48,60,3,20)};
                if(Math.Abs(whole/scale+side*2.25)>1e-5||whole!=tiled||
                   neck.Fit(prior,down,pixel,centre,core,core,columns,6,unit,1)!=0)
                    throw new Exception("Parçalara ayrılmış katı cismin iç sınırı yeni bir temas oluşturdu");
                swept++;
                // The same exposed side, with the unloaded head advancing
                // by four pixels in 50 ms, then remaining still. The prior
                // compression must not become the next sample's approach.
                neck.Clear();
                var zero=new Vector();
                neck.Fit(prior,prior,zero,centre,core,core,solids,0,unit,1);
                double inward=neck.Fit(prior,free,zero,centre,core,core,solids,.05,unit,1);
                var loaded=Shift(free,new Vector(inward,0));
                if(-side*inward<=2.01*scale||Math.Abs(inward)>=NeckContact.YieldLimit(free)||
                    NeighbourHabitat.Blocks(prior,loaded,wall)||
                    neck.Fit(loaded,free,zero,centre,core,core,solids,.05,unit,1)!=inward)
                    throw new Exception("Kapanma hızı, boyun payı veya aynı anda ikinci ölçüm değişti");
                double stopped=neck.Fit(loaded,free,zero,centre,core,core,solids,.10,unit,1);
                neck.Clear();
                neck.Fit(prior,prior,zero,centre,core,core,solids,0,unit,1);
                double stale=neck.Fit(prior,free,zero,centre,core,core,solids,.26,unit,1);
                if(Math.Abs(stopped/scale+side*2)>1e-5||Math.Abs(stale/scale+side*2)>1e-5)
                    throw new Exception("Duran veya kesilen ölçümden boyna hız yükü taşındı");
                damped++;
                foreach(int hz in new[]{10,30,100}){
                    neck.Clear();
                    double captured=neck.Fit(prior,free,pixel,centre,core,core,solids,0,unit,1);
                    var projected=Shift(free,new Vector(captured,0));
                    if(Math.Abs(captured/scale+side*2.25)>1e-5||
                       NeighbourHabitat.Blocks(prior,Shift(projected,pixel),wall))
                        throw new Exception("Piksele yuvarlanan başta yük değişti");
                    double relaxed=0;
                    for(int i=1;i<=hz/10;i++)
                        relaxed=neck.Fit(projected,free,pixel,centre,core,core,empty,i/(double)hz,unit,1);
                    if(Math.Abs(relaxed-captured*Math.Exp(-2))>1e-8||
                       neck.Fit(projected,free,pixel,centre,core,core,empty,double.NaN,unit,1)!=0||
                       neck.Fit(projected,free,pixel,centre,core,core,empty,.11,unit,1)!=0)
                        throw new Exception("Boyun yükü çizim sıklığına veya kopmuş geçmişe bağlandı");
                    released++;
                }
            }
            Check(swept==6,"Uçuşta başın yan yükü iki yönde üç ölçekte sınırlı, köşe taranıyor ve derin çarpışma gövdede kalıyor");
            Check(damped==6,"Yanal yük altında boyun kapanma hızını algılıyor, aynı kare, sabit duruş ve kesinti ek hız üretmiyor");
            Check(released==18,"Boynun serbest kalışı kare hızından bağımsız, piksel teması korunuyor ve geçersiz saat izi kesiyor");

            double peak=0,step=0;
            foreach(int hz in new[]{18,32,55}){
                Vector last=new Vector();
                Action<Vector> measure=v=>{step=Math.Max(step,(v-last).Length);last=v;};
                var beam=new Size(22,17);
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(659,-53),86.5,135,78,284,269,beam,0,measure));
                last=new Vector();
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(632,26),88.7,142,165,313,231,beam,0,measure));
                last=new Vector();
                peak=Math.Max(peak,PassageAcceleration(hz,new Vector(687,-45),86.7,137,80,391,267,beam,0,measure));
            }
            Console.WriteLine("    Başın yandan yüklendiği geçişlerde hız farkı {0:F2} px/s, orta bölüm ivmesi {1:F2} px/s²",step,peak);
            Check(step>0&&step<180&&peak>0&&peak<2200,
                "Eklemli modelin dokuz kalkışında başın yan yükü gövdeyi geri sürüklemiyor, hedef ve tutuş korunuyor");
        }
        // Release below the hanging surface previously moved
        // the body by more than two full body heights in one sample.
        static void BeamReleaseChecks(){
            double peak=0;int complete=0,free=0,learned=0,held=0;
            foreach(bool open in new[]{false,true})
            foreach(double half in open?new[]{60.0}:new[]{60.0,46.0})
            foreach(bool left in new[]{false,true})foreach(int hz in new[]{18,32,55}){
                var b=Fresh();var room=b.Room;b.Time=1000;b.Station=b.Target=Place.Tunek;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,scene.Support(p));
                var start=FlightFrame(b,scene);
                double scale=scene.BirdBounds().Height/105;
                var end=start+(left?new Vector(-629.81,47.32):new Vector(608.74,-41.19))*scale;
                var rail=new NeighbourHabitat{Session="beam",Scale=scale,Body=Rect.Empty,
                    Left=end-new Vector(half,0),Right=end+new Vector(half,0)};
                room.Nest=rail;
                room.Sights=new[]{new PerchSight{Surface=rail,Start=0,End=1,Captured=DateTime.UtcNow}};
                room.SetRail(new[]{new Point(Math.Min(start.X,end.X)-100*scale,start.Y),
                    new Point(Math.Max(start.X,end.X)+100*scale,start.Y)},new Rect[0]);
                Func<double,double,Rect> post=(at,high)=>new Rect(start+new Vector((left?-at:at)-24,-high)*scale,
                    new Size(48*scale,(high+4)*scale));
                var roof=new Rect(start+(left?new Vector(-387.99,-246.29):new Vector(284.53,-226.08))*scale,
                    new Size(21*scale,16*scale));
                var first=left?post(75.59,141.88):post(75.75,106.63);
                var last=left?post(554.22,152.13):post(532.99,68.91);
                room.Peer=new NeighbourHabitat{Session="posts",Scale=scale,Body=first,
                    Fixtures=open?new Rect[0]:new[]{roof,last}};
                var solids=open?new[]{first}:new[]{first,roof,last};
                var landingOnly=open?new LandingReachTrace(scene.BirdBounds().Height):null;
                if(!room.ChooseOutside(b,0))throw new Exception("Asılı yüzeyin ötesindeki dal görülmedi");
                b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                var goal=room.FlightGoal(b);var prior=start;bool blocked=false,initial=false;
                int seed=b.Seed;var intent=b.Mind.Intention;
                for(int i=0;i<=hz*b.Duration;i++){
                    double t=i/(double)hz;b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=1000+b.Elapsed;
                    var at=FlightFrame(b,scene);var delta=at-scene.GroundBelowFeet();
                    var pixel=new Vector(Math.Round(delta.X),Math.Round(delta.Y));
                    foreach(var part in scene.ContactParts())if(!part.IsEmpty)
                        foreach(var solid in solids)
                            if(NeighbourHabitat.Penetrates(Shift(part,delta),solid)||NeighbourHabitat.Penetrates(Shift(part,pixel),solid))
                                throw new Exception("Serbest kalan gövde asılı yüzeyi veya dikmeyi deldi");
                    if(room.Stalled)throw new Exception("Asılı yüzeyde kayma sürekli basınç sayıldı");
                    if(t>=.35*b.Duration&&room.Blocked)blocked=true;
                    if(t<.35*b.Duration&&room.Blocked)initial=true;
                    if(open)landingOnly.Observe(room.LegProgress(b),scene.BirdBounds(),scene.GroundBelowFeet(),scene.ContactParts());
                    if(i>0)peak=Math.Max(peak,(at-prior).Length*hz);
                    prior=at;
                }
                bool fixedGoal=room.Touchdown&&room.FlightGoal(b)==goal&&(prior-goal).Length<.01;
                if(!open&&fixedGoal)complete++;
                room.Arrive(b);
                var actual=b.Mind.Travel.Motor.Reach;
                bool unchanged=!blocked&&b.Seed==seed&&b.Mind.Intention==intent;
                if(!open&&unchanged)free++;
                if(!initial||b.Mind.Travel.Timing.Evidence.Any(v=>v!=0))
                    throw new Exception("Kalkış basıncı eksik veya kesintisiz uçuş süresine yazıldı");
                if(open){
                    var reference=new LandingReach();
                    landingOnly.Finish(reference,b.Traits.LearningRate);
                    if(fixedGoal&&unchanged&&peak<600&&actual.Landings==1&&reference.Landings==1&&
                        Near(actual.Ahead,reference.Ahead)&&Near(actual.Behind,reference.Behind))learned++;
                }else if(actual.Landings==0&&actual.Ahead==.90&&actual.Behind==1.18)held++;
            }
            Console.WriteLine("    Asılı yüzeyden ayrılış · {0} tutuş, en yüksek hız {1:F2} px/s",complete,peak);
            Check(complete==12&&peak>0&&peak<600,"İki dal genişliği ve üç kare hızında asılı yüzey ve dikmeler aşılırken hız sınırlı kalıyor, aynı dalda tutuş korunuyor");
            Check(free==12,"Yan yükle başlayan on iki geçişte ilk yükselişten sonra takılma, niyet veya rastgele sayı durumu değişimi yok");
            Check(learned==6&&held==12,"Yükün kalktığı altı açık inişte yalnız konma ölçüleri öğreniliyor, on iki kısıtlı iniş ve uçuş süreleri ayrı tutuluyor");
        }
        // Remove a loaded surface without advancing time, including on
        // final approach. A repaint cannot close the missing distance.
        static void UnloadedFlightChecks(){
            ReleasedDistanceChecks();
            UnloadedFlightChecks(false);
            UnloadedFlightChecks(true);
        }
        static void ReleasedDistanceChecks(){
            int cases=0,blended=0;
            const double ramp=.065;
            Func<double,double> ease=u=>u*u*(3-2*u);
            foreach(double scale in new[]{.5,1.0,2.0})
            foreach(double distance in new[]{.1,2,8,36,64})
            foreach(double advance in new[]{0,1.5,4,10,20,48,80})
            foreach(double damped in new[]{0,.25,.5,.75,.9,1})
            for(int i=0;i<=80;i++){
                double time=i*.0025,span=Math.Min(time,ramp),t=span/ramp;
                // Simpson's rule is exact for the cubic speed ramp.
                double allowed=600*(span*(4*ease(.5*t)+ease(t))/6+time-span);
                double free=advance+distance*(1-damped);
                double moved=distance+advance-RoomTravel.HeldDistance(distance*scale,
                    advance*scale,time,600*scale,damped)/scale;
                if(!SensoryTrace.Finite(moved)||moved< -1e-8||moved>Math.Min(allowed,free)+1e-8)
                    throw new Exception("Release escaped its distance envelope");
                double width=Math.Min(distance+advance,ramp*600)*(1-damped);
                if(Math.Abs(free-allowed)>=width){
                    if(Math.Abs(moved-Math.Min(free,allowed))>1e-8)
                        throw new Exception("Drag outside the release interval");
                }else if(moved<Math.Min(free,allowed)-1e-8)blended++;
                cases++;
            }
            // Identical total compression, with and without forward
            // travel, gives the same blend once the spring has unloaded.
            double fixedLoad=RoomTravel.HeldDistance(18,0,.06,600,0);
            double closing=RoomTravel.HeldDistance(2,16,.06,600,0);
            Check(cases==51030&&blended>0&&NearToe(fixedLoad,closing),
                "51.030 yük çözülmesinde alınan yol serbest konumu ve hız eğrisinin izin verdiği mesafeyi aşmıyor");
        }
        static void UnloadedFlightChecks(bool brief){
            double peak=0,shift=0;
            int paths=0,pressures=0;
            // 75 ms spans an exact number of samples at each finer rate.
            // Measure velocity changes in the loaded direction only.
            var rates=brief?new[]{120,240,480,960}:new[]{18,55,120,240};
            var jumps=new double[rates.Length];
            foreach(bool measured in new[]{false,true})foreach(int side in new[]{-1,1})
            for(int rate=0;rate<rates.Length;rate++)foreach(double scale in new[]{1.0,1.55})
            foreach(double phase in brief?new[]{.28,.44,.59}:new[]{.28,.44,.78}){
                int hz=rates[rate];
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Time=1000;
                var home=new Point(-1150,160);
                var body=new Rect(home.X-25*scale,home.Y-50*scale,50*scale,60*scale);
                room.SetAnchor(Place.Tunek,home);room.SetAnchor(Place.Suluk,home+new Vector(212*scale,0));
                room.Layout(body,home);room.Position(b,body);
                var centre=home+new Vector(side*740*scale,0);
                room.Nest=new NeighbourHabitat{Session="twig",Scale=scale,Body=Rect.Empty,
                    Left=centre-new Vector(60*scale,0),Right=centre+new Vector(60*scale,0)};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(!room.ChooseOutside(b,0))throw new Exception("Yük ölçümü için dal bulunamadı");
                b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
                int seed=b.Seed;var intent=b.Mind.Intention;var goal=room.FlightGoal(b);
                Func<double,Vector> read=t=>{
                    b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=1000+b.Elapsed;
                    room.Layout(body,home);return room.Position(b,body);
                };
                double start=phase*b.Duration;
                var prior=read(start);var placed=Shift(body,prior);
                double wall=side==1?placed.Right+scale:placed.Left-scale;
                var fixture=new Rect(wall+(side==1?0:-24),home.Y-170*scale,24,280*scale);
                var outline=MovingContour(new Point(wall+45*side,home.Y-12*scale));
                room.Peer=measured?new NeighbourHabitat{Session="skin",Body=outline.Bounds,Outline=outline}:
                    new NeighbourHabitat{Session="post",Body=Rect.Empty,Fixtures=new[]{fixture}};
                var solids=room.Peer.OccupiedBody.Concat(room.Peer.Fixtures).ToArray();
                int count=brief?(int)Math.Round(.075*hz):(int)Math.Ceiling(.31*hz);
                for(int i=1;i<=count;i++){
                    double t=start+i/(double)hz;
                    prior=read(t);
                    var pixel=new Vector(Math.Round(prior.X),Math.Round(prior.Y));
                    foreach(var solid in solids)
                        if(NeighbourHabitat.Penetrates(Shift(body,prior),solid)||NeighbourHabitat.Penetrates(Shift(body,pixel),solid))
                            throw new Exception("Serbest kalıştan önce gövde yüzeyin içine girdi");
                    if(room.Stalled||room.Touchdown||(read(t)-prior).Length>1e-6)
                        throw new Exception("Tekrar çizilen temasta konum ya da tutuş değişti");
                }
                if(room.Blocked)pressures++;
                room.Peer=null;
                double release=start+count/(double)hz;
                shift=Math.Max(shift,(read(release)-prior).Length/scale);
                double lastSpeed=0;
                for(int j=1;j<=hz*(b.Duration-release);j++){
                    double t=release+j/(double)hz;
                    var here=read(t);
                    double speed=side*(here.X-prior.X)*hz/scale;
                    peak=Math.Max(peak,speed);
                    jumps[rate]=Math.Max(jumps[rate],Math.Abs(speed-lastSpeed));
                    lastSpeed=speed;
                    if(speed<-.001||room.Blocked||(read(t)-here).Length>1e-6||
                       room.Touchdown&&(home+here-goal).Length>2)
                        throw new Exception("Boşalan yüzeyde sahte tutuş, basınç veya gerileme oluştu");
                    prior=here;
                }
                if((home+read(b.Duration)-goal).Length<.01&&room.Touchdown&&seed==b.Seed&&
                   intent==b.Mind.Intention&&goal==room.FlightGoal(b)&&b.Action==Act.Ucuyor)paths++;
            }
            double span=Math.Abs(AviaryGeometry.WorldX(Life.X(Place.Suluk))-AviaryGeometry.WorldX(Life.X(Place.Tunek)));
            double limit=1.5*(420*6.32/630)*212/span;
            if(brief){
                Console.WriteLine("    Kısa yük sonrası hız farkı · 120–960 Hz · {0:F2}, {1:F2}, {2:F2}, {3:F2} px/s",
                    jumps[0],jumps[1],jumps[2],jumps[3]);
                Check(paths==96&&pressures==96&&shift<1e-6&&peak>0&&peak<=limit+.001,
                    "96 kısa yükte aynı anda ek adım yok, hız sınırı ve ilk dala tutuş korunuyor");
                Check(jumps[0]>0&&Enumerable.Range(1,rates.Length-1).All(i=>jumps[i]<=.55*jumps[i-1]),
                    "Kısa temastan sonra zaman adımı yarılanınca en büyük hız değişimi de yaklaşık yarılanıyor");
                return;
            }
            Console.WriteLine("    Yük kalkışı · {0} temas, {1} tutuş, aynı anda {2:F6} px, en yüksek hız {3:F2} px/s",
                pressures,paths,shift,peak);
            Check(pressures==96&&shift<1e-6,"Sabit yüzey ve ölçülen gövde çekilince 96 uçuşta aynı fizik anında sıçrama yok");
            Check(paths==96&&peak>0&&peak<=limit+.001,"18–240 Hz aralığında serbest kalış hızı sınırlı, ilk hedef, niyet ve tutuş korunuyor");
        }
        static void LaunchSlideChecks(){
            // The same post may arrive whole, tiled or in the opposite order.
            // A gap to a suspended piece, however small, must survive the fit.
            int fits=0,stops=0,recovered=0;
            foreach(bool left in new[]{false,true})foreach(double scale in new[]{.75,1,1.5}){
                Func<double,double,double,double,Rect> box=(x,y,w,h)=>
                    new Rect(310+scale*(left?-x-w:x),scale*y,scale*w,scale*h);
                var rise=Enumerable.Range(0,18).Select(i=>box(i*.1,100-10*i,90,100)).ToList();
                rise.Add(box(300,-70,90,100));rise.Add(box(300,100,90,100));
                var poses=rise.ToArray();var post=box(81,55,30,150);
                var tiles=new[]{box(81,55,30,33),box(81,88,30,60),box(81,148,30,57)};
                Func<Rect[],bool> fitsRise=obstacles=>RoomTravel.LaunchSlide(poses,obstacles,16*scale,left);
                if(fitsRise(new[]{post})&&fitsRise(tiles)&&fitsRise(tiles.Reverse().ToArray())&&
                    fitsRise(new[]{box(81,55,5,150),box(86,55,25,150)}))fits++;
                var dip=(Rect[])poses.Clone();dip[7]=poses[5];
                var narrow=new[]{post,box(282,110,12,30)};
                // Additional clear samples over the post give a previously
                // loaded joint time to recover before the last narrow gap.
                var crossing=Enumerable.Range(1,40).Select(i=>box(1.7+(300-1.7)*i/41,-70,90,100));
                var extended=poses.Take(18).Concat(crossing).Concat(poses.Skip(18)).ToArray();
                int shortClock=RoomTravel.LaunchLoadSpan(16*scale,300*scale,.01,500*scale);
                int longClock=RoomTravel.LaunchLoadSpan(16*scale,300*scale,.04,500*scale);
                int slow=RoomTravel.LaunchLoadSpan(16*scale,300*scale,.04,90*scale);
                if(shortClock>longClock&&slow>longClock&&
                    !RoomTravel.LaunchSlide(extended,narrow,16*scale,left,shortClock)&&
                    !RoomTravel.LaunchSlide(extended,narrow,16*scale,left,slow)&&
                    RoomTravel.LaunchSlide(extended,narrow,16*scale,left,longClock)&&
                    !RoomTravel.LaunchSlide(extended,new[]{post,box(300,110,12,30)},16*scale,left,longClock))recovered++;
                if(!fitsRise(new[]{tiles[0]})&&!fitsRise(new[]{tiles[0],box(81,89,30,116)})&&
                    !fitsRise(new[]{post,box(-19,80,11,45)})&&!fitsRise(new[]{post,box(282,110,12,30)})&&
                    !fitsRise(new[]{post,box(125,-50,20,20)})&&!fitsRise(new[]{box(60,55,30,150)})&&
                    !fitsRise(new[]{box(81,10,30,195)})&&!RoomTravel.LaunchSlide(poses,new[]{post},8*scale,left)&&
                    !RoomTravel.LaunchSlide(dip,new[]{post},16*scale,left))stops++;
            }
            Check(recovered==6,"Kalkış yükü için yeterli süre ve hız varsa dar iniş aralığı açılıyor, gerçek engel korunuyor");
            Check(fits==6,"Kalkıştaki tek ve bölünmüş dikme iki yönde ve üç ölçekte aynı yan açıklığı veriyor");
            Check(stops==6,"Kopuk üst kenar, dar arka alan, sınırlı tutuş, yükselişten dönüş ve inişteki sıkışma açıklık sayılmıyor");
        }
        static void LandingReleaseChecks(){
            int accepted=0,rejected=0;
            foreach(int sign in new[]{-1,1})foreach(double scale in new[]{.7,1.6}){
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                parts[BodyProjection.Head]=new Rect(25*sign*scale,-60*scale,8*scale,8*scale);
                parts[BodyProjection.Tail]=new Rect(-25*sign*scale,-25*scale,8*scale,8*scale);
                var feet=new Point();
                var arriving=new Rect((sign<0?-70:-115)*scale,-70*scale,185*scale,80*scale);
                var wide=new Rect(-180*scale,-80*scale,360*scale,90*scale);
                var expected=new LandingReach();expected.Learn(.70,1.15,1);
                Action<LandingReachTrace> finish=t=>{
                    foreach(double p in new[]{.74,.81,.86,.91})t.Observe(p,arriving,feet,parts,scale);
                };
                Action<LandingReachTrace> clear=t=>t.Observe(.63,wide,feet,parts,scale);
                Action<LandingReachTrace> load=t=>t.Observe(.2,wide,feet,parts,scale,true);
                Action<bool,Action<LandingReachTrace>> run=(valid,observe)=>{
                    var t=new LandingReachTrace(100);var m=new LandingReach();
                    load(t);observe(t);finish(t);t.Finish(m,1);
                    var target=valid?expected:new LandingReach();
                    if(m.Landings!=target.Landings||!Near(m.Ahead,target.Ahead)||!Near(m.Behind,target.Behind))
                        throw new Exception("Yükten sonraki erişim kanıtı değişti · "+(accepted+rejected));
                    if(valid)accepted++;else rejected++;
                };
                run(true,clear);
                run(true,t=>{for(int i=0;i<60;i++)clear(t);});
                run(true,t=>{t.WingLimited(.38);clear(t);});
                run(true,t=>{clear(t);t.Observe(.65,wide,feet,parts,scale,true);t.Observe(.739,wide,feet,parts,scale);});
                run(false,t=>{});
                run(false,t=>t.Observe(.2,wide,feet,parts,scale));
                run(false,t=>t.Observe(.19,wide,feet,parts,scale));
                run(false,t=>t.Observe(.63,wide,feet,null,scale));
                run(false,t=>t.Observe(.63,wide,feet,parts,double.NaN));
                run(false,t=>{clear(t);t.Observe(.63,arriving,feet,parts,scale);});
                run(false,t=>{clear(t);t.WingLimited(.63);});
                run(false,t=>{t.WingLimited(.63);clear(t);});
                run(false,t=>{clear(t);t.Observe(.69,wide,feet,parts,scale,true);});
                run(false,t=>{clear(t);t.Observe(.74,wide,feet,parts,scale,true);});
                run(false,t=>{clear(t);t.WingLimited(.85);});
                run(false,t=>{clear(t);finish(t);t.Observe(.96,wide,feet,parts,scale,true);});
            }
            Check(accepted==16&&rejected==48,"64 dizide ayrı bir serbest poz yükün kalktığını doğruluyor, eksik, çelişkili veya yinelenen kare tek başına yeterli olmuyor");
        }
        static void ClosingWristChecks(){
            int approaches=0,clear=0,landings=0;
            double fastest=0,acceleration=0;
            foreach(int side in new[]{-1,1})
            foreach(int dy in new[]{-600,-117})
            foreach(int hz in new[]{30,60,90,144}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(side,out scene,out branch);var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                int wrist=side<0?0:1,steps=b.Duration*hz;
                // The leading edge is beyond the grip. The comparison
                // has the same horizontal gap but is clear vertically.
                var outline=MovingContour(goal+new Vector(side*117,dy));
                room.Peer=new NeighbourHabitat{Session="flank",Body=outline.Bounds,Outline=outline};
                bool project=hz==30&&dy==-117;
                var motion=new BirdMotion();
                double last=1,rate=0;
                for(int i=steps/2;i<=.96*steps;i++){
                    double t=i/(double)hz;
                    b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=1000+b.Elapsed;
                    if(project){
                        var shift=FlightFrame(b,scene)-scene.GroundBelowFeet();
                        var pixel=new Vector(Math.Round(shift.X),Math.Round(shift.Y));
                        var parts=scene.ContactParts();
                        int first=wrist==0?BodyProjection.LeftWing:BodyProjection.RightWing;
                        for(int j=first;j<first+3;j++)if(!parts[j].IsEmpty)
                            foreach(var strip in outline.Strips)
                                if(NeighbourHabitat.Penetrates(Shift(parts[j],shift),strip)||
                                    NeighbourHabitat.Penetrates(Shift(parts[j],pixel),strip))
                                    throw new Exception("Öndeki kanat siluete girdi");
                        if(room.Blocked)throw new Exception("Uzak taraftaki yüzey gövdeyi itti");
                    }else motion.Sample(b,b.ObservationTime,side<0);
                    if(i>.87*steps)continue;
                    double current=room.WingExtension(wrist),speed=(last-current)*hz;
                    if(current<0||current>1||room.WingExtension(1-wrist)!=1||dy==-600&&current!=1)
                        throw new Exception("Dikey boşluk veya karşı kanat yanlış ölçüldü");
                    acceleration=Math.Max(acceleration,Math.Abs(speed-rate)*hz);
                    fastest=Math.Max(fastest,speed);
                    rate=speed;last=current;
                }
                if(dy==-600)clear++;
                else if(last>.15&&last<.25)approaches++;
                if(project&&room.Touchdown&&b.Seed==seed&&room.FlightGoal(b)==goal&&b.Mind.Intention==intent)landings++;
            }
            Console.WriteLine("    Yandan yaklaşma · açıklık hızı {0:F2}/sn, ivmesi {1:F2}/sn²",fastest,acceleration);
            // Bounds for the normalized extension in this projection only.
            Check(approaches==8&&fastest>0&&fastest<3.6&&acceleration<40,
                "30–144 Hz arasında sekiz yaklaşmada yakın kanadın bileğinde ani daralma sınırlanıyor");
            Check(clear==8&&landings==2,"Dikey açıklıkta iki bilek de serbest, iki yönde iniş gövdeyi itmeden ve ilk hedefi koruyarak bitiyor");
        }
        static void StrokeReserveChecks(){
            int cases=0,partial=0;
            foreach(bool left in new[]{false,true})foreach(double h in new[]{48.0,121.5}){
                var folded=new Rect(-.30*h,-h,.60*h,h);
                var prior=new Rect((left?-.90:-1.18)*h,-h,2.08*h,h);
                Func<Rect,double> front=r=>left?-r.Left:r.Right;
                foreach(double blend in new[]{0,.55,1})foreach(bool paired in new[]{true,false})
                foreach(double mass in new[]{1.0,1.5,2}){
                    var m=new WingSpanMemory();
                    foreach(int i in new[]{0,4})if(paired||i==0){
                        m.Learn(i,1.6,.65,1);
                        m.Learn(i,1.6,.65,mass-1);
                    }
                    // One crossing may also appear in the fine profile.
                    m.LearnProfile(1,1.6,.65,1,new double?[16],new StrokeBias(),false,double.NaN);
                    double yaw=left?-52:52;
                    var current=m.Envelope(folded,prior,left,.625,blend,12,yaw);
                    var wide=m.Envelope(folded,prior,left,.125,blend,12,yaw);
                    double expected=paired?(mass-1)*(front(wide)-front(current)):0;
                    for(int copy=0;copy<3;copy++){
                        double reserve=m.StrokeReserve(folded,prior,left,blend,12,yaw,current);
                        if(!Near(reserve,expected)||!m.Valid()||m.Evidence[0]!=mass||m.Profile[1].Mass!=1)
                            throw new Exception("Kanat rezervi tek geçişi iki kez saydı veya açık kanadı değiştirdi");
                    }
                    cases++;
                }
                foreach(bool gap in new[]{false,true}){
                    var m=new WingSpanMemory();
                    for(int i=0;i<8;i++)if(!gap||i%4!=3)
                        for(int j=0;j<3;j++)m.Learn(i,.55,.7,1);
                    double yaw=left?-52:52;
                    var current=m.Envelope(folded,prior,left,.125,0,10,yaw);
                    double extra=m.StrokeReserve(folded,prior,left,0,10,yaw,current);
                    if(!Near(extra,gap?1.02*h-front(current):0)||gap&&extra<=0)
                        throw new Exception("Görülmeyen vuruş bölümü kapalı kanat sayıldı");
                    partial++;
                }
            }
            Check(cases==72&&partial==8,"80 karşılaştırmada tek geçiş iki kez sayılmıyor, eksik vuruşta açıklık payı korunuyor ve tam katlanmada ek pay kalmıyor");
        }
        static void SensedWristChecks(){
            int landings=0,loaded=0,learned=0;
            double fastest=0,peak=0;
            foreach(int side in new[]{-1,1}){
                AviaryScene scene;NeighbourHabitat branch;
                var b=RoomSubject(side,out scene,out branch);var room=b.Room;
                var goal=room.FlightGoal(b);var intent=b.Mind.Intention;int seed=b.Seed;
                var outline=MovingContour(goal+new Vector(side*126,-103));
                room.Peer=new NeighbourHabitat{Session="flank",Body=outline.Bounds,Outline=outline};
                var memory=b.Mind.Travel.Motor.Wings;
                int wrist=side<0?0:1,steps=37*b.Duration;
                double last=1,previous=0;
                for(int i=(int)(.36*steps);i<=.96*steps;i++){
                    double t=i/37.0;b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=1000+b.Elapsed;
                    FlightFrame(b,scene);
                    double current=room.WingExtension(wrist),speed=(last-current)*37;
                    fastest=Math.Max(fastest,speed);peak=Math.Max(peak,Math.Abs(speed-previous)*37);
                    last=current;previous=speed;
                    double start=memory.Evidence.Skip(4*wrist).Take(4).Sum();
                    scene.SenseFeathers(b);
                    double after=memory.Evidence.Skip(4*wrist).Take(4).Sum();
                    scene.SenseFeathers(b);
                    if(current<1)loaded++;
                    if(after>start)learned++;
                    if(room.Blocked||current<1&&after!=start||after!=memory.Evidence.Skip(4*wrist).Take(4).Sum())
                        throw new Exception("Kısıtlı kanat veya tekrar serbest ölçüm sağladı");
                }
                if(room.Touchdown&&b.Seed==seed&&room.FlightGoal(b)==goal&&b.Mind.Intention==intent)landings++;
            }
            Console.WriteLine("    Duyusal geri bildirimle bilek · {0:F2}/sn, {1:F2}/sn², yüklü {2}, öğrenilen {3}",fastest,peak,loaded,learned);
            Check(landings==2&&loaded>0&&learned>0&&fastest>0&&fastest<4&&peak<50,
                "İki yönde serbest vuruştan öğrenirken bilek yaklaşmada birden kapanmıyor, tutuş ve niyet korunuyor");
        }
        static void FlightRecoveryChecks(){
            StrokeReserveChecks();
            SensedWristChecks();
            ClosingWristChecks();
            LandingReleaseChecks();
            LaunchSlideChecks();
            UnloadedFlightChecks();
            BeamReleaseChecks();
            FlightNeckChecks();
            SuspendedCrossingChecks();
            TurnPaceChecks();
            PaceSamplingChecks();
            EdgeVelocityChecks();
            ProjectionChecks();
            CorridorChecks();
            AsymmetricPassageChecks();
            CurvedPassageChecks();
            ClearanceClockChecks();
            SeparateClearanceChecks();
            FreeLegChecks();LegLimitChecks();MovingContourChecks();
            ContourPressureChecks();AirborneContourChecks();ContourSeamChecks();ContourReplayChecks();
            LoadedFlankChecks();
            FoldSweepChecks();
            RowFoldChecks();
            VerticalFoldChecks();
            ShoulderWindowChecks();
            LoadedCrownChecks();
            TipClearanceChecks();
            LoadedTailSeamChecks();
            FlightHeadChecks();LandingPixelChecks();HeadIntervalChecks();WingWithdrawalChecks();
            TailLoadChecks();TailTransferChecks();
            TailPanelChecks();TailPressureChecks();TailSweepChecks();TailIntervalChecks();
            TailClearanceChecks();
            InterruptedFlareChecks();
            UnsupportedTravelChecks();
            StrokeClockChecks();
            LandingStrokeChecks();
            InterruptedStrokeClockChecks();
            CrossingImpulseChecks();
            CrossingFootChecks();
            SharedGripFrames();
            InterruptedFootChecks();
            MeasuredRailChecks();
            ResidentContactChecks();
            ReboundChecks();
            ChangingClearanceChecks();
            LoadedDishChecks();
            ResidentOverflightChecks();
            InterruptedWingbeat(-1,.74,25);InterruptedWingbeat(1,1.39,17);InterruptedWingbeat(-1,2.38,30);
            MovingGrip(-1,false);MovingGrip(1,false);MovingGrip(1,true);
            RecoveryFootprint(true);RecoveryFootprint(false);AlternatingRoutes();
            ContactSampling();ResistedFlight(10,true);ResistedFlight(25,true);ResistedFlight(25,false);
        }
    }
}
