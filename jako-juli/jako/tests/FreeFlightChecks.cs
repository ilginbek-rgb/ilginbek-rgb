using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Measure the actual transform about its current pitch pivot.
        static Point3D RenderedFlightPivot(Bird b,BirdMotion m,FlightPath path,double phase){
            PoseAt(b,phase);
            m.Sample(b,b.ObservationTime,path.Destination<path.Source);
            var pivot=FeedingPose.Pelvis+(FootPose.HipCentre-FeedingPose.Pelvis)*m.HipSupport;
            var point=FeedingPose.BodyTransform(m).Transform(pivot);
            double turn=m.Yaw*Math.PI/180;
            return new Point3D(point.X-pivot.Z*Math.Sin(turn),point.Y-pivot.Y,
                point.Z-pivot.Z*Math.Cos(turn));
        }

        // Remove only the wing oscillation when counting vertical reversals.
        static Point3D FlightCentre(Bird b,BirdMotion m,FlightPath path,double phase){
            var point=RenderedFlightPivot(b,m,path,phase);
            double angle=2*Math.PI*b.Room.StrokeTurns(b,phase)-1;
            point.Y-=.026*Math.Cos(angle)*path.StrokeEnvelope(phase)*(1-FlightPath.WingSettling(phase));
            return point;
        }

        static void SupportTransitions(){
            const double push=FlightPath.Push,touch=FlightPath.Contact,span=FlightPath.GraspInterval;
            const double dt=.00001;
            double vertical=0,depth=0,drift=0,beat=0;
            int paths=0;
            foreach(bool left in new[]{true,false})foreach(double distance in new[]{.08,.41,.76})
            foreach(double command in new[]{-.32,0,.32})foreach(int duration in new[]{1,2}){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                t.RestGrip=left?.88:.88-distance;t.GoalGrip=left?.88-distance:.88;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;b.Duration=duration;
                t.Motor.Launch(b);t.Motor.Pending.Command=command;
                var path=t.Motor.Path(b);paths++;
                Func<double,Point3D> sample=p=>RenderedFlightPivot(b,m,path,Life.Unit(p));
                // Include the full beat and both support corrections. Compare
                // one-sided second derivatives in seconds, including rest.
                double h=dt/duration;
                foreach(double p in new[]{push,push+span,touch-span,touch,1.0}){
                    var jump=(5*(sample(p+h)-sample(p-h))-4*(sample(p+2*h)-sample(p-2*h))
                        +(sample(p+3*h)-sample(p-3*h)))/(dt*dt);
                    vertical=Math.Max(vertical,Math.Abs(jump.Y));
                    depth=Math.Max(depth,Math.Abs(jump.Z));
                }
                var start=PerchSurface.Surface(path.Source,0);
                var first=PerchSurface.Surface(path.FirstFootX+FlightPath.FootOffset,0);
                var end=PerchSurface.Surface(path.Destination,0);
                // At mid-flight the original beat has unit envelope. At
                // mid-recovery the remaining offset should be exactly half.
                foreach(double p in new[]{push,(push+touch)*.5,touch,(touch+1)*.5,1.0}){
                    var point=sample(p);
                    var support=p==push?start:p<touch?start+(first-start)*.5:
                        p==touch?first:p<1?first+(end-first)*.5:end;
                    double stroke=p>push&&p<touch?.026*Math.Cos(2*Math.PI*b.Room.StrokeTurns(b,p)-1):0;
                    beat=Math.Max(beat,Math.Abs(stroke));
                    drift=Math.Max(drift,Math.Abs(point.Y-path.Height(p)-support.Y-stroke)+Math.Abs(point.Z-support.Z));
                }
            }
            Check(paths==36&&vertical<.002&&depth<.002,
                "36 uçuşta kanat vuruşu dahil gövdenin yükseklik ve derinlik ivmesi destek geçişlerinde kesintisiz");
            Check(beat>.01&&drift<1e-8,
                "Daldan ayrılış, uçuş ortası vuruşu, öğrenilen ilk temas ve tutuş düzeltmesinin orta ve son noktaları korunuyor");
        }

        // One-sided second derivatives. An exactly continuous velocity
        // alone can hide a force step at the instant a toe takes the load.
        static double VerticalAcceleration(FlightPath path,double phase,double step){
            return (2*path.Height(phase)-5*path.Height(phase+step)+
                4*path.Height(phase+2*step)-path.Height(phase+3*step))/(step*step);
        }
        static void TrunkTransitions(){
            var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
            t.RestGrip=.1;t.GoalGrip=.85;
            b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;b.Duration=2;
            t.Motor.Launch(b);
            var path=t.Motor.Path(b);var plan=t.Motor.Pending;var seed=b.Seed;var intent=b.Mind.Intention;
            // Read the same pitch command as wing clearance, before the
            // beat and joint inertia are applied. Clamp outside the flight.
            Func<double,double> pitch=p=>{
                PoseAt(b,Life.Unit(p));m.Sample(b,b.ObservationTime,false);
                return m.WingPitch;
            };
            Func<double,double,double> acceleration=(p,h)=>
                (2*pitch(p)-5*pitch(p+h)+4*pitch(p+2*h)-pitch(p+3*h))/(h*h);
            const double step=.00001,release=FlightPath.Push,touch=FlightPath.Contact;
            double jump=0;
            foreach(double p in new[]{0,release,FlightPath.DriveEnd,FlightPath.Unfold,.66,.84,touch,.90,1})
                jump=Math.Max(jump,Math.Abs(acceleration(p,step)-acceleration(p,-step)));
            Check(jump<.02&&pitch(0)==0&&pitch(1)==0,
                "Gövde eğimini kanat boşluğuna ileten sinyal, kalkıştan tam duruşa kadar ivme sıçraması üretmiyor");
            foreach(double p in new[]{release,touch}){
                double expected=32*path.Attitude(p)+(p==release?10:-19);
                double speed=(pitch(p+step)-pitch(p-step))/(2*step);
                double reference=32*(path.Attitude(p+step)-path.Attitude(p-step))/(2*step);
                if(!Near(pitch(p),expected)||Math.Abs(speed-reference)>.0001)
                    throw new Exception("Daldan ayrılırken veya ilk taban değerken açı ya da açısal hız değişti");
            }
            double last=0,previous=0,peak=0;int turns=0;
            for(int i=1;i<=2000;i++){
                double p=i/2000.0,angle=pitch(p),v=(angle-last)*2000;
                if(previous*v<0)turns++;
                if(i>1)peak=Math.Max(peak,Math.Abs(v-previous)*2000);
                if(p>=FlightPath.DriveEnd&&p<=FlightPath.Unfold&&!Near(angle,32*path.Attitude(p)))
                    throw new Exception("Serbest uçuş eğimi değişti");
                previous=v;last=angle;
            }
            Check(turns==2&&peak<8000&&seed==b.Seed&&intent==b.Mind.Intention&&plan==t.Motor.Pending&&
                b.Action==Act.Ucuyor&&t.RestGrip==.1&&t.GoalGrip==.85,
                "Gövde açısı kalkış ve ilk temastaki hızını koruyor, fazladan yön değiştirmiyor ve hedefe yazmıyor");
        }
        static void DescentLift(){
            const double onset=FlightPath.Push+.62*(FlightPath.Contact-FlightPath.Push);
            const double width=FlightPath.GraspInterval,h=.00002;
            var random=new Random(92340);
            double jump=0,change=0;int paths=0;
            foreach(bool cross in new[]{true,false})for(int k=0;k<128;k++){
                var plan=new FlightPlan{From=Place.Yemlik,To=Place.Suluk,Mass=325+130*random.NextDouble(),
                    FromGrip=random.NextDouble(),ToGrip=random.NextDouble(),Command=.64*random.NextDouble()-.32};
                var path=new FlightPath(plan,cross?(double?)(k==0?0:4*random.NextDouble()):null);
                foreach(double p in new[]{onset-width/3,onset,onset+2*width/3})
                    jump=Math.Max(jump,Math.Abs(VerticalAcceleration(path,p,h)-VerticalAcceleration(path,p,-h)));
                double apex=path.Height((FlightPath.Push+FlightPath.Contact)/2),prior=apex,lastLift=0;
                for(int n=0;n<=400;n++){
                    double p=.50+.00055*n,u=(p-FlightPath.Push)/(FlightPath.Contact-FlightPath.Push);
                    double height=path.Height(p),lift=height-apex*4*u*(1-u);
                    double delta=lift-.055*AviaryGeometry.Smooth(.62,1,u);
                    if(height>prior+1e-10||lift<lastLift-1e-10||delta< -1e-10||
                        (p<onset-width/3||p>onset+2*width/3)&&delta>1e-10)
                        throw new Exception("Alçalırken ek yükselme, yükseklik kaybı veya geçiş dışında sapma");
                    change=Math.Max(change,delta);prior=height;lastLift=lift;
                }
                paths++;
            }
            Check(paths==256&&jump<.001&&change<.0002,
                "256 uçuşta inişe hazırlık boyunca düşey ivme sürekli, gövde alçalırken açıklık azalmıyor");
        }
        static void LandingBraking(){
            var random=new Random(14596);
            int trips=0,edges=0;double worst=0,depth=0;
            foreach(bool crossing in new[]{false,true})for(int k=0;k<128;k++){
                var plan=new FlightPlan{From=Place.Yemlik,To=Place.Suluk,Mass=375,
                    FromGrip=random.NextDouble()*.96+.02,ToGrip=random.NextDouble()*.96+.02,
                    Command=-.32+.64*random.NextDouble()};
                double span=k<2?(k==0?.001:5):random.NextDouble()*2;
                var path=new FlightPath(plan,crossing?(double?)span:null);
                const double touch=FlightPath.Contact,start=2*touch-1,h=.00002;
                foreach(double phase in new[]{start,touch,1}){
                    double jump=VerticalAcceleration(path,phase,h)-VerticalAcceleration(path,phase,-h);
                    worst=Math.Max(worst,Math.Abs(jump));edges++;
                }
                if(!Near(path.Height(touch),.055)||path.Height(1)!=0||
                   path.Height(touch-h)<=path.Height(touch+h))
                    throw new Exception("İlk temas yüksekliği, iniş yönü veya son duruş bozuldu");
                double prior=path.Height(start);bool rising=false;
                for(int i=1;i<=540;i++){
                    double phase=start+(1-start)*i/540;
                    double height=path.Height(phase);
                    if(height>prior+1e-9)rising=true;
                    if(rising&&(phase<=touch||height<prior-1e-9))
                        throw new Exception("İnişte ek yükselme veya ikinci çökme");
                    depth=Math.Max(depth,-height);prior=height;
                }
                trips++;
            }
            Check(trips==256&&edges==768&&worst<.001,
                "256 inişte fren başlangıcı, ilk temas ve duruşta düşey ivme kesintisiz");
            Check(depth<FootPose.DigitRadius,
                "Yük aktarımında gövde bir parmak yarıçapından az esniyor, ikinci kez çökmüyor");
        }
        static void TakeoffCompression(){
            const double push=FlightPath.Push,h=1e-5;
            double jump=0,peak=0;int paths=0;
            var random=new Random(212435);
            foreach(bool cross in new[]{false,true})for(int k=0;k<256;k++){
                var plan=new FlightPlan{From=Place.Yemlik,To=Place.Suluk,Mass=375,
                    FromGrip=k==0?.02:.02+.96*random.NextDouble(),ToGrip=k==0?.98:.02+.96*random.NextDouble(),
                    Command=.64*random.NextDouble()-.32};
                var path=new FlightPath(plan,cross?(double?)(k==0?.00001:4*random.NextDouble()):null);
                foreach(double phase in new[]{0.0,push}){
                    double gap=VerticalAcceleration(path,phase,h)-VerticalAcceleration(path,phase,-h);
                    jump=Math.Max(jump,Math.Abs(gap));
                }
                // Compare at the actual outgoing slope. A fixed depth
                // for a short hop would require a much larger relative force.
                double slope=(path.Height(push+h)-path.Height(push))/h;
                double last=path.Height(0);bool extending=false;
                for(int i=1;i<=360;i++){
                    double t=push*i/360,y=path.Height(t);
                    if(y>last)extending=true;
                    if(y>1e-10||(extending&&y<last))throw new Exception("İtiş sırasında ikinci çökme");
                    peak=Math.Max(peak,Math.Abs(VerticalAcceleration(path,t,-h))*push/slope);
                    last=y;
                }
                if(!extending||!Near(last,0)||!(slope>0)||path.Height(.5*push)>=0)
                    throw new Exception("Gövde sıkışması veya ayrılma yüksekliği yanlış");
                paths++;
            }
            Check(paths==512&&jump<.001&&peak<3.2,
                "512 itişte gövde bir kez alçalıyor, düşey ivme başlangıçta ve bırakışta kesintisiz");
        }

        static double LateralAcceleration(FlightPath path,double phase,double step){
            return (2*path.Travel(phase)-5*path.Travel(phase+step)+
                4*path.Travel(phase+2*step)-path.Travel(phase+3*step))/(step*step);
        }
        static void LateralBraking(){
            var random=new Random(74631);
            const double start=FlightPath.TransferStart,touch=FlightPath.Contact,h=.00002;
            double worst=0,overrun=0;
            int measured=0;
            for(int k=0;k<512;k++){
                var plan=new FlightPlan{From=Place.Yemlik,To=Place.Suluk,
                    FromGrip=k<4?.02:random.NextDouble(),ToGrip=k<4?.98:random.NextDouble(),
                    Mass=325+130*random.NextDouble(),Fatigue=random.NextDouble(),
                    Command=k<4?(k%2==0?-.32:.32):.64*random.NextDouble()-.32};
                var path=new FlightPath(plan);
                double dx=path.Destination-path.Source;
                foreach(double phase in new[]{start,touch,1}){
                    double jump=LateralAcceleration(path,phase,h)-LateralAcceleration(path,phase,-h);
                    worst=Math.Max(worst,Math.Abs(dx*jump));measured++;
                }
                double atTouch=path.Travel(touch);
                if(!Near(path.Source+dx*atTouch,path.FirstFootX+FlightPath.FootOffset)||path.Travel(1)!=1)
                    throw new Exception("Yatay fren, öğrenilen ilk teması veya son duruşu kaydırdı");
                double prior=path.Travel(start);bool returning=false;
                for(int i=1;i<=425;i++){
                    double phase=start+(1-start)*i/425;
                    double x=path.Travel(phase);
                    if(x<prior-1e-10)returning=true;
                    if(returning&&(phase<=touch||x>prior+1e-10))
                        throw new Exception("Temas öncesinde geri kayma veya aktarımda ek salınım");
                    overrun=Math.Max(overrun,(x-Math.Max(1,atTouch))*Math.Abs(dx));
                    prior=x;
                }
            }
            Check(measured==1536&&worst<.001,
                "512 inişte yük aktarımına giriş, ilk tutuş ve duruşta yatay ivme kesintisiz");
            Check(overrun<FootPose.DigitRadius,
                "Gövde ilk tutuş ile hedefin ötesine bir parmak yarıçapından az taşıyor");
        }
        static void LocalPushChecks(){
            const double release=FlightPath.Push,end=FlightPath.DriveEnd,h=.00002;
            var random=new Random(478220);
            double jump=0,palmJump=0,longest=0,plantedReach=0;
            int samples=0,planted=0;
            for(int k=0;k<256;k++){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                double start=random.NextDouble(),goal=random.NextDouble();
                if(k<4){start=k%2==0?0:1;goal=k<2?1-start:.4;}
                bool left=goal<start;
                t.RestGrip=start;t.GoalGrip=goal;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;
                b.Duration=FlightMotor.ResidentSeconds(Math.Abs(goal-start));
                b.Fatigue=random.NextDouble();t.Motor.Launch(b);
                var plan=t.Motor.Pending;plan.Command=random.NextDouble()*.64-.32;
                plan.Mass=325+130*random.NextDouble();
                var path=t.Motor.Path(b);var intent=b.Mind.Intention;int seed=b.Seed;
                double length=Math.Abs(path.Destination-path.Source);
                foreach(double p in new[]{0,release,end})
                    jump=Math.Max(jump,length*Math.Abs(LateralAcceleration(path,p,h)-LateralAcceleration(path,p,-h)));
                double lead=Math.Min(.5*FlightPath.ReleaseRate*release/(FlightPath.Contact-release),
                    .8*FlightPath.FootOffset/Math.Max(FlightPath.FootOffset,length));
                double speed=(path.Travel(release+h)-path.Travel(release-h))/(2*h);
                if(!Near(path.Travel(release),lead)||Math.Abs(speed-2*lead/release)>1e-6)
                    throw new Exception("Bırakış konumu veya hızı değişti");
                double last=0,previous=0;bool slowing=false;
                for(int i=1;i<=500;i++){
                    double phase=end*i/500,x=path.Travel(phase),step=x-last;
                    if(step<previous-1e-10)slowing=true;
                    if(step<0||(slowing&&(phase<=release+.04||step>previous+1e-10)))
                        throw new Exception("İtişte gerileme veya ikinci hızlanma");
                    last=x;previous=step;
                }
                Func<double,Point3D> palm=p=>{
                    PoseAt(b,p);m.Sample(b,b.ObservationTime,left);
                    return m.Feet[k%2].Palm;
                };
                const double dt=.00001;
                var rest=palm(release);
                var accel=(-5*(palm(release+dt)-rest)+4*(palm(release+2*dt)-rest)
                    -(palm(release+3*dt)-rest))/(dt*dt);
                palmJump=Math.Max(palmJump,accel.Length);

                // Include a retained bend and an unfinished turn. Do not
                // initialise the joint at its new flight angle each frame.
                foreach(int hz in new[]{24,60,144}){
                    var motor=new CervicalMotor();
                    PoseAt(b,0);m.Pitch=k%3==0?0:38;m.Yaw=(k%4<2?-75:75);
                    motor.Body(m,b.ObservationTime-1.0/hz);motor.Head(m,b);
                    for(int i=0;i<end*b.Duration*hz;i++){
                        double phase=(i+.67)/(hz*b.Duration);
                        PoseAt(b,phase);m.Sample(b,b.ObservationTime,left,0,motor);
                        motor.Head(m,b);m.FitRelease();
                        if(phase>end)continue;
                        var body=FeedingPose.BodyTransform(m);
                        for(int f=0;f<2;f++){
                            double reach=(body.Transform(FootPose.Hip(f))-m.Feet[f].Palm).Length;
                            if(phase<release){
                                plantedReach=Math.Max(plantedReach,reach);planted++;
                            }else{
                                longest=Math.Max(longest,reach);samples++;
                            }
                        }
                    }
                }
                if(b.Seed!=seed||b.Mind.Intention!=intent||t.Motor.Pending!=plan||t.Motor.Landings!=0||
                    t.RestGrip!=start||t.GoalGrip!=goal||b.Target!=Place.Suluk||b.Action!=Act.Ucuyor)
                    throw new Exception("Kalkış örneklemesi planı veya belleği değiştirdi");
            }
            Check(jump<.001,"256 kalkışta yatay ivme başlangıç, bırakış ve serbest uçuşa geçişte kesintisiz");
            Check(palmJump<.01,"Tabanın ivmesi dalı bıraktığı anda sıfırdan başlıyor");
            Check(planted>8000&&plantedReach<=2*FootPose.LegLink+1e-9,
                "Önceki eğim ve dönüşten kalan yük altında iki bacak da itiş boyunca erişim içinde");
            Check(samples>15000&&longest<=2*FootPose.LegLink+1e-9,
                "Önceki gövde açısı korunurken dalı bırakan iki bacak erişim içinde kalıyor");
        }
        // Independent Hermite basis. Recover the departure derivatives
        // from the torso samples, not the motor's polynomial coefficients.
        static double PalmApproach(FlightPath path,double phase,double contact){
            const double start=FlightPath.ExtensionStart,h=.0005;
            if(phase<=start)return path.Height(phase);
            if(phase>=contact)return 0;
            double y=path.Height(start),l=path.Height(start-h),r=path.Height(start+h);
            double ll=path.Height(start-2*h),rr=path.Height(start+2*h);
            double step=(contact-start)/h;
            double v=step*(ll-8*l+8*r-rr)/12;
            double a=step*step*(16*(l+r)-30*y-ll-rr)/12;
            double t=(phase-start)/(contact-start),s=1-t;
            return y*(1-t*t*t*(10+t*(-15+6*t)))+v*t*(1-t*t*(6+t*(-8+3*t)))+.5*a*t*t*s*s*s;
        }
        static void PalmLandingChecks(){
            var rng=new Random(104729);
            double worst=0,offset=0,reach=0;
            int measured=0,edges=0;
            for(int j=0;j<128;j++){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                double start=.02+.96*rng.NextDouble(),end=.02+.96*rng.NextDouble();
                t.RestGrip=start;t.GoalGrip=end;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;
                b.Duration=FlightMotor.ResidentSeconds(Math.Abs(end-start));b.Fatigue=rng.NextDouble();
                t.Motor.Launch(b);t.Motor.Pending.Command=.64*rng.NextDouble()-.32;
                var path=t.Motor.Path(b);
                for(int i=0;i<2;i++){
                    var foot=m.Feet[i];
                    double touch=i==0?FlightPath.Contact:FlightPath.SecondContact;
                    Func<double,Point3D> palm=p=>{FlightCentre(b,m,path,p);return foot.Palm;};
                    Func<double,double,Vector3D> acceleration=(p,h)=>{
                        var a=palm(p);var b1=palm(p+h);var c=palm(p+2*h);var d=palm(p+3*h);
                        return (2*(a-b1)-3*(b1-c)+(c-d))/(h*h);
                    };
                    foreach(double p in new[]{FlightPath.ExtensionStart,FlightPath.FootDescent,.84,touch}){
                        double jump=(acceleration(p,1e-5)-acceleration(p,-1e-5)).Length;
                        worst=Math.Max(worst,jump);edges++;
                    }
                    double prior=double.PositiveInfinity;
                    for(int n=780;n<=(i==0?865:887);n++){
                        double p=n/1000.0;
                        var point=palm(p);
                        double h=path.FootHeight(p,touch);
                        if(h>prior+1e-10||foot.Load!=0||foot.Grip!=0||
                            (p<touch?foot.Lift<=0||h<=0:h!=0||foot.Lift!=0))
                            throw new Exception("İniş sırasında erken basış veya ikinci yükseliş");
                        prior=h;offset=Math.Max(offset,Math.Abs(h-PalmApproach(path,p,touch)));
                        var hip=FeedingPose.BodyTransform(m).Transform(FootPose.Hip(i));
                        reach=Math.Max(reach,(hip-point).Length);measured++;
                    }
                }
            }
            Check(edges==1024&&worst<.002,"İki tabanın ivmesi açılma, dala geçiş, uzanma ve temas sınırlarında kesintisiz");
            Check(measured==24832&&offset<1e-8&&reach<=2*FootPose.LegLink+1e-9,
                "24.832 ölçümde iki ayak farklı sürelerde yavaşlıyor, erken yük almıyor ve erişim içinde kalıyor");
            var edge=new FootPose{Grip=0,Load=0,Lift=.003,RemoteRadius=.08,RemoteLeft=-.039,RemoteRight=.25};
            double free=edge.Toe(0,1).X;
            edge.RemoteWeight=1;double narrow=edge.Toe(0,1).X;
            double error=0;
            for(int i=0;i<=100;i++){
                edge.RemoteWeight=i/100.0;
                double expected=free+edge.RemoteWeight*(narrow-free);
                error=Math.Max(error,Math.Abs(edge.Toe(0,1).X-expected));
            }
            Check(narrow>free+.02&&error<1e-10,"İki farklı dal ucunda parmak açıklığı tek karede sıçramadan aktarılıyor");
        }
        static void WideLandingChecks(){
            int paths=0,loaded=0;
            double far=0;
            foreach(double first in new[]{.025,.067,.16})
            foreach(double goal in new[]{.475,.525,.582})
            foreach(int rate in new[]{48,72,144}){
                var b=Fresh();var motion=new BirdMotion();var neck=new CervicalMotor();
                var travel=b.Mind.Travel;
                travel.RestGrip=first;travel.GoalGrip=goal;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;
                b.Duration=FlightMotor.ResidentSeconds(goal-first);
                travel.Motor.Launch(b);
                var plan=travel.Motor.Pending;plan.Fatigue=.15;plan.Mass=333;plan.Command=.32;
                var path=travel.Motor.Path(b);
                if(!Near(path.TargetFootX-path.FirstFootX,FlightPath.FootOffset))
                    throw new Exception("Geniş ilk tutuş oluşmadı");
                for(int n=0;n<rate*b.Duration;n++){
                    double p=(n+.81)/(rate*b.Duration);
                    PoseAt(b,p);motion.Sample(b,b.ObservationTime,false,0,neck);
                    neck.Head(motion,b);motion.FitRelease();
                    if(p<FlightPath.Contact)continue;
                    var body=FeedingPose.BodyTransform(motion);
                    for(int i=0;i<2;i++){
                        var foot=motion.Feet[i];
                        far=Math.Max(far,(body.Transform(FootPose.Hip(i))-foot.Palm).Length);
                        if(foot.Load<=0)continue;
                        double x=i==1?path.Destination+FlightPath.FootOffset:
                            p<=FlightPath.SecondContact+FlightPath.GraspInterval?path.FirstFootX:path.TargetFootX;
                        if(foot.Lift!=0||!Near(foot.X,x))throw new Exception("Yük aktarırken taban kaydı");
                        loaded++;
                    }
                }
                paths++;
            }
            Check(paths==27&&loaded>500&&far<=2*FootPose.LegLink+1e-9,
                "Geniş ilk tutuşta iki ayak yük aktarırken yerinde kalıyor, dönmekte olan gövde bacak erişimini aşmıyor");
        }
        static void LandingStrokeTransitions(){
            int profiles=0,joins=0;
            foreach(double command in new[]{-.32,-.16,0,.16,.32}){
                var path=new FlightPath(new FlightPlan{Command=command,Mass=380});
                double start=.61-.15*command,end=.86-.04*command;
                foreach(Func<double,double> blend in new Func<double,double>[]{
                    u=>path.WingBraking(start+u*(end-start)),
                    u=>FlightPath.WingSettling(.78+u*(.94-.78))}){
                    const double h=.001;
                    double last=0;
                    for(int i=0;i<=1000;i++){
                        double t=i*h,v=blend(t);
                        if(!(v>=last&&v<=1&&v-last<=1.5*h+1e-12&&Near(v+blend(1-t),1)))
                            throw new Exception("Frenleme sırasında kanat geçişinin zamanı veya hızı bozuldu");
                        last=v;
                    }
                    Func<double,double,double> accel=(t,d)=>
                        (2*blend(t)-5*blend(t+d)+4*blend(t+2*d)-blend(t+3*d))/(d*d);
                    foreach(double t in new[]{0,.04,1.0/3-.04,1.0/3,.5,2.0/3,2.0/3+.04,.96,1})
                        if(Math.Abs(accel(t,h)-accel(t,-h))>1e-6||Math.Abs(accel(t,h))>6)
                            throw new Exception("Kanat frenlemesinde ivme kesildi");
                    if(!Near(blend(0),0)||!Near(blend(1),1)||!Near((blend(.5+h)-blend(.5-h))/(2*h),1.5))
                        throw new Exception("Frenlemenin başlangıcı, sonu veya orta noktadaki hızı değişti");
                    profiles++;
                }
            }
            Check(profiles==10,"10 kanat geçişinde frenlemenin ve son vuruşun zamanlaması korunuyor, ivme kesintisiz");

            // Track one physical vertex through the joint and trunk transforms.
            // Re-selecting the outermost point each frame can jump between feathers.
            foreach(int side in new[]{-1,1}){
                var wing=new FeatherWing(side);var mesh=(MeshGeometry3D)wing.Model.Geometry;
                foreach(int seconds in new[]{1,2,6})foreach(double command in new[]{-.32,0,.32}){
                    var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                    t.RestGrip=side>0?.14:.88;t.GoalGrip=side>0?.88:.14;
                    b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;b.Duration=seconds;
                    t.Motor.Launch(b);var plan=t.Motor.Pending;plan.Command=command;
                    var intent=b.Mind.Intention;int seed=b.Seed;
                    Action<double> sample=p=>{PoseAt(b,p);m.Sample(b,b.ObservationTime,side<0);wing.Update(m);};
                    sample(.45);
                    int tip=-1;double span=0;
                    for(int i=0;i<mesh.Positions.Count;i++)if(wing.ContactBands[i]==2&&mesh.Positions[i].X*side>span){
                        span=mesh.Positions[i].X*side;tip=i;
                    }
                    if(tip<0)throw new Exception("Dış telek bulunamadı");
                    Func<double,Point3D> point=p=>{
                        sample(p);return FeedingPose.BodyTransform(m).Transform(mesh.Positions[tip]);
                    };
                    const double dt=.00001;
                    double h=dt/seconds;
                    foreach(double p in new[]{.61-.15*command,.86-.04*command,.78,.94}){
                        var jump=5*(point(p+h)-point(p-h))-4*(point(p+2*h)-point(p-2*h))+
                            (point(p+3*h)-point(p-3*h));
                        if(!(jump.Length/(dt*dt)<.02))throw new Exception("İnişte dış teleğin ivmesi kesildi · "+p);
                        joins++;
                    }
                    if(b.Seed!=seed||b.Mind.Intention!=intent||t.Motor.Pending!=plan||plan.Command!=command||
                        b.Action!=Act.Ucuyor||b.Target!=Place.Suluk)throw new Exception("Kanat ölçümü uçuş kararını değiştirdi");
                }
            }
            Check(joins==72,"72 geçişte gövdeyle birlikte izlenen dış teleğin ivmesi sürekli, uçuş kararı korunuyor");
        }
        static void FreeFlightChecks(){
            var random=new Random(21541);
            int paths=0,poses=0,tucked=0,offsets=0;
            int supported=0;
            double transferReach=0;
            double worst=0,reach=0,maxChange=0,turnChange=0;
            for(int j=0;j<240;j++){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                double start=.03+random.NextDouble()*.93,goal=.03+random.NextDouble()*.93;
                if(Math.Abs(goal-start)<1e-5)continue;
                t.RestGrip=start;t.GoalGrip=goal;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;
                b.Duration=FlightMotor.ResidentSeconds(Math.Abs(goal-start));b.Fatigue=random.NextDouble();
                t.Motor.Launch(b);var plan=t.Motor.Pending;plan.Command=random.NextDouble()*.64-.32;
                var path=t.Motor.Path(b);var intent=b.Mind.Intention;int seed=b.Seed;
                var source=PerchSurface.Surface(path.Source,0);
                var strike=PerchSurface.Surface(path.FirstFootX+FlightPath.FootOffset,0);
                double prior=0;bool descending=false;paths++;
                for(int n=90;n<=865;n++){
                    double phase=n/1000.0;
                    var centre=FlightCentre(b,m,path,phase);poses++;
                    if(n>90){
                        if(descending&&centre.Y>prior+1e-9)throw new Exception("İlk temastan önce ek yükselme");
                        if(centre.Y<prior-1e-9)descending=true;
                    }
                    prior=centre.Y;
                    var under=PerchSurface.Surface(m.X,0);
                    double baseY=centre.Y-path.Height(phase);
                    worst=Math.Max(worst,Math.Max(Math.Abs(baseY-under.Y),Math.Abs(centre.Z-under.Z)));
                    if(Math.Abs(baseY-under.Y)>.025)offsets++;
                    if((baseY-source.Y)*(baseY-strike.Y)>1e-10||
                       (centre.Z-source.Z)*(centre.Z-strike.Z)>1e-10||
                       !Near(centre.X,path.Source+(path.Destination-path.Source)*path.Travel(phase)))
                        throw new Exception("Gövde temas aralığından veya yatay uçuş yolundan çıktı");
                    if(n%5!=0)continue;
                    var body=FeedingPose.BodyTransform(m);
                    for(int i=0;i<2;i++){
                        var foot=m.Feet[i];var palm=foot.Palm;
                        double length=(body.Transform(FootPose.Hip(i))-palm).Length;
                        reach=Math.Max(reach,length);
                        if(phase>FlightPath.Push&&phase<FlightPath.Contact&&
                            (foot.Lift<=0||foot.Load>1e-8||PerchSurface.RadialError(palm)<.0199))
                            throw new Exception("Havadaki ayağın desteği veya boşluğu yanlış");
                        if(foot.Tuck==1&&foot.Air==1){
                            if(!Near(palm.Z,centre.Z)||!Near(palm.Y,centre.Y+.14+.020))
                                throw new Exception("Toplanan ayak dalın kıvrımını izledi");
                            tucked++;
                        }
                        if(foot.Lift<.10)for(int d=0;d<4;d++)for(int k=1;k<=4;k++)
                            if(PerchSurface.RadialError(foot.Toe(d,k*.25))<.00999)
                                throw new Exception("Ayak boşluktan temasa geçerken parmak dalın içine girdi");
                    }
                }
                if(!descending||!Near(m.Feet[0].X,path.FirstFootX)||m.Feet[0].DepthShift!=0)
                    throw new Exception("Öğrenilen ilk tutuş korunmadı");
                foreach(double phase in new[]{FlightPath.Push,FlightPath.Contact}){
                    const double dt=1e-6;
                    var left=FlightCentre(b,m,path,phase-dt);
                    var centre=FlightCentre(b,m,path,phase);
                    var right=FlightCentre(b,m,path,phase+dt);
                    maxChange=Math.Max(maxChange,((right-centre)-(centre-left)).Length/dt);
                    // The pivot alone cannot reveal an impulse in the raw
                    // trunk, head, tail or wing clearance angle.
                    double h=dt/b.Duration;
                    FlightCentre(b,m,path,phase-h);
                    var a=new Vector3D(m.Pitch,m.HeadTilt,m.Tail);double wa=m.WingPitch;
                    FlightCentre(b,m,path,phase);
                    var z=new Vector3D(m.Pitch,m.HeadTilt,m.Tail);double wz=m.WingPitch;
                    FlightCentre(b,m,path,phase+h);
                    var c=new Vector3D(m.Pitch,m.HeadTilt,m.Tail);
                    turnChange=Math.Max(turnChange,Math.Max(((z-a)-(c-z)).Length,
                        Math.Abs((wz-wa)-(m.WingPitch-wz)))/dt);
                }
                // Include the interval when only one palm has landed. Its
                // loaded grip must stay fixed as the trunk continues moving.
                for(int n=866;n<1000;n++){
                    double phase=n/1000.0;
                    FlightCentre(b,m,path,phase);
                    var torso=FeedingPose.BodyTransform(m);
                    for(int i=0;i<2;i++){
                        var foot=m.Feet[i];
                        transferReach=Math.Max(transferReach,(torso.Transform(FootPose.Hip(i))-foot.Palm).Length);
                        if(foot.Load<=0)continue;
                        if(foot.Lift>1e-10)throw new Exception("Yük taşıyan taban havada");
                        if(i==1&&!Near(foot.X,path.Destination+FlightPath.FootOffset))
                            throw new Exception("İkinci tutuş fren sırasında kaydı");
                        if(i==0&&phase<=.962){
                            if(!Near(foot.X,path.FirstFootX))throw new Exception("İlk tutuş yük altında kaydı");
                            if(m.Feet[1].Load==0)supported++;
                        }
                    }
                }
                var end=FlightCentre(b,m,path,1);
                if((end-PerchSurface.Surface(path.Destination,0)).Length>1e-8||
                    b.Seed!=seed||b.Mind.Intention!=intent||t.Motor.Pending!=plan||t.Motor.Landings!=0||
                    t.GoalGrip!=goal||t.RestGrip!=start||b.Action!=Act.Ucuyor)
                    throw new Exception("Çizim uçuş kararını, varışı veya öğrenme kaydını değiştirdi");
                FlightCentre(b,m,path,.48);
                b.Action=Act.Bakiniyor;m.Sample(b,b.ObservationTime,false);
                if(m.DepthShift!=0||m.Feet[0].DepthShift!=0||m.Feet[1].DepthShift!=0||
                    m.Feet[0].Suspension!=0||m.Feet[1].Suspension!=0)
                    throw new Exception("Havadaki derinlik sonraki duruşa taşındı");
            }
            Console.WriteLine("    Serbest uçuş · {0} yol, {1} duruş, en büyük zemin farkı {2:F5}, erişim {3:F6}, hız farkı {4:F6}",
                paths,poses,worst,reach,maxChange);
            Check(paths==240&&offsets>100&&maxChange<.001,
                "Kanat salınımı ayrı tutulduğunda 240 uçuşta tek tepe, kalkış ve ilk temasta kesintisiz hız");
            Check(turnChange<.01,
                "240 uçuşta bırakış ve ilk temasta gövde, baş, kuyruk ve kanat açı sinyallerinin hızı kesintisiz");
            Check(tucked>1000&&reach<=2*FootPose.LegLink+1e-9,
                "Havada toplanan ayaklar gövdeyle ilerliyor, bacak erişimi ve ilk tutuş korunuyor");
            Check(supported>=20*paths&&transferReach<=2*FootPose.LegLink+1e-9,
                "Tek ayak desteğinden çift desteğe geçerken ilk tutuş sabit ve iki bacak erişim içinde");
            TakeoffCompression();
            LocalPushChecks();
            TrunkTransitions();
            SupportTransitions();
            LandingStrokeTransitions();
            DescentLift();
            LandingBraking();
            PalmLandingChecks();
            WideLandingChecks();
            LateralBraking();
            LongFlightRelease();
            UnloadedDigits();
            CrossingDigits();
            ReleaseContinuity();
        }

        // The moving room projection and the real landing branch use
        // different reference frames. Follow the joints relative to the
        // palm, then the palm relative to the trunk, on both legs.
        static void CrossingDigits(){
            double[] joints={FootPose.FirstJoint,FootPose.SecondJoint,FootPose.LastJoint,.94,1};
            var free=new FootPose{Suspension=1,Lift=.14};
            var shape=new Vector3D[4,joints.Length];
            for(int d=0;d<4;d++)for(int k=0;k<joints.Length;k++)
                shape[d,k]=free.Toe(d,joints[k])-free.Palm;
            double drift=0,offset=0,reach=0;
            int paths=0,observed=0,landed=0;
            foreach(int direction in new[]{-1,1})foreach(double radius in new[]{.062,.104})
            foreach(double slope in new[]{-.50,-.18,.18,.50})foreach(double height in new[]{49.0,600.0}){
                const double unit=100;
                var b=Fresh();var room=b.Room;b.Time=200;b.Mind.Intention=Intent.Look;
                b.Station=Place.Yemlik;b.Target=Place.Suluk;
                Func<double,Point> support=x=>new Point(-750+unit*AviaryGeometry.WorldX(x),650);
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,support(Life.X(p)));
                var origin=support(b.Mind.Travel.From(b.Station));
                Func<Point,Rect> box=p=>new Rect(p-new Vector(40,100),new Size(80,105));
                room.Layout(box(origin),origin);room.Position(b,box(origin));
                var centre=origin+new Vector(direction*474,height);
                var axis=new Vector(60,60*slope);
                var branch=new NeighbourHabitat{Session="wood",Scale=1,Body=Rect.Empty,
                    Left=centre-axis,Right=centre+axis,Radius=radius*unit};
                var clock=DateTime.UtcNow;
                room.Nest=branch;
                room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(!room.ChooseOutside(b,0))throw new Exception("Eğimli dal ölçülemedi");
                var m=new BirdMotion();var motor=new CervicalMotor();
                for(int trip=0;trip<2;trip++){
                    if(trip==1){
                        b.Station=b.Target;b.Target=Place.Yemlik;b.Elapsed=0;b.Fraction=0;
                    }
                    b.Duration=room.Begin(b,b.Target,trip==0?Act.Bakiniyor:Act.Yiyor);
                    b.Action=Act.Ucuyor;
                    int seed=b.Seed;var target=b.Target;var path=b.Mind.Travel.Motor.Path(b);
                    if(b.Duration<2)throw new Exception("Dal geçişi başlamadı");
                    paths++;
                    for(int n=0;n<=200;n++){
                        double phase=n/200.0;
                        PoseAt(b,phase);b.Time+=10*trip;
                        // A fresh slope measurement for each physics instant.
                        // Test duration must not determine packet validity.
                        var at=clock.AddSeconds(10*trip+phase*b.Duration);
                        branch.PublishedMs=NeighbourHabitat.Milliseconds(at);
                        m.Sample(b,b.ObservationTime,room.GoingLeft(b),0,motor);
                        room.PlaceFeet(m,.94);motor.Head(m,b);m.FitRelease();
                        var home=new Point(-750+m.X*unit,650);
                        room.Layout(box(home),home);room.Position(b,box(home));
                        var body=FeedingPose.BodyTransform(m);
                        if(!room.Travelling||room.Blocked||b.Target!=target||b.Seed!=seed||
                            b.Mind.Intention!=Intent.Look||!Near(body.Transform(FeedingPose.Pelvis).X,m.X+m.BodyLead))
                            throw new Exception("Ayağın taşınması geçiş yolunu veya kararı değiştirdi");
                        b.Attention.Soles.Observe(b,m,at);
                        for(int i=0;i<2;i++){
                            var foot=m.Feet[i];var palm=foot.Palm;
                            reach=Math.Max(reach,(body.Transform(FootPose.Hip(i))-palm).Length);
                            if(phase==1&&foot.Load>0&&foot.Lift==0&&foot.Grip==1&&
                                b.Attention.Soles.BearingDigits(i)>0)landed++;
                            if(phase<.17||phase>FlightPath.FootDescent)continue;
                            if(foot.Grip!=0||foot.Load!=0||b.Attention.Soles.BearingDigits(i)!=0)
                                throw new Exception("Boşluktaki ayak yük taşıdı");
                            var level=PerchSurface.Surface(m.X,0);
                            double lift=PalmApproach(path,phase,i==0?FlightPath.Contact:FlightPath.SecondContact);
                            var expected=new Point3D(palm.X,level.Y+.020+lift+.14*foot.Tuck,level.Z);
                            offset=Math.Max(offset,(palm-expected).Length);
                            for(int d=0;d<4;d++)for(int k=0;k<joints.Length;k++){
                                drift=Math.Max(drift,(foot.Toe(d,joints[k])-palm-shape[d,k]).Length);
                                observed++;
                            }
                        }
                    }
                    if(!room.Touchdown)throw new Exception("Dal teması kayboldu");
                    room.Arrive(b);
                }
                b.Action=Act.Bakiniyor;m.Sample(b,b.ObservationTime,false);
                if(m.Crossing||m.HipSupport!=0||m.Feet[0].CrossingBase.HasValue||m.Feet[1].CrossingBase.HasValue)
                    throw new Exception("Önceki geçişin ayak bilgisi duruşa taşındı");
            }
            Check(paths==64&&observed==330240&&drift<1e-8&&offset<1e-8,
                "Dal geçişlerinde havadaki ayak ve 330.240 parmak ölçümü alttaki yüzeyden bağımsız");
            Check(reach<=2*FootPose.LegLink+1e-9&&landed==128,
                "Eğimli dala gidiş ve dönüşte bacaklar erişim içinde, 128 tabanda basınç ölçülüyor");
        }

        // Project both palms and five points per digit through the actual
        // orthographic camera. Differentiate on either side of release in
        // the room frame, before the desktop rounds to integer pixels.
        static void ReleaseContinuity(){
            int trips=0,samples=0;
            double jump=0,repeat=0,peak=0,slip=0,hipJump=0;
            double lift=0,framePeak=0,correction=0;int revised=0,carried=0;
            double frameChange=0,retreat=0,leadError=0;int frames=0;
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);
            var joints=new[]{FootPose.FirstJoint,FootPose.SecondJoint,FootPose.LastJoint,.94,1};
            foreach(bool movingTarget in new[]{false,true})
            foreach(double yaw in new[]{-32.0,0,23})foreach(double pitch in new[]{8.0,21,36})
            foreach(double scale in new[]{.72,1.0,1.65})foreach(int direction in new[]{-1,1})
            foreach(double rise in new[]{-168.0,0,110}){
                var b=Fresh();var room=b.Room;b.Station=Place.Yemlik;b.Target=Place.Suluk;b.Time=200;
                b.Mind.Intention=Intent.Look;
                scene.SetCamera(new Point3D(0,1.27,0),6.32,yaw,pitch);
                var screen=((ModelVisual3D)scene.Children[0]).TransformToAncestor(scene);
                Func<Point3D,Point> px=p=>(Point)((Vector)screen.Transform(p)*scale);
                foreach(Place station in Enum.GetValues(typeof(Place)))room.SetAnchor(station,(Point)((Vector)scene.Support(station)*scale));
                var home=(Point)((Vector)scene.Support(b.Station)*scale);
                Func<Point,Rect> box=p=>new Rect(p-new Vector(40,100)*scale,new Size(80*scale,105*scale));
                scene.MeasureFlightLayout(room,box(home),home,null,scale);room.Position(b,box(home));
                var centre=home+new Vector(direction*432,rise)*scale;
                var branch=new NeighbourHabitat{Session="wood",Scale=scale,Body=Rect.Empty,Radius=7*scale,
                    Left=centre-new Vector(60,0)*scale,Right=centre+new Vector(60,0)*scale};
                room.Nest=branch;
                room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                if(!room.ChooseOutside(b,0))throw new Exception("Test dalı görünmüyor");
                b.Duration=room.Begin(b,b.Target,Act.Bakiniyor);b.Action=Act.Ucuyor;
                var m=new BirdMotion();int seed=b.Seed;
                double gate=FlightPath.Push;
                Func<double,Point[]> read=seconds=>{
                    PoseAt(b,gate+seconds/b.Duration);
                    m.Sample(b,b.ObservationTime,room.GoingLeft(b));room.PlaceFeet(m,Math.Cos(pitch*Math.PI/180));
                    var origin=px(PerchSurface.Surface(m.X,0));
                    scene.MeasureFlightLayout(room,box(origin),origin,null,scale);
                    var shift=room.Position(b,box(origin));
                    if(!room.Travelling||room.Blocked||b.Target!=Place.Suluk||b.Seed!=seed||b.Mind.Intention!=Intent.Look)
                        throw new Exception("Yol veya davranış değişti");
                    if(m.Progress<=FlightPath.Push||m.Progress>=.17){
                        if(m.Feet[0].ReleaseShift.LengthSquared!=0||m.Feet[1].ReleaseShift.LengthSquared!=0)
                            throw new Exception("Taşıma etkisi bırakış aralığının dışına çıktı");
                    }else if(m.Feet[0].Load>0||m.Feet[1].Load>0||m.Feet[0].ReleaseShift!=m.Feet[1].ReleaseShift)
                        throw new Exception("Ayrılan iki ayak birlikte ve yüksüz taşınmadı");
                    var points=new Point[44];
                    var tr=FeedingPose.BodyTransform(m);
                    for(int i=0;i<2;i++){
                        int n=21*i;var f=m.Feet[i];
                        points[42+i]=px(tr.Transform(FootPose.Hip(i)))+shift;
                        peak=Math.Max(peak,(tr.Transform(FootPose.Hip(i))-f.Palm).Length);
                        points[n++]=px(f.Palm)+shift;
                        for(int j=0;j<4;j++)foreach(double u in joints)points[n++]=px(f.Toe(j,u))+shift;
                    }
                    return points;
                };
                const double h=1e-6;
                if(movingTarget){
                    // Exercise a fresh flight in time order. Repeated
                    // replans may not restart the lift until touchdown.
                    foreach(double phase in new[]{.08,.091,.11,.14,.165}){
                        double at=(phase-gate)*b.Duration;
                        read(at);
                        double before=room.ReleaseRise(phase),lead=room.BodyLead(phase);
                        if(Math.Abs(before)>1e-6)carried++;
                        var move=new Vector(-3,4)*scale;
                        var goal=room.FlightGoal(b);
                        branch.Left+=move;branch.Right+=move;
                        room.CheckSupport(b);
                        read(at);
                        if((room.FlightGoal(b)-goal-move).Length>1e-7)
                            throw new Exception("Dal güncellemesi alınmadı");
                        correction=Math.Max(correction,Math.Abs(before-room.ReleaseRise(phase)));
                        correction=Math.Max(correction,Math.Abs(room.ReleaseRise(FlightPath.ReleaseEnd)));
                        leadError=Math.Max(leadError,Math.Abs(lead-room.BodyLead(phase)));
                        if(phase<gate)leadError=Math.Max(leadError,Math.Abs(lead-room.BodyLead(gate)));
                        var arrival=room.FlightGoal(b);
                        var previous=room.ForecastBody(arrival,phase);
                        for(int j=1;j<=16;j++){
                            double part=phase+j*.005;
                            var next=room.ForecastBody(arrival,part);
                            double dx=.5*(next.Left+next.Right-previous.Left-previous.Right);
                            retreat=Math.Max(retreat,-direction*dx/scale);
                            previous=next;
                        }
                        if(room.BodyLead(FlightPath.Contact)!=0)throw new Exception("Taşınan itiş inişe kaldı");
                        revised++;
                    }
                    continue;
                }
                // Sample the entire push as well as the release itself.
                // Easing at a single instant can move a spike one frame earlier.
                Point[] first=null,middle=null;
                for(int n=-(int)Math.Floor(gate*b.Duration*24);n<=Math.Ceiling(.035*b.Duration*24);n++){
                    var next=read(n/24.0);
                    if(first!=null)for(int i=42;i<44;i++){
                        double change=((next[i]-middle[i])-(middle[i]-first[i])).Length*24/scale;
                        frameChange=Math.Max(frameChange,change);
                        frames++;
                    }
                    first=middle;middle=next;
                }
                var start=read(-b.Duration*FlightPath.Push);var a=read(-h);var z=read(0);var c=read(h);var d=read(h);
                // Also measure at a visible frame interval. A continuous
                // derivative can still hide a large change over one frame.
                foreach(int hz in new[]{30,60,120}){
                    var before=read(-1.0/hz);var after=read(1.0/hz);
                    for(int i=42;i<44;i++){
                        double delta=((z[i]-before[i])-(after[i]-z[i])).Length/scale;
                        framePeak=Math.Max(framePeak,delta*hz*hz);
                    }
                }
                lift=Math.Max(lift,Math.Abs(room.ReleaseRise(gate)));
                read(.025);read(.07);read(.085*b.Duration);
                for(int k=0;k<42;k++){
                    jump=Math.Max(jump,((z[k]-a[k])-(c[k]-z[k])).Length/(h*scale));
                    repeat=Math.Max(repeat,(c[k]-d[k]).Length);
                    if(k%21==0)slip=Math.Max(slip,(z[k]-start[k]).Length/scale);
                    samples++;
                }
                for(int edge=0;edge<2;edge++){
                    if(edge==1){
                        gate=FlightPath.Contact;
                        a=read(-h);z=read(0);c=read(h);d=read(h);
                    }
                    for(int i=42;i<44;i++){
                        hipJump=Math.Max(hipJump,((z[i]-a[i])-(c[i]-z[i])).Length/(h*scale));
                        repeat=Math.Max(repeat,(c[i]-d[i]).Length);
                    }
                }
                trips++;
            }
            Console.WriteLine("    Bırakış · kare ivmesi {0:F5} · yükseklik {1:F6} · yeniden ölçüm {2:G5}",framePeak,lift,correction);
            Console.WriteLine("    Yatay itiş · 24 kare/s hız farkı {0:F5} px/s · {1} ölçüm · geri kayma {2:G5} · ölçüm yenilenince kayma {3:G5}",
                frameChange,frames,retreat,leadError);
            Check(trips==162&&frames>=4*trips&&frameChange<60,
                "Dal bırakılmadan önceki kareler dahil 24 kare/s hızında kalça hızındaki değişim sınırlı");
            Check(revised==810&&retreat<1e-8&&leadError<1e-8,
                "Dalın yeri güncellendiğinde gövde ayaklar sabitken geri çekilmiyor, ileri kayma inişe taşınmıyor");
            Check(trips==162&&framePeak<1100&&lift>0&&lift<=FootPose.DigitRadius+1e-9,
                "30, 60 ve 120 kare/s hızında dal bırakılırken iki kalçada hız değişimi sınırlı");
            Check(revised==810&&carried>0&&correction<1e-8,
                "810 dal güncellemesinde kalkış yüksekliği korunuyor ve ayaklar toplandığında ek yükselme bitiyor");
            Check(trips==162&&hipJump<.01,
                "162 bakış ve dal geçişinde iki kalçanın ekrandaki hızı bırakışta ve ilk temasta kesintisiz");
            Check(trips==162&&samples==6804&&jump<.01&&slip<1e-8,
                "162 dal geçişinde 6.804 taban ve parmak noktasının bırakış hızı kesintisiz, itişte taban sabit");
            Check(repeat<1e-9&&peak<=2*FootPose.LegLink+1e-9,
                "Yinelenen izdüşüm ayağı ikinci kez taşımıyor ve bacaklar erişim içinde");
        }

        static void UnloadedDigits(){
            double drift=0;int samples=0;
            double[] joints={FootPose.FirstJoint,FootPose.SecondJoint,FootPose.LastJoint,1};
            foreach(bool left in new[]{false,true}){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                t.RestGrip=left?.98:0;t.GoalGrip=left?0:.98;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;
                b.Duration=FlightMotor.ResidentSeconds(.98);t.Motor.Launch(b);
                var path=t.Motor.Path(b);
                var initial=new Vector3D[2,4,4];
                for(int n=0;n<=300;n++){
                    FlightCentre(b,m,path,(310+n)/1000.0);
                    for(int i=0;i<2;i++){
                        var foot=m.Feet[i];var palm=foot.Palm;
                        if(foot.Grip!=0||foot.Load!=0||foot.Tuck!=1)
                            throw new Exception("Parmak karşılaştırması için serbest ayak bekleniyordu");
                        for(int d=0;d<4;d++)for(int k=0;k<joints.Length;k++){
                            var relative=foot.Toe(d,joints[k])-palm;
                            if(n==0)initial[i,d,k]=relative;
                            drift=Math.Max(drift,(relative-initial[i,d,k]).Length);
                            samples++;
                        }
                    }
                }
            }
            Check(samples==19264&&drift<1e-8,
                "Boşlukta aynı açıklıktaki sekiz parmağın eklemleri aşağıdaki kabuğa göre bükülmüyor");
        }

        static void LongFlightRelease(){
            double reach=0,slip=0;int samples=0;
            foreach(double margin in new[]{0,.001,.025})
            foreach(bool left in new[]{false,true})
            foreach(double brake in new[]{-.32,.32}){
                var b=Fresh();var m=new BirdMotion();var t=b.Mind.Travel;
                double start=left?.98-margin:margin,goal=.98-start;
                t.RestGrip=start;t.GoalGrip=goal;
                b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;
                b.Duration=FlightMotor.ResidentSeconds(Math.Abs(goal-start));
                t.Motor.Launch(b);t.Motor.Pending.Command=brake;
                var path=t.Motor.Path(b);
                FlightCentre(b,m,path,0);
                var planted=new[]{m.Feet[0].Palm,m.Feet[1].Palm};
                for(int n=0;n<=800;n++){
                    double phase=n/4000.0;
                    FlightCentre(b,m,path,phase);
                    var body=FeedingPose.BodyTransform(m);
                    for(int i=0;i<2;i++){
                        var foot=m.Feet[i];var palm=foot.Palm;
                        if(phase<=FlightPath.Push)
                            slip=Math.Max(slip,(palm-planted[i]).Length);
                        else if(foot.Load>1e-8||foot.Lift<=0)
                            throw new Exception("İtişten sonra ayak hâlâ destek alıyor");
                        reach=Math.Max(reach,(body.Transform(FootPose.Hip(i))-palm).Length);
                        samples++;
                    }
                }
            }
            Check(samples==19224&&slip<1e-8&&reach<=2*FootPose.LegLink+1e-9,
                "Uzun kalkışlarda iki ayak itiş bitene kadar sabit, ayrılınca bacaklar doğal erişim içinde");
        }
    }
}
