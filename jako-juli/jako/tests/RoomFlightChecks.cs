using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Drawing=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static Rect Shift(Rect r,Vector v){if(!r.IsEmpty)r.Offset(v);return r;}
        static void ArrangeView(FrameworkElement v,double w,double h){var size=new Size(w,h);v.Measure(size);v.Arrange(new Rect(size));v.UpdateLayout();}
        static byte[] Frame(FrameworkElement view,double scale=1){
            int w=(int)Math.Round(view.ActualWidth*scale),h=(int)Math.Round(view.ActualHeight*scale);
            var bmp=new RenderTargetBitmap(w,h,96*scale,96*scale,PixelFormats.Pbgra32);
            bmp.Render(view);var pixels=new byte[w*h*4];bmp.CopyPixels(pixels,w*4,0);return pixels;
        }
        static void SightAndChoice(){
            var support=new NeighbourHabitat{Left=new Point(-160,50),Right=new Point(-30,50),Body=new Rect(-155,24,80,54),Session="wood",Scale=1,Radius=4,Hollow=true};
            var screen=new Drawing.Rectangle(-200,0,200,100);var now=DateTime.UtcNow;
            using(var bmp=new Drawing.Bitmap(200,100))using(var g=Drawing.Graphics.FromImage(bmp)){
                g.Clear(Drawing.Color.Wheat);
                Check(!PerchSight.VisibleRuns(bmp,screen,support,now).Any(),"Yayımlanmış koordinat düz örtünün arkasında görsel dal sayılmıyor");
                g.FillRectangle(Drawing.Brushes.SaddleBrown,40,50,131,8);
                var edge=PerchSight.VisibleRuns(bmp,screen,support,now).Single();
                Check(edge!=null&&edge.Start==0&&edge.End==1,"Negatif ekrandaki boş dal piksel örneklerinden seçiliyor");
                g.FillRectangle(Drawing.Brushes.Wheat,90,35,110,35);
                var partial=PerchSight.VisibleRuns(bmp,screen,support,now).Single();
                Check(partial!=null&&partial.End<.42&&!partial.Matches(support,now.AddSeconds(9)),"Dalın örtülen bölümü ve eski görüntüsü seçenekten çıkıyor");
                int outside=0,stayed=0;
                for(int seed=1;seed<=192;seed++){
                    var b=Fresh();b.Seed=seed*3517;b.Station=b.Target=Place.Tunek;
                    b.Energy=140;b.Water=26;b.Social=.01;b.Stress=.10;b.Fatigue=.10;b.ExploreNeed=1;
                    b.Room.Nest=support;b.Room.Sights=new[]{edge};
                    var feet=new Point(280,70);b.Room.Layout(new Rect(253,10,54,70),feet);
                    b.Room.SetAnchor(Place.Tunek,feet);b.Room.SetAnchor(Place.Suluk,feet+new Vector(110,0));
                    for(int step=0;step<360&&!b.Room.Travelling;step++)Life.Advance(b,1);
                    if(b.Room.Travelling)outside++;else stayed++;
                }
                Console.WriteLine("    Başka kuş olmadan 192 deneme · dış dala yönelen {0}, yönelmeyen {1}",outside,stayed);
                Check(outside>0&&stayed>0,"Başka kuş yokken olağan karar döngüsünden hem dış dala yönelme hem bulunduğu çevrede kalma çıkıyor");
            }
        }
        static void GripAndCamera(){
            var b=Fresh();b.Station=b.Target=Place.Tunek;b.Action=Act.Bakiniyor;b.Time=180;
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
            double scale=630.0/490;
            Func<Point,Point> screen=q=>new Point(1274+q.X*scale,671+q.Y*scale);
            var rail=scene.BranchProfile().Select(screen).ToArray();
            var feet=screen(scene.GroundBelowFeet());var bb=scene.BirdBounds();
            var home=new Rect(screen(bb.TopLeft),screen(bb.BottomRight));
            var pieces=scene.ContactParts().Select(r=>r.IsEmpty?r:new Rect(screen(r.TopLeft),screen(r.BottomRight))).ToArray();
            var original=Frame(scene);var left=scene.BranchTip(false);var right=scene.BranchTip(true);
            var reference=TouchPoint(scene,BodyProjection.Head,ContactSite.Head);
            double worst=0;int collisions=0,drifts=0;
            for(int i=0;i<6;i++){
                var room=new RoomTravel();room.SetRail(rail,new[]{new Rect(1335,962,61,32),new Rect(1777,962,61,32)});
                room.Layout(home,feet,pieces);room.Peer=new NeighbourHabitat{Body=new Rect(1393+i*22,890,183,183),Session="peer"};
                var offset=room.Position(b,home);
                worst=Math.Max(worst,Math.Abs((feet+offset).Y-RoomTravel.OnRail(rail,feet.X+offset.X).Y));
                foreach(var piece in pieces)if(!piece.IsEmpty&&Shift(piece,offset).IntersectsWith(room.Peer.Body))collisions++;
                room.Peer.Body=new Rect(900,890,183,183);
                for(int n=0;n<12;n++)if((room.Position(b,home)-offset).Length>.01)drifts++;
                if(i==0){
                    scene.ComposeLocal(offset/scale);
                    Check(scene.ContactAt(reference+offset/scale,false)==ContactSite.Head,
                        "Aynı derinlik sahnesinde yer değiştiren başın gerçek temas noktası da taşınıyor");
                }
            }
            Console.WriteLine("    Altı açılış · ayak-dal hatası {0:F3} px, çakışma {1}, geri sıçrama {2}",worst,collisions,drifts);
            Check(worst<.1&&collisions==0&&drifts==0,"Duran kuş çakışma çözülünce dalı bırakmıyor ve eski noktaya sıçramıyor");
            var movedImage=Frame(scene);int changes=0;
            for(int i=0;i<original.Length;i+=4){
                int x=(i/4)%490;if(x>=150&&x<=390)continue;
                if(original[i]!=movedImage[i]||original[i+1]!=movedImage[i+1]||original[i+2]!=movedImage[i+2]||original[i+3]!=movedImage[i+3])changes++;
            }
            Check(left==scene.BranchTip(false)&&right==scene.BranchTip(true)&&changes<12,
                "Kuşun yatay düzeltmesinde iki kap ve dalın uçları aynı piksellerde · fark "+changes);
            scene.ComposeLocal(new Vector());
        }
        static void DesktopFlightBounds(){
            int frames=0;
            foreach(double scale in new[]{1,1.25,1.5})foreach(double origin in new[]{-1870.5,124.25})
            foreach(int side in new[]{0,1,2,3}){
                var house=new Rect(origin,671.25,630*scale,345*scale);
                var view=Rect.Empty;
                for(int i=0;i<240;i++){
                    double w=(151+16*Math.Sin(i*.2))*scale,h=(144+12*Math.Cos(i*.1))*scale;
                    double edge=(i%2==0?.5:-.5)*scale;
                    var bird=new Rect(side==0?house.Left-w+edge:side==1?house.Right+edge:house.Left+170*scale,
                        side==2?house.Top-h+edge:side==3?house.Bottom+edge:house.Top+80*scale,w,h);
                    var next=Habitat.FlightBounds(house,bird,view);
                    if(!next.Contains(bird)||i>0&&next!=view)throw new Exception("Ekran sınırındaki poz pencereyi oynattı");
                    view=next;frames++;
                }
                var centre=new Rect(house.Left+house.Width*.4,house.Top+house.Height*.4,100*scale,80*scale);
                if(!Habitat.FlightBounds(house,centre,view).IsEmpty)throw new Exception("Dönüşte boş uçuş yüzeyi tutuldu");
                var remote=centre;remote.Offset(-3*house.Width,-house.Height);view=Rect.Empty;
                for(int i=0;i<120;i++){
                    var bird=Shift(remote,new Vector(Math.Cos(i*.3)*23,Math.Sin(i*.1)*30));
                    var next=Habitat.FlightBounds(house,bird,view);
                    if(!next.Contains(bird)||i>0&&next!=view)throw new Exception("Uzakta kanatla birlikte pencere yer değiştirdi");
                    view=next;frames++;
                }
            }
            Check(frames==8640,"Dört kenarda ve uzakta 8.640 pozda uçuş yüzeyi iki ekran yönünde ve üç ölçekte sabit kaldı");
        }
        static void ResidentFlightProjection(AviaryScene scene,Viewport3D mobile){
            var view=new Rect(-180,-120,850,508);var size=view.Size;
            var resident=Frame(scene);
            var reference=new Viewport3D{Width=size.Width,Height=size.Height,Camera=mobile.Camera};
            reference.Children.Add(new ModelVisual3D{Content=((ModelVisual3D)scene.Children[0]).Content});
            var bounds=scene.BirdBounds();var centre=new Point(bounds.X+bounds.Width/2,bounds.Y+bounds.Height/2);
            int worst=0,seam=0,perchChanges=0;
            foreach(var edge in new[]{new Point(0,150),new Point(490,150),new Point(245,0),new Point(245,268)}){
                scene.ComposeMobile(edge-centre,view);
                ArrangeView(mobile,size.Width,size.Height);ArrangeView(reference,size.Width,size.Height);
                var tiles=Frame(mobile);var whole=Frame(reference);
                var home=Frame(scene);
                // Render both windows independently at their own pixel origin,
                // then place the home buffer at its desktop position.
                for(int y=0;y<268;y++){
                    int row=4*((y-(int)view.Top)*(int)size.Width-(int)view.Left);
                    for(int x=0;x<490;x++)if(tiles[row+x*4+3]!=0)
                        throw new Exception("Uçuş katmanı ana pencerenin üstüne ikinci bir görüntü çizdi");
                    Buffer.BlockCopy(home,y*490*4,tiles,row,490*4);
                }
                // Inspect an uncovered end of the perch and the bowl in the
                // resident window itself, including when the bird straddles the edge.
                int fixedPixels=0,changedPixels=0;
                int startX=edge.X<245?375:0;
                for(int y=155;y<268;y++)for(int x=startX;x<startX+115;x++){
                    int at=(y*490+x)*4;
                    if(resident[at+3]<120)continue;
                    fixedPixels++;
                    if(Math.Abs(resident[at]-home[at])+Math.Abs(resident[at+1]-home[at+1])+
                       Math.Abs(resident[at+2]-home[at+2])+Math.Abs(resident[at+3]-home[at+3])>10)changedPixels++;
                }
                if(fixedPixels<1000)throw new Exception("Sabit dal ucundan yeterli piksel ölçülmedi");
                perchChanges=Math.Max(perchChanges,changedPixels);
                int mismatches=0,border=0,inside=0,outside=0;
                for(int i=0;i<tiles.Length;i+=4){
                    int x=(i/4)%(int)size.Width+(int)view.X,y=(i/4)/(int)size.Width+(int)view.Y;
                    bool near=(new Point(x,y)-edge).Length<65;
                    if(near&&whole[i+3]>160){
                        if(x>=0&&x<490&&y>=0&&y<268)inside++;else outside++;
                    }
                    if(Math.Abs(tiles[i]-whole[i])+Math.Abs(tiles[i+1]-whole[i+1])+
                       Math.Abs(tiles[i+2]-whole[i+2])+Math.Abs(tiles[i+3]-whole[i+3])<=32)continue;
                    mismatches++;if(near&&(x==-1||x==0||x==489||x==490||y==-1||y==0||y==267||y==268))border++;
                }
                if(inside<100||outside<100)throw new Exception("Kuş iki çizim alanına yayılmadı");
                worst=Math.Max(worst,mismatches);seam=Math.Max(seam,border);
            }
            Console.WriteLine("    Dört yönde birleşim · en fazla {0} piksel farkı, sınırda {1}, sabit tünek ve kapta {2}",worst,seam,perchChanges);
            Check(worst<180&&seam<10&&perchChanges<12,"Dört kenardan geçen kuş, tünek ve kaplar tek derinlik sahnesiyle örtüşüyor");
            scene.ComposeLocal(new Vector());
        }
        static void CroppedFlightProjection(AviaryScene scene,Viewport3D mobile){
            var reference=new Viewport3D{Camera=mobile.Camera};
            reference.Children.Add(new ModelVisual3D{Content=((ModelVisual3D)scene.Children[0]).Content});
            var body=scene.BirdBounds();var centre=new Point(body.X+.5*body.Width,body.Y+.5*body.Height);
            int partial=0,detached=0,silhouette=0;double worst=0;
            foreach(double scale in new[]{1.0,1.5,2.0}){
                var house=new Rect(-1920,87,490*scale,268*scale);Rect previous=Rect.Empty;
                foreach(var target in new[]{new Point(30,0),new Point(0,-95),new Point(-600,50),
                    new Point(490,131),new Point(1130,50),new Point(85,268)}){
                    var shift=(target-centre)*scale;
                    shift=new Vector(Math.Round(shift.X),Math.Round(shift.Y));
                    var moved=new Rect(house.TopLeft+(Vector)body.TopLeft*scale+shift,
                        new Size(body.Width*scale,body.Height*scale));moved.Inflate(2,2);
                    var window=Habitat.FlightBounds(house,moved,previous);previous=window;
                    var view=new Rect((window.Left-house.Left)/scale,(window.Top-house.Top)/scale,
                        window.Width/scale,window.Height/scale);
                    scene.ComposeMobile(shift/scale,view);
                    reference.Width=view.Width;reference.Height=view.Height;
                    ArrangeView(mobile,view.Width,view.Height);ArrangeView(reference,view.Width,view.Height);
                    var home=Frame(scene,scale);var wing=Frame(mobile,scale);var expected=Frame(reference,scale);
                    if(window.IntersectsWith(house)&&!window.Contains(house))partial++;
                    if(!window.IntersectsWith(house))detached++;
                    int opaque=0,changed=0,alphaChanges=0;
                    for(int y=0;y<(int)window.Height;y++)for(int x=0;x<(int)window.Width;x++){
                        int wx=x+(int)(window.Left-house.Left),wy=y+(int)(window.Top-house.Top);
                        int pixel=4*(y*(int)window.Width+x);
                        bool local=wx>=0&&wx<(int)house.Width&&wy>=0&&wy<(int)house.Height;
                        if(local&&wing[pixel+3]!=0)throw new Exception("Katmanlar aynı fiziksel pikseli boyadı");
                        var layer=local?home:wing;int at=local?4*(wy*(int)house.Width+wx):pixel;
                        if(!local&&wing[at+3]>160)opaque++;
                        int diff=0;for(int ch=0;ch<4;ch++)diff+=Math.Abs(expected[pixel+ch]-layer[at+ch]);
                        if(diff>32)changed++;
                        if(Math.Abs(expected[pixel+3]-layer[at+3])>32)alphaChanges++;
                    }
                    if(opaque<100)throw new Exception("Uçuş katmanında dışarıdaki kuş görülmedi");
                    worst=Math.Max(worst,changed/(scale*scale));
                    silhouette=Math.Max(silhouette,alphaChanges);
                }
            }
            Console.WriteLine("    Uçuş penceresi · {0} kısmi, {1} ayrık · 1× ölçeğinde en fazla {2:F1} renk pikseli, dış hatta {3} fiziksel piksel farkı",partial,detached,worst,silhouette);
            Check(partial==12&&detached==6&&worst<60&&silhouette<=2,"Üç ekran ölçeğinde kısmen örtüşen ve uzaktaki uçuş pencereleri aynı dünya konumunu çiziyor");
            scene.ComposeLocal(new Vector());
        }
        static void RoomFlightChecks(string dir,bool preview){
            WingContactRelease(dir);WingGapChecks(dir);WingProjectionChecks();
            GripAndCamera();DesktopFlightBounds();FlightScaleAndTiming();
            SightAndChoice();ApproachChecks();WingClearance();TouchAndRecognition();
            var separating=new RoomTravel{Peer=new NeighbourHabitat{Body=new Rect(42,40,20,20)}};
            var gap=new[]{new Rect(10,45,20,12),new Rect(75,43,20,12)};var enclosing=Rect.Union(gap[0],gap[1]);
            separating.Layout(enclosing,new Point(30,60),gap);var staticBird=Fresh();
            separating.Position(staticBird,enclosing);
            Check(!separating.Blocked&&enclosing.IntersectsWith(separating.Peer.Body),"Kanat ile gövde arasındaki boş izdüşüm katı engele dönüşmüyor");
            var diagonal=new RoomTravel{Peer=new NeighbourHabitat{Body=new Rect(50,50,40,30)}};
            diagonal.Position(staticBird,new Rect(10,10,10,10));
            var sweep=new Rect(65,53,10,10);var correction=diagonal.Position(staticBird,sweep);
            Check(diagonal.Blocked&&correction.X==0&&sweep.Bottom+correction.Y<50,"Çapraz çarpmada ilk temas yüzeyi boyunca yatay hareket korunuyor");
            var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
            var mobile=scene.MobileView();ResidentFlightProjection(scene,mobile);CroppedFlightProjection(scene,mobile);
            var house=new Vector(390,255);var nestAt=new Vector(35,310);
            var hollow=new NestHollow();hollow.View.Width=162;hollow.View.Height=192;ArrangeView(hollow.View,162,192);
            var surface=new NeighbourHabitat{Session="box",Hollow=true,Left=hollow.Grip(false)+nestAt,Right=hollow.Grip(true)+nestAt,Scale=1,Radius=hollow.GripRadius()};
            room.Nest=surface;
            var peer=new NeighbourHabitat{Body=new Rect(299,375,60,75),Session="solid",Scale=1};room.Peer=peer;
            foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,scene.Support(p)+house);
            var home=scene.GroundBelowFeet()+house;var bounds=Shift(scene.BirdBounds(),house);
            scene.MeasureFlightLayout(room,bounds,home,null,1);room.Position(b,bounds);
            room.Sights=new[]{new PerchSight{Surface=surface,Start=0,End=1,Captured=DateTime.UtcNow}};
            var gaze=new EyePose(new Point3D(),new Point3D(.1,0,0),new Vector3D(0,1,0),0,0);
            var sample=new SpatialFrame(gaze,DateTime.UtcNow);
            sample.Pixels[15]=8;
            var report=room.NestReport;int seed=b.Seed;
            report.Observe(sample);
            Check(report.Image==sample.At&&report.Branch==DateTime.MinValue&&report.Target==DateTime.MinValue&&
                report.Read(sample,room,DateTime.UtcNow).Contains("dal seçilemiyor")&&b.Seed==seed,
                "Ekran taramasındaki dal ve gözdeki yuva yüzeyi kendi başına gözde dal ya da uçuş kaydı üretmiyor");
            sample.Supports=room.Sights;report.Observe(sample);
            Check(report.Branch==sample.At&&report.Target==DateTime.MinValue&&!room.Travelling&&b.Seed==seed,
                "Gözde dal ölçümü hedef seçimi veya hareket başlatmıyor");
            Check(room.ChooseOutside(b,0),"Yuva girişindeki kavranabilir gerçek dal mevcut bir hareket hedefi");
            b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
            Check(report.Target!=DateTime.MinValue&&report.Release==DateTime.MinValue&&report.Landing==DateTime.MinValue,
                "Rota seçimi havalanma ve konmadan ayrı izleniyor");
            var canvas=new Canvas{Width=900,Height=570,Background=new SolidColorBrush(Color.FromRgb(228,225,217)),ClipToBounds=true};
            var obstacle=new Viewport3D{Width=peer.Body.Width,Height=peer.Body.Height,Camera=new OrthographicCamera(new Point3D(0,.59,5),new Vector3D(0,-.07,-5),new Vector3D(0,1,0),1)};
            var wood=new Model3DGroup();AviaryGeometry.Light(wood);
            wood.Children.Add(AviaryGeometry.Part(AviaryGeometry.Tube(new[]{new Point3D(-.09,-.02,0),new Point3D(-.02,.52,0),new Point3D(.12,1.14,0)},new[]{.27,.23,.17},32),AviaryGeometry.Texture("Bark")));
            obstacle.Children.Add(new ModelVisual3D{Content=wood});canvas.Children.Add(obstacle);Canvas.SetLeft(obstacle,peer.Body.Left);Canvas.SetTop(obstacle,peer.Body.Top);
            foreach(var view in new FrameworkElement[]{hollow.View,scene,mobile})canvas.Children.Add(view);
            Canvas.SetLeft(hollow.View,nestAt.X);Canvas.SetTop(hollow.View,nestAt.Y);hollow.View.Opacity=.22;
            Canvas.SetLeft(scene,house.X);Canvas.SetTop(scene,house.Y);
            string path=Path.Combine(dir,"oda-ucusu");if(preview)Directory.CreateDirectory(path);
            int blocked=0,penetrations=0,frames=b.Duration*25+1;
            Point last=home;double reverse=0;Vector offset=new Vector();
            for(int i=0;i<frames;i++){
                double t=i/25.0;b.Elapsed=(int)t;b.Time=100+b.Elapsed;b.Fraction=t-b.Elapsed;
                scene.Pose(b);var parts=scene.ContactParts().Select(r=>Shift(r,house)).ToArray();
                bounds=Shift(scene.BirdBounds(),house);var feet=scene.GroundBelowFeet()+house;
                scene.MeasureFlightLayout(room,bounds,feet,parts,1);offset=room.Position(b,bounds);
                var actual=feet+offset;reverse=Math.Max(reverse,actual.X-last.X);last=actual;
                if(room.Blocked)blocked++;
                foreach(var part in parts)if(Shift(part,offset).IntersectsWith(peer.Body))penetrations++;
                if(preview){
                    var baseRect=new Rect(0,0,490,268);var view=Shift(baseRect,offset);
                    scene.ComposeMobile(offset,view);
                    Canvas.SetLeft(mobile,house.X+view.X);Canvas.SetTop(mobile,house.Y+view.Y);
                    ArrangeView(canvas,900,570);Snap(canvas,Path.Combine(path,i.ToString("D3")+".png"));
                }
            }
            room.Arrive(b);double finalGap=(last-(surface.Left+(surface.Right-surface.Left)*.5)).Length;
            Check(report.Release>=report.Target&&report.Landing>=report.Release&&room.InHollow,
                "Yuvaya kalkış ve destekli iniş yalnız fiziksel ilerlemeden sonra kaydediliyor");
            Console.WriteLine("    Sola oda uçuşu · {0} kare, {1} engelleme, {2} kesişme, en büyük ters adım {3:F2} px, son dal merkezi farkı {4:F2} px",frames,blocked,penetrations,reverse,finalGap);
            Check(room.Abroad&&blocked==0&&penetrations==0&&reverse<.01&&finalGap<(surface.Right-surface.Left).Length*.5,
                "Açık kanatlar katı gövdeyi aşarken dönüşsüz sola uçuş ve iki ayak için dalda iniş");
            var testPose=new BirdMotion();b.Action=Act.Bakiniyor;testPose.Sample(b,b.Time,true);room.PlaceFeet(testPose,.94);
            var foot=testPose.Feet[0];var eye=new Vector3D(0,.35,.94);
            // A thin twig can hide a section of a rear digit while its tip
            // curves back into view. Check the full contact arc of all digits.
            int[] hidden=new int[4];
            for(int digit=0;digit<4;digit++)for(int n=0;n<=100;n++)
                if(foot.BehindBranch(foot.Toe(digit,n/100.0),eye))hidden[digit]++;
            Check(foot.RemoteWeight==1&&foot.RemoteRadius>0&&hidden[0]==0&&hidden[1]==0&&
                hidden[2]>0&&hidden[2]<101&&hidden[3]>0&&hidden[3]<101,
                "İnce dış dala yük binerken iki arka parmağın bir bölümü dalın arkasında, iki ön parmak ise görünür");
            int back=room.Begin(b,Place.Suluk,Act.Iciyor);
            Check(back>=2&&room.Travelling,"Dış tünekten suya geri dönülebiliyor");
        }
        static void FlightScaleAndTiming(){
            int trials=0;
            foreach(int direction in new[]{-1,1})foreach(double distance in new[]{280,600,1030}){
                int baseline=0;double[] strokes=new double[31],positions=new double[31];
                foreach(double scale in new[]{1,.75,1.25,1.5,2}){
                    var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;b.Mind.Intention=Intent.Look;
                    var start=new Point(-740,165);var target=start+new Vector(direction*distance*scale,0);
                    room.SetAnchor(Place.Tunek,start);room.SetAnchor(Place.Suluk,start+new Vector(146*scale,0));
                    var body=new Rect(start-new Vector(22,70)*scale,new Size(44*scale,74*scale));
                    room.Layout(body,start);room.Position(b,body);
                    var branch=new NeighbourHabitat{Session="wood",Left=target-new Vector(60*scale,0),
                        Right=target+new Vector(60*scale,0),Radius=4*scale,Scale=scale,Body=Rect.Empty};
                    room.Nest=branch;room.Sights=new[]{new PerchSight{Surface=branch,Start=0,End=1,Captured=DateTime.UtcNow}};
                    if(!room.ChooseOutside(b,0))throw new Exception("Ölçek karşılaştırması için dal görünmedi");
                    b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                    if(scale==1)baseline=b.Duration;
                    if(b.Duration!=baseline||baseline<2)throw new Exception("Görüntü büyüyünce uçuş süresi değişti · "+scale+" / "+distance);
                    for(int i=0;i<strokes.Length;i++){
                        double age=b.Duration*i/30.0;b.Elapsed=(int)age;b.Fraction=age-b.Elapsed;
                        double turns=room.StrokeTurns(b,room.LegProgress(b));
                        double progress=room.Position(b,body).X/scale;
                        if(scale==1){strokes[i]=turns;positions[i]=progress;}
                        else if(Math.Abs(progress-positions[i])>.01||Math.Abs(turns-strokes[i])>1e-8)
                            throw new Exception("Aynı fiziksel rotada konum veya kanat zamanlaması ölçekle değişti");
                    }
                    trials++;
                }
            }
            Check(trials==30,"İki yönde üç uzaklığa aynı uçuş, beş projeksiyon ölçeğinde aynı sürede aynı kanat evresine ve beden konumuna ulaşıyor");
        }
        static void WingContactRelease(string dir){
            var surface=ContactSurface(dir,new Rect(-10,-10,20,20));
            if(surface==null||!surface.Measured)throw new Exception("Temas yüzeyi okunamadı");
            int tested=0;
            foreach(double scale in new[]{.5,1,2})foreach(int first in new[]{BodyProjection.LeftWing,BodyProjection.RightWing})
            foreach(bool vertical in new[]{false,true})foreach(int sign in new[]{-1,1}){
                // Local bands are in view pixels. The peer and the previous
                // pose are published in desktop pixels.
                Func<double,double,Rect> band=(distance,offset)=>new Rect(
                    (vertical?offset:sign*distance)-5,(vertical?sign*distance:offset)-5,10,10);
                foreach(double old in new[]{13,17,0}){
                    var bird=Fresh();var room=bird.Room;bird.Action=Act.Ucuyor;bird.Duration=3;
                    room.SetAnchor(Place.Tunek,new Point());room.SetAnchor(Place.Suluk,new Point(128*scale,0));
                    var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    var body=new Rect(60,40,20,25);parts[0]=body;
                    if(old>0)parts[first+2]=band(old,13);
                    room.Layout(body,new Point(),parts);room.Position(bird,body);room.UpdatePeer(surface);
                    var fits=room.WingTest(bird,new Point(),128,new Point());
                    Func<double,bool> clear=d=>{
                        var tip=band(d,0);tip.Scale(1/scale,1/scale);parts[first+2]=tip;
                        return fits(parts,first);
                    };
                    if(!clear(15)||!clear(17)||clear(14.99)||clear(0)||clear(-18)!=(old==0))
                        throw new Exception("Temastan çekilme, karşıya geçiş veya ilk ölçüm karıştı");
                    var diagonal=band(16,-18);diagonal.Scale(1/scale,1/scale);parts[first+2]=diagonal;
                    if(old==13&&fits(parts,first))throw new Exception("Köşede karşı kenar aşıldı");
                    tested++;
                }
            }
            Check(tested==72,"72 kanat ölçümünde temas yüzeyinden geri çıkılabiliyor, karşı yüze geçilemiyor ve ilk karedeki kesişme görülüyor");
        }
        static void WingGapChecks(string dir){
            var view=new Viewport3D{Camera=new OrthographicCamera(new Point3D(0,1,6),new Vector3D(0,0,-1),new Vector3D(0,1,0),5)};
            var visual=new ModelVisual3D();view.Children.Add(visual);ArrangeView(view,400,240);
            var camera=visual.TransformToAncestor(view);var eye=new Vector3D(0,0,1);var feet=new Point(200,190);
            int cases=0;
            foreach(int sign in new[]{-1,1})foreach(bool between in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Action=Act.Ucuyor;b.Duration=3;b.Time=10;
                var mesh=new Plumage();
                var m=between?new BirdMotion{Yaw=sign*52,Spread=.95,ShoulderSweep=.1,Pitch=30,Beat=40,HandBeat=32,Recovery=.3,Fan=.53,Twist=11}:
                    new BirdMotion{Spread=1,Fan=.7,Beat=12,HandBeat=5};
                int first=sign<0?BodyProjection.LeftWing:BodyProjection.RightWing;
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(130,0));
                Func<Rect[],Rect> outline=p=>p.Skip(first).Take(3).Aggregate(Rect.Empty,(r,x)=>Rect.Union(r,x));
                Func<Rect[],double> leading=p=>sign>0?outline(p).Right-200:200-outline(p).Left;
                mesh.Pose(b,m,eye);var open=mesh.ContactParts(camera);
                var body=open.Aggregate(Rect.Empty,(r,x)=>Rect.Union(r,x));
                double edge=leading(open)-4;
                if(between){
                    // The hand rests behind the shoulder, below the open tip.
                    room.Peer=new NeighbourHabitat{Body=Rect.Empty,Fixtures=new[]{
                        new Rect(sign>0?136:258,156,6,14),new Rect(sign>0?258:136,70,6,40)}};
                }else{
                    room.Layout(body,feet,open);room.Position(b,body);
                    room.UpdatePeer(ContactSurface(dir,new Rect(sign>0?200+edge:200-edge-80,-50,80,400)));
                }
                var fit=room.WingTest(b,feet,130,feet);
                var target=b.Target;var seed=b.Seed;var decision=b.Mind.Intention;
                double spread=m.Spread;m.Spread=0;mesh.Pose(b,m,eye);var folded=mesh.ContactParts(camera);m.Spread=spread;
                if(fit(open,first)||fit(folded,first)==between)throw new Exception("Kanat aralığının iki sınırı kurulamadı");
                for(int frame=1;frame<=4;frame++){
                    b.Time=10+frame/60.0;mesh.Pose(b,m,eye);mesh.FitWings(b,m,camera,fit);
                    var after=mesh.ContactParts(camera);
                    if(!fit(after,first)||mesh.FreeWings!=(sign<0?2:1)||leading(after)<=leading(folded)+10||
                        !between&&(leading(after)>edge||leading(after)<edge-6))
                        throw new Exception("Bilek sığdığı halde kapandı veya sınırlı kanat serbest sayıldı");
                    var actual=after.Aggregate(Rect.Empty,(r,x)=>Rect.Union(r,x));
                    room.Layout(actual,feet,after);
                    if(room.Position(b,actual).Length>1e-8||room.Blocked||b.Target!=target||b.Seed!=seed||
                        b.Mind.Intention!=decision||b.Action!=Act.Ucuyor||m.Spread!=spread)
                        throw new Exception("Kanat teması gövdeyi veya uçuş planını değiştirdi");
                    cases++;
                }
            }
            Check(cases==16,"16 duruşta kanat güncellenen gövde yüzeyinden çekiliyor veya iki engelin arasına sığıyor, gövde yerinden oynamıyor");
            NarrowWingGap(camera,feet,eye);
        }
        static void NarrowWingGap(GeneralTransform3DTo2D camera,Point feet,Vector3D eye){
            int cases=0,blocked=0;
            foreach(int sign in new[]{-1,1})foreach(double top in new[]{171.2,166.1})foreach(bool closed in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Action=Act.Ucuyor;b.Duration=3;b.Time=10;
                var mesh=new Plumage();
                var m=new BirdMotion{Yaw=-sign*30,Spread=.95,ShoulderSweep=.1,Pitch=30,Beat=40,HandBeat=32,Recovery=.3,Fan=.53,Twist=11};
                int first=sign<0?BodyProjection.LeftWing:BodyProjection.RightWing;
                room.SetAnchor(Place.Tunek,feet);room.SetAnchor(Place.Suluk,feet+new Vector(130,0));
                Func<double,double,double,double,Rect> wall=(x,y,w,h)=>new Rect(sign>0?x:400-x-w,y,w,h);
                double far=closed?245:top>170?250.4:253;
                room.Peer=new NeighbourHabitat{Body=Rect.Empty,Fixtures=new[]{wall(242,top,9,175-top),wall(far,20,10,151)}};
                var fit=room.WingTest(b,feet,130,feet);
                var wing=new FeatherWing(sign);wing.Update(m,b.Mind.Feathers);
                Func<double,bool> clear=value=>{
                    var probe=new BodyProjection(camera);
                    probe.Wing(wing,FeedingPose.BodyTransform(m),first,m.Spread*value);
                    return fit(probe.Parts,first);
                };
                if(new[]{0.0,.25,.5,.75,1}.Any(clear)||clear(top>170?.125:.185)==closed)
                    throw new Exception("Dar kanat aralığı kurulamadı");
                var target=b.Target;var seed=b.Seed;var decision=b.Mind.Intention;
                for(int frame=0;frame<4;frame++){
                    b.Time=10+frame/60.0;mesh.Pose(b,m,eye);
                    mesh.FitWings(b,m,camera,fit);
                    var after=mesh.ContactParts(camera);
                    if(fit(after,first)==closed||mesh.FreeWings!=(sign>0?1:2)||m.Spread!=.95)
                        throw new Exception("Dar aralıkta temas veya serbest kanat ölçümü hatalı");
                    var actual=after.Aggregate(Rect.Empty,(r,p)=>Rect.Union(r,p));
                    room.Layout(actual,feet,after);
                    var shift=room.Position(b,actual);
                    if(room.Blocked!=closed||(shift.Length>1e-8)!=closed||b.Target!=target||
                        b.Action!=Act.Ucuyor||b.Seed!=seed||b.Mind.Intention!=decision)
                        throw new Exception("Gövde düzeltmesi aralığın fiziksel ölçüsüne uymadı");
                    if(closed){blocked++;break;}
                    cases++;
                    fit=room.WingTest(b,feet,130,feet);
                }
            }
            Check(cases==16&&blocked==4,"16 dar geçişte ara kanat açıklığı gövdeyi kaydırmıyor, dört kapalı geçitte katı temas korunuyor");
        }
        static void WingProjectionChecks(){
            var view=new Viewport3D{Camera=new OrthographicCamera(new Point3D(.3,1,6),new Vector3D(-.3,-.4,-5),new Vector3D(0,1,0),5)};
            var visual=new ModelVisual3D();view.Children.Add(visual);ArrangeView(view,515,275);
            var camera=visual.TransformToAncestor(view);int checkedPoses=0,steps=0;
            var sweep=new BodyProjection.WingSweep();
            foreach(int side in new[]{-1,1}){
                int first=side<0?BodyProjection.LeftWing:BodyProjection.RightWing;
                var wing=new FeatherWing(side);var reference=new FeatherWing(side);
                var mesh=(MeshGeometry3D)wing.Model.Geometry;var full=(MeshGeometry3D)reference.Model.Geometry;
                var feathers=new FeatherSense();int primary=(side<0?0:FeatherSense.Primaries)+6;
                foreach(double length in new[]{1.0,0,.37})foreach(double spread in new[]{.43,1}){
                    var m=new BirdMotion{Yaw=side*(15+18*length),Pitch=17,Lean=side*4,ShoulderSweep=.84*spread,
                        Spread=spread,Beat=-12+59*spread,HandBeat=42*spread-20,Recovery=.3,Fan=.76*spread,Twist=12};
                    var body=FeedingPose.BodyTransform(m);
                    feathers.Length[primary]=length;wing.Update(m,feathers);
                    var shed=wing.Released;
                    if((shed!=null)!=(length==0&&spread==.43))throw new Exception("Dökülen telek ölçüm başlangıcında kayboldu");
                    double limit=spread*(length==1?1:.63);
                    var unchanged=mesh.Positions;
                    sweep.Measure(camera,wing,body,limit);
                    var sample=new BodyProjection(camera);
                    for(int i=1;i<BodyProjection.WingSweep.Steps;i++){
                        sweep.Bands(sample.Parts,first,i);
                        var direct=new BodyProjection(camera);
                        direct.Wing(wing,body,first,limit*i/BodyProjection.WingSweep.Steps);
                        for(int j=first;j<first+3;j++){
                            var a=sample.Parts[j];var z=direct.Parts[j];
                            if(!((a.TopLeft-z.TopLeft).Length<1e-8&&(a.BottomRight-z.BottomRight).Length<1e-8))
                                throw new Exception("Dar aralıkta kanat sınırı tam izdüşümle ayrıştı");
                        }
                        steps++;
                    }
                    if(mesh.Positions!=unchanged||wing.Released!=shed)throw new Exception("Tarama çizilen kanadı değiştirdi");
                    foreach(double extension in new[]{1,.34,0,.78,.05,1}){
                        var before=mesh.Positions;var probe=new BodyProjection(camera);
                        probe.Wing(wing,body,first,spread*extension);
                        if(mesh.Positions!=before||wing.Released!=shed)throw new Exception("Ara ölçüm çizilen kanadı değiştirdi");
                        reference.Update(m,feathers,extension);
                        var expected=new BodyProjection(camera);
                        expected.Add(full,body,first,reference.ContactBands);
                        wing.FitOpening(spread*extension);
                        if(!probe.Parts.SequenceEqual(expected.Parts)||!mesh.Positions.SequenceEqual(full.Positions)||
                            wing.Released!=shed||feathers.Length[primary]!=length)
                            throw new Exception("Kanat izdüşümü, dökülme veya son duruş tam hesapla ayrıştı");
                        checkedPoses++;
                    }
                }
            }
            Check(checkedPoses==72,"72 açıklıkta ara ölçüm görünen kanadı değiştirmiyor, son köşeler ve temas bölgeleri tam hesapla aynı");
            Check(steps==3060,"3.060 ara açıklıkta katlanan üç telek bölgesinin sınırları tam köşe izdüşümüyle aynı");
        }
        static void WingRecoveryClock(){
            var view=new Viewport3D{Camera=new OrthographicCamera(new Point3D(0,1,6),new Vector3D(0,0,-1),new Vector3D(0,1,0),5)};
            var visual=new ModelVisual3D();view.Children.Add(visual);ArrangeView(view,400,240);
            var camera=visual.TransformToAncestor(view);
            var m=new BirdMotion{Spread=1,Fan=.7,HandBeat=5};
            var eye=new Vector3D(0,0,1);int checks=0;
            foreach(int side in new[]{BodyProjection.LeftWing,BodyProjection.RightWing})foreach(int hz in new[]{10,20,60,120}){
                var b=Fresh();b.Action=Act.Ucuyor;
                var clean=new Plumage();var interrupted=new Plumage();
                Func<Plumage,double,bool,Rect> draw=(mesh,stamp,wall)=>{
                    b.Time=stamp;mesh.Pose(b,m,eye);
                    var tip=Rect.Empty;
                    mesh.FitWings(b,m,camera,(parts,part)=>{
                        if(part!=side)return true;
                        tip=parts[part+2];
                        return !wall||(side==BodyProjection.LeftWing?tip.Left>=148:tip.Right<=252);
                    });
                    return tip;
                };
                draw(clean,100,true);draw(interrupted,100,true);
                var held=draw(clean,100,false);
                if(held.IsEmpty||clean.FreeWings==3||draw(interrupted,100,false)!=held)
                    throw new Exception("Yapay duvar ilgili kanadın açıklığını sınırlamadı");
                foreach(double old in new[]{99.99,99,double.NaN,double.NegativeInfinity,double.PositiveInfinity}){
                    if(draw(interrupted,old,false)!=held||draw(interrupted,100,false)!=held)
                        throw new Exception("Yeni fizik süresi geçmeden kanat açıldı · "+old);
                    checks++;
                }
                for(int i=1;i<=hz/2;i++){
                    double t=100+i/(double)hz;
                    var expected=draw(clean,t,false);
                    if(draw(interrupted,t-.8/hz-1.0/hz,false)!=held||
                        draw(interrupted,t,false)!=expected||clean.FreeWings!=interrupted.FreeWings)
                        throw new Exception("Geç gelen kare kanat toparlanmasına süre ekledi · "+hz+" / "+i);
                    held=expected;checks++;
                }
                if(clean.FreeWings!=3)throw new Exception("Açık alanda kanat yeniden uzanamadı");
                draw(clean,101,true);draw(interrupted,101,true);
                for(int step=1;step<=4;step++){
                    var regular=draw(clean,101+step*.1,false);
                    var slow=draw(interrupted,101+step*7,false);
                    if(!Near(regular.Left,slow.Left)||!Near(regular.Right,slow.Right)||clean.FreeWings!=interrupted.FreeWings||
                        step==1&&interrupted.FreeWings==3)throw new Exception("Uzun arada kanat sıçradı veya kilitlendi");
                    checks++;
                }
                if(interrupted.FreeWings!=3)throw new Exception("Seyrek gelen çizimler kanadı kapalı tuttu");
            }
            Check(checks==282,"İki kanadın üç boyutlu uçları 282 karşılaştırmada eski kareyle sıçramadı, seyrek yeni karelerle açılabildi");
        }
        static void WingClearance(){
            WingRecoveryClock();
            var b=Fresh();var m=new BirdMotion();var wings=new[]{new FeatherWing(-1),new FeatherWing(1)};
            int perch=0,bowl=0,frames=0;double worst=0;
            var sites=(Place[])Enum.GetValues(typeof(Place));
            foreach(var start in sites)foreach(var end in sites){
                if(start==end)continue;
                bool left=Life.X(end)<Life.X(start);b.Station=start;b.Target=end;
                b.Action=Act.Ucuyor;b.Duration=TravelLearning.Duration(Act.Ucuyor,Math.Abs(Life.X(start)-Life.X(end)));
                for(int frame=0;frame<=b.Duration*60;frame++){
                    frames++;PoseAt(b,frame/(b.Duration*60.0));m.Sample(b,b.Time+b.Fraction,left);var transform=FeedingPose.BodyTransform(m);
                    foreach(var wing in wings){
                        wing.Update(m);var mesh=(MeshGeometry3D)wing.Model.Geometry;
                        foreach(var p in mesh.Positions){
                            var v=transform.Transform(p);
                            if(Math.Abs(v.X)>PerchSurface.HalfLength||v.Y>.17||v.Y<-.18)continue;
                            if(Math.Abs(v.Z)<.18){
                                double gap=PerchSurface.RadialError(v);worst=Math.Min(worst,gap);if(gap<-.002)perch++;
                            }
                            double x=v.X-(v.X<0?PerchFurniture.FoodX:PerchFurniture.WaterX),z=v.Z-PerchFurniture.DishZ;
                            if(v.Y>=PerchFurniture.Bottom&&v.Y<=PerchFurniture.Bottom+.221*PerchFurniture.Depth
                                &&x*x+z*z<PerchFurniture.RimRadius*PerchFurniture.RimRadius)bowl++;
                        }
                    }
                }
            }
            Console.WriteLine("    20 yol, {0} kare · dal ve kaplarda kanat köşesi {1} / {2}, en derin dal teması {3:F4}",frames,perch,bowl,worst);
            Check(perch==0&&bowl==0,"Yirmi yönde kalkış ve konmada kanat yüzeyindeki örnekler dal ve kap hacminin dışında");
        }
    }
}
