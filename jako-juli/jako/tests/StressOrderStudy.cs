using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum OrderPattern { Repeat,Switch,ReverseByGap,ReverseBySource,Gap,Source,Random,
            GapIdentifiesRepeat,RareRepeat,Lost,Reversal,StrengthIdentifiesRepeat,PreviousIdentifiesRepeat,
            NewGap,VariableGap,CurvedPeak,JointPeaks }
        static void OrderSeries(OrderPattern pattern){
            const int train=320,test=160,runs=32;
            int n=0,paired=0,won=0,first=0;
            double prior=0,longer=0,recent=0,mix=0,early=0,late=0;
            for(int run=0;run<runs;run++){
                var m=new StressCourse();var rng=new Random(710772+run);
                var clock=new Random(615350+run);
                int t=0;bool previous=false,carry=false,high=false;double gain=0;
                for(int i=0;i<train+test;i++){
                    bool after=i>=train;
                    bool same=rng.NextDouble()<(pattern==OrderPattern.RareRepeat?.1:.5);
                    // With PreviousIdentifiesRepeat, let this strength
                    // determine the next order in the synthetic stream.
                    bool future=same;
                    if(pattern==OrderPattern.PreviousIdentifiesRepeat)same=carry;
                    carry=future;
                    bool word=same?previous:!previous;
                    bool slow=rng.Next(2)==0;
                    if(pattern==OrderPattern.GapIdentifiesRepeat)slow=same;
                    int gap=slow?32:8;
                    if(pattern==OrderPattern.NewGap&&after)gap++;
                    if(pattern==OrderPattern.VariableGap)gap=clock.Next(8,33);
                    t+=gap;
                    double x=.26+.26*rng.NextDouble();
                    int k=rng.Next(4);
                    double strength=after?.8225:.821+.001*k;
                    if(pattern==OrderPattern.StrengthIdentifiesRepeat)strength=same?.824:.821;
                    if(pattern==OrderPattern.PreviousIdentifiesRepeat)strength=future?.824:.821;
                    // Linear adjustment cannot identify an order fully
                    // determined by a middle peak versus two outer peaks.
                    if(pattern==OrderPattern.CurvedPeak)strength=same?.8225:k%2==0?.821:.824;
                    if(pattern==OrderPattern.JointPeaks){
                        high=same?high:!high;
                        strength=high?.824:.821;
                    }
                    bool positive=same;
                    switch(pattern){
                        case OrderPattern.Switch:positive=!same;break;
                        case OrderPattern.ReverseByGap:positive=same!=slow;break;
                        case OrderPattern.ReverseBySource:positive=same!=word;break;
                        case OrderPattern.Gap:case OrderPattern.GapIdentifiesRepeat:positive=slow;break;
                        case OrderPattern.Source:positive=word;break;
                        case OrderPattern.Reversal:positive=same!=after;break;
                    }
                    double chance=pattern==OrderPattern.Random||pattern==OrderPattern.Lost&&after?.5:positive?.8:.2;
                    SignalSequence(m,t,x,strength,word,rng.NextDouble()<chance,.85);
                    previous=word;
                    if(!after)continue;
                    var row=m.Trend.Value;
                    var detail=row.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                    if(!detail.Blend.HasValue||!detail.Blend.Value.Comparable)
                        throw new Exception("Missing reference prediction "+pattern+" "+run+"/"+i);
                    double start=detail.Blend.Value.Adaptive,y=row.LastChange;
                    double a=start,b=start,c=start;
                    if(detail.Order.HasValue&&detail.Order.Value.Comparable){
                        var q=detail.Order.Value;
                        if(q.Level!=start)throw new Exception("Mismatched order baseline");
                        a=q.Common;b=q.Local;c=q.Combined;paired++;
                        if(i==train)first++;
                    }
                    double error=Math.Pow((start-y)/TrendUnit,2),next=Math.Pow((c-y)/TrendUnit,2);
                    prior+=error;longer+=Math.Pow((a-y)/TrendUnit,2);recent+=Math.Pow((b-y)/TrendUnit,2);
                    mix+=next;gain+=error-next;n++;
                    if(i<train+16)early+=error-next;
                    if(i>=train+test-16)late+=error-next;
                }
                if(gain>1e-10)won++;
            }
            Console.WriteLine("    Order study {0} n {1} paired {2} first {3} prior {4:F6} long {5:F6} recent {6:F6} mix {7:F6} wins {8} early {9:F6} late {10:F6}",
                pattern,n,paired,first,prior/n,longer/n,recent/n,mix/n,won,early/(16*runs),late/(16*runs));
            if(pattern==OrderPattern.GapIdentifiesRepeat||pattern==OrderPattern.StrengthIdentifiesRepeat||
                pattern==OrderPattern.PreviousIdentifiesRepeat||pattern==OrderPattern.CurvedPeak||
                pattern==OrderPattern.JointPeaks)
                Check(paired==0&&mix==prior,pattern+" · Zaman veya uyarı gücü sırayı zaten belirliyorsa ek tahmin yok");
            if(pattern==OrderPattern.Repeat||pattern==OrderPattern.Switch||
                pattern==OrderPattern.ReverseByGap||pattern==OrderPattern.ReverseBySource)
                Check(won==runs&&paired==n&&mix<prior,pattern+" · Öğrenme yönü örneklerden geliyor, yeni düzeyde geçmiş sıra bilgi taşıyor");
            if(pattern==OrderPattern.Reversal)
                Check(early<0&&late>0&&mix<longer&&won>runs/2,
                    "Bağ tersine dönünce eski ilişki önce yanıltıyor. Sonraki hatalar yakın geçmişin katkısını değiştiriyor");
            if(pattern==OrderPattern.NewGap)
                Check(first==0&&paired>0&&paired<n,"Yeni zaman aralığında önce kanıt birikmesi gerekiyor");
            if(n!=test*runs||!(mix>=0)||paired>n)throw new Exception("Wrong order coverage");
        }
        static void StressOrderStudy(){
            foreach(OrderPattern p in Enum.GetValues(typeof(OrderPattern)))OrderSeries(p);
        }
    }
}
