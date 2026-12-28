using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static int JointBits(int n){
            return (1<<((n&1)==0?FaceCue:6))|(1<<((n&2)==0?SoundCue:NearCue));
        }
        static int JointTarget(int n){return n==0||n==3?HeadCue:BeakCue;}
        static SensoryTrace JointWindow(SensoryCircuit c,int n,int hz=20,bool split=false){
            int bits=JointBits(n),one=bits&-bits;
            var s=new SensoryTrace();
            for(int i=0;i<=9*hz/10;i++){
                double now=i/(double)hz;
                int active=i==hz/2?bits:0;
                if(split&&active!=0){
                    s.Sample(c,now,0,1);
                    s.Sample(c,now,one,1);
                    s.Sample(c,now,bits^one,1);
                }
                s.Sample(c,now,active,1);
                if(split)s.Sample(c,now,active,1);
            }
            return s;
        }
        static void JointHistory(SensoryCircuit c,int hz=20,bool split=false,bool mixed=false,bool reverse=false){
            for(int i=0;i<256;i++){
                int n=i%4;
                int target=mixed?((i/4)%2==0?HeadCue:BeakCue):JointTarget(reverse?n^1:n);
                var s=JointWindow(c,n,hz,split);
                s.Sample(c,1,1<<target,1);
                if(split)s.Sample(c,1,1<<target,2);
                s.Sample(c,1.1,0,1);
            }
        }
        static double[] JointSnapshot(SensoryCircuit c){
            return c.Joint.Marginal.Concat(c.Joint.Paths.OrderBy(p=>p.Mask).SelectMany(p=>
                new double[]{p.Mask,p.Trials,p.Evidence,p.WeightSquares,p.Advantage,p.Second,p.MeanPulsePower,p.ObservedQuiet,p.HistoryLoss}.Concat(p.Weights))).ToArray();
        }
        static void JointFeedbackChecks(){
            // Arm all traces before changing the network. A later update
            // may affect the next encounter, never an open prediction.
            int cases=0;
            double[] lags={.5,1.25,2.4};
            for(int prior=0;prior<lags.Length;prior++){
                var c=new SensoryCircuit();
                for(int i=0;i<320;i++)TimedJointEvent(c,i%4,JointTarget(i%4),lags[prior]);
                var open=new System.Collections.Generic.List<Action>();
                foreach(int hz in new[]{10,20,40,80})foreach(bool split in new[]{true,false})
                for(int n=0;n<4;n++)for(int k=0;k<lags.Length;k++)foreach(bool other in new[]{false,true}){
                    var s=JointWindow(c,n,hz,split);
                    double at=.5+lags[k],error=other?1:.5*Math.Abs(prior-k);
                    int target=JointTarget(other?n^1:n);
                    for(int i=10;i/10.0<at;i++)s.Sample(c,i/10.0,0,1);
                    if(Math.Abs(s.Prediction(target,at)-(1-error))>.001)throw new Exception("Ortak tahmin kayboldu");
                    open.Add(()=>{
                        if(split)s.Sample(c,at,0,1);
                        s.Sample(c,at,1<<target,1);
                        if(split)s.Sample(c,at,1<<target,1);
                        if(s.Surprise(at)!=0)throw new Exception("Yarım karede ortak tahmin sonuçlandı");
                        double end=at+.125;
                        s.Sample(c,end,0,1);
                        double expected=error*Math.Exp(-.125/5);
                        if(Math.Abs(s.Surprise(end)-expected)>.001||
                            !Near(s.Salience(0,new TouchSense(),end),s.Surprise(end)))
                            throw new Exception("Duyusal hata ilk tahminle uyuşmadı");
                        cases++;
                    });
                }
                JointHistory(c,reverse:true);
                int before=c.Joint.Paths.Sum(p=>p.Trials);
                foreach(var test in open)test();
                if(!c.Valid()||c.Paths.Count!=0||c.Joint.Paths.Sum(p=>p.Trials)!=before+open.Count||
                    c.Consequences.Any(x=>x!=0)||c.Affect.Episodes!=0)
                    throw new Exception("Tek ortak duyumdan sıralı bağ, ek kanıt veya eylem değeri doğdu");
            }
            Check(cases==576,"576 ortak duyumda gecikme ve hedef hatası ilk tahminle ölçülüyor, tekrar ve sonradan öğrenme sonucu değiştirmiyor");

            foreach(string kind in new[]{"new","one","identity","timing","stable"}){
                var c=new SensoryCircuit();
                int count=kind=="new"?0:kind=="one"?1:80;
                for(int i=0;i<count;i++)TimedJointEvent(c,0,kind=="identity"&&i%2==0?HeadCue:SoundCue,
                    kind=="timing"?(i%2==0?.75:2.4):1.25);
                var a=JointWindow(c,0);var b=JointWindow(c,0);
                for(int i=10;i<=17;i++){a.Sample(c,i*.1,0,1);b.Sample(c,i*.1,0,1);}
                a.Sample(c,1.75,1<<SoundCue,1);b.Sample(c,1.75,1<<BeakCue,1);
                a.Sample(c,1.9,0,1);b.Sample(c,1.9,0,1);
                double alert=a.Salience(.8,new TouchSense(),1.9);
                bool stable=kind=="stable";
                if(!c.Valid()||a.Surprise(1.9)>.01||
                    (stable?alert>=.45||b.Surprise(1.9)<.95:alert<.79||b.Surprise(1.9)>.01))
                    throw new Exception("Ortak tahminin gücü önceki tutarlılığı yansıtmadı · "+kind);
            }
            Check(true,"İlk karşılaşma, tek örnek ve değişken sonuçlar güvenilir ses beklentisinden ayrılıyor");

            int breaks=0;
            foreach(string kind in new[]{"mask","gap","reset","rollback","zero","ambiguous","expired","quiet"}){
                var c=new SensoryCircuit();JointHistory(c);
                var s=JointWindow(c,0);
                double at=1;
                if(kind=="mask")s.OwnVoice(.95);
                if(kind=="gap")at=1.5;
                if(kind=="reset")s.Clear();
                if(kind=="rollback")s.Sample(c,.8,0,1);
                bool expires=kind=="expired"||kind=="quiet";
                if(expires){
                    for(int i=10;i<=55;i++)s.Sample(c,i/10.0,0,1);
                    at=5.500001;
                }
                s.Sample(c,at,kind=="quiet"?0:1<<BeakCue,kind=="zero"?0:1);
                if(kind=="ambiguous")s.Sample(c,at,1<<HeadCue,1);
                s.Sample(c,at+.15,0,1);
                if(!c.Valid()||s.Surprise(at+.15)!=0||c.Joint.Find(JointBits(0)).Trials!=(expires?65:64))
                    throw new Exception("Eksik veya belirsiz ortak duyum tepki üretti · "+kind);
                breaks++;
            }
            Check(breaks==8,"Sekiz kesinti ve belirsizlikte doğrulanmış tek bir başlangıç olmadan ortak tahmin hatası doğmuyor");
        }
        static void ResolveMask(SensoryTrace trace,SensoryCircuit c,int bits,double lag,bool split=false){
            double at=.5+lag;
            for(int i=10;i/10.0<at;i++)trace.Sample(c,i/10.0,0,1);
            if(split){
                int first=bits&-bits;
                trace.Sample(c,at,0,1);
                trace.Sample(c,at,bits^first,1);
                trace.Sample(c,at,first,1);
            }
            trace.Sample(c,at,bits,1);
            trace.Sample(c,at+.15,0,1);
        }
        static void GroupStabilityChecks(string dir){
            int a=(1<<NearCue)|(1<<HeadCue),b=(1<<NearCue)|(1<<BeakCue);
            bool stable=true;
            foreach(bool varyTime in new[]{false,true})foreach(int run in new[]{10,96})
            foreach(int hz in new[]{10,20,40,80})foreach(bool split in new[]{false,true}){
                var c=new SensoryCircuit();
                for(int i=0;i<120+run;i++){
                    bool other=i<120&&i%2==1;
                    ResolveMask(JointWindow(c,0,hz,split),c,other&&!varyTime?b:a,other&&varyTime?2:.6,split);
                }
                var view=JointWindow(c,0);
                double p=view.GroupPrediction(a,1.1),lag=varyTime?2:.6;
                ResolveMask(view,c,varyTime?a:b,lag,split);
                double signal=view.Surprise(.65+lag);
                stable&=c.Valid()&&p>.9&&c.Groups.Single().Trials==121+run&&
                    (run==10?signal<.15:signal>.94);
            }
            Check(stable,"Karışık geçmişten sonra kısa bir tekrar aşırı güven oluşturmuyor, uzun tutarlı dizide güven geri geliyor");

            var net=new SensoryCircuit();
            ResolveMask(JointWindow(net,0),net,a,1.25);
            var row=net.Groups.Single();
            var cold=JointWindow(net,0);
            ResolveMask(JointWindow(net,0),net,a,1.25);
            ResolveMask(cold,net,b,1.25);
            bool frozen=row.ForecastLoss==0&&row.Trials==3;
            for(int i=0;i<60;i++)ResolveMask(JointWindow(net,0),net,a,1.25);
            var open=JointWindow(net,0);
            double power=row.Evidence;
            double prior=row.Outcomes.Where(o=>o.Mask==a).Sum(o=>o.Early+o.Late);
            double otherMass=row.Outcomes.Where(o=>o.Mask==b).Sum(o=>o.Early+o.Late);
            double rest=1-prior-otherMass;
            // Another stream has learned a different distribution before
            // this one finishes. Score only the forecast made at its start.
            for(int i=0;i<60;i++)ResolveMask(JointWindow(net,0),net,b,1.25);
            double before=row.ForecastLoss;
            ResolveMask(open,net,a,1.25,true);
            double miss=.5*((1-prior)*(1-prior)+otherMass*otherMass+rest*rest);
            const double slow=.25*.17;
            Check(frozen&&net.Valid()&&Near(row.ForecastLoss,before+slow*(power*miss-before)),
                "Güven hesabı karşılaşma başlangıcındaki tahmini ve kanıtı koruyor, ilk gözlem kendini doğrulamıyor");

            double loss=row.ForecastLoss;
            int count=row.Trials;
            var masked=JointWindow(net,0);masked.OwnVoice(.96);ResolveMask(masked,net,a,.6);
            bool complete=count==row.Trials&&row.ForecastLoss==loss;
            var quiet=JointWindow(net,0);
            for(int i=10;i<=58;i++)quiet.Sample(net,i/10.0,0,1);
            double quietLoss=row.ForecastLoss;
            ResolveMask(JointWindow(net,0),net,1<<HeadCue,.6);
            Check(complete&&net.Valid()&&row.Trials==count+2&&quietLoss>loss&&row.ForecastLoss>quietLoss,
                "Maskelenen algı güveni değiştirmiyor, tam sessizlik ve tekil sonuç birer karşılaştırma sağlıyor");

            var bird=Fresh();bird.Mind.Senses=net;
            var store=new Store(Path.Combine(dir,"duyum-guveni"));store.Save(bird);
            var restored=Store.Read(store.FileName).Mind.Senses;
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("ForecastLoss").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Senses;
            bool valid=restored.Valid()&&legacy.Valid()&&Near(restored.Groups.Single().ForecastLoss,row.ForecastLoss)&&
                legacy.Groups.Single().ForecastLoss==0&&legacy.Groups.Single().Outcomes.SequenceEqual(row.Outcomes);
            foreach(double bad in new[]{double.NaN,double.PositiveInfinity,-.001,row.Evidence+.001}){
                row.ForecastLoss=bad;valid&=!net.Valid();
            }
            Check(valid,"Birleşik tahmin kaybı kayda dönüyor, eski ağırlıklar korunuyor ve olanaksız kayıplar reddediliyor");
        }
        static void GroupTransitionChecks(string dir){
            GroupStabilityChecks(dir);
            int head=1<<HeadCue,beak=1<<BeakCue,near=1<<NearCue,wing=1<<3;
            int first=head|near,second=beak|near;
            int cases=0;
            foreach(double lag in new[]{.5,1.25,2.4})foreach(int hz in new[]{10,20,40,80})
            foreach(bool split in new[]{false,true}){
                var c=new SensoryCircuit();
                for(int i=0;i<80;i++)ResolveMask(JointWindow(c,0,hz,split),c,first,lag,split);
                var a=JointWindow(c,0);var b=JointWindow(c,0);
                double at=.5+lag;
                for(int i=10;i/10.0<at;i++){a.Sample(c,i/10.0,0,1);b.Sample(c,i/10.0,0,1);}
                for(int i=0;i<20;i++)if(a.GroupPrediction(first,at)<.999||
                    a.GroupPrediction(second,at)!=0||a.Prediction(HeadCue,at)!=0)
                    throw new Exception("Birleşik hedef tekil veya farklı bir hedef gibi okundu");
                // Reverse the learned outcome before either open trial ends.
                for(int i=0;i<80;i++)ResolveMask(JointWindow(c,0),c,second,lag);
                var next=JointWindow(c,0);
                for(int i=10;i/10.0<at;i++)next.Sample(c,i/10.0,0,1);
                if(next.GroupPrediction(second,at)<.999||next.GroupPrediction(first,at)>.001)
                    throw new Exception("Değişen birleşim öğrenilemedi");
                a.Sample(c,at,first,1);b.Sample(c,at,second,1);
                a.Sample(c,at+.15,0,1);b.Sample(c,at+.15,0,1);
                if(!c.Valid()||c.Joint!=null||c.Paths.Count!=0||c.Groups.Single().Trials!=162||
                    a.Surprise(at+.15)>.001||b.Surprise(at+.15)<.96||c.Affect.Episodes!=0||
                    c.Consequences.Any(x=>x!=0))throw new Exception("İlk grup tahmini veya tek kanıt sayısı değişti");
                cases++;
            }
            Check(cases==24,"24 dizide iki duyum grubu tek geçiş olarak öğreniliyor ve açık tahmin sonraki deneyimden korunuyor");

            var m=new SensoryCircuit();
            for(int i=0;i<120;i++)ResolveMask(JointWindow(m,0),m,i%2==0?first:beak|wing,.5);
            var view=JointWindow(m,0);
            double sum=view.GroupPrediction(first,1)+view.GroupPrediction(beak|wing,1);
            bool exact=sum>.999&&view.GroupPrediction(head|wing,1)==0&&view.GroupPrediction(second,1)==0;
            ResolveMask(view,m,head|wing,.5);
            Check(exact&&view.Surprise(1.15)<.01&&m.Valid(),"İki değişken sonuçtan hiç gözlenmeyen çapraz duyum grupları türetilmiyor");

            var mixed=new SensoryCircuit();
            for(int i=0;i<60;i++)ResolveMask(JointWindow(mixed,0),mixed,head,.5);
            for(int i=0;i<60;i++)ResolveMask(JointWindow(mixed,0),mixed,first,.5);
            var start=JointWindow(mixed,0);
            double p=start.GroupPrediction(first,1),q=start.Prediction(HeadCue,1);
            ResolveMask(start,mixed,beak,.5);
            var after=JointWindow(mixed,0);
            double remain=after.GroupPrediction(first,1);
            for(int i=10;i<=56;i++)after.Sample(mixed,i/10.0,0,1);
            Check(mixed.Valid()&&p>.999&&q<.001&&p+q<=1+1e-10&&Near(remain,p*.83)&&
                Near(JointWindow(mixed,0).GroupPrediction(first,1),remain*.83)&&mixed.Groups.Single().Trials==62,
                "Tekil ve birleşik tahminler aynı olasılık payını kullanıyor, tek sonuç ve tam sessizlik birer kez güncelleniyor");

            int broken=0;
            foreach(string cause in new[]{"gap","mask","rollback","zero","clear","horizon","cut"}){
                var c=new SensoryCircuit();var s=JointWindow(c,0);
                double t=cause=="gap"?1.5:1;
                if(cause=="mask")s.OwnVoice(.96);
                if(cause=="rollback")s.Sample(c,.8,0,1);
                if(cause=="clear")s.Clear();
                if(cause=="horizon"||cause=="cut"){
                    for(int i=10;i<55;i++)s.Sample(c,i/10.0,0,1);
                    t=5.5;
                }
                s.Sample(c,t,near,cause=="zero"?0:1);
                s.Sample(c,cause=="cut"?t+.000001:t,head,1);
                s.Sample(c,t+.15,0,1);
                if(!c.Valid()||c.Joint!=null||c.Groups.Count!=(cause=="horizon"?1:0))
                    throw new Exception("Kesinti veya süre sınırı grup kanıtını bozdu · "+cause);
                broken++;
            }
            Check(broken==7,"Yedi sınırda eksik veya kesik duyumdan grup öğrenilmiyor, son anda tamamlanan birleşim korunuyor");

            var bird=Fresh();bird.Mind.Senses=m;
            var store=new Store(Path.Combine(dir,"duyum-gruplari"));store.Save(bird);
            var restored=Store.Read(store.FileName);var net=restored.Mind.Senses;
            var row=net.Groups.Single();
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("GroupTransition").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Senses;
            bool saved=net.Valid()&&old.Valid()&&old.Groups.Count==0&&row.Trials==121&&
                row.Outcomes.SequenceEqual(m.Groups.Single().Outcomes)&&restored.Attention.Sequence.GroupPrediction(first,1)==0;
            net.Groups.Add(row);bool invalid=!net.Valid();net.Groups.RemoveAt(1);
            row.Outcomes.Add(row.Outcomes[0]);invalid&=!net.Valid();row.Outcomes.RemoveAt(row.Outcomes.Count-1);
            row.MeanPulsePower=.5;invalid&=!net.Valid();row.MeanPulsePower=1;
            row.Source=near;invalid&=!net.Valid();
            Check(saved&&invalid,"Duyum grupları kayda dönüyor, eski kayıt boş başlıyor ve tutarsız ortak ölçüler reddediliyor");
        }
        static void JointHistoryChecks(string dir){
            int head=1<<HeadCue,beak=1<<BeakCue;
            int histories=0;
            double brief=0,settled=1;
            foreach(string kind in new[]{"site","time","quiet"})
            foreach(int hz in new[]{10,20,40,80})foreach(bool split in new[]{false,true})
            foreach(int run in new[]{10,96}){
                var c=new SensoryCircuit();
                double lag=kind=="time"?.5:1.25;
                for(int i=0;i<120+run;i++){
                    var s=JointWindow(c,0,hz,split);
                    bool other=i<120&&i%2==1;
                    if(other&&kind=="quiet"){
                        for(int j=10;j<=56;j++)s.Sample(c,j/10.0,0,1);
                    }else ResolveMask(s,c,other&&kind=="site"?beak:head,other&&kind=="time"?2:lag,split);
                }
                var path=c.Joint.Paths.Single();
                var view=JointWindow(c,0,hz,split);
                if(path.Weights[HeadCue]+path.Weights[HeadCue+SensoryCircuit.Channels]<.9)
                    throw new Exception("Kısa dönemdeki dağılım kayboldu");
                double delay=kind=="time"?2:lag;
                ResolveMask(view,c,kind=="time"?head:beak,delay,split);
                double signal=view.Surprise(.65+delay);
                if(run==10)brief=Math.Max(brief,signal);else settled=Math.Min(settled,signal);
                if(!c.Valid()||path.Trials!=121+run||c.Paths.Count!=0||c.Affect.Episodes!=0||
                    c.Consequences.Any(x=>x!=0))throw new Exception("Birleşik ölçüm ek kanıt veya eylem değeri üretti");
                histories++;
            }
            Console.WriteLine("    Ortak duyumda hata sinyali, kısa tekrar en çok {0:F4}, uzun tekrar en az {1:F4}",brief,settled);
            Check(histories==48&&brief>0&&brief<.15&&settled>.94,
                "48 görsel ve işitsel dizide değişken bölge, zaman veya sessizlikten sonra güven kısa tekrarla sıçramıyor");

            // A split pulse at the crossover is still one full destination.
            // The unmeasured share of a new path carries no quiet evidence.
            var net=new SensoryCircuit();
            var cold=JointWindow(net,0);
            for(int i=0;i<12;i++)ResolveMask(JointWindow(net,0),net,head,1.25);
            var p=net.Joint.Paths.Single();
            ResolveMask(cold,net,beak,1.25);
            bool initial=Near(p.HistoryLoss,0)&&p.ObservedQuiet==0;
            var open=JointWindow(net,0);
            double front=p.Weights[HeadCue]+p.Weights[HeadCue+SensoryCircuit.Channels];
            double evidence=p.Evidence;
            for(int i=0;i<20;i++)ResolveMask(JointWindow(net,0),net,beak,1.25);
            double loss=p.HistoryLoss;
            ResolveMask(open,net,beak,1.25,true);
            const double slow=.25*.17;
            Check(initial&&net.Valid()&&Near(p.HistoryLoss,loss+slow*(evidence*front*front-loss)),
                "İlk açık pencere kendini doğrulamıyor, iki zaman bandındaki hata ilk bölge dağılımından bir kez ölçülüyor");

            var snapshot=JointSnapshot(net);
            var incomplete=JointWindow(net,0);
            for(int i=10;i<=55;i++)incomplete.Sample(net,i/10.0,0,1);
            incomplete.OwnVoice(5.5);
            incomplete.Sample(net,5.6,0,1);
            var gap=JointWindow(net,0);gap.Sample(net,1.5,0,1);
            ResolveMask(JointWindow(net,0),net,head|beak,.6);
            bool separate=snapshot.SequenceEqual(JointSnapshot(net));
            int trials=p.Trials;
            double mass=p.Weights.Sum();evidence=p.Evidence;loss=p.HistoryLoss;
            double missed=.5*(mass*mass+new[]{HeadCue,BeakCue}.Sum(k=>{
                double w=p.Weights[k]+p.Weights[k+SensoryCircuit.Channels];
                return w*w;
            }));
            var quiet=JointWindow(net,0);
            for(int j=10;j<=61;j++)quiet.Sample(net,j/10.0,0,1);
            Check(separate&&net.Valid()&&p.Trials==trials+1&&Near(p.ObservedQuiet,.17)&&
                Near(p.HistoryLoss,loss+slow*(evidence*missed-loss)),
                "Maske, boşluk ve çoklu sonraki duyum sessizlik sayılmıyor, tam gözlem tek kayıp üretiyor");

            var bird=Fresh();bird.Mind.Senses=net;
            var store=new Store(Path.Combine(dir,"ortak-guven"));store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Senses;
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("ObservedQuiet").Remove();xml.Descendants("HistoryLoss").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Senses;
            var original=old.Joint.Paths.Single();
            bool valid=copy.Valid()&&JointSnapshot(copy).SequenceEqual(JointSnapshot(net))&&
                old.Valid()&&original.HistoryLoss==0&&original.ObservedQuiet==0&&original.Weights.SequenceEqual(p.Weights);
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,-.001,1.001}){
                original.ObservedQuiet=bad;valid&=!old.Valid();original.ObservedQuiet=0;
                original.HistoryLoss=bad;valid&=!old.Valid();original.HistoryLoss=0;
            }
            original.ObservedQuiet=1;
            Check(valid&&!old.Valid(),"Yeni geçmiş kayda dönüyor, eski kaydın eksik payına sessizlik eklenmiyor, geçersiz ölçü reddediliyor");

            var single=new SensoryCircuit();single.Update(-1,FaceCue,new SensoryPulse(SoundCue,.5),1);
            var read=new SensoryTrace();
            read.Sample(single,0,0,1);read.Sample(single,.1,1<<FaceCue,1);read.Sample(single,.32,0,1);
            var both=JointWindow(net,0);
            Check(read.Prediction(SoundCue,.34)>0&&read.Prediction(SoundCue,.31)==0&&
                read.Prediction(SoundCue,double.NaN)==0&&read.Prediction(SensoryCircuit.Channels,.34)==0&&
                both.Prediction(HeadCue,.88)==0&&both.Prediction(-1,1)==0&&both.Prediction(HeadCue,double.PositiveInfinity)==0,
                "Geriye giden saat ve ölçülemeyen kanal tekil veya ortak duyumdan tahmin getirmiyor");
        }
        static void JointSensationChecks(string dir){
            JointHistoryChecks(dir);
            GroupTransitionChecks(dir);
            JointFeedbackChecks();
            TimingLinkChecks(Path.Combine(dir,"zaman-yakinligi"));
            var c=new SensoryCircuit();JointHistory(c);
            var snapshot=JointSnapshot(c);
            var all=Enumerable.Range(0,4);
            Check(c.Valid()&&c.Paths.Count==0&&c.Joint.Paths.Count==4&&c.Joint.Paths.All(p=>p.Trials==64)&&
                all.All(n=>JointWindow(c,n).Prediction(JointTarget(n),.9)>.88)&&
                all.All(n=>JointWindow(c,n).Prediction(JointTarget(n^1),.9)<.12),
                "Tek kanalların ayıramadığı dört eşzamanlı birleşim sonraki iki duyumu ayırıyor ve sıra üretmiyor");
            Check(new[]{10,20,40,80}.All(hz=>{
                var other=new SensoryCircuit();JointHistory(other,hz,true);
                return snapshot.SequenceEqual(JointSnapshot(other));
            }),"Aynı damganın parçaları, tekrarları ve dört farklı örnekleme hızı ortak bağları değiştirmiyor");
            var mixed=new SensoryCircuit();JointHistory(mixed,20,false,true);
            Check(mixed.Joint.Paths.All(p=>p.Influence<.10)&&mixed.Valid(),
                "Aynı sayıda olayla karışık sonuçlar birleşime ek güven kazandırmıyor");
            var s=JointWindow(c,0);
            double prior=s.Prediction(HeadCue,.9);
            for(int k=0;k<200;k++)s.Prediction(HeadCue,.9);
            s.Prepare(.9,1);
            Check(prior>.88&&snapshot.SequenceEqual(JointSnapshot(c))&&s.Surprise(.9)==0&&
                s.Salience(.57,new TouchSense(),.9)==.57&&s.ExpectedBodyChange(.9)==0&&
                Enumerable.Range(0,10).All(choice=>s.Value(c,choice)==0),
                "Beklentiyi okumak yeni kanıt, dikkat, duygusal beklenti veya hareket değeri üretmiyor");
            JointHistory(c,20,false,false,true);
            Check(c.Valid()&&s.Prediction(HeadCue,.9)==prior&&all.All(n=>JointWindow(c,n).Prediction(JointTarget(n^1),.9)>.88),
                "Önceden yapılan tahmin donuyor, değişen ilişkileri sonraki karşılaşmalar yeniden öğreniyor");
            JointBoundaries();
            JointReceptors();
            JointTimingChecks();
            var bird=Fresh();bird.Mind.Senses=c;
            var store=new Store(Path.Combine(dir,"ortak-duyum"));store.Save(bird);
            var copy=Store.Read(store.FileName);
            Check(copy.Mind.Senses.Valid()&&JointSnapshot(c).SequenceEqual(JointSnapshot(copy.Mind.Senses))&&
                copy.Attention.Sequence.Prediction(HeadCue,.9)==0,
                "Kalıcı ortak bağlantılar korunuyor, açık gözlem aralığı yeni oturuma geçmiyor");
            var net=copy.Mind.Senses;var row=net.Joint.Paths[0];int old=row.Mask;
            row.Mask=1;bool invalid=!net.Valid();row.Mask=old;
            net.Joint.Paths.Add(row);invalid&=!net.Valid();net.Joint.Paths.RemoveAt(net.Joint.Paths.Count-1);
            net.Joint.Marginal[0]=double.NaN;
            Check(invalid&&!net.Valid(),"Tek bitli veya yinelenen birleşim ve bozuk olasılık dağılımı reddediliyor");
        }
        static void JointReceptors(){
            foreach(string mode in new[]{"faceFirst","soundFirst","sleep","noPointer","noStream","masked"}){
                var b=Fresh();var a=b.Attention;var action=b.Action;var seed=b.Seed;
                for(int i=0;i<36;i++){
                    At(b,100+i*.05);
                    if(i==10){
                        b.PersonSeen=mode!="soundFirst";
                        a.ObserveSenses(b,true,!b.PersonSeen);
                        b.PersonSeen=!b.PersonSeen;
                        a.ObserveSenses(b,true,!b.PersonSeen);
                    }else{
                        b.PersonSeen=false;
                        if(i==20&&mode=="sleep")b.Action=Act.Uyuyor;
                        a.ObserveSenses(b,i!=20||mode!="noStream",i==26,i==20&&mode=="masked",i!=20||mode!="noPointer");
                        if(i==20&&mode=="sleep")b.Action=action;
                    }
                }
                var net=b.Mind.Senses;
                if(mode=="faceFirst"||mode=="soundFirst"){
                    var p=net.Joint.Paths.Single();
                    if(p.Mask!=JointBits(0)||p.Trials!=1||p.Weights[SoundCue]<=0)throw new Exception(mode);
                }else if(net.Joint!=null)throw new Exception(mode);
                if(!net.Valid()||net.Paths.Count!=0||b.Action!=action||b.Seed!=seed||b.People.Count!=0||b.VocalMotif!=0)
                    throw new Exception("Duyum dışına taşan ortak iz "+mode);
            }
            Check(true,"Çalışma belleğinde yüz ve sesin iki geliş sırası eşdeğer, uyku ve kapalı alıcılar pencereyi geçersiz kılıyor");
        }
        static void JointBoundaries(){
            var c=new SensoryCircuit();
            foreach(string kind in new[]{"clear","gap","masked","rollback","nan","zero","ambiguous"}){
                var s=JointWindow(c,0);
                switch(kind){
                    case "clear":s.Clear();break;
                    case "gap":s.Sample(c,1.31,0,1);break;
                    case "masked":s.OwnVoice(.95);break;
                    case "rollback":s.Sample(c,.85,0,1);break;
                    case "nan":s.Sample(c,.95,0,double.NaN);break;
                }
                double t=kind=="gap"?1.4:1;
                s.Sample(c,t,(1<<HeadCue)|(kind=="ambiguous"?1<<BeakCue:0),kind=="zero"?0:1);
                s.Sample(c,t+.15,0,1);
                if(c.Joint!=null)throw new Exception("Eksik eşzamanlı duyumdan öğrenildi "+kind);
            }
            Check(c.Joint==null,"Kesinti, kendi sesi, bozuk saat ve çoklu sonraki olay sahte sonuç oluşturmuyor");
            for(int i=0;i<3;i++){
                var s=JointWindow(c,0);
                for(int j=10;j<=54;j++)s.Sample(c,j/10.0,0,1);
                s.Sample(c,5.5,0,1);
                if(i==0)s.Sample(c,5.5,1<<HeadCue,1);
                s.Sample(c,5.55,0,2);
                if(i==0&&c.Joint!=null)throw new Exception("Sınırdaki duyum sonuçlanmadan sessizlik kaydedildi");
                s.Sample(c,5.65,0,2);
                s.Sample(c,5.85,0,1);
                if(i==0){
                    var p=c.Joint.Paths.Single();
                    Check(p.Influence==0&&p.Evidence==0&&p.Trials==1&&
                        Math.Abs(p.Weights[HeadCue+SensoryCircuit.Channels]-.17)<1e-10,
                        "Beşinci saniyedeki son parçanın damgası korunuyor, ilk olay kendini doğrulamıyor");
                }
            }
            var row=c.Joint.Paths.Single();
            Check(c.Valid()&&row.Trials==3&&Math.Abs(row.Weights.Sum()-.17*.83*.83)<1e-10,
                "Tam gözlenen iki sessiz aralık bağı iki kez zayıflatıyor, sonraki karenin kazancı karışmıyor");
        }
    }
}
