using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent transition matrix and two controls. The control
        // changes only where a reversal would have sent the same mass.
        enum SwapTarget { Complement, Stay, Another }
        sealed class SignControl {
            internal readonly double[] Weights=new double[46];
            readonly double[] next=new double[46];
            static double Prior(int i){return i==45?.125:i>32?1.0/48:i==32?.5:1.0/256;}
            internal double Support;
            long previous;
            internal double Step(SightTriples.Trial t,long hearing,bool hit,SwapTarget target){
                long gap=hearing-previous;
                double keep=Math.Pow(2,-gap/256.0);
                // Advance one hearing at a time and explicitly transfer
                // mass from both sets of patterns to the neutral estimate.
                double r=Math.Pow(2,-1.0/256),q=Math.Pow(r,5);
                if(previous==0){
                    for(int i=0;i<46;i++)Weights[i]=Prior(i);
                }else for(long step=0;step<gap;step++){
                    double lost=0;
                    for(int i=0;i<46;i++){
                        double reset=r*Weights[i]+(1-r)*Prior(i);
                        if(i<32){
                            double retained=q*Weights[i]+(1-q)*Prior(i)/5;
                            lost+=reset-retained;
                            Weights[i]=retained;
                        }else Weights[i]=reset;
                    }
                    Weights[45]+=lost;
                }
                double flip=(1-Math.Pow(2,-gap/16.0))/2;
                double share=0;
                for(int j=16;j<32;j++)share+=Weights[j];
                double prediction=0,normal=0;
                for(int i=0;i<46;i++){
                    double w=Weights[i];
                    if(i>=16&&i<32){
                        double dest=target==SwapTarget.Stay?w:target==SwapTarget.Another?
                            (share-w)/15:Weights[16+(15^(i-16))];
                        w=(1-flip)*w+flip*dest;
                    }
                    bool yes=((i%16)>>(t.Row/2))%2!=0;
                    double p=i==32?t.RateMix:i==45?.5:i>32?(2*i-65)/24.0:yes?.9375:.0625;
                    prediction+=w*p;
                    next[i]=w*(hit?p:1-p);
                    normal+=next[i];
                }
                for(int i=0;i<46;i++)Weights[i]=next[i]/normal;
                previous=hearing;
                double n=keep*Support;
                Support=n+1;
                return (16*t.RateMix+n*prediction)/(16+n);
            }
        }

        static void PolarityClockChecks(){
            var history=new SightTriples();
            var rng=new Random(483795);var control=new SignControl();
            long hearing=2;
            for(int i=0;i<256;i++){
                hearing+=rng.Next(1,10);
                var t=SightTriples.Forecast(rng.Next(2)==0,rng.Next(2)==0,rng.NextDouble(),hearing,history);
                bool hit=rng.Next(3)==0;
                var estimate=control.Step(t,hearing,hit,SwapTarget.Complement);
                if(!NearToe(estimate,t.Polarity))throw new Exception("Sign forecast");
                history.Score(t,hearing,.5,hit);
                var state=history.Patterns.Rates.Polarity;
                if(!NearToe(state.Support,control.Support)||state.Updates!=i+1||
                    !history.Patterns.Valid(i+1))throw new Exception("Sign evidence");
                for(int k=0;k<46;k++)if(!NearToe(state.Weights[k],control.Weights[k]))
                    throw new Exception("Sign posterior");
            }
            var early=SightTriples.Forecast(true,false,.1,hearing+1,history);
            var newest=SightTriples.Forecast(false,true,.9,hearing+2,history);
            history.Score(newest,hearing+2,.9,true);
            var p=history.Patterns.Rates.Polarity;
            var weights=(double[])p.Weights.Clone();
            var reliability=p.Confidence;
            double fast=reliability.Fast,slow=reliability.Slow;
            double support=p.Support;
            history.Score(early,hearing+1,.1,false);
            var far=SightTriples.Forecast(true,true,.3,hearing+1000000,history);
            Check(p.Updates==257&&p.Weights.SequenceEqual(weights)&&p.Support==support&&far.Polarity==far.RateMix&&
                reliability.Updates==257&&fast==reliability.Fast&&slow==reliability.Slow&&far.Damped==far.Polarity,
                "256 adımda yön değişimi ayrı hesapla uyuşuyor. Geç gelen görüntü yeni sırayı yeniden yazmıyor");
        }

        static void PolaritySymmetryChecks(){
            // Exchange presence and absence in the inputs, the forecast
            // and the outcome. Neither encoding can be easier to learn.
            var a=new SightPolarity();var b=new SightPolarity();
            var rng=new Random(628037);
            for(int i=1;i<=8192;i++){
                long gap=i==4096?1000000:1;
                var t=new SightTriples.Trial{Row=2*rng.Next(4),RateMix=rng.Next(9)/8.0};
                var u=new SightTriples.Trial{Row=6-t.Row,RateMix=1-t.RateMix};
                bool hit=i<2048||i>4096&&rng.Next(2)==0;
                t.Polarity=a.Predict(t,gap);u.Polarity=b.Predict(u,gap);
                if(!NearToe(t.Polarity,1-u.Polarity)||t.Polarity!=a.Predict(t,gap)||
                    i>1&&!NearToe(a.Confidence.Predict(t.Polarity,gap),1-b.Confidence.Predict(u.Polarity,gap)))
                    throw new Exception("Sign symmetry or repeated read");
                a.Learn(t,hit,gap);b.Learn(u,!hit,gap);
                a.Learn(t,!hit,0);
                if(a.Updates!=i||a.Confidence.Updates!=i||a.Support!=b.Support||!a.Valid(i,b.Support)||!b.Valid(i,a.Support))
                    throw new Exception("Long sign history");
            }
            Check(true,"8.192 gözlemde var ve yok kodlarını değiş tokuş etmek tahmini tam tersine çeviriyor. Yinelenen okuma ek kanıt vermiyor");
        }

        static void ReliabilityChecks(){
            var r=new SightPolarity.Reliability();
            var times=new long[160];var gains=new double[times.Length];
            long now=0;
            var rng=new Random(332040);
            bool weakened=false,recovered=false;
            for(int i=0;i<times.Length;i++){
                long gap=rng.Next(1,4);now+=gap;
                double f=0,s=0,n=0,m=0;
                // Recompute each sum from the original observations.
                for(int j=0;j<i;j++){
                    double age=times[i-1]-times[j];
                    double a=Math.Pow(2,-age/4),b=Math.Pow(2,-age/64);
                    f+=a*gains[j];s+=b*gains[j];n+=a;m+=b;
                }
                if(!NearToe(f,r.Fast)||!NearToe(s,r.Slow)||!NearToe(n,r.FastMass)||!NearToe(m,r.SlowMass)||
                   r.Updates!=i)throw new Exception("Confidence evidence");
                double p=.75+.2*rng.NextDouble();
                double expected=p;
                if(i>0&&s>0&&f/n<s/m/2){
                    double weight=Math.Pow(2,-gap/4.0)*(4*s/m)*Math.Min(1,4*s/m-8*f/n);
                    expected=(1-weight)*p+.5*weight;
                }
                double forecast=r.Predict(p,gap);
                if(!NearToe(expected,forecast)||forecast!=r.Predict(p,gap)||p!=r.Predict(p,1000000))
                    throw new Exception("Confidence prediction or stale evidence");
                if(i>60&&i<68&&forecast<p)weakened=true;
                if(i>140&&forecast==p)recovered=true;
                bool hit=i<60||i>=68;
                r.Learn(p,hit,gap);r.Learn(p,!hit,0);r.Learn(p,!hit,-1);
                double residual=hit?1-p:p;
                times[i]=now;gains[i]=.25-residual*residual;
            }
            Check(weakened&&recovered&&r.Updates==times.Length,
                "Tahminin güveni son hatalarla düşebiliyor ve yeni kanıtla geri gelebiliyor. Aynı gözlem ikinci kez sayılmıyor");
        }

        enum SightSchedule { Stable, Once, Repeat, Irregular, RandomTable, Unrelated, Lost, Quarter, Fair, Missing20, Missing50,
            LostAgain, LostMissing, LostBiased, Restored }
        static void PolarityTransferChecks(){
            PolarityClockChecks();
            PolaritySymmetryChecks();
            ReliabilityChecks();
            foreach(SightSchedule mode in Enum.GetValues(typeof(SightSchedule))){
                const int runs=48,half=160;
                int usable=0,clear=0,better=0,worse=0,vsStay=0,vsAny=0;
                int helped=0,hurt=0,adjusted=0;
                double damped=0,constant=0;
                bool fresh=mode>=SightSchedule.LostAgain;
                int returns=0;double baseReturn=0,signReturn=0,randomReturn=0;
                double prior=0,current=0,staticRule=0,anyRule=0;
                for(int run=0;run<runs;run++){
                    var b=IsolatedWords();var rng=new Random((fresh?348147:604728)+run);
                    var gaps=new Random((fresh?716873:229046)+run);var changes=new Random(738617+run);
                    var seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                    int[] context={0,1,2,3},streak=new int[4];
                    // Phase markers exist only in the scorer. Keep track of
                    // contexts from the preceding phase that are returning
                    // for the first time after a different row was observed.
                    int[] lastRows=new int[4],rows=new int[4];
                    var stay=new SignControl[4];var any=new SignControl[4];
                    for(int i=0;i<4;i++){stay[i]=new SignControl();any[i]=new SignControl();}
                    int nextChange=changes.Next(16,65),table=mode==SightSchedule.RandomTable?run%16:3;
                    int seen=0;double all=0,l0=0,l1=0,l2=0,l3=0,l4=0,allDamped=0;
                    int scored=0;
                    double shrink=0,distance=0;
                    for(int i=0;i<2*half;i++){
                        bool scheduled=mode==SightSchedule.Once&&i==half||
                            i>0&&i%40==0&&(mode==SightSchedule.Repeat||mode==SightSchedule.Missing20||mode==SightSchedule.Missing50);
                        if(scheduled)table^=15;
                        if(scheduled||mode==SightSchedule.Lost&&i==half||i==nextChange&&
                            (mode==SightSchedule.Irregular||mode==SightSchedule.RandomTable||mode==SightSchedule.Unrelated)){
                            lastRows=rows;rows=new int[4];
                        }
                        if(i==nextChange){
                            if(mode==SightSchedule.Irregular||mode==SightSchedule.RandomTable)table^=15;
                            if(mode==SightSchedule.Unrelated)table=changes.Next(16);
                            nextChange+=changes.Next(16,65);
                        }
                        int stream=rng.Next(4);double draw=rng.NextDouble();
                        bool hidden=gaps.NextDouble()<(mode==SightSchedule.Missing20||mode==SightSchedule.LostMissing?.2:
                            mode==SightSchedule.Missing50?.5:0);
                        bool bit=(table&(1<<context[stream]))!=0;
                        bool hit=mode==SightSchedule.Quarter?draw<.25:
                            mode==SightSchedule.Fair||mode==SightSchedule.Lost&&i>=half?draw<.5:bit^(draw<.05);
                        // The observer receives only a detection or a miss.
                        // For recovery, randomize 81–160 and score 161–320.
                        if(fresh&&(mode==SightSchedule.Restored?i>=half/2&&i<half:i>=half))
                            hit=draw<(mode==SightSchedule.LostBiased?.25:.5);
                        string word=stream<2?"x":"y",newWord=((char)(0x400+i)).ToString();
                        var w=DecodeSoloTest(b,800+20*i,stream%2==0?word+newWord:newWord+word);
                        var pair=w.SoloTrials.Single().Pair;
                        bool valid=pair.Sequence.HasValue&&pair.Sequence.Value.Context.HasValue;
                        if(valid!=(streak[stream]>=2))throw new Exception("History crossed a missing frame");
                        if(i>=half&&!hidden)clear++;
                        if(valid&&!hidden){
                            var t=pair.Sequence.Value.Context.Value;
                            if(t.Row!=2*context[stream]||!(t.Polarity>=0&&t.Polarity<=1))throw new Exception("Bad context");
                            double fixedP=stay[stream].Step(t,pair.Hearing,hit,SwapTarget.Stay);
                            double anyP=any[stream].Step(t,pair.Hearing,hit,SwapTarget.Another);
                            int bitIndex=1<<context[stream];
                            bool transfer=rows[stream]!=0&&(rows[stream]&bitIndex)==0&&(lastRows[stream]&bitIndex)!=0;
                            rows[stream]|=bitIndex;
                            double error=PairedSight.Loss(t.Polarity,hit);
                            double reduced=PairedSight.Loss(t.Damped,hit);
                            if(!(t.Damped>=Math.Min(.5,t.Polarity)&&t.Damped<=Math.Max(.5,t.Polarity)))
                                throw new Exception("Confidence changed sign");
                            allDamped+=reduced;
                            all+=error;seen++;
                            if(i>=half){
                                l4+=reduced;
                                scored++;
                                double delta=t.Polarity-.5;
                                distance+=delta*delta;
                                if(delta!=0)shrink+=(t.Polarity-t.Damped)/delta;
                                if(t.Polarity!=t.Damped)adjusted++;
                                if(transfer){
                                    returns++;baseReturn+=PairedSight.Loss(t.RateMix,hit);
                                    signReturn+=error;randomReturn+=PairedSight.Loss(anyP,hit);
                                }
                                usable++;l0+=PairedSight.Loss(t.RateMix,hit);
                                l1+=error;l2+=PairedSight.Loss(fixedP,hit);l3+=PairedSight.Loss(anyP,hit);
                            }
                        }
                        SettleSolo(b,w,hit&&!hidden,hidden);
                        context[stream]=(context[stream]%2)*2+(hit?1:0);
                        streak[stream]=hidden?0:streak[stream]+1;
                    }
                    var result=b.Mind.Language.ReceptivePool.Solo.ContextComparison;
                    if(result.Windows!=seen||result.Classes!=seen||!NearToe(result.Polarity,all/seen)||!NearToe(result.Damped,allDamped/seen)||
                       !b.Mind.Language.Valid(b.Time)||b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=action||b.Target!=goal)
                        throw new Exception("Panel score, clock or decision");
                    prior+=l0;current+=l1;staticRule+=l2;anyRule+=l3;
                    damped+=l4;
                    // Retrospective control only. Spread this run's total
                    // shrinkage evenly. The squared loss of a mixture is
                    // the mixed losses minus the between-forecast variance.
                    if(scored>0){
                        double a=shrink/scored;
                        constant+=(1-a)*l1+a*.25*scored-a*(1-a)*distance;
                    }
                    if(l4<l1-1e-10)helped++;
                    if(l4>l1+1e-10)hurt++;
                    if(l1<l0-1e-10)better++;
                    if(l1>l0+1e-10)worse++;
                    if(l1<l2-1e-10)vsStay++;
                    if(l1<l3-1e-10)vsAny++;
                }
                Console.WriteLine("    Confidence {0} · {1}/{2} · affected {3} · rate {4:F6} raw {5:F6} adjusted {6:F6} · lower/higher {7}/{8} · uniform {9:F6}",
                    mode,usable,clear,adjusted,prior/usable,current/usable,damped/usable,helped,hurt,constant/usable);
                if((mode==SightSchedule.Lost||mode==SightSchedule.LostAgain)&&
                   (damped>=current||helped<=hurt))throw new Exception("No reduction after signal loss");
                Console.WriteLine("    Polarity {0} · {1}/{2} · base {3:F6} stay {4:F6} reset {5:F6} inverse {6:F6} · lower/higher {7}/{8} · wins {9} {10}",
                    mode,usable,clear,prior/usable,staticRule/usable,anyRule/usable,current/usable,better,worse,vsStay,vsAny);
                if(returns>0)Console.WriteLine("    Context return {0} · {1} base {2:F6} reset {3:F6} inverse {4:F6}",
                    mode,returns,baseReturn/returns,randomReturn/returns,signReturn/returns);
                if(mode==SightSchedule.Repeat||mode==SightSchedule.Irregular||mode==SightSchedule.RandomTable){
                    if(current>=Math.Min(prior,Math.Min(staticRule,anyRule))||better<.8*runs||returns==0||
                       signReturn>=Math.Min(baseReturn,randomReturn))
                        throw new Exception("No reversal benefit beyond forgetting");
                }
                if(usable<=0||usable>clear||clear>runs*half)throw new Exception("Coverage");
            }
            Check(true,"Yön değişiminde aynı bağın tersine dönmesi, sabit kalma ve başka bir örüntüye geçme olasılıklarıyla karşılaştırılıyor");
        }
    }
}
