using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;
using Drawing=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        // The renderer supplies Room.Position with a projection that includes the bird's own lift.
        static Func<Rect> ProjectFlightBody(Bird bird,Rect body,double anchorDistance){
            var flight=new FlightPath(FlightPlan.Capture(bird,Place.Tunek));
            double pixelsPerUnit=anchorDistance/Math.Abs(AviaryGeometry.WorldX(Life.X(Place.Suluk))-AviaryGeometry.WorldX(Life.X(Place.Tunek)));
            return ()=>{
                double phase=bird.Room.LegProgress(bird);
                var box=body;box.Offset(0,-pixelsPerUnit*(flight.Height(bird.Room.PoseProgress(phase))+bird.Room.LiftCorrection(phase)));
                return box;
            };
        }
        static void ProjectedFlightHeight(){
            int samples=0,raised=0;double worst=0,clearanceError=0;
            foreach(double scale in new[]{1.0,1.5})foreach(double elevation in new[]{0.0,21,50,68})
            foreach(bool obstacle in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);
                scene.SetCamera(new Point3D(0,1.27,0),6.32,0,elevation);scene.Pose(b);
                var view=((ModelVisual3D)scene.Children[0]).TransformToAncestor(scene);
                var origin=new Point(-1300,250);Func<Point,Point> screen=q=>origin+scale*(Vector)q;
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,screen(scene.Support(p)));
                var feet=screen(scene.GroundBelowFeet());var mesh=scene.BirdBounds();
                var body=new Rect(screen(mesh.TopLeft),screen(mesh.BottomRight));
                scene.MeasureFlightLayout(room,body,feet,null,scale);
                var goal=feet+new Vector(430*scale,0);
                var branch=new NeighbourHabitat{Session="wood",Left=goal-new Vector(50*scale,0),
                    Right=goal+new Vector(50*scale,0),Body=Rect.Empty,Scale=scale};
                if(obstacle)room.Peer=new NeighbourHabitat{Session="solid",Body=Rect.Empty,
                    Fixtures=new[]{new Rect(feet.X+210*scale,body.Top-95*scale,12*scale,180*scale)}};
                room.Nest=branch;room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(!room.ChooseOutside(b,0))throw new Exception("Uçuş izdüşümü için dal görülmedi");
                b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                var path=b.Mind.Travel.Motor.Path(b);
                foreach(double phase in new[]{.12,.25,.5,.75,.86}){
                    // Separate the bird's own rise from the translation of
                    // the whole image over an obstacle. The trunk now absorbs
                    // some of that translation during the first free swing.
                    var motion=new BirdMotion();
                    var centre=FlightCentre(b,motion,path,phase);
                    double lift=centre.Y-PerchSurface.Surface(motion.X,0).Y;
                    if(Math.Abs(lift-path.Height(phase))>(obstacle?FootPose.DigitRadius:0)+1e-8)
                        throw new Exception("İtiş düzeltmesi fiziksel aralığın dışında");
                    var displacement=view.Transform(new Point3D(0,lift,0))-view.Transform(new Point3D());
                    double expected=body.Top+displacement.Y*scale;
                    // The actual grip can lie off the branch midpoint.
                    double extraPixels=expected-room.ForecastBody(room.FlightGoal(b),phase).Top;
                    if(!obstacle){worst=Math.Max(worst,Math.Abs(extraPixels));samples++;continue;}
                    if(extraPixels<=1)continue;
                    scene.ComposeLocal(new Vector(0,-extraPixels/scale));
                    double gainedHeight=scene.ReadEyes().Shift.Y;
                    clearanceError=Math.Max(clearanceError,Math.Abs(gainedHeight-room.AdditionalHeight(phase)));
                    raised++;
                }
            }
            Console.WriteLine("    Uçuş yüksekliği · {0} izdüşümü · en büyük sapma {1:F6} px",samples,worst);
            Check(samples==40&&worst<.01,"Dört bakış açısında öngörülen gövde yüksekliği çizim motorunun düşey izdüşümüyle örtüşüyor");
            Console.WriteLine("    Kanat altı açıklığı · {0} yükseltilmiş poz · en büyük yükseklik hatası {1:F6}",raised,clearanceError);
            Check(raised>=24&&clearanceError<.0001,"İki ölçekte eğimli görüşte engel üzerindeki bedensel yükseliş kanatların aldığı fiziksel açıklığa eşit");
            foreach(int side in new[]{-1,1})foreach(bool inPath in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var feet=new Point(-230,155);var arrival=feet+new Vector(side*600,0);
                var body=new Rect(feet.X-23,feet.Y-48,46,48);
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(140,0));
                room.Layout(body,feet,null,128);room.Position(b,body);
                room.Nest=new NeighbourHabitat{Session="wood",Scale=1,Body=Rect.Empty,
                    Left=arrival-new Vector(60,0),Right=arrival+new Vector(60,0)};
                var wall=new Rect(feet.X+side*300-1,feet.Y+(inPath?-8:20),2,2);
                room.Peer=new NeighbourHabitat{Session="solid",Body=Rect.Empty,Fixtures=new[]{wall}};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                room.ChooseOutside(b,0);b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                double phase=.5*(FlightPath.Contact+FlightPath.Push);
                if(!room.Travelling||room.NewObstruction(b,arrival,phase))throw new Exception("İlk bakış açısında yol açık olmalı");
                room.Layout(body,feet,null,10);
                if(room.NewObstruction(b,arrival,phase)!=inPath)throw new Exception("Yeni açıdaki yükseklik sabit yüzeyle karşılaştırılmadı");
            }
            Check(true,"Yalnız bakış açısı değiştiğinde sabit yüzey, gövdenin yeni izdüşümüyle kesişiyorsa algılanıyor");
        }
        static void ApproachChecks(){
            ProjectedFlightHeight();
            InclinedFootSupport();
            var now=DateTime.UtcNow;
            using(var bmp=new Drawing.Bitmap(285,115))using(var g=Drawing.Graphics.FromImage(bmp)){
                var peer=new NeighbourHabitat{Session="split",Scale=1,Radius=4,Left=new Point(10,55),Right=new Point(270,55),Body=new Rect(150,15,65,58)};
                g.Clear(Drawing.Color.Wheat);g.FillRectangle(Drawing.Brushes.SaddleBrown,10,55,261,8);
                var runs=PerchSight.VisibleRuns(bmp,new Drawing.Rectangle(0,0,285,115),peer,now).ToArray();
                var bird=Fresh();var room=bird.Room;var feet=new Point(355,55);room.Peer=peer;room.Seen=peer.Body;room.SeenAt=now;
                var shape=new Rect(342,26,26,32);room.Layout(shape,feet);room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(50,0));
                room.Sights=runs;var a=room.Candidate(now);room.Sights=runs.Reverse().ToArray();var b=room.Candidate(now);
                Check(runs.Length==2&&a.HasValue&&b==a&&a.Value.X>215,"Dalın iki ayrı görünür kısmından yakındaki kısa kısım tarama sırasından bağımsız seçilebiliyor");
                var endOn=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                endOn[0]=shape;
                endOn[BodyProjection.Head]=new Rect(350,26,10,12);
                endOn[BodyProjection.Tail]=new Rect(346,46,18,8);
                room.Layout(shape,feet,endOn);
                Check(room.Candidate(now)==a,"Baş ve kuyruk aynı hizada görünürken açık dalın kavrama noktası ölçülebilen gövdeye dayanıyor");
                room.Layout(shape,feet);
                bird.Mind.Intention=Intent.Look;bird.Station=bird.Target=Place.Tunek;room.ChooseOutside(bird,0);
                var airborneShape=ProjectFlightBody(bird,shape,50);
                bird.Duration=room.Begin(bird,Place.Tunek,Act.Bakiniyor);bird.Action=Act.Ucuyor;
                bird.Elapsed=0;bird.Fraction=.25;
                var before=room.Position(bird,airborneShape());
                room.Peer=new NeighbourHabitat{Session=peer.Session,Scale=1,Left=peer.Left,Right=peer.Right,Body=new Rect(a.Value.X-15,15,32,58)};
                int duration=bird.Duration;room.CheckSupport(bird);
                var corrected=room.Position(bird,airborneShape());
                Point end=feet;
                for(int i=6;i<=duration*20;i++){
                    double time=i/20.0;bird.Elapsed=(int)time;bird.Fraction=time-bird.Elapsed;end=feet+room.Position(bird,airborneShape());
                }
                room.Arrive(bird);
                Check(room.Abroad&&bird.Duration==duration&&(before-corrected).Length<.02&&end.X<a.Value.X-30,
                    "Seçilmiş iniş noktası dolduğunda aynı dalda açık yere yönelme kanat saatini ve o andaki konumu koruyor");
            }
            foreach(int sign in new[]{1,-1}){
                var bird=Fresh();bird.Station=bird.Target=Place.Tunek;bird.Mind.Intention=Intent.Look;
                var room=bird.Room;var feet=new Point(sign*250,160);var body=new Rect(feet.X-25,90,50,80);
                room.Layout(body,feet);room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(90,0));
                room.Nest=new NeighbourHabitat{Session="near",Left=new Point(sign*229,160),Right=new Point(sign*245,160),Body=Rect.Empty,Scale=1};
                room.Peer=new NeighbourHabitat{Session="side",Body=new Rect(sign>0?109:-198,100,89,80)};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Captured=DateTime.UtcNow,Start=0,End=1}};
                room.ChooseOutside(bird,0);bird.Duration=room.Begin(bird,Place.Tunek,Act.Bakiniyor);bird.Action=Act.Ucuyor;
                double previous=feet.X,back=0;bool blocked=false;
                for(int i=0;i<=120;i++){
                    double time=i*bird.Duration/120.0;bird.Elapsed=(int)time;bird.Fraction=time-bird.Elapsed;
                    double x=feet.X+room.Position(bird,body).X;back+=Math.Max(0,sign*(x-previous));previous=x;blocked|=room.Blocked;
                }
                Check(bird.Duration>=2&&!blocked&&back<.001,"Yakın cismin açık tarafında yatay geri itme yok · yön "+sign);
                RenderApproach(sign);
            }
            MovingObstacle();DecisionAndClocks();RepeatedRouteDecisions();RenderApproach(1,true);
            OverheadCrossings();WatchFromPerch();FlightRecoveryChecks();DesktopContinuity();
            LandingOrientationChecks();
            LandingFootprintScale();
        }
        static void LandingFootprintScale(){
            int paths=0;
            foreach(bool landmarks in new[]{false,true})foreach(bool beforeLaunch in new[]{false,true})
            foreach(double initial in new[]{.7,1.8})foreach(double current in new[]{.85,1.45})
            foreach(int facing in new[]{-1,1}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var feet=new Point(-230,165);var arrival=new Point(370,140);
                var measured=new[]{new Rect(-30,-20,42,20),new Rect(-14,-38,12,10),new Rect(15,-13,22,6)};
                var body=new Rect(-30,-38,67,38);
                Func<Rect,double,Rect> project=(part,scale)=>{
                    if(facing>0)part.X=-part.Right;
                    part.Scale(scale,scale);part.Offset((Vector)feet);return part;
                };
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                parts[0]=project(measured[0],initial);
                parts[BodyProjection.Head]=project(measured[1],initial);parts[BodyProjection.Tail]=project(measured[2],initial);
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(100*initial,0));
                var observed=project(body,initial);room.Layout(observed,feet,landmarks?parts:null);room.Position(b,observed);
                room.Nest=new NeighbourHabitat{Session="dal",Body=Rect.Empty,Scale=1,Left=arrival-new Vector(100,0),Right=arrival+new Vector(100,0)};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(beforeLaunch)room.SetAnchor(Place.Suluk,feet+new Vector(100*current,0));
                room.ChooseOutside(b,0);b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                if(!room.Travelling)throw new Exception("Testte uzak dala yol ölçülemedi");
                room.SetAnchor(Place.Suluk,feet+new Vector(100*current,0));
                // A new animated view may already have arrived. Its scale must
                // not be used as the acquisition scale of the takeoff posture.
                room.Layout(project(body,current),feet);
                foreach(bool left in new[]{false,true}){
                    var target=(landmarks?measured:new[]{body}).Select(p=>{
                        if(landmarks?!left:facing>0)p.X=-p.Right;
                        p.Scale(current,current);p.Offset((Vector)arrival);return p;
                    }).ToArray();
                    for(int x=-40;x<=40;x+=4)for(int y=-40;y<=0;y+=4){
                        var obstacle=new Rect(arrival.X+(x+.12)*current,arrival.Y+(y-.15)*current,current,current);
                        bool clear=!target.Any(p=>p.Left<obstacle.Right&&obstacle.Left<p.Right&&p.Top<obstacle.Bottom&&obstacle.Top<p.Bottom);
                        if(room.FitsAt(arrival,left,new[]{obstacle})!=clear)
                            throw new Exception("Konma alanına eski ekran boyunda gövde yerleştirildi · "+landmarks+" / "+beforeLaunch+" / "+x+" / "+y);
                    }
                    paths++;
                }
            }
            Check(paths==64,"64 ölçek ve yön birleşiminde konma izdüşümü, 14.784 ayrı engel konumunda ölçülen bedenle örtüşüyor");
        }
        static void InclinedFootSupport(){
            var now=DateTime.UtcNow;int cases=0;
            foreach(int xSign in new[]{-1,1})foreach(int ySign in new[]{-1,1})
            foreach(bool swap in new[]{false,true})foreach(bool reverse in new[]{false,true}){
                Func<double,double,Point> p=(x,y)=>new Point(-974+xSign*(swap?y:x),135+ySign*(swap?x:y));
                var feet=new Rect(p(0,0),p(12,6));
                Action<Point,Point,double> measure=(a,b,wanted)=>{
                    double gap=RoomTravel.GapToFeet(feet,reverse?b:a,reverse?a:b);
                    if(!Near(gap,wanted))throw new Exception("Dal–ayak uzaklığı · "+gap+" / "+wanted);
                    cases++;
                };
                measure(p(-10,-8),p(18,20),0);             // crosses a corner region
                measure(p(-4,2),p(8,14),0);               // tangent at (0,6)
                measure(p(-8,-1),p(9,16),1/Math.Sqrt(2)); // nearest point is inside the segment
                measure(p(-6,11),p(-3,10),5);            // nearest point is its end
                measure(p(16,9),p(16,9),5);               // a point report
                measure(p(2,-40),p(2,2),0);
                measure(p(-15,-3),p(30,-3),3);
                var contactA=p(-10,-8);var contactB=p(18,20);
                var body=new Rect(p(-4,-24),p(16,6));
                var peer=new NeighbourHabitat{Session="test",Body=body,Feet=feet,Left=p(-20,-1),Right=p(20,-1)};
                var room=new RoomTravel{Peer=peer,Seen=body,SeenAt=now};
                room.SetRail(reverse?new[]{contactB,contactA}:new[]{contactA,contactB},null);
                if(!room.PeerOnHome(now))throw new Exception("Ayakların değdiği eğik dal yakın komşu dalla karıştı");
                cases++;
            }
            Check(cases==128,"128 geometri ve algı kontrolünde eğik dalın hangi ayak bölgesine en yakın olduğu uç sırası ve ekran yönünden bağımsız");
        }
        static void LandingOrientationChecks(){
            ProjectedHeadingChecks();
            LandingSampleOrder();
            LandingScaleChecks();
            LandingPostureChecks();
            LandingReachProjection();
            LandingReachQuality();
            var left=new LandingReach();var right=new LandingReach();
            var one=new LandingReachTrace(100);var repeated=new LandingReachTrace(100);
            var reversed=new LandingReachTrace(100);var reversingMemory=new LandingReach();
            var incomplete=new LandingReachTrace(100);var partialMemory=new LandingReach();
            Func<double,Rect[]> silhouette=headX=>{
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                parts[BodyProjection.Tail]=new Rect(0,-50,20,20);
                parts[BodyProjection.Head]=new Rect(headX,-70,20,20);
                return parts;
            };
            var facingLeft=silhouette(-30);var facingRight=silhouette(30);var ambiguous=silhouette(3);
            var leftward=new Rect(-65,-80,215,100);var rightward=new Rect(-150,-80,215,100);
            foreach(double progress in new[]{.76,.81,.86,.91}){
                one.Observe(progress,leftward,new Point(),facingLeft);
                for(int i=0;i<60;i++)repeated.Observe(progress,rightward,new Point(),facingRight);
                reversed.Observe(progress,new Rect(-300,-80,600,100),new Point(),ambiguous);
                reversed.Observe(progress,progress<.85?leftward:rightward,new Point(),progress<.85?facingLeft:facingRight);
                incomplete.Observe(progress,leftward,new Point(),progress>.90?ambiguous:facingLeft);
            }
            one.Finish(left,1);repeated.Finish(right,1);repeated.Finish(right,1);
            Check(left.Ahead<.90&&left.Behind>1.18&&left.Landings==1&&right.Landings==1&&left.Ahead==right.Ahead&&left.Behind==right.Behind,
                "İnişin dört evresinde ölçülen erişim iki yönde de aynı güncellemeyi üretir, tekrarlanan kare ek öğrenme sağlamaz");
            one.Observe(.8,new Rect(-60,-80,200,100),new Point(),facingLeft);one.Finish(left,1);
            Check(left.Landings==1,"Eksik iniş gözlemi motor bağlantısını değiştirmiyor");
            reversed.Finish(reversingMemory,1);incomplete.Finish(partialMemory,1);
            Check(reversingMemory.Landings==1&&reversingMemory.Ahead==right.Ahead&&reversingMemory.Behind==right.Behind&&
                partialMemory.Landings==0,"Dönüşte ön ve arka erişim ölçülen bedene göre ayrılıyor, belirsiz evre ikisini de güçlendirmiyor");
            foreach(double limitedAt in new[]{.739,.74,.85,.939,.94,.98}){
                var trace=new LandingReachTrace(100);var memory=new LandingReach();
                foreach(double p in new[]{.76,.81,.86,.91})trace.Observe(p,rightward,new Point(),facingRight);
                trace.WingLimited(limitedAt);trace.Finish(memory,1);
                bool measured=limitedAt<.74||limitedAt>=.94;
                Check(memory.Landings==(measured?1:0)&&memory.Ahead==(measured?right.Ahead:.90)&&
                    memory.Behind==(measured?right.Behind:1.18),
                    "Ölçüm sırasında kısıtlanan kanat serbest konma erişimini güncellemiyor · "+limitedAt);
            }
        }
        static void ProjectedHeadingChecks(){
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            int cases=0;
            foreach(double x in new[]{-16384.0,0,3456.75})foreach(double headWidth in new[]{9.0,28})
            foreach(double separation in new[]{-.25,-.125,0,.125,.25}){
                parts[BodyProjection.Tail]=new Rect(x-7,-50,14,30);
                parts[BodyProjection.Head]=new Rect(x+separation-headWidth/2,-80,headWidth,19);
                foreach(double threshold in new[]{0.0,.125,.1875}){
                    bool? expected=separation==0||Math.Abs(separation)<threshold?(bool?)null:separation<0;
                    if(BodyProjection.FacingLeft(parts,threshold)!=expected)
                        throw new Exception("Gövdenin yatay izdüşümü: "+separation+" / "+threshold);
                    cases++;
                }
            }
            foreach(double missing in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity}){
                var saved=parts[BodyProjection.Head];
                parts[BodyProjection.Head]=new Rect(missing,-80,8,19);
                if(BodyProjection.FacingLeft(parts).HasValue)throw new Exception("Eksik baş ölçümü bir yön verdi");
                parts[BodyProjection.Head]=saved;
                if(BodyProjection.FacingLeft(parts,missing).HasValue)throw new Exception("Ölçülemeyen eşik bir yön verdi");
            }
            Check(cases==90,"90 izdüşümde baş ve kuyruk aynı yatay merkeze geldiğinde yön belirsiz, ölçülen küçük ayrımlar iki yanda da korunuyor");
        }
        static void LandingSampleOrder(){
            var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
            parts[BodyProjection.Head]=new Rect(36,-44,23,20);
            parts[BodyProjection.Tail]=new Rect(-49,-21,23,18);
            var measured=new Rect(-100,-60,178,65);var displaced=new Rect(-125,-60,310,65);
            int cases=0;
            foreach(double badAt in new[]{.74,.79,.84,.89})
            foreach(bool reversed in new[]{false,true})foreach(string mode in new[]{"repeat","conflict","reacquire","prior","late","missing","before"}){
                var trace=new LandingReachTrace(100);var memory=new LandingReach();
                foreach(double phase in new[]{.74,.79,.84,.89}){
                    if(phase!=badAt){trace.Observe(phase,measured,new Point(),parts);continue;}
                    if(mode=="late"||mode=="missing")continue;
                    if(mode=="before"){
                        double justBefore=BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(phase)-1);
                        trace.Observe(justBefore,measured,new Point(),parts);continue;
                    }
                    double instant=phase;
                    if(mode=="prior"){trace.Observe(phase,measured,new Point(),parts);instant+=.01;}
                    bool conflict=mode!="repeat";
                    trace.Observe(instant,conflict&&reversed?displaced:measured,new Point(),parts);
                    for(int i=0;i<32;i++)trace.Observe(instant,conflict&&!reversed?displaced:measured,new Point(),parts);
                    if(mode=="reacquire")trace.Observe(phase+.006,measured,new Point(),parts);
                }
                trace.Observe(.95,measured,new Point(),parts);
                if(mode=="late")trace.Observe(badAt,displaced,new Point(),parts);
                trace.Finish(memory,1);
                var expected=new LandingReach();
                if(mode=="repeat"||mode=="reacquire"||mode=="prior")expected.Learn(.78,1,1);
                if(memory.Landings!=expected.Landings||!Near(memory.Ahead,expected.Ahead)||!Near(memory.Behind,expected.Behind))
                    throw new Exception("Bir iniş evresi tekrar veya geç kareden erişim öğrendi · "+badAt+" / "+mode);
                cases++;
            }
            Check(cases==56,"56 iniş dizisinde her evrenin başlangıcı, tekrar ve çelişki ayrılıyor, aynı evrenin önceki veya sonraki açık ölçümü korunuyor");
        }
        static void LandingScaleChecks(){
            int cases=0;
            foreach(double initialScale in new[]{.75,1.0,1.5})
            foreach(double newScale in new[]{.65,1.0,1.85})
            foreach(bool left in new[]{false,true})foreach(bool redraw in new[]{false,true}){
                Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
                var feet=new Point(-740,210);
                room.SetAnchor(Place.Suluk,feet+new Vector(100*initialScale,0));
                room.Layout(new Rect(feet.X-23*initialScale,feet.Y-60*initialScale,46*initialScale,100*initialScale),feet);
                bird.Duration=room.Begin(bird,Place.Tunek,Act.Izliyor);bird.Action=Act.Ucuyor;
                if(!room.Travelling)throw new Exception("Ölçek kontrolünde kalkış geometrisi bulunamadı");
                foreach(double phase in new[]{.75,.80,.85,.90,.96}){
                    double age=phase*bird.Duration;bird.Elapsed=(int)age;bird.Fraction=age-bird.Elapsed;bird.Time=bird.Elapsed;
                    double scale=phase<.82?initialScale:newScale;
                    foreach(double current in redraw?new[]{scale,scale*1.25}:new[]{scale}){
                        room.SetAnchor(Place.Suluk,feet+new Vector(100*current,0));
                        var body=new Rect(feet.X-(left?72:95)*current,feet.Y-70*current,167*current,75*current);
                        var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                        parts[BodyProjection.Head]=new Rect(feet.X+(left?-18:18)*current,feet.Y-35*current,8*current,8*current);
                        parts[BodyProjection.Tail]=new Rect(feet.X+(left?18:-18)*current,feet.Y-20*current,8*current,8*current);
                        room.Layout(body,feet,parts);room.Position(bird,body);
                    }
                }
                room.Arrive(bird);
                var memory=bird.Mind.Travel.Motor.Reach;var expected=new LandingReach();
                expected.Learn(.72,.95,bird.Traits.LearningRate);
                if(memory.Landings!=1||!Near(memory.Ahead,expected.Ahead)||!Near(memory.Behind,expected.Behind))
                    throw new Exception("Pencere ölçeği aynı konmanın beden belleğini değiştirdi · "+initialScale+" / "+newScale+" / "+redraw+" / "+memory.Landings);
                cases++;
            }
            Check(cases==36,"36 konmada tüneğin görünür ölçeği değiştiğinde ön ve arka beden erişimi aynı öğreniliyor");
            int uncertain=0;
            foreach(double scale in new[]{.5,2.0})foreach(double absent in new[]{0,double.NaN,double.PositiveInfinity})
            foreach(bool newView in new[]{false,true}){
                var trace=new LandingReachTrace(100,100);var lostAtLaunch=new LandingReachTrace(100,absent);
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                parts[BodyProjection.Tail]=new Rect(0,-20*scale,8*scale,9*scale);
                var body=new Rect(-95*scale,-70*scale,167*scale,75*scale);
                foreach(double phase in new[]{.75,.80,.85,.90}){
                    parts[BodyProjection.Head]=new Rect(30*scale,-50*scale,8*scale,9*scale);
                    trace.Observe(phase,body,new Point(),parts,phase==.85?absent:100*scale);
                    lostAtLaunch.Observe(phase,body,new Point(),parts,100*scale);
                    if(phase==.85){
                        parts[BodyProjection.Head]=new Rect(10*scale,-50*scale,8*scale,9*scale);
                        trace.Observe(phase+.001,body,new Point(),parts,100*scale);
                        parts[BodyProjection.Head]=new Rect(30*scale,-50*scale,8*scale,9*scale);
                        if(newView)trace.Observe(phase+.002,body,new Point(),parts,100*scale);
                    }
                }
                var memory=new LandingReach();var missing=new LandingReach();trace.Finish(memory,1);lostAtLaunch.Finish(missing,1);
                if(memory.Landings!=(newView?1:0)||missing.Landings!=0)
                    throw new Exception("Eksik ölçek veya seçilemeyen beden yönü konma ölçümünü doğruladı");
                uncertain++;
            }
            Check(uncertain==12,"12 dizide eksik ölçek veya belirsiz yön atlanıyor, sonraki açık ölçüm konma evresini tamamlayabiliyor");
        }
        static void LandingPostureChecks(){
            int steps=0,bent=0,transition=0;
            foreach(Act pose in new[]{Act.Yuruyor,Act.Yiyor,Act.Iciyor,Act.Taranıyor,Act.Uyuyor})
            foreach(bool changed in new[]{false,true})
            foreach(bool standingReference in new[]{false,true})foreach(bool facingLeft in new[]{false,true})
            foreach(double scale in new[]{.7,1.6})foreach(double movingHeight in new[]{55.0,160.0}){
                Rect unused;var bird=SharedTimingRoute(out unused);var room=bird.Room;
                var feet=new Point(-740,210);
                if(standingReference){
                    bird.Action=Act.Bakiniyor;
                    var standing=new Rect(feet.X-25,feet.Y-90,50,100);
                    room.Layout(standing,feet);room.Position(bird,standing);
                }
                room.SetAnchor(Place.Suluk,feet+new Vector(100*scale,0));
                bird.Action=pose;
                var launch=new Rect(feet.X-26*scale,feet.Y-(movingHeight-5)*scale,52*scale,movingHeight*scale);
                room.Layout(launch,feet);room.Position(bird,launch);
                // A new activity can be selected before the next projection arrives.
                if(changed)bird.Action=Act.Izliyor;
                bird.Duration=room.Begin(bird,Place.Tunek,Act.Izliyor);bird.Action=Act.Ucuyor;
                if(!room.Travelling)throw new Exception("Test konmasının rotası açılamadı");
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                int bearing=facingLeft?-1:1;
                parts[BodyProjection.Head]=new Rect(feet.X+20*bearing*scale,feet.Y-50*scale,8*scale,8*scale);
                parts[BodyProjection.Tail]=new Rect(feet.X-20*bearing*scale,feet.Y-20*scale,8*scale,8*scale);
                var landing=new Rect(feet.X-(facingLeft?72:95)*scale,feet.Y-62*scale,167*scale,66*scale);
                foreach(double phase in new[]{.75,.80,.85,.90,.96}){
                    double age=phase*bird.Duration;bird.Elapsed=(int)age;bird.Fraction=age-bird.Elapsed;bird.Time=bird.Elapsed;
                    room.SetAnchor(Place.Suluk,feet+new Vector(100*scale,0));
                    room.Layout(landing,feet,parts);
                    if(phase==.85)room.SetAnchor(Place.Suluk,feet+new Vector(60*scale,0));
                    room.Position(bird,landing);
                }
                room.Arrive(bird);
                var actual=bird.Mind.Travel.Motor.Reach;var expected=new LandingReach();
                if(standingReference)expected.Learn(.72,.95,bird.Traits.LearningRate);
                if(actual.Landings!=expected.Landings||!Near(actual.Ahead,expected.Ahead)||!Near(actual.Behind,expected.Behind))
                    throw new Exception("Kalkış pozu bedensel konma ölçeğini değiştirdi · "+pose+" / "+changed+" / "+standingReference+" / "+movingHeight);
                if(changed)transition++;else if(pose==Act.Yuruyor)steps++;else bent++;
            }
            Check(steps==16,"16 konmada hareketli kalkış pozundan bağımsız erişim öğreniliyor, sabit gövde ölçüsü olmayan konma erteleniyor");
            Check(bent==64,"64 konmada yem, su, bakım ve uyku duruşları sabit boy ölçüsünü değiştirmiyor ve eksik ölçünün yerini almıyor");
            Check(transition==80,"80 konmada yeni görüntü gelmeden değişen etkinlik eski duruşa yeni boy ölçüsü kazandırmıyor");
        }
        static void LandingReachProjection(){
            int paths=0,errors=0,overhead=0;
            foreach(int sign in new[]{-1,1})foreach(double first in new[]{.75,1.6})
            foreach(double scale in new[]{.7,1,1.7})foreach(bool resize in new[]{false,true})
            foreach(double reach in new[]{.9,1.45}){
                Rect unused;var b=SharedTimingRoute(out unused);var room=b.Room;
                var feet=new Point(-740,210);
                room.Peer.Left=feet+new Vector((sign<0?-900:400)*scale,0);
                room.Peer.Right=feet+new Vector((sign<0?-400:900)*scale,0);
                room.Seen=room.Peer.Body=new Rect(feet.X+(sign*550-25)*scale,feet.Y-110*scale,50*scale,80*scale);
                b.Mind.Travel.Motor.Reach.Ahead=reach;
                room.SetAnchor(Place.Suluk,feet+new Vector(100*first,0));
                var standing=new Rect(feet.X-23*first,feet.Y-95*first,46*first,100*first);
                b.Action=Act.Bakiniyor;room.Layout(standing,feet);room.Position(b,standing);
                b.Action=Act.Yuruyor;
                // A visible run extends past both sides of the blocker. Keep
                // the horizontal outline fixed while changing the body height.
                Func<double,double,double> distance=(height,halfWidth)=>{
                    double measured=resize?first:scale;
                    room.SetAnchor(Place.Suluk,feet+new Vector(100*measured,0));
                    var move=new Rect(feet.X-halfWidth*measured,feet.Y-(height-5)*measured,2*halfWidth*measured,height*measured);
                    room.Layout(move,feet);room.Position(b,move);
                    room.SetAnchor(Place.Suluk,feet+new Vector(100*scale,0));
                    room.ExpectedTravel(b,Place.Tunek);
                    var grip=room.Candidate(DateTime.UtcNow);
                    if(!grip.HasValue)throw new Exception("Ölçülebilir bir dal kesiti kayboldu");
                    return (grip.Value-feet).Length/scale;
                };
                double reference=distance(100,23);
                if((reference<550)!=(reach==.9)||distance(55,160)<550)
                    throw new Exception("Ölçülen beden genişliği veya öğrenilmiş erişim konma hesabına girmedi");
                foreach(double step in new[]{55.0,160.0}){
                    if(!Near(reference,distance(step,23)))errors++;
                    paths++;
                }
                if(reach>1){
                    // This time only the tall silhouette meets the obstacle.
                    room.Seen=room.Peer.Body=new Rect(feet.X+(sign*550-25)*scale,feet.Y-122*scale,50*scale,20*scale);
                    if(distance(55,23)>550||distance(160,23)<550)
                        throw new Exception("Dikey boşluk güncel duruşa göre ölçülmedi");
                    overhead++;
                }
            }
            if(errors!=0)throw new Exception("Anlık duruş dal üzerindeki boşluğu değiştirdi · "+errors+" / "+paths);
            Check(paths==96,"96 izdüşümde duruş değişince öğrenilen yatay erişim ve gerçekten ölçülen genişlik korunuyor");
            Check(overhead==24,"24 karşılaştırmada yalnız yüksek duruşla kesişen bir engel iki pozda farklı boşluk bırakıyor");
        }
        static void LandingReachQuality(){
            int paths=0,errors=0;
            foreach(bool left in new[]{false,true})foreach(double scale in new[]{.5,1.5})
            foreach(double missing in new[]{.75,.80,.85,.90})foreach(double extent in new[]{-10.0,301,900})
            foreach(bool ahead in new[]{false,true})foreach(int order in new[]{0,1,2,3}){
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                parts[BodyProjection.Head]=new Rect((left?-24:24)*scale,-46,8,12);
                parts[BodyProjection.Tail]=new Rect((left?24:-24)*scale,-22,8,12);
                var trace=new LandingReachTrace(100);var memory=new LandingReach();
                Func<double,double,Rect> pose=(a,b)=>new Rect(-(left?a:b)*scale,-80,(a+b)*scale,90);
                var valid=pose(72,95);var invalid=ahead?pose(extent,95):pose(72,extent);
                foreach(double phase in new[]{.75,.80,.85,.90}){
                    if(phase!=missing||order==1)trace.Observe(phase,valid,new Point(),parts,scale);
                    if(phase!=missing)continue;
                    trace.Observe(phase,invalid,new Point(),parts,scale);
                    if(order>=2)trace.Observe(phase+(order==3?.01:0),valid,new Point(),parts,scale);
                }
                trace.Finish(memory,1);
                if(memory.Landings!=(order==0?0:1)||!Near(memory.Ahead,order==0?.90:.864)||
                    !Near(memory.Behind,order==0?1.18:1.134))errors++;
                paths++;
            }
            if(errors!=0)throw new Exception("Geçersiz ölçüm konma belleğine girdi · "+errors+" / "+paths);
            Check(paths==384,"384 iniş dizisinde ölçüm aralığı dışındaki poz eksik evreyi tamamlamıyor ve aynı evredeki sağlam ölçümü bozmuyor");
            var measured=new LandingReach();
            foreach(double rate in new[]{0,-1,double.NaN,double.NegativeInfinity,double.PositiveInfinity})
                measured.Learn(.7,1.2,rate);
            foreach(double bad in new[]{-1,3.01,double.NaN,double.NegativeInfinity,double.PositiveInfinity}){
                measured.Learn(bad,.8,1);measured.Learn(.8,bad,1);
            }
            if(!measured.Valid()||measured.Landings!=0||measured.Ahead!=.90||measured.Behind!=1.18)
                throw new Exception("Kanıtsız konma sayıldı");
            measured.Learn(3,.1,1);
            Check(measured.Valid()&&measured.Landings==1&&Near(measured.Ahead,1.32)&&Near(measured.Behind,.974),
                "Eksik ölçü ve geçersiz öğrenme katsayısı sayacı ilerletmiyor, sınırdaki erişim ve kısa izdüşüm korunuyor");
        }
        static void OverheadCrossings(){
            NarrowRouteCrossings();
            SteepGripClearance();
            TurningFlightClearance();
            FlightClearanceAfterResize();
            foreach(int direction in new[]{-1,1}){
                int frames=0,contacts=0,penetrations=0,landed=0;double reverse=0;
                foreach(double headroom in new[]{2.0,12,32,55,110,400}){
                    var bird=Fresh();var room=bird.Room;
                    bird.Station=bird.Target=Place.Tunek;bird.Mind.Intention=Intent.Look;
                    var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(bird);
                    var feet=scene.GroundBelowFeet();var body=scene.BirdBounds();
                    foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,scene.Support(p));
                    room.Layout(body,feet,scene.ContactParts());
                    var destination=feet+new Vector(direction*450,0);
                    room.Nest=new NeighbourHabitat{Session="test-branch",Scale=1,Body=Rect.Empty,
                        Left=destination-new Vector(45,0),Right=destination+new Vector(45,0)};
                    var obstacle=new Rect(feet.X+direction*225-14,body.Top-28-headroom,28,28);
                    room.Peer=new NeighbourHabitat{Session="obstacle",Body=obstacle};
                    room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                    room.ChooseOutside(bird,0);bird.Duration=room.Begin(bird,Place.Tunek,Act.Bakiniyor);bird.Action=Act.Ucuyor;
                    var previous=feet;int count=bird.Duration*25;
                    for(int i=0;i<=count;i++){
                        double t=i/25.0;bird.Elapsed=(int)t;bird.Fraction=t-bird.Elapsed;bird.Time=100+bird.Elapsed;
                        if(i%6==0)room.CheckSupport(bird);
                        scene.Pose(bird);var parts=scene.ContactParts();body=scene.BirdBounds();feet=scene.GroundBelowFeet();
                        room.Layout(body,feet,parts);var offset=room.Position(bird,body);var position=feet+offset;
                        if(room.Blocked)contacts++;
                        penetrations+=parts.Count(p=>Shift(p,offset).IntersectsWith(obstacle));
                        reverse+=Math.Max(0,-direction*(position.X-previous.X));previous=position;frames++;
                    }
                    Life.AfterRoomFrame(bird);if(room.Abroad&&!room.Travelling)landed++;
                }
                Console.WriteLine("    Üstte cisim, yön {0} · {1} kare, {2} temas, {3} kesişme, {4:F2} px geri hareket, {5}/6 iniş",direction,frames,contacts,penetrations,reverse,landed);
                Check(contacts==0&&penetrations==0&&reverse<.05&&landed==6,"Gövde ve kanadın yükseldiği alan iki yönde de takılmadan geçiliyor · "+direction);
            }
        }
        static void SteepGripClearance(){
            int paths=0,release=0,settle=0,corrections=0,arrivals=0;
            foreach(int side in new[]{-1,1})foreach(double gap in new[]{28.0,40,66,95,145})
            foreach(double height in new[]{48.0,96,190})foreach(int hz in new[]{16,25,60}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var feet=new Point(-230,155);var arrival=feet+new Vector(side*600,0);
                var body=new Rect(feet.X-23,feet.Y-48,46,48);
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(50,0));
                room.Layout(body,feet);room.Position(b,body);
                room.Nest=new NeighbourHabitat{Session="uzak-dal",Scale=1,Body=Rect.Empty,
                    Left=arrival-new Vector(60,0),Right=arrival+new Vector(60,0)};
                room.Peer=new NeighbourHabitat{Session="sabit-yüzey",Body=Rect.Empty,Fixtures=new[]{
                    new Rect(feet.X+side*gap-1,feet.Y-height,2,height-5),
                    new Rect(arrival.X-side*gap-1,arrival.Y-height,2,height-5)}};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                room.ChooseOutside(b,0);b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                if(!room.Travelling)throw new Exception("Dik geçiş için yol ölçülemedi");
                double pixels=50/Math.Abs(AviaryGeometry.WorldX(Life.X(Place.Suluk))-AviaryGeometry.WorldX(Life.X(Place.Tunek)));
                if(height==190&&hz==25){
                    // Double a small interval next to each grip. Distance is
                    // linear at release and cubic as velocity and acceleration
                    // both vanish at rest on the next rail.
                    Func<double,double> rise=t=>room.AdditionalHeight(FlightPath.Push+t*(FlightPath.Contact-FlightPath.Push));
                    const double d=.0005;
                    if(rise(0)==0&&rise(d)>0&&Math.Abs(rise(2*d)/rise(d)-2)<.01)release++;
                    if(rise(1)==0&&rise(1-d)>0&&Math.Abs(rise(1-2*d)/rise(1-d)-8)<.01)settle++;
                }
                var previous=body;bool hit=false;
                for(int n=1;n<=hz*b.Duration;n++){
                    double time=n/(double)hz,phase=time/b.Duration;
                    b.Elapsed=(int)time;b.Fraction=time-b.Elapsed;b.Time=1000+b.Elapsed;
                    var pose=body;
                    pose.Offset(pixels*room.BodyLead(phase),-pixels*room.CrossingPath.Height(phase));
                    room.Layout(pose,feet);var offset=room.Position(b,pose);pose.Offset(offset);
                    if(room.Blocked||room.Peer.Fixtures.Any(s=>NeighbourHabitat.Blocks(previous,pose,s)))hit=true;
                    previous=pose;
                }
                if(hit)corrections++;
                if(room.Touchdown)arrivals++;
                paths++;
            }
            Check(release==10,"Dik geçişte pençenin bırakıldığı anda ek yükseliş sonlu hızla başlıyor");
            Check(settle==10,"Dik inişte engel payından gelen düşey hız ve ivme dal temasında sıfıra yaklaşıyor");
            Console.WriteLine("    Dik geçiş · {0} yol · {1} düzeltme veya kesişme · {2} iniş",paths,corrections,arrivals);
            Check(paths==90&&corrections==0&&arrivals==paths,
                "İki yönde ve üç kare hızında kalkış ve inişe yakın iki yüzeyin arasından gövde takılmadan geçiyor");
        }
        static void FlightClearanceAfterResize(){
            int paths=0;
            foreach(int direction in new[]{-1,1})foreach(double factor in new[]{.65,1.0,2.1})
            foreach(bool presentAtLaunch in new[]{false,true})foreach(bool far in new[]{false,true})
            foreach(bool resizeBeforePlan in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var feet=new Point(-230,155);var arrival=feet+new Vector(direction*600,0);
                var body=new Rect(feet.X-31,feet.Y-48,46,48);
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(8,0));
                room.Layout(body,feet);room.Position(b,body);
                room.Nest=new NeighbourHabitat{Session="uzak-dal",Scale=1,Body=Rect.Empty,
                    Left=arrival-new Vector(60,0),Right=arrival+new Vector(60,0)};
                var wall=new Rect(feet.X+direction*300-1,feet.Y-(far?170:85),2,2);
                room.Peer=new NeighbourHabitat{Session="sabit-yüzey",Body=Rect.Empty};
                if(presentAtLaunch)room.Peer.Fixtures=new[]{wall};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(resizeBeforePlan)room.SetAnchor(Place.Suluk,feet+new Vector(8*factor,0));
                room.ChooseOutside(b,0);b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                double phase=.5*(FlightPath.Contact+FlightPath.Push);
                bool expected=factor>2&&!far;
                bool planned=resizeBeforePlan&&presentAtLaunch&&expected;
                bool raised=Enumerable.Range(1,79).Any(i=>room.AdditionalHeight(i/80.0)>0);
                if(!room.Travelling||raised!=planned)throw new Exception("İlk plan ölçüm ve çizim ölçeklerini karıştırdı");
                room.SetAnchor(Place.Suluk,feet+new Vector(8*factor,0));
                room.Peer.Fixtures=new[]{wall};
                var projected=room.ForecastBody(arrival,phase);
                if(room.NewObstruction(b,arrival,phase)!=(expected&&!planned)||Math.Abs(projected.Height-factor*48)>1e-8||
                    !planned&&(Math.Abs(projected.Width-factor*(46+.16*48))>.001||NeighbourHabitat.Penetrates(projected,wall)!=expected))
                    throw new Exception("Uçuşta ölçek değişince yakın yüzeye kalan boşluk yanlış · "+direction+" / "+factor+" / "+presentAtLaunch+" / "+far);
                paths++;
            }
            Check(paths==48,"48 ölçek geçişinde ilk plan ve uçuş sırasındaki düzeltme, güncel beden ölçüsüyle yola giren yüzeyi ayırıyor");
        }
        static void TurningFlightClearance(){
            int cases=0;
            foreach(int facing in new[]{-1,1})foreach(int direction in new[]{-1,1})
            foreach(double size in new[]{.7,1.0,1.5}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var feet=new Point(-230,150);
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(25*size,0));
                double back=(facing==1?34:12)*size,front=(facing==1?12:34)*size;
                var body=new Rect(feet.X-back,feet.Y-26*size,back+front,26*size);
                var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                parts[BodyProjection.Head]=new Rect(feet.X+facing*9*size,body.Top,2*size,3*size);
                parts[BodyProjection.Tail]=new Rect(feet.X-facing*30*size,feet.Y-4*size,2*size,3*size);
                room.Layout(body,feet,parts);room.Position(b,body);
                var arrival=feet+new Vector(direction*600*size,0);
                room.Nest=new NeighbourHabitat{Session="dal",Body=Rect.Empty,Scale=1,
                    Left=arrival-new Vector(60*size,0),Right=arrival+new Vector(60*size,0)};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                room.ChooseOutside(b,0);b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);
                if(!room.Travelling)throw new Exception("Dönüş alanı için yol ölçülemedi");
                foreach(double t in new[]{0.0,.005,.01,.025,.15,.3,.5,.75,1.0}){
                    double phase=FlightPath.Push+t*(FlightPath.Contact-FlightPath.Push);
                    var observed=room.ForecastBody(arrival,phase);
                    // Integrate the forward launch term as well as cruise.
                    // It fades out at mid-route, before the final flare.
                    double taper=Math.Max(0,1-2*t);
                    double u=t*t*(3-2*t)+.70*t*(1-t)*(1-t)*taper*taper*(3-2*taper);
                    // Match the mid-route position, speed and acceleration
                    // before settling with zero speed and acceleration.
                    if(t>.5)u+=3*Math.Pow(2*t-1,3)*(1-t)*(1-t);
                    double footX=feet.X+(arrival.X-feet.X)*u;
                    // This long straight path uses the full planted leg reach.
                    // The silhouette follows the hip while the grip stays put.
                    double pixels=25*size/Math.Abs(AviaryGeometry.WorldX(Life.X(Place.Suluk))-AviaryGeometry.WorldX(Life.X(Place.Tunek)));
                    // Evaluate the forward displacement independently in
                    // pixels, including the first few frames of travel.
                    double reach=.8*FlightPath.FootOffset*pixels;
                    double q=Math.Min(1,Math.Abs(room.FlightGoal(b).X-feet.X)*u/(5*reach));
                    double ahead=direction*reach*(1-2.5*q+.5*q*q*(3+q-q*q));
                    double turn=Math.Min(1,u/.35);turn=turn*turn*(3-2*turn);
                    double left=footX+ahead-back+(direction==facing?0:(back-front)*turn);
                    double margin=.08*body.Height*Math.Sin(Math.PI*u);
                    if(Math.Abs(observed.Left-(left-margin))>.01||Math.Abs(observed.Right-(left+body.Width+margin))>.01)
                        throw new Exception("Yeni cismin karşılaşacağı gövde kalkış yönünde kaldı · "+facing+" / "+direction+" / "+t);
                    cases++;
                }
            }
            Check(cases==108,"108 uçuş pozunda yeni görülen yüzey için dönüş ve kanat payı ilk planla aynı konumda ölçülüyor");
        }
        static void NarrowRouteCrossings(){
            int paths=0;
            foreach(int side in new[]{-1,1})foreach(double distance in new[]{1400.0,3200.0})
            foreach(double thinAt in new[]{.31,.313,.316,.32})foreach(bool above in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                var feet=new Point(-180,230);room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(10,0));
                var body=new Rect(feet.X-2,feet.Y-4,4,7);room.Layout(body,feet);room.Position(b,body);
                var destination=feet+new Vector(side*distance,0);
                room.Nest=new NeighbourHabitat{Session="uzak-dal",Scale=1,Body=Rect.Empty,
                    Left=destination-new Vector(60,0),Right=destination+new Vector(60,0)};
                var obstacle=new Rect(feet.X+side*distance*thinAt,feet.Y-(above?180:38),.75,45);
                room.Peer=new NeighbourHabitat{Session="ince-yüzey",Body=obstacle};
                room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
                var flight=new FlightPath(FlightPlan.Capture(b,Place.Tunek));
                room.ChooseOutside(b,0);b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);
                if(!room.Travelling)throw new Exception("Testte uzak dala yol ölçülemedi");
                double peak=Enumerable.Range(1,159).Select(i=>room.AdditionalHeight(i/160.0)).Max();
                if(above?peak!=0:!(peak>0))throw new Exception("İnce yüzey yol örneklerinin arasına düştü · "+side+" / "+distance+" / "+thinAt);
                b.Action=Act.Ucuyor;
                double unit=10/Math.Abs(AviaryGeometry.WorldX(Life.X(Place.Suluk))-AviaryGeometry.WorldX(Life.X(Place.Tunek)));
                var previous=body;
                for(int i=1;i<=240;i++){
                    double phase=i/270.0,age=b.Duration*phase;
                    b.Elapsed=(int)age;b.Time=1000+b.Elapsed;b.Fraction=age-b.Elapsed;
                    var pose=body;pose.Offset(0,-unit*flight.Height(phase));
                    room.Layout(pose,feet);var offset=room.Position(b,pose);pose.Offset(offset);
                    if(room.Blocked||NeighbourHabitat.Blocks(previous,pose,obstacle))
                        throw new Exception("Planlanan geçiş ince yüzeye değdi · "+side+" / "+distance+" / "+thinAt);
                    previous=pose;
                }
                if(side*(previous.X-feet.X)<.7*distance)throw new Exception("Geçiş ince yüzeyin ötesine ulaşmadı");
                paths++;
            }
            Check(paths==32,"32 uzun geçişte iki örnek arasına gelen ince yüzey için yükseklik payı hesaplanıyor, uzaktaki üst yüzey yayı değiştirmiyor");
        }
        static void WatchFromPerch(){
            var seeds=new Random(416);int watching=0,approaching=0;
            for(int i=0;i<192;i++){
                var b=SocialSubject();b.Seed=seeds.Next();b.Station=b.Target=Place.Tunek;
                b.Social=.55;b.Time=1000;b.Elapsed=0;b.Duration=1;
                var feet=new Point(410,90);var room=b.Room;
                var peer=new NeighbourHabitat{Session="visible",Body=new Rect(170,20,45,65),Left=new Point(50,90),Right=new Point(280,90),Scale=1};
                room.Peer=peer;room.Seen=peer.Body;room.SeenAt=DateTime.UtcNow;
                room.Sights=new[]{new PerchSight{Surface=peer,Start=0,End=1,Captured=room.SeenAt}};
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(80,0));
                room.Layout(new Rect(392,45,36,51),feet);
                Life.Advance(b,1);
                if(b.Mind.Intention!=Intent.Meet)continue;
                if(b.Action==Act.Izliyor&&!room.Travelling)watching++;
                if(b.Action==Act.Ucuyor&&room.Travelling)approaching++;
            }
            Console.WriteLine("    192 olağan karar · sosyal ilgide yerinde izleme {0}, dala uçuş {1}",watching,approaching);
            Check(watching>0&&approaching>0,"Aynı açık dal ve aynı sosyal ilgiyle hem yerinden izleme hem yaklaşma seçilebiliyor");
            var closer=SocialSubject();var further=SocialSubject();
            OutcomeTraining(closer,false,16);OutcomeTraining(further,true,16);
            int afterClose=0,afterDistance=0;
            for(int i=0;i<96;i++){
                closer.Seed=further.Seed=seeds.Next();
                if(closer.Mind.ApproachFromHere(closer,Place.Suluk))afterClose++;
                if(further.Mind.ApproachFromHere(further,Place.Suluk))afterDistance++;
            }
            Check(afterClose>afterDistance+32,"Aynı mesafede öğrenilen yaklaşma sonucu motor seçimine geçiyor · "+afterClose+" / "+afterDistance);
        }
        static void RepeatedRouteDecisions(){
            int previous=97;
            foreach(int failures in new[]{0,6}){
                var b=SocialSubject();b.Social=.25;b.Station=b.Target=Place.Tunek;
                var feet=new Point(410,90);var body=new Rect(392,45,36,51);var room=b.Room;
                var peer=new NeighbourHabitat{Session="perch",Body=new Rect(170,20,45,65),Left=new Point(50,90),Right=new Point(280,90),Scale=1};
                room.Peer=peer;room.Seen=peer.Body;room.SeenAt=DateTime.UtcNow;
                room.Sights=new[]{new PerchSight{Surface=peer,Start=0,End=1,Captured=room.SeenAt}};
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(80,0));room.Layout(body,feet);
                for(int i=10-failures;i<10;i++){
                    b.Time=1000+5*i;b.Mind.Intention=Intent.Meet;room.Begin(b,Place.Tunek,Act.Izliyor);
                    b.Time+=3;room.Recover(b);b.Elapsed=b.Duration;room.Position(b,body);room.Arrive(b);
                }
                b.Time=1050;b.Fraction=0;b.Action=Act.Bakiniyor;b.Elapsed=0;b.Target=b.Station;
                var choices=Choices(b);int approach=choices[(int)Intent.Meet];
                Console.WriteLine("    Yarım kalan geçiş {0} · yaklaşma {1}/96, bakınma {2}, seslenme {3}",failures,approach,choices[(int)Intent.Look],choices[(int)Intent.Call]);
                if(failures>0)Check(approach>0&&approach<previous&&choices[(int)Intent.Call]>0&&choices[(int)Intent.Look]>0,
                    "Aynı tohumlar ve aynı kuşla rota maliyeti artınca yeniden yaklaşma, çevreye bakma ve seslenme seçenekleri ayrışıyor");
                previous=approach;
            }
        }
        static void DecisionAndClocks(){
            int captures=0;bool simultaneous=true;
            var displays=new[]{new Drawing.Rectangle(-90,0,90,90),new Drawing.Rectangle(0,0,90,90)};
            var detections=ScreenSense.ScanFrames(displays,new Drawing.Rectangle[0],System.Threading.CancellationToken.None,null,null,
                (g,r)=>{captures++;g.Clear(Drawing.Color.Gray);},(pixels,r,cancel)=>{
                    simultaneous&=captures==2;return new[]{new ParrotSight{Bounds=new Drawing.Rectangle(5,5,20,20)}};
                });
            Check(simultaneous&&detections.Length==2&&detections[0].Bounds.X==-85&&detections[1].Bounds.X==5
                &&detections[0].CapturedUtc<=detections[1].CapturedUtc,"İki ekran da ilk tanıma başlamadan yakalanıyor ve her görüntü kendi konumunu ve zamanını koruyor");
            var b=Fresh();var now=DateTime.UtcNow;var room=b.Room;b.Station=b.Target=Place.Tunek;
            var peer=new NeighbourHabitat{Session="birds",Scale=1,Body=new Rect(160,20,45,65),
                Left=new Point(50,90),Right=new Point(280,90),PublishedMs=NeighbourHabitat.Milliseconds(now)-900};
            var current=new NeighbourHabitat{Session=peer.Session,Scale=1,Body=new Rect(220,20,45,65),
                Left=peer.Left,Right=peer.Right,PublishedMs=peer.PublishedMs+750};
            var home=new Point(410,90);var body=new Rect(392,45,36,51);
            room.SetAnchor(Place.Tunek,home);room.SetAnchor(Place.Suluk,home+new Vector(80,0));room.Layout(body,home);
            room.UpdatePeer(peer);room.UpdatePeer(current);room.UpdatePeer(peer);
            room.SeenAt=now.AddMilliseconds(-860);room.Seen=peer.Body;
            room.Sights=new[]{new PerchSight{Surface=peer,Start=0,End=1,Captured=room.SeenAt}};
            Check(room.Peer==current&&room.Candidate(now).HasValue,"Gecikmiş görüntü çekim anındaki gövdeyle eşleşirken fizik son konumu kullanıyor");
            room.SeenAt=now.AddSeconds(-1);
            Check(!room.Candidate(now).HasValue,"Görüntüden sonraki ilk konum geriye dönük tanıma kanıtı oluşturmuyor");
            room.SeenAt=now.AddMilliseconds(-860);b.Mind.Intention=Intent.Look;b.Mind.Acting=true;
            var seed=b.Seed;var counts=(int[])b.Mind.Experience.Clone();
            for(int i=0;i<50;i++){Life.ObserveBird(b,true);Life.ObserveBird(b,false);}
            Check(b.Seed==seed&&counts.SequenceEqual(b.Mind.Experience)&&b.Action==Act.Bakiniyor,"Aynı anda titreyen görünürlük yeni karar ya da öğrenme oluşturmuyor");
            Life.ObserveBird(b,true);b.Mind.Intention=Intent.Meet;
            double cost=room.ExpectedTravel(b,Place.Tunek);
            b.Duration=room.Begin(b,Place.Tunek,Act.Izliyor);b.Action=Act.Ucuyor;b.Time+=2;
            room.Recover(b);b.Elapsed=b.Duration;room.Position(b,body);room.Arrive(b);
            double after=room.ExpectedTravel(b,Place.Tunek);
            Check(after>=cost+1.9&&b.Mind.Intention==Intent.Meet,"Yarım kalan yolun harcanan süresi aynı rotanın karar maliyetine yalnız bir kez giriyor");
            b.Action=Act.Yuruyor;b.Target=b.Station;b.Elapsed=0;b.Duration=1;Life.Advance(b,1);
            Check(!room.Travelling&&b.Action==Act.Izliyor,"Yerel yaklaşmanın bitişi aynı sosyal kararla ikinci bir uçuş başlatmıyor");
            var airborneShape=ProjectFlightBody(b,body,80);
            b.Duration=room.Begin(b,Place.Tunek,Act.Izliyor);b.Action=Act.Ucuyor;
            for(int i=0;i<80;i++){
                double t=b.Duration*i/100.0;b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;room.Position(b,airborneShape());
            }
            b.Elapsed=b.Duration-1;b.Fraction=0;Life.Advance(b,1);
            Check(room.Travelling&&!room.Abroad,"Karar saati sona erdiğinde son fizik karesi gelmeden iniş tamamlanmıyor");
            room.Position(b,airborneShape());Life.AfterRoomFrame(b);
            Check(room.Abroad&&!room.Travelling&&b.Action==Act.Izliyor,"Çizilmiş ayak konumu hedefe ulaşınca izlemeye geçiliyor");
        }
        static void MovingObstacle(){
            var bird=Fresh();var room=bird.Room;bird.Station=bird.Target=Place.Tunek;bird.Mind.Intention=Intent.Look;
            var feet=new Point(450,165);var body=new Rect(430,100,40,75);
            room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(90,0));room.Layout(body,feet);
            room.Nest=new NeighbourHabitat{Session="branch",Left=new Point(30,165),Right=new Point(85,165),Body=Rect.Empty,Scale=1};
            room.Peer=new NeighbourHabitat{Session="moving",Body=new Rect(240,320,50,80)};
            room.Sights=new[]{new PerchSight{Surface=room.Nest,Start=0,End=1,Captured=DateTime.UtcNow}};
            var airborneShape=ProjectFlightBody(bird,body,90);
            room.ChooseOutside(bird,0);bird.Duration=room.Begin(bird,Place.Tunek,Act.Bakiniyor);bird.Action=Act.Ucuyor;
            int duration=bird.Duration;bool blocked=false;double rise=0;Point end=feet;
            for(int i=0;i<=duration*50;i++){
                double time=i/50.0;bird.Elapsed=(int)time;bird.Fraction=time-bird.Elapsed;
                if(i==17)room.Peer.Body=new Rect(240,105,50,80);
                if(i%5==2)room.CheckSupport(bird);
                var shape=airborneShape();var motion=room.Position(bird,shape);end=feet+motion;
                blocked|=room.Blocked;rise=Math.Max(rise,body.Top-shape.Top-motion.Y);
            }
            room.Arrive(bird);
            Check(room.Abroad&&end.X>=30&&end.X<=85&&rise>65&&!blocked&&bird.Duration==duration&&bird.Mind.Intention==Intent.Look,
                "Seçilmiş dalın önüne uçuş sırasında giren katı cisimde sonraki konumlar yeniden hesaplanıyor");
        }
        static void RenderApproach(int sign,bool clear=false){
            var b=Fresh();b.ScreenBird=true;b.Mind.Intention=Intent.Meet;b.Station=b.Target=Place.Tunek;
            var room=b.Room;var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
            double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
            var origin=new Point(sign>0?1295:-1905,954)-(Vector)scene.BranchTip(false)*scale;
            Func<Point,Point> project=p=>origin+(Vector)p*scale;
            Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
            foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
            var home=project(scene.GroundBelowFeet());var body=box(scene.BirdBounds());
            scene.MeasureFlightLayout(room,body,home,scene.ContactParts().Select(box).ToArray(),scale);
            double left=home.X+(sign>0?-598:415);
            var peer=new NeighbourHabitat{Session="resident",Scale=1,Body=new Rect(left,804,183,183),
                Left=new Point(left-(sign>0?175:52),942),Right=new Point(left+183+(sign>0?52:175),942)};
            if(!clear)peer.Fixtures=new[]{new Rect(peer.Left.X-66,933,62,25),new Rect(peer.Right.X+5,933,60,25)};
            room.SeenAt=DateTime.UtcNow;room.Seen=peer.Body;room.Peer=peer;
            room.Sights=new[]{new PerchSight{Surface=peer,Start=0,End=(sign>0?174.0:51.0)/410,Captured=room.SeenAt},
                new PerchSight{Surface=peer,Start=(sign>0?359.0:236.0)/410,End=1,Captured=room.SeenAt}};
            var target=room.Candidate(room.SeenAt);
            if(clear){
                b.ScreenBird=false;b.Mind.Intention=Intent.Look;room.Seen=Rect.Empty;room.Peer=null;peer.Body=Rect.Empty;room.Nest=peer;
                room.ChooseOutside(b,0);
            }
            b.Duration=room.Begin(b,Place.Tunek,clear?Act.Bakiniyor:Act.Izliyor);b.Action=Act.Ucuyor;
            double last=home.X,reverse=0,height=0;int blocks=0,overlaps=0;Point actual=home;
            for(int i=0;i<=120;i++){
                double t=i*b.Duration/120.0;b.Elapsed=(int)t;b.Fraction=t-b.Elapsed;b.Time=100+b.Elapsed;
                if(i%8==0)room.CheckSupport(b);
                scene.Pose(b);body=box(scene.BirdBounds());var feet=project(scene.GroundBelowFeet());
                var parts=scene.ContactParts().Select(box).ToArray();scene.MeasureFlightLayout(room,body,feet,parts,scale);
                var offset=room.Position(b,body);actual=feet+offset;
                if(room.Blocked)blocks++;
                overlaps+=parts.Count(p=>{
                    var occupied=Shift(p,offset);
                    return occupied.IntersectsWith(peer.Body)||peer.Fixtures.Any(occupied.IntersectsWith);
                });
                reverse+=Math.Max(0,sign*(actual.X-last));last=actual.X;height=Math.Max(height,-offset.Y);
            }
            room.Arrive(b);
            if(clear){
                var memory=b.Mind.Travel.Motor.Reach;
                Check(room.Abroad&&blocks==0&&memory.Landings==1&&(Math.Abs(memory.Ahead-.90)+Math.Abs(memory.Behind-1.18)>.001),
                    "Açık dala gerçek modelle bitirilen uçuşta ölçülmüş beden erişimi öğreniliyor");return;
            }
            Console.WriteLine("    Komşu dala yön {0} · 121 kare, temas {1}, iç içe geçme {2}, ters hareket {3:F2} px, yükselme {4:F1} px",sign,blocks,overlaps,reverse,height);
            Check(target.HasValue&&room.Abroad&&(target.Value-actual).Length<1&&blocks==0&&overlaps==0&&reverse<.05&&height<320,
                "Masaüstü ölçülerinde diğer kuşun yanına inişte kanat, gövde ve son kavrama · yön "+sign);
        }
    }
}
