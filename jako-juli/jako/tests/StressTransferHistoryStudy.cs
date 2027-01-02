using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Fresh clocks and outcomes, disjoint from the initial comparison.
        // Never omit an unsupported trial. It retains the old prediction.
        static void RevisionSeries(OrderTiming mode){
            const int runs=40,train=384,test=192;
            double prior=0,updated=0,early=0,late=0,baseLoss=0;
            int wins=0,used=0,fall=0,rise=0;
            int fresh=0;double freshOld=0,freshNew=0;
            for(int run=0;run<runs;run++){
                var m=new StressCourse();var known=new HashSet<int>();
                var sequence=new Random(938357+run);
                var clock=new Random(287393+run);
                var outcomes=new Random(473578+run);
                double gain=0;
                bool word=false;int t=0;
                for(int i=0;i<train+test;i++){
                    bool after=i>=train;
                    int gap=clock.Next(8,33);
                    if(mode==OrderTiming.Interleave||mode==OrderTiming.InterleaveFlip)
                        gap=after?9+2*clock.Next(12):8+2*clock.Next(13);
                    bool same=sequence.Next(2)==0;
                    if(mode==OrderTiming.Determined)same=gap%2==0;
                    bool novel=known.Add(gap);
                    if(!same)word=!word;
                    double level=.26+.26*sequence.NextDouble();
                    double peak=after?.8225:.821+.001*sequence.Next(4);
                    if(mode==OrderTiming.Interaction)peak=same==(gap%2==0)?.824:.821;
                    bool positive=same;
                    if(mode==OrderTiming.Range)positive=same==(gap<20);
                    if(mode==OrderTiming.Switch)positive=!same;
                    if(mode==OrderTiming.Reversal||mode==OrderTiming.InterleaveFlip)positive=same!=after;
                    double chance=mode==OrderTiming.Random||mode==OrderTiming.Lost&&after?.5:positive?.8:.2;
                    SignalSequence(m,t+=gap,level,peak,word,outcomes.NextDouble()<chance,.85);
                    var row=m.Trend.Value;
                    var f=row.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                    if(f.Revision.HasValue&&(f.Order.HasValue||!f.Borrowed.GetValueOrDefault().Comparable))
                        throw new Exception("Unsupported revision");
                    if(!after)continue;
                    if(!f.Blend.GetValueOrDefault().Comparable)throw new Exception("Missing reference");
                    double start=f.Blend.Value.Adaptive,old=start;
                    var best=f.Order??f.Borrowed;
                    if(best.GetValueOrDefault().Comparable)old=best.Value.Combined;
                    double value=old;
                    if(f.Revision.GetValueOrDefault().Comparable){
                        var r=f.Revision.Value;
                        value=r.Estimate;used++;
                        if(r.Gain<0)fall++;
                        if(r.Gain>0)rise++;
                    }
                    double y=row.LastChange;
                    double a=Math.Pow((old-y)/TrendUnit,2),b=Math.Pow((value-y)/TrendUnit,2);
                    baseLoss+=Math.Pow((start-y)/TrendUnit,2);
                    prior+=a;updated+=b;gain+=a-b;
                    if(novel){fresh++;freshOld+=a;freshNew+=b;}
                    if(i<train+16)early+=a-b;
                    if(i>=train+test-16)late+=a-b;
                }
                if(gain>1e-10)wins++;
            }
            const int n=runs*test;
            Console.WriteLine("    Revision {0} n {1} paired {2} positive/negative {3}/{4} base {5:F6} old {6:F6} now {7:F6} wins {8} early/late gain {9:F6}/{10:F6}",
                mode,n,used,rise,fall,baseLoss/n,prior/n,updated/n,wins,early/(16*runs),late/(16*runs));
            if(fresh>0)Console.WriteLine("    New gap {0} n {1} prior {2:F6} updated {3:F6}",
                mode,fresh,freshOld/fresh,freshNew/fresh);
            if(mode==OrderTiming.Determined||mode==OrderTiming.Interaction)
                Check(used==0&&prior==updated&&prior==baseLoss,mode+" · Desteklenmeyen sıraya yakın geçmişten yeni bir tahmin eklenmiyor");
            if(mode==OrderTiming.Reversal||mode==OrderTiming.InterleaveFlip)
                Check(used>n/2&&wins>runs/2&&updated<prior&&late>0&&fall>rise,
                    mode+" · Yön değişiminden sonra yeni deneyimler eski tahminin hatasını azaltabiliyor");
            if(mode==OrderTiming.Switch||mode==OrderTiming.Variable)
                Check(used>n/2&&updated<baseLoss&&(mode==OrderTiming.Switch?fall>rise:rise>fall),
                    mode+" · İşitsel sıranın sonraki değişimle ilişkisinin işaretini önceki kayıtlar belirliyor");
        }
        static void TransferRevisionStudy(){
            foreach(var mode in new[]{OrderTiming.Variable,OrderTiming.Switch,OrderTiming.Range,
                OrderTiming.Reversal,OrderTiming.Lost,OrderTiming.Random,OrderTiming.Interleave,
                OrderTiming.InterleaveFlip,OrderTiming.Determined,OrderTiming.Interaction})RevisionSeries(mode);
        }
    }
}
