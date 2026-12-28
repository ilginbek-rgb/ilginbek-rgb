using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Web.Script.Serialization;
using D=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static void SharedWaterChecks(string dir){
            var root=Path.Combine(dir,"water-ledger");Directory.CreateDirectory(root);
            var file=Path.Combine(root,"other.json");
            var now=DateTime.UtcNow;
            var b=Fresh();var room=b.Room;b.Time=1000;b.Station=b.Target=Place.Yemlik;
            var serial=new JavaScriptSerializer();
            Func<object,double,NeighbourHabitat> read=(receipt,volume)=>{
                var packet=new{version=1,id="owner",session="visitor",utcMs=NeighbourHabitat.Milliseconds(DateTime.UtcNow),
                    body=new{x=1534,y=818,width=183,height=184},perch=new{x0=807,y0=942,x1=1217,y1=942},
                    bowls=new[]{new{kind="food",x=772,y=933,radius=31,depth=25,amount=57.5,unit="g"},
                        new{kind="water",x=1252,y=933,radius=30,depth=25,amount=volume,unit="mL"}},tookApplied=receipt};
                File.WriteAllText(file,serial.Serialize(packet));
                return NeighbourHabitat.Read(file,b.Id,DateTime.UtcNow);
            };
            var empty=new object[0];
            Check(read(null,250).Water==null&&read("invalid",250).Water==null&&read(empty,-1).Water==null,
                "Hesap tutmayan veya ölçüsü bozuk bir kap, su kaynağı sağlamıyor");
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
            double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
            var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
            Func<Point,Point> project=p=>origin+(Vector)p*scale;
            Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
            foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
            room.SetRail(scene.BranchProfile().Select(project).ToArray(),
                new[]{new Rect(1335,962,61,32),new Rect(1777,962,61,32)},true);
            var peer=read(empty,250);
            now=DateTime.UtcNow;
            var m=new WireScene{Session=peer.Session,At=now,PerchY=942,
                Vertices=new[]{new Point3D(1223,936,0),new Point3D(1252,927.3,-29),new Point3D(1281,936,0),new Point3D(1252,944.7,29),
                    new Point3D(807,942,0),new Point3D(1217,942,0),new Point3D(1217,952,0),new Point3D(807,952,0)},
                Group=new byte[]{6,6,6,6,2,2,2,2},Indices=new int[]{0,1,2,0,2,3,4,5,6,4,6,7},
                Colours=Enumerable.Repeat(0x7094a8,8).ToArray()};
            var eye=new EyePose(new Point3D(0,0,-.05),new Point3D(0,0,.05),new Vector3D(-.45,1,0),0,0){
                Desktop=new Point(1400,842),PixelsPerUnit=100,EyeDepth=.8};
            var f=new SpatialRetina(eye,now).Observe(new RetinalField(32,18,RetinalAim.Centre,now),null,m,null,null,peer,null);
            var wet=WaterSurface.Measure(peer,m,f);
            var sample=new SpatialFrame(eye,now){CameraAt=now,MeshAt=m.At,MeshSession=peer.Session,HasMesh=true};
            int first=Array.IndexOf(f.Source,(byte)13);
            if(first<0)throw new Exception("Retinada su yüzeyi yok");
            sample.Pixels[13]=f.Pixels[13];
            sample.Source[first]=13;sample.Distance[first]=f.Distance[first];
            bool sliver=WaterSurface.Measure(peer,m,sample)==null;
            Array.Copy(f.Source,sample.Source,f.Source.Length);
            for(int i=0;i<f.Source.Length;i++)if(f.Source[i]==13)sample.Distance[i]=f.Distance[i]+2;
            Check(wet!=null&&Math.Abs(wet.Y-936)<.01&&sliver&&WaterSurface.Measure(peer,m,sample)==null,
                "Su düzeyi görüş derinliğinden geliyor, tek piksel veya yanlış uzaklık tam kap bilgisi sağlamıyor");
            Array.Copy(f.Distance,sample.Distance,f.Distance.Length);
            sample.MeshSession="old";
            bool stale=WaterSurface.Measure(peer,m,sample)==null;
            sample.MeshSession=peer.Session;
            sample.CameraAt=now.AddMinutes(-1);
            Check(stale&&WaterSurface.Measure(peer,m,sample)==null,"Önceki oturum ve bayat göz karesi suluk ölçümü üretmiyor");
            room.UpdatePeer(peer);room.MatchSurface(m,now);
            b.Feeding.HandOver();
            Func<Point> tick=()=>{
                scene.Pose(b);var body=box(scene.BirdBounds());var feet=project(scene.GroundBelowFeet());
                var parts=scene.ContactParts().Select(box).ToArray();
                scene.MeasureFlightLayout(room,body,feet,parts,scale);
                var shift=room.Position(b,body);
                scene.SenseFeathers(b);
                return feet+shift;
            };
            tick();
            int seed=b.Seed;var intent=b.Mind.Intention;
            var oldBody=peer.Body;
            var support=project(scene.Support(Place.Suluk));
            peer.Body=new Rect(support.X-50,support.Y-100,100,120);
            bool occupied=!room.LandingAvailable(Place.Suluk);
            peer.Body=oldBody;
            Check(occupied&&room.LandingAvailable(Place.Suluk)&&b.Seed==seed,
                "Suluğun önündeki dolu tutuş ile yol üzerindeki geçilebilir gövde ayrılıyor");
            if(room.WaterGrip(b,now).HasValue)throw new Exception("Yayın kendi başına yön verdi");
            room.SeeWater(f);
            if(room.WaterGrip(b,now).HasValue)throw new Exception("Dal henüz ölçülmedi");
            room.EyeSupports=f.Supports;
            var grip=room.WaterGrip(b,now);
            Check(f.Pixels[13]>0&&f.Supports.Length>0&&grip.HasValue&&grip.Value.X<1217&&b.Seed==seed&&b.Mind.Intention==intent&&
                !room.Travelling&&!room.WaterGrip(b,now.AddSeconds(4)).HasValue,
                "Yalnız görülen su ve ölçülmüş tutuş birlikte erişim sağlıyor, gözlem karar veya yolculuk üretmiyor");
            int here=0,there=0;
            b.Water=18;
            for(int i=0;i<120;i++){
                if(room.WaterChoice(b,now).HasValue)there++;else here++;
            }
            Check(here>0&&there>0&&!room.Travelling,"İki farklı suluk da motor havuzundan çıkabiliyor, gözlem tek kaynağı dayatmıyor");
            b.WaterBowl=0;b.Mind.Intention=Intent.Drink;b.Target=Place.Suluk;
            b.Duration=room.Begin(b,b.Target,Act.Iciyor);
            b.Action=Act.Ucuyor;b.Elapsed=0;
            int flight=b.Duration;
            for(int n=0;n<=flight*30;n++){
                double at=n/30.0;b.Elapsed=(int)at;b.Time=1000+b.Elapsed;b.Fraction=at-b.Elapsed;
                tick();
            }
            Life.AfterRoomFrame(b);
            Check(room.Touchdown&&b.Action==Act.Iciyor&&room.AtOtherWater&&b.DrinkingAway&&room.Sip(b,.35)==0,
                "Diğer dalda iki ayak yerleştiğinde bile gaga suya değmeden yudum kaydedilmiyor");
            double x=tick().X,drank=b.Drunk;
            var language=b.Attention.Language;
            var sipScene=language.Begin(b,"ortak kap",clock:new WordClock(b.ObservationTime,0,.25,5.75));
            for(int n=0;n<60;n++){
                var foot=tick();
                if(Math.Abs(foot.X-x)>.1||room.Blocked||room.Rim!=null&&room.Rim.Hit)
                    throw new Exception("Kapta tutuş kaydı · "+n);
                Life.Advance(b,1.0/30);
            }
            Life.Advance(b,.0001);
            Check(b.WaterBook.Pending.Count==1&&Near(b.Drunk-drank,b.WaterBook.Pending[0].Amount)&&
                b.WaterBowl==0&&b.WaterBook.Dirty&&room.Sip(b,.35)==0,
                "Ölçülen gaga temasındaki tek yudum vücuda ve diğer kabın hesabına eşit geçiyor");
            var presence=new HabitatPresence(root);
            Action publish=()=>presence.Publish(b,new D.Rectangle(1000,800,150,150),new Point(1295,954),new Point(1883,959),1,"perched",DateTime.UtcNow);
            publish();
            var outFile=Path.Combine(root,"jako.json");
            if(File.ReadAllText(outFile).Contains("\"took\""))throw new Exception("Kayıttan önce yayın");
            var store=new Store(root);store.Save(b);publish();
            var wire=File.ReadAllText(outFile);var reopened=Store.Read(store.FileName);
            var book=reopened.WaterBook;
            Check(wire.Contains("\"took\"")&&wire.Contains("\"owner\":\"owner\"")&&wire.Contains("\"bowl\":1")&&
                wire.Contains("\"kind\":\"water\"")&&wire.Contains("\"seq\":1")&&book.Valid()&&book.Pending.Count==1&&
                Near(book.Available(peer.Water),250-book.Pending[0].Amount),
                "Kalıcı kayıttan sonra v1 su borcu yayınlanıyor, açılışta bekleyen yudum tekrar kullanılamıyor");
            var before=reopened.Drunk;
            Life.AdvanceAway(reopened,1);
            if(reopened.Drunk!=before)throw new Exception("Çevrimdışı yudum");
            room.SeeWater(null);
            Check(room.AtOtherWater&&!room.WaterAim(new BirdMotion()).HasValue&&room.Sip(b,.35)==0,
                "Göz akışı kesilince kuşu daldan kaldırmadan eski gaga hedefi geçersizleşiyor");
            room.UpdatePeer(null);
            Check(!room.WaterGrip(b,DateTime.UtcNow).HasValue&&room.Sip(b,.35)==0&&room.Rim==null&&
                b.WaterBook.Pending.Count==1,"Yayın kesildiğinde eski su düzeyinden yeni yudum üretilemiyor");
            var ack=read(new[]{new{from=b.Id,seq=1}},249.65);
            book.Receipt(ack);book.Receipt(ack);
            Check(book.Pending.Count==0&&Near(book.Take(ack.Water,.35),.35)&&book.Pending.Single().Sequence==2&&
                Near(book.Available(ack.Water),249.30),"Mükerrer makbuz ikinci kez düşmüyor, yeni yudum sıradaki sayıyı alıyor");
            var early=Symbol('x');early.Start=0;early.End=.5;
            var late=Symbol('y');late.Start=5;late.End=5.75;
            At(b,sipScene.At+7);
            language.Recognized(b,sipScene,new System.Collections.Generic.List<HeardWord>{early,late});
            language.Tick(b);
            var memory=b.Mind.Language;var recent=memory.Lookup(late.Key);
            Check(memory.Lookup(early.Key).Support[1]==0&&recent.Support[1]>0&&
                Near(recent.Support[1],sipScene.Scene[1]-.40*.25/6)&&memory.ReceptivePool.Present[1]==1,
                "Ortak kaptaki tek yudum yakın sözcükle eşleşiyor, eski sözcüğe veya makbuza ek kanıt yazılmıyor");
        }
    }
}
