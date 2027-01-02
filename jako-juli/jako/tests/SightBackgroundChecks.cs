using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Sum all possible last renewal times. Each prefix probability
        // includes every possible renewal in that earlier segment.
        static void BackgroundClockChecks(){
            var filter=new SightBackground(3);var mirror=new SightBackground(3);
            var rng=new Random(807332);
            var word=new double[96];var hit=new bool[96];
            var prefix=new double[word.Length+1];prefix[0]=1;
            for(int t=0;t<word.Length;t++){
                word[t]=.05+.9*rng.NextDouble();hit[t]=rng.Next(2)==0;
                double predicted=0,mass=0;
                for(int k=0;k<8;k++){
                    double prior=k==0?.875:k==4?.0625:1.0/96;
                    double factor=1;
                    for(int start=t;start>=0;start--){
                        double segment=start==0?(k==0?1:0):prefix[start]*prior/64;
                        double q=segment*factor;
                        mass+=q;predicted+=q*(k==0?word[t]:k*.125);
                        if(start==0)break;
                        double p=k==0?word[start-1]:k*.125;
                        factor*=63.0/64*(hit[start-1]?p:1-p);
                    }
                }
                // A fresh start after the previous observation contributes
                // the renewal probability. Older histories retain 63/64.
                if(!NearToe(mass/prefix[t],1))throw new Exception("Lost renewal path");
                prefix[t+1]=hit[t]?predicted:mass-predicted;
                double estimate=filter.Predict(word[t],3,t);
                if(!NearToe(estimate,predicted/mass)||!NearToe(estimate+mirror.Predict(1-word[t],3,t),1)||
                   filter.Predict(word[t],4,t)!=word[t]||filter.Predict(word[t],3,double.NaN)!=word[t])
                    throw new Exception("Detector prediction differs from history sum");
                filter.Learn(word[t],3,t,hit[t]);
                mirror.Learn(1-word[t],3,t,!hit[t]);
                filter.Learn(.7,3,t-1,true);filter.Learn(.6,3,t,false);
                filter.Learn(.1,2,t+1,true);filter.Learn(.9,3,double.NaN,false);
            }
            var certain=new SightBackground(0);
            certain.Learn(0,0,1,true);
            if(!NearToe(certain.Predict(1,0,2),.9375))throw new Exception("Impossible initial outcome");
            var trust=new SightBackground.Trust();
            trust.Learn(.25,.75,2,50,true);
            double learned=trust.Weight(2,51);
            trust.Learn(.75,.25,2,50,true);
            trust.Learn(.75,.25,2,49,true);
            trust.Learn(.75,.25,1,100,true);
            trust.Learn(.75,.25,2,double.NaN,true);
            if(learned<=.5||learned!=trust.Weight(2,51)||trust.Weight(2,49)!=.5||trust.Weight(3,51)!=.5)
                throw new Exception("Wrong confidence clock");
            trust.Learn(0,0,3,1,true);
            if(trust.Weight(3,2)!=.5)throw new Exception("Zero evidence for both candidates");
            SightBackground[] all=null;
            SightBackground.Record(ref all,TrendCue,.2,2,1,true);
            var first=all[TrendCue-LanguageMemory.ObjectStart];
            if(all.Count(x=>x!=null)!=1||first.Predict(.9,2,2)==.9)throw new Exception("Detector sharing");
            SightBackground.Record(ref all,TrendCue,.9,3,1,false);
            var next=all[TrendCue-LanguageMemory.ObjectStart];
            double before=next.Predict(.7,3,2);
            SightBackground.Record(ref all,TrendCue,.9,2,100,true);
            Check(first!=next&&all[TrendCue-LanguageMemory.ObjectStart]==next&&next.Predict(.7,3,2)==before,
                "Sınıfa özgü tahmin 96 adımda tüm yenilenme zamanlarının toplamıyla uyuşuyor. Eski, geç ve yinelenen veriler ağırlıkları değiştirmiyor");
        }

        static void BackgroundDeliveryChecks(){
            var b=IsolatedWords();var pool=b.Mind.Language.ReceptivePool.Solo;
            Func<int,bool,ReceptiveWindow> next=(i,x)=>DecodeSoloTest(b,800+20*i,(x?"x":"y")+(char)(0x400+i));
            for(int i=0;i<4;i++)SettleSolo(b,next(i,i%2==0),i>=2);
            var late=next(4,true);var first=next(5,false);
            var deferred=late.SoloTrials.Single();var newer=first.SoloTrials.Single();
            double raw=newer.Pair.Sequence.Value.Context.Value.Polarity;
            if(deferred.Background!=deferred.Pair.Sequence.Value.Context.Value.Polarity||newer.Background!=raw)
                throw new Exception("Borrowed an unresolved estimate");
            SettleSolo(b,first,true);
            SettleSolo(b,late,false);
            var expected=new SightBackground(first.Series);
            expected.Learn(raw,first.Series,first.At,true);
            double sum=PairedSight.Loss(raw,true)+PairedSight.Loss(deferred.Background,false);
            for(int i=6;i<10;i++){
                var w=next(i,i%2==0);var trial=w.SoloTrials.Single();
                double p=trial.Pair.Sequence.Value.Context.Value.Polarity;
                double q=expected.Predict(p,w.Series,w.At);
                if(!NearToe(trial.Background,q))throw new Exception("Late or obscured result learned");
                SettleSolo(b,w,false,i==8);
                if(i==8)continue;
                expected.Learn(p,w.Series,w.At,false);sum+=q*q;
            }
            if(pool.ContextComparison.Windows!=5||!NearToe(pool.ContextComparison.Background,sum/5)||
               !CareReading.PairedSightLine(pool).Contains("farklı sözcüklerdeki"))
                throw new Exception("Window average or missing panel");
            b.Attention.Language.NewCameraSeries(999);
            SettleSolo(b,next(10,true),true);SettleSolo(b,next(11,true),true);
            var restarted=next(12,true).SoloTrials.Single();
            Check(restarted.Background==restarted.Pair.Sequence.Value.Context.Value.Polarity,
                "Kamera dizisi değişince eski sıklık taşınmıyor. Geç gelen görüntü ilk tahmini puanlıyor, belirsiz görüntü sıfır sayılmıyor");
        }

        enum BackgroundMode {
            Stable,Lost,FairMissing,Quarter,Restore,Irregular,OneWord,Opposite,
            Transfer,TransferStable,TransferOpposite
        }

        // All encounters use new companions. In transfer runs only x is
        // heard for the last block before 225. Then only y is scored.
        static void BackgroundTransfer(BackgroundMode mode,double[,] returning,bool varied=false){
            const int runs=48;
            int better=0,worse=0,localWins=0,early=0,total=0;
            double raw=0,damped=0,shared=0,local=0,flat=0,earlyRaw=0,earlyShared=0,firstGain=0;
            double scoped=0,even=0,earlyScoped=0,firstScoped=0;
            int wins=0,againstEven=0;
            bool transfer=mode>=BackgroundMode.Transfer;
            for(int run=0;run<runs;run++){
                var b=IsolatedWords();var rng=new Random((varied?835851:716123)+run);
                var gaps=new Random(715037+run);var shifts=new Random(710996+run);
                var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;var seed=b.Seed;
                int[] context={0,1,2,3},streak=new int[4];
                var alone=new SightBackground[4];
                var odds=new[]{1.0,1.0,1.0,1.0};
                var pooled=new SightBackground(b.Attention.Language.CameraSeries);
                int rule=3,change=shifts.Next(16,65);
                // Fresh transfer series. Each position can have a different
                // initial mapping. Balance both directions of rate change.
                int[] rules={3,5,6,9,10,12};
                int start=varied?224-new[]{24,40,80}[(run/2)%3]:160;
                double rate=varied&&run%2==1?.75:.25;
                int n=0,seen=0;
                double all=0,u=0,v=0,z=0;
                double allScoped=0,learned=0,half=0;
                double weight=0,offset=0;
                var ps=new double[160];var outcomes=new bool[160];
                for(int i=0;i<320;i++){
                    if(mode==BackgroundMode.Irregular&&i==change){
                        rule^=15;change+=shifts.Next(16,65);
                    }
                    int id=rng.Next(4);double draw=rng.NextDouble();
                    if(transfer&&i>=start)id=(i<224?0:2)+id%2;
                    if(varied)rule=rules[(run/2+id)%rules.Length];
                    bool hidden=mode==BackgroundMode.FairMissing&&gaps.NextDouble()<.2;
                    bool hit=((rule&(1<<context[id]))!=0)^(draw<.05);
                    if(i>=start)switch(mode){
                        case BackgroundMode.Lost:case BackgroundMode.FairMissing:hit=draw<.5;break;
                        case BackgroundMode.Quarter:case BackgroundMode.Transfer:hit=draw<rate;break;
                        case BackgroundMode.Restore:if(i<240)hit=draw<.5;break;
                        case BackgroundMode.OneWord:case BackgroundMode.TransferStable:if(id<2)hit=draw<rate;break;
                        case BackgroundMode.Opposite:case BackgroundMode.TransferOpposite:hit=draw<(id<2?rate:1-rate);break;
                    }
                    string word=id<2?"x":"y",other=((char)(0x400+i)).ToString();
                    var w=DecodeSoloTest(b,800+20*i,id%2==0?word+other:other+word);
                    var trial=w.SoloTrials.Single();
                    var seq=trial.Pair.Sequence;
                    bool eligible=seq.HasValue&&seq.Value.Context.HasValue;
                    if(eligible!=(streak[id]>=2))throw new Exception("Missing context");
                    if(eligible&&!hidden){
                        var t=seq.Value.Context.Value;
                        if(alone[id]==null)alone[id]=new SightBackground(w.Series);
                        double p=t.Polarity,q=trial.Background;
                        double solo=alone[id].Predict(p,w.Series,w.At);
                        double c=pooled.Predict(0,w.Series,w.At);
                        double slope=pooled.Predict(1,w.Series,w.At)-c;
                        if(!NearToe(q,slope*p+c)||!(q>=0&&q<=1))throw new Exception("Detector mismatch");
                        double err=PairedSight.Loss(q,hit),baseError=PairedSight.Loss(p,hit);
                        double actual=trial.Scoped;
                        if(!NearToe(actual,(p+odds[id]*q)/(1+odds[id])))
                            throw new Exception("Confidence borrowed from another word or position");
                        double loss=PairedSight.Loss(actual,hit);
                        allScoped+=loss;
                        // Independent odds update with 1/128 chance of
                        // switching the better explanation after a result.
                        double ratio=odds[id]*(hit?q:1-q)/(hit?p:1-p);
                        odds[id]=(127*ratio+1)/(ratio+127);
                        all+=err;seen++;
                        if(i>=(transfer?224:160)){
                            if(transfer&&n==0){
                                // All three histories are identical up to
                                // this point. Only future results differ.
                                if(mode==BackgroundMode.Transfer){
                                    returning[run,0]=p;returning[run,1]=q;returning[run,2]=actual;
                                }else if(p!=returning[run,0]||q!=returning[run,1]||actual!=returning[run,2])
                                    throw new Exception("Returning forecast read a future outcome");
                            }
                            if(n==0)firstScoped+=baseError-loss;
                            if(n<8)earlyScoped+=loss;
                            learned+=loss;half+=PairedSight.Loss(.5*(p+q),hit);
                            if(n==0)firstGain+=baseError-err;
                            if(n<8){early++;earlyRaw+=baseError;earlyShared+=err;}
                            u+=baseError;v+=err;z+=PairedSight.Loss(solo,hit);
                            damped+=PairedSight.Loss(t.Damped,hit);
                            weight+=slope;offset+=c;
                            ps[n]=p;outcomes[n]=hit;n++;
                        }
                        alone[id].Learn(p,w.Series,w.At,hit);
                        pooled.Learn(p,w.Series,w.At,hit);
                    }
                    SettleSolo(b,w,hit&&!hidden,hidden);
                    context[id]=(context[id]%2)*2+(hit?1:0);
                    streak[id]=hidden?0:streak[id]+1;
                }
                var panel=b.Mind.Language.ReceptivePool.Solo.ContextComparison;
                if(n==0||panel.Windows!=seen||!NearToe(panel.Background,all/seen)||!NearToe(panel.Scoped,allScoped/seen)||
                   !b.Mind.Language.Valid(b.Time)||
                   b.Seed!=seed||b.Mind.Intention!=intent||b.Action!=action||b.Target!=goal)
                    throw new Exception("Panel score, saved state or action");
                // Retrospective timing control. Apply the same mean weights
                // to all the forecasts in this run after scoring is over.
                for(int i=0;i<n;i++)flat+=PairedSight.Loss((weight*ps[i]+offset)/n,outcomes[i]);
                raw+=u;shared+=v;local+=z;total+=n;
                scoped+=learned;even+=half;
                if(learned<u-1e-10)wins++;
                if(learned<half-1e-10)againstEven++;
                if(v<u-1e-10)better++;
                if(v>u+1e-10)worse++;
                if(v<z-1e-10)localWins++;
            }
            string name=(varied?"Varied ":"")+mode;
            Console.WriteLine("    Background {0} · n {1} raw {2:F6} damped {3:F6} separate {4:F6} shared {5:F6} uniform {6:F6} · lower/higher {7}/{8} vs local {9} first gain {10:F6} first8 {11:F6}/{12:F6}",
                name,total,raw/total,damped/total,local/total,shared/total,flat/total,better,worse,localWins,
                firstGain/runs,earlyRaw/early,earlyShared/early);
            Console.WriteLine("    Scope {0} · fixed {1:F6} learned {2:F6} early {3:F6} first gain {4:F6} wins {5} vs even {6}",
                name,even/total,scoped/total,earlyScoped/early,firstScoped/runs,wins,againstEven);
            if(early!=8*runs||mode!=BackgroundMode.FairMissing&&total!=runs*(transfer?96:160))
                throw new Exception("Lost eligible windows");
            if(!varied&&(mode==BackgroundMode.Quarter||mode==BackgroundMode.Transfer)){
                if(shared>=local||scoped>=even||wins<.8*runs||againstEven<=runs/2)
                    throw new Exception("No transfer beyond independent weighting");
            }
            if(!varied&&mode==BackgroundMode.TransferStable&&
               (earlyShared<=earlyRaw||earlyScoped>=earlyShared||scoped>=shared))
                throw new Exception("Missing cost of transfer to an unchanged word");
        }

        static void SightBackgroundChecks(){
            BackgroundClockChecks();
            BackgroundDeliveryChecks();
            var returning=new double[48,3];
            foreach(BackgroundMode mode in Enum.GetValues(typeof(BackgroundMode)))BackgroundTransfer(mode,returning);
            foreach(var mode in new[]{BackgroundMode.Transfer,BackgroundMode.TransferStable,BackgroundMode.TransferOpposite})
                BackgroundTransfer(mode,returning,true);
            Check(true,"Aynı geçmişle geri gelen sözcüğün tahmini üç farklı gelecek için aynı. Ortak sıklık ve sözcüğe özgü katkı ayrı ölçülüyor");
        }
    }
}
