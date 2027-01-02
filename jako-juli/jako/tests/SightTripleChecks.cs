using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void SightTripleChecks(string dir){
            var b=IsolatedWords();var pool=b.Mind.Language.ReceptivePool.Solo;
            Func<int,ReceptiveWindow> next=i=>DecodeSoloTest(b,800+20*i,"y"+(char)('a'+i));
            Func<ReceptiveWindow,int> row=w=>{
                var s=w.SoloTrials.Single().Pair.Sequence;
                return !s.HasValue?-2:!s.Value.Context.HasValue?-1:s.Value.Context.Value.Row;
            };
            SettleSolo(b,next(0),false);
            var delayed=next(1);var blocked=next(2);
            if(row(delayed)!=-1||row(blocked)!=-2)throw new Exception("Invented earlier observation");
            SettleSolo(b,delayed,true);SettleSolo(b,blocked,true);
            var first=next(3);
            if(row(first)!=-1)throw new Exception("Backfilled late outcome");
            SettleSolo(b,first,false);
            var eligible=next(4);
            if(row(eligible)!=4)throw new Exception("Reversed context");
            SettleSolo(b,eligible,true);
            var unknown=next(5);SettleSolo(b,unknown,false,true);
            var cold=next(6);if(row(cold)!=-2)throw new Exception("Unknown treated as miss");
            SettleSolo(b,cold,false);
            var one=next(7);if(row(one)!=-1)throw new Exception("Jumped over unknown");
            SettleSolo(b,one,true);
            var two=next(8);if(row(two)!=2)throw new Exception("Fresh context missing");
            SettleSolo(b,two,true);
            var other=DecodeSoloTest(b,980,"zy");
            if(row(other)!=-2)throw new Exception("Wrong position");
            SettleSolo(b,other,true);
            b.Attention.Language.NewCameraSeries(990);
            var restart=next(10);if(row(restart)!=-2)throw new Exception("Wrong camera series");
            SettleSolo(b,restart,false);
            Func<Bird,SightTriples> history=x=>SoloFor(x,'y').BeforeHit.Single().First.Pairs.Transitions.Triples;
            var h=history(b);
            Check(pool.ContextComparison.Windows==2&&h.Counts.Sum()==2&&h.Counts[5]==1&&h.Counts[3]==1&&
                CareReading.PairedSightLine(pool).Contains("Öncesi bilinen 2 gözlem")&&b.Mind.Language.Valid(b.Time),
                "İki önceki görüntü için geç yanıt, belirsiz sonuç, konum ve kamera değişimi ayrı tutuluyor");
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);
            var doc=XDocument.Load(store.FileName);
            if(doc.Descendants("BackgroundTrust").Any()||doc.Descendants("SightBackground").Any()||
               doc.Descendants("Continuity").Any()||doc.Descendants("SightContinuity").Any()||
               doc.Descendants("Binding").Any()||doc.Descendants("Related").Any()||
               doc.Descendants("LogGap").Any()||doc.Descendants("SeparateWord").Any()||
               doc.Descendants("IntervalCorrection").Any()||doc.Descendants("NearWord").Any()||
               doc.Descendants("Neighbours").Any()||doc.Descendants("LocalMatches").Any()||
               pool.Continuity.Windows==0||copy.Mind.Language.ReceptivePool.Solo.Continuity.Windows!=0||
               copy.Mind.Language.ReceptivePool.Solo.ContextComparison.Windows!=0)
                throw new Exception("Session confidence leaked into saved model");
            var patterns=history(copy).Patterns;
            if(patterns.Updates!=2||!patterns.Weights.SequenceEqual(h.Patterns.Weights)||
                !CareReading.PairedSightLine(pool).Contains("Olası örüntüler"))
                throw new Exception("Pattern persistence or panel");
            var rates=patterns.Rates;
            if(rates.Support!=h.Patterns.Rates.Support||!rates.Weights.SequenceEqual(h.Patterns.Rates.Weights)||
                !CareReading.PairedSightLine(pool).Contains("Görülme sıklığı"))throw new Exception("Frequency persistence");
            double rateSupport=rates.Support;
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,0,2.0}){
                rates.Support=bad;
                if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Invalid rate support");
            }
            rates.Support=rateSupport;
            double[] posterior=rates.Weights;
            foreach(double bad in new[]{double.NaN,double.PositiveInfinity,-.1,2.0,0.0}){
                rates.Weights=(double[])posterior.Clone();
                rates.Weights[0]=bad;
                if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Invalid rate posterior");
            }
            rates.Weights=new double[12];
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Short rate posterior");
            rates.Weights=posterior;
            var sign=rates.Polarity;
            if(sign.Updates!=2||sign.Support!=rates.Support||
               !sign.Weights.SequenceEqual(h.Patterns.Rates.Polarity.Weights)||
               !CareReading.PairedSightLine(pool).Contains("tersine dönme"))throw new Exception("Sign storage");
            var signed=sign.Weights;
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,-.1,2.0,0.0}){
                sign.Weights=(double[])signed.Clone();sign.Weights[0]=bad;
                if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Invalid sign weight");
            }
            sign.Weights=new double[45];
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Wrong sign dimension");
            sign.Weights=signed;sign.Updates=3;
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Extra sign updates");
            sign.Updates=2;sign.Support=1;
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Missing sign evidence");
            sign.Support=rates.Support;
            var confidence=sign.Confidence;
            var original=h.Patterns.Rates.Polarity.Confidence;
            if(confidence.Updates!=2||confidence.Fast!=original.Fast||confidence.Slow!=original.Slow||
               confidence.FastMass!=original.FastMass||confidence.SlowMass!=original.SlowMass||
               !CareReading.PairedSightLine(pool).Contains("zayıflayan bağa"))throw new Exception("Confidence storage");
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,-2.0,1.0}){
                confidence.Fast=bad;
                if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Impossible recent savings");
                confidence.Fast=original.Fast;confidence.SlowMass=bad;
                if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Impossible confidence support");
                confidence.SlowMass=original.SlowMass;
            }
            confidence.Slow=confidence.Fast+.5*(confidence.SlowMass-confidence.FastMass);
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Impossible difference in savings");
            confidence.Slow=original.Slow;
            confidence.Updates=3;
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Extra confidence updates");
            confidence.Updates=original.Updates;
            if(!copy.Mind.Language.Valid(copy.Time))throw new Exception("Damaged confidence history");
            doc.Descendants("Polarity").Elements("Confidence").Remove();
            doc.Save(store.FileName);
            var beforeConfidence=Store.Read(store.FileName);
            var previousSign=history(beforeConfidence).Patterns.Rates.Polarity;
            if(previousSign.Confidence!=null||!previousSign.Weights.SequenceEqual(signed))
                throw new Exception("Invented earlier reliability");
            for(int i=0;i<3;i++){
                var test=DecodeSoloTest(beforeConfidence,1050+20*i,"y"+(char)('p'+i));
                if(i==2){
                    var t=test.SoloTrials.Single().Pair.Sequence.Value.Context.Value;
                    if(t.Damped!=t.Polarity)throw new Exception("Damped without evidence");
                }
                SettleSolo(beforeConfidence,test,i==1);
            }
            Check(previousSign.Confidence.Updates==1&&previousSign.Updates==3&&
                beforeConfidence.Mind.Language.Valid(beforeConfidence.Time),
                "Önceki yön belleği korunuyor. Güven hesabı geçmişe puan vermeden ilk geçerli üçlüyle başlıyor");
            doc.Descendants("Rates").Elements("Polarity").Remove();
            doc.Save(store.FileName);
            var beforeSign=Store.Read(store.FileName);
            var previousRates=history(beforeSign).Patterns.Rates;
            if(previousRates.Polarity!=null||!previousRates.Weights.SequenceEqual(posterior))
                throw new Exception("Inferred older sign weights");
            for(int i=0;i<3;i++){
                var test=DecodeSoloTest(beforeSign,1050+20*i,"y"+(char)('p'+i));
                if(i==2){
                    var t=test.SoloTrials.Single().Pair.Sequence.Value.Context.Value;
                    if(t.Polarity!=t.RateMix)throw new Exception("Inferred older sign forecast");
                }
                SettleSolo(beforeSign,test,i==1);
            }
            Check(previousRates.Polarity.Updates==1&&previousRates.Polarity.Support==1&&
                history(beforeSign).Patterns.Updates==3&&beforeSign.Mind.Language.Valid(beforeSign.Time),
                "Önceki sıklık belleği korunuyor. Yeni yön hesabı ilk geçerli üçlüden başlıyor");
            doc.Descendants("Patterns").Elements("Rates").Remove();
            doc.Save(store.FileName);
            var noRates=Store.Read(store.FileName);
            var older=history(noRates);
            var neutralRate=SightTriples.Forecast(false,true,.1,older.Latest+1,older);
            if(older.Patterns.Rates!=null||!older.Patterns.Weights.SequenceEqual(patterns.Weights)||
                neutralRate.Pattern!=neutralRate.RateMix)throw new Exception("Retroactive rate confidence");
            for(int i=0;i<3;i++){
                var test=DecodeSoloTest(noRates,1050+20*i,"y"+(char)('p'+i));
                SettleSolo(noRates,test,i==1);
            }
            Check(older.Patterns.Updates==3&&older.Patterns.Rates.Support==1&&noRates.Mind.Language.Valid(noRates.Time),
                "Eski örüntü geçmişi korunuyor. Yeni sıklık hesabı ilk karşılaştırılabilir gözlemle başlıyor");
            doc.Descendants("Triples").Elements("Patterns").Remove();
            doc.Save(store.FileName);
            var previous=Store.Read(store.FileName);
            var priorHistory=history(previous);
            if(priorHistory.Patterns!=null||priorHistory.Recurrence.Count!=2)
                throw new Exception("Inferred past pattern scores");
            for(int i=0;i<3;i++){
                var test=DecodeSoloTest(previous,1050+20*i,"y"+(char)('p'+i));
                if(i==2){
                    var frozen=test.SoloTrials.Single().Pair.Sequence.Value.Context.Value;
                    if(!NearToe(frozen.Pattern,.8*frozen.Calibrated+.1))throw new Exception("Missing neutral start");
                }
                SettleSolo(previous,test,i==1);
            }
            Check(priorHistory.Patterns.Updates==1&&previous.Mind.Language.Valid(previous.Time),
                "Örüntü ağırlıkları saklanıyor. Önceki sürümde ilk yeni üçlüyle başlıyor, geçmişe sonuç yazılmıyor");
            double[] saved=patterns.Weights;
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,-.1,2.0,0.0}){
                patterns.Weights=(double[])saved.Clone();
                patterns.Weights[0]=bad;
                if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Invalid pattern posterior");
            }
            patterns.Weights=new double[33];
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Short pattern posterior");
            patterns.Weights=saved;patterns.Updates=3;
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Excess pattern updates");
            patterns.Updates=2;
            var originalScores=history(copy).Recurrence;
            history(copy).Recurrence=null;
            if(copy.Mind.Language.Valid(copy.Time))throw new Exception("Unscored patterns");
            history(copy).Recurrence=originalScores;
            var subset=priorHistory.Patterns;
            double neutral=subset.Weights[0];
            subset.Weights[33]+=neutral-.01;
            subset.Weights[0]=.01;
            if(previous.Mind.Language.Valid(previous.Time))throw new Exception("Impossible first update");
            foreach(var item in doc.Descendants("Recurrence"))
                item.Attributes().Where(a=>a.Name=="Evaluated"||a.Name=="Evidence"||a.Name=="Support").Remove();
            doc.Save(store.FileName);
            var beforeCalibration=Store.Read(store.FileName);
            doc.Descendants("Triples").Elements("Recurrence").Remove();
            doc.Save(store.FileName);
            var beforeRecurrence=Store.Read(store.FileName);
            doc.Descendants("Solo").Descendants("Transitions").Elements("Triples").Remove();
            doc.Save(store.FileName);
            var old=Store.Read(store.FileName);
            if(history(old)!=null||!h.Weights.SequenceEqual(history(copy).Weights)||
                history(copy).RecentSavings!=h.RecentSavings)throw new Exception("Wrong context after load");
            if(history(beforeRecurrence).Recurrence!=null||history(copy).Recurrence.Changes!=h.Recurrence.Changes||
                history(copy).Recurrence.RecentGain!=h.Recurrence.RecentGain||h.Recurrence.Count!=2||
                !CareReading.PairedSightLine(pool).Contains("İki adım önceki"))throw new Exception("Recurrence migration");
            var current=history(copy).Recurrence;
            Check(history(beforeCalibration).Recurrence.Evaluated==0&&current.Evaluated==2&&
                current.Evidence==h.Recurrence.Evidence&&current.Support==h.Recurrence.Support&&
                CareReading.PairedSightLine(pool).Contains("güveni ayarlanınca"),
                "Tahmin güveni yeni kayıtta korunuyor, eski kayda geçmişte verilmemiş tahminler yazılmıyor");
            foreach(var bird in new[]{old,beforeRecurrence,beforeCalibration,copy}){
                for(int i=0;i<3;i++){
                    var w=DecodeSoloTest(bird,1050+20*i,"y"+(char)('p'+i));
                    if(row(w)!=(i==0?-2:i==1?-1:2))throw new Exception("Context leaked through storage");
                    if(i==2&&bird!=copy){
                        var t=w.SoloTrials.Single().Pair.Sequence.Value.Context.Value;
                        if(t.Calibrated!=t.Revised)throw new Exception("Reconstructed reliability");
                        if(bird!=beforeCalibration&&(t.Return!=.5||t.Revised!=t.Blend))
                            throw new Exception("Reconstructed change history");
                    }
                    SettleSolo(bird,w,i==1);
                }
                if(history(bird).Counts.Sum()!=(bird==old?1:3)||
                    history(bird).Recurrence.Count!=(bird==copy||bird==beforeCalibration?3:1)||
                    history(bird).Recurrence.Evaluated!=(bird==copy?3:1)||
                    !bird.Mind.Language.Valid(bird.Time))
                    throw new Exception("Invalid transition after upgrade");
            }
            Check(true,"Kayıttan yalnızca toplamlar dönüyor, eski kayıtta iki adımlı geçmiş ilk yeni üçlüyle başlıyor");
            var rec=h.Recurrence;
            double evidence=rec.Evidence,support=rec.Support;
            rec.Evidence=double.NaN;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Invalid evidence");
            rec.Evidence=rec.Support;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Unattainable reliability");
            rec.Evidence=evidence;rec.Support=double.PositiveInfinity;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Infinite support");
            rec.Support=support;rec.Evaluated=0;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Reliability without forecasts");
            rec.Evaluated=rec.Count;
            double changes=rec.Changes;rec.Changes=rec.Recent;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Invented change");
            rec.Changes=changes;double square=rec.Squares;rec.Squares=double.NaN;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Invalid weight square");
            rec.Squares=square;double gain=rec.RecentGain;rec.RecentGain=rec.Recent+1;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Impossible gain");
            rec.RecentGain=gain;rec.Count++;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Excess comparison");
            rec.Count--;
            Check(b.Mind.Language.Valid(b.Time),"Eski üçlü sayıları yeni karşılaştırmaya aktarılmıyor, imkânsız değişim, hata ve ağırlık reddediliyor");
            double w0=h.Weights[0];h.Weights[0]=.01;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Invented weight");
            h.Weights[0]=w0;
            h.Counts[5]--;h.Counts[7]++;h.Weights[7]=h.Weights[5];h.Weights[5]=0;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Overused hit-hit");
            h.Counts[7]--;h.Counts[5]++;h.Weights[5]=h.Weights[7];h.Weights[7]=0;
            double keep=h.RecentSavings;h.RecentSavings=double.NaN;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Invalid short history");
            h.RecentSavings=keep;double second=h.AgainstMix.Second;h.AgainstMix.Second=1+h.Mass;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Unbounded paired gap");
            h.AgainstMix.Second=second;
            h.Counts=new long[7];
            Check(!b.Mind.Language.Valid(b.Time),"Eksik dizi, fazla geçiş, uydurma ağırlık ve tutarsız hata momenti reddediliyor");
            TripleMomentChecks();
            TriplePatternChecks();
            SightRecurrenceChecks();
            PatternTransferChecks();
            PolarityTransferChecks();
            SightBackgroundChecks();
            SightContinuityChecks();
            SightBindingChecks();
            SightIntervalChecks();
        }

        static void TripleMomentChecks(){
            // Deliver the newest result first in each block. Compute all
            // departures and spreads from a separate log of frozen trials.
            var history=new SightTriples();
            var log=new List<double[]>();int active=0;
            for(int block=0;block<40;block++){
                var pending=new List<double[]>();
                var frozen=new SightTriples.Trial[4];
                for(int j=0;j<4;j++){
                    int at=block*15+j*3+3;
                    var trial=SightTriples.Forecast(j>=2,j%2==1,.5,at,history);
                    frozen[j]=trial;
                    var table=new double[8];
                    double m=0,s=0,shortGap=0;
                    foreach(var r in log){
                        double k=Math.Pow(.5,(at-r[0])/32);
                        m+=k;s+=k*k;table[(int)r[1]]+=k;
                        shortGap+=Math.Pow(.5,(at-r[0])/4)*(r[2]-r[4]);
                    }
                    double gain=1;
                    for(int i=2;i<=3;i++){
                        double gap=0,power=0,scatter=0;
                        foreach(var r in log){
                            double k=Math.Pow(.5,(at-r[0])/32);
                            gap+=k*(r[i]-r[4]);power+=k*r[i+3];
                        }
                        foreach(var r in log)scatter+=Math.Pow(.5,(at-r[0])/32)*Math.Pow(r[i]-r[4]-gap/m,2);
                        double n=s>0?m*m/s:0;
                        double lower=n>2?gap-2*Math.Sqrt(m*scatter/(n-1)):0;
                        gain=Math.Max(0,Math.Min(gain,lower/(.25+power)));
                    }
                    int p=2*j,q=p^4;
                    double one=(.5+table[p+1]+table[q+1])/(1+table[p]+table[p+1]+table[q]+table[q+1]);
                    double two=(.5+table[p+1])/(1+table[p]+table[p+1]);
                    double result=.5+Math.Max(0,Math.Min(1,4*shortGap))*gain*(two-.5);
                    if(trial.Row!=p||!NearToe(one,trial.One)||!NearToe(two,trial.Two)||
                        !NearToe(result,trial.Blend))throw new Exception(string.Format(
                            "Mismatch on delayed triples {0} · one {1:G14}/{2:G14} two {3:G14}/{4:G14} mix {5:G14}/{6:G14}",
                            at,one,trial.One,two,trial.Two,result,trial.Blend));
                    if(gain>0)active++;
                    bool hit=(j==1||j==2)^(block%17==10);
                    pending.Add(new[]{(double)at,p+(hit?1.0:0),.25,PairedSight.Loss(one,hit),
                        PairedSight.Loss(two,hit),Math.Pow(.5-two,2),Math.Pow(one-two,2)});
                }
                for(int j=3;j>=0;j--){
                    var r=pending[j];double y=r[1]%2;
                    history.Score(frozen[j],(long)r[0],.5,y==1);log.Add(r);
                }
            }
            Check(active>0&&SightTriples.Forecast(true,false,.1,100000,history).Blend==.1,
                "Ters teslim edilen 160 tahmin bağımsız ağırlık hesabıyla uyuşuyor, uzun aradan sonra katkı sönüyor");
        }

        static void TriplePatternChecks(){
            // Same draws for choosing a word, its position and noise
            // in every condition. Always an unseen companion token.
            foreach(string mode in new[]{"block","twostep","interaction","onestep","random","rare","reversal"}){
                int wins=0,worse=0,samples=0;
                var totals=new double[5];
                for(int run=0;run<32;run++){
                    var bird=IsolatedWords();var rng=new Random(4316092+run);
                    var seed=bird.Seed;var decision=bird.Mind.Intention;var action=bird.Action;var goal=bird.Target;
                    var older=new[]{false,false,true,true};var last=new[]{false,true,true,false};
                    var summary=new double[3];
                    double advantage=0;int comparisons=0;
                    for(int i=0;i<320;i++){
                        int id=rng.Next(4);double draw=rng.NextDouble();
                        bool hit=mode=="rare"?draw<.05:mode=="random"?draw<.5:
                            mode=="block"?!older[id]:mode=="onestep"?last[id]^(draw<.95):
                            mode=="interaction"?last[id]^older[id]^(draw<.05):
                            older[id]^(draw<(mode=="reversal"&&i>=160?.05:.95));
                        string word=id<2?"x":"y",novel=((char)(0x400+i)).ToString();
                        var w=DecodeSoloTest(bird,800+20*i,id%2==0?word+novel:novel+word);
                        var t=w.SoloTrials.Single().Pair;
                        if(t.Sequence.HasValue&&t.Sequence.Value.Context.HasValue){
                            comparisons++;var seq=t.Sequence.Value;var q=seq.Context.Value;
                            if(q.Row!=(older[id]?4:0)+(last[id]?2:0))throw new Exception("Sequence crossed words");
                            double[] estimates={seq.Mixed,q.One,q.Two,q.Slow,q.Blend};
                            summary[0]+=PairedSight.Loss(seq.Mixed,hit);
                            summary[1]+=PairedSight.Loss(q.One,hit);
                            summary[2]+=PairedSight.Loss(q.Blend,hit);
                            if(i>=160){
                                for(int j=0;j<5;j++)totals[j]+=PairedSight.Loss(estimates[j],hit);
                                advantage+=PairedSight.Loss(seq.Mixed,hit)-PairedSight.Loss(q.Blend,hit);
                                samples++;
                            }
                        }
                        older[id]=last[id];last[id]=hit;
                        SettleSolo(bird,w,hit);
                    }
                    var c=bird.Mind.Language.ReceptivePool.Solo.ContextComparison;
                    if(comparisons!=312||c.Windows!=comparisons||c.Classes!=comparisons||
                        !NearToe(c.Original,summary[0]/comparisons)||!NearToe(c.Adaptive,summary[1]/comparisons)||
                        !NearToe(c.Mixed,summary[2]/comparisons)||!bird.Mind.Language.Valid(bird.Time)||
                        bird.Seed!=seed||bird.Mind.Intention!=decision||bird.Action!=action||bird.Target!=goal)
                        throw new Exception("Session score, history or action");
                    if(advantage>1e-10)wins++;
                    if(advantage< -1e-10)worse++;
                }
                Console.WriteLine("    Triple {0} · lower {1} higher {2} · {3} · mix, one, two, slow, final {4}",
                    mode,wins,worse,samples,string.Join(" / ",totals.Select(v=>(v/samples).ToString("F6"))));
                if(samples!=5120)throw new Exception("Missed encounters");
                if((mode=="block"||mode=="twostep"||mode=="interaction")&&
                    !(totals[4]<totals[0]&&totals[4]<totals[1]))throw new Exception("No context transfer");
                if(mode=="reversal"&&totals[4]>=totals[3])throw new Exception("Missing recovery");
            }
            Check(true,"Yedi dizide toplam 35.840 yeni eşlikçi için duyumdan önceki iki sonucun katkısı ölçülüyor");
        }
    }
}
