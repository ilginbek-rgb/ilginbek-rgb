using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void WalkGrips(Bird b,Place from,Place to,int hz){
            var pose=new BirdMotion();var soles=b.Attention.Soles;soles.Clear();
            b.Station=from;b.Target=to;b.Action=Act.Yuruyor;
            b.Duration=TravelLearning.Duration(b.Action,Math.Abs(Life.X(to)-Life.X(from)));
            int frames=b.Duration*hz;
            for(int frame=0;frame<=frames;frame++){
                PoseAt(b,frame/(double)frames);pose.Sample(b,b.ObservationTime,Life.X(to)<Life.X(from));
                soles.Observe(b,pose);
            }
        }

        // The training set uses named places. Test between other points on
        // the same branch. No target coordinates enter the frozen maps.
        static void UnseenGripPairs(GripMemory[] maps){
            var random=new Random(46218);double learned=0,mean=0,copy=0;
            long before=maps.Sum(g=>g.Transfers);int pairs=0,linkedPairs=0;
            double linkedError=0,linkedReference=0,sequenceError=0;
            int adjusted=0;
            long evidence=maps.Sum(m=>m.Sequences.Sum(g=>g.Samples));
            for(int j=0;j<40;j++){
                double start=.98*random.NextDouble(),end=.98*random.NextDouble();
                var b=Fresh();var pose=new BirdMotion();var soles=b.Attention.Soles;
                b.Mind.Travel.RestGrip=start;b.Mind.Travel.GoalGrip=end;
                b.Action=Act.Yuruyor;b.Station=b.Target=Place.Tunek;
                b.Duration=TravelLearning.Duration(b.Action,Math.Abs(start-end));
                int frames=25*b.Duration,receiving=-1;
                var cue=new double[12];var expected=new double[12];bool linked=false;
                var previous=new[]{new double[12],new double[12]};
                var pair=new double[12];double influence=0;
                for(int n=0;n<=frames;n++){
                    PoseAt(b,n/(double)frames);pose.Sample(b,b.ObservationTime,end<start);soles.Observe(b,pose);
                    for(int i=0;i<2;i++){
                        var f=pose.Feet[i];
                        if(f.Grip==1&&f.Load>=.001&&f.Lift==0)
                            for(int k=0;k<12;k++)previous[i][k]=soles.Signal(i,k/3,k%3)/f.Load;
                    }
                    if(receiving>=0&&pose.Feet[receiving].Load>=.001&&pose.Feet[receiving].Grip==1){
                        for(int k=0;k<12;k++){
                            double y=soles.Signal(receiving,k/3,k%3)/pose.Feet[receiving].Load;
                            learned+=Math.Abs(y-expected[k]);
                            sequenceError+=Math.Abs(y-(expected[k]+influence*(pair[k]-expected[k])));
                            mean+=Math.Abs(y-maps[receiving].TouchMean[k]);
                            copy+=Math.Abs(y-cue[k]);
                            if(linked){
                                linkedError+=Math.Abs(y-expected[k]);
                                linkedReference+=Math.Abs(y-cue[k]);
                            }else if(!Near(expected[k],cue[k]))throw new Exception("Kanıtsız basınç düzeltmesi");
                        }
                        if(linked)linkedPairs++;
                        pairs++;receiving=-1;
                    }
                    if(receiving>=0)continue;
                    for(int i=0;i<2;i++)if(pose.Feet[i].Lift>FootPose.TipPad&&pose.Feet[1-i].Load>.99){
                        for(int k=0;k<12;k++)cue[k]=soles.Signal(1-i,k/3,k%3)/pose.Feet[1-i].Load;
                        if(!maps[i].Forecast(cue,expected,out linked))throw new Exception("Tutuş tahmini yok");
                        GripSequence.Predict(maps[i].Sequences,previous[i],cue,pair,out influence);
                        if(!linked)influence=0;
                        if(influence>0)adjusted++;
                        receiving=i;break;
                    }
                }
            }
            Console.WriteLine("    {0} yeni tutuşta ortalama mutlak hata · ortalama {1:F5}, diğer ayak {2:F5}, tahmin {3:F5}",
                pairs,mean/(pairs*12),copy/(pairs*12),learned/(pairs*12));
            Check(pairs>400&&learned<mean&&learned<copy&&maps.Sum(g=>g.Transfers)==before,
                "Ayrı tutulan konumlarda basınç tahmini ortalamadan ve diğer ayağın anlık değerinden daha yakın");
            Check(linkedPairs>0&&linkedPairs<pairs&&linkedError<linkedReference,
                linkedPairs+" tutuşta yerel bağ devreye girdi, diğerlerinde yalnız anlık ölçüm kullanıldı");
            Console.WriteLine("    Önceki basıncın da kullanıldığı tahmin {0:F5} · katkı {1}/{2}",
                sequenceError/(12*pairs),adjusted,pairs);
            Check(adjusted>0&&adjusted<linkedPairs&&sequenceError<learned&&
                maps.Sum(m=>m.Sequences.Sum(g=>g.Samples))==evidence,
                "Öğrenmeye katılmamış tutuşlarda önceki ayak izi hatayı azaltıyor");
        }

        // Two independent support pieces. The thickness at the receiving
        // foot isn't revealed until after the other foot has taken the load.
        static void AlternatingSupports(){
            var b=Fresh();var soles=b.Attention.Soles;var pose=new BirdMotion();
            var map=b.Mind.Travel.Grips[1];b.Room.Abroad=true;int sample=0;
            Action frame=()=>{
                sample++;b.Time=120+sample/25;b.Fraction=.04*(sample%25);soles.Observe(b,pose);
            };
            Func<double,double,double?> pair=(left,right)=>{
                foreach(var f in pose.Feet){
                    f.X=f.RightSide?.105:-.105;f.RemoteWeight=1;f.RemoteLeft=-1;f.RemoteRight=1;
                    f.RemoteRadius=left;f.Grip=1;f.Load=.5;f.Lift=0;
                }
                frame();
                var a=pose.Feet[0];var z=pose.Feet[1];
                a.Load=1;z.Lift=.09;z.Grip=z.Load=0;frame();
                bool linked=soles.Expected(1,0,0).HasValue;
                a.Load=z.Load=.5;z.Lift=0;z.Grip=1;z.RemoteRadius=right;frame();
                double? error=soles.RecentError(b.ObservationTime);
                if(linked!=error.HasValue)throw new Exception("Bağ kurulmadan tahmin puanı üretildi");
                return error;
            };
            bool newA=!pair(.045,.075).HasValue;
            for(int i=0;i<80;i++)pair(.045,.075);
            bool newB=!pair(.115,.025).HasValue;
            for(int i=0;i<80;i++)pair(.115,.025);
            Check(newA&&newB&&map.Fields.Count==2&&map.Transfers==162,
                "İlk kez hissedilen iki farklı basınç örüntüsünde anlık değer öğrenilmiş tahmin sayılmıyor");
            Check(pair(.045,.075)<1e-8&&pair(.115,.025)<1e-8,
                "Başka bir destek üzerinde tekrardan sonra ilk dönüşte iki tutuş da hatırlanıyor");
            double change=pair(.045,.025).Value;
            for(int i=0;i<96;i++)pair(.045,.025);
            Check(change>.05&&pair(.045,.025)<.01*change&&pair(.115,.025)<1e-8&&
                map.Fields.Count==2&&map.Fields.Sum(x=>x.Samples)==map.Transfers,
                "Değişen basınç ilişkisi yeniden öğreniliyor, uzak örüntüdeki bağ korunuyor");
        }

        static void GripFieldPersistence(GripMemory map,GripMemory loaded,XDocument xml,string dir){
            var cue=map.Fields[0].Centre;
            var before=new double[12];var after=new double[12];
            map.Forecast(cue,before);loaded.Forecast(cue,after);
            Check(loaded.Fields.Count==map.Fields.Count&&before.SequenceEqual(after)&&
                loaded.Fields.Sum(f=>f.Samples)==loaded.Transfers,"Yerel basınç tahmini kayıttan değişmeden okunuyor");

            var older=new XDocument(xml);
            foreach(var sequence in older.Descendants("Sequences").Where(x=>x.Parent.Name=="GripMemory").ToArray())sequence.Remove();
            string priorPath=Path.Combine(dir,"tek-basinc.xml");older.Save(priorPath);
            var single=Store.Read(priorPath).Mind.Travel.Grips[0];
            Check(single.Sequences.Count==0&&single.Transfers==map.Transfers&&single.Fields.Count==map.Fields.Count,
                "Tek basınçla öğrenilmiş eski kayda geçmişte hissedilmemiş bir çift eklenmiyor");
            foreach(var field in older.Descendants("Fields").Where(x=>x.Parent.Name=="GripMemory").ToArray())field.Remove();
            string path=Path.Combine(dir,"toplu-tutus.xml");older.Save(path);
            var prior=Store.Read(path).Mind.Travel.Grips[0];
            var average=prior.CueMean.ToArray();
            prior.Forecast(average,after);
            if(prior.Fields.Count!=0||!after.Zip(prior.TouchMean,(x,y)=>Near(x,y)).All(x=>x))
                throw new Exception("Eski basınç ortalaması korunmadı");
            var unseen=Enumerable.Repeat(.95,12).ToArray();
            prior.Forecast(unseen,before);prior.Learn(unseen,before,unseen);
            Check(prior.Valid()&&prior.Fields.Count==1&&prior.Fields[0].Samples==1&&prior.Transfers==map.Transfers+1,
                "Eski toplu bellekten yapay yerel tutuş türetilmiyor, yalnız yeni deneyim yerelleşiyor");
            prior.Fields[0].Samples=prior.Transfers+1;
            double original=loaded.Fields[0].Result[0];
            loaded.Fields[0].Result[0]=double.NaN;
            Check(!prior.Valid()&&!loaded.Valid(),"Toplamı aşan yerel kanıt ve geçersiz basınç ortalaması reddediliyor");
            loaded.Fields[0].Result[0]=original;
        }

        static void GripSupportChecks(){
            foreach(int side in new[]{0,1}){
                foreach(bool remote in new[]{false,true}){
                    var b=Fresh();var soles=b.Attention.Soles;var pose=new BirdMotion();
                    var anchor=pose.Feet[1-side];var free=pose.Feet[side];
                    var map=b.Mind.Travel.Grips[side];
                    var pending=b.Mind.Travel.Motor.Pending;var seed=b.Seed;var decision=b.Mind.Intention;
                    int tick=0;
                    Action<bool> sample=colour=>{
                        tick++;b.Time=120+tick/25;b.Fraction=.04*(tick%25);
                        var at=CameraEpoch.AddMilliseconds(40*tick);
                        if(colour&&!remote&&side==1&&
                            !b.Mind.Vision.Spatial.Receive(GripSurfaceView(at,anchor.Palm,0xC85416),at))
                            throw new Exception("Tutuş görüntüsü alınmadı");
                        for(int i=0;i<4;i++)soles.Observe(b,pose,at);
                    };
                    Action begin=()=>{
                        soles.Clear();b.Room.Abroad=remote;
                        foreach(var foot in pose.Feet){
                            foot.RemoteWeight=remote?1:0;foot.RemoteX=0;foot.RemoteSlope=.15;
                            foot.RemoteRadius=.085;foot.RemoteLeft=-1;foot.RemoteRight=1;
                            foot.X=foot.RightSide?.105:-.105;foot.Lift=0;foot.Load=.5;foot.Grip=1;
                        }
                        sample(false);anchor.Load=1;free.Lift=.09;free.Load=free.Grip=0;sample(true);
                    };
                    Action land=()=>{free.Lift=0;free.Grip=1;free.Load=anchor.Load=.5;};
                    begin();land();sample(false);
                    double dx=side==1?-.04:.04;
                    Action<bool,Action,Action> step=(keep,during,end)=>{
                        long before=map.Transfers;
                        begin();
                        if(!soles.Expected(side,0,0).HasValue)throw new Exception("Adım tahmini eksik");
                        if(during!=null)during();
                        land();if(end!=null)end();sample(false);
                        if(map.Transfers!=before+(keep?1:0)||soles.RecentError(b.ObservationTime).HasValue!=keep||
                            map.Sequences.Sum(g=>g.Samples)!=map.Transfers||!map.Valid())
                            throw new Exception("Destek basıncı başka tutuşa bağlandı · "+side+" / "+remote+" / "+tick);
                    };
                    step(false,()=>{anchor.X+=dx;sample(false);anchor.X-=dx;sample(false);
                        if(soles.Expected(side,0,0).HasValue)throw new Exception("Kayan destek eski tahmine döndü");
                    },null);
                    step(false,()=>{for(int j=0;j<4;j++){anchor.X+=dx/4;sample(false);}},null);
                    step(false,null,()=>anchor.X+=dx);
                    step(false,null,()=>anchor.Grip=.48);
                    step(false,null,()=>anchor.Lift=.04);
                    if(remote){
                        step(false,null,()=>{anchor.RemoteLeft+=dx;anchor.RemoteRight+=dx;});
                        // Equal arc lengths with opposite slopes. A fresh
                        // observation after the reversal cannot revive it.
                        step(false,()=>{anchor.RemoteSlope=-.15;sample(false);
                            anchor.RemoteSlope=.15;sample(false);},null);
                        step(false,null,()=>anchor.RemoteSlope=-.15);
                        step(true,()=>{anchor.RemoteRight+=dx;sample(false);},null);
                        step(true,()=>{
                            foreach(var f in pose.Feet){
                                f.X+=dx;f.RemoteX+=dx;f.RemoteLeft+=dx;f.RemoteRight+=dx;
                            }
                            sample(false);
                        },null);
                    }
                    // A small correction or an unloaded swing between
                    // samples is not a displacement under load.
                    step(true,()=>{anchor.X+=.2*dx;sample(false);},null);
                    step(true,null,()=>{anchor.X+=dx;anchor.Load=anchor.Grip=0;anchor.Lift=.09;free.Load=1;});
                    step(true,null,null);
                    Check(map.Transfers==(remote?6:4)&&b.Seed==seed&&b.Mind.Intention==decision&&b.Mind.Travel.Motor.Pending==pending,
                        "Yüklü tabanın kayması adım bağını kesiyor, yeni tutuş ve yük devri korunuyor · "+side+" / "+remote);
                    if(!remote&&side==1)Check(map.Fields.Single().Colour.Sightings==map.Transfers&&
                        map.Sequences.Single().Context.Sightings==map.Transfers,
                        "Kayan ayağın ilk görüntüsü renk ve sıralı basınç ilişkilerine yazılmıyor");
                }
            }
        }

        static void GripPredictionChecks(string dir){
            GripSightChecks(Path.Combine(dir,"renk"));
            GripSequenceChecks();
            AlternatingSupports();
            GripSupportChecks();
            var sites=(Place[])Enum.GetValues(typeof(Place));
            var slow=Fresh();var fast=Fresh();long steps=0;
            int seed=slow.Seed;
            foreach(var from in sites)foreach(var to in sites)if(from!=to){
                WalkGrips(slow,from,to,16);WalkGrips(fast,from,to,90);
                double span=Math.Abs(AviaryGeometry.WorldX(Life.X(to))-AviaryGeometry.WorldX(Life.X(from)));
                steps+=(long)Math.Ceiling(span/(2*FlightPath.FootOffset));
            }
            for(int i=0;i<2;i++){
                var a=slow.Mind.Travel.Grips[i];var b=fast.Mind.Travel.Grips[i];
                Check(a.Sequences.Sum(s=>s.Samples)==steps&&SameGripSequences(a,b),
                    "16 ve 90 Hz'de sıralı basınç izleri ve önceden ölçülen hataları eşleşiyor · ayak "+(i+1));
                if(a.Transfers!=steps||b.Transfers!=steps||a.Weights.All(x=>x==0)||
                    a.Fields.Count!=b.Fields.Count||!a.Fields.Select(f=>f.Samples).SequenceEqual(b.Fields.Select(f=>f.Samples))||
                    a.Fields.SelectMany(f=>f.Result).Zip(b.Fields.SelectMany(f=>f.Result),(x,y)=>Math.Abs(x-y)).Max()>1e-8||
                    a.Weights.Zip(b.Weights,(x,y)=>Math.Abs(x-y)).Max()>1e-8||
                    a.TouchMean.Zip(b.TouchMean,(x,y)=>Math.Abs(x-y)).Max()>1e-8)
                    throw new Exception("Kare sayısı adım kanıtını değiştirdi");
            }
            Check(slow.Seed==seed&&slow.Mind.Travel.Motor.Landings==0&&slow.Mind.Travel.Motor.Pending==null,
                "16 ve 90 Hz'de aynı adımlar aynı iki yönlü basınç bağlarını kuruyor, karar ve uçuş kaydı korunuyor");
            UnseenGripPairs(slow.Mind.Travel.Grips);

            var bird=Fresh();var memory=bird.Mind.Travel.Grips[1];
            var m=new BirdMotion();var soles=bird.Attention.Soles;
            m.Feet[0].X=-.105;m.Feet[1].X=.105;
            Action<bool> sample=lift=>{
                bird.Fraction+=.04;
                m.Feet[0].Load=lift?1:.5;m.Feet[0].Grip=1;
                var f=m.Feet[1];f.Lift=lift?.09:0;f.Load=lift?0:.5;f.Grip=lift?0:1;
                soles.Observe(bird,m);
            };
            sample(true);sample(false);
            if(memory.Transfers!=0)throw new Exception("Açılıştaki yarım adım kayda girdi");
            sample(true);sample(false);
            Check(memory.Transfers==1&&!soles.RecentError(bird.ObservationTime).HasValue,
                "İlk tam kavrama bir referans bırakıyor, önceden yapılmamış tahmine puan verilmiyor");
            sample(true);
            double[] expected=Enumerable.Range(0,12).Select(k=>soles.Expected(1,k/3,k%3).Value).ToArray();
            m.Feet[1].X=PerchSurface.HalfLength-.035;
            sample(true);
            for(int k=0;k<12;k++)if(soles.Expected(1,k/3,k%3)!=expected[k])
                throw new Exception("Henüz havadaki ayağın konumu tahmini değiştirdi");
            sample(false);
            double error=Enumerable.Range(0,12).Average(k=>Math.Abs(expected[k]-2*soles.Signal(1,k/3,k%3)));
            var time=DateTime.UtcNow;var inputs=new CareSignals();
            Func<bool,string> read=fresh=>CareReading.Read(bird,time,inputs,fresh,false,time,0,false,false,time,0).FootDetail;
            for(int i=0;i<50;i++){soles.Observe(bird,m);read(true);}
            Check(error>0&&Near(error,soles.RecentError(bird.ObservationTime).Value)&&memory.Transfers==2&&
                read(true).Contains("tahmin hatası")&&!read(false).Contains("tahmin hatası"),
                "Kalkışta sabitlenen tahmin tek kez puanlanıyor, tekrar çizim ve panel okuması yeni kanıt yaratmıyor");
            sample(true);bird.Room.Blocked=true;sample(true);bird.Room.Blocked=false;sample(false);
            sample(true);bird.Fraction+=.2;sample(false);
            sample(true);bird.Fraction-=.08;sample(false);
            sample(true);m.Feet[0].Load=0;bird.Fraction+=.02;soles.Observe(bird,m);sample(false);
            Check(memory.Transfers==2&&memory.Sequences.Sum(s=>s.Samples)==2&&!soles.RecentError(bird.ObservationTime).HasValue,
                "Engel, örnekleme boşluğu, geri giden saat ve iki ayağın ayrılması yarım basınç çiftini iptal ediyor");

            var store=new Store(dir);
            var persist=Fresh();var travel=persist.Mind.Travel;
            travel.Grips=slow.Mind.Travel.Grips;
            persist.Attention.Soles.Observe(persist,m);persist.Fraction=.04;
            m.Feet[0].Load=1;m.Feet[1].Load=0;m.Feet[1].Lift=.09;m.Feet[1].Grip=0;
            persist.Attention.Soles.Observe(persist,m);
            if(!persist.Attention.Soles.Expected(1,0,0).HasValue)throw new Exception("Kayıttan önce tahmin eksik");
            store.Save(persist);var saved=Store.Read(store.FileName);
            Check(saved.Mind.Travel.Grips[0].Weights.SequenceEqual(travel.Grips[0].Weights)&&
                saved.Mind.Travel.Grips[1].CueVariance.SequenceEqual(travel.Grips[1].CueVariance)&&
                saved.Mind.Travel.Grips[1].Transfers==steps&&!saved.Attention.Soles.Expected(1,0,0).HasValue,
                "Kalıcı basınç bağlantıları korunuyor, oturumdaki havada kalmış tahmin geri yüklenmiyor");
            var xml=XDocument.Load(store.FileName);
            Check(SameGripSequences(travel.Grips[0],saved.Mind.Travel.Grips[0])&&
                SameGripSequences(travel.Grips[1],saved.Mind.Travel.Grips[1]),
                "Kalıcı basınç çiftleri, sonuçları ve karşılaştırma hataları yeni oturumda korunuyor");
            GripFieldPersistence(travel.Grips[0],saved.Mind.Travel.Grips[0],xml,dir);
            xml.Root.Element("Mind").Element("Travel").Element("Grips").Remove();
            string path=Path.Combine(dir,"onceki.xml");xml.Save(path);
            var old=Store.Read(path);
            Check(old.Mind.Travel.Grips.All(x=>x.Transfers==0)&&old.Id==persist.Id,
                "Eski kayda geçmişte yaşanmamış bir basınç deneyimi eklenmiyor");
            saved.Mind.Travel.Grips[1].Weights[0]=double.NaN;
            old.Mind.Travel.Grips[0].CueVariance=new double[11];
            Check(!saved.Mind.Travel.Valid()&&!old.Mind.Travel.Valid(),"Geçersiz basınç bağlantısı ve eksik kanal reddediliyor");
        }
    }
}
