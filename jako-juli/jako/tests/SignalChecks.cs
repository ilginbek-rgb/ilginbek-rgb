using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird SignalSubject()
        {
            var b=Fresh();b.Energy=125;b.Social=.10;b.Stress=.14;b.Fatigue=.12;b.Bowl[0]=10;
            return b;
        }
        static void SignalSample(Bird b,int seconds,double curiosity,double thirst)
        {
            b.Time+=seconds;b.ExploreNeed=curiosity;b.Water=28*(1-thirst);b.Mind.Decide(b);
        }
        static void SignalPair(Bird b,double effect,bool reversed)
        {
            SignalSample(b,140,.15,.3);
            SignalSample(b,4,reversed?.15:.45,reversed?.3+effect:.3);
            SignalSample(b,4,.45,.3+effect);
        }
        static double SignalProbe(Bird b,double thirst)
        {
            SignalSample(b,140,.15,thirst);SignalSample(b,4,.45,thirst);
            return b.Mind.Signals.ExpectedChange(1);
        }
        static void SignalsAndChoices(string dir)
        {
            ConceptChecks(Path.Combine(dir,"ozellik"));
            RetentionChecks(Path.Combine(dir,"kalicilik"));
            ReceptiveChecks(Path.Combine(dir,"alici"));
            EmbodiedChecks(Path.Combine(dir,"beden"));
            SpeakerChecks(Path.Combine(dir,"konusmaci"));
            SensoryChecks(Path.Combine(dir,"duyular"));
            RelayContinuityChecks();
            SamplingChecks();
            DriveGapChecks();
            SignalTiming(dir);
            LinkEvidence(dir);
            FallingSignals(dir);
            var forward=SignalSubject();var reverse=SignalSubject();var falling=SignalSubject();
            var mixed=SignalSubject();var together=SignalSubject();
            SignalPair(forward,.18,false);
            double single=SignalProbe(forward,.3);
            for(int i=0;i<24;i++){
                if(i>0)SignalPair(forward,.18,false);
                SignalPair(reverse,.18,true);SignalPair(falling,-.18,false);
                SignalPair(mixed,i%2==0?.18:-.18,false);
                SignalSample(together,140,.15,.3);SignalSample(together,4,.45,.48);SignalSample(together,4,.45,.48);
            }
            double strong=SignalProbe(forward,.3),opposite=SignalProbe(falling,.3),backward=SignalProbe(reverse,.3);
            double inconsistent=SignalProbe(mixed,.3),simultaneous=SignalProbe(together,.3);
            Console.WriteLine("    Sinyal aktarımı · tek / tekrarlı / ters sıra / eşzamanlı / değişken / baskılayıcı: {0:F3} / {1:F3} / {2:F3} / {3:F3} / {4:F3} / {5:F3}",
                single,strong,backward,simultaneous,inconsistent,opposite);
            Check(single>0&&single<.15&&strong>.65&&opposite<-.65,"Tek sonuç küçük iz bırakıyor, tekrar sinyali güçlendiriyor ve ters sonuç baskılayıcı bağ kuruyor");
            Check(Math.Abs(backward)<.05&&Math.Abs(simultaneous)<.05&&Math.Abs(inconsistent)<.20,
                "Ters sıra, eşzamanlı değişim ve tutarsız sonuç ileri yönde güçlü bir bağ oluşturmuyor");
            var seeds=new Random(412);int excited=0,suppressed=0,trials=0;
            foreach(double need in new[]{.16,.20,.24,.28,.32,.36}){
                SignalProbe(forward,need);SignalProbe(falling,need);
                for(int i=0;i<32;i++){
                    int seed=seeds.Next();trials++;
                    foreach(var b in new[]{forward,falling}){
                        b.Seed=seed;b.Mind.Intention=Intent.Look;Array.Clear(b.Mind.Recurrent,0,b.Mind.Recurrent.Length);
                        if(b.Mind.Decide(b)==Intent.Drink){if(b==forward)excited++;else suppressed++;}
                        if(!Near(b.Mind.Before[1],b.Thirst))throw new Exception("Tahmin beden ölçümünün üzerine yazıldı");
                    }
                }
            }
            Console.WriteLine("    Aynı {0} kararda su seçimi · uyarıcı / baskılayıcı geçmiş: {1} / {2}",trials,excited,suppressed);
            Check(excited>suppressed+50,"Aynı bedensel ihtiyaçta farklı sinaps geçmişi serbest su seçimini değiştiriyor");
            var weights=(double[])forward.Mind.Signals.Synapses.Clone();
            for(int i=0;i<80;i++)forward.Mind.Decide(forward);
            Check(weights.SequenceEqual(forward.Mind.Signals.Synapses),"Aynı anda tekrar karar verilmesi sinaptik kanıt çoğaltmıyor");
            var store=new Store(dir);store.Save(forward);
            var loaded=Store.Read(store.FileName);
            Check(loaded.Mind.Signals.Synapses.SequenceEqual(weights)&&loaded.Mind.Signals.ExpectedChange(1)==0
                &&SignalProbe(loaded,.3)>.65,"Kaydedilen bağlantılar yeniden açılıyor, yeni bir sinyal gelince tekrar etkinleşiyor");
            var xml=XDocument.Load(store.FileName);xml.Root.Element("Mind").Element("Signals").Remove();
            string path=Path.Combine(dir,"onceki.xml");xml.Save(path);var legacy=Store.Read(path);
            Check(legacy.Id==forward.Id&&legacy.Mind.Signals.Synapses.All(w=>w==0),"Eski birey yeni iç sinyal devresine kendi kimliği ve nötr bağlantılarla başlıyor");
            forward.Action=Act.Uyuyor;forward.Mind.Decide(forward);
            Check(forward.Mind.Signals.ExpectedChange(1)==0&&weights.SequenceEqual(forward.Mind.Signals.Synapses),
                "Uyku kısa sinyal izini kapatıyor ve öğrenilmiş bağlantıları koruyor");
            forward.Action=Act.Bakiniyor;
            for(int i=0;i<28;i++)SignalPair(forward,-.18,false);
            Check(SignalProbe(forward,.3)<-.55,"Sonuç ilişkisi değiştiğinde önceden uyarıcı bağlantı yön değiştirebiliyor");
            var separated=SignalSubject();
            for(int i=0;i<24;i++){
                SignalSample(separated,140,.15,.3);SignalSample(separated,4,.45,.3);
                SignalSample(separated,180,.45,.48);
            }
            Check(Near(SignalProbe(separated,.3),0),"Birbirinden uzak iki değişim zaman sıraları aynı olsa da bağlantı kurmuyor");
            var realtime=Fresh();var accelerated=Fresh();
            for(int i=0;i<7200;i++)Life.Advance(realtime,1);
            Life.Advance(accelerated,7200);
            var slow=realtime.Mind.Signals;var fast=accelerated.Mind.Signals;
            Check(slow.Synapses.Any(w=>w!=0)&&slow.Synapses.SequenceEqual(fast.Synapses)
                &&slow.DelayedSynapses.SequenceEqual(fast.DelayedSynapses)
                &&slow.Falling.Synapses.SequenceEqual(fast.Falling.Synapses)
                &&slow.Falling.DelayedSynapses.SequenceEqual(fast.Falling.DelayedSynapses),
                "İki saatlik doğal yaşamda öğrenme adımlarının büyüklüğü iç sinyal bağlantılarını değiştirmiyor");
        }
        static void LinkEvidence(string dir)
        {
            const int link=1*8+6;
            foreach(int sign in new[]{1,-1}){
                var b=SignalSubject();
                for(int trial=0;trial<24;trial++)SignalPair(b,sign*.18,false);
                var store=new Store(Path.Combine(dir,"destek"+sign));store.Save(b);
                var trained=Store.Read(store.FileName);var circuit=trained.Mind.Signals;
                var xml=XDocument.Load(store.FileName);
                var signals=xml.Root.Element("Mind").Element("Signals");
                signals.Element("Support").Remove();signals.Element("DelayedSupport").Remove();
                string path=Path.Combine(dir,"desteksiz"+sign+".xml");xml.Save(path);
                var old=Store.Read(path);var neutral=old.Mind.Signals;
                double weight=circuit.Synapses[link],support=circuit.Support[link];
                Check(support>.5&&trained.Id==old.Id&&neutral.Support.All(x=>x==0)
                    &&circuit.Synapses.SequenceEqual(neutral.Synapses)&&circuit.DelayedSynapses.SequenceEqual(neutral.DelayedSynapses)
                    &&b.Mind.Signals.Support.SequenceEqual(circuit.Support)&&b.Mind.Signals.DelayedSupport.SequenceEqual(circuit.DelayedSupport),
                    "Tekrarlanan doğru katkı destek biriktiriyor, önceki kaydın ağırlıkları aynen açılıyor ("+sign+")");
                SignalPair(trained,-sign*.18,false);SignalPair(old,-sign*.18,false);
                double oneSurprise=Math.Abs(weight-circuit.Synapses[link]),unconfirmed=Math.Abs(weight-neutral.Synapses[link]);
                Check(oneSurprise>0&&oneSurprise<unconfirmed&&circuit.Support[link]<support,
                    "Aynı ağırlıkla başlayan destekli bağ tek aykırı örnekte daha az değişiyor ("+sign+")");
                for(int trial=0;trial<36;trial++)SignalPair(trained,-sign*.18,false);
                Console.WriteLine("    Deneyim desteği ({0}) {1:F3}, tek ters örnekte değişim {2:F3} / {3:F3}, tekrar sonunda ağırlık {4:F3}",
                    sign,support,oneSurprise,unconfirmed,circuit.Synapses[link]);
                Check(sign*circuit.Synapses[link]<-.55&&circuit.Support[link]>.3&&circuit.Support[1*8+2]==0,
                    "Yeni sonuç kalıcılaştığında bağlantı yön değiştirebiliyor ve sessiz bağlantı kanıt kazanmıyor ("+sign+")");
            }
        }
    }
}
