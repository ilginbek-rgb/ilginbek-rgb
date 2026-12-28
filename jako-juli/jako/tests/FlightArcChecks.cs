using System;
using System.Linq;
using System.Windows;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double ArcOutcome(double early,double middle,bool inverse=false){
            // Same halfway time, two continuous cues with opposing effects.
            double change=.87*early*early-.71*middle*middle;
            return 1.5/(.57+(inverse?-change:change));
        }
        static double? ArcSample(FlightTiming memory,double early,double middle,double near,
                                 bool dense=false,bool reflected=false){
            var origin=new Point(-920,263);
            double scale=dense?95:58;
            var aim=new Vector(reflected?-3.2:3.2,2.4)*scale;
            var transverse=new Vector(-aim.Y,aim.X)*(reflected?-1:1);
            var goal=origin+aim;
            var trace=new FlightTimingTrace(origin,goal,scale,0,memory,3);
            int n=dense?32:8;
            double? result=null;
            for(int j=1;j<=4*n+1;j++){
                double f=j/(double)n;
                double u=f<=2?.25*f:f<=4?.5+.225*(f-2):1;
                double arc=f<=1?early*f:f<=2?early+(middle-early)*(f-1):middle*Math.Max(0,4-f)/2;
                double age=f<=2?.75*f:f<=4?1.5+(near-1.5)*(f-2)/2:near+.05;
                for(int rep=0;rep<(dense?5:1);rep++){
                    trace.Observe(origin+aim*u+transverse*arc,goal,age);
                    var value=trace.Remaining(age);
                    if(!value.HasValue)continue;
                    if(f<2||f>4||result.HasValue&&!Near(result.Value,age+value.Value))
                        throw new Exception("Yol tahmini ölçümler arasında oynadı");
                    result=age+value.Value;
                }
            }
            trace.Finish(memory,near+.05,1);
            trace.Finish(memory,near+.05,1);
            if(!memory.Valid())throw new Exception("Geçersiz sapma belleği");
            return result;
        }
        static void FlightArcChecks(string dir){
            CrossingGeometry();
            CrossingContinuity();
            TaperedCrossings();
            TaperedSegmentBounds();
            var bird=Fresh();var memory=bird.Mind.Travel.Timing;
            var other=new FlightTiming();var reflected=new FlightTiming();var coin=new Random(8739);
            var action=bird.Action;var seed=bird.Seed;var intent=bird.Mind.Intention;
            double error=0;int tested=0;
            for(int i=0;i<100;i++){
                double a=.04+.29*coin.NextDouble(),b=.05+.27*coin.NextDouble();
                double first=ArcOutcome(a,b),second=ArcOutcome(a,b,true);
                var estimate=ArcSample(memory,a,b,first);
                var frequent=ArcSample(reflected,a,b,first,true,true);
                var inverse=ArcSample(other,a,b,second);
                if(estimate.HasValue!=frequent.HasValue||estimate.HasValue&&!Near(estimate.Value,frequent.Value))
                    throw new Exception("Ölçek, yansıma veya örnekleme sıklığı sonucu değiştirdi");
                if(i==5&&memory.Midflight.Arc.Quality.Checks!=0)
                    throw new Exception("Yeni öğrenilen uçuş kendisini doğruladı");
                if(i>=50&&estimate.HasValue&&inverse.HasValue){
                    error+=Math.Abs(estimate.Value-first)+Math.Abs(inverse.Value-second);
                    tested+=2;
                }
            }
            var history=memory.Midflight.Arc;
            Check(tested>=90&&error/tested<.015&&history.Quality.Useful&&other.Midflight.Arc.Quality.Useful,
                "Aynı yarı yol süresinde iki sapmanın zıt etkileri yeni uçuşlarda iki farklı geçmişten öğreniliyor");
            Check(Near(history.Moments.Between,reflected.Midflight.Arc.Moments.Between)&&
                Near(history.Quality.Checks,reflected.Midflight.Arc.Quality.Checks)&&
                Near(history.Quality.Advantage,reflected.Midflight.Arc.Quality.Advantage)&&
                bird.Action==action&&bird.Seed==seed&&bird.Mind.Intention==intent,
                "Yön, ölçek ve tekrarlanan kareler bağımsız uçuş sayısını veya kararı değiştirmiyor");
            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Timing;
            var moments=copy.Midflight.Arc.Moments;
            Check(copy.Valid()&&Near(moments.EarlyEffect,history.Moments.EarlyEffect)&&
                Near(moments.MiddleEffect,history.Moments.MiddleEffect)&&
                Near(copy.Midflight.Arc.Quality.Advantage,history.Quality.Advantage),
                "İki sapmanın süreyle bağlantısı ve bağımsız doğrulamaları kayıttan dönebiliyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Midflight").Single().Element("Arc").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(legacy.Valid()&&legacy.Midflight.Arc==null&&Near(legacy.Midflight.Fraction,memory.Midflight.Fraction),
                "Eski kaydın orta nokta süresinden iki yeni konum uydurulmuyor");
            copy.Midflight.Arc.Moments.Early=double.NaN;
            Check(!copy.Valid(),"Geçersiz ara konum ortalaması reddediliyor");
            var invalid=new ArcMoments{Mass=12,Early=.5,Middle=.5,Fraction=.5,
                EarlyVariance=.04,MiddleVariance=.04,FractionVariance=.04,
                Between=.035,EarlyEffect=.035,MiddleEffect=-.035};
            Check(!invalid.Valid(),"Tek tek mümkün görünen ama aynı anda oluşamayacak üç ilişki reddediliyor");
            ArcGaps(history);
            double old=history.Moments.Fraction;
            ArcSample(memory,.24,.18,4.7);
            Check(history.Moments.Mass>20&&Math.Abs(history.Moments.Fraction-old)<.012&&history.Quality.Useful,
                "Tek geç varış önceki yol ilişkisini silmiyor");
            int recovered=0;double later=0;
            for(int i=0;i<140;i++){
                double a=.04+.29*coin.NextDouble(),b=.05+.27*coin.NextDouble();
                double actual=ArcOutcome(a,b,true);
                var time=ArcSample(memory,a,b,actual);
                if(i>=110&&time.HasValue){later+=Math.Abs(time.Value-actual);recovered++;}
            }
            Check(recovered>=25&&later/recovered<.025&&history.Moments.EarlyEffect<0,
                "Bağımsız ters sonuçlar biriktiğinde aynı yol biçimiyle yeni süre bağı kurulabiliyor");
        }
        // Generate hidden paths in a separate clock. Only displayed
        // positions and their observation times enter the flight trace.
        static void CrossingGeometry(){
            foreach(string kind in new[]{"straight","turn","accelerating","cubic","sine","corner"}){
                double timing=0,offsets=0,linearTime=0,linearOffsets=0;
                for(int n=0;n<120;n++){
                    var rng=new Random(31901+n*859);
                    double duration=3+1.5*rng.NextDouble();
                    var start=new Point(-1037,334);
                    var heading=new Vector(n%2==0?3:-3,4)*(50+120*rng.NextDouble());
                    var side=new Vector(-heading.Y,heading.X)*(n%3==0?-1:1);
                    double q=(n%2==0?1:-1)*(.18+.21*rng.NextDouble());
                    Func<double,double> forward=u=>kind=="straight"||kind=="turn"?u:
                        kind=="sine"?u+.1*Math.Sin(Math.PI*u):
                        kind=="corner"?u<.44?.8*u:.352+(u-.44)*.648/.56:
                        u+q*u*(u-1)*(kind=="cubic"?1+.5*u:1);
                    Func<double,double> lateral=u=>kind=="straight"?0:
                        kind=="corner"?Math.Min(.38*u,.36*(1-u)):
                        kind=="sine"?.19*Math.Sin(Math.PI*u):.71*u*(1-u)*(kind=="cubic"?1-.5*u:1);
                    var trial=new MidflightTrial(start,start+heading,3,null);
                    double elapsed=0;var last=start;
                    while(elapsed<duration*.86){
                        double at=elapsed+(.58+.84*rng.NextDouble())/(10+n%6);
                        double u=at/duration;
                        var end=start+forward(u)*heading+lateral(u)*side;
                        trial.Observe(last,end,elapsed,at);
                        double prior=elapsed/duration;
                        foreach(double mark in new[]{.25,.5}){
                            if(forward(prior)>=mark||forward(u)<mark)continue;
                            double a=prior,b=u;
                            for(int k=0;k<50;k++){
                                double mid=.5*(a+b);
                                if(forward(mid)<mark)a=mid;else b=mid;
                            }
                            double f=(mark-forward(prior))/(forward(u)-forward(prior));
                            double line=lateral(prior)+f*(lateral(u)-lateral(prior));
                            double z=lateral(b),signal=z*z/(1+z*z);
                            linearOffsets+=Math.Abs(line*line/(1+line*line)-signal);
                            offsets+=Math.Abs((mark==.25?trial.Arc.Early:trial.Arc.Middle)-signal);
                            if(mark!=.5)continue;
                            if(!(trial.Halfway>=elapsed&&trial.Halfway<=at))
                                throw new Exception("Yarı yol saati iki ölçümün dışında");
                            timing+=Math.Abs(trial.Halfway-duration*b);
                            linearTime+=Math.Abs(elapsed+f*(at-elapsed)-duration*b);
                        }
                        last=end;elapsed=at;
                    }
                    if(!trial.Arc.Measured||!trial.Confirmed(duration))throw new Exception("Eksik geçiş ölçümü");
                }
                bool exact=kind!="sine";
                Check(exact?timing<1e-8&&offsets<1e-8:
                    timing<.02*linearTime&&offsets<.02*linearOffsets,
                    "Düzensiz örneklenen 120 uçuşta zaman ve iki yanal sapma aynı yoldan ölçülüyor · "+kind);
            }
        }

        static void TaperedCrossings(){
            // Exactly four measured steps. Choose the aim so that the
            // analytic curve crosses halfway inside the last step. No
            // post-crossing frame or flight schedule is available.
            int paths=0,partial=0;
            foreach(int hz in new[]{11,15,19,30,60,120})foreach(int direction in new[]{-1,1})
            foreach(double scale in new[]{.7,1.6})foreach(int sign in new[]{-1,1})
            foreach(double mark in new[]{3.1,3.35,3.65,3.9}){
                var start=new Point(-950,320);
                var axis=new Vector(direction*30,40)*scale;
                var side=new Vector(-axis.Y,axis.X);
                Func<double,double> bend=t=>sign*.08*t*t*(1-t/15);
                double length=2*(mark+bend(mark));
                var trial=new MidflightTrial(start,start+length*axis,3,null);
                var prior=start;
                for(int i=1;i<=4;i++){
                    var point=start+i*axis+bend(i)*(axis+side);
                    trial.Observe(prior,point,(i-1.0)/hz,i/(double)hz);
                    prior=point;
                }
                double cross=bend(mark)/length;
                // In one geometry the first quarter falls between a point
                // before 1/8 and one after 1/4. The halfway time is still
                // supported, but no pair of offsets can be learned.
                bool missed=(1+bend(1))<length/8&&(2+bend(2))>=length/4;
                if(missed)partial++;
                if(!trial.Confirmed(8.0/hz)||Math.Abs(trial.Halfway*hz-mark)>1e-8||trial.Arc.Measured==missed||
                    (missed?trial.Arc.Middle!=0:Math.Abs(trial.Arc.Middle-cross*cross/(1+cross*cross))>1e-9))
                    throw new Exception("Azalan ivmede orta noktanın zamanı ve konumu ayrıldı");
                paths++;
            }
            Check(paths==192&&partial==24,"192 seyrek geçişte yarı yol zamanı ölçülüyor, ilk kesiti eksik 24 geçişte sapma çifti üretilmiyor");
        }

        static void TaperedSegmentBounds(){
            int cases=0;
            foreach(double sign in new[]{-1.0,1.0})
            foreach(string kind in new[]{"weak","limit","opposite","gap","corner","abrupt"}){
                var samples=new FlightSamples();
                var axis=new Vector(1,0);
                double[] gaps={.015,.015,.045,.135};
                if(kind=="gap")gaps[1]=.21;
                double first=kind=="weak"?1.71:kind=="opposite"?1.5:kind=="corner"?0:1.95;
                double[] bends={0,first,1.65,kind=="abrupt"?.3:1};
                double speed=4;
                var segment=default(FlightSegment);
                for(int i=0;i<4;i++){
                    if(i>0)speed+=sign*bends[i]*(gaps[i]+gaps[i-1]);
                    double step=speed*gaps[i];
                    segment=samples.Observe(step*axis,axis,step,gaps[i]);
                }
                // At the cadence limit, the final bend cannot change sign.
                // A weaker earlier trend limits the slope, an opposing one
                // supports only constant acceleration. A broken trace is linear.
                double trend=kind=="limit"?-1/(.045+2*.135):kind=="weak"?-.06/.075:0;
                bool measured=kind=="limit"||kind=="weak"||kind=="opposite";
                foreach(double f in new[]{.125,.5,.875}){
                    double expected=measured?sign*f*(f-1)*.135*.135*(1+(.045+f*.135)*trend):0;
                    if((segment.Correction(f)-axis*expected).Length>1e-10)
                        throw new Exception("Seyrek ivme ölçümünde değişim sınırı aşıldı · "+kind);
                }
                cases++;
            }
            Check(cases==12,"12 kesitte seyrek ivme değişimi önceki ölçümle sınırlı, kopuk veya ani dönüşte eğri eklenmiyor");
        }

        static void CrossingContinuity(){
            var axis=new Vector(1,0);
            foreach(string mode in new[]{"gap","step","back","rest","jerk"}){
                var samples=new FlightSamples();
                var chord=default(FlightSegment);
                for(int i=1;i<=8;i++){
                    double x=.011+.002*i;
                    chord=samples.Observe(new Vector(x,.004*i),axis,x,.05);
                }
                if(chord.Fraction(.5)<=.5||chord.Correction(.5).Length<=0)
                    throw new Exception("Sürekli ivme ölçülemedi");
                double dt=mode=="gap"?.21:mode=="step"?.01:.05;
                double progress=mode=="back"?-.01:mode=="rest"?0:.029;
                var interrupted=samples.Observe(new Vector(progress,mode=="jerk"?-.02:.036),axis,progress,dt);
                if(interrupted.Fraction(.5)!=.5||interrupted.Correction(.5).LengthSquared!=0)
                    throw new Exception("Kopuk ölçümler arasında eğri kuruldu · "+mode);
            }
            var unsafeFit=FlightSegment.Fit(new Vector(.075,0),new Vector(.04,0),axis,.1,.2);
            Check(unsafeFit.Fraction(.4)==.4&&unsafeFit.Correction(.4).LengthSquared==0,
                "Ölçüm kesildiğinde veya ileri geçiş belirsizleştiğinde yalnız iki konum arasındaki doğru kullanılıyor");
        }

        static void ArcGaps(FlightArc history){
            var origin=new Point();var goal=new Point(400,0);
            int measured=0,clocks=0;
            foreach(var kind in new[]{"skip","back","same","miss","stop"}){
                var memory=new FlightTiming();
                var trace=new FlightTimingTrace(origin,goal,100,0,memory,3);
                double time=0;
                foreach(double p in new[]{.1,.2,.3,.4,.51,.61,.8,.96,1}){
                    if(kind=="skip"&&(p==.2||p==.3))continue;
                    if(kind=="miss"&&(p==.4||p==.51||p==.61))continue;
                    if(kind=="stop"&&p>.61)break;
                    time+=.12;
                    trace.Observe(new Point(p*400,0),goal,time);
                    if(kind=="back"&&p==.3)trace.Observe(new Point(84,0),goal,time+=.06);
                    if(kind=="same"&&p==.61)trace.Observe(new Point(285,0),goal,time);
                }
                trace.Finish(memory,time,1);
                bool clock=kind=="skip"||kind=="back";
                if(!memory.Valid()||clock!=(memory.Midflight!=null)||clock&&memory.Midflight.Arc!=null)
                    throw new Exception("Bozuk sapma ölçümü "+kind);
                if(memory.Midflight!=null)clocks++;
                if(memory.Pace.Count>0)measured++;
            }
            Check(clocks==2&&measured==3,
                "Atlanan veya geri geçilen ilk kesit yalnız sapma öğrenmesini engelliyor, çelişkili ve yarım iz öğrenilmiyor");
            var curved=new ArcMoments();
            for(int i=0;i<50;i++){
                double a=i%2==0?.02:.11;
                curved.Learn(a,a,.4+a,1);
            }
            Check(curved.Valid()&&curved.Estimate(.03,.03,1)>0&&curved.Estimate(.03,.09,1)==0,
                "Birlikte değişen iki sapmanın ayrı etkileri hiç görülmediyse yeni birleşime taşınmıyor");
            var temporary=new FlightArc{Moments=history.Moments,Quality=history.Quality};
            var trial=new ArcTrial(temporary);
            temporary.Moments=new ArcMoments();temporary.Quality=new PaceComparison();
            trial.Observe(new Vector(80,48),new Vector(120,72),new Vector(.0025,0),.2,.3);
            trial.Complete(new Vector(160,88),new Vector(240,72),new Vector(.0025,0),.5,1.5);
            Check(trial.Measured&&Near(trial.Early,.0225/1.0225)&&Near(trial.Middle,.04/1.04)&&trial.Prediction>0,
                "Kesitler iki gerçek ölçüm arasından hesaplanıyor, kadrajda en yakın kareye yuvarlanmıyor");
            double checks=history.Quality.Checks;
            var frozen=trial.Revise(null,3.8);
            Check(frozen>1.5&&frozen<3.6&&Enumerable.Range(0,100).All(i=>trial.Revise(null,3.8)==frozen)&&
                history.Quality.Checks==checks,"Kalkıştan sonra belleğin değişmesi ve tahminin yeniden okunması ek kanıt üretmiyor");
            var level=new FlightTiming();
            for(int i=0;i<60;i++)ArcSample(level,.1,.18,2.4+.3*(i%2));
            Check(level.Midflight.Arc.Quality.Checks==0&&level.Midflight.Arc.Moments.Mass>12,
                "Gözlenen iki sapma sabitse değişken varış süreleriyle yapay bir bağ kurulmuyor");
        }
    }
}
