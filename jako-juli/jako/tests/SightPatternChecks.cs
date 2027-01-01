using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PatternClockChecks(){
            // Explicit transition matrix. Enumerate the four inputs in
            // reverse order from the implementation, then integrate every
            // possible source state into every destination state.
            var prior=Enumerable.Repeat(.005,34).ToArray();
            prior[0]=.04;prior[33]=.8;
            var weights=(double[])prior.Clone();
            var history=new SightTriples();
            var rng=new Random(431734);
            long now=2;
            for(int step=0;step<128;step++){
                int gap=rng.Next(1,10);
                now+=gap;
                int context=rng.Next(4);
                var t=SightTriples.Forecast(context>=2,context%2!=0,rng.NextDouble(),now,history);
                double keep=Math.Pow(2,-gap/16.0);
                var predicted=new double[34];
                var probability=new double[34];
                probability[0]=.5;probability[33]=t.Calibrated;
                double sum=0;
                for(int i=0;i<34;i++){
                    for(int j=0;j<34;j++)
                        predicted[i]+=weights[j]*((i==j?keep:0)+(1-keep)*prior[i]);
                    if(i>=1&&i<=32){
                        int mask=(i-1)/2;
                        bool yes=Convert.ToString(mask,2).PadLeft(4,'0')[3-context]=='1';
                        double correct=i%2==1?15.0/16:.75;
                        probability[i]=yes?correct:1-correct;
                    }
                    sum+=predicted[i]*probability[i];
                }
                if(!NearToe(t.Pattern,sum))throw new Exception("Pattern prediction");
                bool hit=rng.Next(3)!=0;
                history.Score(t,now,.5,hit);
                for(int i=0;i<34;i++){
                    weights[i]=predicted[i]*(hit?probability[i]:1-probability[i])/(hit?sum:1-sum);
                    if(!NearToe(weights[i],history.Patterns.Weights[i]))throw new Exception("Pattern update");
                }
            }
            // Only the newest of two overlapping forecasts is delivered
            // first. The filter cannot reprocess it with the older label.
            var late=SightTriples.Forecast(false,true,.1,now+1,history);
            var fresh=SightTriples.Forecast(true,false,.9,now+2,history);
            history.Score(fresh,now+2,.9,true);
            var snapshot=(double[])history.Patterns.Weights.Clone();
            history.Score(late,now+1,.1,false);
            var old=SightTriples.Forecast(true,false,.4,now+100000,history);
            Check(history.Patterns.Updates==129&&snapshot.SequenceEqual(history.Patterns.Weights)&&
                NearToe(old.Pattern,.8*old.Calibrated+.1)&&history.Recurrence.Count==130,
                "128 adımda 34 olasılık bağımsız geçiş matrisiyle uyuşuyor. Geç gelen görüntü yeni sırayı yeniden yazmıyor");
        }

        static void PatternTransferChecks(){
            PatternClockChecks();
            foreach(string mode in new[]{"rare","common","quarter","fair","rareLoss","commonLoss","flip",
                "shift","steady","reverse","loss","repeat","missing20","missing50","allRules"}){
                double before=0,after=0,allBefore=0,allAfter=0;
                int n=0,visible=0,better=0,worse=0;
                bool all=mode=="allRules";
                double missing=mode=="missing20"?.2:mode=="missing50"?.5:0;
                int runs=all?128:32;
                for(int run=0;run<runs;run++){
                    var b=IsolatedWords();var rng=new Random(417628+run);var mask=new Random(285047+run);
                    var older=new[]{false,false,true,true};var last=new[]{false,true,true,false};
                    var streak=new int[4];
                    var seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                    double error=0,gain=0;int comparisons=0;
                    for(int i=0;i<320;i++){
                        int id=rng.Next(4);double draw=rng.NextDouble();
                        bool hidden=mask.NextDouble()<missing;
                        int index=(older[id]?2:0)+(last[id]?1:0);
                        bool bit=((run%16)&(1<<index))!=0;
                        double rate=.95;
                        if((mode=="reverse"||missing>0)&&i>=160||mode=="repeat"&&i/40%2==1)rate=.05;
                        if(mode=="loss"&&i>=160)rate=.5;
                        bool hit=all?bit^(draw<.11):
                            mode=="rare"?draw<.05:mode=="common"?draw<.95:mode=="quarter"?draw<.25:
                            mode=="fair"?draw<.5:mode=="rareLoss"?draw<(i<160?.05:.5):
                            mode=="commonLoss"?draw<(i<160?.95:.5):mode=="flip"?draw<(i<160?.05:.95):
                            mode=="shift"?draw<(i<160?.81:.17):older[id]^(draw<rate);
                        string word=id<2?"x":"y",novel=((char)(0x400+i)).ToString();
                        var w=DecodeSoloTest(b,800+20*i,id%2==0?word+novel:novel+word);
                        var pair=w.SoloTrials.Single().Pair;
                        bool eligible=pair.Sequence.HasValue&&pair.Sequence.Value.Context.HasValue;
                        if(eligible!=(streak[id]>=2))throw new Exception("Joined incomplete detections");
                        if(!hidden){
                            double x=pair.Sequence.HasValue?pair.Sequence.Value.Mixed:pair.Adaptive,y=x;
                            if(eligible){
                                var trial=pair.Sequence.Value.Context.Value;
                                x=trial.Calibrated;y=trial.Pattern;
                                if(trial.Row!=2*index||!(y>=0&&y<=1))throw new Exception("Invalid stream");
                                error+=PairedSight.Loss(y,hit);comparisons++;
                                if(i>=160){
                                    before+=PairedSight.Loss(x,hit);after+=PairedSight.Loss(y,hit);
                                    gain+=PairedSight.Loss(x,hit)-PairedSight.Loss(y,hit);n++;
                                }
                            }
                            if(i>=160){
                                allBefore+=PairedSight.Loss(x,hit);allAfter+=PairedSight.Loss(y,hit);visible++;
                            }
                        }
                        older[id]=last[id];last[id]=hit;
                        streak[id]=hidden?0:streak[id]+1;
                        SettleSolo(b,w,hit&&!hidden,hidden);
                    }
                    var result=b.Mind.Language.ReceptivePool.Solo.ContextComparison;
                    if(result.Windows!=comparisons||result.Classes!=comparisons||!NearToe(error/comparisons,result.Pattern)||
                        !b.Mind.Language.Valid(b.Time)||b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=action||b.Target!=goal)
                        throw new Exception("Observation count, memory or decision changed");
                    if(gain>1e-10)better++;
                    if(gain< -1e-10)worse++;
                }
                if(missing==0?n!=160*runs||visible!=n:!(n>0&&n<visible&&visible<160*runs)||
                    Math.Abs((before-after)-(allBefore-allAfter))>1e-8)throw new Exception("Incorrect coverage");
                Console.WriteLine("    Pattern {0} · {1}/{2} · {3:F6} / {4:F6} · lower/higher {5}/{6} · visible {7:F6} / {8:F6}",
                    mode,n,visible,before/n,after/n,better,worse,allBefore/visible,allAfter/visible);
                if((mode=="flip"||mode=="reverse"||mode=="repeat")&&!(after<before))
                    throw new Exception("No adaptation to a reversal");
            }
            Check(true,"Yeni eşlikçilerde değişen algı ilişkisi, sabit koşullar ve eksik görüntüler aynı tahminlerle karşılaştırılıyor");
        }
    }
}
