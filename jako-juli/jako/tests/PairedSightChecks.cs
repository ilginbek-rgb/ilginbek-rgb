using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PairedSightChecks(string dir){
            SightTransitionChecks(System.IO.Path.Combine(dir,"transition"));
            PairDeliveryChecks(dir);
            PairErrorChecks();
            PairNoiseChecks();
            // Each run has the same 288 new companions, position schedule
            // and detector results (miss, hit, miss, hit...). Only the
            // assignment of the familiar word to the same observation varies.
            for(int mode=0;mode<4;mode++){
                var b=IsolatedWords();var language=b.Mind.Language;
                var seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                var losses=new double[8];double original=0,adaptive=0,matched=0,adjusted=0;
                for(int k=0;k<288;k++){
                    string novel=((char)(0x400+k)).ToString();
                    int side=k/2%2,phase=k/96;
                    bool hit=k%2==1;
                    bool reversed=mode==0?phase==1:mode==1?side==1:mode==2?k/4%2==1:k/8%2==1;
                    string word=hit^reversed?"x":"y";
                    var w=DecodeSoloTest(b,800+20*k,side==0?word+novel:novel+word);
                    var t=w.SoloTrials.Single().Pair;
                    var p=new[]{t.Original,t.Long,t.Short,t.Other,t.Adaptive,
                        t.Sequence.HasValue?t.Sequence.Value.Adjusted:t.Adaptive};
                    for(int i=0;i<p.Length;i++){
                        if(!(p[i]>=0&&p[i]<=1))throw new Exception("Invalid paired estimate");
                        losses[i]+=Math.Pow(p[i]-(hit?1:0),2);
                    }
                    if(t.Sequence.HasValue){
                        matched+=Math.Pow(p[4]-(hit?1:0),2);
                        adjusted+=Math.Pow(p[5]-(hit?1:0),2);
                    }
                    var seq=t.Sequence;
                    double mix=seq.HasValue?seq.Value.Mixed:t.Adaptive;
                    losses[6]+=PairedSight.Loss(mix,hit);
                    losses[7]+=PairedSight.Loss(seq.HasValue&&seq.Value.Context.HasValue?
                        seq.Value.Context.Value.Blend:mix,hit);
                    SettleSolo(b,w,hit);
                    if(k%96!=95)continue;
                    original+=losses[0];adaptive+=losses[4];
                    Console.WriteLine("    New companion {0} phase {1} · {2}",mode,phase,
                        string.Join(" / ",losses.Select(v=>(v/96).ToString("F6"))));
                    if(mode==0&&phase==1&&!(losses[2]<losses[4]&&losses[4]<losses[0]&&losses[0]<losses[1]))
                        throw new Exception("Reversed relationship");
                    if(mode==1&&!(losses[4]<losses[0]&&losses[0]<losses[3]))
                        throw new Exception("Different positions");
                    if(mode==2&&!(losses[4]>24&&losses[4]>losses[0]))
                        throw new Exception("Lost alternating control");
                    if(mode==2&&losses[5]>=losses[4]/2||mode==3&&!NearToe(losses[4],losses[5]))
                        throw new Exception("One previous result cannot resolve a two-step cycle");
                    if(mode==3&&phase>0&&losses[7]>=losses[6]/2)throw new Exception("Missed longer cycle");
                    Array.Clear(losses,0,losses.Length);
                }
                var pool=language.ReceptivePool.Solo;
                Check(pool.Comparison.Windows==288&&pool.Comparison.Classes==288&&
                    NearToe(pool.Comparison.Original,original/288)&&NearToe(pool.Comparison.Adaptive,adaptive/288)&&
                    pool.SequenceComparison.Windows==284&&NearToe(pool.SequenceComparison.Original,matched/284)&&
                    NearToe(pool.SequenceComparison.Adaptive,adjusted/284)&&(adaptive<original)==(mode<2)&&
                    b.Seed==seed&&b.Mind.Intention==decision&&b.Action==action&&
                    b.Target==goal&&language.Valid(b.Time),
                    new[]{"Görüntü sırası değişmeden tersine dönen sözcük bağı yeni eşlikçilerle yeniden öğreniliyor",
                        "Aynı sözcüğün iki konumdaki deneyimleri karşıt yönleri koruyor",
                        "Dört gözlemde bir yön değiştiğinde bir önceki sonuç ek bilgi sağlıyor",
                        "Sekiz gözlemde bir değişimi tek önceki sonuç ayırt edemiyor"}[mode]);
            }
        }

        static void PairNoiseChecks(){
            // Same unseen companion, order and detector streams in both
            // layouts. Score only the second block, after the mapping flips.
            foreach(bool informative in new[]{true,false}){
                int count=0,wins=0;
                var totals=new double[6];
                for(int run=0;run<12;run++){
                    var b=IsolatedWords();var rng=new Random(847153+run);
                    double difference=0;
                    for(int k=0;k<192;k++){
                        string novel=((char)(0x400+k)).ToString();
                        bool first=rng.Next(2)==0,hit=rng.Next(2)==1;
                        bool flip=rng.NextDouble()>(informative?.8:.5);
                        string word=hit^(k>=96)^flip?"x":"y";
                        var w=DecodeSoloTest(b,800+20*k,first?word+novel:novel+word);
                        var t=w.SoloTrials.Single().Pair;
                        if(k>=96){
                            double[] values={t.Original,t.Long,t.Short,t.Other,t.Adaptive,
                                t.Sequence.HasValue?t.Sequence.Value.Adjusted:t.Adaptive};
                            for(int i=0;i<values.Length;i++)totals[i]+=Math.Pow((hit?1:0)-values[i],2);
                            difference+=Math.Pow((hit?1:0)-t.Original,2)-Math.Pow((hit?1:0)-t.Adaptive,2);
                            count++;
                        }
                        SettleSolo(b,w,hit);
                    }
                    if(difference>0)wins++;
                    if(!b.Mind.Language.Valid(b.Time))throw new Exception("Corrupt paired history");
                }
                Console.WriteLine("    Noisy pairs {0} · lower error {1}/12, n={2} · {3}",informative,wins,count,
                    string.Join(" / ",totals.Select(v=>(v/count).ToString("F6"))));
                Check(count==1152&&(informative?wins==12&&totals[2]<totals[4]&&totals[4]<totals[0]:
                    wins==3&&totals[4]>totals[0]&&totals[0]>count*.25),
                    informative?"Kısmen bilgi veren 12 dizide yön değişince yakın geçmiş daha iyi":
                        "Bağımsız 12 dizide çift belleğinin hatası da ölçülüyor");
            }
        }

        static void PairDeliveryChecks(string dir){
            var b=IsolatedWords();var pool=b.Mind.Language.ReceptivePool.Solo;
            var windows=new ReceptiveWindow[8];
            for(int i=0;i<8;i++){
                windows[i]=DecodeSoloTest(b,800+20*i,"y"+(char)('a'+i));
                var t=windows[i].SoloTrials.Single().Pair;
                if(t.Hearing!=17+i||t.Adaptive!=t.Original)throw new Exception("Unexpected initial history");
            }
            if(CareReading.PairedSightLine(pool)!="")throw new Exception("Premature summary");
            // Leave one acquisition missing and one class unresolved.
            foreach(int i in new[]{7,1,6,0,3,4,2})SettleSolo(b,windows[i],i%2==1,i==6);
            var row=SoloFor(b,'y').BeforeHit.Single().First;
            var p=row.Pairs;
            if(p.Count!=6||p.Hits!=3||p.Latest!=24||pool.Comparison.Windows!=6||
                !CareReading.PairedSightLine(pool).Contains("6 gözlem")||!b.Mind.Language.Valid(b.Time))
                throw new Exception("Missing or repeated contribution");
            double hits=0,mass=0;
            foreach(int i in new[]{0,1,2,3,4,7}){
                double weight=Math.Pow(.5,(7-i)/4.0);
                mass+=weight;hits+=weight*(i%2);
            }
            if(!NearToe(p.RecentHits,hits)||!NearToe(p.Recent,mass))
                throw new Exception("Delivery time changed recency");
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);
            var doc=XDocument.Load(store.FileName);
            doc.Descendants("Solo").Descendants("Pairs").Remove();doc.Save(store.FileName);
            var old=Store.Read(store.FileName);
            if(SoloFor(old,'y').BeforeHit.Single().First.Pairs!=null||
                CareReading.PairedSightLine(copy.Mind.Language.ReceptivePool.Solo)!="")
                throw new Exception("Reconstructed history or saved session score");
            var a=DecodeSoloTest(b,1000,"yk");var c=DecodeSoloTest(copy,1000,"yk");
            var z=DecodeSoloTest(old,1000,"yk");
            var held=a.SoloTrials.Single().Pair;
            // Only accumulated evidence survives. The last visual result
            // cannot serve as the first predecessor in the next session.
            var persistent=held;persistent.Sequence=null;
            if(!held.Sequence.HasValue||!persistent.Equals(c.SoloTrials.Single().Pair)||!NearToe(held.Short,(hits+.5)/(mass+1))||
                z.SoloTrials.Single().Pair.Adaptive!=held.Original)
                throw new Exception("Memory did not survive load");
            CompanyEpisode(b,1020,"y",true);
            SettleSolo(b,a,true);SettleSolo(old,z,true);
            if(!b.Mind.Language.Valid(b.Time)||!old.Mind.Language.Valid(old.Time)||
                SoloFor(old,'y').BeforeHit.Single().First.Pairs.Count!=1||
                SoloFor(b,'y').Find(TrendCue).First.Pairs!=p||p.Count!=7||p.Latest!=25)
                throw new Exception("Lost forecast on first isolated hit");
            Check(true,"Gecikmiş görüntüler duyum sırasını koruyor, eksik veriler ve eski kayıtlar deneyim üretmiyor");
            p.Latest=10000;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Future hearing");
            p.Latest=25;
            double actual=p.LongLoss;p.LongLoss=0;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Discounted error exceeds total loss");
            p.LongLoss=actual;p.RecentHits=double.NaN;
            Check(!b.Mind.Language.Valid(b.Time),"Gelecekteki duyum ve bozuk yakın geçmiş kaydı reddediliyor");
        }

        static void PairErrorChecks(){
            // Freeze several trials before settling them in reverse order.
            // Recompute the weights directly from the scored forecasts.
            var rng=new Random(73109);var d=new SoloDirection();
            var history=new List<PairedSight.Trial>();var outcomes=new List<bool>();
            for(int group=0;group<48;group++){
                var pending=new List<PairedSight.Trial>();
                var loss=new double[4];long latest=history.Count==0?0:history.Max(x=>x.Hearing);
                for(int i=0;i<history.Count;i++){
                    var t=history[i];double weight=Math.Pow(.5,(latest-t.Hearing)/32.0);
                    var f=new[]{t.Original,t.Long,t.Short,t.Other};
                    for(int j=0;j<4;j++)loss[j]+=weight*Math.Pow(f[j]-(outcomes[i]?1:0),2);
                }
                for(int i=0;i<5;i++){
                    var trial=PairedSight.Freeze(1+group*11+2*i,rng.NextDouble(),d,null);
                    double[] forecasts={trial.Original,trial.Long,trial.Short,trial.Other};
                    double sum=0,mass=0;
                    for(int j=0;j<4;j++){
                        double w=Math.Exp(-2*loss[j]);mass+=w;sum+=w*forecasts[j];
                    }
                    if(!NearToe(trial.Adaptive,sum/mass))throw new Exception("Weight mismatch");
                    pending.Add(trial);
                }
                if(d.Pairs==null)d.Pairs=new PairedSight();
                for(int i=4;i>=0;i--){
                    bool hit=rng.Next(2)==1;
                    history.Add(pending[i]);outcomes.Add(hit);
                    d.Pairs.Score(pending[i],hit);
                }
            }
            var summary=new PairedSight.Comparison();
            summary.Add(2,.5,.75,1,pattern:1.5,rateMix:.5,polarity:.25,damped:.75,background:.625,scoped:1);
            summary.Add(1,.125,.25,.125,pattern:.125,rateMix:1,polarity:.375,damped:.5,background:.125,scoped:.25);summary.Add(0,0,0);
            Check(summary.Windows==2&&summary.Classes==3&&summary.Original==.1875&&summary.Adaptive==.3125&&
                summary.Mixed==.3125&&summary.Pattern==.4375&&summary.RateMix==.625&&summary.Polarity==.25&&summary.Damped==.4375&&
                summary.Background==.21875&&summary.Scoped==.375,
                "240 tahminde ağırlıklar doğrudan hesapla eşleşiyor, çok nesneli görüntü tek gözlem sayılıyor");
        }
    }
}
