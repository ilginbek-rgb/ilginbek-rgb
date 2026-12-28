using System;
using System.Linq;
using System.Windows;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double? FootArrivalPass(FlightTiming memory,double age,double closing,double arrival,
                                      bool repeat=false,string fault="",Action afterLaunch=null){
            var start=new Point(-900,270);
            var axis=new Vector(repeat?-800:400,0);var goal=start+axis;
            var trace=new FlightTimingTrace(start,goal,repeat?200:100,0,memory,3);
            if(afterLaunch!=null)afterLaunch();
            double? result=null;
            Action<double,double,bool> sample=(f,time,aligned)=>{
                var target=goal;
                if(fault=="shift"&&f>=.8)target.X+=.5;
                var position=start+axis*f;
                for(int rep=0;rep<(repeat?5:1);rep++){
                    trace.Observe(position,target,time,fault=="absent"?(bool?)null:aligned);
                    var left=trace.TouchdownRemaining(time);
                    if(!left.HasValue)continue;
                    if(f<.95||aligned||trace.TouchdownRemaining(time+.21).HasValue||
                        result.HasValue&&!Near(result.Value,time+left.Value))
                        throw new Exception("Ayak hizası beklentisinin süresi veya dayanağı değişti");
                    result=time+left.Value;
                }
            };
            double outer=age*(1-closing);
            for(int j=1;j<=32;j++)sample(.8*j/32,outer*j/32,false);
            if(fault=="back")sample(.75,outer+.005,false);
            for(int j=1;j<=12;j++){
                if(fault=="jump"&&j<12)continue;
                sample(.8+.15*j/12,outer+(age-outer)*j/12,false);
            }
            if(fault=="recede")sample(.94,age+.005,false);
            // Alignment is interval-censored. Both sampling rates bracket
            // the same transition without using the flight phase.
            double half=repeat?.005:.015;
            double last=arrival-half;
            int steps=(int)Math.Ceiling((last-age)/.07);
            for(int j=1;j<=steps;j++)sample(.95+.047*j/steps,age+(last-age)*j/steps,false);
            if(fault=="false")sample(.98,arrival,true);
            if(fault=="gap")arrival+=.24;
            sample(1,arrival+half,true);
            if(fault=="conflict")sample(1,arrival+half,false);
            if(fault!="single")sample(1,arrival+.10,fault!="slip");
            if(fault!="aborted"){
                trace.Finish(memory,arrival+.11,1);
                trace.Finish(memory,arrival+.11,1);
            }
            if(!memory.Valid())throw new Exception("Ayak hizası belleği geçersiz");
            return result;
        }
        static void TranslatedFlightClockChecks(){
            int contacts=0,curves=0;
            foreach(double start in new[]{0.0,1000,710500.0,16777216,1e8,1e9,2e9})
            foreach(int side in new[]{-1,1}){
                var origin=new Point(-1150,30);var axis=new Vector(side*400,0);var goal=origin+axis;
                foreach(double gap in new[]{.179999,.18,.180001})foreach(double hold in new[]{.039999,.04,.040001}){
                    var memory=new FlightTiming();var trace=new FlightTimingTrace(origin,goal,100,start,memory,3);
                    Action<double,bool> frame=(t,aligned)=>{
                        var p=origin+axis*Math.Min(1,t/1.5);
                        for(int copy=0;copy<3;copy++)trace.Observe(p,goal,start+t,aligned);
                    };
                    frame(.05,false);frame(.10,false);frame(.15,false);frame(.15+gap,false);
                    for(int i=7;i<30;i++)frame(i*.05,false);
                    frame(1.5,true);frame(1.5+hold,true);
                    trace.Finish(memory,start+1.6,1);trace.Finish(memory,start+1.6,1);
                    bool expected=gap<=.18&&hold>=.04;
                    if(!memory.Valid()||memory.Midflight==null||memory.Midflight.Mass!=1||
                        (memory.Touchdown!=null)!=expected||expected&&memory.Touchdown.Moments.Mass!=1)
                        throw new Exception("Ayak hizasının zaman sınırı değişti · "+start+" / "+gap+" / "+hold);
                    contacts++;
                }
                // x(t) = t²/4 reaches the halfway plane at sqrt(2). A lost
                // fit must use the chord joining the two observed points.
                foreach(double shortStep in new[]{.18,.180001,.05,.050001,.049999}){
                    var memory=new FlightTiming();var trace=new FlightTimingTrace(origin,goal,100,start,memory,3);
                    Action<double> frame=t=>trace.Observe(origin+axis*(t*t*.25),goal,start+t,false);
                    if(shortStep>=.18){
                        for(int i=1;i<=8;i++)frame(i*shortStep);
                    }else{
                        for(int i=0;i<7;i++){frame(i*.2+shortStep);frame((i+1)*.2);}
                        frame(1.4+shortStep);
                    }
                    frame(1.6);frame(1.76);frame(1.91);frame(1.98);frame(2);
                    trace.Finish(memory,start+2,1);
                    double a=shortStep>=.18?7*shortStep:1.4,b=a+shortStep;
                    double chord=a+(2-a*a)/(b+a);
                    double expected=shortStep<=.18&&shortStep>=.05?Math.Sqrt(2):chord;
                    if(!memory.Valid()||memory.Midflight==null||
                        !(Math.Abs(memory.Midflight.Relation.Middle-expected)<.000002))
                        throw new Exception("Uçuş saatine göre eğri desteği değişti · "+start+" / "+shortStep);
                    curves++;
                }
            }
            Check(contacts==126,"126 inişte saat ve kare tekrarı, 40 ms hizalanma ve 180 ms ölçüm sınırlarını değiştirmiyor");
            Check(curves==70,"70 eğri geçişinde 180 ms ve üç kat süre oranı korunuyor, kopuk ölçümde yalnız doğru parçası kullanılıyor");
        }
        static void ProjectedTimingChecks(){
            int aligned=0,arcs=0,chords=0;
            foreach(double offset in new[]{0.0,16577.0})foreach(double length in new[]{47.0,432.0})
            for(int i=0;i<24;i++){
                double angle=i*Math.PI/12;
                var origin=new Point(-offset,.23*offset);
                var axis=new Vector(Math.Cos(angle),Math.Sin(angle))*length;
                var across=new Vector(-axis.Y,axis.X);var goal=origin+axis;
                // The last free view is exactly on the five-percent gate.
                // A free view a little farther away cannot establish entry.
                foreach(string mode in new[]{"clear","rim","wide","late","outside","distant","short"}){
                    var m=new FlightTiming();double scale=mode=="short"?10*length:length/4;
                    var flight=new FlightTimingTrace(origin,goal,scale,0,m,3);
                    var samples=new[]{.89,.79,.69,.59,.51,.42,.37,
                        mode=="wide"?.35000001:.35,.20,mode=="late"?.10000001:.10,
                        mode=="outside"?.05000001:.05,mode=="rim"?2/length:mode=="distant"?2.00001/length:0,0};
                    for(int j=0;j<samples.Length;j++)for(int copy=0;copy<3;copy++)
                        flight.Observe(goal-axis*samples[j],goal,.1*(j+1),j>=11);
                    flight.Finish(m,1.3,1);flight.Finish(m,1.3,1);
                    bool expected=mode=="clear"||mode=="rim";
                    if(!m.Valid()||(m.Touchdown!=null)!=expected||
                        !Near(m.Evidence.Sum(),mode=="short"?0:1)||expected&&
                        (!Near(m.Touchdown.Moments.Age,1.1)||!Near(m.Touchdown.Moments.Closing,2.0/11)||
                         m.Touchdown.Moments.Mass!=1))
                        throw new Exception("İzdüşüm ayak hizası kaydını değiştirdi · "+mode+" / "+i);
                    aligned++;
                }
                // Compare exact crossings with endpoints measurably beyond
                // the quarter or halfway observation window.
                foreach(string mode in new[]{"quarter","edges","early","late","wide","over"}){
                    var m=new FlightTiming();var flight=new FlightTimingTrace(origin,goal,length/4,0,m,3);
                    var samples=new[]{mode=="early"?.12499999:.125,
                        mode=="quarter"?.25:mode=="late"?.37500001:mode=="wide"?.24999999:.375,
                        mode=="quarter"?.5:mode=="over"?.75000001:.75,.86,.92,.97,1};
                    for(int j=0;j<samples.Length;j++){
                        double u=samples[j];
                        flight.Observe(origin+axis*u+across*(.12*Math.Sin(Math.PI*u)),goal,.2*(j+1));
                    }
                    flight.Finish(m,.2*samples.Length,1);
                    bool mid=mode!="wide"&&mode!="over";
                    if(!m.Valid()||!Near(m.Evidence.Sum(),1)||(m.Midflight!=null)!=mid||
                        mid&&(m.Midflight.Arc!=null)!=(mode=="quarter"||mode=="edges")||
                        mode=="quarter"&&!Near(m.Midflight.Relation.Middle,.6))
                        throw new Exception("Dönüş uçuş yayı ölçümünü değiştirdi · "+mode+" / "+i);
                    arcs++;
                }
                foreach(double side in new[]{.05,.04999999,.05000001,.03})
                foreach(int slices in new[]{1,2,7})foreach(double drift in new[]{0.0,1e-8}){
                    var m=new FlightTiming();var flight=new FlightTimingTrace(origin,goal,length/4,0);
                    double exit=side==.03?Math.Sqrt(.01-side*side)+drift:.07+drift;
                    var a=goal+side*across-.07*axis;var b=goal+side*across+exit*axis;
                    for(int j=1;j<=5;j++)flight.Observe(origin+(a-origin)*(j/5.0),goal,.25*j);
                    for(int j=1;j<=slices;j++)flight.Observe(a+(b-a)*((double)j/slices),goal,1.25+.25*j/slices);
                    flight.Observe(goal,goal,1.75);flight.Finish(m,1.75,1);
                    double rim=Math.Sqrt(Math.Max(0,(.05-side)*(.05+side)));
                    bool first=side<=.05&&(side!=.03||drift==0);
                    double expected=first?1.25+.25*(.07-rim)/(.07+exit):
                        1.5+.25*(1-.05/Math.Sqrt(exit*exit+side*side));
                    if(!m.Valid()||!Near(m.Evidence[2],1)||Math.Abs(m.Seconds[2]-expected)>1e-8)
                        throw new Exception("İzdüşüm teğet ile yakın ıskalamayı karıştırdı · "+side+" / "+i);
                    chords++;
                }
            }
            Check(aligned==672,"672 eğik inişte tekrarlanan sınır ölçümleri tek kez işleniyor, yetersiz yaklaşma ayak hizası öğretmiyor");
            Check(arcs==576,"576 uçuşta yön ve ekran konumu çeyrek ve yarı yol ölçümlerini değiştirmiyor");
            Check(chords==2304,"2.304 izdüşümde teğet, dar geçiş, ıskalama ve yeniden giriş analitik zamanla uyuştu");
        }
        static void TouchdownTimingChecks(string dir){
            ProjectedTimingChecks();
            TranslatedFlightClockChecks();
            BrakingSenseChecks();
            var bird=Fresh();var memory=bird.Mind.Travel.Timing;
            var dense=new FlightTiming();var inverse=new FlightTiming();
            var state=bird.Seed;var decision=bird.Action;var intention=bird.Mind.Intention;
            var order=new Random(62711);double error=0;int tested=0;
            for(int i=0;i<100;i++){
                double f=.09+.16*order.NextDouble(),age=2.7;
                double delay=.13+.63*(f-.17);
                double actual=age/(1-delay),other=age/(1-(.26-delay));
                var a=FootArrivalPass(memory,age,f,actual);
                var b=FootArrivalPass(dense,age,f,actual,true);
                var c=FootArrivalPass(inverse,age,f,other);
                if(i<8&&a.HasValue||a.HasValue!=b.HasValue||a.HasValue&&!Near(a.Value,b.Value))
                    throw new Exception("Kare tekrarı veya aynı iniş yeni karşılaştırma üretti");
                if(i>=50&&a.HasValue&&c.HasValue){
                    tested+=2;error+=Math.Abs(a.Value-actual)+Math.Abs(c.Value-other);
                }
            }
            var clock=memory.Touchdown;
            Check(tested>=90&&error/tested<.002&&clock.Moments.Covariance>0&&inverse.Touchdown.Moments.Covariance<0,
                "Aynı yaklaşma süresinde son bölümün hızı ile ayak hizası arasında ters ilişkiler öğrenilebiliyor");
            Check(Near(clock.Moments.Fraction,dense.Touchdown.Moments.Fraction)&&
                Near(clock.Closing.Checks,dense.Touchdown.Closing.Checks)&&
                Near(clock.Closing.Advantage,dense.Touchdown.Closing.Advantage)&&
                state==bird.Seed&&decision==bird.Action&&intention==bird.Mind.Intention,
                "Ölçek, yansıma, aralığı daraltan ölçüm ve yinelenen kareler inişin ağırlığını değiştirmiyor");
            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(copy.Valid()&&Near(clock.Moments.Covariance,copy.Touchdown.Moments.Covariance)&&
                Near(clock.Closing.Advantage,copy.Touchdown.Closing.Advantage),
                "Kapanma süresi ve karşılaştırmalı hata kanıtı geri yükleniyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Touchdown").Single().Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(old.Valid()&&old.Touchdown==null&&Near(old.RoomEstimate(4,3,false),memory.RoomEstimate(4,3,false)),
                "Önceki uçuş sürelerinden yapay ayak hizası üretilmiyor");
            copy.Touchdown.Moments.Covariance=1;bool rejected=!copy.Valid();
            copy.Touchdown.Moments=clock.Moments;copy.Touchdown.Surprise=double.NaN;
            Check(rejected&&!copy.Valid(),"Gerçekleşemeyecek ortak değişim ve sonlu olmayan sapma kaydı reddediliyor");
            copy.Touchdown.Surprise=clock.Surprise;
            var expected=FootArrivalPass(memory,2.7,.2,3.2);
            var frozen=FootArrivalPass(copy,2.7,.2,3.2,false, "",()=>copy.Touchdown=null);
            Check(expected.HasValue&&frozen.HasValue&&Near(frozen.Value,expected.Value)&&
                copy.Touchdown.Moments.Mass==1&&copy.Touchdown.Elapsed.Checks==0,
                "Kalkıştan sonra bellek değişse bile uçuş kendi ilk kaydıyla değerlendirilir");

            int controls=0;
            foreach(var fault in new[]{"back","jump","shift","recede","gap","single","conflict","slip","false","absent","aborted","ok"}){
                var blank=new FlightTiming();FootArrivalPass(blank,2.6,fault=="jump"?.06:.18,3,true,fault);
                if(fault=="ok"?blank.Touchdown!=null&&blank.Touchdown.Moments.Mass==1:
                    blank.Touchdown==null&&(fault=="aborted"||blank.Midflight!=null))controls++;
            }
            Check(controls==12,"Hedef kayması, ters geçiş, zaman kopması, tek kare, çelişkili iniş ve iptal yeni temas süresi öğretmiyor");
            FootArrivalChange();
            FootArrivalPanel();
            BrakingTransfer(dir);
        }
        // An independent synthetic stream of foot projections. A query ends
        // at the near boundary, before any sample of the eventual outcome.
        static double? ApproachClock(FlightTiming memory,double stop,double shape,int rate,int seed,
                                    bool learn=false,bool reflect=false,double lag=0,Action launched=null,bool pause=false){
            var from=new Point(-621,37);
            var goal=from+(reflect?new Vector(-960,720):new Vector(600,0));
            var trace=new FlightTimingTrace(from,goal,reflect?300:150,0,memory,3);
            if(launched!=null)launched();
            var rng=new Random(seed);
            double now=0;
            double? first=null;
            while(now<stop+lag+.17){
                now+=(.75+.5*rng.NextDouble())/rate;
                double u=Math.Max(0,1-now/stop);
                double radius=shape>0?Math.Pow(u*(1+shape*(1-u)),3):Math.Pow(u,-shape);
                var position=goal+(from-goal)*radius;
                for(int copy=0;copy<(reflect?7:1);copy++){
                    trace.Observe(position,goal,now,now>=stop+lag);
                    var left=trace.TouchdownRemaining(now);
                    if(!left.HasValue)continue;
                    if(radius>.05||now>=stop+lag||first.HasValue&&!Near(first.Value,now+left.Value))
                        throw new Exception("Frenleme öngörüsü aynı inişin sonrasından bilgi aldı");
                    first=now+left.Value;
                }
                if(pause&&radius<.14&&radius>.10){
                    trace.Observe(position,goal,now+.0001,false);
                    pause=false;
                }
                if(!learn&&radius<=.05)return first;
            }
            if(!learn)throw new Exception("Erken gözlem sınırı kaçırıldı");
            trace.Finish(memory,now,1);trace.Finish(memory,now,1);
            if(!memory.Valid())throw new Exception("Geçersiz frenleme belleği");
            return first;
        }
        static void BrakingTransfer(string dir){
            var bird=Fresh();var memory=bird.Mind.Travel.Timing;
            var repeated=new FlightTiming();var late=new FlightTiming();
            var seed=bird.Seed;var decision=bird.Action;var intention=bird.Mind.Intention;
            var order=new Random(934010);
            for(int i=0;i<56;i++){
                double total=2.8+1.4*order.NextDouble();
                int rate=i%2==0?16:21;
                double? first=ApproachClock(memory,total,.32,rate,127+i,true);
                var also=ApproachClock(repeated,total,.32,rate,127+i,true,true);
                ApproachClock(late,total,.32,rate,127+i,true,false,.12);
                if(first.HasValue!=also.HasValue||first.HasValue&&!Near(first.Value,also.Value))
                    throw new Exception("Ölçek veya tekrar, erken frenleme tahminini değiştirdi");
            }
            var strength=memory.Touchdown.Braking;var duplicate=repeated.Touchdown.Braking;
            Check(strength.Checks>12&&strength.Useful&&Near(strength.Checks,duplicate.Checks)&&
                Near(strength.Advantage,duplicate.Advantage)&&Near(strength.WeightSquares,duplicate.WeightSquares)&&
                Near(strength.GapSecond,duplicate.GapSecond),
                "Yedi kare kopyası, yansıma ve iki kez biten kayıt frenlemeye yeni kanıt eklemiyor");
            double votes=strength.Checks,weight=memory.Touchdown.Moments.Mass;
            double error=0;int forecasts=0;
            foreach(double shape in new[]{.7,.54,-1.8,-2,-2.4,-3.3})
            foreach(int rate in new[]{24,39,57})
            for(int i=0;i<10;i++){
                double stop=2.8+1.4*order.NextDouble();
                var p=ApproachClock(memory,stop,shape,rate,450+forecasts,false,true);
                if(!p.HasValue)throw new Exception("Öğrenilmiş frenleme ilk aktarımda kayboldu");
                forecasts++;error+=Math.Abs(stop-p.Value);
            }
            Check(forecasts==180&&error/forecasts<.0005&&votes==strength.Checks&&weight==memory.Touchdown.Moments.Mass&&
                bird.Seed==seed&&bird.Action==decision&&bird.Mind.Intention==intention,
                "180 yeni yaklaşmada hizalanma gelmeden ilk tahmin aktarılıyor, sorgu belleği ve kararı değiştirmiyor");
            Check(late.Touchdown.Braking.Checks>12&&!late.Touchdown.Braking.Useful&&
                !ApproachClock(late,3.8,.72,33,81).HasValue&&
                !ApproachClock(memory,3.8,-1,33,81).HasValue&&!ApproachClock(memory,3.8,-4,33,81).HasValue,
                "Geciken hiza, sabit hız ve desteklenmeyen eğride eski süre oranı yeni biçime dayatılmıyor");
            Check(ApproachClock(memory,3.8,.72,55,121).HasValue&&
                !ApproachClock(memory,3.8,.72,55,121,pause:true).HasValue&&strength.Checks==votes,
                "İki ölçüm arasındaki tek duraklama yeni şekle aktarımı kesiyor, eski kanıt değişmiyor");
            for(int i=0;i<80;i++)ApproachClock(late,2.8+1.4*order.NextDouble(),.32,27,415+i,true);
            var regained=ApproachClock(late,3.8,.72,33,81);
            Check(late.Touchdown.Braking.Useful&&regained.HasValue&&Math.Abs(regained.Value-3.8)<.001,
                "Gerçek hizalanma yeniden öngörüyle uyuştuğunda güven yeni kayıtlardan geri kazanılıyor");

            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Timing;
            var loaded=copy.Touchdown.Braking;
            var prior=ApproachClock(memory,3.7,.72,35,86);
            var frozen=ApproachClock(copy,3.7,.72,35,86,false,false,0,()=>copy.Touchdown.Braking=null);
            Check(prior.HasValue&&frozen.HasValue&&Near(prior.Value,frozen.Value)&&
                Near(votes,loaded.Checks)&&Near(strength.GapSecond,loaded.GapSecond)&&copy.Valid(),
                "Frenleme kanıtı geri yükleniyor, kalkıştan sonraki bellek değişimi ilk tahmini etkilemiyor");
            copy.Touchdown.Braking=loaded;
            loaded.GapSecond+=.01;
            bool rejected=!copy.Valid();
            loaded.GapSecond=strength.GapSecond;loaded.WeightSquares=double.NaN;
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Touchdown").Single().Element("Braking").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(rejected&&!copy.Valid()&&old.Valid()&&old.Touchdown.Braking==null&&
                Near(old.Touchdown.Elapsed.Checks,memory.Touchdown.Elapsed.Checks),
                "Tutarsız frenleme puanı reddediliyor, eski zaman belleğine başarı eklenmiyor");
        }
        static void FootArrivalChange(){
            var memory=new FlightTiming();var r=new Random(29089);
            bool protectedOnce=false,withdrew=false;int learned=0;
            for(int i=0;i<164;i++){
                double f=.09+.16*r.NextDouble(),age=2.7;
                bool reverse=i==70||i>=91;
                double arrival=age/(1-(.13+(reverse?-1:1)*.63*(f-.17)));
                var p=FootArrivalPass(memory,age,f,arrival);
                var h=memory.Touchdown;
                if(i==70)protectedOnce=h.Surprise>0&&h.Moments.Mass>20&&h.Moments.Covariance>0;
                if(i>91&&h.Moments.Mass<6&&!p.HasValue)withdrew=true;
                if(i>=156&&p.HasValue&&Math.Abs(p.Value-arrival)<.01)learned++;
            }
            Check(protectedOnce&&withdrew&&learned==8&&memory.Touchdown.Moments.Covariance<0,
                "Tek sapmada iniş geçmişi korunuyor, kalıcı ters ilişkide beklenti geri çekilip yeniden öğreniliyor");
            int shown=0;var flat=new FlightTiming();
            for(int i=0;i<90;i++){
                double age=2+.9*r.NextDouble();
                if(FootArrivalPass(flat,age,.12+.07*r.NextDouble(),age+.44).HasValue)shown++;
            }
            Check(shown==0&&Near(flat.Touchdown.Moments.Delay,.44),
                "Sabit gecikme değişken yaklaşma hızına veya uçuş süresine bağlanmıyor");
        }
        static void FootArrivalPanel(){
            var history=new FlightTiming();
            for(int i=0;i<40;i++){
                double age=i%2==0?2.3:4.5;
                FootArrivalPass(history,age,.15,age/.88);
            }
            Rect body;var b=SharedTimingRoute(out body);b.Mind.Travel.Timing=history;
            var room=b.Room;var utc=room.SeenAt;var signals=new CareSignals();
            b.Duration=room.Begin(b,Place.Tunek,Act.Izliyor);b.Action=Act.Ucuyor;
            double checks=history.Touchdown.Elapsed.Checks;int shown=0;bool reachable=false;
            for(int frame=0;frame<b.Duration*28;frame++){
                double age=frame/28.0;b.Elapsed=(int)age;b.Time=b.Elapsed;b.Fraction=age-b.Elapsed;
                room.Position(b,body);
                var remaining=room.TouchdownRemaining(b.ObservationTime);
                if(room.Touchdown)reachable=true;
                if(!remaining.HasValue)continue;
                if(reachable||room.ApproachRemaining(b.ObservationTime).HasValue)
                    throw new Exception("Birbiriyle uyuşmayan iniş evreleri");
                if(remaining<.1)continue;
                Func<bool,bool> visible=fresh=>CareReading.Read(b,utc,signals,fresh,false,utc,0,false,false,utc,0)
                    .FootContact.Contains("Ayakların dal hizasına gelme tahmini");
                if(!visible(true)||visible(false)||history.Touchdown.Elapsed.Checks!=checks)
                    throw new Exception("Panel ayak hizası belleğini değiştirdi");
                shown++;
            }
            b.Time=b.Duration;b.Fraction=0;room.Arrive(b);
            Check(shown>0&&reachable&&!room.TouchdownRemaining(b.ObservationTime).HasValue&&history.Valid(),
                "Ayak hizası tahmini yalnız son yaklaşmada, güncel ölçüm varken görünüyor");
        }
    }
}
