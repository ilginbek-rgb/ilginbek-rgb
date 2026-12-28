using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static BirdMotion NeckInput(double phase){
            return new BirdMotion{Yaw=55*Math.Cos(phase),Pitch=24*Math.Sin(phase),Lean=14*Math.Cos(phase),
                HeadTurn=100*Math.Sin(phase),HeadTilt=35*Math.Cos(phase),HeadRoll=15*Math.Sin(phase),HeadReach=.09*Math.Cos(phase)};
        }
        static bool SameNeckPose(BirdMotion a,BirdMotion b){
            return Near(a.Yaw,b.Yaw)&&Near(a.Pitch,b.Pitch)&&Near(a.Lean,b.Lean)&&Near(a.HeadTurn,b.HeadTurn)
                &&Near(a.HeadTilt,b.HeadTilt)&&Near(a.HeadRoll,b.HeadRoll)&&Near(a.HeadReach,b.HeadReach);
        }
        static void NeckClockChecks(){
            foreach(int rate in new[]{10,25,60,120}){
                var b=Fresh();var reference=new CervicalMotor();var replay=new CervicalMotor();
                var feathers=new NeckBend();var replayFeathers=new NeckBend();
                var initial=NeckInput(-2);
                replay.Body(initial,Double.NaN);replay.Head(initial,b);replayFeathers.Load(.09,Double.NaN);
                bool holds=true,recovers=true;
                for(int i=0;i<2*rate;i++){
                    double time=10+i/(double)rate,phase=5*(time-10),lift=.02*(1+Math.Sin(phase));
                    var expected=NeckInput(phase);var measured=NeckInput(phase);
                    reference.Body(expected,time);reference.Head(expected,b);feathers.Load(lift,time);
                    replay.Body(measured,time);replay.Head(measured,b);replayFeathers.Load(lift,time);
                    recovers&=SameNeckPose(expected,measured)&&Near(feathers.Mantle,replayFeathers.Mantle);
                    foreach(double stale in new[]{time,time-.3,Double.NaN,Double.PositiveInfinity,Double.NegativeInfinity}){
                        var old=NeckInput(phase+2);
                        replay.Body(old,stale);replay.Head(old,b);replayFeathers.Load(.08,stale);
                        holds&=SameNeckPose(expected,old)&&Near(feathers.Mantle,replayFeathers.Mantle);
                    }
                }
                Check(holds&&recovers,"Gecikmiş çizim örneklerinde boyun ve ense örtüsü son duruşu ve sonraki zaman aralığını koruyor · "+rate+" Hz");
            }
        }
        static void DisplayedBodyClock(){
            int measured=0;
            foreach(var action in new[]{Act.Bakiniyor,Act.Yiyor,Act.Iciyor,Act.Taranıyor}){
                var views=new[]{new AviaryScene(),new AviaryScene()};var birds=new[]{Fresh(),Fresh()};
                for(int side=0;side<2;side++){
                    ArrangeView(views[side],490,268);
                    var b=birds[side];b.Action=action;b.Duration=18;
                    b.Station=b.Target=action==Act.Iciyor?Place.Suluk:Place.Yemlik;
                    b.PersonSeen=true;b.FaceArea=.12;b.FaceX=-.45;b.FaceY=.2;
                }
                for(int frame=0;frame<33;frame++){
                    double age=2+frame*.125;
                    for(int side=0;side<2;side++){
                        var b=birds[side];At(b,100+age);b.Elapsed=(int)age;
                        if(side==1&&frame%8==0&&frame>0)b.Fraction=new[]{1.0,1.375,4.75,9.25}[frame/8-1];
                        views[side].Pose(b);
                    }
                    var a=views[0].ReadEyes();var z=views[1].ReadEyes();
                    var first=views[0].ContactParts();var second=views[1].ContactParts();
                    if((a.Forward-z.Forward).Length>1e-8||(a.Origin-z.Origin).Length>1e-8||!Near(a.Closure,z.Closure))
                        throw new Exception("Gözler ve boyun işlenmemiş yaşam süresine sıçradı · "+action+" / "+frame);
                    for(int part=0;part<first.Length;part++)if(first[part]!=second[part])
                        throw new Exception("Çizilen gövde veya ayaklar bir sonraki duruşa erken geçti · "+action+" / "+frame);
                    measured++;
                }
            }
            Check(measured==132,"132 üç boyutlu duruşta boyun, göz, gaga ve gövde ölçümleri bekleyen yaşam süresini ileri hareket saymıyor");
        }
        static void MotorSignalChecks(){
            NeckClockChecks();
            DisplayedBodyClock();
            // Points on the same visible meridian sit on differently rotated skin rings.
            foreach(double turn in new[]{-2.2,2.2}){
                double rootChange=.6*turn*6/(2*Math.PI);
                double tips=NapeTract.TipU(.8*turn,.8,turn)-NapeTract.TipU(.2*turn,.2,turn);
                Check(Math.Abs(tips)<.15*Math.Abs(rootChange)&&Near(
                    NapeTract.TipU(2*Math.PI,.61,turn)-NapeTract.TipU(0,.61,turn),6),
                    "Ense örtüsünün iki sırası dönüşte sürüklenmiyor ve çevrim kapanıyor · "+turn);
            }
            double nod,rock;
            CervicalMotor.LocalMotion(90,9,0,out nod,out rock);
            Check(Near(nod,0)&&Near(rock,9),"Yana bakan başta gövde eğimi doğru eksene aktarılıyor");
            CervicalMotor.LocalMotion(135,9,4,out nod,out rock);
            Check(nod<0&&Near(nod*nod+rock*rock,97),"Arkaya dönüşte dengeleme yönü değişiyor, açısal büyüklük korunuyor");
            var mantle=new NeckBend();var fast=new NeckBend();
            mantle.Load(0,0);fast.Load(0,0);mantle.Load(.02,.04);
            for(int k=1;k<=4;k++)fast.Load(.02,k*.01);
            double lift=mantle.Mantle;mantle.Load(0,.04);
            Check(lift>0&&lift<.02&&Near(lift,fast.Mantle)&&mantle.Mantle==lift,
                "Örtü tüyü yükü 25 ve 100 Hz'de aynı, tekrarlanan kare yeni yük oluşturmuyor");
            mantle.Load(0,2);
            Check(Math.Abs(mantle.Mantle)<1e-8,"Yük kalkınca örtü tüyünde artık kabarma kalmıyor");
            var hinge=Matrix3D.Identity;
            hinge.RotateAt(new Quaternion(new Vector3D(1,0,0),38),FeedingPose.Neck);
            mantle.Update(hinge);
            var surface=new Vector3D(0,0,1);var offset=surface*.23;
            Point3D throat,nape;Vector3D front,back;
            mantle.Deform(FeedingPose.Neck+offset,surface,.5,out throat,out front);
            mantle.Deform(FeedingPose.Neck-offset,-surface,.5,out nape,out back);
            Check((throat-FeedingPose.Neck).Length>.23&&(nape-FeedingPose.Neck).Length<.23&&
                Near(front.Length,1)&&Near(back.Length,1),"Boyun bükümünde iç ve dış tüy yüzeyleri zıt yönde esniyor");
            mantle.Deform(FeedingPose.Neck+offset,surface,1,out throat,out front);
            mantle.Deform(FeedingPose.Neck-offset,-surface,0,out nape,out back);
            Check((throat-hinge.Transform(FeedingPose.Neck+offset)).Length<1e-8&&
                (nape-(FeedingPose.Neck-offset)).Length<1e-8,"Esneme kafatası ve omuz bağlantısını yerinden oynatmıyor");
            double[] reference=new double[75];
            foreach(int hz in new[]{25,50,100}){
                var b=Fresh();var neck=new CervicalMotor();var m=new BirdMotion();
                var seed=b.Seed;var intent=b.Mind.Intention;var action=b.Action;
                double before=0,rate=0,peak=0,step=0,diff=0;
                for(int i=0;i<=3*hz;i++){
                    double now=i/(double)hz;
                    // Deliberately discontinuous test inputs, independent of any bird's decisions.
                    m.Yaw=54;m.Pitch=m.Lean=m.HeadRoll=m.HeadReach=0;
                    m.HeadTurn=i==0?0:i<=hz?130:i<=2*hz?-42:19;
                    m.HeadTilt=i==0?0:i<=hz?40:-12;
                    neck.Body(m,now);neck.Head(m,b);
                    double velocity=(m.HeadTurn-before)*hz;
                    peak=Math.Max(peak,Math.Abs(velocity-rate)*hz);
                    step=Math.Max(step,Math.Abs(m.HeadTurn-before));
                    before=m.HeadTurn;rate=velocity;
                    if(i>0&&i%(hz/25)==0){
                        int j=i/(hz/25)-1;
                        if(hz==25)reference[j]=before;else diff=Math.Max(diff,Math.Abs(reference[j]-before));
                    }
                }
                Console.WriteLine("    Motor çıkışı {0} Hz · adım {1:F3}°, ivme {2:F1}°/sn², zaman uyumsuzluğu {3:F3}°",hz,step,peak,diff);
                Check(peak<2400.01&&step<277.0/hz&&diff<.10&&Math.Abs(before-19)<.01&&
                    b.Seed==seed&&b.Mind.Intention==intent&&b.Action==action,
                    "Kas etkinliği kesintisiz frenliyor ve karar durumunu değiştirmiyor · "+hz+" Hz");
            }
            double duration=0;
            for(int i=0;i<600;i++){
                long gap=(i+1)*1000/60-i*1000/60;
                duration+=MotorClock.Seconds(gap,1.0/60);
            }
            Check(Near(duration,10)&&MotorClock.Seconds(16,600)==600&&MotorClock.Due(16,false,true)
                &&!MotorClock.Due(3,false,true)&&!MotorClock.Due(40,true,true)&&MotorClock.Due(80,true,true)&&MotorClock.Due(40,true,false),
                "Görüntü yenileme biyolojik saati hızlandırmıyor, çizim durursa yedek saat çalışıyor");
        }
        static void NeckSequence(Bird bird,int frame){
            double t=frame/25.0;
            bird.Time=150+Math.Floor(t);bird.Fraction=t-Math.Floor(t);bird.Duration=20;
            int onset=frame<20?0:frame<55?20:frame<95?55:95;
            bird.Elapsed=(int)((frame-onset)/25);
            bird.Action=frame>=20&&frame<95?Act.Taranıyor:Act.Bakiniyor;
            bird.Mind.Feathers.ContactSide=frame<55?1:0;
        }
        static void CervicalChecks(string dir,bool preview){
            MotorSignalChecks();
            var bird=Fresh();var motor=new BirdMotion();var gaze=new GazeMotion();var neck=new CervicalMotor();
            double maxRaw=0,maxActual=0,previousRaw=0,previous=0,right=0,left=0;
            for(int i=0;i<130;i++){
                NeckSequence(bird,i);double t=bird.Time+bird.Fraction;
                motor.Sample(bird,t,false);neck.Body(motor,t);gaze.Update(bird,motor,t);
                double raw=motor.HeadTurn;neck.Head(motor,bird);
                if(i>0){maxRaw=Math.Max(maxRaw,Math.Abs(raw-previousRaw));maxActual=Math.Max(maxActual,Math.Abs(motor.HeadTurn-previous));}
                if(i==52)right=motor.HeadTurn;if(i==93)left=motor.HeadTurn;
                previousRaw=raw;previous=motor.HeadTurn;
            }
            Console.WriteLine("    Boyun, 25 kare/sn: hedef sıçraması {0:F2}°, çizilen en büyük kare adımı {1:F2}°, sağ/sol {2:F1}° / {3:F1}°",maxRaw,maxActual,right,left);
            Check(maxRaw>195&&maxActual<14&&right>96&&left< -96,"Bakım omzu değişince baş ara açılardan geçerek iki tam duruşa erişiyor");
            double before=motor.HeadTurn;
            motor.Sample(bird,1000,false);neck.Body(motor,1000);motor.HeadTurn=120;neck.Head(motor,bird);
            Check(Math.Abs(before-motor.HeadTurn)<24,"Uzun çizim aralığından sonraki ilk karede boyun hedef açıya sıçramıyor");
            foreach(var act in new[]{Act.Yiyor,Act.Iciyor}){
                var b=Fresh();b.Action=act;b.Station=act==Act.Iciyor?Place.Suluk:Place.Yemlik;b.Duration=16;
                var muscles=new CervicalMotor();var attention=new GazeMotion();var m=new BirdMotion();
                double nearest=10;
                for(int i=0;i<225;i++){
                    double age=i/25.0;b.Elapsed=(int)age;b.Time=300+b.Elapsed;b.Fraction=age-b.Elapsed;
                    double t=b.Time+b.Fraction;m.Sample(b,t,act==Act.Yiyor);muscles.Body(m,t);attention.Update(b,m,t);muscles.Head(m,b);
                    if(m.Dip>.98){var tip=FeedingPose.Tip(m);var contents=PerchFurniture.Contents(b,act==Act.Iciyor);
                        if(Math.Abs(tip.X-contents.X)<.14&&Math.Abs(tip.Z-contents.Z)<.14)nearest=Math.Min(nearest,Math.Abs(tip.Y-contents.Y));}
                }
                Check(nearest<.025,"Boyun kaslarıyla gaga çizilmiş yüzeye erişiyor · "+act);
            }
            var bend=new NeckBend();var p=FeedingPose.Neck+new Vector3D(0,0,.26);Point3D prior=p;
            foreach(double angle in new[]{179.9,180,180.1}){
                var matrix=Matrix3D.Identity;matrix.RotateAt(new Quaternion(new Vector3D(0,1,0),angle),FeedingPose.Neck);bend.Update(matrix);
                Point3D result;Vector3D normal;bend.Deform(p,new Vector3D(0,0,1),.5,out result,out normal);
                Check(Math.Abs((result-FeedingPose.Neck).Length-.26)<.0002&&(angle==179.9||(result-prior).Length<.001),"Ense halkası yarım dönüşte yön ve hacim sürekliliğini koruyor · "+angle);prior=result;
            }
            if(!preview)return;
            string path=Path.Combine(dir,"neck-turn");Directory.CreateDirectory(path);
            var scene=new AviaryScene{Width=640,Height=500};var size=new Size(640,500);
            scene.Measure(size);scene.Arrange(new Rect(size));scene.UpdateLayout();
            scene.SetCamera(new Point3D(AviaryGeometry.WorldX(Life.X(Place.Tunek)),.85,0),2.40,-28,12);
            for(int i=0;i<130;i++){NeckSequence(bird,i);scene.Pose(bird);Snap(scene,Path.Combine(path,i.ToString("D3")+".png"));}
        }
    }
}
