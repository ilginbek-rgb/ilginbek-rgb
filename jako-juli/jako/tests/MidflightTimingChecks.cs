using System;
using System.Linq;
using System.Windows;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double? MidflightSample(FlightTiming memory,int i,double halfway,double near,bool dense=false){
            double clock=3000+i*20,scale=dense?148:74;
            var start=new Point(-1150,302);
            var span=new Vector(i%2==0?3.2:-3.2,2.4)*scale;
            var target=start+span;
            var trace=new FlightTimingTrace(start,target,scale,clock,memory,3,i%3==0);
            int hz=dense?60:12;
            int before=(int)Math.Ceiling(hz*halfway),after=(int)Math.Ceiling(hz*(near-halfway));
            double? prediction=null;
            for(int j=1;j<=before+after+1;j++){
                double f=(j-before)/(double)after;
                double u=j<=before?.5*j/before:f<=1?.5+.45*f:1;
                double age=j<=before?halfway*j/before:f<=1?halfway+(near-halfway)*f:near+.1;
                for(int r=0;r<(dense?5:1);r++)trace.Observe(start+span*u,target,clock+age);
                var left=trace.Remaining(clock+age);
                if(!left.HasValue)continue;
                if(u<.5||u>=1||trace.Remaining(clock+age+.41).HasValue||
                    prediction.HasValue&&Math.Abs(prediction.Value-age-left.Value)>1e-8)
                    throw new Exception("Uçuş beklentisi gözlenen aralığın dışında değişti");
                prediction=age+left.Value;
            }
            trace.Finish(memory,clock+near+.1,1);trace.Finish(memory,clock+near+.1,1);
            if(trace.Remaining(clock+near+.1).HasValue||!memory.Valid())throw new Exception("Uçuş izi kapanmadı");
            return prediction;
        }
        static void MidflightTimingChecks(string dir){
            TouchdownTimingChecks(System.IO.Path.Combine(dir,"ayak-hizasi"));
            var bird=Fresh();var memory=bird.Mind.Travel.Timing;
            var action=bird.Action;var seed=bird.Seed;var purpose=bird.Mind.Intention;
            var dense=new FlightTiming();var opposite=new FlightTiming();
            for(int i=0;i<60;i++){
                double v=i%2==0?.1:.9,near=2+v;
                var estimate=MidflightSample(memory,i,.6*near,near);
                var frequent=MidflightSample(dense,i,.6*near,near,true);
                MidflightSample(opposite,i,1.55-.6*v,near);
                if(i<3&&estimate.HasValue||i>40&&(!estimate.HasValue||!frequent.HasValue||
                    Math.Abs(estimate.Value-near)>.005||!Near(frequent.Value,estimate.Value)))
                    throw new Exception("Bağımsız uçuşlar ile ölçüm sıklığı karıştı");
            }
            var record=memory.Midflight;
            Check(Near(record.Fraction,.6)&&Near(record.Quality.Checks,(1-Math.Pow(.95,59))/.05)&&
                Near(record.Quality.Checks,dense.Midflight.Quality.Checks)&&Near(record.Fraction,dense.Midflight.Fraction),
                "İki yön ve ölçekte 60 geçiş, yinelenen kare ve inişlerle de 59 bağımsız süre karşılaştırması veriyor");
            var next=MidflightSample(memory,61,1.5,2.5);
            var inverse=MidflightSample(opposite,61,1.25,2.5);
            Check(next.HasValue&&Math.Abs(next.Value-2.5)<.005&&inverse.HasValue&&Math.Abs(inverse.Value-2.5)<.005&&
                opposite.Midflight.Relation.Covariance<0&&record.Relation.Covariance>0&&
                action==bird.Action&&purpose==bird.Mind.Intention&&seed==bird.Seed,
                "Orta noktaya geç varmak iki geçmişte zıt anlam taşıyabiliyor, yeni süre karar ağını çalıştırmadan kestiriliyor");
            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(copy.Valid()&&Near(record.Fraction,copy.Midflight.Fraction)&&
                Near(record.Quality.Advantage,copy.Midflight.Quality.Advantage)&&
                Near(record.Relation.Covariance,copy.Midflight.Relation.Covariance),
                "İlerleme oranı, ortak değişim ve geçmiş hata farkları yeniden açılışta korunuyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Midflight").Single().Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(old.Midflight==null&&old.Valid()&&Near(old.RoomEstimate(4,3,true),memory.RoomEstimate(4,3,true)),
                "Eski varış toplamlarından yolun ortasına ait bir ölçüm çıkarılmıyor");
            copy.Midflight.Relation.Covariance=999;
            Check(!copy.Valid(),"Geçersiz zaman ilişkisi reddediliyor");
            copy.Midflight.Relation=record.Relation;copy.Midflight.Quality.Loss=double.NaN;
            Check(!copy.Valid(),"Sonlu olmayan uçuş tahmin hatası reddediliyor");
            double last=record.Fraction;
            MidflightSample(memory,62,1.0,2.5);
            double once=record.Fraction;
            MidflightSample(memory,63,1.0,2.5);
            Check(once<last&&once>.58&&once-record.Fraction>last-once,
                "Bir sıra dışı geçiş sınırlı iz bırakıyor, sonraki geçiş onu doğrularsa uyum hızlanıyor");
            BrokenMidflight();
            MidflightPanel(dense);
            FlightArcChecks(dir);
        }
        static void BrokenMidflight(){
            int tested=0;
            foreach(var mode in new[]{"gap","conflict","missed","back","retreat","unstable","unfinished","clear"}){
                var memory=new FlightTiming();var goal=new Point(400,0);
                var trace=new FlightTimingTrace(new Point(),goal,100,0,memory,3);
                double t=0;
                foreach(double p in new[]{.1,.3,.45,.6,.7,.85,.96,.98,1}){
                    if(mode=="missed"&&p>.1&&p<.85)continue;
                    if(mode=="unfinished"&&p>.85)break;
                    t+=(mode=="gap"&&p==.7)?.6:.15;
                    double u=mode=="back"&&p==.7?.35:mode=="retreat"&&p==.98?.8:p;
                    trace.Observe(new Point(u*400,0),mode=="unstable"&&p==.7?new Point(405,0):goal,t);
                    if(mode=="conflict"&&p==.7)trace.Observe(new Point(310,0),goal,t);
                }
                trace.Finish(memory,t,1);
                bool measured=mode=="clear"||mode=="missed"||mode=="back"||mode=="retreat";
                if(!memory.Valid()||(memory.Midflight!=null)!=(mode=="clear")||(memory.Pace.Count>0)!=measured)
                    throw new Exception("Güvenilmez yarı yol ölçümü · "+mode);
                tested++;
            }
            Check(tested==8,"Atlanan orta nokta, kısmi dönüş ve hedeften uzaklaşma geçerli genel varıştan ayrılıyor");
        }
        static void MidflightPanel(FlightTiming memory){
            Rect body;var b=SharedTimingRoute(out body);b.Mind.Travel.Timing=memory;
            var room=b.Room;var utc=room.SeenAt;var signals=new CareSignals();
            b.Duration=room.Begin(b,Place.Tunek,Act.Izliyor);b.Action=Act.Ucuyor;
            double checks=memory.Midflight.Quality.Checks;
            var baseline=memory.Midflight.Fraction;
            memory.Midflight.Fraction=.1;
            bool shown=false;
            for(int frame=0;frame<b.Duration*25;frame++){
                double age=frame/25.0;b.Elapsed=(int)age;b.Time=b.Elapsed;b.Fraction=age-b.Elapsed;
                room.Position(b,body);
                var remaining=room.ApproachRemaining(b.ObservationTime);
                if(!(remaining>=.1))continue;
                Func<bool,bool> visible=fresh=>CareReading.Read(b,utc,signals,fresh,false,utc,0,false,false,utc,0)
                    .FootContact.Contains("Hedefe yaklaşma tahmini");
                if(!visible(true)||visible(false)||remaining.Value+age>b.Duration||memory.Midflight.Quality.Checks!=checks)
                    throw new Exception("Önceki tahmin sonradan değişti veya panel kanıt üretti");
                shown=true;
            }
            memory.Midflight.Fraction=baseline;
            b.Time=b.Duration;b.Fraction=0;room.Arrive(b);
            Check(shown&&!room.ApproachRemaining(b.ObservationTime).HasValue&&memory.Valid(),
                "Kalkışta sabitlenen bellekten gelen tahmin yalnız güncel uçuş sırasında okunuyor");
        }
    }
}
