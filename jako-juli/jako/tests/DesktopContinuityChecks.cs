using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void DesktopContinuity(){
            CloseFlightChecks();
            CoverDuringFlight();
            foreach(var station in new[]{Place.Tunek,Place.Yemlik})
                foreach(bool facing in new[]{true,false})
                    LandingTurn(station,facing,16);
            LandingTurn(Place.Yemlik,false,10,1084);
            LandingTurn(Place.Tunek,false,16,1150);
            LandingTurn(Place.Yemlik,false,25,1150);
            LandingTurn(Place.Tunek,false,16,875);
            LandingTurn(Place.Tunek,true,16,915,false);
        }

        static void CoverDuringFlight(){
            AviaryScene scene;NeighbourHabitat branch;
            var b=RoomSubject(-1,out scene,out branch);
            var screen=new ScreenSense();
            var habitat=new Habitat();
            var layer=new RoomWindow("Deneme",new System.Windows.Controls.Canvas()){Opacity=.22};
            var cover=new DesktopCover(layer);
            try{
                var flight=Habitat.FlightLayer(new System.Windows.Controls.Canvas(),false);
                var hiddenFlight=Habitat.FlightLayer(new System.Windows.Controls.Canvas(),true);
                try{
                    var flightHandle=new System.Windows.Interop.WindowInteropHelper(flight).EnsureHandle();
                    const int passive=0x20|0x08000000;
                    Check(habitat.Opacity==.60&&flight.Opacity==.60&&hiddenFlight.Opacity==0&&
                        !hiddenFlight.Topmost&&(GetWindowStyle(flightHandle,-20)&passive)==passive,
                        "Açılışta ve uçuşta görüntü yüzde 40 şeffaf, tıklama arkaya geçiyor ve örtülü uçuş görünmüyor");
                }finally{flight.Close();hiddenFlight.Close();}
                var handle=new System.Windows.Interop.WindowInteropHelper(layer).EnsureHandle();
                layer.Place(new System.Drawing.Rectangle(-32000,-32000,4,4));
                layer.Show();layer.UpdateLayout();
                var coordinates=layer.PointToScreen(new Point());
                const int topmost=8;
                var sight=new System.Drawing.Rectangle(982,804,183,183);
                screen.Observe(sight);screen.Observe(sight);
                Life.ObserveBird(b,screen.Seen);
                b.Room.Seen=new Rect(sight.X,sight.Y,sight.Width,sight.Height);
                b.Room.SeenAt=DateTime.UtcNow;
                var language=b.Attention.Language;
                language.Mark(b,Surrounding.Water);
                var original=language.Begin(b,"önce");
                for(int i=0;i<15;i++){Life.Advance(b,.04);FlightFrame(b,scene);}
                var feet=FlightFrame(b,scene);
                var intent=b.Mind.Intention;int seed=b.Seed;
                var experience=(int[])b.Mind.Experience.Clone();
                bool entered=cover.Update(true,habitat,null,screen,b);
                DesktopCover.Layer(layer,true,.22);
                Check(entered&&!cover.Update(true,habitat,null,screen,b)&&!habitat.Topmost&&habitat.Opacity==0
                    &&!layer.Topmost&&layer.Opacity==0&&(GetWindowStyle(handle,-20)&topmost)==0
                    &&layer.PointToScreen(new Point())==coordinates,"Örtü geldiğinde tünek ve yuva görünmez olup koordinatları koruyarak üst sırayı bırakıyor");
                var hidden=language.Begin(b,"örtülü");
                int other=(int)Surrounding.OtherBird;
                Check(original.Scene[other]>0&&hidden.Scene[other]==0&&hidden.Scene[(int)Surrounding.Water]>0
                    &&!screen.HasFrame&&!screen.Seen&&!b.ScreenBird&&b.Room.Seen.IsEmpty&&b.Room.Sights.Length==0
                    &&b.Attention.Search(b,b.Time)==0,"Örtü sırasında yeni sese eski ekran görüntüsü bağlanmıyor, önceki deneyim ve su bağlamı korunuyor");
                Check(b.Seed==seed&&b.Mind.Intention==intent&&experience.SequenceEqual(b.Mind.Experience)&&b.Room.Travelling&&b.Room.Nest==branch
                    &&(FlightFrame(b,scene)-feet).Length<.02,"Ekran kesintisi uçuşu, kararı ve destek konumunu koruyor");
                for(int i=0;i<150&&b.Room.Travelling;i++){
                    b.Room.CheckSupport(b);Life.Advance(b,.04);FlightFrame(b,scene);Life.AfterRoomFrame(b);
                }
                bool resumed=cover.Update(false,habitat,null,screen,b);
                DesktopCover.Layer(layer,false,.22);
                Check(resumed&&!cover.Covered&&habitat.Topmost&&habitat.Opacity==.60&&layer.Topmost&&layer.Opacity==.22
                    &&(GetWindowStyle(handle,-20)&topmost)!=0&&layer.PointToScreen(new Point())==coordinates
                    &&b.Room.Abroad&&!b.Room.Travelling,"Örtü altında seçilmiş uçuş bitiyor, dönüşte iki katman kendi saydamlığını geri alıyor");
                screen.Observe(sight);bool first=screen.Seen;screen.Observe(sight);
                Check(!first&&screen.Seen,"Örtü sonrasında görüntü iki yeni kareyle doğrulanıyor");
            }finally{cover.Dispose();layer.Close();habitat.Close();}
        }

        // Recorded monitor geometry. Select a flight only in this isolated motor trial.
        static void LandingTurn(Place station,bool facing,int hz,int peerX=982,bool fits=true){
            var b=Fresh();b.Time=73000;b.ScreenBird=true;b.ScreenLeft=facing;
            b.Action=Act.Izliyor;b.Station=b.Target=station;b.Mind.Intention=Intent.Meet;
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);scene.Pose(b);
            var room=b.Room;
            double scale=588/Math.Abs((scene.BranchTip(true)-scene.BranchTip(false)).X);
            var origin=new Point(1295,954)-(Vector)scene.BranchTip(false)*scale;
            Func<Point,Point> project=p=>origin+(Vector)p*scale;
            Func<Rect,Rect> box=r=>r.IsEmpty?Rect.Empty:new Rect(project(r.TopLeft),project(r.BottomRight));
            foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,project(scene.Support(p)));
            var peer=new NeighbourHabitat{Session="other",Scale=1,Body=new Rect(peerX,804,183,183),
                Left=new Point(807,942),Right=new Point(1217,942),
                Fixtures=new[]{new Rect(741,933,62,25),new Rect(1222,933,60,25)}};
            room.Peer=peer;room.Seen=peer.Body;room.SeenAt=DateTime.UtcNow;
            room.Sights=new[]{
                new PerchSight{Surface=peer,Start=0,End=(peer.Body.Left-1-peer.Left.X)/410,Captured=room.SeenAt},
                new PerchSight{Surface=peer,Start=Math.Min(1,(peer.Body.Right+1-peer.Left.X)/410),End=1,Captured=room.SeenAt}};
            int blocked=0,overlaps=0;
            Func<Point> frame=()=>{
                scene.Pose(b);
                var body=box(scene.BirdBounds());var feet=project(scene.GroundBelowFeet());
                var pieces=scene.ContactParts().Select(box).ToArray();
                scene.MeasureFlightLayout(room,body,feet,pieces,scale);
                var offset=room.Position(b,body);
                if(room.Blocked)blocked++;
                foreach(var part in pieces){
                    if(part.IsEmpty)continue;
                    var moved=Shift(part,offset);
                    if(moved.IntersectsWith(peer.Body)||peer.Fixtures.Any(moved.IntersectsWith))overlaps++;
                }
                return feet+offset;
            };
            double last=frame().X,back=0;
            var grip=room.Candidate(room.SeenAt);
            double centre=peer.Body.X+peer.Body.Width*.5;
            var goal=scene.ClosestStation((centre-origin.X)/scale,station);
            b.ScreenLeft=true;b.Attention.Flock.NearestPerch=goal;
            b.Duration=room.Begin(b,goal,Act.Izliyor);
            if(!fits){
                Check(!grip.HasValue&&!room.Travelling&&b.Duration==0,"İki yandaki boşluklar da gövdeye dar geldiğinde çakışmalı bir iniş seçilmiyor");
                return;
            }
            b.Target=goal;b.Action=Act.Ucuyor;
            if(!grip.HasValue||!room.Travelling)throw new Exception("Görünür dalda açık kavrama yeri bulunamadı");
            int limit=b.Duration*hz+5;
            for(int i=0;i<=limit&&room.Travelling;i++){
                if(i%4==0){room.CheckSupport(b);b.ScreenLeft=last>centre;}
                if(i>0)Life.Advance(b,1.0/hz);
                double x=frame().X;back+=Math.Max(0,x-last);last=x;
                Life.AfterRoomFrame(b);
            }
            int inAir=blocked;double drift=0;
            for(int i=0;i<3*hz;i++){
                b.ScreenLeft=last>centre;Life.Advance(b,1.0/hz);
                var feet=frame();last=feet.X;
                drift=Math.Max(drift,(feet-grip.Value).Length);
            }
            Console.WriteLine("    {0} sol={1}, {2} Hz · x={3:F1}, uçuş {4}, dönüş {5}/{6}, geri {7:F2} px, kayma {8:F2} px",
                station,facing,hz,grip.Value.X,inAir,blocked-inAir,3*hz,back,drift);
            Check(room.Abroad&&!room.Travelling&&overlaps==0&&blocked==0&&back<.02&&drift<1,
                "Karşı dalda dönüşte ayaklar sabit, kuyruk ve katlanan kanatlar kap ile gövdeden açıkta");
        }
    }
}
