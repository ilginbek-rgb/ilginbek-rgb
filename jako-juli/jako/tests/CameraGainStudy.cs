using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // A single detection has two possible explanations. Give both worlds
        // exactly the same observations. Only their hidden scoring labels differ.
        static void CameraGainStudy(){
            const int trials=256;
            foreach(bool high in new[]{true,false})
            foreach(int duration in new[]{500,1500,3000}){
                double[] confirmed=new double[3],actual=new double[3];
                int seen=0,single=0,missed=0;
                for(int k=0;k<trials;k++){
                    var rng=new Random(7083923+k*1789);
                    var links=Enumerable.Range(0,3).Select(_=>new ReceptiveSynapse{Cue=TrendCue,Hits=1}).ToArray();
                    var pool=new ReceptiveMemory();var unit=new ReceptiveNeuron();
                    // One initial hit followed by 63 fully observed trials. A
                    // matched background window accompanies each active trial.
                    for(int i=1;i<96;i++){
                        bool brief=rng.NextDouble()<(i<64&&!high?.2:.8);
                        int onset=1+rng.Next(6000-duration),frames=0;
                        if(i<64)frames=brief?2:0;
                        else if(brief){
                            for(int t=1400;t<=5600;t+=1400)if(t>=onset&&t<=onset+duration)frames++;
                            if(frames>=2)seen++;else if(frames==1)single++;else missed++;
                        }
                        bool verified=frames>=2;
                        unit.Trials[2]=i;pool.Windows[2]=2*i;pool.Present[TrendCue]=links[0].Hits+i/2;
                        for(int arm=0;arm<3;arm++){
                            var link=links[arm];
                            if(i>=64){
                                double p=link.Forecast(pool,unit);
                                confirmed[arm]+=Math.Pow(p-(verified?1:0),2);
                                actual[arm]+=Math.Pow(p-(brief?1:0),2);
                            }
                            var trend=link.Trend;
                            double rate=trend==null?0:trend.Rate,odds=trend==null?0:trend.LogOdds;
                            link.Update(pool,unit,verified);
                            // Test only. Interpolate the change to both recent
                            // parameters. Lifetime counts stay identical.
                            if(arm>0&&frames==1){
                                double fraction=arm*.5;
                                trend.Rate+=(rate-trend.Rate)*fraction;
                                trend.LogOdds+=(odds-trend.LogOdds)*fraction;
                            }
                        }
                    }
                }
                for(int arm=0;arm<3;arm++){
                    confirmed[arm]/=32*trials;actual[arm]/=32*trials;
                    Console.WriteLine("    Tek kare · {0} ms · eski {1} · kol {2} · çift {3}, tek {4}, kaçan {5} · Brier {6:F5} / {7:F5}",
                        duration,high,arm,seen,single,missed,confirmed[arm],actual[arm]);
                }
                bool same=single==0&&missed==0&&confirmed.All(v=>v==actual[0])&&actual.All(v=>v==actual[0]);
                bool tradeoff=actual[2]<actual[1]&&actual[1]<actual[0]&&confirmed[2]>confirmed[1]&&confirmed[1]>confirmed[0];
                Check(duration==3000?same:single>0&&tradeoff,
                    "Tek karede yakın güncellemeyi azaltma · "+duration+" ms · eski sıklık "+(high?"yüksek":"düşük"));
            }
        }
    }
}
