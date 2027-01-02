using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static SensoryCircuit OutcomeStudy(int hz,bool duplicates){
            var c=new SensoryCircuit();var t=new SensoryTrace();
            for(int trial=0;trial<16;trial++){
                double start=5*trial;
                for(int step=0;step<=3*hz;step++){
                    double now=start+step/(double)hz;
                    int active=step>=hz&&step<2*hz?1<<FaceCue:0;
                    t.Sample(c,now,active,1);
                    if(duplicates)t.Sample(c,now,active,1);
                    if(step==2*hz){t.Prepare(now,.7);t.Selected(3,now);}
                }
                t.Outcome(c,3,start+3,-.08,1,.5);
                if(duplicates)t.Outcome(c,3,start+3,.08,1,-.5);
            }
            return c;
        }
        static void AffectiveChecks(string dir){
            ReliefHistoryChecks();
            ProfileBatch();
            RecentFitChecks();
            ProfileBoundaries();
            ReliefCompositionStudy();
            CreditPartition();
            CreditStudy();
            OpposedLoadChecks();
            StressCourseChecks();
            EarlyCourseChecks();
            StressTrendChecks();
            StressRetentionChecks();
            StressSignalChecks();
            StressPeakChecks();
            StressStrengthChecks();
            StressOrderChecks();
            TransferOrderContinuity();
            TransferOrderReference();
            TransferRevisionContinuity();
            OrderTransferStudy();
            TransferRevisionStudy();
            OrderScaleChecks();
            OrderScaleStudy();
            StressSpacingChecks();
            BodyOutcomeChecks(Path.Combine(dir,"beden-izleri"));
            StressWindowChecks(Path.Combine(dir,"stres-degisimi"));
            ConsistencyChecks();
            OutcomeForecastChecks(Path.Combine(dir,"beden-beklentisi"));
            var c=OutcomeStudy(10,false);var m=c.Affect;
            Check(m.Episodes==16&&m.Mean[FaceCue]>0&&c.Consequences[FaceCue*10+3]<0&&m.Mean.Count(x=>x!=0)==1,
                "Beklenenden az rahatlama, olumsuz beden sonucu olarak kaydedilmiyor");
            foreach(int hz in new[]{20,40,80}){
                var f=OutcomeStudy(hz,true).Affect;
                Check(f.Episodes==m.Episodes&&f.Mean.SequenceEqual(m.Mean)&&f.Second.SequenceEqual(m.Second)&&
                    f.Evidence.SequenceEqual(m.Evidence)&&f.Tone==m.Tone&&f.Activation==m.Activation,
                    "Fazladan kareler ve yinelenen sonuçlar duygusal öğrenmeyi çoğaltmıyor · "+hz+" Hz");
            }
            var steady=new AffectiveMemory();var mixed=new AffectiveMemory();
            for(int i=0;i<48;i++){
                steady.Observe(SoundCue,1,i*2,1,1);
                mixed.Observe(SoundCue,i%2==0?1:-1,i*2,1,1);
            }
            double before=steady.Mean[SoundCue],quiet=steady.Arousal(94),priorGain=steady.Gain(SoundCue,94);
            Check(steady.Reliability(SoundCue)>.96&&mixed.Reliability(SoundCue)<.30&&quiet<mixed.Arousal(94)
                &&priorGain<mixed.Gain(SoundCue,94),"Karışık sonuçlara düzenli sonuçlarla aynı güven atanmıyor");
            steady.Observe(SoundCue,-1,96,1,1);
            Check(steady.Arousal(96)>quiet+.25&&steady.Gain(SoundCue,96)>priorGain&&steady.Mood(96)>0,
                "Beklenmeyen sonuç öğrenme hızını artırıyor, tek olay yavaş değişen durumu tersine çevirmiyor");
            for(int i=49;i<96;i++)steady.Observe(SoundCue,-1,i*2,1,1);
            Console.WriteLine("    Deneyde ses sonrası beden değişimi {0:F4} → {1:F4}, tutarlı ve karışık geçmiş güveni {2:F4} / {3:F4}",
                before,steady.Mean[SoundCue],steady.Reliability(SoundCue),mixed.Reliability(SoundCue));
            Check(steady.Valid()&&steady.Mean[SoundCue]<-.74&&steady.Mood(190)<-.5&&Math.Abs(steady.Mood(3000))<.001&&
                steady.Mean[FaceCue]==0,"Kalıcı beklenti yeni deneyimle yön değiştiriyor, geçici durum zamanla sönüyor");
            var naive=new SensoryCircuit();var loaded=new SensoryCircuit{Affect=steady};
            var context=new SensoryCircuit();
            for(int i=0;i<48;i++)context.Affect.Observe(HeadCue,1,i*2,1,1);
            int mismatches=0;
            for(int i=1;i<=128;i++){
                var a=ContactSubject(naive,i,ContactSite.Head);var b=ContactSubject(context,i,ContactSite.Head);
                if(a.Mind.Decide(a)!=b.Mind.Decide(b)||a.Seed!=b.Seed)mismatches++;
            }
            Check(mismatches==0,"Duygusal bellek doğrudan eylem seçmiyor ve kararın rastgelelik akışını tüketmiyor");
            foreach(var circuit in new[]{naive,context}){
                var trace=new SensoryTrace();
                for(int i=0;i<18;i++)trace.Sample(circuit,100+i*.05,i==3?1<<HeadCue:i==12?1<<NearCue:0,1);
            }
            Check(PredictCue(context,-1,HeadCue,NearCue)<PredictCue(naive,-1,HeadCue,NearCue)&&
                context.Find(-1,HeadCue).Trials==1&&naive.Find(-1,HeadCue).Trials==1,
                "Duyum geçmişi bir sonraki duyusal bağlantının değişim hızına ulaşıyor");
            var bird=Fresh();bird.Time=210;bird.Mind.Senses=loaded;
            var store=new Store(dir);store.Save(bird);var restored=Store.Read(store.FileName);
            Life.AdvanceAway(restored,90);
            Check(restored.Mind.Senses.Affect.Mean.SequenceEqual(steady.Mean)&&restored.Mind.Senses.Affect.Episodes==96,
                "Duygu geçmişi kayıttan dönüyor, kapalı oturumdan algısal deneyim türetilmiyor");
            var xml=XDocument.Load(store.FileName);xml.Descendants("Affect").Remove();xml.Save(store.FileName);
            Check(Store.Read(store.FileName).Mind.Senses.Affect.Episodes==0,"Önceki kayıt duygusal geçmiş uydurmadan açılıyor");
            steady.Second[SoundCue]=0;
            Check(!loaded.Valid(),"İmkânsız beklenti ve varyans birlikteliği reddediliyor");
        }
    }
}
