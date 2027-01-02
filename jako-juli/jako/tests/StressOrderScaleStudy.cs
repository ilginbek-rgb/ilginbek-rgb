using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent random streams reserved for the final comparison.
        // Leave the previous estimate in the score on every unsupported
        // trial. Neither phase boundaries nor labels go into the model.
        enum ScaleCase { Stable, Reverse, Vanish, Noise, Range, WordLost, PatternLost, Odd, OddReverse, Fixed, Aliased }
        static void ScaleSeries(ScaleCase mode){
            const int train=384,test=192,runs=64;
            double prior=0,current=0,baseLoss=0,freshPrior=0,freshNow=0,early=0,late=0;
            int wins=0,first=0,used=0,higher=0,lower=0,zero=0;
            for(int run=0;run<runs;run++){
                var m=new StressCourse();var seen=new HashSet<int>();
                var clock=new Random(2765458+run);var strength=new Random(6619377+run);
                var order=new Random(5473858+run);var outcome=new Random(9853691+run);
                int t=0;bool word=false;
                double diff=0;
                for(int i=0;i<train+test;i++){
                    bool after=i>=train;
                    int gap=clock.Next(8,33);
                    if(mode==ScaleCase.Odd||mode==ScaleCase.OddReverse)
                        gap=after?9+2*clock.Next(12):8+2*clock.Next(13);
                    bool novel=seen.Add(gap);
                    bool same=mode==ScaleCase.Fixed?gap%2==0:order.Next(2)==0;
                    if(!same)word=!word;
                    bool positive=same;
                    if(mode==ScaleCase.Range)positive=same==(gap<20);
                    if(mode==ScaleCase.Reverse||mode==ScaleCase.OddReverse)positive=same!=after;
                    double level=.26+.26*strength.NextDouble();
                    double peak=after?.8225:.821+.001*strength.Next(4);
                    if(mode==ScaleCase.Aliased)peak=same==(gap%2==0)?.824:.821;
                    bool noise=mode==ScaleCase.Noise||after&&(mode==ScaleCase.Vanish||mode==ScaleCase.WordLost&&word||mode==ScaleCase.PatternLost&&!word);
                    double probability=noise?.5:positive?.8:.2;
                    SignalSequence(m,t+=gap,level,peak,word,outcome.NextDouble()<probability,.85);
                    if(!after)continue;
                    var row=m.Trend.Value;
                    var f=row.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                    if(!f.Blend.GetValueOrDefault().Comparable)throw new Exception("Missing reference");
                    var older=(f.Order??f.Borrowed).GetValueOrDefault();
                    double levelOnly=f.Blend.Value.Adaptive;
                    double previous=older.Comparable?older.Combined:levelOnly;
                    if(f.Revision.GetValueOrDefault().Comparable)previous=f.Revision.Value.Estimate;
                    double now=previous;
                    if(f.Calibrated.HasValue){
                        if(f.Order.HasValue||!f.Revision.GetValueOrDefault().Comparable)
                            throw new Exception("Unsupported order correction");
                        var c=f.Calibrated.Value;
                        now=c.Estimate;used++;
                        if(c.Multiplier>1)higher++;
                        if(c.Multiplier<1)lower++;
                        if(c.Multiplier==0)zero++;
                        if((now-levelOnly)*(previous-levelOnly)<0||Math.Abs(now-levelOnly)>1.25*Math.Abs(previous-levelOnly)+1e-14)
                            throw new Exception("Order changed sign or exceeded limit");
                    }
                    double y=row.LastChange;
                    baseLoss+=Math.Pow((levelOnly-y)/TrendUnit,2);
                    double a=Math.Pow((previous-y)/TrendUnit,2),b=Math.Pow((now-y)/TrendUnit,2);
                    if(novel){first++;freshPrior+=a;freshNow+=b;}
                    prior+=a;current+=b;diff+=a-b;
                    if(i<train+16)early+=a-b;
                    if(i>=train+test-16)late+=a-b;
                }
                if(diff>1e-10)wins++;
            }
            const int n=test*runs;
            Console.WriteLine("    Scale {0} n {1} used {2} larger/smaller/zero {3}/{4}/{5} base {6:F6} old {7:F6} new {8:F6} wins {9} early/late gain {10:F6}/{11:F6}",
                mode,n,used,higher,lower,zero,baseLoss/n,prior/n,current/n,wins,early/(16*runs),late/(16*runs));
            if(first>0)Console.WriteLine("    Scale first {0} n {1} prior {2:F6} new {3:F6}",mode,first,freshPrior/first,freshNow/first);
            if(mode==ScaleCase.Fixed||mode==ScaleCase.Aliased)
                Check(used==0&&current==baseLoss&&prior==baseLoss,
                    mode+" · Süre ya da şiddet tek başına sırayı belirlediğinde katsayı devreye girmiyor");
            else if(mode==ScaleCase.Stable||mode==ScaleCase.Reverse||mode==ScaleCase.Vanish)
                Check(used>n/2&&current<prior&&higher>0&&lower>0,
                    mode+" · Eski hatalar sıranın katkısını artırıp azaltabiliyor. Sonraki ortalama hata bu dizide düşüyor");
        }
        static void OrderScaleStudy(){
            foreach(ScaleCase mode in Enum.GetValues(typeof(ScaleCase)))ScaleSeries(mode);
        }
    }
}
