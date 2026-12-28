using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static Point TouchPoint(AviaryScene scene,int part,ContactSite site){
            var box=scene.ContactParts()[part];
            for(double y=box.Top+1;y<box.Bottom;y+=3)
                for(double x=box.Left+1;x<box.Right;x+=3){
                    var point=new Point(x,y);
                    if(scene.ContactAt(point,false)==site)return point;
                }
            throw new Exception("Görünür temas yüzeyi bulunamadı · "+site);
        }
        static void VisibleEyeContact(){
            var bird=Fresh();var model=new Plumage();var motion=new BirdMotion();
            var view=new Viewport3D{Width=120,Height=120};
            view.Children.Add(new ModelVisual3D{Content=model.Root});
            ArrangeView(view,120,120);motion.Sample(bird,100,false);
            int poses=0;
            foreach(double turn in new[]{-84.0,45.0})foreach(double closure in new[]{0.0,.65,1.0}){
                motion.HeadTurn=turn;motion.Blink=closure;
                model.Pose(bird,motion,new Vector3D(0,0,1));var eyes=model.Eyes(new Vector3D());
                var head=((Model3DGroup)model.Root.Children[0]).Children.OfType<Model3DGroup>().Single(model.InsideHead);
                var orbits=head.Children.OfType<Model3DGroup>().ToArray();
                for(int side=0;side<2;side++){
                    var lateral=(1-2*side)*eyes.Right;
                    view.Camera=new OrthographicCamera(eyes.Origin+3*lateral,-lateral,eyes.Up,.16);
                    var eye=orbits[side];var globe=eye.Children[0];
                    var lids=eye.Children.OfType<Model3DGroup>().SingleOrDefault();
                    var surfaces=new System.Collections.Generic.HashSet<Model3D>();
                    for(int y=30;y<=90;y+=6)for(int x=42;x<=78;x+=6){
                        var hit=VisualTreeHelper.HitTest(view,new Point(x,y)) as RayMeshGeometry3DHitTestResult;
                        if(hit==null||hit.ModelHit!=globe&&(lids==null||!lids.Children.Contains(hit.ModelHit)))continue;
                        surfaces.Add(hit.ModelHit);
                        if(model.SurfaceAt(hit)!=ContactSite.Head)throw new Exception("Görünür göz yüzeyi baş temasında boşluk bıraktı");
                    }
                    if(!surfaces.Contains(globe)||lids!=null&&lids.Children.Any(lid=>!surfaces.Contains(lid)))
                        throw new Exception("Test ışını görünür göz yüzeylerini bulamadı · "+side+" / "+closure+" / "+surfaces.Count);
                    poses++;
                }
            }
            Check(poses==12,"İki baş dönüşü ve üç kapak açıklığında her iki gözün görünür yüzeyleri baş temasına ulaşıyor");
        }
        static void TouchBodyScale(){
            var b=Fresh();var scene=new AviaryScene();
            var mesh=GreyMesh.Data;
            double crown=mesh.Faces.Max(index=>mesh.Position[index].Y);
            int cases=0;double reference=-1;
            foreach(int width in new[]{490,735})foreach(double zoom in new[]{4.8,6.32}){
                scene.Width=width;scene.Height=width*.55;ArrangeView(scene,scene.Width,scene.Height);
                scene.SetCamera(new Point3D(0,1.27,0),zoom,0,21);
                double expected=width*crown/zoom,min=double.PositiveInfinity,max=0;
                foreach(var action in new[]{Act.Bakiniyor,Act.Yiyor,Act.Ucuyor,Act.Taranıyor}){
                    b.Action=action;b.Duration=4;b.Station=Place.Yemlik;b.Target=action==Act.Ucuyor?Place.Suluk:Place.Yemlik;
                    foreach(double age in new[]{.25,1.25,2.25,3.25}){
                        b.Time=100+(int)age;b.Elapsed=(int)age;b.Fraction=age-b.Elapsed;scene.Pose(b);
                        double bounds=scene.BirdBounds().Height;min=Math.Min(min,bounds);max=Math.Max(max,bounds);
                        if(!Near(scene.TouchSpan,expected))throw new Exception("Dokunma ölçeği gövde duruşuna göre değişti");
                        var sense=new TouchSense();
                        for(int i=0;i<=12;i++)sense.Sample(new Point(expected*i*.017,-100),
                            scene.TouchSpan,0,ContactSite.Body,i/30.0);
                        double load=sense.Pressure(.4);
                        if(reference<0)reference=load;
                        if(load<=0||!Near(reference,load))throw new Exception("Aynı gövde mesafesindeki okşamanın basıncı değişti");
                        cases++;
                    }
                }
                if(max<min*1.35)throw new Exception("Test duruşlarında çizilen siluet yeterince değişmedi");
            }
            Check(cases==64,"64 duruş ve görünümde baş eğilmesi ve kanat açılması dokunma ölçeğini değiştirmiyor, yakınlaştırma görüntüyle birlikte ölçekleniyor");
        }
        // Positions of the projected surface and the pointer can both
        // change. The known intersection time is independent of sampling.
        static void ProjectedTouchChecks(){
            ObliqueTouchChecks();
            var random=new Random(71003);int paths=0;
            for(int k=0;k<336;k++){
                var site=(ContactSite)(1+k%7);
                double portion=.01+.98*random.NextDouble();
                int sign=(k/7)%2==0?1:-1;bool vertical=(k/14)%2==0;
                double travel=2+70*random.NextDouble(),scale=80+120*random.NextDouble();
                double motion=travel*(random.NextDouble()-.5);
                double edge=(1-portion)*(travel-motion);
                Func<double,double,Point> local=(x,y)=>vertical?new Point(y,sign*x):new Point(sign*x,y);
                var touch=new TouchSense();
                var parts=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                var start=local(0,0);var end=local(travel,0);
                parts[(int)site]=new Rect(local(edge,-5),local(edge+140,5));
                touch.Sample(start,scale,edge/scale,ContactSite.None,2,null,parts,start);
                parts[(int)site]=new Rect(local(edge+motion,-5),local(edge+motion+140,5));
                touch.Sample(end,scale,0,site,2.1,null,parts,end);
                double pressure=touch.Pressure(site,2.1);
                touch.Sample(start,scale,0,ContactSite.None,2.1,null,parts,start);
                if(!Near(touch.ContactSpan,portion)||!Near(touch.Travel,portion*travel/scale)||
                    (touch.Step-portion*(end-start)/scale).Length>1e-10||!touch.Entered||
                    pressure<=0||touch.Pressure(site,2.1)!=pressure)
                    throw new Exception("İlk temasın konumu veya süresi değişti");
                touch.Sample(end,scale,0,site,2.9,null,parts,end);
                if(touch.Travel!=0||touch.Pressure(2.9)!=0)throw new Exception("Kesinti üzerinden temas");
                paths++;
            }
            Check(paths==336,"336 hareketli izdüşümde yalnız yüzeye girişten sonraki imleç yolu ölçülüyor");
            var sweep=new ContactSweep();
            var zones=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
            zones[(int)ContactSite.Head]=new Rect(40,0,40,20);
            foreach(double width in new[]{18.0,30,43}){
                sweep.Clear();
                zones[ContactSweep.Nape]=new Rect(10,0,width,20);
                sweep.Observe(zones,new Point(0,8),ContactSite.None);
                double reach=sweep.Observe(zones,new Point(60,8),ContactSite.Head);
                if(!Near(reach,(width<30?20.0:50)/60))throw new Exception("Ense ve baş arasındaki boşluk");
            }
            Check(true,"Ense ve başın birleşen bölümleri aynı yol, aradaki boşluk ayrı geçiş olarak ölçülüyor");
            PartialStrokeChecks();
            RegionEntryChecks();
        }

        static Rect[] Diamond(ContactSite site,Point centre,double radius){
            var areas=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
            int i=(int)site;
            areas[i]=new Rect(centre.X-radius,centre.Y-radius,2*radius,2*radius);
            areas[i+ContactSweep.Diagonal]=new Rect(centre.X+centre.Y-radius,centre.Y-centre.X-radius,2*radius,2*radius);
            return areas;
        }
        static void ObliqueTouchChecks(){
            var rng=new Random(731983);int cases=0;
            for(int k=0;k<336;k++){
                var site=(ContactSite)(1+k%7);
                double x=k%2==0?1:-1,y=(k/2)%2==0?1:-1;
                double before=30+40*rng.NextDouble(),after=30+40*rng.NextDouble();
                var a=new Point(80-160*rng.NextDouble(),80-160*rng.NextDouble());
                var b=a+new Vector(10*rng.NextDouble(),10*rng.NextDouble());
                var start=a+new Vector(.7*before*x,.7*before*y);
                var end=b+new Vector(.3*after*x,.2*after*y);
                var sense=new TouchSense();
                sense.Sample(start,100,0,ContactSite.None,.4,null,Diamond(site,a,before),start);
                sense.Sample(end,100,0,site,.5,null,Diamond(site,b,after),end);
                // Both points are inside the axial box. Only the second
                // is inside |x|+|y| <= radius, measured in the moving frame.
                double fraction=.5*after/(.4*before+.5*after);
                if(!Near(sense.ContactSpan,fraction)||!Near(sense.Travel,(end-start).Length*fraction/100))
                    throw new Exception("Eğik yüzey giriş ölçümü "+k);
                cases++;
            }
            Check(cases==336,"336 hareketli ve değişken boyutlu yüzeyde kutunun boş köşesinden geçiş temas sayılmıyor");
            foreach(var site in new[]{ContactSite.LeftWing,ContactSite.RightWing,ContactSite.Body}){
                int first=site==ContactSite.Body?ContactSweep.BodyBands:
                    site==ContactSite.LeftWing?ContactSweep.LeftBands:ContactSweep.RightBands;
                foreach(bool gap in new[]{true,false}){
                    var areas=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                    areas[(int)site]=new Rect(10,-1,12,2);
                    // Deliberately non-spatial slot order. All four can
                    // overlap in time. A gap must end the backward walk.
                    areas[first]=new Rect(40,-1,15,2);
                    areas[first+1]=new Rect(20,-1,gap?8:11,2);
                    areas[first+2]=new Rect(30,-1,12,2);
                    var sweep=new ContactSweep();
                    sweep.Observe(areas,new Point(),ContactSite.None);
                    if(!Near(sweep.Observe(areas,new Point(50,0),site),gap?.4:.8))
                        throw new Exception("Parçalı yüzeyler arasında bağlantı "+site);
                }
            }
            Check(true,"İki kanat ve gövdenin dört parçası sıra değişse de boşluk üzerinden temas taşımıyor");
            var a0=new Point3D(-.2,1,.75);var b0=new Point3D(.2,1,.75);
            var c0=new Point3D(0,1.12,.75);var bill=new Point3D(0,1,.75);
            Check(!HeadContour.Bill(a0)&&!HeadContour.Bill(b0)&&!HeadContour.Bill(c0)&&
                HeadContour.TouchSurfaces(a0,b0,c0)==3&&HeadContour.TouchSurfaces(bill,bill,bill)==2&&
                HeadContour.TouchSurfaces(c0,c0,c0)==1,
                "Köşeleri dışarıda kalan ama gagayı kesen üçgen hem baş hem gaga sınırını destekliyor");
            ObliqueRegionMemory();
            VisibleSkinChecks();
        }

        static void ObliqueRegionMemory(){
            int right=0,miss=0,wrong=0;
            for(int k=0;k<84;k++){
                var b=Fresh();var s=b.Attention;var action=b.Action;var seed=b.Seed;var intent=b.Mind.Intention;
                int sign=k%2==0?1:-1;int site=1+k%7,next=1+(k+1+k/14)%7;
                double radius=36+(k%4)*8;
                var areas=Diamond((ContactSite)site,new Point(),radius);
                areas[next]=new Rect(new Point(sign*radius,-4),new Point(1.7*sign*radius,4));
                for(int j=0;j<52;j++){
                   SetAuditoryTime(b,100+j*.05);
                   double x=j<11?.9:j<20?1.05+.06*(j-11):1.9;
                   var p=new Point(sign*x*radius,j<10?.9*radius:0);
                   var patch=j<10||j>=20?ContactSite.None:(ContactSite)(j==10?site:next);
                   for(int copy=0;copy<=k%3;copy++){
                      s.Touch.Sample(p,100,0,patch,b.ObservationTime,null,areas,p);
                      s.BodySense.Sample(b,b.ObservationTime,true);
                   }
                }
                var m=b.Mind.Senses.Contact;
                if(!m.Valid()||b.Action!=action||b.Seed!=seed||b.Mind.Intention!=intent||b.VocalMotif!=0)throw new Exception("Duyu kaydı");
                if(m.Episodes.Sum()==0)miss++;
                else if(m.Episodes.Sum()==1&&m.Episodes[next-1]==1)right++;else wrong++;
            }
            Check(right==84&&wrong==0&&miss==0,
                "84 eğik girişte baskın temas doğru bölgeye bir kez yazılıyor ve karar durumu değişmiyor");
        }

        static void VisibleSkinChecks(){
            int runs=0,shortened=0,mask=0;
            foreach(bool flight in new[]{false,true}){
                var b=Fresh();b.Time=103;b.Action=flight?Act.Ucuyor:Act.Bakiniyor;
                b.Station=Place.Tunek;b.Target=flight?Place.Suluk:Place.Tunek;
                if(flight){b.Duration=3;b.Elapsed=1;b.Fraction=.42;}
                var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);
                scene.SetCamera(new Point3D(0,1.27,0),6.32,flight?32:0,21);scene.Pose(b);
                var box=scene.BirdBounds();var areas=scene.TouchParts();var sweep=new ContactSweep();
                for(int line=1;line<10;line++){
                    var from=new Point(box.Left-20,box.Top+box.Height*line/10);
                    var last=ContactSite.None;int run=0;
                    for(int i=20;i<20+box.Width;i++){
                        var at=from+new Vector(i,0);var hit=scene.ContactAt(at,false);
                        run=hit==last?run+1:1;last=hit;
                        if(hit==ContactSite.None)continue;
                        sweep.Observe(areas,from,ContactSite.None);
                        double extent=i*sweep.Observe(areas,at,hit);
                        if(extent+1e-7<run-1||extent>i)throw new Exception("Görünür yüzey kesildi "+hit);
                        if(extent<i-1)shortened++;
                        mask|=1<<(int)hit;runs++;
                    }
                }
            }
            Check(runs>250&&shortened>250&&(mask&(1<<(int)ContactSite.Head))!=0&&
                (mask&(1<<(int)ContactSite.LeftWing))!=0&&(mask&(1<<(int)ContactSite.RightWing))!=0,
                "İki duruşta ışınlarla ölçülen kesintisiz yüzey, dokunma sınırının içinde kalıyor");
        }

        static void PartialStrokeChecks(){
            int cases=0;
            foreach(int sign in new[]{-1,1})foreach(int size in new[]{64,112,208})
            foreach(double velocity in new[]{.12,.41,1.30,1.90,2.7})foreach(double portion in new[]{.1,.36,.78}){
                var b=Fresh();var s=b.Attention;
                var parts=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                parts[(int)ContactSite.Head]=new Rect(new Point(0,-10),new Point(40*sign,10));
                for(int k=0;k<51;k++){
                    SetAuditoryTime(b,100+k*.05);
                    var p=new Point(size*.05*velocity*sign*(k<10?portion-1:portion),0);
                    var site=k==10?ContactSite.Head:ContactSite.None;
                    s.Touch.Sample(p,size,AviaryScene.GapToParts(parts,p)/size,site,b.ObservationTime,null,parts,p);
                    s.ObserveSenses(b,true,false);
                }
                if(Math.Abs(CursorFraction(b)-Life.Unit(velocity/CursorPass.FullSpeed))>1e-8)
                    throw new Exception("Kısmi aralık hız ölçüsünü değiştirdi");
                cases++;
            }
            Check(cases==90,"90 kısmi geçişte temas süresi ve mesafesi birlikte kısalırken öğrenilen hız korunuyor");
        }

        static void RegionEntryChecks(){
            int cases=0;
            foreach(int gap in new[]{25,80,240})foreach(bool uncertain in new[]{true,false})
            foreach(int sign in new[]{-1,1}){
                var b=Fresh();var s=b.Attention;var action=b.Action;var seed=b.Seed;
                var parts=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                int edge=uncertain?30:10;
                parts[(int)ContactSite.Head]=new Rect(new Point(0,-10),new Point(sign*edge,10));
                parts[(int)ContactSite.Body]=new Rect(new Point(sign*edge,-10),new Point(sign*(edge+26),10));
                for(int k=0;k<52;k++){
                    SetAuditoryTime(b,300+k*.05);
                    double x=k<10?-gap:k==10?(uncertain?25:1):k<=19?edge+1+(k-11)*(uncertain?1:3):70;
                    var p=new Point(sign*x,0);
                    var site=k==10?ContactSite.Head:k>10&&k<=19?ContactSite.Body:ContactSite.None;
                    s.Touch.Sample(p,100,AviaryScene.GapToParts(parts,p)/100,site,b.ObservationTime,null,parts,p);
                    s.ObserveSenses(b,true,false);
                }
                var m=b.Mind.Senses.Contact;
                if(!m.Valid()||m.Episodes.Sum()!=(uncertain?0:1)||m.Episodes[0]!=m.Episodes.Sum()||
                    seed!=b.Seed||action!=b.Action||b.VocalMotif!=0)throw new Exception("Yüzey kanıtı karıştı");
                cases++;
            }
            Check(cases==12,"Uzaktan gelip başa değen 12 geçişte doğrulanmış gövde teması korunuyor, bölge belirsizse sonuç bağlanmıyor");
            double previous=0;
            foreach(int gap in new[]{20,40,120,240}){
                var touch=new TouchSense();
                var parts=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                parts[(int)ContactSite.Head]=new Rect(0,-10,40,20);
                var p=new Point(-gap,0);
                touch.Sample(p,100,gap/100.0,ContactSite.None,1,null,parts,p);
                p.X=1;touch.Sample(p,100,0,ContactSite.Head,1.05,null,parts,p);
                p.X=14;touch.Sample(p,100,0,ContactSite.Head,1.10,null,parts,p);
                double pressure=touch.Pressure(1.10);
                if(pressure<=0||previous>0&&!Near(previous,pressure))throw new Exception("Havadaki harekete alışma");
                previous=pressure;
            }
            Check(true,"Havada kat edilen mesafe bir sonraki tüy basıncını azaltmıyor");
        }

        static void ProjectedSurface(AviaryScene scene,Point hit,ContactSite site){
            var bounds=scene.BirdBounds();
            var parts=scene.TouchParts();var before=new Point(hit.X,bounds.Top-120);
            var touch=new TouchSense();
            touch.Sample(before,scene.TouchSpan,1,ContactSite.None,1,null,parts,before);
            touch.Sample(hit,scene.TouchSpan,0,site,1.1,null,parts,hit);
            if(!(touch.ContactSpan>0&&touch.ContactSpan<1&&touch.Pressure(1.1)>0&&
                touch.Travel*scene.TouchSpan<=bounds.Height+1))
                throw new Exception("İzdüşümle kesilmeyen gerçek yüzey teması · "+site);
        }
        static void TouchAndRecognition(){
            ProjectedTouchChecks();
            TouchBodyScale();
            VisibleEyeContact();
            var b=Fresh();b.Time=100;b.Action=Act.Bakiniyor;b.Station=b.Target=Place.Tunek;
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
            var beak=TouchPoint(scene,BodyProjection.Head,ContactSite.Beak);
            var crown=TouchPoint(scene,BodyProjection.Head,ContactSite.Head);
            var body=TouchPoint(scene,0,ContactSite.Body);
            var wing=TouchPoint(scene,BodyProjection.LeftWing,ContactSite.LeftWing);
            Check(beak!=crown&&body!=wing,"Tünekte gaga, baş, gövde ve katlı kanadın görünür yüzeyleri ayrılıyor");
            Check(scene.ContactAt(scene.BirdBounds().TopLeft,false)==ContactSite.None&&
                scene.ContactAt(scene.Support(Place.Yemlik),false)==ContactSite.None&&
                scene.ContactAt(new Point(-1,125),false)==ContactSite.None,"Şeffaf köşe, uzak dal ve pencere dışı temas üretmiyor");
            ProjectedSurface(scene,beak,ContactSite.Beak);
            ProjectedSurface(scene,crown,ContactSite.Head);
            ProjectedSurface(scene,body,ContactSite.Body);
            ProjectedSurface(scene,wing,ContactSite.LeftWing);
            var mobile=scene.MobileView();var shift=new Vector(-59,11);
            scene.ComposeMobile(shift,new Rect(0,0,490,268));ArrangeView(mobile,490,268);
            Check(scene.ContactAt(beak+shift,false)==ContactSite.Beak&&scene.ContactAt(crown+shift,false)==ContactSite.Head&&
                scene.ContactAt(beak+shift,true)==ContactSite.None,"Ana sahnedeki gaga ve baş yalnız tek yüzeyden dokunma alıyor");
            shift=new Vector(-490,0);
            scene.ComposeMobile(shift,new Rect(-490,0,490,268));ArrangeView(mobile,490,268);
            Check(scene.ContactAt(beak,true)==ContactSite.Beak&&scene.ContactAt(crown,true)==ContactSite.Head,
                "Uzakta aynı gaga ve baş hareketli yüzeyden dokunma alıyor");
            scene.ComposeLocal(new Vector());b.Action=Act.Ucuyor;b.Target=Place.Suluk;b.Duration=3;b.Elapsed=1;scene.Pose(b);
            var left=TouchPoint(scene,BodyProjection.LeftWing+2,ContactSite.LeftWing);
            var right=TouchPoint(scene,BodyProjection.RightWing+2,ContactSite.RightWing);
            Check(left!=right&&scene.ContactAt(scene.BirdBounds().TopLeft,false)==ContactSite.None,
                "Uçuşta iki kanadın uç telekleri ile aradaki boş alan ayırt ediliyor");
            ProjectedSurface(scene,left,ContactSite.LeftWing);
            ProjectedSurface(scene,right,ContactSite.RightWing);
            Check(true,"Gaga, baş, gövde, katlı kanat ve iki açık kanatta imleç yalnız izdüşüm içinde mesafe bırakıyor");
            b=Fresh();b.Time=100;b.Action=Act.Bakiniyor;
            var touch=b.Attention.Touch;var before=b.Action;var seed=b.Seed;var intent=b.Mind.Intention;
            var needs=new double[8];b.Mind.Signals.Synapses[6*8+5]=.5;
            b.Mind.SampleBody(b,needs);
            touch.Sample(new Point(-240,5),100,1,ContactSite.None,103.8);
            touch.Sample(new Point(-164,5),100,.24,ContactSite.None,103.9);
            Check(touch.Salience(103.9)>0&&touch.Pressure(103.9)==0,"Yaklaşma fark ediliyor ve yüzeye gelmeden basınç oluşmuyor");
            touch.Sample(new Point(-140,5),100,0,ContactSite.Beak,104);
            double first=touch.Pressure(104);b.Time=104;b.Mind.SampleBody(b,needs);
            Check(first>.7&&b.Attention.Alert(104)==0&&b.Attention.Salience(104)==first&&b.Mind.Signals.ExpectedChange(6)>0&&
                needs.All(x=>x==0)&&b.Action==before&&b.Seed==seed&&b.Mind.Intention==intent&&b.Mind.Experience.All(x=>x==0),
                "Temas beden devresine giriyor, ses, eylem, niyet veya yapay başarı oluşturmuyor");
            touch.Sample(new Point(-12,5),100,0,ContactSite.Head,104);
            Check(touch.Site==ContactSite.Beak&&touch.Pressure(104)==first,"Aynı zaman damgası ikinci temas oluşturmuyor");
            for(int i=1;i<=60;i++)touch.Sample(new Point(-140,5),100,0,ContactSite.Head,104+i*.1);
            Check(touch.Pressure(110)<.01,"Sabit imleç ve altından geçen baş sürekli dokunuş oluşturmuyor");
            touch.Sample(new Point(-110,5),100,0,ContactSite.Head,111);
            Check(touch.Pressure(111)==0,"Görüntü aralığı uzadığında geçmiş imleç yolundan temas üretilmiyor");
            touch.Sample(new Point(-100,5),100,0,ContactSite.Head,111.05);
            double head=touch.Pressure(111.05);b.Attention.Clear();
            Check(head>0&&touch.Site==ContactSite.None&&touch.Salience(111.05)==0,"Duyular temizlenince imleç konumu ve temas izi de siliniyor");
            Func<int,double,ContactSite,double> stroke=(hz,scale,site)=>{
                var sense=new TouchSense();
                for(int i=0;i<=hz;i++){
                    double t=i/(double)hz;
                    sense.Sample(new Point(scale*(100+100*t),0),scale*100,0,site,t);
                }
                return sense.Pressure(1);
            };
            double slow=stroke(20,1,ContactSite.Body),fast=stroke(80,2,ContactSite.Body);
            Check(Math.Abs(slow-fast)<.012&&slow<stroke(20,1,ContactSite.Beak),"Aynı okşama farklı ölçek ve örnek hızlarında yakın şiddet veriyor, gaga duyarlılığı ayrı");
            RecognitionContinuity();
        }
        static void RecognitionContinuity(){
            var bird=Fresh();bird.Time=500;var memory=new PeopleMemory();
            Func<double,double,float[]> view=(x,angle)=>{
                float[] v=new float[128];double y=Math.Sqrt(1-x*x);
                v[0]=(float)x;v[1]=(float)(y*Math.Cos(angle));v[2]=(float)(y*Math.Sin(angle));return v;
            };
            var owner=new Person{Owner=true,Vector=view(1,0)};bird.People.Add(owner);
            var strong=view(.62,.32);var soft=view(.56,-.32);
            memory.Frame(bird,strong,0);memory.Frame(bird,soft,.8);
            Check(memory.Current==null,"İki ölçüm tek başına yüz kimliğini doğrulamıyor");
            memory.Frame(bird,strong,.8);
            Check(memory.Current==owner&&owner.Visits==1&&owner.Vector[0]==1,"Tek yüzün tutarlı ara görüntüsü eşleşmeyi koruyor, kayıtlı profil değişmiyor");
            memory.NoFace();for(int i=0;i<12;i++)memory.Frame(bird,view(.56,i%2==1?.32:-.32),.8);
            Check(memory.Current==null,"Tek başına eşik altı görüntüler tekrarla kimlik kazanmıyor");
            memory.NoFace();memory.Frame(bird,strong,.8);memory.Frame(bird,strong,.8);memory.Frame(bird,strong,2);
            Check(memory.Current==null,"Kare kesintisinin iki yanındaki kanıtlar birleştirilmiyor");
            memory.Frame(bird,strong,.8);memory.Frame(bird,view(.62,Math.PI),.8);
            Check(memory.Current==null,"Görünüm aniden değiştiğinde eski kişinin kanıtı taşınmıyor");
            memory.Frame(bird,strong,.8);memory.Frame(bird,strong,.8);
            var other=new Person{Vector=new float[128]};other.Vector[3]=1;bird.People.Add(other);
            var tie=new float[128];tie[0]=tie[3]=.707107f;memory.Frame(bird,tie,.8);memory.Frame(bird,strong,.8);
            Check(memory.Current==null&&bird.People.Count==2,"İki kişiye de benzeyen yüz birikmiş kimlik kanıtını kesiyor");
        }
    }
}
