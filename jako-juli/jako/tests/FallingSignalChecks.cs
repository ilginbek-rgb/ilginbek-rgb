using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void CropSample(Bird bird,int seconds,double crop,double thirst)
        {
            bird.Time+=seconds;bird.Energy=84;bird.Crop[0]=crop;bird.Water=28*(1-thirst);
            bird.Mind.SampleBody(bird);
        }
        static Bird CropExperience(double outcome,bool backwards=false,int delay=4)
        {
            var bird=SignalSubject();
            for(int trial=0;trial<64;trial++){
                CropSample(bird,140,0,.33);
                CropSample(bird,4,backwards?0:1.6,backwards?.33+outcome:.33);
                for(int age=4;age<=delay;age+=4){
                    bool end=age==delay;
                    CropSample(bird,4,backwards&&!end?0:1.6,backwards||end?.33+outcome:.33);
                }
            }
            return bird;
        }
        static double CropProbe(Bird bird,double thirst,double initialCrop){
            CropSample(bird,140,initialCrop,thirst);CropSample(bird,4,1.6,thirst);
            return bird.Mind.Signals.ExpectedChange(1);
        }
        static void WingSample(Bird bird,int seconds,double left,double right,double thirst){
            var input=bird.Mind.Feathers.Afferent;
            input[0]=left;input[1]=right;bird.Water=28*(1-thirst);bird.Time+=seconds;
            bird.Mind.SampleBody(bird);
        }
        static void FallingSignals(string dir){
            var risingThirst=CropExperience(.18);var fallingThirst=CropExperience(-.18);
            var backwards=CropExperience(.18,true);var delayed=CropExperience(.18,false,32);
            double excited=CropProbe(risingThirst,.26,0),suppressed=CropProbe(fallingThirst,.26,0);
            double reverse=CropProbe(backwards,.26,0),flat=CropProbe(risingThirst,.26,1.6);
            double opposite=CropProbe(risingThirst,.26,3.2);
            Check(excited>.65&&suppressed<-.65&&Math.Abs(reverse)<.03&&Math.Abs(flat)<.03&&Math.Abs(opposite)<.03,
                "Açlıktaki azalış bağımsız bir ipucu oluyor, aynı son doygunluk, ters sıra ve ters yön ilişkiyi taklit etmiyor");
            double prompt=CropProbe(delayed,.26,0);
            for(int i=0;i<7;i++)CropSample(delayed,4,1.6,.26);
            double later=delayed.Mind.Signals.ExpectedChange(1);
            Check(later>prompt+.12&&delayed.Mind.Signals.Falling.DelayedSynapses[8]>.18,
                "Önce açlık azaldığında gecikmiş sonuç kendi zaman aralığında bekleniyor");
            int more=0,less=0,trials=0;
            var seeds=new Random(814);
            foreach(double need in new[]{.16,.20,.24,.28,.32,.36}){
                CropProbe(risingThirst,need,0);CropProbe(fallingThirst,need,0);
                for(int i=0;i<32;i++){
                    int seed=seeds.Next();trials++;
                    foreach(var b in new[]{risingThirst,fallingThirst}){
                        b.Seed=seed;b.Mind.Intention=Intent.Look;Array.Clear(b.Mind.Recurrent,0,b.Mind.Recurrent.Length);
                        if(b.Mind.Decide(b)==Intent.Drink){if(b==risingThirst)more++;else less++;}
                    }
                }
            }
            Console.WriteLine("    Azalan açlık: uyarıcı / baskılayıcı / ters sıra {0:F3} / {1:F3} / {2:F3}; gecikme {3:F3} -> {4:F3}; su seçimi {5} / {6} ({7} eşleşme)",
                excited,suppressed,reverse,prompt,later,more,less,trials);
            Check(more>less+45,"Aynı son açlık ve susuzlukta önceki doygunluk deneyimi serbest su seçimini etkiliyor");
            var mixed=SignalSubject();
            for(int trial=0;trial<64;trial++){
                bool fuller=trial%2==0;
                CropSample(mixed,140,fuller?0:3.2,.33);
                CropSample(mixed,4,1.6,.33);
                CropSample(mixed,4,1.6,.33+(fuller?.18:-.18));
            }
            double afterFilling=CropProbe(mixed,.26,0),afterEmptying=CropProbe(mixed,.26,3.2);
            Check(afterFilling>.65&&afterEmptying<-.65,"Aynı birey, aynı kursak doluluğuna iki yönden geldiğinde iki ayrı sonucu hatırlıyor");
            var wings=SignalSubject();
            for(int trial=0;trial<32;trial++){
                WingSample(wings,140,.9,.1,.33);WingSample(wings,4,.1,.1,.33);WingSample(wings,4,.1,.1,.51);
            }
            WingSample(wings,140,.1,.9,.33);WingSample(wings,4,.1,.1,.33);
            double otherWing=wings.Mind.Signals.ExpectedChange(1);
            WingSample(wings,140,.9,.9,.33);WingSample(wings,4,.1,.9,.33);
            double ongoing=wings.Mind.Signals.ExpectedChange(1);
            Console.WriteLine("    Kanat duyusu: öteki kanatta rahatlama {0:F3}, bir kanatta yük sürüyor {1:F3}",otherWing,ongoing);
            Check(otherWing>.65&&Math.Abs(ongoing)<.03,
                "Bir kanatta duyunun azalmasıyla öğrenilen beklenti diğer kanada aktarılıyor, yük sürerken etkinleşmiyor");
            var store=new Store(Path.Combine(dir,"azalma"));store.Save(delayed);
            var restored=Store.Read(store.FileName);
            Check(restored.Mind.Signals.Falling.DelayedSynapses.SequenceEqual(delayed.Mind.Signals.Falling.DelayedSynapses)
                &&restored.Mind.Signals.Falling.DelayedSupport.SequenceEqual(delayed.Mind.Signals.Falling.DelayedSupport)
                &&restored.Mind.Signals.ExpectedChange(1)==0,"Azalış bağlantıları kayıtta korunuyor, geçici etkinlik yeniden başlamıyor");
            var xml=XDocument.Load(store.FileName);xml.Root.Element("Mind").Element("Signals").Element("Falling").Remove();
            string path=Path.Combine(dir,"azalma-oncesi.xml");xml.Save(path);var legacy=Store.Read(path);
            Check(legacy.Id==delayed.Id&&legacy.Mind.Signals.Synapses.SequenceEqual(delayed.Mind.Signals.Synapses)
                &&legacy.Mind.Signals.DelayedSynapses.SequenceEqual(delayed.Mind.Signals.DelayedSynapses)
                &&legacy.Mind.Signals.Support.SequenceEqual(delayed.Mind.Signals.Support)
                &&legacy.Mind.Signals.Falling.Synapses.All(w=>w==0)&&legacy.Mind.Signals.Falling.DelayedSynapses.All(w=>w==0),
                "Önceki kayıt kendi bağlantılarını koruyarak boş azalış bağlantılarıyla açılıyor");
        }
    }
}
