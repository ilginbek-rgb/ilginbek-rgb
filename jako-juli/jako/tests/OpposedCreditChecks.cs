using System;

namespace Tunek
{
    public static partial class Checks
    {
        // With identical capacity and a cue every fifth episode, the
        // earlier intervals end at ages .4, .9, 1.4, ... on every visit.
        // Derive the two support thresholds from geometric series.
        static void OpposedReadiness(){
            const double r=.97;
            int ready=0;
            for(int n=1;n<200;n++){
                double mass=(1-Math.Pow(r,.1))/(1-r)*Math.Pow(r,.4)*
                    (1-Math.Pow(r,.5*n))/(1-Math.Pow(r,.5));
                double squares=(1-Math.Pow(r,.2))/(1-r*r)*Math.Pow(r,.8)*
                    (1-Math.Pow(r,n))/(1-r);
                if(mass>=1&&mass*mass>=6*squares){ready=n;break;}
            }
            var h=new ReliefHistory();
            var x=new[]{.8,.2,.3,.3,.3,.3};
            var change=OpposedLoad.Measure(x,new[]{.2,.8,.3,.3,.3,.3});
            for(int i=0;i<700;i++){
                h.Open(i%5,3*i,3*i+1,x);
                var p=h.Balance.Pending;
                if(p.HasValue!=(i/5>=ready)||p.HasValue&&
                    (p.Value.Comparable!=(i/5>=2*ready)||!NearToe(p.Value.Adaptive,.6)))
                    throw new Exception("Cue history or forecast score support mismatch");
                h.Observe(3*i+2,0,.1,change);
            }
            Check(ready==65,"Beş ipucunda eşit kapasite ve 0,1 ağırlıkla ilk tahmin 326. gözlemde, ilk karşılaştırma 651. gözlemde");
        }

        // Splitting identical evidence must preserve the unblended
        // fits at episode boundaries. Error calibration sees additional
        // interim forecasts, so its inputs are deliberately different.
        static void OpposedPartition(){
            double worst=0;
            int compared=0;
            foreach(int count in new[]{2,10,37}){
                var whole=new OpposedLoad();var parts=new OpposedLoad();
                var rng=new Random(70352);
                for(int n=0;n<240;n++){
                    int cue=n%3;
                    double high=.51+.45*rng.NextDouble();
                    double a=Math.Sqrt(high),b=Math.Sqrt(1-high);
                    var x=new[]{a,a,a,b,b,b};
                    double amount=3*high*(.1+.2*cue+.25*rng.NextDouble());
                    var change=new OpposedLoad.Shift{Down=amount,Up=amount};
                    double credit=.25+.75*rng.NextDouble();
                    whole.Open(cue,x);parts.Open(cue,x);
                    if(whole.Pending.HasValue!=parts.Pending.HasValue)
                        throw new Exception("Partition changed opposing fit readiness");
                    if(whole.Pending.HasValue){
                        var u=whole.Pending.Value;var v=parts.Pending.Value;
                        foreach(double d in new[]{u.Mean-v.Mean,u.Body-v.Body,u.CueMean-v.CueMean,u.Cue-v.Cue})
                            worst=Math.Max(worst,Math.Abs(d));
                        compared++;
                    }
                    whole.Observe(cue,n+1,0,credit,change);
                    for(int i=0;i<count;i++){
                        if(i>0)parts.Open(cue,x);
                        parts.Observe(cue,n+(i+1.0)/count,0,credit/count,change);
                    }
                }
            }
            Console.WriteLine("    Opposed partitions {0} worst {1:E6}",compared,worst);
            Check(compared>500&&worst<1e-11,
                "Aynı karşıt değişim kanıtı 2, 10 ve 37 parçaya bölündüğünde dört temel tahmin ve yeterlilik zamanı değişmiyor");
        }
    }
}
