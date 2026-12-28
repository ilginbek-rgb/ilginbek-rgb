using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static readonly int[] LandingRates={16,25,30,50,60,90,120,240};
        static void LandingTouchChecks(string dir){
            int measured=0,missed=0,closed=0,slow=0;
            foreach(int hz in LandingRates)foreach(int duration in new[]{1,2})for(int shift=0;shift<20;shift++){
                var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;var travel=b.Mind.Travel;
                ProbeLanding(b,Place.Yemlik,Place.Suluk,.55,21,m);b.Duration=duration;
                var decision=b.Mind.Intention;var command=travel.Motor.Pending;int seed=b.Seed;
                // Independent render at the first full grip, before correction.
                // Do not feed this reference to the bird's contact history.
                PoseAt(b,FlightPath.Contact+FlightPath.GraspInterval);
                var reference=new BirdMotion();reference.Sample(b,b.ObservationTime,false);
                var actual=new double[12];var foot=reference.Feet[0];
                PlantarSense.ReadPads(foot,actual,0);
                bool saw=false;
                for(int n=0;n<=hz*duration+1;n++){
                    double phase=Math.Min(1,(n+shift*.05)/hz/duration);
                    if(phase<.7)continue;
                    PoseAt(b,phase);m.Sample(b,b.ObservationTime,false);
                    var left=m.Feet[0];
                    if(left.Lift==0&&left.Load>.01&&left.Grip>=.2&&left.Grip<=.95)saw=true;
                    soles.Observe(b,m);soles.Observe(b,m);
                }
                if(travel.Touchdowns.Sum(g=>g.Contacts)!=(saw?1:0)||travel.Grips.Any(g=>g.Transfers!=0)||
                    travel.Motor.Pending!=command||travel.Motor.Landings!=0||decision!=b.Mind.Intention||b.Seed!=seed||
                    soles.Landing.RecentError(b.ObservationTime).HasValue||!travel.Valid())
                    throw new Exception("İlk inişte fazladan adım veya eksik temas · "+hz+" Hz · "+shift);
                if(saw)measured++;else missed++;
                var map=travel.Touchdowns[0];
                if(map.Pressure!=null){
                    if(!saw||map.Closures!=1||map.Pressure.Closures!=1||
                        Enumerable.Range(0,12).Any(i=>Math.Abs(map.Pressure.Mean[i]-actual[i]/foot.Load)>1e-9))
                        throw new Exception("İlk kavrayışın basıncı farklı · "+hz+" Hz · "+shift);
                    closed++;if(hz==16)slow++;
                }
            }
            Check(measured>=300&&missed>0,"320 inişte fazladan adım yok · "+measured+" ilk temas, "+missed+" eksik örnek");
            Check(closed>=300&&slow>=30&&closed<measured,
                "İlk tam tutuşta 12 basınç doğrudan ölçümle eşleşiyor · "+closed+" iniş, 16 Hz'de "+slow);
            ContactClockChecks();
            LandingContinuity(dir);
            NewLandingPairs();
            LandingUpdateChecks(dir);
            LandingPressureChecks(Path.Combine(dir,"ilk-kavrayis"));
        }

        static void ContactClockChecks(){
            // Both the late partial grip and the first full closure occur
            // between the two frames at .90 and .962. At .962 the leading
            // sole is already unloaded. Only the second still bears weight.
            int count=0;
            Action<bool,bool,Action<Bird,BirdMotion>> run=(remote,expected,change)=>{
                var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;var travel=b.Mind.Travel;
                ProbeLanding(b,Place.Yemlik,Place.Suluk,.55,21,m);b.Duration=1;b.Room.Abroad=remote;
                var map=travel.Touchdowns[0];
                foreach(double phase in new[]{.81,.90,.962,.98,1.0}){
                    PoseAt(b,phase);m.Sample(b,b.ObservationTime,false);
                    if(remote)foreach(var f in m.Feet){
                        f.RemoteWeight=1;f.RemoteLeft=-3;f.RemoteRight=3;f.RemoteRadius=.08;
                    }
                    if(phase==.962)change(b,m);
                    for(int i=0;i<5;i++)soles.Observe(b,m);
                    if(phase==.962&&(soles.BearingDigits(0)!=0||map.Contacts!=0||map.Pressure!=null))
                        throw new Exception("Ara ölçüm güncel basıncı veya iniş sayısını değiştirdi");
                    b.Paused=b.Room.Blocked=false;
                }
                if(map.Closures!=(expected?1:0)||(map.Pressure!=null)!=expected||!map.Valid()||
                    travel.Grips.Any(g=>g.Transfers!=0)||travel.Motor.Landings!=0)
                    throw new Exception("Kesintili yük aktarımı · "+count);
                count++;
            };
            run(false,true,(b,m)=>{});
            run(true,false,(b,m)=>{});
            run(false,false,(b,m)=>b.Mind.Travel.Motor.Deflected(b,.92));
            run(false,false,(b,m)=>b.Mind.Travel.Motor.Launch(b));
            run(false,false,(b,m)=>b.Room.Blocked=true);
            run(false,false,(b,m)=>b.Paused=true);
            run(false,false,(b,m)=>b.Time++);
            run(false,false,(b,m)=>m.Feet[0].X+=.06);
            run(false,false,(b,m)=>m.Feet[1].X+=.06);
            run(false,false,(b,m)=>m.Feet[0].InwardRoom+=.01);
            run(false,false,(b,m)=>m.Feet[0].Lift+=.02);
            run(false,false,(b,m)=>m.Progress-=.002);
            Check(count==12,"12 geçişte yalnız sabit yerel dal ve kesintisiz uçuş aynı tutuşu tamamlıyor");
        }

        static void LandingContinuity(string dir){
            var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;
            ProbeLanding(b,Place.Yemlik,Place.Suluk,.55,21,m);b.Duration=1;
            var map=b.Mind.Travel.Touchdowns[0];
            Action<double> sample=p=>{PoseAt(b,p);m.Sample(b,b.ObservationTime,false);soles.Observe(b,m);};
            sample(.83);sample(.90);sample(.92);sample(.94);sample(.96);sample(.98);sample(1);
            Check(map.Contacts==1&&map.Closures==1,"Parmaklar kapanırken birden fazla ölçüm tek bir iniş oluşturuyor");
            sample(.83);sample(.90);
            var before=Enumerable.Range(0,24).Select(i=>soles.Landing.Expected(i).Value).ToArray();
            sample(.92);sample(.94);
            if(!before.SequenceEqual(Enumerable.Range(0,24).Select(i=>soles.Landing.Expected(i).Value)))
                throw new Exception("Temas sonrası bilgi ilk tahmini değiştirdi");
            sample(.96);sample(.98);sample(1);
            var now=DateTime.UtcNow;
            Func<bool,string> read=fresh=>CareReading.Read(b,now,new CareSignals(),fresh,false,now,0,false,false,now,0).FootDetail;
            Check(map.Contacts==2&&Near(soles.Landing.RecentError(b.ObservationTime).Value,0)&&
                read(true).Contains("Son inişte")&&!read(false).Contains("Son inişte")&&
                !soles.Landing.RecentError(b.ObservationTime+3.01).HasValue,
                "Önceden sabitlenen 24 basınç değeri bir kez puanlanıyor, panelde yalnız güncel hata gösteriliyor");
            sample(.83);sample(.90);b.Room.Blocked=true;sample(.92);b.Room.Blocked=false;sample(1);
            sample(.83);sample(.90);b.Paused=true;sample(.92);b.Paused=false;sample(1);
            sample(.83);sample(.90);b.Fraction+=.02;b.Time++;soles.Observe(b,m);sample(1);
            sample(.83);sample(.95);sample(.99);sample(1);
            Check(map.Contacts==2,"Engel, duraklama, zaman boşluğu ve kaçan ilk temas düzeltme tutuşundan öğrenilmiyor");
            var store=new Store(dir);var save=Fresh();store.Save(save);
            var older=Store.Read(store.FileName);
            Check(older.Mind.Travel.Touchdowns.All(x=>x.Contacts==0),"Eski kayıt iniş verisi olmadan açılabiliyor");
            save.Mind.Travel.Touchdowns[0]=map;
            store.Save(save);var restored=Store.Read(store.FileName);
            var loaded=restored.Mind.Travel.Touchdowns[0];
            Check(loaded.Contacts==2&&loaded.Sensitivity.SequenceEqual(map.Sensitivity)&&
                loaded.Fields.Single().Settled.SequenceEqual(map.Fields.Single().Settled)&&
                !restored.Attention.Soles.Landing.Expected(0).HasValue,"İniş belleği korunuyor, geçici temas geri yüklenmiyor");
            loaded.Closures=3;bool invalid=!restored.Mind.Travel.Valid();
            loaded.Closures=2;loaded.Fields[0].Settled[1]=double.NaN;
            Check(invalid&&!restored.Mind.Travel.Valid(),"Geçersiz basınç ve gerçek temas sayısını aşan kapanışlar reddediliyor");
        }

        static void NewLandingPairs(){
            var rng=new Random(62421);var b=Fresh();var m=new BirdMotion();var travel=b.Mind.Travel;
            var soles=b.Attention.Soles;var mean=new double[24];
            int count=0,predicted=0;long trained=0;double reference=0,error=0;
            for(int n=0;n<380;n++){
                int hz=LandingRates[n%LandingRates.Length];
                double start=.08+.84*rng.NextDouble(),end=.08+.84*rng.NextDouble();
                if(Math.Abs(end-start)<.15)start=end<.5?.92:.08;
                travel.RestGrip=start;travel.GoalGrip=end;
                b.Action=Act.Ucuyor;b.Station=Place.Yemlik;b.Target=Place.Suluk;
                b.Duration=FlightMotor.ResidentSeconds(Math.Abs(end-start));b.Fatigue=rng.NextDouble();
                travel.Motor.Launch(b);
                double shift=rng.NextDouble();double[] expected=null;
                soles.Clear();
                for(int k=0;k<=hz*b.Duration+1;k++){
                    double phase=Math.Min(1,(k+shift)/hz/b.Duration);if(phase<.74)continue;
                    PoseAt(b,phase);m.Sample(b,b.ObservationTime,end<start);
                    bool settled=m.Feet.All(f=>f.Lift==0&&f.Load>=.001&&f.Grip>=1-1e-8);
                    // Keep the learned map frozen during evaluation. Route only
                    // the terminal update into a disposable map.
                    var maps=travel.Touchdowns;
                    if(n>=220&&settled)travel.Touchdowns=new[]{new LandingTouch(),new LandingTouch()};
                    soles.Observe(b,m);
                    travel.Touchdowns=maps;
                    if(expected==null&&soles.Landing.Expected(0).HasValue)
                        expected=Enumerable.Range(0,24).Select(j=>soles.Landing.Expected(j).Value).ToArray();
                    if(!settled)continue;
                    if(n<220)trained=maps[0].Contacts;
                    else{count++;if(expected!=null)predicted++;}
                    for(int j=0;j<24;j++){
                        double actual=soles.Signal(j/12,j/3%4,j%3)/m.Feet[j/12].Load;
                        if(n<220)mean[j]+=actual/220;
                        else{
                            reference+=Math.Abs(mean[j]-actual)/24;
                            error+=Math.Abs((expected==null?mean[j]:expected[j])-actual)/24;
                        }
                    }
                    break;
                }
            }
            Console.WriteLine("    İnişler · {0} öğrenildi, {1}/{2} tahmin · ortalama {3:F6}, dokunma {4:F6}",
                trained,predicted,count,reference/count,error/count);
            Check(count==160&&predicted>120&&error<.6*reference&&travel.Touchdowns[0].Contacts==trained&&travel.Valid(),
                "Yeni inişlerde ilk basınç örüntüsü iki ayağın oturmuş basıncını genel ortalamadan daha iyi öngörüyor");
        }
    }
}
