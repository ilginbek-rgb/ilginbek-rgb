using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void SightTransitionChecks(string dir){
            var b=IsolatedWords();var pool=b.Mind.Language.ReceptivePool.Solo;
            Func<int,string,ReceptiveWindow> hear=(i,words)=>DecodeSoloTest(b,800+20*i,words);
            Func<ReceptiveWindow,bool?> prior=w=>{
                var s=w.SoloTrials.Single().Pair.Sequence;
                return s.HasValue?(bool?)s.Value.Previous:null;
            };
            var first=hear(0,"ya");SettleSolo(b,first,false);
            var late=hear(1,"yb");var blocked=hear(2,"yc");
            if(prior(late)!=false||prior(blocked)!=null)throw new Exception("Unsettled predecessor");
            SettleSolo(b,blocked,true);SettleSolo(b,late,false);
            var unknown=hear(3,"yd");
            if(prior(unknown)!=true)throw new Exception("Old result took the newest slot");
            SettleSolo(b,unknown,false,true);
            var next=hear(4,"ye");
            if(prior(next)!=null)throw new Exception("Unknown treated as miss");
            SettleSolo(b,next,true);
            var lost=hear(5,"yf");var after=hear(6,"yg");
            if(prior(lost)!=true||prior(after)!=null)throw new Exception("Invented missing result");
            SettleSolo(b,after,false);
            var opposite=hear(7,"hy");
            if(prior(opposite)!=null)throw new Exception("Leaked across positions");
            SettleSolo(b,opposite,true);
            var newest=hear(8,"yi");
            if(prior(newest)!=false)throw new Exception("Forgot the other position");
            SettleSolo(b,newest,true);
            b.Attention.Language.NewCameraSeries(980);
            var restarted=hear(9,"yj");
            if(prior(restarted)!=null)throw new Exception("Prediction bridged cameras");
            SettleSolo(b,restarted,false);
            var nextPair=hear(10,"yk");
            if(prior(nextPair)!=false)throw new Exception("No new predecessor");
            SettleSolo(b,nextPair,true);
            var memory=SoloFor(b,'y').BeforeHit.Single().First.Pairs;
            var h=memory.Transitions;
            if(h==null||h.Count!=3||h.AfterMiss!=3||h.MissHit!=2||pool.SequenceComparison.Windows!=3||
                !CareReading.PairedSightLine(pool).Contains("3 gözlem")||!b.Mind.Language.Valid(b.Time))
                throw new Exception("Wrong transition totals");
            Check(true,"Geç dönen görüntü, eksik sonuç, belirsiz sınıf, ters konum ve kamera değişimi ayrı tutuluyor");

            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);
            var doc=XDocument.Load(store.FileName);
            doc.Descendants("Solo").Descendants("Transitions").Elements("Changes").Remove();doc.Save(store.FileName);
            var beforeChanges=Store.Read(store.FileName);
            doc.Descendants("Solo").Descendants("Transitions").Remove();doc.Save(store.FileName);
            var old=Store.Read(store.FileName);
            foreach(var bird in new[]{copy,beforeChanges,old}){
                var saved=SoloFor(bird,'y').BeforeHit.Single().First.Pairs;
                if(saved.Count!=memory.Count||(bird==old?saved.Transitions!=null:saved.Transitions.Count!=3))
                    throw new Exception("Incorrect migration");
                var cold=DecodeSoloTest(bird,1020,"yl");
                if(prior(cold)!=null)throw new Exception("Last visual result persisted");
                SettleSolo(bird,cold,true);
                var warm=DecodeSoloTest(bird,1040,"ym");
                if(prior(warm)!=true)throw new Exception("No predecessor after load");
                var frozen=warm.SoloTrials.Single().Pair.Sequence.Value;
                if(bird!=copy&&(frozen.Recent!=.5||frozen.Mixed!=frozen.Adjusted))
                    throw new Exception("Reconstructed unknown timing");
                CompanyEpisode(bird,1060,"y",true);
                SettleSolo(bird,warm,false);
                if(!bird.Mind.Language.Valid(bird.Time)||saved.Transitions.Count!=(bird==old?1:4)||
                    SoloFor(bird,'y').Find(TrendCue).First.Pairs!=saved)
                    throw new Exception("Transition history lost across first isolated hit");
                var changes=saved.Transitions.Changes;
                if(changes==null||!NearToe(changes.Weight,1+(bird==copy?h.Changes.Weight*Math.Pow(.5,2.0/4):0)))
                    throw new Exception("Incorrect carry after load");
            }
            var fast=h.Changes;
            if(fast==null||!NearToe(fast.Flips,fast.Weight-Math.Pow(.5,9.0/4))||
                !CareReading.PairedSightLine(pool).Contains("Son değişimlerle"))
                throw new Exception("Transitions across missing frames");
            double flips=fast.Flips,cross=fast.Cross;
            fast.Flips=fast.Weight;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Too many changes");
            fast.Flips=flips;fast.Cross=double.PositiveInfinity;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Unbounded slope");
            fast.Cross=cross;double peak=fast.Strongest;fast.Strongest=double.NaN;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Invalid leading product");
            fast.Strongest=peak;
            var impossible=new SightChanges{Weight=1,Flips=1,Loss=.25,Power=.25,Cross=-.1,Strongest=.2};
            if(impossible.Valid(h))throw new Exception("Excess absolute products");
            Check(b.Mind.Language.Valid(b.Time),"Kısa iz kayıttan dönüyor, eski toplamlar uydurma geçiş zamanlarına dönüşmüyor");
            h.AfterHit=memory.Count;
            if(b.Mind.Language.Valid(b.Time))throw new Exception("Predecessor used twice");
            h.AfterHit=0;h.FromMean=double.NaN;
            Check(!b.Mind.Language.Valid(b.Time),"Toplamlar kayıttan dönüyor, son görüntü taşınmıyor, imkânsız geçişler reddediliyor");
            SightGainChecks();
            SightSwitchChecks(false);
            SightSwitchChecks(true);
            IrregularSightChecks();
            SightTripleChecks(System.IO.Path.Combine(dir,"triples"));
        }

        static void SightGainChecks(){
            // Independent calculation from the exact probabilities frozen
            // before each block. Deliver a block's results in reverse order.
            var model=new SightTransitions();var rows=new List<double[]>();
            var random=new Random(205491);
            for(int block=0;block<32;block++){
                long latest=rows.Count==0?0:(long)rows.Max(x=>x[0]);
                double weight=0,squares=0,power=0;
                var sum=new double[2];var second=new double[2];
                foreach(var row in rows){
                    double w=Math.Pow(.5,(latest-row[0])/32);
                    weight+=w;squares+=w*w;power+=w*row[1]*row[1];
                    for(int i=0;i<2;i++){
                        double product=row[1]*row[2+i];
                        sum[i]+=w*product;second[i]+=w*product*product;
                    }
                }
                double gain=0;
                if(rows.Count>0){
                    double n=weight*weight/squares;
                    double limit=1;
                    for(int i=0;i<2;i++){
                        double mean=sum[i]/weight;
                        double spread=Math.Sqrt(Math.Max(0,second[i]/weight-mean*mean)/(n-1));
                        limit=Math.Min(limit,(mean-2*spread)*weight/(.25+power));
                    }
                    gain=Math.Max(0,limit);
                }
                if(!NearToe(model.Gain,gain))throw new Exception("Different gain");
                var pending=new List<SightTransitions.Trial>();
                for(int i=0;i<4;i++){
                    long when=11*block+i+1;
                    var p=SightTransitions.Freeze(i%2==0,.5,model,when);
                    if(!NearToe(p.Adjusted,Life.Unit(.5+gain*(p.Conditional-p.Mean))))
                        throw new Exception("Wrong adjustment");
                    // Sum in hearing time directly. Recover the slope from
                    // the difference of losses, without using stored products.
                    double flips=.5,total=1,dist=0,advantage=0,peak=0;
                    foreach(var row in rows){
                        double k=Math.Pow(.5,(when-row[0])/4);
                        flips+=k*row[4];total+=k;
                        double apart=k*Math.Pow(row[5]-row[6],2);
                        double improvement=k*(row[5]*row[5]-row[6]*row[6]);
                        dist+=apart;advantage+=improvement;
                        peak=Math.Max(peak,apart+improvement);
                    }
                    double fast=p.Previous?1-flips/total:flips/total;
                    double slope=Math.Max(0,Math.Min(1,(dist+advantage-peak)/(2*dist+.5)));
                    if(!NearToe(p.Recent,fast)||!NearToe(p.Mixed,(1-slope)*p.Adjusted+slope*fast))
                        throw new Exception("Wrong recent correction");
                    pending.Add(p);
                }
                for(int i=3;i>=0;i--){
                    int hearing=11*block+i+1;
                    bool hit=(i%2==1)^(random.NextDouble()<.08);
                    var p=pending[i];
                    double y=hit?1:0;
                    rows.Add(new[]{(double)hearing,p.Conditional-p.Mean,y-.5,y-p.Mean,
                        p.Previous==hit?0:1,y-p.Adjusted,y-p.Recent});
                    model.Score(p,hearing,.5,hit);
                }
            }
            Check(model.Count==128&&model.Gain>0,"Ters sırayla iletilen 128 sonuçta bağlantı ağırlığı bağımsız hesapla eşleşiyor");
            var gap=SightTransitions.Freeze(true,.5,model,model.Latest+10000);
            Check(gap.Recent==.5&&gap.Mixed==gap.Adjusted&&model.Changes.Weight>=1,
                "Uzun aradan sonra kısa izin katkısı sönüyor, biriken gözlemler yerinde kalıyor");
            var support=new SightTransitions();
            support.Score(SightTransitions.Freeze(false,.1,support,2),2,.1,true);
            var one=SightTransitions.Freeze(false,.1,support,3);
            if(one.Recent<=one.Adjusted||one.Mixed!=one.Adjusted)throw new Exception("One-sided evidence");
            support.Score(one,3,.1,true);
            var two=SightTransitions.Freeze(false,.1,support,4);
            Check(two.Mixed>two.Adjusted&&two.Mixed<two.Recent,
                "Tek olumlu sonuç düzeltme başlatmıyor, biriken kanıt iki tahminin ağırlığını değiştiriyor");
        }

        static void SightSwitchChecks(bool change){
            // A block presents the same two familiar words in both
            // positions. Only the mapping changes. Detector results
            // and unseen companions are identical in all conditions.
            int cut=change?96:64;
            int measured=16*(192-cut);
            var rates=change?new[]{.05,.5,.95}:new[]{.05,.2,.5,.65,.8,.95};
            foreach(double flip in rates){
                int wins=0,ties=0;
                double basic=0,adjusted=0,conditional=0,pooled=0,mixed=0;
                for(int run=0;run<16;run++){
                    var bird=IsolatedWords();var rng=new Random((change?381407:853471)+run);
                    double a=0,c=0;bool map=rng.Next(2)==0;
                    for(int i=0;i<192;i++){
                        if(i>0&&i%4==0&&rng.NextDouble()<(change&&i<cut?.95:flip))map=!map;
                        string novel=((char)(0x400+i)).ToString();
                        bool hit=i%2==1;
                        string familiar=map^hit?"x":"y";
                        var w=DecodeSoloTest(bird,800+20*i,i/2%2==0?familiar+novel:novel+familiar);
                        var p=w.SoloTrials.Single().Pair;
                        if(i>=cut){
                            double y=hit?1:0;
                            a+=Math.Pow(y-p.Adaptive,2);
                            c+=Math.Pow(y-p.Sequence.Value.Adjusted,2);
                            conditional+=Math.Pow(y-p.Sequence.Value.Conditional,2);
                            pooled+=Math.Pow(y-p.Sequence.Value.Mean,2);
                            mixed+=Math.Pow(y-p.Sequence.Value.Mixed,2);
                        }
                        SettleSolo(bird,w,hit);
                    }
                    basic+=a;adjusted+=c;
                    if(NearToe(a,c))ties++;else if(a>c)wins++;
                    if(!bird.Mind.Language.Valid(bird.Time))throw new Exception("Invalid transition history");
                }
                Console.WriteLine("    Switch {0} · prior {1:F6} adjusted {2:F6} conditional {3:F6} pooled {4:F6} · wins {5}, ties {6}, n={7}",
                    flip,basic/measured,adjusted/measured,conditional/measured,pooled/measured,wins,ties,measured);
                Console.WriteLine("    Recent change mix {0:F6}",mixed/measured);
                if(change&&flip==.05&&!(basic<mixed&&mixed<adjusted))
                    throw new Exception("Missing partial recovery");
                if(change&&flip<.95&&!(basic<adjusted&&adjusted<conditional))
                    throw new Exception("Lost cost of carrying a previously reliable contrast");
                if(!change&&flip==.5&&!(ties>=12&&conditional>adjusted)||flip==.95&&!(wins==16&&conditional<adjusted&&adjusted<basic/2))
                    throw new Exception("Missing persistence or chance comparison");
            }
            Check(true,change?"Değişimler seyrekleştiğinde kısa iz önceki bağlantının ek hatasını kısmen azaltıyor":
                "Altı değişim olasılığında sonucun katkısı aynı 12.288 gözlemde dört ayrı tahminle karşılaştırılıyor");
        }
    }
}
