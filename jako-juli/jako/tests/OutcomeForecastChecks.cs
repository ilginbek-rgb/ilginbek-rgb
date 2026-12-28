using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double ForecastTrial(SensoryCircuit circuit,SensoryTrace trace,int cue,double start,
            double result,int hz=10,bool duplicates=false,int chosen=3,int completed=3){
            double reading=0;
            for(int step=0;step<=3*hz;step++){
                double now=start+step/(double)hz;
                int active=step>=hz&&step<2*hz?1<<cue:0;
                trace.Sample(circuit,now,active,1);
                if(duplicates)trace.Sample(circuit,now,active,1);
                if(step==2*hz){
                    reading=trace.ExpectedBodyChange(now);
                    trace.Prepare(now,.7);trace.Selected(chosen,now);
                }
            }
            trace.Outcome(circuit,completed,start+3,-.08,1,result);
            if(duplicates)trace.Outcome(circuit,completed,start+3,-.08,1,result);
            return reading;
        }
        static void OutcomeForecastChecks(string dir){
            ForecastNoiseChecks();
            var distinct=new SensoryCircuit();var common=new SensoryCircuit();
            var duplicate=new SensoryCircuit();var unrelated=new SensoryCircuit();
            var t=new SensoryTrace();var u=new SensoryTrace();var v=new SensoryTrace();var z=new SensoryTrace();
            double a=0,b=0,c=0,d=0;
            for(int i=0;i<120;i++){
                int cue=i%2==0?SoundCue:HeadCue;
                double relief=i%2==0?.9:-.9;
                double row=ForecastTrial(distinct,t,cue,5*i,relief);
                if(cue==SoundCue)a=row;else b=row;
                c=ForecastTrial(common,u,cue,5*i,.9);
                d=ForecastTrial(unrelated,z,cue,5*i,i%4<2?.9:-.9);
                ForecastTrial(duplicate,v,cue,5*i,relief,40,true);
            }
            var m=distinct.Affect;var measured=m.Calibration;
            Console.WriteLine("    İki duyum için beden beklentisi {0:F3} / {1:F3}, ortak sonuç {2:F3}, dengeli karışık sonuç {3:F3}",a,b,c,d);
            Check(a>.5&&b<-.5&&Math.Abs(c)<.001&&Math.Abs(d)<.06,
                "Beklenti yalnız duyumun bağımsız sonuçları karşılaştırmadan daha iyi öngördüğü durumda güçleniyor");
            Check(m.Episodes==120&&duplicate.Affect.Episodes==120&&measured.Evidence.SequenceEqual(duplicate.Affect.Calibration.Evidence)&&
                measured.CueError.SequenceEqual(duplicate.Affect.Calibration.CueError)&&measured.OtherError.SequenceEqual(duplicate.Affect.Calibration.OtherError),
                "Aynı yaşantıda dört kat örnekleme ve çift bildirim kalibrasyonu çoğaltmıyor");
            ForecastTiming(duplicate);
            var solo=new SensoryCircuit();var isolated=new SensoryTrace();
            for(int i=0;i<48;i++)ForecastTrial(solo,isolated,SoundCue,5*i,.9);
            Check(solo.Affect.Calibration==null&&!solo.Affect.Forecast(SoundCue).Available&&
                !m.Forecast(FaceCue).Available,"Karşılaştırılabilecek başka deneyim veya hedef duyumun geçmişi eksikken beklenti açık kalıyor");
            double original=measured.Evidence[SoundCue];
            ForecastTrial(distinct,t,SoundCue,605,Double.NaN);
            ForecastTrial(distinct,t,SoundCue,610,.9,10,false,3,4);
            Check(m.Episodes==120&&measured.Evidence[SoundCue]==original&&t.ExpectedBodyChange(618)==0,
                "Ölçümsüz sonuç, uyuşmayan eylem ve veri boşluğu bedensel kanıt üretmiyor");
            for(int i=0;i<120;i++){
                int cue=i%2==0?SoundCue:HeadCue;
                double row=ForecastTrial(distinct,t,cue,620+5*i,i%2==0?-.9:.9);
                if(cue==SoundCue)a=row;else b=row;
            }
            Check(a<-.5&&b>.5&&m.Valid(),"İlişki tersine döndüğünde iki beklentinin işareti sonraki deneyimlerle değişiyor");
            var bird=Fresh();bird.Time=1230;bird.Mind.Senses=distinct;
            var store=new Store(dir);store.Save(bird);var copy=Store.Read(store.FileName);
            Check(copy.Mind.Senses.Affect.Calibration.OtherError.SequenceEqual(measured.OtherError)&&
                copy.Attention.Sequence.ExpectedBodyChange(bird.Time)==0,
                "Öngörü hataları oturumlar arasında korunuyor, anlık beklenti yeniden yaşanmış sayılmıyor");
            var xml=XDocument.Load(store.FileName);xml.Descendants("Calibration").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Senses.Affect;
            Check(legacy.Calibration==null&&legacy.Mean.SequenceEqual(m.Mean)&&legacy.Episodes==m.Episodes,
                "Eski kaydın bedensel deneyimi korunuyor, geçmiş için tahmin başarısı türetilmiyor");
            measured.OtherError[SoundCue]=Double.NaN;
            Check(!m.Valid(),"Bozuk bedensel tahmin istatistiği reddediliyor");
        }
        static void ForecastNoiseChecks(){
            // Separate random streams govern sensory order and subsequent outcome.
            // Each simulated bird is evaluated prospectively on its last 60 events.
            for(int condition=0;condition<3;condition++){
                int shown=0,hits=0,trials=0;
                for(int series=0;series<64;series++){
                    var circuit=new SensoryCircuit();var trace=new SensoryTrace();
                    var cues=new Random(12007+101*series);var results=new Random(41161+139*series);
                    for(int i=0;i<120;i++){
                        int cue=cues.Next(2)==0?SoundCue:HeadCue;
                        double chance=.85;
                        if(condition==0)chance=.5;
                        else if(condition==1&&cue==HeadCue)chance=.15;
                        double outcome=results.NextDouble()<chance?1:-1;
                        double prior=ForecastTrial(circuit,trace,cue,5*i,outcome);
                        if(i<60)continue;
                        trials++;
                        if(Math.Abs(prior)<=.10)continue;
                        shown++;if(Math.Sign(prior)==Math.Sign(outcome))hits++;
                    }
                }
                Console.WriteLine("    Rastgele beden deneyi {0} · beklenti {1}/{2} · işareti tutan {3}",condition,shown,trials,hits);
                Check(condition==1?shown>trials*.68&&hits>.79*shown:shown<trials*.015,
                    "Duyum sırası karışıkken anlam taşıyan ve rastlantısal bedensel sonuçlar ayrılıyor · "+condition);
            }
        }
        static void ForecastTiming(SensoryCircuit circuit){
            var m=circuit.Affect;var audit=m.Calibration;var trace=new SensoryTrace();
            var predicted=m.Forecast(SoundCue);
            for(int j=0;j<=16;j++)trace.Sample(circuit,605+j*.1,j>=10?1<<SoundCue:0,1);
            double reading=trace.ExpectedBodyChange(606.6);
            trace.Prepare(606.6,.7);trace.Selected(3,606.6);
            // New information between selection and feedback changes both
            // estimated outcomes. The earlier forecasts must stay fixed.
            for(int i=0;i<32;i++){
                m.Observe(SoundCue,-1,606.61,1,1);
                m.Observe(HeadCue,1,606.61,1,1);
            }
            trace.Sample(circuit,606.7,0,1);
            if(!(reading>.5&&m.Forecast(SoundCue).Specific<-.7&&Near(trace.ExpectedBodyChange(606.7),reading)))
                throw new Exception("Duyum anındaki beklenti geriye dönük değişti");
            double seen=audit.Evidence[SoundCue],error=audit.CueError[SoundCue],other=audit.OtherError[SoundCue];
            trace.Outcome(circuit,3,606.7,0,1,-.8);
            double rate=(audit.Evidence[SoundCue]-seen)/(1-seen);
            double observed=Math.Tanh(-.8);
            Check(rate>0&&Near(audit.CueError[SoundCue],error+rate*(Math.Pow(observed-predicted.Specific,2)-error))&&
                Near(audit.OtherError[SoundCue],other+rate*(Math.Pow(observed-predicted.Other,2)-other))&&
                trace.ExpectedBodyChange(606.7)==0,
                "İki tahmin de sonuçtan önce sabitleniyor ve sonuç ölçülünce o ana ait beklenti sona eriyor");
        }
    }
}
