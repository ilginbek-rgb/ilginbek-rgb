using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double TimingEncounter(SensoryCircuit c,int first,int second,int target,double span,
            int hz=50,bool duplicate=false,double delay=.4){
            int start=2*hz/5,following=start+(int)Math.Round(span*hz),outcome=following+(int)Math.Round(delay*hz);
            var trace=new SensoryTrace();double score=0;
            for(int i=0;i<=outcome+hz/5;i++){
                double now=i/(double)hz;
                int active=(i==start?1<<first:0)|(i==following?1<<second:0)|(i==outcome?1<<target:0);
                if(i==outcome)score=trace.Prediction(target,now);
                trace.Sample(c,now,active,1);
                if(duplicate)trace.Sample(c,now,active,1);
            }
            return score;
        }

        static double[] TimingState(SensoryCircuit c){
            var traces=c.Paths.Select(p=>p.Timing).Concat(c.Joint.Paths.Select(p=>p.Timing));
            return traces.Where(t=>t!=null).SelectMany(t=>new[]{t.Mass,t.Evidence,t.Squares,t.Advantage,
                t.Second,t.Cost}.Concat(t.Destination)).ToArray();
        }

        static void TimingBandChecks(SensoryCircuit trained,int bits){
            const int width=SensoryCircuit.Channels;
            var trial=new TimingTrial();
            foreach(bool grouped in new[]{true,false})foreach(int offset in new[]{0,width}){
                double last=0;
                foreach(double p in new[]{0,1e-14,1e-10,1e-6,.01,.1,.19,.2,.21,.3,.4}){
                    var forecast=new double[2*width];
                    forecast[HeadCue+offset]=p;forecast[BeakCue+offset]=.4-p;
                    forecast[HeadCue+width-offset]=.3;
                    if(grouped)trial.Group(trained,bits,.08,trained.Joint.Find(bits),forecast);
                    else trial.Ordered(trained,FaceCue,NearCue,.12,forecast);
                    double mapped=forecast[HeadCue+offset];
                    if(!(mapped>=last&&mapped<=2*p+1e-15&&forecast[BeakCue+offset]>=0&&
                        Near(mapped+forecast[BeakCue+offset],.4)&&Near(forecast[HeadCue+width-offset],.3)&&
                        Near(forecast.Sum(),.7))||p==.2&&mapped<=p)
                        throw new Exception("Desteksiz zaman aktarımı");
                    last=mapped;
                }
            }
            Check(true,"İki yönde de zayıf iz kendi zaman diliminde sınırlı kalıyor, desteklenen aktarım ve sessizlik korunuyor");

            // The early forecast differs, the late one need not. Only the
            // fraction of an actual pulse in a differing band can compare.
            Func<double,bool,int,TimingLink> compare=(lag,both,target)=>{
                var path=new JointPath{Mask=bits,Trials=20,Timing=new TimingLink{Mass=1}};
                path.Timing.Destination[HeadCue]=1;
                var forecast=new double[2*width];
                forecast[HeadCue]=forecast[BeakCue]=.25;
                forecast[HeadCue+width]=both?.25:.5;
                forecast[BeakCue+width]=both?.25:0;
                trial.Group(trained,bits,.1,path,forecast);
                Array.Clear(forecast,0,forecast.Length);
                trial.Complete(ref path.Timing,new SensoryPulse(target,lag),.17);
                if(!path.Timing.Valid(21))throw new Exception("Zaman karşılaştırma kaydı");
                return path.Timing;
            };
            var early=compare(.4,false,HeadCue);var late=compare(1.8,false,HeadCue);
            var middle=compare(1.25,true,HeadCue);var contrary=compare(1.25,true,BeakCue);
            Check(early.Advantage>0&&late.Evidence==0&&late.Revision!=null&&
                Near(middle.Evidence,2*early.Evidence)&&middle.Evidence<=.17&&
                Near(middle.Squares,middle.Evidence*middle.Evidence)&&Near(middle.Advantage,2*early.Advantage)&&
                contrary.Advantage<0&&Near(contrary.Evidence,middle.Evidence),
                "Geç duyum erken tahmini doğrulamıyor, iki dilime yayılan duyum tek karşılaştırma sağlıyor");

            foreach(bool grouped in new[]{true,false})foreach(bool lateHead in new[]{true,false}){
                var c=new SensoryCircuit();double span=grouped?.08:.12,alternative=grouped?.12:.08;
                double regular=lateHead?1.8:.4,rare=lateHead?.4:1.8,expected=0;
                for(int i=0;i<101;i++){
                    TimingEncounter(c,FaceCue,NearCue,HeadCue,alternative,delay:regular);
                    TimingEncounter(c,SoundCue,NearCue,BeakCue,span,delay:rare);
                    expected=TimingEncounter(c,FaceCue,NearCue,HeadCue,span,delay:i==0?rare:regular);
                }
                var link=grouped?c.Joint.Find(bits).Timing:c.Find(FaceCue,NearCue).Timing;
                if(link.Evidence!=0||expected<.75||!c.Valid())throw new Exception("Zamanlar arası yanlış kanıt");
                double faded=TimingEncounter(c,FaceCue,NearCue,HeadCue,span,delay:rare);
                if(!(faded>=0&&faded<1e-6&&link.Evidence>0&&c.Valid()))
                    throw new Exception("Eski duyum izi veya yeni karşılaştırma");
            }
            Check(true,"İlk temastan sonra diğer gecikmedeki 100 tekrar eski izi büyütmüyor, yeni temas yeniden karşılaştırılabiliyor");
        }

        static void TimingLinkChecks(string dir){
            TimingRevisionChecks(Path.Combine(dir,"duzeltme"));
            var c=new SensoryCircuit();
            TimingEncounter(c,FaceCue,NearCue,HeadCue,0);
            TimingEncounter(c,SoundCue,NearCue,BeakCue,.2);
            Check(c.Valid()&&c.Joint.Paths.Single().Timing==null&&c.Paths.All(p=>p.Timing==null),
                "Aynı andaki işaretlere sıra eklenmiyor, uzak işaretlerden kısa aralık geçmişi çıkmıyor");

            var bird=Fresh();var net=bird.Mind.Senses;
            double[] memory=null,ordered=null,grouped=null;
            foreach(int hz in new[]{25,50,100})foreach(bool repeat in new[]{false,true}){
                var test=memory==null?net:new SensoryCircuit();
                for(int j=0;j<320;j++){
                    bool face=j%2==0;
                    TimingEncounter(test,face?FaceCue:SoundCue,NearCue,face?HeadCue:BeakCue,
                        j%4<2?.08:.12,hz,repeat);
                }
                if(!test.Valid()||test.Joint.Paths.Sum(p=>p.Trials)!=160||test.Find(-1,NearCue).Trials!=160)
                    throw new Exception("Tek başlangıç iki fırsat oluşturdu");
                if(memory==null){
                    memory=TimingState(test);ordered=SensoryWeights(test);grouped=JointSnapshot(test);
                }else if(!memory.SequenceEqual(TimingState(test))||!ordered.SequenceEqual(SensoryWeights(test))||
                    !grouped.SequenceEqual(JointSnapshot(test)))throw new Exception("Kare sayısı zaman aktarımını değiştirdi");
            }
            int bits=(1<<FaceCue)|(1<<NearCue);
            var row=net.Joint.Find(bits);
            Check(memory.Length==4*(6+SensoryCircuit.Channels)&&row.Timing.Influence>0&&
                net.Find(FaceCue,NearCue).Timing.Influence>0,
                "25, 50 ve 100 Hz ile yinelenen damgalarda her deneyim yalnız kendi zaman yoluna yazılıyor");

            var trial=new TimingTrial();int width=SensoryCircuit.Channels;
            var forecast=new double[2*width];
            forecast[HeadCue]=.2;forecast[BeakCue]=.2;forecast[HeadCue+width]=.1;forecast[BeakCue+width]=.2;
            var before=(double[])forecast.Clone();
            trial.Group(net,bits,.08,row,forecast);
            Check(forecast[HeadCue]>.2&&Near(forecast.Take(width).Sum(),.4)&&Near(forecast.Skip(width).Sum(),.3)&&
                forecast.Where((x,i)=>before[i]==0).All(x=>x==0)&&memory.SequenceEqual(TimingState(net)),
                "Önceki kanıt bölge dağılımını değiştirirken iki gecikmenin toplamları, sessizlik ve bellek korunuyor");

            TimingBandChecks(net,bits);
            var revision=RevisionState(net);
            foreach(string kind in new[]{"drop","ambiguous","self","gap","zero","reset"}){
                var s=new SensoryTrace();s.Sample(net,.1,0,1);s.Sample(net,.4,1<<FaceCue,1);
                s.Sample(net,.48,1<<NearCue,1);s.Sample(net,.6,0,1);
                if(kind=="self")s.OwnVoice(.65);
                if(kind=="drop")s.Clear();
                if(kind=="reset")s.Sample(net,.3,0,1);
                double at=kind=="gap"?1.2:.81;
                int mask=(1<<HeadCue)|(kind=="ambiguous"?1<<BeakCue:0);
                s.Sample(net,at,mask,kind=="zero"?0:1);s.Sample(net,at+.15,0,1);
                if(!memory.SequenceEqual(TimingState(net))||!revision.SequenceEqual(RevisionState(net)))
                    throw new Exception("Eksik zaman denemesi "+kind);
            }
            Check(true,"Algı kaybı, çoklu sonuç, kendi sesi, kesinti ve saat dönüşü zaman aktarımını doğrulamıyor");

            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Senses;
            Check(copy.Valid()&&memory.SequenceEqual(TimingState(copy)),
                "Yalnız tamamlanmış yakın zaman karşılaştırmaları kayıt dönüşünde korunuyor");
            TimingReversal(store.FileName);
            var doc=XDocument.Load(store.FileName);doc.Descendants("Timing").Remove();doc.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Senses;
            Check(old.Valid()&&TimingState(old).Length==0&&ordered.SequenceEqual(SensoryWeights(old))&&
                grouped.SequenceEqual(JointSnapshot(old)),"Eski kayıttaki sonuçlardan yakın zaman geçmişi uydurulmuyor");

            for(int i=0;i<80;i++)TimingEncounter(copy,NearCue,FaceCue,BeakCue,.12);
            forecast=(double[])before.Clone();
            trial.Group(copy,bits,.08,copy.Joint.Find(bits),forecast);
            Check(copy.Valid()&&forecast.SequenceEqual(before),
                "İki sıralama zıt sonuç verirse birleşik başlangıca bir sıra yakıştırılmıyor");

            var link=copy.Joint.Find(bits).Timing;
            double mass=link.Mass;link.Mass=.001;bool bad=!copy.Valid();link.Mass=mass;
            double squares=link.Squares;link.Squares=0;bad&=!copy.Valid();link.Squares=squares;
            copy.Find(-1,NearCue).Timing=link;bad&=!copy.Valid();copy.Find(-1,NearCue).Timing=null;
            link.Destination[0]=double.NaN;bad&=!copy.Valid();link.Destination=new double[1];
            Check(bad&&!copy.Valid(),"Kanıtsız hata geçmişi, tek işarette aktarım ve bozuk dağılımlar reddediliyor");
            TimingSwitchChecks();
        }

        static void TimingReversal(string file){
            int bits=(1<<FaceCue)|(1<<NearCue);
            foreach(bool group in new[]{true,false}){
                var c=Store.Read(file).Mind.Senses;
                var joint=c.Joint.Find(bits).Timing;
                var pair=c.Find(FaceCue,NearCue).Timing;
                var link=group?joint:pair;
                var reference=group?pair:joint;
                double initial=link.Influence,unchanged=reference.Influence,low=initial;
                double interval=group?.08:.12;
                for(int i=0;i<240;i++){
                    TimingEncounter(c,SoundCue,NearCue,BeakCue,interval);
                    TimingEncounter(c,FaceCue,NearCue,i<32?BeakCue:HeadCue,interval);
                    if(i==31)low=link.Influence;
                }
                if(initial<=0||low!=0||link.Influence<=.5||unchanged!=reference.Influence||!c.Valid())
                    throw new Exception("Aralıklar arası kanıt yanlış yola yazıldı veya yenilenmedi");
            }
            Check(true,"İki yönde de çelişkili sonuçlar eski aktarımı söndürüyor, yeni başarılar yeniden destek sağlıyor");
        }

        static void TimingSwitchChecks(){
            foreach(bool shortFirst in new[]{true,false}){
                double sum=0,control=0;
                for(int seed=1;seed<=24;seed++){
                    var c=new SensoryCircuit();var other=new SensoryCircuit();var rng=new Random(2719*seed);
                    for(int j=0;j<200;j++){
                        bool face=rng.Next(2)==0;
                        int first=face?FaceCue:SoundCue,target=face?HeadCue:BeakCue;
                        double span=(j<160)==shortFirst?.08:.12;
                        if(j==160){
                            // Withhold only the earlier interval's local evidence.
                            if(shortFirst)foreach(var p in other.Joint.Paths)p.Timing=null;
                            else foreach(var p in other.Paths)p.Timing=null;
                        }
                        double a=TimingEncounter(c,first,NearCue,target,span);
                        double b=TimingEncounter(other,first,NearCue,target,span);
                        if(j>=160){sum+=a;control+=b;}
                        if(j==160&&a!=b)throw new Exception("İlk fırsatta sınanmamış aktarım");
                    }
                    if(!c.Valid()||!other.Valid()||!SensoryWeights(c).SequenceEqual(SensoryWeights(other))||
                        !JointSnapshot(c).SequenceEqual(JointSnapshot(other)))throw new Exception("Diğer yola veri yazıldı");
                }
                Console.WriteLine("    Aralık · {0} ms · {1:F6} → {2:F6}",shortFirst?"80 → 120":"120 → 80",control/960,sum/960);
                Check(sum>control+.01*960,"Yeni aralıkta eşleşme sınandıktan sonra ilk 40 tahmin iyileşiyor");
            }
        }
    }
}
