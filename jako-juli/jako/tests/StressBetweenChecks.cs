using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class IntervalCase {
            internal int Gap;
            internal bool Same;
            internal double Weight,Before,Outcome;
            internal StressCourse.Forecast? Frozen;
        }
        // Rebuild every candidate from confirmed rows, including the
        // penalty and the clock of the other sequence in this group.
        static double BetweenReference(List<IntervalCase> past,IntervalCase query,StressCourse.DetailForecast f){
            var groups=new SortedDictionary<int,double[]>();
            double mass=0,squares=0,power=0,cross=0,original=0,after=0;
            for(int i=0;i<past.Count;i++){
                var a=past[i];
                if(a.Same!=query.Same)continue;
                double w=Math.Pow(.97,past.Count-1-i)*a.Weight;
                double y=a.Outcome-a.Before;
                if(a.Frozen.HasValue){
                    var e=a.Frozen.Value;double move=e.WithCue-a.Before;
                    mass+=w;squares+=w*w;
                    power+=w*move*move;cross+=w*y*move;
                    original+=w*y*y;after+=w*Math.Pow(a.Outcome-e.Adaptive,2);
                }
                if(a.Gap==query.Gap)continue;
                double[] group;
                if(!groups.TryGetValue(a.Gap,out group))groups.Add(a.Gap,group=new double[3]);
                group[0]+=w;group[1]+=w*w;group[2]+=w*y;
            }
            int left=0,right=0;double sum=0,total=0;
            foreach(var pair in groups){
                var g=pair.Value;
                if(g[0]<1||g[0]*g[0]<6*g[1])continue;
                total+=g[0];sum+=g[2];
                if(pair.Key<query.Gap)left=pair.Key;
                else if(right==0)right=pair.Key;
            }
            if(query.Frozen.HasValue!=(left!=0&&right!=0))throw new Exception("Interval support differs");
            if(!query.Frozen.HasValue)return 0;
            var p=query.Frozen.Value;
            bool ready=mass>=1&&mass*mass>=6*squares;
            if(f.OrderGap!=query.Gap||f.LowerGap!=left||f.UpperGap!=right||(f.PreviousWord==f.CurrentWord)!=query.Same||
                p.Start!=query.Before||p.Comparable!=ready)throw new Exception("Wrong timing context");
            double x=groups[left][2]/groups[left][0],z=groups[right][2]/groups[right][0];
            double target=((right-query.Gap)*x+(query.Gap-left)*z)/(right-left)-sum/total;
            double candidate=Math.Max(-1,Math.Min(1,query.Before+target));
            double share=ready&&power>1e-28*mass?
                Math.Max(0,Math.Min(1,cross/(power+4*original/(mass*mass/squares)))):0;
            double worst=Math.Max(Math.Abs(share-p.Share),Math.Abs(candidate-p.WithCue));
            worst=Math.Max(worst,Math.Abs(p.Adaptive-((1-share)*query.Before+share*candidate)));
            if(ready){
                worst=Math.Max(worst,Math.Abs(p.StartError-Math.Sqrt(original/mass)));
                worst=Math.Max(worst,Math.Abs(p.AdaptiveError-Math.Sqrt(after/mass)));
            }
            return worst;
        }
        static void BetweenBatch(){
            var history=new[]{new List<IntervalCase>(),new List<IntervalCase>(),
                new List<IntervalCase>(),new List<IntervalCase>()};
            var m=new StressCourse();var rng=new Random(44707);
            double previous=0,worst=0;int t=0,last=-1,found=0,ready=0,preferred=0;
            for(int i=0;i<2400;i++){
                if(i==1200){m.Clear();foreach(var list in history)list.Clear();last=-1;}
                if(i%127==0){m.Cancel();last=-1;}
                int input=rng.Next(2),band=i/300%2,index=2*band+input;
                int gap=8+8*rng.Next(4);
                double w=.55+.45*rng.NextDouble();
                bool same=last==index;
                bool follow=rng.NextDouble()<(same?gap:40-gap)/40.0;
                SignalSequence(m,t+=gap,.24+.26*rng.NextDouble(),.822+.05*band,input==1,follow,w);
                var outcome=m.Trend.Value;
                var f=outcome.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                if(last>=0&&last/2==band&&f.Blend.GetValueOrDefault().Comparable){
                    var row=new IntervalCase{Gap=gap,Same=same,Weight=previous*w,Before=EarlierStress(f),
                        Outcome=outcome.LastChange,Frozen=f.Interpolated};
                    worst=Math.Max(worst,BetweenReference(history[index],row,f));
                    history[index].Add(row);
                    if(row.Frozen.HasValue)found++;
                    if(row.Frozen.GetValueOrDefault().Comparable)ready++;
                    if(f.Spacing.GetValueOrDefault().Comparable&&row.Frozen.GetValueOrDefault().Share>0){
                        var report=CareReading.CourseReport(m,t+5.25);
                        if(!report.Contains(gap+" sn aralık da")||report.Contains("ara tahminle"))
                            throw new Exception("Interpolation replaced an exact forecast");
                        preferred++;
                    }
                }else if(f.Interpolated.HasValue)throw new Exception("Crossed an interruption or strength band");
                last=index;previous=w;
            }
            Console.WriteLine("    Between batch {0} ready {1} exact {2} worst {3:E7}",found,ready,preferred,worst);
            Check(found>100&&ready>30&&preferred>30&&worst<1e-10,
                "Aynı işitsel kanalda tekrar ve değişim ayrı tutulunca ara tahminler doğrulanmış geçmişle uyuşuyor");
        }

        static void BetweenClock(){
            var m=new StressCourse();var rng=new Random(581008);
            int t=0;
            for(int i=0;i<384;i++){
                int gap=8+8*(i%4);
                SignalSequence(m,t+=gap,.24+.26*rng.NextDouble(),.822,i/4%2==0,gap>=24,.85);
            }
            t+=20;
            m.Open(SoundCue,t+.1,.85);
            double second=SignalStep(.31,.822),rise=.003*(.822-.65)*(1-.31);
            m.Sample(t+1,.31);m.Sample(t+2,second,rise,.822);
            var early=m.PendingPeak.GetValueOrDefault().Detail.GetValueOrDefault().Interpolated;
            if(!early.GetValueOrDefault().Comparable)throw new Exception("Missing forecast before outcome");
            m.Sample(t+2,second,rise,.822);
            m.Sample(t+3,.31);m.Sample(t+4,.31);m.Sample(t+5,.94);
            m.Close(SoundCue,t+5.25);
            if(!early.Equals(m.Trend.Value.Peak.Value.Detail.Value.Interpolated))
                throw new Exception("Later outcome rewrote interpolation");
            for(int i=0;i<400;i++)SignalSequence(m,t+=8,.24+.26*rng.NextDouble(),.822,i/4%2==0,true,.85);
            SignalSequence(m,t+=20,.31,.822,false,true,.85);
            var late=m.Trend.Value.Peak.Value.Detail.Value;
            Check(late.Blend.Value.Comparable&&!late.Interpolated.HasValue,
                "Ara tahmin ikinci okumada sabitleniyor ve komşu sürelerin kanıtı zayıflayınca kullanılmıyor");
        }

        enum GapTransfer { Stable, Reversed, Lost, Noise, ByOrder, Outside, Split, Two }
        static void BetweenSeries(GapTransfer mode){
            const int train=384,probes=3,runs=96;
            double old=0,current=0;int comparable=0,applied=0,wins=0,shown=0,brackets=0;
            for(int run=0;run<runs;run++){
                var m=new StressCourse();var interval=new Random(104072+run);var order=new Random(881+run);
                var level=new Random(44502+run);var outcome=new Random(546221+run);
                bool word=false;int t=0;double gain=0;
                for(int i=0;i<train+probes;i++){
                    bool test=i>=train;
                    int gap=test?12+8*((i-train+run)%3):8+8*interval.Next(4);
                    if(mode==GapTransfer.Outside&&test)gap=36+4*(i-train);
                    if(mode==GapTransfer.Two&&!test)gap=gap<20?8:32;
                    if(mode==GapTransfer.Split&&test)gap=18+2*(i-train);
                    bool repeat=mode==GapTransfer.Split?gap<=16:order.Next(2)==0;
                    if(!repeat)word=!word;
                    double chance=(gap-5)/30.0;
                    if(mode==GapTransfer.ByOrder&&!repeat||mode==GapTransfer.Reversed&&test)chance=1-chance;
                    if(mode==GapTransfer.Noise||test&&(mode==GapTransfer.Lost||mode==GapTransfer.Outside))chance=.5;
                    SignalSequence(m,t+=gap,.22+.29*level.NextDouble(),.822,word,outcome.NextDouble()<chance,.85);
                    if(!test)continue;
                    var row=m.Trend.Value;
                    var f=row.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                    if(!f.Blend.GetValueOrDefault().Comparable||f.Spacing.HasValue)
                        throw new Exception("Missing reference or repeated test interval");
                    var p=f.Interpolated.GetValueOrDefault();
                    if(f.Interpolated.HasValue)brackets++;
                    double previous=EarlierStress(f),updated=previous;
                    if(p.Comparable){comparable++;updated=p.Adaptive;}
                    if(p.Share>0){
                        applied++;
                        if(CareReading.CourseReport(m,t+5.25).Contains(gap+" sn için"))shown++;
                    }
                    double a=Math.Pow((previous-row.LastChange)/TrendUnit,2);
                    double b=Math.Pow((updated-row.LastChange)/TrendUnit,2);
                    old+=a;current+=b;gain+=a-b;
                }
                if(gain>1e-10)wins++;
            }
            Console.WriteLine("    Between {0} total {1} support {2} ready {3} applied {4} shown {5} improved {6} mean {7:F6}/{8:F6}",
                mode,runs*probes,brackets,comparable,applied,shown,wins,old/(runs*probes),current/(runs*probes));
            if(applied!=shown)throw new Exception("Missing interpolated forecast on report");
            if(mode==GapTransfer.Outside||mode==GapTransfer.Split)
                Check(brackets==0&&current==old,mode+" · iki yanda aynı sıradan örnek yokken ara tahmin yapılmıyor");
            if(mode==GapTransfer.Two)
                Check(brackets>0&&applied==0&&current==old,"İki uç tek başına aktarımın işe yaradığını kanıtlamıyor");
            if(mode==GapTransfer.Stable)
                Check(applied>0&&current<old,"İlk kez görülen ara sürelerde tüm karşılaşmalar sayıldığında tahmin hatası azalıyor");
            if(mode==GapTransfer.Reversed)
                Check(applied>0&&current>old,"Aralık ilişkisi tersine döndüğünde ilk tahminlerin maliyeti görünür kalıyor");
        }
        static void StressBetweenChecks(){
            BetweenBatch();BetweenClock();
            foreach(GapTransfer mode in Enum.GetValues(typeof(GapTransfer)))BetweenSeries(mode);
        }
    }
}
