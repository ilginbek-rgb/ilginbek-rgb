using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Only normalised pressures and the two closures enter the sensory
        // trace. No choice of motion, route, or particular landing is involved.
        sealed class LandingSignals
        {
            readonly int lead,offset;
            readonly BirdMotion pose=new BirdMotion();
            readonly LandingTrace trace=new LandingTrace();
            readonly double[] signals=new double[24];
            readonly LandingTouch[] maps={new LandingTouch(),new LandingTouch()};
            double start;
            internal readonly double[] Early=new double[12],Revised=new double[12];
            internal LandingTouch Map {get{return maps[lead];}}
            internal bool Active {get{return trace.Revised(offset).HasValue;}}
            internal LandingSignals(int side){lead=side;offset=(1-lead)*12;}
            internal void Begin(double[] cue,int repeats){
                start+=2;
                foreach(var f in pose.Feet){f.Grip=f.Load=0;f.Lift=.1;}
                Array.Clear(signals,0,24);
                trace.Observe(maps,pose,signals,start);
                var a=pose.Feet[lead];var b=pose.Feet[1-lead];
                a.Load=.8;a.Grip=.35;a.Lift=0;
                for(int p=0;p<12;p++)signals[lead*12+p]=.5*a.Load;
                trace.Observe(maps,pose,signals,start+.04);
                for(int p=0;p<12;p++)Early[p]=trace.Expected(offset+p)??.5;
                b.Load=.2;b.Grip=.4;b.Lift=0;
                for(int d=0;d<4;d++)signals[offset+3*d]=b.Load*(.5+cue[d]);
                for(int r=0;r<repeats;r++)trace.Observe(maps,pose,signals,start+.08);
                for(int p=0;p<12;p++){
                    Revised[p]=trace.Revised(offset+p)??Early[p];
                    if((trace.Expected(offset+p)??.5)!=Early[p]||
                        (Active&&trace.Revised(lead*12+p)!=trace.Expected(lead*12+p)))
                        throw new Exception("İlk ayak veya ilk tahmin değişti");
                }
            }
            internal void Settle(double[] pressures){
                foreach(var f in pose.Feet){f.Load=.5;f.Grip=1;}
                for(int p=0;p<12;p++){
                    signals[lead*12+p]=.25;
                    signals[offset+p]=.5*pressures[p];
                }
                trace.Observe(maps,pose,signals,start+.16);
                trace.Observe(maps,pose,signals,start+.16);
            }
        }

        static void PadConfidenceChecks(string dir){
            var saved=Fresh();var seed=saved.Seed;var intent=saved.Mind.Intention;var action=saved.Action;
            for(int side=0;side<2;side++){
                var single=new LandingSignals(side);var duplicates=new LandingSignals(side);
                var noise=new LandingSignals(side);var rng=new Random(51173+side*337);
                int pad=side==0?8:1;double first=0,after=0,other=0;int falseUpdates=0;
                for(int n=0;n<200;n++){
                    var cue=Enumerable.Range(0,4).Select(k=>.19*(2*rng.NextDouble()-1)).ToArray();
                    single.Begin(cue,1);duplicates.Begin(cue,7);noise.Begin(cue,1);
                    if(!single.Early.SequenceEqual(duplicates.Early)||!single.Revised.SequenceEqual(duplicates.Revised))
                        throw new Exception("Yinelenen kare tahmini değiştirdi");
                    var pressures=Enumerable.Range(0,12).Select(k=>.5+.25*(2*rng.NextDouble()-1)).ToArray();
                    if(n>=100&&noise.Active)falseUpdates++;
                    noise.Settle(pressures);
                    pressures[pad]=.5+.95*cue[2]-.25*cue[0];
                    if(n>=100){
                        first+=Math.Pow(single.Early[pad]-pressures[pad],2);
                        after+=Math.Pow(single.Revised[pad]-pressures[pad],2);
                        for(int p=0;p<12;p++)if(p!=pad)other+=Math.Abs(single.Revised[p]-single.Early[p]);
                    }
                    single.Settle(pressures);duplicates.Settle(pressures);
                    if(n>=100&&noise.Map.Fields.Single().Update.Confidence.Count!=n)
                        throw new Exception("Konma sayısı uyuşmuyor");
                }
                var learned=single.Map.Fields.Single().Update;
                Check(first>.1&&after<first*.4&&other<.1&&falseUpdates==0,
                    "Tek bir güvenilir basınç noktası öğreniliyor, bağımsız sinyaller diğer noktaları sürüklemiyor · "+side);
                var replay=duplicates.Map.Fields.Single().Update;
                Check(learned.Pairs==199&&learned.Confidence.Count==199&&single.Map.Valid()&&duplicates.Map.Valid()&&
                    replay.Confidence.Count==199&&replay.Confidence.GainMoment.SequenceEqual(learned.Confidence.GainMoment)&&
                    replay.Links.SequenceEqual(learned.Links),
                    "Yedi kez gelen aynı temas ve çift konma bildirimi tek ölçümle aynı ağırlıkları koruyor · "+side);
                saved.Mind.Travel.Touchdowns[side]=single.Map;
            }
            var store=new Store(dir);store.Save(saved);
            var copy=Store.Read(store.FileName);
            var update=copy.Mind.Travel.Touchdowns[0].Fields.Single().Update;
            var known=saved.Mind.Travel.Touchdowns[0].Fields.Single().Update;
            Check(copy.Mind.Travel.Valid()&&update.Confidence.Count==known.Pairs&&
                update.Confidence.FirstLoss.SequenceEqual(known.Confidence.FirstLoss)&&
                update.Confidence.UpdatedLoss.SequenceEqual(known.Confidence.UpdatedLoss)&&
                update.Confidence.GainMoment.SequenceEqual(known.Confidence.GainMoment)&&
                saved.Seed==seed&&saved.Mind.Intention==intent&&saved.Action==action,
                "Ayak basınç belleği kayıttan dönüyor, niyet ve hareket korunuyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("LandingField").Elements("Update").Elements("Confidence").Remove();
            xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Travel.Touchdowns[0].Fields.Single().Update;
            var x=new[]{.1,.07,-.12,.15};var firstPattern=Enumerable.Repeat(.5,24).ToArray();
            var prediction=new double[12];var weights=new double[12];
            old.Predict(x,firstPattern,12,prediction,weights);
            Check(old.Confidence==null&&old.Links.SequenceEqual(known.Links)&&old.Pairs==known.Pairs&&
                weights.All(w=>w==weights[0]),"Eski kayıt tek güven puanıyla okunuyor, yerel geçmiş uydurulmuyor");
            old.Learn(x,firstPattern,12,prediction,firstPattern);
            Check(old.Confidence.Count==1&&old.Pairs==200&&old.Valid(201),
                "Eski toplamlar korunurken yerel hata ölçümü yeni karşılaşmayla başlıyor");
            var c=update.Confidence;long count=c.Count;c.Count=count+1;
            Check(!update.Valid(count+1),"Konma sayısından fazla bölgesel ölçüm reddediliyor");
            c.Count=count;double loss=c.FirstLoss[0];c.FirstLoss[0]=double.NaN;
            Check(!update.Valid(count+1),"Bozuk yerel basınç hatası reddediliyor");
            c.FirstLoss[0]=loss;c.GainMoment=new double[11];
            Check(!update.Valid(count+1),"Eksik ayak basınç dizisi reddediliyor");
        }
    }
}
