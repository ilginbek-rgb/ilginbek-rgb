using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Two independent soles on a finite cylinder. Only the free end
        // beyond the trailing palm changes. No target, route or visual cue.
        sealed class ClosingRig
        {
            internal readonly Bird State=Fresh();
            internal readonly BirdMotion Pose=new BirdMotion();
            internal readonly int First;
            internal LandingTouch Map {get{return State.Mind.Travel.Touchdowns[First];}}
            internal LandingTrace Trace {get{return State.Attention.Soles.Landing;}}
            internal double Now {get{return State.ObservationTime;}}
            internal long Pairs {get{return Map.Fields.Sum(f=>f.Update==null?0:f.Update.Pairs);}}
            double elapsed;
            internal ClosingRig(int first){
                First=first;State.Room.Abroad=true;
                foreach(var f in Pose.Feet){
                    f.X=f.RightSide?.105:-.105;f.RemoteWeight=1;f.RemoteRadius=.085;
                }
            }
            internal void Edge(double room){
                foreach(var f in Pose.Feet){
                    f.RemoteLeft=First==0?-1:-.105-room;
                    f.RemoteRight=First==0?.105+room:1;
                }
            }
            internal void Read(double a,double z,int hz=50){
                var leading=Pose.Feet[First];var other=Pose.Feet[1-First];
                leading.Grip=a;leading.Lift=a>0?0:.1;leading.Load=a*(1-.5*z);
                other.Grip=z;other.Lift=z>0?0:.1;other.Load=.5*a*z;
                elapsed+=1.0/hz;
                State.Time=120+(int)elapsed;State.Fraction=elapsed-(int)elapsed;
                State.Attention.Soles.Observe(State,Pose);
            }
        }

        static void LandingUpdateChecks(string dir){
            PadConfidenceChecks(System.IO.Path.Combine(dir,"basinc-guveni"));
            SoleBoundaryChecks();
            FlexionEvidenceChecks();
            for(int side=0;side<2;side++){
                TrailingFlexionChecks(System.IO.Path.Combine(dir,"ikinci-ayak-"+side),side);
                SecondContactContinuity(side);
                AssessSecondFoot(side,false);
                AssessSecondFoot(side,true);
            }
            var r=new ClosingRig(0);var b=r.State;var t=r.Trace;
            var seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;
            var target=b.Target;var motor=b.Mind.Travel.Motor;var pending=motor.Pending;
            for(int i=0;i<80;i++){
                r.Edge(i%2==0?.002:.070);r.Read(0,0);r.Read(.35,0);
                r.Read(.7,.3);r.Read(.92,.67);r.Read(1,1);
            }
            long pairs=r.Pairs;
            r.Edge(.01);r.Read(0,0);r.Read(.35,0);
            var early=Enumerable.Range(0,24).Select(j=>t.Expected(j).Value).ToArray();
            bool unavailable=!t.Revised(0).HasValue;
            r.Read(.71,.34);
            var revised=Enumerable.Range(0,24).Select(j=>t.Revised(j).Value).ToArray();
            for(int i=0;i<64;i++)b.Attention.Soles.Observe(b,r.Pose);
            r.Read(.96,.75);
            Check(unavailable&&early.Take(12).SequenceEqual(revised.Take(12))&&!early.SequenceEqual(revised)&&
                Enumerable.Range(0,24).All(j=>t.Revised(j)==revised[j]&&t.Expected(j)==early[j])&&
                r.Pairs==pairs&&!t.RevisedError(r.Now).HasValue,
                "İkinci temas ilk tahmini koruyor ve yalnız sonradan değen ayağın beklentisini bir kez yeniliyor");
            r.Read(1,1);r.Read(1,1);
            double loss=Enumerable.Range(0,24).Average(j=>Math.Abs(revised[j]-2*b.Attention.Soles.Signal(j/12,j/3%4,j%3)));
            var now=DateTime.UtcNow;
            Func<bool,string> read=fresh=>CareReading.Read(b,now,new CareSignals(),fresh,false,now,0,false,false,now,0).FootDetail;
            Check(r.Pairs==pairs+1&&Near(t.RevisedError(r.Now).Value,loss)&&!t.Revised(0).HasValue&&
                !t.RevisedError(r.Now+3.01).HasValue&&read(true).Contains("İkinci ayağın")&&!read(false).Contains("İkinci ayağın"),
                "İki tahmin son yükte ayrı puanlanıyor, ikinci ölçüm yalnız güncel panelde gösteriliyor");
            pairs=r.Pairs;
            r.Read(0,0);r.Read(.35,0);r.Read(.74,.12);r.Read(.88,0);r.Read(.94,.4);r.Read(1,1);
            r.Read(0,0);r.Read(.35,0);r.Read(.98,1);r.Read(.99,.48);r.Read(1,1);
            r.Read(0,0);r.Read(.35,.25);r.Read(.80,.45);r.Read(1,1);
            r.Read(0,0);r.Read(.35,0);r.Read(.80,.45);b.Room.Blocked=true;r.Read(.92,.61);
            b.Room.Blocked=false;r.Read(1,1);
            Check(r.Pairs==pairs&&!t.RevisedError(r.Now).HasValue&&r.Map.Contacts==84&&
                b.Mind.Travel.Grips.All(g=>g.Transfers==0)&&seed==b.Seed&&decision==b.Mind.Intention&&
                target==b.Target&&action==b.Action&&motor.Pending==pending&&motor.Landings==0,
                "Kesilen, eşzamanlı veya kaçırılan temas yeniden kavramadan öğrenilmiyor, hareket kararı korunuyor");

            var store=new Store(dir);var save=Fresh();
            save.Mind.Travel.Touchdowns[0]=r.Map;
            store.Save(save);var restored=Store.Read(store.FileName);
            var field=restored.Mind.Travel.Touchdowns[0].Fields.Single();
            var update=field.Update;
            Check(restored.Mind.Travel.Valid()&&update.Pairs==pairs&&update.Links.SequenceEqual(r.Map.Fields.Single().Update.Links)&&
                !restored.Attention.Soles.Landing.Revised(0).HasValue&&!restored.Attention.Soles.Landing.RevisedError(0).HasValue,
                "İkinci temasın öğrenilmiş bağlantıları korunuyor, geçici beklenti geri yüklenmiyor");
            update.Pairs=field.Samples;bool invalid=!restored.Mind.Travel.Valid();update.Pairs=pairs;
            double old=update.GainMoment;update.GainMoment=-1;invalid&=!restored.Mind.Travel.Valid();update.GainMoment=old;
            update.Links[0]=double.NaN;invalid&=!restored.Mind.Travel.Valid();field.Update=null;
            Check(invalid&&restored.Mind.Travel.Valid(),"Geçersiz ikinci temas verileri reddediliyor, önceki basınç belleği tek başına geçerli");
        }

        static void FlexionEvidenceChecks(){
            int abstained=0;
            foreach(int mode in new[]{0,1,2}){
                var fit=new TrailingFlexion();var trial=new TrailingFlexion.Trial();
                var baseline=Enumerable.Repeat(.5,12).ToArray();
                for(int n=0;n<96;n++){
                    trial.Grip=mode==0?.45:.3+.1*(n%4);
                    for(int d=0;d<4;d++)trial.Initial[d]=mode==1?.2+.3*trial.Grip:.2+.1*(n/4%3);
                    Array.Copy(baseline,trial.Previous,12);
                    fit.Predict(trial);
                    if(mode<2&&trial.Measured!=0)throw new Exception("Parmak açısı bağımsız değişmedi");
                    if(n<9&&trial.Trust.Any(x=>x!=0))throw new Exception("Erken basınç güveni");
                    fit.Learn(trial,baseline,0,baseline);
                }
                if(!fit.Valid(96)||mode<2&&fit.Scores!=null)throw new Exception("Dayanaksız bükülme puanı");
                if(mode==2){
                    Check(fit.Scores!=null&&fit.Scores.Pads.All(p=>p.Weight()==0),
                        "Aynı son basınca farklı yollarla ulaşmak yeni bir basınç avantajı sağlamıyor");
                    trial.Grip=.95;
                    for(int d=0;d<4;d++)trial.Initial[d]=1;
                    fit.Predict(trial);
                }
                if(trial.Measured==0)abstained++;
            }
            Check(abstained==3,"Sabit açı, yalnız açıyla değişen basınç ve uzak ölçümde ayrı bükülme tahmini yapılmıyor");
        }

        static void TrailingFlexionChecks(string dir,int side){
            var r=new ClosingRig(side);var b=r.State;var rng=new Random(82358+side);
            int seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
            for(int n=0;n<128;n++){
                r.Edge(rng.Next(2)==0?.002:.070);r.Read(0,0);r.Read(.35,0);
                r.Read(.70,.205+rng.NextDouble()*.65);
                for(int rep=0;rep<5;rep++)b.Attention.Soles.Observe(b,r.Pose);
                r.Read(.92,.9);r.Read(1,1);
            }
            var update=r.Map.Fields.Single().Update;var learned=update.Flexion;
            Check(learned.Count==127&&update.Pairs==127&&learned.Scores!=null&&
                learned.Scores.Pads.Any(s=>s!=null&&s.Weight()>0)&&r.Map.Valid()&&
                b.Seed==seed&&b.Mind.Intention==decision&&b.Action==action&&b.Target==goal,
                "İkinci ayağın kendi bükülme duyusu yinelenen karelerle ek deneyim veya hareket üretmiyor · "+side);

            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName).Mind.Travel.Touchdowns[side];
            var saved=copy.Fields.Single().Update.Flexion;
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Update").Elements("Flexion").Remove();
            xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Travel.Touchdowns[side];
            var older=legacy.Fields.Single().Update;
            Check(saved.Count==learned.Count&&saved.Coupling.SequenceEqual(learned.Coupling)&&
                saved.WithPressure.SequenceEqual(learned.WithPressure)&&saved.WithGrip.SequenceEqual(learned.WithGrip)&&
                older.Flexion==null&&older.Pairs==update.Pairs&&older.Links.SequenceEqual(update.Links),
                "İkinci ayak basıncı geri yükleniyor, eski bağlantılara ölçülmemiş bükülme eklenmiyor · "+side);

            var cases=new[]{new ClosingRig(side),new ClosingRig(side),new ClosingRig(side)};
            cases[0].State.Mind.Travel.Touchdowns[side]=legacy;
            cases[1].State.Mind.Travel.Touchdowns[side]=copy;
            cases[2].State.Mind.Travel.Touchdowns[side]=r.Map;
            double old=0,current=0;
            for(int i=0;i<64;i++){
                double edge=.002+.068*rng.NextDouble(),grip=.22+.54*rng.NextDouble();
                double? first=null,last=null;
                foreach(var test in cases){
                    test.Edge(edge);test.Read(0,0);test.Read(.35,0);test.Read(.70,grip);
                    var trace=test.Trace;
                    var frozen=Enumerable.Range(0,24).Select(p=>trace.Revised(p)).ToArray();
                    test.Read(.92,.89);
                    if(!Enumerable.Range(0,24).All(p=>trace.Revised(p)==frozen[p]&&
                        (p/12!=side||!frozen[p].HasValue||frozen[p]==trace.Expected(p))))
                        throw new Exception("İlk ayak veya ikinci ayağın önceki tahmini değişti");
                    // Settle without feeding the held-out outcome back to the map.
                    var travel=test.State.Mind.Travel;var maps=travel.Touchdowns;
                    travel.Touchdowns=new[]{new LandingTouch(),new LandingTouch()};
                    test.Read(1,1);travel.Touchdowns=maps;
                    double initial=trace.RecentError(test.Now).Value;
                    double error=trace.RevisedError(test.Now)??initial;
                    if(first.HasValue&&first.Value!=initial)throw new Exception("İlk basış tahmini farklı");
                    first=initial;
                    if(test==cases[0])old+=error;
                    else if(test==cases[1]){current+=error;last=error;}
                    else if(last!=error)throw new Exception("Kayıttan sonra ikinci ayak beklentisi farklı");
                }
            }
            Check(current<.6*old&&cases.All(x=>x.Pairs==127&&x.Map.Valid()),
                "64 yeni dal genişliğinde bükülme ve basınç birlikte son yük hatasını azaltıyor · "+side);

            var sums=(double[])learned.WithPressure.Clone();
            var weights=learned.Scores.Pads.Select(s=>s==null?0:s.Checks).ToArray();
            r.Edge(.01);r.Read(0,0);r.Read(.35,0);r.Read(.7,.36);r.Read(.9,.65);
            r.Pose.Feet[1-side].X+=side==0?-.04:.04;r.Read(1,1);
            Check(r.Pairs==127&&learned.Count==127&&learned.WithPressure.SequenceEqual(sums)&&
                learned.Scores.Pads.Select(s=>s==null?0:s.Checks).SequenceEqual(weights)&&
                !r.Trace.RevisedError(r.Now).HasValue&&r.Trace.RecentError(r.Now).HasValue,
                "Son anda kayan ikinci ayak bükülme bağlantısına veya puanına yazılmıyor · "+side);

            saved.Count++;bool invalid=!copy.Valid();saved.Count--;
            double value=saved.Coupling[0];saved.Coupling[0]=1;invalid&=!copy.Valid();saved.Coupling[0]=value;
            saved.WithGrip[0]=double.NaN;invalid&=!copy.Valid();
            Check(invalid,"Fazla çift, imkânsız ortak değişim ve bozuk bükülme ölçümü reddediliyor · "+side);
            cases[0].Edge(.01);cases[0].Read(0,0);cases[0].Read(.35,0);cases[0].Read(.7,.36);cases[0].Read(1,1);
            Check(legacy.Valid()&&older.Pairs==128&&older.Flexion.Count==1&&older.Flexion.Scores==null,
                "Önceki kayıt ilk yeni inişten itibaren bükülmeyi ayrı öğreniyor · "+side);
        }

        static void SecondContactContinuity(int side){
            var r=new ClosingRig(side);var b=r.State;var t=r.Trace;
            int seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;
            var target=b.Target;var motor=b.Mind.Travel.Motor;var pending=motor.Pending;
            for(int n=0;n<80;n++){
                r.Edge(n%2==0?.010:.070);r.Read(0,0);r.Read(.35,0);
                r.Read(.7,.3);r.Read(.92,.67);r.Read(1,1);
            }
            var other=r.Pose.Feet[1-side];
            double x=other.X,inward=side==0?-.04:.04;
            Action<bool,Action> trial=(continuous,during)=>{
                long pairs=r.Pairs,contacts=r.Map.Contacts,pressure=r.Map.Pressure.Closures;
                var update=r.Map.Fields.Single().Update;
                var links=(double[])update.Links.Clone();
                var losses=(double[])update.Confidence.UpdatedLoss.Clone();
                r.Edge(.01);r.Read(0,0);r.Read(.35,0);r.Read(.71,.34);
                if(!t.Revised(0).HasValue)throw new Exception("İkinci temas beklentisi oluşmadı");
                during();
                r.Read(1,1);r.Read(1,1);
                foreach(var foot in r.Pose.Feet){foot.RemoteX=0;foot.X=foot.RightSide?.105:-.105;}
                if(r.Pairs!=pairs+(continuous?1:0)||t.RevisedError(r.Now).HasValue!=continuous||
                   !continuous&&(!links.SequenceEqual(update.Links)||!losses.SequenceEqual(update.Confidence.UpdatedLoss)))
                    throw new Exception("İkinci ayak basıncı yanlış temasla eşlendi");
                if(!t.RecentError(r.Now).HasValue||r.Map.Contacts!=contacts+1||r.Map.Pressure.Closures!=pressure+1)
                    throw new Exception("İlk ayak ölçümü kayboldu");
            };
            Action lost=()=>{
                if(t.Revised(0).HasValue||!t.Expected(0).HasValue)
                    throw new Exception("Kesinti yalnızca ikinci tahmini düşürmeli");
            };
            trial(false,()=>{r.Read(.8,0);lost();r.Read(.91,.42);lost();});
            trial(false,()=>{r.Read(.8,.21);lost();});
            trial(false,()=>{other.X+=inward;r.Read(.83,.54);other.X=x;lost();});
            trial(false,()=>{r.Edge(-.16);r.Read(.83,.54);r.Edge(.070);lost();});
            // These displacements become observable only upon settling.
            trial(false,()=>{r.Read(1,.70);other.X+=inward;});
            trial(false,()=>{
                r.Read(1,.70);
                foreach(var foot in r.Pose.Feet){foot.RemoteLeft-=inward;foot.RemoteRight-=inward;}
            });
            Check(r.Pairs==79&&r.Map.Valid(),
                "İkinci ayağın yük, kavrama veya destek kaybı son karede bile eski basınca yazılmıyor · "+side);
            trial(true,()=>{
                foreach(var foot in r.Pose.Feet){
                    foot.X+=.075;foot.RemoteX+=.075;foot.RemoteLeft+=.075;foot.RemoteRight+=.075;
                }
            });
            trial(true,()=>r.Edge(.07));
            trial(true,()=>other.X+=.01);
            trial(false,()=>{r.Read(.88,1);r.Read(.94,.91);lost();});
            trial(true,()=>{});
            Check(r.Pairs==83&&r.Map.Contacts==91&&r.Map.Pressure.Closures==91&&r.Map.Valid(),
                "Birlikte kayan görüntü, tek uç düzeltmesi ve küçük yük aktarımı teması koparmıyor · "+side);
            // A nominally loaded palm with no wood beneath any pad is
            // insufficient, even after the initial pressure cue was taken.
            r.Edge(.070);r.Read(0,0);r.Read(.35,0);r.Read(.7,.3);
            foreach(var foot in r.Pose.Feet){
                if(side==0)foot.RemoteLeft=.01;else foot.RemoteRight=-.01;
            }
            r.Read(.98,.70);
            bool unsupported=b.Attention.Soles.BearingDigits(side)==0;
            r.Edge(.070);r.Read(1,1);
            Check(unsupported&&r.Pairs==84&&r.Map.Pressure.Closures==91&&r.Map.Contacts==92&&r.Map.Valid(),
                "İlk ayağın basıncı kesilirse yalnız o kavrayışın ölçümü bırakılıyor · "+side);
            Check(seed==b.Seed&&decision==b.Mind.Intention&&action==b.Action&&target==b.Target&&
                motor.Pending==pending&&motor.Landings==0&&b.Mind.Travel.Grips.All(g=>g.Transfers==0),
                "Basınç geçmişi yürüyüş, uçuş veya karar üretmiyor · "+side);
        }

        static void AssessSecondFoot(int side,bool independent){
            const int train=230,test=480;
            var r=new ClosingRig(side);var b=r.State;var travel=b.Mind.Travel;var maps=travel.Touchdowns;
            var rng=new Random(215396);double before=0,after=0;int forecasts=0,changed=0;
            long learned=0;
            for(int n=0;n<train+test;n++){
                // Train on two widths. All test widths lie between them.
                Func<double> width=()=>n<train?(rng.Next(2)==0?.002:.070):.002+rng.NextDouble()*.068;
                r.Edge(width());double shift=rng.NextDouble();
                int hz=LandingRates[n%LandingRates.Length];
                b.Attention.Soles.Clear();
                for(int i=0;i<=hz+1;i++){
                    double phase=(i+shift)/hz;if(phase<.74)continue;
                    double a=AviaryGeometry.Smooth(.865,.94,phase);
                    double z=AviaryGeometry.Smooth(.887,.962,phase);
                    if(z==1){
                        // Decouple the closing signal from the final width
                        // in the control. Never train on a scored example.
                        if(independent)r.Edge(width());
                        if(n>=train)travel.Touchdowns=new[]{new LandingTouch(),new LandingTouch()};
                    }
                    r.Read(a,z,hz);travel.Touchdowns=maps;
                    if(z==1)break;
                }
                if(n<train){learned=r.Pairs;continue;}
                var early=r.Trace.RecentError(r.Now);var updated=r.Trace.RevisedError(r.Now);
                if(!early.HasValue)continue;
                before+=early.Value;after+=updated??early.Value;
                forecasts++;if(updated.HasValue)changed++;
            }
            Console.WriteLine("    İkinci temas · {0} · bağımsız {1} · {2} çift · {3}/{4} güncelleme · {5:F6} → {6:F6}",
                side,independent,learned,changed,forecasts,before/forecasts,after/forecasts);
            Check(learned==r.Pairs&&learned>120&&forecasts>420&&travel.Valid()&&
                (independent?after>=before*.95&&after<=before*1.05:changed>240&&after<before*.80),
                (side==0?"Sol":"Sağ")+" ayak önde · "+(independent?"bağımsız ikinci ipucu belirgin kazanç sağlamıyor":
                    "yeni dal uçlarında ikinci temas son basınç hatasını azaltıyor"));
        }
    }
}
