using System;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void BrakingSenseChecks(){
            // Analytic paths neither call the room planner nor expose their
            // exponent, endpoint time or sampling interval to the learner.
            foreach(double power in new[]{1.0,1.5,2.0,3.0}){
                var rng=new Random(83913);double miss=0,midpoint=0,near=0,outer=0;
                int changed=0;
                for(int n=0;n<240;n++){
                    double total=2.95+2*rng.NextDouble();
                    double period=.029+.050*rng.NextDouble(),now=0,previous=1,crossing=0;
                    var trial=new TouchdownTrial(null);
                    while(now<total+.16){
                        double then=now+period*(.65+.70*rng.NextDouble());
                        double radius=Math.Pow(Math.Max(0,1-then/total),power);
                        if(radius<=.05&&previous>.05)crossing=now+(then-now)*(previous-.05)/(previous-radius);
                        trial.Observe(previous,radius,now,then,crossing,then>=total);
                        previous=radius;now=then;
                    }
                    double middle=.5*(trial.Contact+trial.LastFree);
                    if(!(trial.LastFree<trial.Alignment&&trial.Alignment<=trial.Contact&&
                        trial.LastFree<total&&total<=trial.Contact))throw new Exception("İniş zamanı ölçülen aralık dışında");
                    if(!Near(middle,trial.Alignment))changed++;
                    midpoint+=Math.Abs(middle-total);miss+=Math.Abs(trial.Alignment-total);
                    near+=Math.Abs(trial.Near-total*(1-Math.Pow(.05,1/power)));
                    outer+=Math.Abs(trial.Near*(1-trial.Closing)-total*(1-Math.Pow(.20,1/power)));
                }
                if(power==1)Check(changed==0&&Near(miss,midpoint),
                    "Sabit hızlı son kesitte frenleme kanıtı oluşmuyor");
                else Check(changed>200&&miss<midpoint*.22&&near/240<.00012&&outer/240<.00012,
                    "Düzensiz örneklenen 240 inişte yaklaşma süreleri ve ayak hizası ölçüm aralığında kalıyor · "+power);
            }
            BrakeControls();
            SparseBrakeChecks();
            ChangingBrakeChecks();
            TaperedBrakeChecks();
            SharedApproachClock();
            ConstantChordTime();
            ProjectedApproachChecks();
            AmbiguousTurnChecks();
            BrakingMemory();
        }

        // Two free samples inside the near circle. The earlier ones
        // supply the curvature. Keep the final free measurement separate.
        static void SparseBrakeChecks(){
            foreach(var mode in new[]{"clear","missing","perturb","offset","overshoot","gap"}){
                var brake=new BrakingSense();
                foreach(double t in new[]{2.48,2.60,2.73,2.85,2.96}){
                    if(mode=="missing"&&t==2.48)continue;
                    double remaining=3-t;
                    double radius=remaining*remaining*(.9-.5*remaining);
                    if(mode=="perturb"&&t==2.96)radius+=.001;
                    if(mode=="offset")radius+=.002;
                    if(mode=="gap"&&t==2.73)brake.Free(t-.01,double.NaN);
                    brake.Free(t,radius);
                }
                double end=mode=="overshoot"?2.99:3.11;
                double time=brake.Alignment(2.96,end,0);
                if(!Near(time,mode=="clear"?3:.5*(2.96+end))||
                    !Near(brake.Alignment(2.96,end,.0005),.5*(2.96+end)))
                    throw new Exception("Seyrek yaklaşma denetimi · "+mode);
            }
            Check(true,"Son serbest ölçüm ve durma konumu ayrı sınanıyor, kopuk veya hedefi kaçıran yaklaşma eski aralığı koruyor");

            var rng=new Random(4711);
            for(int j=0;j<320;j++){
                double stop=2.8+2.35*rng.NextDouble();
                double rate=.6+1.6*rng.NextDouble();
                var brake=new BrakingSense();double last=0;
                for(int k=5;k>=1;k--){
                    double u=(k-.7+.1*rng.NextDouble())*.091/stop;
                    last=stop*(1-u);
                    brake.Free(last,u*u*(1+rate*(1-u)));
                }
                double at=brake.Alignment(last,stop,0);
                if(at>stop||Math.Abs(at-stop)>1e-10||
                    Math.Abs(brake.Alignment(last,stop+.038,0)-stop)>1e-10||
                    brake.Alignment(last,stop-.00001,0)>stop-.00001)
                    throw new Exception("İlk hizalı karenin zaman sınırı");
            }
            Check(true,"320 son yaklaşmada gerçek duruş tam kare sınırında da aralık içinde kalıyor");
        }

        static void ChangingBrakeChecks(){
            foreach(bool power in new[]{false,true})foreach(double step in new[]{.10,.04}){
                const int count=720;
                var rng=new Random(38771);double error=0;int confirmed=0;
                for(int i=0;i<count;i++){
                    double stop=2.8+2.35*rng.NextDouble();
                    double rate=.6+1.6*rng.NextDouble(),now=0,previous=1,crossed=0;
                    var trial=new TouchdownTrial(null);
                    while(now<stop+.26){
                        double end=now+step*(.62+.76*rng.NextDouble());
                        double u=Math.Max(0,1-end/stop);
                        double radius=power?Math.Pow(u,1.3+.5*rate):u*u*(1+rate*(1-u));
                        if(radius<=.05&&previous>.05)crossed=now+(end-now)*(previous-.05)/(previous-radius);
                        trial.Observe(previous,radius,now,end,crossed,end>=stop);
                        previous=radius;now=end;
                    }
                    if(!trial.ConfirmedNear.HasValue)continue;
                    if(!(trial.LastFree<trial.Alignment&&trial.Alignment<=trial.Contact))
                        throw new Exception("Ayak hizalanması serbest ve ilk hizalı ölçümün dışında");
                    error+=Math.Abs(trial.Alignment-stop);confirmed++;
                }
                Check(confirmed==count&&error/count<.0004,
                    "Değişken frenleme · "+(power?"kuvvet eğrisi":"kübik eğri")+" · "+(int)(1/step)+
                    " Hz · 720 inişte ortalama hata "+(1000*error/count).ToString("F5")+" ms");
            }
        }

        static void TaperedBrakeChecks(){
            // Only a,b,c define this curve. Either surrounding observation
            // can veto it, even with no change to the aligned measurement.
            foreach(string mode in new[]{"clean","edge","tiny","first","last","gap","uneven","early","flat","offset"}){
                var brake=new BrakingSense();
                double free=mode=="tiny"?2.9999:2.94;
                foreach(double t in new[]{mode=="uneven"?2.669:2.56,2.67,2.76,2.85,free}){
                    double left=3-t;
                    double radius=Math.Pow(left*(1.3-.5*left),3);
                    if(mode=="first"&&t==2.56)radius+=.02;
                    if(mode=="last"&&t==free)radius*=1.24;
                    if(mode=="gap"&&t==2.85)brake.Free(t-.01,double.NaN);
                    if(mode=="flat")radius=Math.Pow(left,5);
                    brake.Free(t,radius);
                }
                double aligned=mode=="edge"?3:mode=="early"?2.99:3.11;
                double expected=mode=="clean"||mode=="edge"||mode=="tiny"?3:.5*(free+aligned);
                if(!Near(brake.Alignment(free,aligned,mode=="offset"?.0005:0),expected))
                    throw new Exception("Frenleme kanıtı · "+mode);
            }
            Check(true,"Son iki serbest ölçümden biri belirsizse yalnız bağımsız doğrulanan ayak hizası kullanılıyor");

            // Vary both the sampling phase and the deceleration. Only
            // projected positions and the alignment flag reach the trace.
            foreach(int hz in new[]{13,24,51}){
                var rng=new Random(416031);
                foreach(bool quintic in new[]{false,true}){
                    double error=0;
                    for(int i=0;i<240;i++){
                        double stop=2.6+1.6*rng.NextDouble(),at=0,weight=.25+.65*rng.NextDouble();
                        var memory=new FlightTiming();
                        var start=new Point(940,122);var target=new Point(400,842);
                        var trace=new FlightTimingTrace(start,target,150,0,memory,3);
                        while(at<stop+.17){
                            at+=(.68+.64*rng.NextDouble())/hz;
                            double u=Math.Max(0,1-at/stop);
                            double radius=quintic?u*u*u*(10-u*(15-6*u)):Math.Pow(u*(1+weight*(1-u)),3);
                            var point=target+(start-target)*radius;
                            for(int read=0;read<(i%2==0?1:7);read++)trace.Observe(point,target,at,at>=stop);
                        }
                        trace.Finish(memory,at,1);
                        if(!memory.Valid()||memory.Touchdown==null||!Near(memory.Touchdown.Moments.Mass,1))
                            throw new Exception("Tek uçuşun bellek ağırlığı");
                        var observed=memory.Touchdown.Moments;
                        error+=Math.Abs(observed.Age+observed.Delay-stop);
                    }
                    Check(error/240<.0002,"Yavaşlayarak konulan 240 uçuşta ayak hizası bellekte bir kez ölçülüyor · "+
                        hz+" Hz · "+(quintic?"beşinci derece":"değişen hız")+" · ortalama hata "+
                        (1000*error/240).ToString("F5")+" ms");
                }
            }
        }

        static void SharedApproachClock(){
            int corrected=0,retained=0;
            foreach(double total in new[]{2.91,3.8,4.85})
            foreach(double step in new[]{.065,.104,.129})
            foreach(string mode in new[]{"complete","absent","single","late","slip","moved","conflict"}){
                var target=new Point(75,90);var path=new Vector(-320,240);
                var m=new FlightTiming();var trace=new FlightTimingTrace(target+path,target,100,0,m,3);
                double entry=total*(1-Math.Sqrt(.05)),chord=0,prior=1;
                for(int i=1;i*step<total;i++){
                    double time=i*step,f=1-time/total,r=f*f;
                    if(prior>.05&&r<=.05)chord=time-step+step*(prior-.05)/(prior-r);
                    prior=r;
                    var position=target+path*r;
                    for(int j=0;j<3;j++)trace.Observe(position,target,time,mode=="absent"?(bool?)null:false);
                }
                trace.Observe(target,target,total,true);
                if(mode=="conflict")trace.Observe(target,target,total,false);
                if(mode!="single")trace.Observe(target,mode=="moved"?target+new Vector(.25,0):target,total+.06,mode!="slip");
                double finish=total+(mode=="late"?.27:.08);
                trace.Finish(m,finish,1);trace.Finish(m,finish,1);
                bool complete=mode=="complete";
                double expected=complete?entry:chord;
                if(Math.Abs(entry-chord)<1e-7||!m.Valid()||!Near(m.Seconds[2],expected)||
                    !Near(m.Evidence[2],1)||!Near(m.Detail[2].TimeMean*16,expected)||
                    m.Pace.Count!=1||!Near(m.Pace[0].Mean,expected)||m.Midflight==null||
                    !Near(m.Midflight.Relation.Arrival,expected)||complete!=(m.Touchdown!=null)||
                    complete&&!Near(m.Touchdown.Moments.Age,expected))
                    throw new Exception("Yaklaşma belleğinde ortak sınır · "+mode+" / "+total+" / "+step);
                if(complete)corrected++;else retained++;
            }
            Check(corrected==9&&retained==54,
                "Dokuz doğrulanmış inişte yaklaşma ve ayaklar aynı giriş anını kullanır, 54 eksik gözlemde yol ölçümü korunur");
        }

        static void AmbiguousTurnChecks(){
            // The lengths still show smooth braking, but the lateral
            // change reverses. Direction cannot predict the final chord.
            foreach(double side in new[]{0,.12}){
                var brake=new BrakingSense();
                var end=new Vector(side==0?.17:.15,side);
                var c=end+new Vector(.10,0);
                var b=c+new Vector(.096,.072);
                var a=b+new Vector(.14,0);
                brake.Segment(a.Length,b.Length,1,b-a,a);
                brake.Segment(b.Length,c.Length,1,c-b,b);
                brake.Segment(c.Length,end.Length,1,end-c,c);
                double chord=side==0?2.7:2.9;
                double expected=side==0?2+.14/(.11+Math.Sqrt(.11*.11-.0028)):chord;
                Check(Math.Abs(brake.Crossing(2,c.Length,.2,chord)-expected)<1e-10,
                    side==0?"Yön belirsizken doğrulanan doğrusal frenleme korunur":
                    "Yön ve radyal hız birlikte belirsizken geometrik kesişim korunur");
            }
        }

        static void ProjectedApproachChecks(){
            // The analytic crossing times are kept out of the samples.
            // One path turns as it slows. The other brakes along a line
            // that misses the centre, then closes the last lateral gap.
            foreach(bool turn in new[]{true,false}){
                var rng=new Random(turn?487301:904297);
                int confirmed=0,withheld=0;
                for(int trial=0;trial<240;trial++){
                    double side=turn?.23+.54*rng.NextDouble():.014+.031*rng.NextDouble();
                    double total=3.1+1.9*rng.NextDouble(),width=350+970*rng.NextDouble();
                    double angle=2*Math.PI*rng.NextDouble(),stamp=trial%3==0?710500:0;
                    var axis=new Vector(Math.Cos(angle),Math.Sin(angle));
                    var cross=new Vector(-axis.Y,axis.X)*(trial%2==0?1:-1);
                    var target=new Point(-141,283);
                    Func<double,Point> path=u=>target+width*(axis*(u*u)+cross*(turn?side*u:side));
                    Func<double,double> entry=r=>{
                        double c=side*side,q=r*r*(1+c);
                        double u2=turn?2*q/(c+Math.Sqrt(c*c+4*q)):Math.Sqrt(q-c);
                        return total*(1-Math.Sqrt(u2));
                    };
                    var from=path(1);
                    double scale=(from-target).Length/4;
                    var verified=new FlightTiming();var unknown=new FlightTiming();
                    var f=new FlightTimingTrace(from,target,scale,stamp,verified,3);
                    var g=new FlightTimingTrace(from,target,scale,stamp,unknown,3);
                    double t=0,chord=0;
                    var previous=from;
                    while(t<total){
                        double last=t;
                        t=Math.Min(total,t+.045+.085*rng.NextDouble());
                        var at=path(1-t/total);
                        if(chord==0&&(at-target).Length<=.2*scale){
                            double low=0,high=1;
                            for(int k=0;k<40;k++){
                                double f0=(low+high)/2;
                                if((previous+f0*(at-previous)-target).Length>.2*scale)low=f0;else high=f0;
                            }
                            chord=last+(t-last)*high;
                        }
                        previous=at;
                        for(int copy=0;copy<=trial%4;copy++)f.Observe(at,target,stamp+t,false);
                        g.Observe(at,target,stamp+t,false);
                    }
                    f.Observe(target,target,stamp+total+.06,true);
                    g.Observe(target,target,stamp+total+.06,true);
                    f.Observe(target,target,stamp+total+.12,true);
                    g.Observe(target,target,stamp+total+.12,false);
                    f.Finish(verified,stamp+total+.15,1);g.Finish(unknown,stamp+total+.15,1);
                    double near=entry(.05),outer=entry(.20);
                    if(!verified.Valid()||!unknown.Valid()||verified.Touchdown==null||unknown.Touchdown!=null||
                        Math.Abs(unknown.Seconds[2]-chord)>1e-8||verified.Touchdown.Moments.Mass!=1||Math.Abs(verified.Seconds[2]-near)>1e-8||
                        Math.Abs(verified.Touchdown.Moments.Age-near)>1e-8||
                        Math.Abs(verified.Touchdown.Moments.Closing-(near-outer)/near)>1e-8)
                        throw new Exception("İki boyutlu yaklaşma sınırı · "+trial+" / "+turn);
                    confirmed++;
                    if(Math.Abs(unknown.Seconds[2]-near)>1e-7)withheld++;
                }
                Check(confirmed==240&&withheld>225,"Yüzde 20 ve 5 sınırları yalnız doğrulanmış ayak hizasında düzeliyor · "+
                    (turn?"240 dönüşlü yaklaşma":"240 eğik frenleme"));
            }
        }

        static void ConstantChordTime(){
            int n=0;
            foreach(double lateral in new[]{.5,2,8,12,16,19.5})
            foreach(int hz in new[]{9,17,29,60,120})
            foreach(double duration in new[]{2.91,3.8,4.85}){
                var target=new Point(-141,283);
                double extent=Math.Sqrt(400*400-lateral*lateral);
                var from=target+new Vector(extent,lateral);
                var m=new FlightTiming();var trace=new FlightTimingTrace(from,target,100,0,m,3);
                // Distance to the target slows even though the body travels
                // at constant speed along the off-centre line.
                for(int i=1;i<duration*hz;i++)
                    trace.Observe(from-new Vector(extent*i/(duration*hz),0),target,i/(double)hz,false);
                trace.Observe(target+new Vector(0,lateral),target,duration,false);
                for(int i=1;i<=5;i++)
                    trace.Observe(target+new Vector(0,lateral*Math.Max(0,1-i*.25)),target,duration+i*.06,i>=4);
                trace.Finish(m,duration+.3,1);
                double near=duration*(1-Math.Sqrt(20*20-lateral*lateral)/extent);
                double outer=duration*(1-Math.Sqrt(80*80-lateral*lateral)/extent);
                if(!m.Valid()||m.Touchdown==null||Math.Abs(m.Seconds[2]-near)>1e-8||
                    Math.Abs(m.Touchdown.Moments.Age-near)>1e-8||
                    Math.Abs(m.Touchdown.Moments.Closing-(near-outer)/near)>1e-8)
                    throw new Exception("Eğik hareket frenleme sayıldı · "+lateral+" / "+hz);
                n++;
            }
            Check(n==90,"Sabit hızlı 90 eğik yaklaşmada her iki sınır da gerçek kesişim zamanını korur");
        }

        static void BrakeControls(){
            var sample=new BrakingSense();
            sample.Free(2.7,.045);sample.Free(2.8,.020);
            bool sparse=Near(sample.Alignment(2.8,2.96,0),2.88);
            sample.Free(2.9,.005);
            Check(sparse&&Near(sample.Alignment(2.9,3.06,0),3)&&
                Near(sample.Alignment(2.9,2.98,0),2.94)&&Near(sample.Alignment(2.9,3.06,.0005),2.98),
                "İki ölçüm, aralığı aşan kestirim ve hedefin yanındaki hizalanma orta noktayı koruyor");
            sample.Free(2.94,.008);
            Check(Near(sample.Alignment(2.94,3.08,0),3.01),"Hedeften uzaklaşmak önceki fren tahminini geçersiz kılıyor");
            var curved=new BrakingSense();
            curved.Segment(.16,.1225,.1);curved.Segment(.1225,.09,.1);curved.Segment(.09,.0625,.1);
            double chord=.20+.01/.0275*.1;
            Check(Near(curved.Crossing(.20,.09,.08,chord),.8-2*Math.Sqrt(.08))&&
                Near(curved.Crossing(.20,.09,.08,chord-.01),chord-.01),
                "Yavaşlayan doğrusal yaklaşmada ara zaman düzeliyor, eğik kirişin daha erken kesişimi korunuyor");
        }

        static void BrakingMemory(){
            var a=new FlightTiming();var b=new FlightTiming();
            var rng=new Random(760001);int forecasts=0;double error=0;
            for(int i=0;i<100;i++){
                double total=2.9+1.9*rng.NextDouble(),at=0;
                var from=new Point(-141,283);var here=from+new Vector(600,0);var there=from+new Vector(-960,720);
                var single=new FlightTimingTrace(from,here,150,0,a,3);
                var repeated=new FlightTimingTrace(from,there,300,0,b,3);
                double? first=null;
                while(at<total+.17){
                    at+=.037+.050*rng.NextDouble();
                    double r=Math.Pow(Math.Max(0,1-at/total),2);
                    single.Observe(here+(from-here)*r,here,at,at>=total);
                    for(int j=0;j<7;j++)repeated.Observe(there+(from-there)*r,there,at,at>=total);
                    double? expected=single.TouchdownRemaining(at),also=repeated.TouchdownRemaining(at);
                    if(expected.HasValue!=also.HasValue||expected.HasValue&&Math.Abs(expected.Value-also.Value)>1e-7)
                        throw new Exception("Tekrar, yön veya uzaklık iniş zamanını değiştirdi");
                    if(!expected.HasValue)continue;
                    if(at>=total||first.HasValue&&!Near(first.Value,at+expected.Value))
                        throw new Exception("Önceki tahmin kendi sonucuyla değiştirildi");
                    first=at+expected.Value;
                }
                if(i>=40&&first.HasValue){forecasts++;error+=Math.Abs(first.Value-total);}
                single.Finish(a,at,1);repeated.Finish(b,at,1);repeated.Finish(b,at,1);
                if(!a.Valid()||!b.Valid()||a.Touchdown==null||b.Touchdown==null||
                    a.Touchdown.Moments.Mass!=Math.Min(i+1,24)||
                    !Near(a.Touchdown.Moments.Fraction,b.Touchdown.Moments.Fraction)||
                    !Near(a.Touchdown.Moments.Delay,b.Touchdown.Moments.Delay)||
                    !Near(a.Touchdown.Elapsed.Checks,b.Touchdown.Elapsed.Checks))
                    throw new Exception("İniş öğrenmesi geçmişi veya tekil karşılaşma sayısı uyuşmadı");
            }
            Check(forecasts==60&&error/forecasts<.0005,
                "Yedi tekrar ve yansıtılmış eğik yolda aynı öğrenme, 60 yeni inişte sabit kalan erken tahmin");
        }
    }
}
