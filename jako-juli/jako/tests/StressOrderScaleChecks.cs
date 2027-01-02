using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class ScaleEvent {
            internal bool Word;
            internal double Weight,Level,Observed;
            internal StressCourse.TransferForecast? Revision;
            internal StressCourse.OrderEstimate? Frozen;
        }
        // Direct weighted regression reconstructed from the preceding rows.
        // Require independent coverage for fitting and reporting errors.
        static double ScaleReference(List<ScaleEvent> log,ScaleEvent current){
            double own=0,own2=0,n=0,n2=0,xx=0,xy=0,ss=0,x2=0;
            double tested=0,pairs=0,baseCost=0,oldCost=0,newCost=0;
            for(int j=0;j<log.Count;j++){
                var a=log[j];
                if(!a.Revision.GetValueOrDefault().Comparable)continue;
                double x=a.Revision.Value.Estimate-a.Level,y=a.Observed-a.Level;
                double w=Math.Pow(.97,log.Count-1-j)*a.Weight;
                if(a.Word==current.Word){
                    own+=w;own2+=w*w;x2+=w*x*x;
                    if(a.Frozen.HasValue){
                        tested+=w;pairs+=w*w;
                        baseCost+=w*y*y;oldCost+=w*(x-y)*(x-y);
                        newCost+=w*Math.Pow(a.Observed-a.Frozen.Value.Estimate,2);
                    }
                }else w/=4;
                n+=w;n2+=w*w;
                xx+=w*x*x;xy+=w*x*y;ss+=w*(x-y)*(x-y);
            }
            bool supported=current.Revision.GetValueOrDefault().Comparable&&own>=1&&
                own*own>=6*own2&&x2>1e-28*own;
            if(supported!=current.Frozen.HasValue)throw new Exception("Wrong calibration support");
            if(!supported)return 0;
            // Minimise the penalised error on [0,1.25] by bisection
            // on its derivative instead of using the production ratio.
            double low=0,high=1.25,penalty=ss/(4*n*n/n2);
            for(int j=0;j<60;j++){
                double mid=(high+low)*.5;
                if(mid*xx-xy+mid*penalty>0)high=mid;else low=mid;
            }
            var p=current.Frozen.Value;
            double expected=Math.Max(-1,Math.Min(1,current.Level+low*(current.Revision.Value.Estimate-current.Level)));
            double worst=Math.Max(Math.Abs(p.Multiplier-low),Math.Abs(p.Estimate-expected));
            bool scored=tested>=1&&tested*tested>=6*pairs;
            if(p.Scored!=scored)throw new Exception("Wrong paired score support");
            worst=Math.Max(worst,Math.Abs(p.LevelError-(scored?Math.Sqrt(baseCost/tested):0)));
            worst=Math.Max(worst,Math.Abs(p.BeforeError-(scored?Math.Sqrt(oldCost/tested):0)));
            return Math.Max(worst,Math.Abs(p.AfterError-(scored?Math.Sqrt(newCost/tested):0)));
        }
        static void OrderScaleChecks(){
            var m=new StressCourse();var rng=new Random(443619);
            var events=new List<ScaleEvent>();
            double worst=0,previous=0;
            int t=0,estimates=0,errors=0;
            for(int i=0;i<1600;i++){
                if(i==800){m.Clear();events.Clear();previous=0;}
                bool word=rng.Next(2)==0;
                double w=.45+.55*rng.NextDouble();
                SignalSequence(m,t+=rng.Next(8,33),.31+.1*rng.NextDouble(),.82+.001*rng.Next(6),
                    word,rng.NextDouble()<.55,w);
                var outcome=m.Trend.Value;
                var f=outcome.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                if(previous>0&&f.Blend.GetValueOrDefault().Comparable){
                    var e=new ScaleEvent{Word=word,Weight=w*previous,Level=f.Blend.Value.Adaptive,
                        Observed=outcome.LastChange,Revision=f.Revision,Frozen=f.Calibrated};
                    worst=Math.Max(worst,ScaleReference(events,e));
                    events.Add(e);
                    if(e.Frozen.HasValue){
                        estimates++;if(e.Frozen.Value.Scored)errors++;
                        string text=CareReading.CourseReport(m,t+5.25);
                        if(!text.Contains("sıra etkisi")||text.Contains("sıra hariç")!=e.Frozen.Value.Scored)
                            throw new Exception("Unpaired calibration errors in panel");
                    }
                }
                previous=w;
            }
            Console.WriteLine("    Scale reference {0} scored {1} worst {2:E6}",estimates,errors,worst);
            Check(estimates>400&&errors>350&&worst<1e-9,
                "Sıra çarpanı ve aynı örneklerdeki üç hata, her tahminden önceki geçmişten yeniden hesaplanabiliyor");

            var here=new StressCourse.OrderScale();var there=new StressCourse.OrderScale();
            var rev=new StressCourse.TransferForecast{Comparable=true,Estimate=.8};
            for(int i=0;i<16;i++)there.Add(0,rev,null,1,.9);
            if(here.Predict(0,rev,there).HasValue)throw new Exception("Other signal supplied support");
            for(int i=0;i<16;i++)here.Add(0,rev,null,1,.9);
            var p=here.Predict(.7,new StressCourse.TransferForecast{Comparable=true,Estimate=1},there).Value;
            if(p.Estimate!=1||p.Scored||p.Multiplier<=1)throw new Exception("Wrong scale limit");
            for(int i=0;i<100;i++)here.Add(0,rev,null,-1,.9);
            var q=here.Predict(.1,rev,there).Value;
            for(int i=0;i<150;i++)here.Age();
            Check(q.Multiplier==0&&q.Estimate==.1&&!here.Predict(0,rev,there).HasValue,
                "Diğer işitsel yol tek başına yeterli kanıt sağlamıyor. Ters kanıt sıra katkısını sıfırlayabiliyor");
        }
    }
}
