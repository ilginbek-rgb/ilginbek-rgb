using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird TimedExperience(int delay,double consequence=.18)
        {
            var bird=SignalSubject();
            for(int trial=0;trial<80;trial++){
                SignalSample(bird,140,.15,.30);
                SignalSample(bird,4,.45,.30);
                for(int age=4;age<=40;age+=4)SignalSample(bird,4,.45,.30+(age>=delay?consequence:0));
            }
            return bird;
        }
        static Bird TimingProbe(Bird trained,double thirst,int age)
        {
            var b=SignalSubject();var source=trained.Mind.Signals;var recipient=b.Mind.Signals;
            CopyConnections(source,recipient);
            CopyConnections(source.Falling,recipient.Falling);
            SignalSample(b,140,.15,thirst);SignalSample(b,4,.45,thirst);
            for(int t=0;t<age;t+=4)SignalSample(b,4,.45,thirst);
            return b;
        }
        static void CopyConnections(DriveConnections source,DriveConnections recipient){
            Array.Copy(source.Synapses,recipient.Synapses,source.Synapses.Length);
            Array.Copy(source.RecentUpdates,recipient.RecentUpdates,source.RecentUpdates.Length);
            Array.Copy(source.DelayedSynapses,recipient.DelayedSynapses,source.DelayedSynapses.Length);
            Array.Copy(source.DelayedUpdates,recipient.DelayedUpdates,source.DelayedUpdates.Length);
            Array.Copy(source.Support,recipient.Support,source.Support.Length);
            Array.Copy(source.DelayedSupport,recipient.DelayedSupport,source.DelayedSupport.Length);
        }
        static int[] TimedWaterChoices(Bird early,Bird late,int age)
        {
            var counts=new int[2];var seeds=new Random(514);
            for(int k=0;k<8;k++){
                double thirst=.19+k*.018;
                var subjects=new[]{TimingProbe(early,thirst,age),TimingProbe(late,thirst,age)};
                for(int trial=0;trial<32;trial++){
                    int seed=seeds.Next();
                    for(int i=0;i<subjects.Length;i++){
                        var b=subjects[i];b.Seed=seed;b.Mind.Intention=Intent.Look;Array.Clear(b.Mind.Recurrent,0,b.Mind.Recurrent.Length);
                        if(b.Mind.Decide(b)==Intent.Drink)counts[i]++;
                    }
                }
            }
            return counts;
        }
        static void SignalTiming(string dir)
        {
            var early=TimedExperience(4);var late=TimedExperience(32);
            var immediate=TimedWaterChoices(early,late,0);var delayed=TimedWaterChoices(early,late,28);
            Console.WriteLine("    Eşit susuzluk artışı, 4 / 32 saniye geçmişi · ilk anda su seçimi {0} / {1}, 28. saniyede {2} / {3} (256 eşleşme)",
                immediate[0],immediate[1],delayed[0],delayed[1]);
            Check(immediate[0]>immediate[1]+24&&delayed[1]>delayed[0]+10,
                "Aynı işaret ve büyüklükteki sonuç için öğrenilmiş gecikme serbest kararın hangi anda güçlendiğini değiştiriyor");
            double near=TimingProbe(late,.3,0).Mind.Signals.ExpectedChange(1);
            double later=TimingProbe(late,.3,28).Mind.Signals.ExpectedChange(1);
            var blank=TimingProbe(SignalSubject(),.3,28);
            Check(later>near+.12&&Near(blank.Mind.Signals.ExpectedChange(1),0),"Zamanın geçmesi tek başına gecikmiş bir beklenti üretmiyor");
            var diminishing=TimedExperience(32,-.18);
            Check(TimingProbe(diminishing,.3,28).Mind.Signals.ExpectedChange(1)<-.08
                &&TimingProbe(late,.3,24).Mind.Signals.ExpectedChange(1)>.08,
                "Aynı gecikme artış ve azalış için farklı işaret taşır, etki yakın zamanda da okunur");
            var resting=TimingProbe(late,.3,0);resting.Action=Act.Dinleniyor;resting.Elapsed=0;resting.Duration=45;
            double choice=resting.Mind.LastChoice;Life.Advance(resting,28);
            Check(resting.Action==Act.Dinleniyor&&resting.Mind.LastChoice==choice&&resting.Mind.Signals.ExpectedChange(1)>near+.08,
                "Devam eden bir dinlenme sırasında beden örneklemesi yeni karar gerektirmeden sinyali aktarıyor");
            var reverse=SignalSubject();var sparse=SignalSubject();
            for(int trial=0;trial<40;trial++){
                SignalSample(reverse,140,.15,.3);SignalSample(reverse,4,.15,.48);
                for(int age=4;age<=40;age+=4)SignalSample(reverse,4,age>=32?.45:.15,.48);
                SignalSample(sparse,140,.15,.3);SignalSample(sparse,4,.45,.3);SignalSample(sparse,32,.45,.48);
            }
            Check(Math.Abs(TimingProbe(reverse,.3,28).Mind.Signals.ExpectedChange(1))<.04&&sparse.Mind.Signals.DelayedSynapses.All(w=>w==0),
                "Ters sıralı deneyim ve ara gözlemi olmayan sonuç ileri yönde gecikme öğretmiyor");
            var probe=TimingProbe(late,.3,28);SignalSample(probe,4,.15,.3);
            Check(Near(probe.Mind.Signals.ExpectedChange(1),0),"Kaynak ihtiyaç geri çekilince etkin gecikme izi de sönüyor");
            var store=new Store(Path.Combine(dir,"zaman"));store.Save(late);var restored=Store.Read(store.FileName);
            Check(restored.Mind.Signals.DelayedUpdates.SequenceEqual(late.Mind.Signals.DelayedUpdates)
                &&Near(TimingProbe(restored,.3,28).Mind.Signals.ExpectedChange(1),later),
                "Kayıt eski etkinliği taşımadan yeni ipucunun gecikmeli etkisini geri getiriyor");
            var xml=XDocument.Load(store.FileName);var circuit=xml.Root.Element("Mind").Element("Signals");
            circuit.Element("DelayedSynapses").Remove();circuit.Element("DelayedUpdates").Remove();
            circuit.Element("DelayedSupport").Remove();circuit.Element("Support").Remove();
            string path=Path.Combine(dir,"zaman-oncesi.xml");xml.Save(path);var previous=Store.Read(path);
            Check(previous.Id==late.Id&&previous.Mind.Signals.Synapses.SequenceEqual(late.Mind.Signals.Synapses)
                &&previous.Mind.Signals.DelayedSynapses.All(w=>w==0),"Zaman devresinden önceki kayıt öğrenilmiş hızlı bağlantılarını koruyor");
        }
    }
}
