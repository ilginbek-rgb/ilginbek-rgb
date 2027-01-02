using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        enum OrderTiming { Variable,Switch,Range,GapOnly,Random,Reversal,Lost,
            Alternating,Determined,Strength,Interaction,Shift,Interleave,InterleaveFlip }
        static void TransferOrderSeries(OrderTiming mode){
            const int train=320,test=160,runs=32;
            int n=0,exact=0,carried=0,accepted=0,first=0,wins=0;
            int novel=0,supported=0;double firstBase=0,firstNew=0;
            double prior=0,wide=0,close=0,combined=0,early=0,late=0;
            for(int run=0;run<runs;run++){
                // Match the VariableGap study, including the independent
                // clock and the four training strengths. The follow-up
                // strength is intermediate and absent from training.
                var m=new StressCourse();var rng=new Random(710772+run);
                var seen=new HashSet<int>();
                var clock=new Random(615350+run);
                int t=0;bool previous=false;double gain=0;
                for(int i=0;i<train+test;i++){
                    bool after=i>=train;
                    bool same=rng.NextDouble()<.5;
                    bool slow=rng.Next(2)==0;
                    int gap=clock.Next(8,33);
                    if(mode==OrderTiming.Shift)gap=(slow?32:8)+(after?1:0);
                    if(mode==OrderTiming.Interleave||mode==OrderTiming.InterleaveFlip)
                        gap=after?9+2*clock.Next(12):8+2*clock.Next(13);
                    if(mode==OrderTiming.Determined)same=gap%2==0;
                    bool word=same?previous:!previous;
                    bool fresh=seen.Add(gap);
                    t+=gap;
                    double x=.26+.26*rng.NextDouble();
                    int k=rng.Next(4);
                    double strength=after?.8225:.821+.001*k;
                    if(mode==OrderTiming.Strength)strength=same?.824:.821;
                    if(mode==OrderTiming.Interaction)strength=same==(gap%2==0)?.824:.821;
                    bool positive=same;
                    switch(mode){
                        case OrderTiming.Switch:positive=!same;break;
                        case OrderTiming.Range:positive=same==(gap<20);break;
                        case OrderTiming.GapOnly:positive=gap<20;break;
                        case OrderTiming.Alternating:positive=same==(gap%2==0);break;
                        case OrderTiming.Reversal:case OrderTiming.InterleaveFlip:positive=same!=after;break;
                    }
                    double chance=mode==OrderTiming.Random||mode==OrderTiming.Lost&&after?.5:positive?.8:.2;
                    SignalSequence(m,t,x,strength,word,rng.NextDouble()<chance,.85);
                    previous=word;
                    if(!after)continue;
                    var row=m.Trend.Value;
                    var d=row.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                    if(!d.Blend.HasValue||!d.Blend.Value.Comparable)
                        throw new Exception("Missing original forecast");
                    double start=d.Blend.Value.Adaptive,y=row.LastChange;
                    if(d.Order.HasValue&&d.Order.Value.Comparable){exact++;start=d.Order.Value.Combined;}
                    double a=start,b=start,c=start;
                    if(d.Borrowed.HasValue){
                        if(d.Order.HasValue||d.Borrowed.Value.Level!=start)
                            throw new Exception("Order comparison duplicated or unpaired");
                        var f=d.Borrowed.Value;
                        carried++;
                        if(f.Comparable){
                            accepted++;
                            if(i==train)first++;
                            a=f.Common;b=f.Local;c=f.Combined;
                        }
                    }
                    double error=Math.Pow((start-y)/TrendUnit,2),next=Math.Pow((c-y)/TrendUnit,2);
                    if(fresh){
                        novel++;firstBase+=error;firstNew+=next;
                        if(d.Borrowed.HasValue&&d.Borrowed.Value.Comparable)supported++;
                        if(d.Order.HasValue)throw new Exception("Observed an unused interval");
                    }
                    prior+=error;wide+=Math.Pow((a-y)/TrendUnit,2);close+=Math.Pow((b-y)/TrendUnit,2);
                    combined+=next;gain+=error-next;n++;
                    if(i<train+16)early+=error-next;
                    if(i>=train+test-16)late+=error-next;
                }
                if(gain>1e-10)wins++;
            }
            Console.WriteLine("    Across gaps {0} n {1} exact {2} borrowed {3} scored {4} first {5} prior {6:F6} wide {7:F6} narrow {8:F6} mix {9:F6} wins {10} early {11:F6} late {12:F6}",
                mode,n,exact,carried,accepted,first,prior/n,wide/n,close/n,combined/n,wins,early/(16*runs),late/(16*runs));
            if(novel>0)Console.WriteLine("    First encounter {0} n {1} supported {2} prior {3:F6} mix {4:F6}",
                mode,novel,supported,firstBase/novel,firstNew/novel);
            if(mode==OrderTiming.Variable||mode==OrderTiming.Switch||mode==OrderTiming.Range)
                Check(accepted>.8*n&&wins==runs&&combined<prior&&exact==0,
                    mode+" · Süreler değişse de başka aralıklardaki karşılaştırmalar tahmin hatasını azaltıyor");
            if(mode==OrderTiming.Interleave)
                Check(first==runs&&firstNew<firstBase&&supported>.8*novel&&wins==runs,
                    "Yalnız çift sürelerle başlayan model daha önce karşılaşmadığı tek süreleri ilk kez gördüğünde de yararlanıyor");
            if(mode==OrderTiming.Determined||mode==OrderTiming.Strength||mode==OrderTiming.Interaction)
                Check(carried==0&&exact==0&&combined==prior,
                    mode+" · Sıra zaten süreden veya o süredeki güçlerden belirleniyorsa aktarım yapılmıyor");
            if(mode==OrderTiming.Shift)
                Check(exact>0&&accepted>0&&first==0&&firstNew==firstBase&&combined<prior,
                    "İlk kez yeni süreyle karşılaşmak tek başına yeterli değil. Geçmiş aktarım hataları ayrıca birikiyor");
            if(n!=test*runs||!(combined>=0)||exact+carried>n)
                throw new Exception("Wrong interval coverage");
        }
        static void OrderTransferStudy(){
            foreach(OrderTiming mode in Enum.GetValues(typeof(OrderTiming)))TransferOrderSeries(mode);
        }
    }
}
