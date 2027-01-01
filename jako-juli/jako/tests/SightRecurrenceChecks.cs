using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Recompute the estimates from individual, pre-outcome predictions.
        // The reference weights are aligned to the new hearing directly.
        static double RecurrenceReference(List<double[]> log,int at,SightTriples.Trial t){
            double changes=.5,total=1,mass=0,squares=0,gap=0,power=0,recent=0,scatter=0;
            foreach(var r in log){
                double k=Math.Pow(2,(r[0]-at)/4),w=Math.Pow(2,(r[0]-at)/32);
                total+=k;changes+=k*r[1];
                mass+=w;squares+=w*w;
                gap+=w*r[2];recent+=k*r[2];power+=w*r[3];
            }
            double p=t.Row>=4?1-changes/total:changes/total;
            if(!NearToe(p,t.Return))throw new Exception("Wrong two-step probability");
            if(squares==0||mass*mass<=2*squares)return t.Blend;
            foreach(var r in log)scatter+=Math.Pow(2,(r[0]-at)/32)*Math.Pow(r[2]-gap/mass,2);
            double spread=Math.Sqrt(mass*scatter/(mass*mass/squares-1));
            double gain=Math.Min(1,Math.Max(0,(gap-2*spread)/(.25+power)));
            return t.Blend+gain*Math.Min(1,Math.Max(0,4*recent))*(p-t.Blend);
        }

        static void RecurrenceClockChecks(){
            var history=new SightTriples();
            var log=new List<double[]>();int active=0,softened=0;
            // Freeze the batch before delivering any of its final camera
            // results, newest first. Each trial has two earlier readings.
            for(int block=0;block<48;block++){
                var frozen=new SightTriples.Trial[3];
                int first=11*block+3;
                for(int j=0;j<3;j++){
                    int at=first+3*j;
                    var t=SightTriples.Forecast(at%2==0,at%5<2,.5,at,history);
                    if(!NearToe(t.Revised,RecurrenceReference(log,at,t)))throw new Exception("Incorrect timing");
                    double ratio=log.Sum(r=>Math.Pow(2,(r[0]-at)/8)*r[4]);
                    double expected=.5+Math.Min(1,Math.Exp(2*ratio))*(t.Revised-.5);
                    if(!NearToe(t.Calibrated,expected))throw new Exception("Misdated evidence");
                    if(Math.Abs(t.Calibrated-t.Revised)>1e-10)softened++;
                    if(t.Revised!=t.Blend)active++;
                    frozen[j]=t;
                }
                for(int j=2;j>=0;j--){
                    var t=frozen[j];int at=first+3*j;
                    bool change=(block%15!=0)^(block>=24),hit=(t.Row>=4)^change;
                    double y=hit?1:0;
                    log.Add(new[]{(double)at,change?1.0:0,Math.Pow(t.Blend-y,2)-Math.Pow(t.Return-y,2),
                        Math.Pow(t.Blend-t.Return,2),Math.Log(2*Math.Min(.99,Math.Max(.01,1-Math.Abs(y-t.Revised))))});
                    history.Score(t,at,.5,hit);
                }
            }
            var late=SightTriples.Forecast(false,true,.1,100000,history);
            Check(active>0&&history.Recurrence.Count==144&&late.Return==.5&&late.Revised==late.Blend,
                "Ters teslim edilen 144 tahmin ayrı hesapla uyuşuyor, uzun aradan sonra tekrar izinin katkısı sönüyor");
            Check(softened>0&&late.Calibrated==late.Revised&&history.Recurrence.Evaluated==144,
                "Tahminin güveni gecikmiş gözlemin duyum anına göre değişiyor, eski hatanın etkisi sönüyor");
            var recovery=new SightRecurrence();
            var certain=new SightTriples.Trial{Revised=1,Blend=1,Return=1};
            recovery.Score(certain,false,1,0);
            var nextTrial=new SightTriples.Trial{Blend=1};
            recovery.Forecast(ref nextTrial,1);
            if(!(nextTrial.Calibrated>.5&&nextTrial.Calibrated<.501))throw new Exception("Unbounded surprise");
            for(int i=0;i<8;i++)recovery.Score(certain,true,1,0);
            recovery.Forecast(ref nextTrial,1);
            Check(nextTrial.Calibrated==1,"Kesin görünen yanlış tahmin sonraki kanıtlarla yeniden güven kazanabiliyor");
            // Give the new estimate exactly one favourable error among
            // equal predictions. It should not gain any influence.
            var single=new SightRecurrence();
            for(int i=0;i<32;i++){
                var t=new SightTriples.Trial{Blend=.5,Return=i==31?1:.5,Row=0};
                single.Score(t,true,1,0);
            }
            var next=new SightTriples.Trial{Blend=.25};
            single.Forecast(ref next,1);
            Check(next.Return>.5&&next.Revised==next.Blend,
                "Tek başarılı sapma iki adım önceki sonuca ek ağırlık kazandırmıyor");
        }

        static void SightRecurrenceChecks(){
            RecurrenceClockChecks();
            ReplaySightHistory(false);
            ReplaySightHistory(true);
            Check(true,"Sekiz koşulda 40.960 yeni eşlikçiyle aynı karşılaşmalarda sıralı ve tekrara dayalı tahminler karşılaştırılıyor");
            Check(true,"İki farklı eksik görüntü oranında boşluğun iki yanı birleştirilmiyor ve eksik geçmiş yeni tahmine katkı vermiyor");
            Check(true,"Yeni örneklerde seyrek ya da sık algılanan bir sınıf rastgeleleşince güven ayarı hatayı azaltıyor");
        }

        static void ReplaySightHistory(bool calibrate){
            // Identical draws for stream selection and noise. Only the
            // visibility changes between the three reversal replays.
            var modes=new[]{"reverse","restore","random","rare","steady","middle","loss","repeat","missing20","missing50"};
            if(calibrate)modes=modes.Concat(new[]{"rareLoss","commonLoss","common","rareFlip","quarter"}).ToArray();
            foreach(string mode in modes){
                double missing=mode=="missing20"?.2:mode=="missing50"?.5:0;
                int wins=0,worse=0,n=0,clear=0,first=0;
                double fullPrior=0,fullRevised=0,fullCalibrated=0;
                var total=new double[5];var early=new double[5];
                for(int run=0;run<32;run++){
                    var bird=IsolatedWords();var rng=new Random((calibrate?973120:867246)+run);
                    var mask=new Random((calibrate?158203:582041)+run);var streak=new int[4];
                    var seed=bird.Seed;var decision=bird.Mind.Intention;var action=bird.Action;var goal=bird.Target;
                    var older=new[]{false,false,true,true};var last=new[]{false,true,true,false};
                    double gain=0,session=0,adjusted=0;int comparisons=0;
                    for(int i=0;i<320;i++){
                        int id=rng.Next(4);double draw=rng.NextDouble();
                        bool hidden=mask.NextDouble()<missing;
                        double rate=.95;
                        if((mode=="reverse"||missing>0)&&i>=160||mode=="restore"&&i<160||
                            mode=="repeat"&&i/40%2==1)rate=.05;
                        if(mode=="loss"&&i>=160)rate=.5;
                        bool hit=mode=="rare"?draw<.05:mode=="random"?draw<.5:
                            mode=="rareLoss"?draw<(i<160?.05:.5):mode=="commonLoss"?draw<(i<160?.95:.5):
                            mode=="common"?draw<.95:mode=="rareFlip"?draw<(i<160?.05:.95):mode=="quarter"?draw<.25:
                            mode=="middle"?older[id]^last[id]^(draw<.05):older[id]^(draw<rate);
                        string word=id<2?"x":"y",novel=((char)(0x400+i)).ToString();
                        var w=DecodeSoloTest(bird,800+20*i,id%2==0?word+novel:novel+word);
                        var t=w.SoloTrials.Single().Pair;
                        bool eligible=t.Sequence.HasValue&&t.Sequence.Value.Context.HasValue;
                        if(eligible!=(streak[id]>=2))throw new Exception("Jumped over unresolved result");
                        if(!hidden&&i>=160){
                            double prior=t.Sequence.HasValue?t.Sequence.Value.Mixed:t.Adaptive;
                            if(eligible)prior=t.Sequence.Value.Context.Value.Blend;
                            fullPrior+=PairedSight.Loss(prior,hit);
                            fullRevised+=PairedSight.Loss(eligible?t.Sequence.Value.Context.Value.Revised:prior,hit);
                            fullCalibrated+=PairedSight.Loss(eligible?t.Sequence.Value.Context.Value.Calibrated:prior,hit);
                            clear++;
                        }
                        if(eligible&&!hidden){
                            var seq=t.Sequence.Value;var q=seq.Context.Value;
                            if(q.Row!=(older[id]?4:0)+(last[id]?2:0))throw new Exception("Mixed streams");
                            comparisons++;session+=PairedSight.Loss(q.Revised,hit);
                            adjusted+=PairedSight.Loss(q.Calibrated,hit);
                            if(!(q.Calibrated>=Math.Min(q.Revised,.5)&&q.Calibrated<=Math.Max(q.Revised,.5)))
                                throw new Exception("Reversed or amplified opinion");
                            if(i>=160){
                                double[] p={seq.Mixed,q.Blend,q.Return,q.Revised,q.Calibrated};
                                for(int j=0;j<p.Length;j++){
                                    if(!(p[j]>=0&&p[j]<=1))throw new Exception("Invalid probability");
                                    double loss=PairedSight.Loss(p[j],hit);
                                    total[j]+=loss;
                                    if(i<184)early[j]+=loss;
                                }
                                gain+=calibrate?PairedSight.Loss(q.Revised,hit)-PairedSight.Loss(q.Calibrated,hit):
                                    PairedSight.Loss(q.Blend,hit)-PairedSight.Loss(q.Revised,hit);
                                if(i<184)first++;
                                n++;
                            }
                        }
                        older[id]=last[id];last[id]=hit;
                        streak[id]=hidden?0:streak[id]+1;
                        SettleSolo(bird,w,hit&&!hidden,hidden);
                    }
                    var c=bird.Mind.Language.ReceptivePool.Solo.ContextComparison;
                    if(missing==0&&comparisons!=312||c.Windows!=comparisons||comparisons==0||
                        !NearToe(c.Revised,session/comparisons)||!NearToe(c.Calibrated,adjusted/comparisons)||
                        !bird.Mind.Language.Valid(bird.Time)||bird.Seed!=seed||bird.Mind.Intention!=decision||
                        bird.Action!=action||bird.Target!=goal)throw new Exception("Accounting, memory or decision changed");
                    if(gain>1e-10)wins++;
                    if(gain< -1e-10)worse++;
                }
                Console.WriteLine("    {0} · lower {1} higher {2} · {3} · base order return revised calibrated {4} · first 24 {5}",
                    (calibrate?"Calibration ":"Recurrence ")+mode,wins,worse,n,string.Join(" / ",total.Select(x=>(x/n).ToString("F6"))),
                    string.Join(" / ",early.Select(x=>(x/first).ToString("F6"))));
                if(missing>0){
                    Console.WriteLine("    Visibility {0} · {1}/{2} · all clear {3:F6} / {4:F6} / {5:F6}",
                        mode,n,clear,fullPrior/clear,fullRevised/clear,fullCalibrated/clear);
                    if(!(n>0&&n<clear&&clear<5120)||!NearToe(fullPrior-total[1],fullRevised-total[3])||
                        !NearToe(fullPrior-total[1],fullCalibrated-total[4]))
                        throw new Exception("Unobserved results influenced forecast");
                    continue;
                }
                if(n!=5120||first!=768||clear!=n)throw new Exception("Missing observations");
                if(calibrate){
                    if((mode=="rareLoss"||mode=="commonLoss")&&!(total[4]<total[3]&&early[4]<early[3]))
                        throw new Exception("No adaptation to a lost bias");
                    continue;
                }
                if((mode=="reverse"||mode=="restore")&&!(total[3]<total[1]&&total[3]<total[0]))
                    throw new Exception("No improvement after reversal");
                if((mode=="rare"||mode=="random"||mode=="middle")&&!(total[3]<total[2]))
                    throw new Exception("Failed to discount unreliable recurrence");
            }
        }
    }
}
