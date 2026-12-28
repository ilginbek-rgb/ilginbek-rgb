using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] RevisionState(TimingRevision t){
            return new[]{t.Mass,t.Energy,t.Self,t.Stability,t.Confidence}.Concat(t.Drift).ToArray();
        }
        static double[] RevisionState(SensoryCircuit c){
            return c.Paths.Select(p=>p.Timing).Concat(c.Joint.Paths.Select(p=>p.Timing))
                .Where(t=>t!=null&&t.Revision!=null).SelectMany(t=>RevisionState(t.Revision)).ToArray();
        }

        static void TimingRevisionChecks(string dir){
            var bird=Fresh();var net=bird.Mind.Senses;
            int bits=(1<<FaceCue)|(1<<NearCue),width=SensoryCircuit.Channels;
            double[] baseline=null;
            foreach(int hz in new[]{25,50,100})foreach(bool duplicate in new[]{false,true}){
                var c=baseline==null?net:new SensoryCircuit();
                for(int j=0;j<68;j++){
                    int next=j<60?HeadCue:BeakCue;
                    TimingEncounter(c,FaceCue,NearCue,next,.08,hz,duplicate);
                    TimingEncounter(c,SoundCue,NearCue,next,.12,hz,duplicate);
                    if(j==60){
                        foreach(var t in new[]{c.Joint.Find(bits).Timing,c.Find(SoundCue,NearCue).Timing}){
                            if(t.Revision.Confidence!=0||t.Revision.Energy<=0)
                                throw new Exception("Tek hata kendini doğruladı");
                        }
                    }
                }
                var state=RevisionState(c);
                if(c.Joint.Find(bits).Trials!=68||c.Find(SoundCue,NearCue).Trials!=68||
                    c.Joint.Find(bits).Timing.Revision.Confidence<=0||c.Find(SoundCue,NearCue).Timing.Revision.Confidence<=0||
                    !c.Valid()||baseline!=null&&!baseline.SequenceEqual(state))
                    throw new Exception("Düzeltme kare sıklığına bağlı");
                baseline=state;
            }
            Check(baseline.Length==2*(5+width),
                "Tek hata kendi kanıtı olmuyor, iki yolda tekrarlanan hatanın izi 25, 50 ve 100 Hz’de aynı");

            var link=net.Joint.Find(bits).Timing;
            var forecast=new double[2*width];
            forecast[HeadCue]=.34;forecast[BeakCue]=.06;forecast[HeadCue+width]=.25;
            var prior=(double[])forecast.Clone();
            var trial=new TimingTrial();
            trial.Group(net,bits,.08,net.Joint.Find(bits),forecast);
            Check(forecast[BeakCue]>.06&&Near(forecast.Take(width).Sum(),.4)&&
                forecast.Skip(width).SequenceEqual(prior.Skip(width))&&forecast.Where((x,i)=>prior[i]==0).All(x=>x==0)&&
                RevisionState(net).SequenceEqual(baseline),
                "Düzeltme yalnız desteklenen duyumlara dağılıyor, iki süre toplamı ve sessizlik payı korunuyor");
            trial.Clear();
            trial.Complete(ref link,new SensoryPulse(HeadCue,.4),.17);
            Check(RevisionState(net).SequenceEqual(baseline),"Kesilen zaman karşılaşması hata izine yeni sonuç yazmıyor");
            TimingRevisionStore(dir,bird,baseline);

            // The forecast must be the one available when the trial opened.
            var group=net.Joint.Find(bits);
            group.Timing=new TimingLink{Mass=1};
            group.Timing.Destination[HeadCue]=1;
            trial.Group(net,bits,.1,group,forecast);
            group.Timing.Destination[HeadCue]=0;group.Timing.Destination[BeakCue]=1;
            trial.Complete(ref group.Timing,new SensoryPulse(BeakCue,.4),.17);
            var revised=group.Timing.Revision;
            Check(Near(revised.Drift[HeadCue],-.5)&&Near(revised.Drift[BeakCue],.5)&&revised.Confidence==0,
                "Hata, dağılım değişse bile karşılaşma başlangıcındaki tahminle hesaplanıyor");
            trial.Group(net,bits,.1,group,forecast);
            trial.Complete(ref group.Timing,new SensoryPulse(-1,SensoryCircuit.Horizon),.17);
            Check(Near(revised.Drift[HeadCue],-.25)&&Near(revised.Drift[BeakCue],.25)&&
                Near(revised.Energy,.5)&&Near(revised.Self,.125)&&revised.Confidence==0&&net.Valid(),
                "Gözlenmiş sessizlik eski izi zayıflatıyor ve hiçbir hedefe yeni hata eklemiyor");
            CompareTimingRevision();
        }

        static void TimingRevisionStore(string dir,Bird bird,double[] baseline){
            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Senses;
            Check(copy.Valid()&&baseline.SequenceEqual(RevisionState(copy)),
                "Zaman yollarının hata yönleri ve değişkenlikleri kayıt dönüşünde ayrı korunuyor");
            var doc=XDocument.Load(store.FileName);
            doc.Descendants("Timing").Elements("Revision").Remove();
            doc.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Senses;
            Check(RevisionState(legacy).Length==0&&TimingState(legacy).SequenceEqual(TimingState(copy)),
                "Eski kaydın zaman ölçüleri korunuyor, geçmiş hataları yeniden üretilmiyor");
            var t=copy.Joint.Paths.Single().Timing.Revision;
            double self=t.Self;t.Self=0;
            bool invalid=!copy.Valid();t.Self=self;
            double stability=t.Stability;t.Stability=double.NaN;
            invalid&=!copy.Valid();t.Stability=stability;
            t.Drift[HeadCue]+=.01;invalid&=!copy.Valid();t.Drift=new double[1];
            Check(invalid&&!copy.Valid(),"Geçersiz karşılaştırma, bozulan toplam ve eksik hata dizisi reddediliyor");
        }

        static void CompareTimingRevision(){
            foreach (bool noise in new[]{false,true}){
                double adjusted=0,original=0;int samples=0;
                for(int k=1;k<=32;k++){
                    var c=new SensoryCircuit();var control=new SensoryCircuit();
                    var rng=new Random(5639*k);var random=new Random(4211*k);
                    for(int j=0;j<224;j++){
                        bool face=rng.Next(2)==0,group=rng.Next(2)==0;
                        int first=face?FaceCue:SoundCue;
                        double gap=group?.08:.12;
                        bool head=noise?random.Next(2)==0:face!=(j>=160);
                        int next=head?HeadCue:BeakCue;
                        // Keep the entire transfer history and both ordinary predictors.
                        // Suppress only the preceding local drift in the control read.
                        foreach(var p in control.Paths)if(p.Timing!=null)p.Timing.Revision=null;
                        if(control.Joint!=null)foreach(var p in control.Joint.Paths)if(p.Timing!=null)p.Timing.Revision=null;
                        double a=TimingEncounter(c,first,NearCue,next,gap,25);
                        double b=TimingEncounter(control,first,NearCue,next,gap,25);
                        if(!noise&&j<=160&&a!=b)throw new Exception("Erken zaman düzeltmesi");
                        if(j>=160){
                            samples++;
                            adjusted+=noise?(a-.5)*(a-.5):a;
                            original+=noise?(b-.5)*(b-.5):b;
                        }
                    }
                    if(!c.Valid()||!control.Valid()||!TimingState(c).SequenceEqual(TimingState(control))||
                        !SensoryWeights(c).SequenceEqual(SensoryWeights(control))||!JointSnapshot(c).SequenceEqual(JointSnapshot(control)))
                        throw new Exception("Zaman düzeltmesi diğer yolların kanıtını değiştirdi");
                }
                Console.WriteLine("    Yakın zaman · {0} tahmin · {1} {2:F6} → {3:F6}",samples,
                    noise?"sapma":"örtüşme",original/samples,adjusted/samples);
                Check(samples==2048&&(noise?adjusted<1.01*original:adjusted>original+.03*samples),
                    noise?"Bağımsız sonuçlarda ek sapma sınırlı kalıyor":"Zaman ilişkisi tersine döndüğünde sonraki duyumun tahmini iyileşiyor");
            }
        }
    }
}
