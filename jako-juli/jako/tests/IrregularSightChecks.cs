using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // No common mapping, four-trial blocks or fixed order. Four
        // independent streams share the same pool of object detections.
        // Every layout gets the same draws for word, position and outcome.
        static void IrregularSightChecks(){
            foreach(string layout in new[]{"slow","fast","random","rare","steady"}){
                int wins=0,samples=0;
                var totals=new double[5];var early=new double[5];
                for(int run=0;run<32;run++){
                    var bird=IsolatedWords();var rng=new Random(2961710+run);
                    var previous=new[]{true,false,false,true};
                    var pool=bird.Mind.Language.ReceptivePool.Solo;
                    var last=new long[4];
                    var cross=new double[4];var power=new double[4];
                    double adjusted=0,mixed=0,allMixed=0;int comparisons=0;
                    for(int i=0;i<240;i++){
                        int id=rng.Next(4);
                        double draw=rng.NextDouble();
                        // Each occurrence can change only its own stream.
                        // The two controls ignore its previous value.
                        double rate=layout=="fast"?(i<120?.05:.95):
                            layout=="slow"?(i<120?.95:.05):.95;
                        bool hit=layout=="random"?draw<.5:layout=="rare"?draw<.05:
                            previous[id]^(draw<rate);
                        previous[id]=hit;
                        string word=id<2?"x":"y",novel=((char)(0x400+i)).ToString();
                        var w=DecodeSoloTest(bird,800+20*i,id%2==0?word+novel:novel+word);
                        var t=w.SoloTrials.Single().Pair;
                        if(t.Sequence.HasValue){
                            var p=t.Sequence.Value;
                            double y=hit?1:0;
                            // Same evidence, without the strongest-product
                            // discount. Score this alternative before learning.
                            double k=Math.Pow(.5,(t.Hearing-last[id])/4.0);
                            double d=p.Recent-p.Adjusted;
                            double raw=p.Adjusted+Life.Unit(k*cross[id]/(.25+k*power[id]))*d;
                            allMixed+=Math.Pow(y-p.Mixed,2);comparisons++;
                            if(i>=120){
                                double[] predictions={t.Adaptive,p.Adjusted,p.Recent,p.Mixed,raw};
                                for(int j=0;j<predictions.Length;j++){
                                    double loss=Math.Pow(y-predictions[j],2);
                                    totals[j]+=loss;
                                    if(i<144)early[j]+=loss;
                                }
                                adjusted+=Math.Pow(y-p.Adjusted,2);
                                mixed+=Math.Pow(y-p.Mixed,2);
                                samples++;
                            }
                            cross[id]=k*cross[id]+d*(y-p.Adjusted);
                            power[id]=k*power[id]+d*d;
                            last[id]=t.Hearing;
                        }
                        SettleSolo(bird,w,hit);
                    }
                    if(mixed<adjusted)wins++;
                    if(comparisons!=236||pool.SequenceComparison.Windows!=comparisons||
                        !NearToe(pool.SequenceComparison.Mixed,allMixed/comparisons)||
                        !bird.Mind.Language.Valid(bird.Time))throw new Exception("Unmatched hearing window");
                }
                Console.WriteLine("    Irregular {0} · n={1} · prior / long / recent / mix / raw {2} · lower in {3}/32 · first 24 {4}",
                    layout,samples,string.Join(" / ",totals.Select(v=>(v/samples).ToString("F6"))),wins,
                    string.Join(" / ",early.Select(v=>(v/(24*32)).ToString("F6"))));
                if(samples!=3840||((layout=="fast"||layout=="slow")&&totals[3]>=totals[1]))
                    throw new Exception("No gain after change in rate");
                if((layout=="random"||layout=="rare")&&totals[3]>=totals[4])
                    throw new Exception("No protection against chance gains");
            }
            Check(true,"Sözcük ve sıra rastgele seçildiğinde iki yönlü değişim ve üç kontrol toplam 19.200 ayrı sonuçla karşılaştırılıyor");
        }
    }
}
