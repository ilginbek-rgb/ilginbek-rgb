using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void SupportContextChecks(string dir){
            var bird=Fresh();var memory=bird.Mind.Vision.Continuity;
            var trace=bird.Mind.Vision.Support;
            var intent=bird.Mind.Intention;var action=bird.Action;int seed=bird.Seed;
            var once=new ObjectContinuity();
            // Same elapsed time. The later view switches between an
            // intervening surface and a projection outside the visual field.
            for(int i=0;i<60;i++){
                bool outside=i%2==0;
                double t=5*i+2;
                var before=once.PredictSupport(.65,outside);
                Action<SpatialFrame> feed=f=>{
                    for(int repeat=0;repeat<6;repeat++)trace.Observe(f,memory);
                };
                feed(SupportView(t,2,2));feed(SupportView(t+.26,2,2));
                feed(SupportView(t+.5,1,1,outside?135:0));
                feed(SupportView(t+.9,1,1,outside?0:-135));
                var expected=trace.Expectation(memory);
                if(!trace.Recalling||expected.HasValue!=before.Known||
                    expected.HasValue&&!Near(expected.Value,before.Value))throw new Exception("İlk kaybolma bilgisi değişti");
                feed(SupportView(t+1.15,outside?(byte)2:(byte)3,outside?2:3));
                if(!trace.Recalling||trace.Expectation(memory)!=expected)
                    throw new Exception("Tek görünüm beklentiyi güncelledi");
                feed(SupportView(t+1.41,outside?(byte)2:(byte)3,outside?2:3));
                once.ScoreSupport(before,outside);
                var score=memory.Supports.Single();var other=once.Supports.Single();
                if(trace.Recalling||!Near(score.Evidence,other.Evidence)||!Near(score.Loss,other.Loss)||
                    !Near(score.Matches,other.Matches))throw new Exception("Aynı destek dönüşü birden fazla kez puanlandı");
            }
            var context=memory.SupportContexts.Single();var prior=once.SupportContexts.Single();
            Check(memory.Valid()&&memory.PredictSupport(.65,true).Value>.9&&memory.PredictSupport(.65,false).Value<.1&&
                Math.Abs(memory.ExpectSupport(.65)-.5)<.05,
                "Aynı sürede örtülme ve görüş alanından çıkma sonrasındaki zıt geçmişler ayrılıyor");
            Check(context.Pooled.Weight.SequenceEqual(prior.Pooled.Weight)&&context.Outside.Hits.SequenceEqual(prior.Outside.Hits)&&
                context.Covered.Hits.SequenceEqual(prior.Covered.Hits)&&context.HigherOutside.Supported&&
                !context.HigherCovered.Supported&&intent==bird.Mind.Intention&&action==bird.Action&&seed==bird.Seed,
                "Her karenin altı iletimi bir dönüş ağırlığı taşıyor, bakışın sonradan değişmesi veya panel okuması karar üretmiyor");
            SupportContextStorage(dir,bird);

            var general=memory.PredictSupport(.65,true);
            memory.ScoreSupport(general,false);
            Check(memory.PredictSupport(.65,true).Value>.85&&memory.PredictSupport(.65,true).Value<general.Value,
                "Tek aykırı dönüş ayrımı silmeden aynı yer beklentisini azaltıyor");
            for(int i=1;i<30;i++){
                bool outside=i%2==0;
                memory.ScoreSupport(memory.PredictSupport(.65,outside),!outside);
                if(i==5&&memory.PredictSupport(.65,true).Value!=memory.PredictSupport(.65,false).Value)
                    throw new Exception("Ters ilişki eski yönün başarısını ödünç aldı");
            }
            Check(memory.Valid()&&memory.PredictSupport(.65,true).Value<.1&&memory.PredictSupport(.65,false).Value>.9&&
                context.HigherCovered.Supported,"Kalıcı ters ilişki bağımsız karşılaşmalarla yeniden öğreniliyor");
            SupportForecastClock();
        }

        static void SupportForecastClock(){
            var m=new ObjectContinuity();var trace=new SupportRecall();
            trace.Observe(SupportView(1,2,2),m);trace.Observe(SupportView(1.25,2,2),m);
            trace.Observe(SupportView(1.5,1,1),m);
            for(int j=0;j<40;j++)m.ScoreSupport(.6,true,m.ExpectSupport(.6));
            Check(!trace.Expectation(m).HasValue,"Örtü geldiğinde deneyim yoksa sonraki bir kayıt eski beklentiyi doldurmuyor");
            trace.Observe(SupportView(2.1,2,2),m);trace.Observe(SupportView(2.4,2,2),m);
            var c=m.SupportContexts.Single();
            Check(c.Outside==null&&Near(c.Covered.Prediction,2.0/3)&&Near(c.Pooled.Prediction,2.0/3)&&
                Near(m.PredictSupport(.65,true).Value,m.ExpectSupport(.65)),
                "Süreye ait kırk eski gözlem yeni ayrım için geçmiş uydurmuyor");
            for(int i=0;i<60;i++){
                bool outside=i%2==0;
                m.ScoreSupport(m.PredictSupport(1,outside),!outside);
                m.ScoreSupport(m.PredictSupport(3,outside),outside);
            }
            trace.Observe(SupportView(6,2,2),m);trace.Observe(SupportView(6.3,2,2),m);
            trace.Observe(SupportView(6.5,1,1,130),m);
            var frozen=m.PredictSupport(3,true);
            for(int i=0;i<60;i++)m.ScoreSupport(m.PredictSupport(3,i%2==0),i%2!=0);
            trace.Observe(SupportView(7.5,1,1),m);double medium=trace.Expectation(m).Value;
            trace.Observe(SupportView(8.5,1,1),m);trace.Observe(SupportView(9.5,1,1),m);
            double longer=trace.Expectation(m).Value;
            var actual=m.Supports.Single(s=>s.Kind==3);double loss=actual.Loss;
            trace.Observe(SupportView(9.7,3,3),m);trace.Observe(SupportView(10,3,3),m);
            Check(m.Valid()&&medium<.1&&longer>.9&&Near(longer,frozen.Value)&&m.PredictSupport(3,true).Value<.1&&
                Near(actual.Loss,.95*loss+longer*longer),
                "Bir ve üç saniye sınırlarında ilk kaybolma anının ayrı beklentileri okunuyor ve o tahmin puanlanıyor");
        }

        static void SupportContextStorage(string dir,Bird bird){
            var store=new Store(Path.Combine(dir,"destek-baglami"));store.Save(bird);
            var saved=Store.Read(store.FileName).Mind.Vision;
            var m=saved.Continuity;var original=bird.Mind.Vision.Continuity;
            Check(!saved.Support.Recalling&&m.Valid()&&Near(m.PredictSupport(.6,true).Value,original.PredictSupport(.6,true).Value)&&
                Near(m.PredictSupport(.6,false).Value,original.PredictSupport(.6,false).Value),
                "Örtülü yüzeyin konumu oturumda kalıyor, iki koşulun sayısal geçmişi kayıtla dönüyor");
            var doc=XDocument.Load(store.FileName);
            doc.Descendants("Continuity").Descendants("SupportContexts").Remove();doc.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Vision.Continuity;
            Check(old.Valid()&&old.SupportContexts.Count==0&&Near(old.PredictSupport(.6,true).Value,original.ExpectSupport(.6))&&
                Near(old.PredictSupport(.6,false).Value,original.ExpectSupport(.6)),
                "Eski süre tahmini ilk karşılaşmaya kadar iki durumda da tam olarak korunuyor");
            var c=m.SupportContexts.Single();m.SupportContexts.Add(c);
            if(m.Valid())throw new Exception("Aynı aralık iki kez yüklendi");
            m.SupportContexts.RemoveAt(1);
            double before=c.HigherOutside.OutsideChecks;
            c.HigherOutside.OutsideChecks=c.HigherOutside.Checks+1;
            if(m.Valid())throw new Exception("Olay sayısını aşan karşılaştırma kabul edildi");
            c.HigherOutside.OutsideChecks=before;
            c.Outside.Weight[0]=double.NaN;
            Check(!m.Valid(),"Yinelenen süre, fazla kanıt ve geçersiz dal beklentisi kayıt doğrulamasından geçmiyor");
        }
    }
}
