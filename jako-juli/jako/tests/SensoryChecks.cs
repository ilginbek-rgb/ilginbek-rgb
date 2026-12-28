using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        const int SoundCue=SensoryCircuit.Sound,FaceCue=SensoryCircuit.Face,NearCue=SensoryCircuit.Approach;
        const int HeadCue=(int)ContactSite.Head-1,BeakCue=(int)ContactSite.Beak-1;
        static double[] SensoryWeights(SensoryCircuit c){
            return c.Paths.OrderBy(p=>p.Earlier).ThenBy(p=>p.Source)
                .SelectMany(p=>new double[]{p.Earlier,p.Source,p.Trials,p.Advantage,p.MeanSquare,p.SamplePower,
                    p.MeanPulsePower,p.RetainedSupport,p.PersistentUncertainty}.Concat(p.Weights))
                .Concat(c.Consequences).ToArray();
        }
        static double PredictCue(SensoryCircuit c,int earlier,int source,int output,double delay=.5){
            var y=new double[2*SensoryCircuit.Channels];c.Predict(earlier,source,y);
            return new SensoryPulse(output,delay).Match(y);
        }
        static SensoryTrace CueTrial(SensoryCircuit c,int first,int last,int hz=20,double at=2,bool duplicate=false){
            var trace=new SensoryTrace();
            for(int i=0;i<=(at+.25)*hz;i++){
                double t=i/(double)hz;int mask=0;
                if(first>=0&&t>=.5&&t<.8)mask|=1<<first;
                if(t>=1.5&&t<1.7)mask|=1<<NearCue;
                if(last>=0&&t>=at&&t<at+.2)mask|=1<<last;
                trace.Sample(c,t,mask,1);
                if(duplicate)trace.Sample(c,t,mask,1);
            }
            return trace;
        }
        static SensoryCircuit CueHistory(int hz,bool duplicate,bool unrelated){
            var c=new SensoryCircuit();
            for(int i=0;i<80;i++){
                bool sound=i%2==0;
                CueTrial(c,sound?SoundCue:FaceCue,(unrelated?i%4<2:sound)?BeakCue:HeadCue,hz,2,duplicate);
            }
            return c;
        }
        static void SensoryChecks(string dir){
            SequenceTimingChecks();
            ContextExceptionChecks();
            ContextRunChecks();
            SensoryClockChecks();
            CoincidentInputChecks();
            JointSensationChecks(dir);
            HeldReleaseChecks();
            SplitTouchChecks();
            AffectiveChecks(Path.Combine(dir,"duygu"));
            var c=CueHistory(20,false,false);
            var sound=c.Find(SoundCue,NearCue);var face=c.Find(FaceCue,NearCue);
            double beak=PredictCue(c,SoundCue,NearCue,BeakCue),head=PredictCue(c,FaceCue,NearCue,BeakCue);
            Console.WriteLine("    Gaga beklentisi · ses ve yaklaşma {0:F4}, yüz ve yaklaşma {1:F4}, yalnız yaklaşma {2:F4}",
                beak,head,PredictCue(c,-1,NearCue,BeakCue));
            Check(c.Valid()&&sound.Trials==40&&face.Trials==40&&c.Find(-1,NearCue).Trials==80&&beak>.88&&head<.12&&
                PredictCue(c,FaceCue,NearCue,HeadCue)>.88,"Aynı yaklaşmanın ardından gelen farklı temas yerleri önceki duyuma göre ayrışıyor");
            var unrelated=CueHistory(20,false,true);
            double gap=Math.Abs(PredictCue(unrelated,SoundCue,NearCue,BeakCue)-PredictCue(unrelated,FaceCue,NearCue,BeakCue));
            Console.WriteLine("    Karışık sırada bağlam farkı {0:F4}, yararlı ve karışık bağlam etkisi {1:F4} / {2:F4}",
                gap,sound.Influence,unrelated.Find(SoundCue,NearCue).Influence);
            Check(gap<.08&&unrelated.Find(SoundCue,NearCue).Influence<.15,
                "Aynı sıklıkta yinelenen ilgisiz önceki uyaran ek tahmin gücü kazanmıyor");
            var original=SensoryWeights(c);
            Check(new[]{10,40,80}.All(hz=>original.SequenceEqual(SensoryWeights(CueHistory(hz,true,false)))),
                "10, 20, 40 ve 80 Hz ile yinelenen aynı kareler eşit bağlantı ağırlıkları ve güven değerleri oluşturuyor");
            var expected=CueTrial(c,SoundCue,BeakCue);var surprising=CueTrial(c,SoundCue,HeadCue);
            Check(expected.Surprise(2.25)<.05&&surprising.Surprise(2.25)>.7&&
                surprising.Salience(0,new TouchSense(),2.25)>.7,
                "Tahmin hatası yeni sonuçla öğrenmeden önce ölçülüyor ve çalışma belleğine ulaşıyor");
            for(int i=0;i<80;i++)CueTrial(c,i%2==0?SoundCue:FaceCue,i%2==0?HeadCue:BeakCue);
            Check(PredictCue(c,SoundCue,NearCue,BeakCue)<.12&&PredictCue(c,FaceCue,NearCue,BeakCue)>.88,
                "Dizilerin düzeni tersine dönünce öğrenilmiş bağlantılar da yön değiştiriyor");
            var slow=new SensoryCircuit();var fast=new SensoryCircuit();
            for(int i=0;i<30;i++){
                CueTrial(slow,-1,BeakCue,20,3.5);CueTrial(fast,-1,BeakCue);
            }
            Check(PredictCue(slow,-1,NearCue,BeakCue,2)>.98&&PredictCue(slow,-1,NearCue,BeakCue)==0&&
                PredictCue(fast,-1,NearCue,BeakCue,2)==0&&PredictCue(fast,-1,BeakCue,NearCue)==0,
                "Erken ve gecikmeli yollar ayrılıyor, ters sırada hiç gözlenmeyen bağ kurulmamış kalıyor");
            var boundary=new SensoryCircuit();
            for(int i=0;i<30;i++)CueTrial(boundary,-1,BeakCue,100,2.74);
            Check(PredictCue(boundary,-1,NearCue,BeakCue,1.26)>.94&&boundary.Valid(),
                "Gecikme merkezinin iki yanındaki 20 ms fark aynı duyumu beklenmedik olaya çevirmiyor");
            var trial=new SensoryTrace();var before=SensoryWeights(fast);
            trial.Sample(fast,0,0,1);trial.Sample(fast,.1,1<<NearCue,1);trial.Sample(fast,.25,0,1);
            Check(trial.Prediction(BeakCue,.3)>.98&&trial.Prediction(HeadCue,.3)==0,
                "Temas gerçekleşmeden önce yalnız geçmişten öğrenilmiş bölge için beklenti oluşuyor");
            trial.Sample(fast,1.25,1<<BeakCue,1);trial.Sample(fast,1.5,0,1);
            trial.Sample(fast,.1,1<<NearCue,1);trial.Sample(fast,.2,0,1);
            Check(before.SequenceEqual(SensoryWeights(fast))&&trial.Prediction(BeakCue,.2)==0,
                "Uzun gözlem boşluğu ve geri alınan saat kayıp olayı atlama kanıtı saymıyor");
            var ambiguous=new SensoryCircuit();
            for(int i=0;i<20;i++)CueTrial(ambiguous,-1,BeakCue,40,1.55);
            Check(ambiguous.Paths.Count==0,"50 ms arayla gelen iki duyuma tek yönlü bir sıra atanmıyor");
            var longTouch=new SensoryCircuit();trial=new SensoryTrace();
            for(int i=0;i<400;i++)trial.Sample(longTouch,i*.05,i==0?0:1<<HeadCue,1);
            Check(longTouch.Paths.Count==1&&longTouch.Paths.Single().Trials==1&&longTouch.Paths.Single().Weights.All(x=>x==0),
                "Kesintisiz 20 saniyelik bir uyaran yalnız bir öğrenme fırsatı oluşturuyor");
            int seen=fast.Find(-1,NearCue).Trials;
            for(int i=0;i<30;i++)CueTrial(fast,-1,-1,20,6.5);
            double extinct=PredictCue(fast,-1,NearCue,BeakCue);
            Check(extinct<.01&&fast.Find(-1,NearCue).Trials==seen+30,
                "İzlenebilen tam aralıkta beklenen temas olmayınca ağırlık bir kez zayıflıyor");
            for(int i=0;i<30;i++)CueTrial(fast,-1,BeakCue);
            Check(PredictCue(fast,-1,NearCue,BeakCue)>.98,"Eşleşme geri dönünce aynı bağlantı yeniden güçleniyor");
            var held=Fresh();held.Time=200;held.Mind.Senses=c;
            var seed=held.Seed;var action=held.Action;var intention=held.Mind.Intention;
            for(int i=0;i<=24;i++){
                held.Time=200+i/10;held.Fraction=(i%10)/10.0;
                var point=new Point(i<15?-180:i<20?-120:-100,0);
                held.Attention.Touch.Sample(point,100,i<15?.9:i<20?.2:0,i<20?ContactSite.None:ContactSite.Beak,held.ObservationTime);
                held.Attention.ObserveSenses(held,true,i==5);
            }
            Check(held.Attention.Sequence.Surprise(held.ObservationTime)>.6&&held.Seed==seed&&held.Action==action&&
                held.Mind.Intention==intention&&held.Mind.Experience.All(x=>x==0)&&held.People.Count==0,
                "Ses, gerçek imleç hesabı ve hatalı beklenti karar, kişi, ödül veya eylem üretmiyor");
            var savedWeights=SensoryWeights(c);
            held.Attention.ObserveSenses(held,false,false);
            Check(held.Attention.Sequence.Surprise(held.ObservationTime)==0&&savedWeights.SequenceEqual(SensoryWeights(c)),
                "Duyu akışı kesilince kısa etkinlik kapanıyor ve öğrenilen bağlantılar korunuyor");
            CheckSensoryChoices();
            held.Mind.Senses.Consequences[BeakCue*10+3]=.0125;
            savedWeights=SensoryWeights(c);
            held.Action=Act.Uyuyor;held.Attention.ObserveSenses(held,true,true);Life.AdvanceAway(held,120);
            Check(savedWeights.SequenceEqual(SensoryWeights(c)),"Uykudan ve çevrimdışı geçen süreden duyusal deneyim uydurulmuyor");
            var store=new Store(dir);store.Save(held);var restored=Store.Read(store.FileName);
            Check(savedWeights.SequenceEqual(SensoryWeights(restored.Mind.Senses))&&
                restored.Attention.Sequence.Surprise(restored.ObservationTime)==0&&restored.Attention.Touch.Site==ContactSite.None,
                "Kayıtta öğrenilen duyusal ağ aynen saklanıyor, konum ve yarım kalmış uyarılar taşınmıyor");
            var xml=XDocument.Load(store.FileName);xml.Root.Element("Mind").Element("Senses").Remove();
            string legacy=Path.Combine(dir,"eski.xml");xml.Save(legacy);var old=Store.Read(legacy);
            Check(old.Id==held.Id&&old.Mind.Senses.Paths.Count==0&&LearnedState(old.Mind.Signals).SequenceEqual(LearnedState(held.Mind.Signals)),
                "Önceki kayıt, aynı birey ve beden sinapslarıyla yeni duyusal bağlantılara nötr başlıyor");
            var row=restored.Mind.Senses.Paths.First();restored.Mind.Senses.Paths.Add(row);
            bool repeated=!restored.Mind.Valid();restored.Mind.Senses.Paths.RemoveAt(restored.Mind.Senses.Paths.Count-1);
            row.Weights[0]=Double.NaN;
            Check(repeated&&!restored.Mind.Valid(),"Tekrarlanan veya sayısal olarak bozuk bağlantı kabul edilmiyor");
            ReceptorChecks();
        }
        static Bird ContactSubject(SensoryCircuit circuit,int seed,ContactSite site){
            var b=Fresh();b.Mind.Senses=circuit;b.Seed=seed;b.Energy=110;b.Water=24;b.Fatigue=.19;
            b.Social=.20;b.Stress=.17;b.ExploreNeed=.24;b.Time=100;
            for(int k=0;k<=6;k++){
                b.Fraction=k*.05;
                b.Attention.Touch.Sample(new Point(k<2?40:0,0),100,k<2?.4:0,k<2?ContactSite.None:site,b.ObservationTime);
                b.Attention.ObserveSenses(b,true,false);
            }
            return b;
        }
        static void CheckSensoryChoices(){
            var untrained=new SensoryCircuit();var improved=new SensoryCircuit();var worsened=new SensoryCircuit();
            // Expose identical isolated subjects to opposite measured outcomes
            // after their own first choice, without setting a target intention.
            var first=ContactSubject(untrained,355,ContactSite.Beak);
            int picked=(int)first.Mind.Decide(first);
            for(int k=0;k<60;k++){
                foreach(var c in new[]{improved,worsened}){
                    var b=ContactSubject(c,355,ContactSite.Beak);
                    var trace=b.Attention.Sequence;
                    trace.Prepare(b.ObservationTime,b.Attention.Salience(b.ObservationTime));
                    trace.Selected(picked,b.ObservationTime);
                    for(int j=4;j<=12;j++)trace.Sample(c,100+j*.1,j==7?1<<HeadCue:0,1);
                    trace.Outcome(c,picked,101.2,c==improved?.16:-.16,1);
                    var copy=(double[])c.Consequences.Clone();
                    trace.Outcome(c,picked,101.2,-.18,1);
                    if(!copy.SequenceEqual(c.Consequences))throw new Exception("Aynı sonuç iki kez işlendi.");
                }
            }
            int link=BeakCue*SensoryCircuit.Choices+picked;
            Check(improved.Consequences[link]>.14&&worsened.Consequences[link]<-.14&&
                improved.Consequences.Count(w=>w!=0)==1&&worsened.Consequences.Count(w=>w!=0)==1,
                "Daha sonra gelen temas öğrenme payını çalmıyor, yalnız seçim anındaki bölge ile seçilen eylemin bağı değişiyor");
            var random=new Random(359);int positive=0,negative=0,neutral=0,other=0;
            var choices=new bool[10];
            for(int k=0;k<256;k++){
                int seed=random.Next();
                var control=ContactSubject(untrained,seed,ContactSite.None);
                var novel=ContactSubject(untrained,seed,ContactSite.Beak);
                var controlChoice=control.Mind.Decide(control);choices[(int)controlChoice]=true;
                if(novel.Mind.Decide(novel)!=controlChoice)neutral++;
                var a=ContactSubject(improved,seed,ContactSite.Beak);var b=ContactSubject(worsened,seed,ContactSite.Beak);
                if((int)a.Mind.Decide(a)==picked)positive++;
                if((int)b.Mind.Decide(b)==picked)negative++;
                a=ContactSubject(improved,seed,ContactSite.LeftWing);b=ContactSubject(worsened,seed,ContactSite.LeftWing);
                if(a.Mind.Decide(a)!=b.Mind.Decide(b))other++;
            }
            Console.WriteLine("    256 eşlenmiş karar · olumlu ve olumsuz geçmişte aynı seçenek {0} / {1}, nötr fark {2}, ayrı bölge farkı {3}",positive,negative,neutral,other);
            Check(neutral==0&&choices.Count(x=>x)>3&&positive>negative+60&&other==0,
                "Baştan atanmış temas tercihi yok, aynı bedende öğrenilen sonuç sadece ilgili duyumun kararını etkiliyor");
            var actual=ContactSubject(new SensoryCircuit(),355,ContactSite.Beak);
            actual.Mind.Decide(actual);
            for(int j=4;j<=13;j++)actual.Attention.Sequence.OwnVoice(100+j*.1);
            actual.Time=101;actual.Water=28;actual.Energy=140;actual.ExploreNeed=0;actual.Fatigue=0;
            actual.Mind.Learn(actual);
            Check(actual.Mind.Senses.Consequences[link]>0&&actual.Mind.Senses.Paths.Count==0&&
                actual.Mind.Senses.Affect.Episodes==1&&actual.Mind.Senses.Affect.Mean[BeakCue]>0,
                "Gerçek karar ve beden sonucu öğreniliyor, kendi sesi sırasında işitme boşluğu olay dizisine yazılmıyor");
            var interrupted=ContactSubject(new SensoryCircuit(),355,ContactSite.Beak);
            interrupted.Mind.Decide(interrupted);interrupted.Attention.Clear();interrupted.Time+=10;interrupted.Energy=140;
            interrupted.Mind.Learn(interrupted);
            Check(interrupted.Mind.Senses.Consequences.All(x=>x==0)&&interrupted.Mind.Senses.Affect.Episodes==0,
                "Kesilmiş deneyim sonraki eyleme öğrenme payı taşımıyor");
        }
        static void ReceptorChecks(){
            var touched=Fresh();var plain=Fresh();
            var touch=touched.Attention.Touch;
            for(int i=0;i<=320;i++){
                double t=i*.1;
                touch.Sample(new Point(i%2==0?0:30,0),100,0,i<150?ContactSite.LeftWing:ContactSite.None,t);
                if(i%40!=0)continue;
                touched.Time=plain.Time=t;
                var needs=new double[8];needs[0]=.2+.2*Math.Sin(t);
                touched.Mind.SampleBody(touched,needs);plain.Mind.SampleBody(plain,needs);
            }
            Check(LearnedState(touched.Mind.Signals).SequenceEqual(LearnedState(plain.Mind.Signals)),
                "Dış temasın başlaması ve bitmesi bedenin stres bağlantılarına sahte değişim yazmıyor");
            touch.Clear();
            for(int i=0;i<=60;i++)touch.Sample(new Point(i%2==0?0:30,0),100,0,ContactSite.LeftWing,i*.1);
            double adapted=touch.Pressure(6);
            touch.Sample(new Point(30,0),100,0,ContactSite.RightWing,6.1);
            Check(adapted<.3&&touch.Pressure(6.1)>.7&&touch.Activity==(1<<((int)ContactSite.RightWing-1)),
                "Sol kanatta yerel alışma sağ kanadın duyarlılığını bastırmıyor");
            using(var ear=new Hearing()){
                ear.Segment(new short[640],640,a=>{});bool quiet=!ear.Activity;
                ear.Segment(TimingTone(1400,640),640,a=>{});
                Check(quiet&&ear.Activity,"Gerçek ses bölümleyicide duyum, sözcük çözümünü beklemeden oluşuyor");
            }
        }
    }
}
