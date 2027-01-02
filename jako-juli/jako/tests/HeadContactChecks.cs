using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Web.Script.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static NeighbourHabitat ContactSurface(string dir,Rect target,string session="contact",Rect[] regions=null){
            var now=DateTime.UtcNow;
            var path=Path.Combine(dir,"head-pressure.json");
            Func<Rect,object> box=r=>new{x=r.X,y=r.Y,width=r.Width,height=r.Height};
            File.WriteAllText(path,new JavaScriptSerializer().Serialize(new{version=1,id="peer",session=session,
                utcMs=NeighbourHabitat.Milliseconds(now),scaleFactor=1.5,body=box(target),bodyParts=(regions??new[]{target}).Select(box).ToArray(),
                perch=new{x0=target.Left,y0=target.Bottom,x1=target.Left+200,y1=target.Bottom}}));
            return NeighbourHabitat.Read(path,"self",now);
        }
        static HeadContour TestProfile(NeighbourHabitat peer){
            var shape=new HeadContour(peer,new Point(),1);
            foreach(var p in new[]{new Point(-20,0),new Point(0,-20),new Point(20,0),new Point(0,20)})shape.Add(p,1);
            foreach(var p in new[]{new Point(14,-3),new Point(28,-3),new Point(28,3),new Point(14,3)})shape.Add(p,2);
            return shape;
        }
        static void HeadContactChecks(string dir){
            var right=ContactSurface(dir,new Rect(26,-12,15,24));
            var empty=ContactSurface(dir,new Rect(42,-12,15,24));
            var left=ContactSurface(dir,new Rect(-42,-12,24,24));
            var corner=ContactSurface(dir,new Rect(17,-19,7,5));
            var tip=ContactSurface(dir,new Rect(28,-12,15,24));
            NeckDoseChecks(tip);
            SimultaneousHeadFits(empty,left,right);
            ProjectedNeckRelease(dir);
            NeckSurfaceChecks(dir);
            Check(right!=null&&right.Measured&&empty.Measured,"Gaga deneyi gerçek ortak alan okuyucusundan geçiyor");
            var neck=new NeckContact();var shape=TestProfile(right);
            Check(neck.Fit(TestProfile(corner),new Vector(),0)==new Vector()&&
                neck.Fit(TestProfile(tip),new Vector(),.1)==new Vector()&&!neck.Loaded,
                "Baş kutusunun boş köşesi ve tam değen gaga sıfır yükte kalıyor");
            var give=neck.Fit(shape,new Vector(),.2);
            Check(give==new Vector(-2,0)&&!shape.Intersects(right.Body,new Vector())&&
                shape.Intersects(right.Body,new Vector(.1,0)),"Hafif basınç yalnız yüzey normalinde çözülüyor");
            var slide=neck.Fit(TestProfile(right),new Vector(0,4),.21);
            Check((slide-give).Length<1e-9&&neck.Fit(TestProfile(right),new Vector(0,4),.21)==slide,
                "Teğet kayma serbest, aynı karenin tekrarı başı uzaklaştırmıyor");
            neck.Clear();
            Check(neck.Fit(TestProfile(left),new Vector(),1)==new Vector(2,0),
                "Karşı yöndeki yükün işareti ters, baskı miktarı aynı");
            var released=new double[3];int slot=0;
            foreach(int hz in new[]{30,60,120}){
                neck.Clear();neck.Fit(TestProfile(right),new Vector(),0);double previous=-2;
                for(int i=1;i<=hz/5;i++){
                    var value=neck.Fit(TestProfile(empty),new Vector(),(double)i/hz);
                    if(value.Y!=0||value.X<previous||value.X>0)throw new Exception("Boyun yükü geri sıçradı");
                    previous=value.X;
                }
                released[slot++]=previous;
            }
            Check(released.All(v=>Math.Abs(v+2*Math.Exp(-4))<1e-9),
                "Yük kalkınca 30, 60 ve 120 Hz aynı sürede sıçramasız gevşiyor");
            neck.Fit(TestProfile(right),new Vector(),1);
            Check(neck.Fit(TestProfile(ContactSurface(dir,empty.Body,"new")),new Vector(),1.01)==new Vector(),
                "Yeni oturuma önceki kuşun teması taşınmıyor");
            neck.Fit(TestProfile(right),new Vector(),2);
            Check(neck.Fit(TestProfile(empty),new Vector(),1.8)==new Vector()&&
                neck.Fit(TestProfile(new NeighbourHabitat{Body=right.Body}),new Vector(),2.1)==new Vector(),
                "Geri giden saat ve ayrıntısız gövde yayını yük üretmiyor");

            var b=Fresh();b.Time=100;b.Action=Act.Bakiniyor;b.Station=b.Target=Place.Tunek;
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
            var feet=scene.GroundBelowFeet();var original=(Rect[])scene.ContactParts().Clone();
            var head=original[BodyProjection.Head];var seed=b.Seed;var intention=b.Mind.Intention;
            var top=new Rect(head.Right-4,head.Top,4,4);
            b.Room.SetRail(scene.BranchProfile(),null);b.Room.Peer=ContactSurface(dir,top);
            var rim=scene.FitHead(b,new Point(),1,feet);
            b.Room.Layout(scene.BirdBounds(),feet,scene.ContactParts());
            Check(rim!=null&&rim.Yield==new Vector()&&!rim.Intersects(rim.Peer.OccupiedBody.Single(),new Vector())&&
                b.Room.Position(b,scene.BirdBounds(),rim)==new Vector(),
                "Çizili başın gaga üstündeki boş köşesi ayağı yerinden oynatmıyor");
            var deep=new Rect(head.Right-9,head.Top-2,50,head.Height+4);
            b.Room.Peer=ContactSurface(dir,deep,"deep");scene.Pose(b);
            var hard=scene.FitHead(b,new Point(),1,feet);
            var other=new RoomTravel{Peer=b.Room.Peer};other.SetRail(scene.BranchProfile(),null);
            other.Layout(scene.BirdBounds(),feet,scene.ContactParts());
            var fallback=other.Position(b,scene.BirdBounds(),hard);
            Check(hard!=null&&hard.Yield.Length<=.12*hard.Crown.Bounds.Height+1e-7&&fallback.X<0&&
                !hard.Intersects(hard.Peer.OccupiedBody.Single(),new Vector(Math.Round(fallback.X),Math.Round(fallback.Y))),
                "Büyük yükte boyun sınırsız uzamıyor, kalan çakışmayı katı gövde hesabı çözüyor");
            foreach(double scale in new[]{1.0,1.5,2.0}){
                var origin=new Point(-1420,718);
                Func<Point,Point> pixel=p=>origin+scale*(Vector)p;
                var rail=scene.BranchProfile().Select(pixel).ToArray();b.Room.SetRail(rail,null);
                var start=pixel(feet);var at=pixel(head.TopRight);
                var target=new Rect(at.X-2*scale,at.Y-2*scale,55*scale,(head.Height+4)*scale);
                var peer=b.Room.Peer=ContactSurface(dir,target,"scale"+scale);
                scene.Pose(b);
                var coarse=new RoomTravel{Peer=peer};coarse.SetRail(rail,null);
                var broad=original.Select(p=>p.IsEmpty?Rect.Empty:new Rect(pixel(p.TopLeft),pixel(p.BottomRight))).ToArray();
                var raw=scene.BirdBounds();
                var rawBody=new Rect(pixel(raw.TopLeft),pixel(raw.BottomRight));
                coarse.Layout(rawBody,start,broad);
                var coarseShift=coarse.Position(b,rawBody);
                var fit=scene.FitHead(b,origin,scale,start);
                var posed=scene.ContactParts();var moved=posed[BodyProjection.Head];
                Check(fit!=null&&Math.Abs(fit.Yield.X+2*scale)<1e-6&&Math.Abs(fit.Yield.Y)<1e-6&&
                    Math.Abs(moved.Right-head.Right+2)<1e-6&&Near(moved.Top,head.Top)&&
                    posed[BodyProjection.Feet]==original[BodyProjection.Feet]&&posed[BodyProjection.Tail]==original[BodyProjection.Tail],
                    "Çizilmiş gaga yüzeye değiyor, kavrama ve kuyruk sabit · ölçek "+scale);
                var pieces=posed.Select(p=>p.IsEmpty?Rect.Empty:new Rect(pixel(p.TopLeft),pixel(p.BottomRight))).ToArray();
                var home=new Rect(pixel(scene.BirdBounds().TopLeft),pixel(scene.BirdBounds().BottomRight));
                b.Room.Layout(home,start,pieces);
                Check(coarseShift.X<=-2*scale+1e-6&&b.Room.Position(b,home,fit)==new Vector()&&!b.Room.Blocked&&!fit.Intersects(peer.OccupiedBody.Single(),new Vector()),
                    "Dal üzerindeki hafif gaga teması gövdeyi kaydırmıyor · ölçek "+scale);
            }
            b.Room.Peer=null;scene.Pose(b);
            Check(scene.FitHead(b,new Point(),1,feet)==null&&scene.ContactParts()[BodyProjection.Head]==head,
                "Komşu verisi çekilince çizim özgün poza dönüyor");
            Check(b.Seed==seed&&b.Mind.Intention==intention&&b.Action==Act.Bakiniyor&&b.Target==Place.Tunek&&!b.Moving,
                "Temas hesabı niyet, eylem, hedef veya rastgele seçim üretmiyor");
        }
        static Vector NeckSample(AviaryScene scene,Bird bird,string dir,double dpi,double width,double zoom,bool loaded){
            scene.Width=width;scene.Height=width*268/490;
            ArrangeView(scene,scene.Width,scene.Height);
            scene.SetCamera(new System.Windows.Media.Media3D.Point3D(0,1.27,0),zoom,0,21);
            scene.Pose(bird);
            var origin=new Point(-720,425);
            Func<Point,Point> pixel=p=>origin+dpi*(Vector)p;
            bird.Room.SetRail(scene.BranchProfile().Select(pixel).ToArray(),null);
            var head=scene.ContactParts()[BodyProjection.Head];
            var at=pixel(head.TopRight);
            var solid=new Rect(at.X+(loaded?-2:60)*dpi,at.Y-3*dpi,50*dpi,(head.Height+6)*dpi);
            bird.Room.Peer=ContactSurface(dir,solid);
            var fit=scene.FitHead(bird,origin,dpi,pixel(scene.GroundBelowFeet()));
            if(fit==null)throw new Exception("Boyun teması izlenemedi");
            var posed=scene.ContactParts()[BodyProjection.Head];
            if(((posed.TopRight-head.TopRight)*dpi-fit.Yield).Length>1e-6)
                throw new Exception("Çizilen baş, ölçülen esnemeyle birlikte yer değiştirmedi");
            return fit.Yield/(dpi*width/zoom);
        }
        static void ProjectedNeckRelease(string dir){
            var scene=new AviaryScene();int cases=0;
            foreach(double firstDpi in new[]{1.0,1.5})foreach(double dpi in new[]{1.0,2.0})
            foreach(double width in new[]{490.0,735.0})foreach(double zoom in new[]{6.32,4.0}){
                var bird=Fresh();bird.Time=100+cases;bird.Action=Act.Bakiniyor;bird.Station=bird.Target=Place.Tunek;
                var initial=NeckSample(scene,bird,dir,firstDpi,490,6.32,true);
                if(initial.X>=0)throw new Exception("Ölçek geçişinden önce yük oluşmadı");
                bird.Fraction=.03125;
                var release=NeckSample(scene,bird,dir,dpi,width,zoom,false);
                var redraw=NeckSample(scene,bird,dir,firstDpi,490,6.32,false);
                bird.Fraction=.0625;
                var later=NeckSample(scene,bird,dir,dpi,width,zoom,false);
                if((release-initial*Math.Exp(-20*.03125)).Length>1e-8||
                    (redraw-release).Length>1e-8||(later-initial*Math.Exp(-20*.0625)).Length>1e-8)
                    throw new Exception("Görüntü ölçeği boynun bedensel esneme miktarını değiştirdi · "+firstDpi+" / "+dpi+" / "+width+" / "+zoom);
                cases++;
            }
            Check(cases==16,"16 projeksiyon geçişinde boyun yükü çizilmiş başla birlikte beden ölçeğinde gevşiyor");
        }
        static void SimultaneousHeadFits(NeighbourHabitat free,NeighbourHabitat left,NeighbourHabitat right){
            var surfaces=new[]{free,left,right};
            int cases=0;
            foreach(double origin in new[]{10.25,3000000.25})
            foreach(var initial in surfaces)foreach(var final in surfaces)foreach(bool reverse in new[]{false,true}){
                var once=new NeckContact();var repeated=new NeckContact();
                once.Fit(TestProfile(initial),new Vector(),origin);
                repeated.Fit(TestProfile(initial),new Vector(),origin);
                double now=origin+.0625;
                var direct=once.Fit(TestProfile(final),new Vector(),now);
                for(int i=0;i<5;i++)
                    repeated.Fit(TestProfile((i%2==0)^reverse?right:left),new Vector(),now);
                var shape=TestProfile(final);
                var fitted=repeated.Fit(shape,new Vector(),now);
                var next=repeated.Fit(TestProfile(free),new Vector(),now+.03125);
                var reference=once.Fit(TestProfile(free),new Vector(),now+.03125);
                if((fitted-direct).Length>1e-10||(shape.Yield-direct).Length>1e-10||
                    (next-reference).Length>1e-10||once.Loaded!=repeated.Loaded)
                    throw new Exception("Aynı andaki ara çizimler boyunda fazladan esneme bıraktı");
                cases++;
            }
            Check(cases==36,"36 temasta aynı anda yeniden çizilen kafa, son geometriyle bir kez çözülmüş kadar esniyor ve gevşiyor");
            var contact=new NeckContact();var contour=TestProfile(right);
            contact.Fit(contour,new Vector(),10);
            if(contour.Yield.LengthSquared==0)throw new Exception("Testte gaga yük almadı");
            contact.Fit(contour,new Vector(),double.NaN);
            Check(!contact.Loaded&&contour.Yield.LengthSquared==0&&
                contact.Fit(TestProfile(free),new Vector(),10).LengthSquared==0&&
                contact.Fit(TestProfile(left),new Vector(),10)==new Vector(2,0),
                "Ölçüm saati kaybolunca izdüşümde eski gaga kayması kalmıyor, yeni temas yeniden ölçülüyor");
            Check(contact.Fit(TestProfile(left),new Vector(double.NaN,0),10.02)==new Vector()&&!contact.Loaded&&
                contact.Fit(TestProfile(right),new Vector(),10.03)==new Vector(-2,0)&&
                contact.Fit(TestProfile(free),new Vector(0,double.PositiveInfinity),10.04)==new Vector()&&!contact.Loaded,
                "Ölçülemeyen tutuş eski boyun yükünü taşımıyor, sonraki geçerli temas çözülebiliyor");
        }
    }
}
