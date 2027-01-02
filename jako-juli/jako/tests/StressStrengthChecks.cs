using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class StrengthExample {
            internal double Fraction,Outcome,Weight;
            internal double[] Row;
            internal StressCourse.DetailForecast Prior;
        }

        // Each old episode contributes two rows with different intercepts
        // to the reference fit, but only one error to the weight history.
        // Querying at the interpolated intercept is equivalent to averaging
        // the two unclipped predictions when both sites have support.
        static void StrengthReference(){
            var m=new StressCourse();var rng=new Random(381557);
            var events=new[]{new List<StrengthExample>(),new List<StrengthExample>()};
            double error=0;int comparisons=0,omitted=0;
            for(int i=0;i<620;i++){
                int t=8*i,c=i%2;
                var history=events[c];
                double u=.13+.74*rng.NextDouble();
                double peak=.815+.005*u,x=.23+.37*rng.NextDouble();
                bool word=rng.Next(2)==0;
                double rise=.003*(peak-.65)*(1-x);
                double second=x+rise+TrendUnit*(rng.NextDouble()-.5);
                double y=TrendUnit*(rng.NextDouble()-.5+u*(1-u)+(word ? .5 : -.5)*(c==0?1:-1));
                var item=new StrengthExample{Fraction=u,Outcome=.4+y-.4,Weight=.35+.65*rng.NextDouble(),
                    Row=new[]{1.0,u,x,1e4*rise,1e4*(second-x-rise),u,u*u,word?1:0}};
                m.Open(c,t+.1,item.Weight);m.Sample(t+1,x);
                m.Sample(t+2,second,word?-rise:rise,peak);
                var frozen=m.PendingPeak;
                item.Prior=frozen.GetValueOrDefault().Detail.GetValueOrDefault();
                m.Sample(t+2,second,word?-rise:rise,peak);
                if(history.Count>=80){
                    var matrix=new double[8,9];
                    double total=0,cross=0,power=0,basic=0,actual=0;
                    for(int j=0;j<history.Count;j++){
                        var old=history[j];var v=old.Row;
                        int age=history.Count-1-j;
                        double retained=old.Weight*Math.Pow(.97,age/10.0);
                        for(int k=0;k<2;k++){
                            double part=retained*(k==0?1-old.Fraction:old.Fraction);
                            for(int r=0;r<8;r++){
                                double x1=part*(r==1?k:v[r]);
                                for(int s=0;s<8;s++)matrix[r,s]+=x1*(s==1?k:v[s]);
                                matrix[r,8]+=x1*old.Outcome;
                            }
                        }
                        if(!old.Prior.Blend.HasValue)continue;
                        double q=old.Weight*Math.Pow(.97,age);
                        var p=old.Prior.Blend.Value;
                        double d=p.WithCue-p.Start,residual=old.Outcome-p.Start;
                        total+=q;cross+=q*d*residual;power+=q*d*d;
                        basic+=q*residual*residual;actual+=q*Math.Pow(old.Outcome-p.Adaptive,2);
                    }
                    var f=item.Prior;
                    var mix=f.Blend.Value;
                    double a=IntervalFit(matrix,item.Row,7),b=IntervalFit(matrix,item.Row,8);
                    // The matrix tests the proposed coefficient before
                    // the separate overlap check decides whether to use it.
                    error=Math.Max(error,Math.Max(Math.Abs(a-f.Body),Math.Abs(b-f.Candidate.Value.WithCue)));
                    double share=Life.Unit((cross+.5e-12*total)/(power+1e-12*total));
                    if(!mix.Comparable||Math.Abs(mix.Share-share)>1e-8||mix.Start!=frozen.Value.Blend.Value.Adaptive||
                        !NearToe(mix.Adaptive,mix.Start+share*(f.Local-mix.Start))||
                        !NearToe(mix.StartError,Math.Sqrt(basic/total))||!NearToe(mix.AdaptiveError,Math.Sqrt(actual/total)))
                        throw new Exception("Different exposure or validation clock");
                    comparisons++;
                }
                m.Sample(t+3,.3);
                if(i%11==0){m.Close(c,t+3.1);omitted++;continue;}
                if(i%13==0){m.Sample(t+5,.4);m.Close(c,t+5);omitted++;continue;}
                m.Sample(t+4,.4);m.Sample(t+5,.4+y);
                if(!frozen.Equals(m.PendingPeak))throw new Exception("Future outcome in forecast");
                if(i%17==0){m.Cancel();omitted++;continue;}
                m.Close(c,t+5.25);
                if(!frozen.Equals(m.Trend.Value.Peak)||m.PendingPeak.HasValue)throw new Exception("Confirmation shifted");
                history.Add(item);
            }
            Console.WriteLine("    Strength history {0} omitted {1} error {2:E7}",comparisons,omitted,error);
            Check(comparisons>400&&omitted>100&&error<1e-10,
                "İki kanalda örtüşen uyarılma düzeylerinden öğrenilen katkılar bağımsız geçmiş hesabıyla uyuşuyor");
        }

        static void StrengthLimits(){
            var m=new StressCourse();
            int refused=0;
            foreach(double bad in new[]{-1.0,0,1.0,1.01,double.NaN,double.PositiveInfinity})
                try{new StressCourse(bad);}catch(ArgumentOutOfRangeException){refused++;}
            for(int i=0;i<180;i++){
                bool word=i%2==0;
                SignalSequence(m,8*i,.2+.1*(i%3),word ? .812 : .811,word,word,.8);
            }
            var p=m.Trend.Value.Peak.Value;
            string line=CareReading.CourseReport(m,1437.25);
            if(!p.Source.HasValue||!p.Detail.HasValue||p.Detail.Value.Source.HasValue||
                !line.Contains("yeterli geçmiş yok")||line!=CareReading.CourseReport(m,1437.25))
                throw new Exception("Two levels uniquely identify source");
            m.Open(SoundCue,1500);m.Sample(1501,.3);m.Sample(1502,SignalStep(.3,.811),.003*.161*.7,.811);
            if(!m.PendingPeak.Value.Detail.HasValue)throw new Exception("Missing supported strength");
            m.Sample(1502,SignalStep(.3,.811),.003*.161*.7,.812);
            if(m.PendingPeak.HasValue)throw new Exception("Conflicting strength survived");
            m.Clear();
            SignalSequence(m,1520,.3,.812,true,true,.8);
            if(m.Trend.Value.Peak.HasValue)throw new Exception("Cleared memory reused");
            for(int i=0;i<200;i++){
                double peak=i%2==0?1:BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(.65)+1);
                SignalSequence(m,1540+8*i,.2+.1*(i%3),peak,i%4<2,false,.8);
                if(i>=160&&!m.Trend.Value.Peak.Value.Detail.HasValue)
                    throw new Exception("Boundary site lost");
            }
            Check(refused==6,"Alt ve üst sınır, tek başına kaynağı belirleyen düzeyler ve çelişkili tekrarlar ayrı izleniyor");
        }

        static void StressStrengthChecks(){
            StrengthReference();StrengthLimits();StrengthStudy();StressNeighbourChecks();
        }
    }
}
