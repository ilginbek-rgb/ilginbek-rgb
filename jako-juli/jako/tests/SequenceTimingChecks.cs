using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void SequenceTimingChecks(){
            var path=new SensoryPath();
            int count=SensoryCircuit.Channels;
            for(int j=0;j<=100;j++){
                double lag=.4+j*.017;
                var target=new SensoryPulse(HeadCue,lag);
                var other=new SensoryPulse(BeakCue,2.5-lag);
                for(int i=0;i<2*count;i++)path.Weights[i]=.3*target.Activity(i)+.45*other.Activity(i);
                if(!Near(path.Error(target),.3775)||!Near(path.Error(new SensoryPulse(-1,5)),.4275))
                    throw new Exception("İki zaman kanalı aynı duyumu iki kez puanladı");
            }
            Array.Clear(path.Weights,0,path.Weights.Length);
            path.Weights[HeadCue]=1;
            Check(Near(path.Error(new SensoryPulse(HeadCue,.5)),0)&&
                Near(path.Error(new SensoryPulse(HeadCue,1.25)),.25)&&
                Near(path.Error(new SensoryPulse(HeadCue,2)),1)&&
                Near(path.Error(new SensoryPulse(BeakCue,1.25)),1),
                "101 gecikmede aynı bölgenin ve sessizliğin hatası korunuyor, yanlış zaman ve yanlış hedef ayrılıyor");

            var c=new SensoryCircuit();var pulse=new SensoryPulse(HeadCue,1.25);
            c.Update(FaceCue,NearCue,pulse,1);
            var pair=c.Find(FaceCue,NearCue);
            double prior=pair.Uncertainty();
            bool clean=pair.PersistentUncertainty==0&&prior>0;
            c.Update(FaceCue,NearCue,new SensoryPulse(BeakCue,.5),1);
            Check(clean&&Near(pair.PersistentUncertainty,.25*.17*prior)&&c.Valid()&&
                c.Find(-1,NearCue).PersistentUncertainty==0,
                "Yavaş belirsizlik yalnız tamamlanan sıralı deneyimden önceki dağılımı kullanıyor");

            var certain=new SensoryCircuit();var conflict=new SensoryCircuit();var split=new SensoryCircuit();
            for(int i=0;i<320;i++){
                certain.Update(SoundCue,NearCue,pulse,1);
                conflict.Update(SoundCue,NearCue,new SensoryPulse(i%2==0?HeadCue:BeakCue,1.25),1);
                split.Update(SoundCue,NearCue,new SensoryPulse(HeadCue,i%2==0?.5:2),1);
            }
            Check(certain.Find(SoundCue,NearCue).PersistentUncertainty<.0001&&
                conflict.Find(SoundCue,NearCue).PersistentUncertainty>.95&&
                split.Find(SoundCue,NearCue).PersistentUncertainty>.95,
                "Orta gecikmedeki tek sonuç, değişen iki bölgeden ve değişen iki zamandan ayrılıyor");

            double min=1,max=0;
            foreach(int hz in new[]{20,40,80})foreach(bool repeat in new[]{false,true})
            foreach(double lag in new[]{.5,1.25,2.0}){
                var net=new SensoryCircuit();var rng=new Random(4716);double sum=0;
                for(int j=0;j<152;j++){
                    bool face=rng.Next(2)==0;
                    int context=face?FaceCue:SoundCue,target=face?HeadCue:BeakCue;
                    if(j>=40)sum+=PredictCue(net,context,NearCue,target,lag);
                    CueTrial(net,context,target,hz,lag+1.5,repeat);
                }
                if(!net.Valid()||net.Find(-1,NearCue).Trials!=152||
                    net.Find(FaceCue,NearCue).Trials+net.Find(SoundCue,NearCue).Trials!=152)
                    throw new Exception("Kare hızı fırsat sayısını değiştirdi");
                min=Math.Min(min,sum/112);max=Math.Max(max,sum/112);
            }
            Check(min>.90&&max-min<1e-8,
                "Üç gecikme ve üç örnekleme hızında tekrarlı kareler aynı sayıda ve aynı güçte duyusal tahmin oluşturuyor");

            SequenceTimingComparison();
            SequenceTimingStore(conflict);
        }

        static void SequenceTimingComparison(){
            double stable=0,random=0,peakGap=0;
            int samples=0;
            for(int seed=1;seed<=12;seed++){
                var rng=new Random(5119*seed);var noise=new Random(6053*seed);
                var early=new SensoryCircuit();var mid=new SensoryCircuit();var shuffled=new SensoryCircuit();
                for(int j=0;j<560;j++){
                    bool face=rng.Next(2)==0;
                    int prior=face?FaceCue:SoundCue,target=(face^(j>=280))?HeadCue:BeakCue;
                    double a=PredictCue(early,prior,NearCue,target,.5);
                    double b=PredictCue(mid,prior,NearCue,target,1.25);
                    peakGap=Math.Max(peakGap,Math.Abs(a-b));
                    if(j>=420){
                        stable+=b;random+=shuffled.Find(prior,NearCue).Influence;samples++;
                    }
                    early.Update(prior,NearCue,new SensoryPulse(target,.5),1);
                    mid.Update(prior,NearCue,new SensoryPulse(target,1.25),1);
                    shuffled.Update(prior,NearCue,new SensoryPulse(noise.Next(2)==0?HeadCue:BeakCue,1.25),1);
                }
                if(!early.Valid()||!mid.Valid()||!shuffled.Valid())throw new Exception("Ardışık duyum belleği geçersiz");
            }
            Console.WriteLine("    Sıralı duyum · {0} karşılaşma, fark {1:E2}, değişen {2:F5}, ilgisiz bağlam {3:F6}",
                samples,peakGap,stable/samples,random/samples);
            Check(peakGap<1e-8&&stable/samples>.95&&random/samples<.005,
                "Öğrenme ve tersine dönüş boyunca zaman kesişimi fark yaratmıyor, rastgele bağlamın etkisi düşük kalıyor");
        }

        static void SequenceTimingStore(SensoryCircuit c){
            var codec=new XmlSerializer(typeof(SensoryCircuit));
            var writer=new StringWriter();codec.Serialize(writer,c);
            var copy=(SensoryCircuit)codec.Deserialize(new StringReader(writer.ToString()));
            var doc=XDocument.Parse(writer.ToString());
            doc.Descendants("PersistentUncertainty").Remove();
            var old=(SensoryCircuit)codec.Deserialize(new StringReader(doc.ToString()));
            var prior=old.Find(SoundCue,NearCue);
            Check(copy.Valid()&&old.Valid()&&SensoryWeights(copy).SequenceEqual(SensoryWeights(c))&&
                prior.PersistentUncertainty==0&&prior.Weights.SequenceEqual(c.Find(SoundCue,NearCue).Weights),
                "Yavaş belirsizlik kayıtta korunuyor, eski sürümün ağırlıklarına geçmiş eklenmiyor");
            var direct=old.Find(-1,NearCue);direct.PersistentUncertainty=.1;
            bool bad=!old.Valid();direct.PersistentUncertainty=0;
            prior.PersistentUncertainty=double.NaN;bad&=!old.Valid();
            prior.PersistentUncertainty=1.1;bad&=!old.Valid();
            var first=new SensoryCircuit();first.Update(FaceCue,NearCue,new SensoryPulse(HeadCue,.5),1);
            first.Find(FaceCue,NearCue).PersistentUncertainty=.1;
            Check(bad&&!first.Valid(),"Deneyimsiz, tek girdili veya sayısal sınırları bozuk belirsizlik reddediliyor");
        }
    }
}
