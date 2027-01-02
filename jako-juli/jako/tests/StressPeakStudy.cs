using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum PeakPattern { Linked, Strength, Source, AlwaysStrength, AlwaysSource, Joint, Independent, Narrow }

        // Two independent alert pathways. The higher one determines the
        // physical rise. The observer never receives the follow-up rule.
        static void PeakSeries(PeakPattern pattern){
            const int train=240,test=120,runs=32;
            int n=0,supported=0,comparable=0,wins=0,ties=0;
            double pooled=0,band=0,adjusted=0,combined=0,early=0,late=0;
            for(int run=0;run<runs;run++){
                var rng=new Random(536209+run);
                var m=new StressCourse();
                double saving=0;
                for(int i=0;i<train+test;i++){
                    int k=i%3;
                    bool after=i>=train,mid=k==1,coin=rng.Next(2)==0;
                    bool linked=pattern==PeakPattern.Linked||pattern==PeakPattern.Narrow||
                        !after&&(pattern==PeakPattern.Strength||pattern==PeakPattern.Source);
                    bool word=linked?mid:coin;
                    double strength=mid ? .8 : .2,source=word ? .8 : .2;
                    double chance=pattern==PeakPattern.Independent ? .5 :
                        pattern==PeakPattern.Joint ? .5*(strength+source) :
                        pattern==PeakPattern.Source||pattern==PeakPattern.AlwaysSource ? source : strength;
                    double x=.31+.23*((i/3)%2)+(after ? .03 : 0);
                    double peak=pattern==PeakPattern.Narrow ? .81+.012*k : .72+.10*k;
                    if(after)peak+=.007;
                    var prior=SignalSequence(m,8*i,x,peak,word,rng.NextDouble()<chance,.8);
                    if(!after)continue;
                    var row=m.Trend.Value;
                    if(!prior.HasValue||!prior.Value.Comparable||!row.Peak.HasValue)
                        throw new Exception("Missing forecast in supported band");
                    var q=row.Peak.Value;
                    if(q.Source.HasValue){
                        supported++;if(q.Source.Value.Comparable)comparable++;
                    }
                    double y=row.LastChange;
                    double old=Math.Pow((y-prior.Value.Adaptive)/TrendUnit,2);
                    double body=Math.Pow((y-q.Body)/TrendUnit,2);
                    if(!q.Blend.HasValue||!q.Blend.Value.Comparable)throw new Exception("Missing matched errors");
                    double local=Math.Pow((y-q.Local)/TrendUnit,2);
                    double mix=Math.Pow((y-q.Blend.Value.Adaptive)/TrendUnit,2);
                    pooled+=old;band+=body;adjusted+=local;combined+=mix;saving+=old-mix;
                    if(i<train+12)early+=mix-old;
                    if(i>=train+test/2)late+=mix-old;
                    n++;
                }
                if(Math.Abs(saving)<1e-10)ties++;
                else if(saving>0)wins++;
            }
            Console.WriteLine("    Peak {0} n {1} contrast {2}/{3} pooled {4:F6} level {5:F6} adjusted {6:F6} wins {7} first {8:F6} late {9:F6} blend {10:F6}",
                pattern,n,supported,comparable,pooled/n,band/n,adjusted/n,wins,early/(12*runs),late/(60*runs),combined/n);
            Console.WriteLine("    Peak counts {0} ties {1} losses {2}",pattern,ties,runs-wins-ties);
            if(pattern==PeakPattern.Linked&&(supported!=0||band!=adjusted))
                throw new Exception("Confounded alert used as an independent source");
            if(pattern==PeakPattern.Narrow&&!(supported==n&&NearToe(combined,pooled)&&ties==runs))
                throw new Exception("A single band must reproduce the pooled comparison");
            if((pattern==PeakPattern.Strength||pattern==PeakPattern.AlwaysStrength)&&
                !(wins>=30&&combined<.8*pooled&&early<0&&late<0))
                throw new Exception("Missed the middle peak");
            if(pattern==PeakPattern.Source&&!(combined<adjusted&&pooled<combined&&early>0&&wins==1&&ties==1))
                throw new Exception("Failed to account for the cost of splitting the evidence");
            if(pattern==PeakPattern.Joint&&!(combined<pooled&&wins>24))
                throw new Exception("No transfer when both signals matter");
            if(pattern==PeakPattern.Independent&&!(Math.Abs(combined-pooled)<.02*pooled))
                throw new Exception("Large difference in the independent control");
            Check(n==runs*test,pattern+" · Yeni başlangıç düzeylerinde uyaran gücüyle kaynak bilgisinin ayrı katkıları ölçülüyor");
        }
    }
}
