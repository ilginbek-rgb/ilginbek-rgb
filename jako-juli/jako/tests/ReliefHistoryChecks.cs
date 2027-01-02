using System;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void SameRelief(ReliefHistory.Estimates a,ReliefHistory.Estimates b){
            if(!NearToe(a.Mean,b.Mean)||!NearToe(a.Previous,b.Previous)||
                !NearToe(a.Start,b.Start)||!NearToe(a.Both,b.Both)||!NearToe(a.Adaptive,b.Adaptive))
                throw new Exception("Relief comparison");
        }

        // Difference of cumulative geometric sums over the raw interval
        // assigned to this row, aged by all subsequent cue credit.
        static double ReliefMass(double retention,double now,double end,double amount){
            double age=now-end;
            return (Math.Pow(retention,age)-Math.Pow(retention,age+amount))/(1-retention);
        }

        // Rebuild every weighted fit and every prior error from raw
        // synthetic examples. The observer retains only centered moments.
        static void ReliefBatch(){
            const int count=192;
            var random=new Random(9527);
            var h=new ReliefHistory();
            var load=new double[count];var value=new double[count];var credit=new double[count];
            var end=new double[count];
            var losses=new ReliefHistory.Estimates?[count];
            var forecasts=new ReliefHistory.Estimates[count];
            int tested=0;
            for(int i=0;i<count;i++){
                double x=.05+.9*random.NextDouble();
                load[i]=x*x;
                double raw=load[i]-random.NextDouble();
                value[i]=Math.Tanh(raw);
                credit[i]=i%5==0?.02:.2+.8*random.NextDouble();
                if(i>0)end[i]=end[i-1]+credit[i];
                double now=i*3;
                var drives=new[]{0.0,0,0,0,0,x,1,1};
                h.Open(SoundCue,now,now+1,drives);
                drives[5]=0;
                double recent=i==0?0:end[i-1];
                Func<double,bool> ready=amount=>{
                    double m=ReliefMass(.97,amount,amount,amount);
                    return m>=1&&m*m>=6*ReliefMass(.97*.97,amount,amount,amount);
                };
                if(h.Pending.HasValue!=ready(recent))throw new Exception("Premature relief estimate");
                if(h.Pending.HasValue){
                    double total=0,mx=0,mz=0,my=0,scored=0,cross=0,contrast=0;
                    var past=new ReliefHistory.Estimates();
                    for(int j=1;j<i;j++){
                        double w=ReliefMass(.97,end[i-1],end[j],credit[j]);
                        total+=w;mx+=w*load[j];mz+=w*value[j-1];my+=w*value[j];
                        if(!losses[j].HasValue)continue;
                        var e=losses[j].Value;
                        double difference=forecasts[j].Both-forecasts[j].Start;
                        cross+=w*difference*(value[j]-forecasts[j].Start);contrast+=w*difference*difference;
                        past.Adaptive+=w*e.Adaptive;
                        scored+=w;past.Mean+=w*e.Mean;past.Start+=w*e.Start;
                        past.Previous+=w*e.Previous;past.Both+=w*e.Both;
                    }
                    mx/=total;mz/=total;my/=total;
                    double a=.0001,b=0,c=.0001,d=0,f=0;
                    for(int j=1;j<i;j++){
                        double w=ReliefMass(.97,end[i-1],end[j],credit[j])/total;
                        double u=load[j]-mx,v=value[j-1]-mz,r=value[j]-my;
                        a+=w*u*u;b+=w*u*v;c+=w*v*v;d+=w*u*r;f+=w*v*r;
                    }
                    double slope=(f-b*d/a)/(c-b*b/a);
                    double fit=my+(d-b*slope)/a*(load[i]-mx)+slope*(value[i-1]-mz);
                    var p=h.Pending.Value;
                    double scoredCredit=0;
                    for(int j=1;j<i;j++)if(losses[j].HasValue)scoredCredit+=credit[j];
                    if(p.Comparable!=ready(scoredCredit))throw new Exception("Premature relief score");
                    double mix=scored==0?0:Life.Unit(cross/(contrast+.0001*scored));
                    if(!NearToe(mix,p.Influence))throw new Exception("Retrospective weight");
                    SameRelief(p.Expected,new ReliefHistory.Estimates(my,my+f/c*(value[i-1]-mz),
                        my+d/a*(load[i]-mx),fit,mix));
                    if(p.Comparable){
                        past.Adaptive/=scored;
                        past.Mean/=scored;past.Start/=scored;past.Previous/=scored;past.Both/=scored;
                        SameRelief(p.PriorErrors,past);tested++;
                    }
                    forecasts[i]=p.Expected;losses[i]=p.Expected.Errors(value[i]);
                }
                h.Observe(now+2,raw,credit[i]);
                if(h.Pending.HasValue||h.Latest.HasValue!=losses[i].HasValue)throw new Exception("Relief freeze");
            }
            Console.WriteLine("    Credit history {0} scored {1}",count,tested);
            Check(tested>=120,"Beden değişiminde beş tahmin ve önceki hatalar, ağırlıklı geçmişten ayrı hesapla uyuşuyor");
        }

        static double ReliefLevel(double angle){return .5+.3*Math.Cos(angle);}
        static void ReliefSeries(int layout){
            int priorWins=0,fullWins=0,learnedWins=0,count=0;
            double mean=0,prior=0,start=0,both=0,adaptive=0,influence=0;
            for(int run=0;run<32;run++){
                var h=new ReliefHistory();var rng=new Random(73097+run*419);
                double angle=rng.NextDouble()*2*Math.PI;
                double step=.45+.9*run/31;
                double x=ReliefLevel(angle);
                double m=0,p=0,s=0,b=0,a=0;
                for(int n=0;n<256;n++){
                    // Identical marginal range. Only layout 0 draws the
                    // next start independently of the preceding endpoint.
                    if(layout==0)x=ReliefLevel(rng.NextDouble()*2*Math.PI);
                    h.Open(SoundCue,3*n,3*n+1,new[]{Math.Sqrt(x),0,0,0,0,0});
                    bool smooth=layout==2||layout==3&&n<128;
                    angle=smooth?angle+step:rng.NextDouble()*2*Math.PI;
                    double end=ReliefLevel(angle);
                    if(n>=128){
                        var prediction=h.Pending.Value;
                        if(!prediction.Comparable)throw new Exception("Missing relief estimate");
                        var e=prediction.Expected.Errors(Math.Tanh(x-end));
                        m+=e.Mean;p+=e.Previous;s+=e.Start;b+=e.Both;a+=e.Adaptive;
                        influence+=prediction.Influence;count++;
                    }
                    h.Observe(3*n+2,x-end,1);
                    x=end;
                }
                if(p<m)priorWins++;
                if(b<s)fullWins++;
                if(a<s)learnedWins++;
                mean+=m;prior+=p;start+=s;both+=b;adaptive+=a;
            }
            Console.WriteLine("    Relief {0} · mean {1:F8} previous {2:F8} start {3:F8} both {4:F8} adaptive {5:F8} weight {6:F8} · wins {7} / {8} / {9}",
                layout,mean/count,prior/count,start/count,both/count,adaptive/count,influence/count,priorWins,fullWins,learnedWins);
            bool result=layout==0?priorWins==8&&fullWins==6&&start<adaptive&&adaptive<both:
                layout==1?priorWins==32&&fullWins==3&&learnedWins==4&&start<adaptive&&adaptive<both:
                layout==2?fullWins==32&&learnedWins==32&&adaptive<.001*start:
                layout==3&&priorWins==32&&fullWins==0&&learnedWins==1&&start<adaptive&&adaptive<both;
            Check(count==4096&&result,"Beden değişimi · "+layout+" · aynı 4096 sonuçta başlangıç yükünden gelen bilgi ayrı ölçülüyor");
        }

        static void ReliefBreaks(){
            var x=new[]{.3,.5,.5,.7,.2,.1};
            var h=new ReliefHistory();
            for(int i=0;i<30;i++){
                h.Open(SoundCue,3*i,3*i+1,x);
                h.Observe(3*i+2,.2,1);
            }
            if(!h.Latest.Value.Before.Comparable)throw new Exception("Unscored relief");
            var expected=h.Latest.Value.Before.Expected;
            SameRelief(expected,new ReliefHistory.Estimates(Math.Tanh(.2),Math.Tanh(.2),Math.Tanh(.2),Math.Tanh(.2),0));
            // The new cue started before the previous measurement at 89.
            h.Open(SoundCue,88.95,89.05,x);
            if(h.Pending.HasValue)throw new Exception("Leak into confirmation");
            h.Observe(90,.3,1);
            if(h.Latest.HasValue)throw new Exception("Overlapping observation scored");
            h.Open(FaceCue,91,92,x);
            if(h.Pending.HasValue)throw new Exception("Different cue borrowed a fit");
            h.Observe(93,.4,1);
            for(int i=0;i<5;i++){
                double at=94+10*i;
                h.Open(SoundCue,at,at+1,x);
                if(!h.Pending.HasValue)throw new Exception("Lost supported cue");
                switch(i){
                    case 0:h.Observe(at+2,double.NaN,1);break;
                    case 1:h.Observe(at+2,.4,0);break;
                    case 2:h.Interrupt();break;
                    case 3:h.Open(SoundCue,at+2,at+3,null);break;
                    default:h.Observe(at,.4,1);break;
                }
                if(h.Pending.HasValue||h.Latest.HasValue)throw new Exception("Stale outcome");
                h.Open(SoundCue,at+4,at+5,x);
                if(h.Pending.HasValue)throw new Exception("Invented predecessor");
                h.Observe(at+6,-.4,1);
            }
            h.Clear();
            h.Open(SoundCue,145,146,x);h.Observe(147,.2,1);
            h.Open(SoundCue,148,149,x);
            Check(!h.Pending.HasValue,"Örtüşen ölçüm, eksik sonuç ve sıfırlanan oturum önceki rahatlama sinyalini taşımıyor");
        }

        static string ReliefReplay(int hz,int copies,bool observe,out double comparison,bool varySplit=false){
            var b=Fresh();var c=new SensoryCircuit();var trace=new SensoryTrace();
            int seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
            comparison=0;
            // Give the less frequent cue enough credit for two stages,
            // the forecast and its separately scored comparison.
            const int episodes=108;
            for(int n=0;n<episodes;n++){
                int cue=n%3==0?SoundCue:FaceCue;
                double start=3*n;
                b.Fatigue=Math.Sqrt(ReliefLevel(n*.7));
                if(varySplit){
                    double offset=.17*Math.Sin(n*1.17);
                    b.Social=Math.Sqrt(.3+offset);b.Stress=Math.Sqrt(.3-offset);
                }
                var drives=new[]{b.Hunger,b.Thirst,b.Fatigue,b.SleepNeed,b.Social,b.Stress};
                for(int i=0;i<=3*hz;i++){
                    double now=start+i/(double)hz;
                    for(int j=0;j<copies;j++)trace.Sample(c,now,i==hz?1<<cue:0,1);
                    if(i==2*hz){
                        trace.Prepare(now,.7);trace.Selected(2,now,b,observe?drives:null);
                    }
                }
                var frozen=trace.Relief.Pending;
                b.Fatigue=Math.Sqrt(ReliefLevel((n+1)*.7));
                double relief=drives[2]*drives[2]-b.Fatigue*b.Fatigue;
                for(int j=0;j<copies;j++)trace.Outcome(c,2,start+3,.03,1,relief,b);
                var latest=trace.Relief.Latest;
                if(frozen.HasValue!=latest.HasValue)throw new Exception("Relief was overwritten");
                if(!observe||n<54)continue;
                var item=latest.Value;
                SameRelief(item.Before.Expected,frozen.Value.Expected);
                if(item.Value!=Math.Tanh(relief)||item.At!=start+3)throw new Exception("Wrong relief");
                string line=CareReading.ReliefLine(latest,start+3);
                if((line.Length>0)!=item.Before.Comparable||n>=episodes-18&&line.Length==0||
                    line!=CareReading.ReliefLine(latest,start+3)||
                    CareReading.ReliefLine(latest,start+2).Length!=0||CareReading.ReliefLine(latest,start+9).Length!=0)
                    throw new Exception("Relief panel clock");
                if(varySplit){
                    var mix=item.Before.Mix.GetValueOrDefault();
                    if(mix.Comparable)comparison+=mix.CombinedError+mix.Share+
                        mix.RevisedError+mix.RecentShare+Math.Abs(mix.Revised);
                }else comparison+=item.Before.PriorErrors.Both;
            }
            if(!c.Valid()||c.Affect.Episodes!=episodes||b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=action||
                b.Target!=goal||trace.Relief.Latest.HasValue!=observe)throw new Exception("Relief observer changed state");
            trace.Clear();
            if(trace.Relief.Latest.HasValue)throw new Exception("Stale relief");
            using(var output=new StringWriter()){
                new XmlSerializer(typeof(SensoryCircuit)).Serialize(output,c);
                return output.ToString();
            }
        }

        static void ReliefHistoryChecks(){
            ReliefBatch();
            ReliefBreaks();
            for(int layout=0;layout<4;layout++)ReliefSeries(layout);
            double off,slow,fast;
            var baseline=ReliefReplay(4,1,false,out off);
            var a=ReliefReplay(4,1,true,out slow);
            var b=ReliefReplay(40,4,true,out fast);
            Check(a==baseline&&b==a&&slow>0&&NearToe(slow,fast),
                "4 ve 40 Hz, yinelenen kare ve sonuçlarda geçmiş hata aynı, kayıtlı duygu ve duyum belleği değişmiyor");
            baseline=ReliefReplay(4,1,false,out off,true);
            a=ReliefReplay(4,1,true,out slow,true);
            b=ReliefReplay(40,4,true,out fast,true);
            Check(a==baseline&&b==a&&slow>0&&NearToe(slow,fast),
                "İhtiyaç dağılımının karşılaştırması kare hızından bağımsız. Kalıcı bellek ve seçim durumu aynı kalıyor");
        }
    }
}
