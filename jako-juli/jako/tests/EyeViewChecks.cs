using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Drawing=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static EyePose EyeSample(double turn,double tilt=0,double close=0){
            var m=Matrix3D.Identity;
            m.Rotate(new Quaternion(new Vector3D(1,0,0),tilt));
            m.Rotate(new Quaternion(new Vector3D(0,1,0),turn));
            return new EyePose(m.Transform(new Point3D(-.13,0,0)),m.Transform(new Point3D(.13,0,0)),
                m.Transform(new Vector3D(0,1,0)),0,close){Desktop=new Point(-900,-20),PixelsPerUnit=100};
        }
        static void RetinalAdaptationClock(){
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            Func<int,int,SpatialFrame> frame=(ms,level)=>{
                var at=origin.AddMilliseconds(ms);
                var sample=new SpatialFrame(EyeSample(0),at){CameraAt=at};
                if(level>=0){
                    sample.Source[0]=7;
                    sample.Bgr[0]=sample.Bgr[1]=sample.Bgr[2]=(byte)level;
                }
                return sample;
            };
            foreach(int start in new[]{32,224})foreach(int lead in new[]{20,600}){
                var cells=new SpatialVision();int next=256-start;
                Action<int,int> take=(time,light)=>{
                    var sample=frame(time,light);cells.Receive(sample,sample.At);
                };
                take(-lead,start);take(0,next);
                double amplitude=Math.Abs(next-start)/255.0;
                bool ok=true;
                foreach(int time in new[]{0,17,59,132,340,500}){
                    take(time,next);
                    double response=(next>start?cells.On:cells.Off)[0];
                    ok&=Math.Abs(response-amplitude*Math.Exp(-time/380.0))<1e-5
                        &&(next>start?cells.Off:cells.On)[0]==0;
                }
                Check(ok,"Retina aydınlık değişimine maruz kalınan süreyle alışır, önceki karenin yaşıyla değil");
                take(523,start);
                double expected=amplitude*(1-Math.Exp(-523/380.0));
                Check(Math.Abs((next>start?cells.Off:cells.On)[0]-expected)<1e-5,"Ters ışık değişimi birikmiş uyum düzeyinden ölçülür");
                take(540,-1);take(570,next);
                bool missingReset=cells.On[0]==0&&cells.Off[0]==0;
                take(1320,start);
                Check(missingReset&&cells.On[0]==0&&cells.Off[0]==0,"Ölçülmeyen hücre ve kesilen akış eski ışığa karşıtlık üretmez");
            }
        }
        static void EyeViewChecks(){
            RetinalAdaptationClock();
            var now=DateTime.UtcNow;var room=new RetinalField(160,90,RetinalAim.Centre,now);
            for(int i=0;i<160*90;i++)room.Colour[i*4+(i%160<80?0:1)]=255;
            var original=(byte[])room.Colour.Clone();
            var photo=new byte[100*130*4];
            for(int i=0;i<100*130;i++)photo[i*4+2]=255;
            var peer=new PeerCrop{At=now,Bounds=new Drawing.Rectangle(-550,-85,100,130),Bytes=photo,Width=100,Height=130};
            var birds=new[]{peer};
            Func<EyePose,SpatialFrame> take=p=>new SpatialRetina(p,now).Observe(room,null,null,birds);
            var forward=take(EyeSample(0));int left=(90*320+120)*4,right=(90*320+200)*4;
            Check(forward.Pixels[7]>0&&forward.Pixels[14]==0&&forward.Bgr[left]>200&&forward.Bgr[right+1]>200&&
                original.SequenceEqual(room.Colour),"Öne bakarken oda yönü korunur, yan kuş görünmez ve duyusal girdi değişmez");
            var side=take(EyeSample(79));
            Check(side.Pixels[14]>0&&side.PeerAt==now&&side.Bgr[(90*320+160)*4+2]>200,
                "Aynı karede sağa dönünce negatif ekran koordinatındaki kuş bakış merkezine gelir");
            var other=take(EyeSample(-79));
            Check(other.Pixels[14]==0&&other.Bgr[(90*320+160)*4+2]<10,
                "Baş diğer tarafa dönünce önceki kuş görüntüsü merkezde kalmaz");
            var back=take(EyeSample(180));
            Check(back.Pixels[7]==0&&back.Pixels[14]==0&&back.Bgr.All(v=>v==0),
                "Arkaya bakış, ölçülmeyen bölgeyi öndeki oda karesiyle doldurmaz");
            Check(take(EyeSample(0,85)).Pixels[7]==0,"Aşağı bakışta oda görüntüsü görüş alanının dışına çıkar");
            var closed=take(EyeSample(79,0,1));
            Check(closed.Source.All(v=>v==0)&&closed.Bgr.All(v=>v==0),"Kapalı gözler son kareyi göstermez");
            var near=EyeSample(25);near.Desktop=new Point(-538,-20);var close=take(near);
            Check(close.Pixels[14]>0&&close.Bgr[(90*320+160)*4+2]>200,
                "Kuşun yeri değişmeden Jako yer değiştirdiğinde görüş doğrultusu yeniden hesaplanır");
            var cells=new SpatialVision();
            Check(cells.Receive(forward,now)&&cells.Active>0&&cells.Boundary.Max()>.4&&cells.BlueYellow.Max()>.9&&
                cells.RedGreen.Min()<-.9,"Görsel giriş renk karşıtlığı ve kenar etkinliğine dönüşür");
            cells.Reset();
            Check(cells.Last==null&&cells.Active==0&&cells.Light.Sum()==0,"Algı kesilince duyusal kare ve geçici etkinlik bırakılır");
            var b=Fresh();var plumage=new Plumage();var motion=new BirdMotion();motion.Sample(b,0,false);
            motion.Yaw=42;motion.Pitch=0;motion.Lean=0;motion.HeadTurn=-72;motion.HeadTilt=25;motion.HeadRoll=0;
            var toward=new Vector3D(0,0,1);plumage.Pose(b,motion,toward);
            var first=plumage.Eyes(new Vector3D());
            Check(Math.Abs(first.Bearing+30)<.1&&Math.Abs(first.Pitch+25)<.1,
                "Bakış açısı boyun ve gövdenin gerçek birleşik dönüşünden gelir");
            motion.EyeX=.8;motion.EyeY=.8;plumage.Pose(b,motion,toward);
            var iris=plumage.Eyes(new Vector3D());
            Check(iris.Bearing>first.Bearing&&iris.Pitch>first.Pitch&&Math.Abs(Vector3D.DotProduct(iris.Up,iris.Forward))<1e-6,
                "Baş sabitken göz bebeği hareketi bakış eksenini iki yönde de değiştirir");
            var give=new Vector3D(-.021,.015,.01);
            plumage.LoadNeck(give,motion);var fitted=plumage.Eyes(new Vector3D());
            Check((fitted.Origin-iris.Origin-give).Length<1e-6,"Temasta boyun esnemesi göz konumuna bir defa yansır");
            var scene=new AviaryScene{Width=490,Height=268};scene.Measure(new Size(490,268));scene.Arrange(new Rect(0,0,490,268));
            scene.Pose(b);var home=scene.ReadEyes();scene.ComposeLocal(new Vector(80,0));var local=scene.ReadEyes();
            scene.MobileView();scene.ComposeMobile(new Vector(80,0),new Rect(-150,0,650,268));
            var mobile=scene.ReadEyes();
            Check(Near(local.Origin.X-home.Origin.X,80*6.32/490)&&(mobile.Origin-local.Origin).Length<1e-6,
                "Yerel ve uçuş pencerelerinde aynı fiziksel kayma aynı göz konumunu verir");
            scene.ComposeLocal(new Vector());
            var stage=new Window{Content=scene,Width=510,Height=310,Opacity=0,ShowActivated=false,ShowInTaskbar=false};
            try{
                stage.Show();stage.UpdateLayout();var actual=scene.ReadEyes();
                SpatialWithoutWindow(scene);
                var cortex=b.Mind.Vision.Spatial;
                string blocked=null;
                var viewer=new VisionWindow(()=>new CareReading(),()=>blocked,cortex)
                    {Opacity=0,ShowActivated=false,ShowInTaskbar=false};
                try{
                    viewer.Show();var stamp=DateTime.UtcNow;
                    var visible=new PeerCrop{At=stamp,Bytes=peer.Bytes,Width=100,Height=130,
                        Bounds=new Drawing.Rectangle((int)actual.Desktop.X+140,(int)actual.Desktop.Y-65,100,130)};
                    var field=new RetinalField(160,90,RetinalAim.Centre,stamp);
                    var image=new SpatialRetina(actual,stamp).Observe(field,null,null,new[]{visible});
                    cortex.Receive(image,stamp);viewer.UpdateView(stamp);
                    Check(viewer.HasImage&&image.Pixels[14]>0&&Object.ReferenceEquals(cortex.Last,viewer.Displayed),
                        "Gerçek pencere koordinatlarıyla kuş ağ girdisine girer ve panel aynı örneği alır");
                    var copy=new byte[image.Bgr.Length];viewer.ImageData.CopyPixels(copy,4*SpatialFrame.W,0);
                    Check(copy.SequenceEqual(image.Bgr),"Görsel ağa gelen 230.400 bayt ile panelin görüntü belleği birebir eşleşir");
                    var later=stamp.AddSeconds(3.1);var next=new RetinalField(160,90,RetinalAim.Centre,later);
                    var expired=new SpatialRetina(actual,later).Observe(next,null,null,new[]{visible});
                    cortex.Receive(expired,later);viewer.UpdateView(later);
                    Check(viewer.HasImage&&viewer.Displayed.Pixels[14]==0,"Güncel oda eski masaüstü karesini canlandırmaz");
                    blocked="Uyku";viewer.UpdateView(later);
                    Check(!viewer.HasImage,"Uyku sırasında panelde görüntü kalmaz");
                    cortex.Reset();blocked=null;viewer.UpdateView(later);
                    Check(!viewer.HasImage,"Görüş kesintisinden sonra eski kare geri gelmez");
                    var noScreen=new SpatialRetina(actual,later).Observe(next,null,null,null);
                    Check(noScreen.Pixels[14]==0&&!noScreen.HasMesh,"Ekran izni olmadan oda katmanına komşu eklenmez");
                }finally{viewer.Close();}
            }finally{stage.Close();}
            SceneWireChecks(scene);
        }
    }
}
