using System;
using System.Windows;
using System.Xml.Linq;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void DistanceTimingChecks(string dir){
            PaceTimingChecks(dir);
            var bird=Fresh();var m=bird.Mind.Travel.Timing;
            var seed=bird.Seed;var action=bird.Action;var intent=bird.Mind.Intention;
            var repeated=new FlightTiming();var constant=new FlightTiming();
            var isolated=new FlightTiming();var shortTrips=new FlightTiming();
            for(int k=0;k<64;k++){
                // Two observations at each span model the two directions of
                // a round trip. Both lengths fell in the same outer band.
                double span=k%4<2?9:13,seconds=span*.5-2;
                m.Learn(span,seconds,1);
                constant.Learn(span,3,1);
                isolated.Learn(k==18?14:9,k==18?9:2,1);
                shortTrips.Learn(k%2==0?.24:.87,k%2==0?.5:1.2,1);
                if(!Near(isolated.Estimate(11,2),isolated.Estimate(14,2)))
                    throw new Exception("Tek uçuş başka mesafelerde doğrulanmış sayıldı");
                double unit=k%3==0?65:130;
                var start=new Point(-810,302);
                var end=start+new Vector(k%2==0?unit*span:-unit*span,0);
                var trace=new FlightTimingTrace(start,end,unit,0);
                int frames=k%3==0?20:70;
                double duration=seconds/.95;
                for(int f=1;f<=frames;f++){
                    var point=start+(end-start)*(f/(double)frames);
                    for(int rep=0;rep<4;rep++)trace.Observe(point,end,duration*f/frames);
                }
                trace.Finish(repeated,duration,1);trace.Finish(repeated,duration,1);
            }
            Check(m.Valid()&&m.Estimate(13,2)-m.Estimate(9,2)>1.5&&
                shortTrips.Estimate(.87,2)-shortTrips.Estimate(.24,2)>.5,
                "Aynı uzaklık grubundaki kısa ve uzun yolların süreleri ayrı kanıtla öğreniliyor");
            Check(repeated.Valid()&&Near(repeated.Estimate(9,2),m.Estimate(9,2))&&
                Near(repeated.Estimate(13,2),m.Estimate(13,2))&&
                Near(repeated.Detail[3].Checks,m.Detail[3].Checks)&&Near(repeated.Detail[3].Advantage,m.Detail[3].Advantage),
                "Ölçek, yön, kare sayısı, aynı kare ve ikinci konma bildirimi yeni süre kanıtı oluşturmuyor");
            Check(constant.Estimate(9,2)==constant.Estimate(13,2)&&isolated.Detail[3].Checks==0&&
                Near(m.Estimate(70,2),(2+8*m.Seconds[3])/9)&&m.Estimate(1,2)==2,
                "Tek aykırı yol ve sabit süre fark üretmiyor, desteklenmeyen uzaklıkta eğim kullanılmıyor");
            var d=m.Detail[3];double count=d.Checks;double prediction=m.Estimate(10,2);
            for(int k=0;k<100;k++)m.Estimate(10,2);
            Check(count==d.Checks&&Near(prediction,m.Estimate(10,2))&&seed==bird.Seed&&
                action==bird.Action&&intent==bird.Mind.Intention&&bird.VocalMotif==0,
                "Süre beklentisini okumak deneyim, hareket, niyet veya ses oluşturmuyor");
            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(copy.Valid()&&Near(copy.Estimate(10,2),prediction)&&Near(copy.Detail[3].Checks,count),
                "Doğrulanmış süre ilişkisi yeniden açılışta korunuyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Timing").Elements("Detail").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(old.Valid()&&old.Detail==null&&Near(old.Estimate(10,2),(2+8*m.Seconds[3])/9),
                "Eski süre kaydındaki ortalamadan uçuş sırası veya mesafe bağı uydurulmuyor");
            old.Learn(13,4,1);
            Check(old.Valid()&&old.Detail[3].Mass==1&&old.Detail[3].Checks==0&&old.Evidence[3]==8,
                "Eski ortalama korunurken ayrıntılı öğrenme yeni ölçümle başlıyor");
            for(int k=0;k<88;k++){
                double span=k%2==0?9:13;
                copy.Learn(span,9-span*.5,1);
            }
            Check(copy.Estimate(9,2)>copy.Estimate(13,2)+1.4,
                "Sonraki uçuşlar önceki mesafe ilişkisini tersine çevirebiliyor");
            d.Covariance=1;
            Check(!m.Valid(),"Ölçülen değişkenlikten büyük mesafe ve süre ortak değişimi reddediliyor");
            copy.Detail[3].Advantage=double.NaN;
            Check(!copy.Valid(),"Geçersiz süre karşılaştırma puanı reddediliyor");
        }
    }
}
