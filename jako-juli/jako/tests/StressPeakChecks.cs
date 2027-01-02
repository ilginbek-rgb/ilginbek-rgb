using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        struct PeakEvent {
            internal double[] Row;
            internal double Weight,Outcome;
            internal StressCourse.Forecast? Pair;
        }
        // Explicit intercepts for two strength bands. Rebuild the
        // normal equations from every prior completed row, including
        // rows for which no forecast was available at the time.
        static void PeakReference(){
            var m=new StressCourse();var rng=new Random(520974);
            var events=new[]{new List<PeakEvent>(),new List<PeakEvent>()};
            int compared=0,blended=0,skipped=0;
            double error=0;
            for(int i=0;i<600;i++){
                int t=8*i,channel=i%2;
                var history=events[channel];
                bool top=rng.Next(2)==0,word=rng.Next(2)==0;
                double x=.31+.23*rng.NextDouble();
                double peak=(top ? .95 : .75)+.049*rng.NextDouble();
                double rise=.003*(peak-.65)*(1-x);
                double second=x+rise+TrendUnit*(rng.NextDouble()-.5);
                double y=TrendUnit*(rng.NextDouble()-.5+(top ? .4 : -.3)+(word ? .6 : -.6)*(channel==0?1:-1));
                double w=.25+.75*rng.NextDouble();
                var row=new[]{1.0,top?1:0,x,1e4*rise,1e4*(second-x-rise),word?1:0};
                m.Open(channel,t+.25,w);m.Sample(t+1,x);
                m.Sample(t+2,second,word?-rise:rise,peak);
                var p=m.PendingPeak;
                m.Sample(t+2,second,word?-rise:rise,peak);
                if(p.HasValue&&history.Count>=64){
                    var matrix=new double[6,7];
                    double mass=0,cross=0,power=0,basic=0,actual=0;
                    for(int j=0;j<history.Count;j++){
                        var old=history[j];var v=old.Row;
                        double q=old.Weight*Math.Pow(.97,history.Count-1-j);
                        for(int r=0;r<6;r++){
                            for(int s=0;s<6;s++)matrix[r,s]+=q*v[r]*v[s];
                            matrix[r,6]+=q*v[r]*old.Outcome;
                        }
                        if(!old.Pair.HasValue)continue;
                        var f=old.Pair.Value;
                        double d=f.WithCue-f.Start,residual=old.Outcome-f.Start;
                        mass+=q;cross+=q*d*residual;power+=q*d*d;
                        basic+=q*residual*residual;
                        actual+=q*Math.Pow(old.Outcome-f.Adaptive,2);
                    }
                    double baseLine=IntervalFit(matrix,row,5);
                    error=Math.Max(error,Math.Abs(p.Value.Body-baseLine));
                    if(p.Value.Source.HasValue){
                        double full=IntervalFit(matrix,row,6);
                        error=Math.Max(error,Math.Abs(p.Value.Source.Value.WithCue-full));
                        compared++;
                    }
                    if(p.Value.Blend.HasValue&&p.Value.Blend.Value.Comparable){
                        var q=p.Value.Blend.Value;
                        double share=Life.Unit((cross+.5e-12*mass)/(power+1e-12*mass));
                        if(Math.Abs(q.Share-share)>1e-8||q.Start!=m.PendingSignal.Value.Adaptive||
                            !NearToe(q.Adaptive,q.Start+share*(p.Value.Local-q.Start))||
                            !NearToe(q.StartError,Math.Sqrt(basic/mass))||!NearToe(q.AdaptiveError,Math.Sqrt(actual/mass)))
                            throw new Exception("Mismatched peak scores");
                        blended++;
                    }
                }
                m.Sample(t+3,.46,.0005,.72);
                if(i%11==0){m.Close(channel,t+3.1);skipped++;continue;}
                if(i%17==0){m.Sample(t+5,.3);m.Close(channel,t+5);skipped++;continue;}
                m.Sample(t+4,.4);m.Sample(t+5,.4+y,.0008,.91);
                if(!p.Equals(m.PendingPeak))throw new Exception("Peak forecast revised before outcome");
                if(i%23==0){m.Cancel();skipped++;continue;}
                m.Close(channel,t+5.25);
                if(!p.Equals(m.Trend.Value.Peak)||m.PendingPeak.HasValue)throw new Exception("Peak clock");
                history.Add(new PeakEvent{Row=row,Weight=w,Outcome=.4+y-.4,Pair=p.GetValueOrDefault().Blend});
            }
            Console.WriteLine("    Peak reference full {0} paired {1} skipped {2} max {3:E6}",compared,blended,skipped,error);
            Check(compared>375&&blended>390&&error<1e-10,
                "İki kanalda ayrı uyarılma düzeylerinin katsayıları ve ortak geçmişin hataları bütün satırlardan hesaplanan sonuçla uyumlu");
        }

        static void PeakBoundaries(){
            var window=new StressWindow();
            window.Step(1,0,.001,.7,.8);window.Step(1,0,.002,1,.6);
            window.Step(2,0,.002,.82,.82);window.Step(3,0,0,.4,.6);
            window.Step(4,0,.001,double.NaN,1);window.Care(4,.1);
            if(window.Peak(1)!=.8||window.Peak(2)!=0||window.Peak(3)!=0||window.Peak(4)!=0||
                window.Peak(1.5)!=0||window.Peak(79)!=0||window.Peak(double.NaN)!=0)
                throw new Exception("Unobserved or tied peak");
            window.Step(61,0,.001,.9,.4);
            if(window.Peak(1)!=0||window.Peak(61)!=.9)throw new Exception("Old peak reused");
            window.Clear();
            if(window.Peak(61)!=0)throw new Exception("Peak survived reset");

            var m=new StressCourse();
            // Adjacent floating-point values on opposite sides of each
            // boundary must never count as a within-band comparison.
            foreach(double edge in new[]{.7,.75,.8,.85,.9,.95}){
                m.Clear();
                double lower=BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(edge)-1);
                for(int i=0;i<120;i++){
                    bool word=i%2==0;
                    SignalSequence(m,8*i,.2+.1*(i%3),word?edge:lower,word,word,.8);
                }
                var match=m.Trend.Value.Peak;
                if(!match.HasValue||match.Value.Source.HasValue)throw new Exception("Rounded across peak edge");
            }
            m.Clear();
            // The pooled fit still has a contrast in the wider example.
            for(int i=0;i<120;i++){
                bool word=i%2==0;
                SignalSequence(m,8*i,.2+.1*(i%3),word ? .8 : .799,word,word,.8);
            }
            var last=m.Trend.Value;
            if(!last.Signal.HasValue||!last.Peak.HasValue||last.Peak.Value.Source.HasValue||
                !CareReading.CourseReport(m,957.25).Contains("yeterli geçmiş yok"))
                throw new Exception("Band edge merged");
            m.Open(SoundCue,1000);m.Sample(1001,.3);m.Sample(1002,.3003142,-.000315,.8);
            if(!m.PendingPeak.HasValue)throw new Exception("No baseline near the edge");
            m.Sample(1002,.3003142,-.000315,.9);
            if(m.PendingPeak.HasValue)throw new Exception("Conflicting duplicate retained");
            m.Cancel();
            foreach(double bad in new[]{double.NaN,double.PositiveInfinity,-1,0,.65,1.01}){
                m.Open(SoundCue,1010);m.Sample(1011,.3);m.Sample(1012,.3003142,-.000315,bad);
                if(m.PendingPeak.HasValue)throw new Exception("Invalid peak accepted");
                m.Cancel();
            }
            m.Clear();
            SignalSequence(m,1024,.3,.8,true,true,.8);
            Check(!m.Trend.Value.Peak.HasValue,"Uyarılma düzeyi tekrarlanan, çelişkili veya eksik ölçümlerden üretilmiyor. Bellek oturumla temizleniyor");
        }

        static void StressPeakChecks(){
            PeakReference();PeakBoundaries();
            foreach(PeakPattern p in Enum.GetValues(typeof(PeakPattern)))PeakSeries(p);
        }
    }
}
