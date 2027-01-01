using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Web.Script.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static object BirdRegion(string part,int x,int y,int w,int h){
            return new{part=part,x=x,y=y,width=w,height=h};
        }

        static void NamedContactChecks(string dir){
            ChosenGripChecks(dir);
            IncomingWingChecks(dir);
            var now=DateTime.UtcNow;var json=new JavaScriptSerializer();
            string path=Path.Combine(dir,"posed-neighbour.json");
            // Physical pixels of a real standing pose. The tail leaves the
            // manoeuvring square by two pixels and the beak sits inside it.
            var parts=new[]{
                BirdRegion("body",915,848,123,108),BirdRegion("neck",909,831,59,50),
                BirdRegion("head",894,821,58,46),BirdRegion("tail",974,936,59,53),
                BirdRegion("foot",946,909,18,35),BirdRegion("foot",933,911,33,49)};
            Func<object[],NeighbourHabitat> read=regions=>{
                File.WriteAllText(path,json.Serialize(new{version=1,id="peer",session="drawn",
                    utcMs=NeighbourHabitat.Milliseconds(now),scaleFactor=1.5,
                    body=new{x=869,y=804,width=183,height=183},bodyParts=regions,
                    perch=new{x0=807,y0=942,x1=1217,y1=942}}));
                return NeighbourHabitat.Read(path,"self",now);
            };
            var peer=read(parts.Reverse().ToArray());
            Check(peer.Body==new Rect(869,804,183,183)&&peer.OccupiedBody.Count()==6&&
                peer.OccupiedBody.Any(p=>p.Bottom==989)&&peer.OccupiedBody.Any(p=>p.Left==894),
                "Dönüş alanı ayrı, altı adlandırılmış parça sırasız ve ekrandaki ölçüleriyle okunuyor");
            var bird=Fresh();var seed=bird.Seed;var intention=bird.Mind.Intention;
            var room=new RoomTravel{Peer=peer};var gap=new Rect(875,827,10,5);
            var touch=new Rect(884,827,10,5);
            Check(peer.Body.Contains(gap)&&room.Position(bird,gap)==new Vector()&&!room.Blocked&&
                room.Position(bird,touch)==new Vector()&&!room.Blocked,
                "Dış kutunun içindeki boşluk ve gaganın tam kenarına temas geri itme oluşturmuyor");
            var sweep=new Rect(1060,827,10,5);
            var stop=room.Position(bird,sweep);
            Check(room.Blocked&&sweep.Right+stop.X==894&&stop.Y==0,
                "Hızlı geçiş görünmez pay bırakmadan ölçülen baş sınırında duruyor");
            Check(room.Position(bird,new Rect(884,830,10,5))==new Vector()&&!room.Blocked&&
                room.Position(bird,gap)==new Vector()&&!room.Blocked,
                "Temas boyunca kayma ve ardından ayrılma serbest");
            var fractional=new Rect(884.3,827,10,5);
            var rounded=room.Position(bird,fractional);
            Check(room.Blocked&&rounded.X==-1&&rounded.Y==0&&
                !peer.OccupiedBody.Any(p=>NeighbourHabitat.Penetrates(Shift(fractional,rounded),p)),
                "Piksel altı çarpışma ekrana yuvarlanırken gaga içeri girmiyor");
            var tail=new RoomTravel{Peer=peer};
            tail.Position(bird,new Rect(990,987.5,4,1));
            Check(tail.Blocked,"Eski kutudan dışarı uzanan kuyruk da katı kalıyor");
            var landing=peer.Landing(new[]{new Rect(-5,-102,10,3)},new Point(920,942),
                peer.OccupiedBody,0,1,16);
            Check(landing.HasValue&&Near(landing.Value.X,889)&&Near(landing.Value.Y,942),
                "Ölçülen gövde sınırına bitişik tutuşta yapay beş piksel pay yok");
            var wings=new[]{BirdRegion("wing",812,792,149,116),BirdRegion("wing",957,777,161,136)};
            var open=read(parts.Concat(wings).ToArray());
            var edge=new Rect(1090,800,5,5);
            Check(open.OccupiedBody.Count()==8&&open.OccupiedBody.Any(p=>NeighbourHabitat.Penetrates(p,edge))&&
                !read(parts).OccupiedBody.Any(p=>NeighbourHabitat.Penetrates(p,edge)),
                "Açık kanat kareyi aşabiliyor, katlandığında eski kanat engeli kalmıyor");
            foreach(var broken in new[]{null,new object[0],parts.Skip(1).ToArray(),parts.Take(5).ToArray(),
                parts.Concat(wings.Take(1)).ToArray(),parts.Concat(new[]{parts[0]}).ToArray(),
                parts.Take(5).Concat(new[]{BirdRegion("foot",4500,950,22,20)}).ToArray(),
                parts.Take(5).Concat(new[]{BirdRegion("foot",940,950,0,20)}).ToArray(),
                parts.Take(5).Concat(new[]{BirdRegion("other",940,950,18,20)}).ToArray(),
                parts.Take(5).Concat(new object[]{new{x=933,y=911,width=33,height=49}}).ToArray()}){
                var fallback=read(broken);
                if(fallback==null||fallback.OccupiedBody.Single()!=fallback.Body)
                    throw new Exception("Eksik veya uyumsuz gövde raporu");
            }
            Check(NeighbourHabitat.Read(path,"self",now.AddSeconds(4))==null&&
                bird.Mind.Intention==intention&&bird.Seed==seed&&!room.Travelling&&room.Seen.IsEmpty,
                "Eksik biçim kapalı kalıyor, bayat veri bırakılıyor ve temas tek başına sosyal karar üretmiyor");
            var publisher=new HabitatPresence(dir);
            var bounds=new System.Drawing.Rectangle(12,40,100,68);
            var slices=Enumerable.Range(0,10).Select(i=>new System.Drawing.Rectangle(12+i*10,40,10,68)).ToArray();
            publisher.Publish(bird,bounds,new Point(1,100),new Point(200,100),1,"perched",now,parts:slices);
            var file=Path.Combine(dir,"jako.json");
            var packet=(System.Collections.Generic.IDictionary<string,object>)json.DeserializeObject(File.ReadAllText(file));
            var names=((object[])packet["bodyParts"]).Cast<System.Collections.Generic.IDictionary<string,object>>()
                .Select(p=>(string)p["part"]);
            Check(String.Join(",",names)=="body,head,tail,wing,wing,wing,wing,wing,wing,foot"&&
                NeighbourHabitat.Read(file,"peer",now).OccupiedBody.Count()==10,
                "Jako'nun on izdüşümü karşı okuyucunun parça adlarıyla konum ve sıra kaybetmeden çıkıyor");
            publisher.Withdraw();
            foreach(int rate in new[]{16,25}){
                var measured=read(parts);
                measured.PublishedMs=NeighbourHabitat.Milliseconds(DateTime.UtcNow);
                measured.Fixtures=new[]{new Rect(741,933,62,25),new Rect(1222,933,60,25)};
                CloseFlight(869,rate,measured);
            }
            // Same two supports, a six-part outline and a small change
            // in lateral separation. Exercise both directions with the
            // original contact, pixel rounding and intention checks.
            // At +5 the reverse sweep used to end one rounding error
            // short of the grip and turn the final approach into a cliff.
            // At +12 the measured grip sits one landing nudge off the tangent.
            foreach(int dx in new[]{0,5,12,20})foreach(int hz in new[]{25,30}){
                now=DateTime.UtcNow;
                var close=new[]{
                    BirdRegion("body",995+dx,850,126,107),BirdRegion("neck",1067+dx,833,61,50),
                    BirdRegion("head",1057+dx,820,64,49),BirdRegion("tail",1001+dx,938,59,52),
                    BirdRegion("foot",1077+dx,910,25,35),BirdRegion("foot",1055+dx,916,29,44)};
                File.WriteAllText(path,json.Serialize(new{version=1,id="peer",session="drawn",
                    utcMs=NeighbourHabitat.Milliseconds(now),scaleFactor=1.5,
                    body=new{x=982+dx,y=803,width=183,height=184},bodyParts=close,
                    perch=new{x0=807,y0=942,x1=1217,y1=942}}));
                var neighbour=NeighbourHabitat.Read(path,"self",now);
                neighbour.Fixtures=new[]{new Rect(741,933,62,25),new Rect(1222,933,60,25)};
                CloseFlight(982+dx,hz,neighbour,true);
                // Start between samples. These phases take the head around
                // the same corner in the continuous and pixel projections.
                if(dx==5){
                    neighbour.PublishedMs=NeighbourHabitat.Milliseconds(DateTime.UtcNow);
                    if(hz==25)CloseFlight(982+dx,25,neighbour,true,.5);
                    else CloseFlight(982+dx,16,neighbour,true,.7);
                }
            }
            // A higher head and lower trunk share one crossing. Requiring
            // head clearance all the way to the last trunk sample left the
            // approaching feet almost vertically above the grip for 360 ms.
            Func<int,int,object[],NeighbourHabitat> beside=(x,y,regions)=>{
                var stamp=DateTime.UtcNow;
                File.WriteAllText(path,json.Serialize(new{version=1,id="peer",session="drawn",
                    utcMs=NeighbourHabitat.Milliseconds(stamp),scaleFactor=1.5,
                    body=new{x=x,y=y-139,width=183,height=184},bodyParts=regions,
                    perch=new{x0=807,y0=y,x1=1217,y1=y}}));
                var neighbour=NeighbourHabitat.Read(path,"self",stamp);
                neighbour.Fixtures=new[]{new Rect(741,y-9,62,25),new Rect(1222,y-9,60,25)};
                return neighbour;
            };
            var tall=new[]{
                BirdRegion("body",983,833,126,119),BirdRegion("neck",1055,822,61,56),
                BirdRegion("head",1045,794,64,49),BirdRegion("tail",989,925,59,52),
                BirdRegion("foot",1065,905,25,35),BirdRegion("foot",1043,911,29,44)};
            CloseFlight(970,36,beside(970,937,tall),false,.67);
            // On a lower branch the widest turn would shorten this leg by
            // a whole second. Check motor and memory on the same projection.
            var lower=new[]{
                BirdRegion("body",983,877,126,112),BirdRegion("neck",1055,866,61,49),
                BirdRegion("head",1045,831,64,49),BirdRegion("tail",989,961,59,52),
                BirdRegion("foot",1065,942,25,35),BirdRegion("foot",1043,948,29,44)};
            CloseFlight(970,16,beside(970,974,lower),false,.5136,4);
            CloseFlight(970,40,beside(970,974,lower),false,.59,4);
            // A narrow final sliver beside the taller part used to create
            // a second braking turn. Check the actual trunk and toe paths
            // at different frame phases as well as both return flights.
            var split=new[]{
                BirdRegion("body",1008,867,126,111),BirdRegion("neck",1080,856,61,48),
                BirdRegion("head",1070,819,64,49),BirdRegion("tail",1014,963,59,52),
                BirdRegion("foot",1090,931,25,35),BirdRegion("foot",1068,937,29,44)};
            CloseFlight(995,18,beside(995,963,split),false,.69485,3,390,56);
            CloseFlight(995,46,beside(995,963,split),false,.42645,3,390,56);
            var shallow=new[]{
                BirdRegion("body",996,857,126,96),BirdRegion("neck",1068,838,61,41),
                BirdRegion("head",1058,803,64,49),BirdRegion("tail",1002,932,59,52),
                BirdRegion("foot",1078,906,25,35),BirdRegion("foot",1056,912,29,44)};
            CloseFlight(983,32,beside(983,938,shallow),false,.25318,3,380,54);
            // On the return leg both the continuous and pixel footprints
            // of the head used to exhaust the neck's travel at the corner.
            var highRail=new[]{
                BirdRegion("body",1005,817,126,117),BirdRegion("neck",1077,814,61,46),
                BirdRegion("head",1067,796,64,49),BirdRegion("tail",1011,912,59,52),
                BirdRegion("foot",1087,887,25,35),BirdRegion("foot",1065,893,29,44)};
            CloseFlight(992,19,beside(992,919,highRail),firstFrame:.5177116845,climbLimit:53);
            CloseFlight(992,36,beside(992,919,highRail),firstFrame:.1861682693,climbLimit:45);
        }

        static void WingEdgeChecks(Bird bird,Rect home,Point anchor,Rect[] regions,BirdMotion pose,
            DateTime now,Func<RoomTravel> resting,Func<int,object,bool,NeighbourHabitat> sample,
            Func<string,int,int,int,int,object> part,int sign,int scale){
            var wing=part("wing",1590,790,196,65);
            var arrival=sample(500,wing,false);var repeat=sample(500,wing,false);
            var sustained=sample(1000,wing,false);var folded=sample(1000,null,false);
            var clear=(Rect[])regions.Clone();clear[0].Offset(0,scale);
            int stable=0,rigid=0;
            for(int mode=0;mode<9;mode++){
                var r=resting();r.UpdatePeer(arrival);
                bird.Time+=.025;
                if(r.Position(bird,home)!=new Vector()||r.HasFootMeasurement(pose,now))
                    throw new Exception("Kanat kenarı ilk yük");
                for(int i=0;i<6;i++){
                    bird.Time+=.01;
                    r.Layout(home,anchor,clear);r.UpdatePeer(repeat);
                    if(r.Position(bird,home)!=new Vector()||!r.HasFootMeasurement(pose,now))
                        throw new Exception("Açılan kenarda taban basıncı okunamadı");
                }
                var next=(Rect[])regions.Clone();
                if(mode==2)next[0].Offset(0,-scale); // beyond first patch
                if(mode==3){next[0]=clear[0];next[1].Offset(28*sign*scale,0);}
                if(mode==4)r.UpdatePeer(sustained);
                if(mode==5)bird.Time+=.3;
                if(mode==6)r.UpdatePeer(sample(1000,wing,true));
                if(mode==7){
                    var far=(Rect[])clear.Clone();far[0].Offset(0,5*scale);
                    r.Layout(home,anchor,far);r.Position(bird,home);
                }
                bird.Time+=.025;
                r.Layout(home,mode==8?anchor+new Vector(sign*3,0):anchor,next);
                var dx=r.Position(bird,home).X;
                if(mode<=1){
                    if(dx!=0||r.Blocked||r.HasFootMeasurement(pose,now))
                        throw new Exception("Tek kanat yayını ayakları kaydırdı");
                    r.UpdatePeer(mode==0?folded:sustained);
                    double x=r.Position(bird,home).X;
                    if(x*sign!=(mode==0?0:-72*scale))throw new Exception("İkinci yayının yükü");
                    stable++;
                }else{
                    if(dx*sign>=0&&!r.Blocked)throw new Exception("Yeni sınır kayboldu "+mode);
                    rigid++;
                }
            }
            Check(stable==2&&rigid==7,"Kanat kenarında tek yayın tutuşu kaydırmıyor, yeni ve sürekli temas katı kalıyor · "+sign+" × "+scale);
        }

        static void WingEffortChecks(Rect home,Point anchor,Rect[] regions,Point[] wood,
            DateTime now,NeighbourHabitat folded,NeighbourHabitat open,NeighbourHabitat repeat,NeighbourHabitat end){
            int comparisons=0;
            foreach(int hz in new[]{10,30,90})foreach(int kind in new[]{0,1,2,3,4,5,6})foreach(bool reverse in new[]{true,false}){
                var b=Fresh();b.Action=Act.Dinleniyor;
                var m=new BirdMotion();m.Sample(b,0,false);
                var r=b.Room;var sole=b.Attention.Soles;var p=sole.Posture;
                r.SetRail(wood,null);r.Layout(home,anchor,regions);r.UpdatePeer(folded);
                foreach(var f in m.Feet){f.Grip=1;f.Lift=0;}
                m.Feet[0].Load=reverse?.8:.2;m.Feet[1].Load=1-m.Feet[0].Load;
                var action=b.Action;var seed=b.Seed;var intent=b.Mind.Intention;var target=b.Target;
                Action<double> read=t=>{
                    At(b,t);
                    r.Position(b,home);
                    sole.Observe(b,m,now);
                };
                for(int i=0;i<=hz;i++)read(100+(double)i/hz);
                double effort=p.Fatigue;
                if(!p.Bilateral||Math.Abs(effort)<.00001)throw new Exception("Önceki bacak yükü");
                r.UpdatePeer(open);
                for(int i=1;i<hz;i++){
                    r.UpdatePeer(repeat);
                    if(i==hz/2){
                        if(kind==1)sole.Clear();
                        if(kind==2)b.Paused=true;
                        if(kind==3)r.UpdatePeer(folded);
                        if(kind==4)m.X+=2*FootPose.TipPad;
                    }
                    double t=101+(double)i/hz;
                    read(t);read(t);
                    b.Paused=false;
                    if(sole.Current(t)||p.Current(b,m,t)||p.Bilateral||p.Fatigue!=0||
                        sole.BearingDigits(0)+sole.BearingDigits(1)>0)
                        throw new Exception("Belirsiz kanat altında basınç üretildi");
                }
                r.UpdatePeer(end);
                if(kind==6)m.X+=2*FootPose.TipPad;
                double resume=kind==5?103:102;
                read(resume);read(resume);
                double expected=kind==0?effort*Math.Exp(-1.0/45):0;
                if(!sole.Current(resume)||!p.Bilateral||Math.Abs(p.Fatigue-expected)>1e-11||
                    b.Action!=action||b.Seed!=seed||b.Mind.Intention!=intent||b.Target!=target)
                    throw new Exception("Belirsizlikten sonra ayak yükü "+kind+" "+hz+" "+p.Fatigue+" "+expected);
                comparisons++;
            }
            Check(comparisons==42,"Kanat belirsizliğinde eski kas yükü süreyle sönüyor, yeni basınç, karar veya adım üretilmiyor");
        }

        static void IncomingWingChecks(string dir){
            SoleSectionChecks();
            var file=Path.Combine(dir,"incoming-wing.json");
            var json=new JavaScriptSerializer();var now=DateTime.UtcNow;
            var bird=Fresh();bird.Action=Act.Dinleniyor;
            var seed=bird.Seed;var intention=bird.Mind.Intention;var target=bird.Target;
            var pose=new BirdMotion();foreach(var foot in pose.Feet){foot.Grip=1;foot.Load=.5;}
            int cases=0,separate=0;
            foreach(int sign in new[]{1,-1})foreach(int scale in new[]{1,2}){
                Func<int,int,int> left=(x,w)=>sign>0?x*scale:-(x+w)*scale;
                Func<string,int,int,int,int,object> part=(name,x,y,w,h)=>
                    BirdRegion(name,left(x,w),y*scale,w*scale,h*scale);
                Func<int,int,int,int,Rect> box=(x,y,w,h)=>new Rect(left(x,w),y*scale,w*scale,h*scale);
                // An incoming published wing can cover the old contact completely,
                // even though the arriving torso stays well outside the other bird.
                Func<int,object,object,bool,NeighbourHabitat> pair=(ms,wing,other,torso)=>{
                    var fields=new[]{part("body",torso?1648:1744,863,70,97),part("neck",1756,841,52,42),
                        part("head",1766,829,46,41),part("tail",1732,951,56,64),
                        part("foot",1770,921,36,49),part("foot",1754,922,33,48)};
                    if(wing!=null)fields=fields.Concat(new[]{other,wing}).Reverse().ToArray();
                    var at=now.AddMilliseconds(ms);
                    File.WriteAllText(file,json.Serialize(new{version=1,id="peer",session="flight",
                        utcMs=NeighbourHabitat.Milliseconds(at),scaleFactor=scale,
                        body=new{x=left(1684,183),y=820*scale,width=183*scale,height=183*scale},bodyParts=fields,
                        perch=new{x0=left(807,410),y0=942*scale,x1=left(807,410)+410*scale,y1=942*scale}}));
                    return NeighbourHabitat.Read(file,"self",at);
                };
                Func<int,object,bool,NeighbourHabitat> sample=(ms,wing,torso)=>
                    pair(ms,wing,part("wing",1759,865,179,104),torso);
                Func<int,bool,bool,NeighbourHabitat> report=(ms,spread,torso)=>
                    sample(ms,spread?part("wing",1590,877,196,109):null,torso);
                var home=box(1517,844,145,137);
                var anchor=new Point(sign*1581*scale,955*scale);
                var regions=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                regions[0]=box(1530,854,132,105);regions[1]=box(1517,844,67,51);
                regions[2]=box(1600,937,59,44);regions[BodyProjection.Feet]=box(1563,937,37,35);
                var wood=new[]{new Point(left(1295,588),955*scale),new Point(left(1295,588)+588*scale,955*scale)};
                var folded=report(0,false,false);var open=report(500,true,false);
                CurvedRailChecks(open);
                ShiftedSoleChecks(home,anchor,regions,folded,(ms,step)=>sample(ms,part("wing",1662-step,877,196,109),false),sign,scale);
                Func<RoomTravel> resting=()=>{
                    var room=new RoomTravel();room.SetRail(wood,null);room.Layout(home,anchor,regions);
                    room.UpdatePeer(folded);
                    if(room.Position(bird,home)!=new Vector()||!room.HasFootMeasurement(pose,now))
                        throw new Exception("İlk destek ölçülemedi");
                    return room;
                };
                WingEdgeChecks(bird,home,anchor,regions,pose,now,resting,sample,part,sign,scale);
                WingEffortChecks(home,anchor,regions,wood,now,folded,report(500,true,false),report(500,true,false),report(1000,false,false));
                PairedWingChecks(home,anchor,regions,wood,now,folded,part,pair,sign,scale);
                foreach(string kind in new[]{"water","food","unknown"}){
                    var fixtureRoom=resting();var next=report(500,false,false);
                    var bounds=box(1620,937,60,24);
                    var data=(System.Collections.Generic.IDictionary<string,object>)json.DeserializeObject(
                        json.Serialize(new{bowls=new object[]{new{kind="water"},new{kind=kind,
                            bounds=new{x=bounds.X,y=bounds.Y,width=bounds.Width,height=bounds.Height}}}}));
                    next.ReadFixtures(data);fixtureRoom.UpdatePeer(next);
                    var moved=fixtureRoom.Position(bird,home);
                    var bowlShift=fixtureRoom.RecentRailShift(bird.ObservationTime);
                    string expected=kind=="water"?"suluğu":kind=="food"?"yemliği":"tünekteki kap";
                    if(!bowlShift.HasValue||moved.X*sign!=-42*scale||moved.Y!=0||
                        bowlShift.Value.Surfaces!=RoomTravel.RailSurfaceKind.Fixture||bowlShift.Value.Inset.HasValue||
                        bowlShift.Value.Trace.HasValue||bowlShift.Value.InsetSweep||
                        !CareReading.RailShiftLine(bowlShift.Value,bird.ObservationTime).Contains(expected))
                        throw new Exception("Bowl attribution "+kind+" "+moved+" count "+next.Fixtures.Length);
                }
                // A 62-unit overlap with a sustained wing. The solver already
                // changes the retained grip. The new readout must stay silent
                // on the first report and never renew on a repeated position.
                var measured=resting();
                var testWing=part("wing",1600,877,196,109);
                measured.UpdatePeer(sample(500,testWing,false));
                if(measured.Position(bird,home)!=new Vector()||measured.RecentRailShift(bird.ObservationTime).HasValue)
                    throw new Exception("Premature shift report");
                measured.UpdatePeer(sample(1000,testWing,false));
                var railDelta=measured.Position(bird,home);
                double atShift=bird.ObservationTime;
                var observed=measured.RecentRailShift(atShift);
                if(!observed.HasValue||!observed.Value.AfterWing||observed.Value.Offset!=railDelta||
                    observed.Value.Surfaces!=RoomTravel.RailSurfaceKind.WingBox||observed.Value.Sequence!=1||
                    railDelta.X*sign!=-62*scale||railDelta.Y!=0||!CareReading.RailShiftLine(observed.Value,atShift).Contains("kanat"))
                    throw new Exception("Missing solver shift "+railDelta);
                bird.Time+=.025;
                if(measured.Position(bird,home)!=railDelta||measured.RecentRailShift(bird.ObservationTime).Value.At!=atShift||
                    measured.RecentRailShift(atShift-.01).HasValue||measured.RecentRailShift(atShift+121).HasValue)
                    throw new Exception("Duplicate or stale solver shift");
                measured.Reset();
                if(measured.RecentRailShift(atShift).HasValue)throw new Exception("Shift crossed session");
                var r=resting();r.UpdatePeer(open);
                var duplicate=report(500,true,false);
                for(int i=0;i<60;i++){
                    bird.Time+=i==31?.21:.004;
                    if(i==10)r.UpdatePeer(folded);
                    if(i>=11)r.UpdatePeer(duplicate);
                    if(r.Position(bird,home)!=new Vector()||r.HasFootMeasurement(pose,now)||r.Blocked)
                        throw new Exception("Tek kanat bildirimi tutuşu taşıdı veya ayak basıncı üretti");
                }
                if(!r.Peer.OccupiedBody.Any(x=>NeighbourHabitat.Penetrates(x,regions[0])))
                    throw new Exception("Geçici kanat engel listesinden çıktı");
                r.UpdatePeer(report(1000,false,false));
                if(r.Position(bird,home)!=new Vector()||!r.HasFootMeasurement(pose,now))
                    throw new Exception("Kanat kapanınca sabit tutuş geri okunamadı");
                r=resting();r.UpdatePeer(open);r.Position(bird,home);
                r.UpdatePeer(report(1000,true,false));
                var shift=r.Position(bird,home);
                if(shift.X*sign!=-72*scale||shift.Y!=0||r.Peer.OccupiedBody.Any(x=>NeighbourHabitat.Penetrates(x,Shift(regions[0],shift))))
                    throw new Exception("İkinci bağımsız kanat yükü katı sınırda çözülmedi");
                var upper=part("wing",1590,846,196,48);
                foreach(int y in new[]{913,894,893}){
                    var lower=part("wing",1590,y,196,42);
                    r=resting();r.UpdatePeer(sample(500,upper,false));r.Position(bird,home);
                    r.UpdatePeer(sample(1000,lower,false));
                    var delta=r.Position(bird,home);
                    if(y<894){
                        if(delta.X*sign!=-72*scale)throw new Exception("Ortak basınç şeridi kayboldu");
                    }else{
                        if(delta!=new Vector()||r.HasFootMeasurement(pose,now))
                            throw new Exception("İki ayrı kanat geçişi sürekli yük sayıldı");
                        r.UpdatePeer(sample(1500,lower,false));
                        if(r.Position(bird,home).X*sign!=-72*scale)
                            throw new Exception("Yeni yerdeki kalıcı örtüşme kaçırıldı");
                    }
                    separate++;
                }
                // A redrawn packet may cover a different local part as posture
                // changes. It must not rewrite the first observed contact.
                r=resting();r.UpdatePeer(sample(500,upper,false));r.Position(bird,home);
                var turn=(Rect[])regions.Clone();
                turn[0]=box(1530,854,59,105);turn[1]=box(1550,844,67,51);
                r.Layout(home,anchor,turn);
                for(int i=0;i<24;i++)if(r.Position(bird,home)!=new Vector())
                    throw new Exception("Aynı kanat bildirimi dönerken tekrar sayıldı");
                r.UpdatePeer(sample(1000,upper,false));
                if(r.Position(bird,home)!=new Vector()||r.HasFootMeasurement(pose,now))
                    throw new Exception("Aynı pikselde baş ve gövde birbirini doğruladı");
                r.UpdatePeer(sample(1500,upper,false));
                if(r.Position(bird,home).X*sign!=-27*scale)
                    throw new Exception("Başın kendi teması doğrulanamadı");
                r=resting();r.UpdatePeer(report(500,true,true));
                if(r.Position(bird,home).X*sign>=0)throw new Exception("Gövde basıncı gecikti");
                var mixed=r.RecentRailShift(bird.ObservationTime);
                if(!mixed.HasValue||mixed.Value.Surfaces!=(RoomTravel.RailSurfaceKind.WingBox|RoomTravel.RailSurfaceKind.PeerShape))
                    throw new Exception("Missing concurrent body and wing evidence");
                r=resting();r.UpdatePeer(open);r.SetRail(wood,new[]{box(1650,880,19,30)});
                if(r.Position(bird,home).X*sign>=0)throw new Exception("Sabit kap kanat sayıldı");
                r=resting();r.UpdatePeer(open);r.Layout(home,anchor+new Vector(12*sign,0),regions);
                if(r.Position(bird,home).X*sign>=0)throw new Exception("Hareket eden ayaklar için geçiş açıldı");
                r=resting();r.UpdatePeer(open);r.Position(bird,home);
                var area=box(1590,877,196,109);
                open.Outline=PeerSilhouette.Project(new WireScene{
                    Group=new byte[]{1,1,1,1},Indices=new[]{0,1,2,2,3,0},
                    Vertices=new[]{area.TopLeft,area.TopRight,area.BottomRight,area.BottomLeft}
                        .Select(p=>new System.Windows.Media.Media3D.Point3D(p.X,p.Y,0)).ToArray()});
                if(r.Position(bird,home).X*sign>=0)throw new Exception("Ölçülen siluet bekletildi");
                open.Outline=null;
                r=resting();r.UpdatePeer(open);r.Position(bird,home);
                r.UpdatePeer(null);r.UpdatePeer(duplicate);
                if(r.Position(bird,home).X*sign>=0)throw new Exception("Kesilen yayın teması sürdü");
                r=resting();r.UpdatePeer(open);bird.Time+=1;
                if(r.Position(bird,home).X*sign>=0)throw new Exception("Önceki ayak ölçümü bayat");
                r=resting();r.UpdatePeer(open);bird.Action=Act.Yuruyor;
                if(r.Position(bird,home)==new Vector()&&!r.Blocked)throw new Exception("Yürüyüşte kanat engeli kalktı");
                bird.Action=Act.Dinleniyor;
                r=resting();r.UpdatePeer(open);r.Reset();r.SetRail(wood,null);r.Layout(home,anchor,regions);r.UpdatePeer(open);
                if(r.Position(bird,home).X*sign>=0)throw new Exception("İlk yerleşimde eski tutuş kullanıldı");
                cases++;
            }
            Check(cases==4,"İki yönde ve iki ölçekte tek kanat izdüşümü, yinelenen kare ve süren yük ayrılıyor");
            Check(separate==12,"Ayrı bölgeler ve sınır teması tek yük sayılmıyor, aynı bölgede ortak şerit korunuyor");
            Check(bird.Seed==seed&&bird.Mind.Intention==intention&&bird.Target==target&&bird.Action==Act.Dinleniyor,
                "Kanat yükünün belirsizliği karar, eylem, hedef ve rastgele sayı durumunu değiştirmiyor");
        }
    }
}
