using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        enum SpacingCase { Duration, Reversed, Lost, NewTimes, Noise, OrderOnly, Both, FixedOrder, Single, Rare }

        static double EarlierStress(StressCourse.DetailForecast f){
            var sequence=(f.Order??f.Borrowed).GetValueOrDefault();
            if(!sequence.Comparable)return f.Blend.Value.Adaptive;
            if(f.Calibrated.HasValue)return f.Calibrated.Value.Estimate;
            if(f.Revision.GetValueOrDefault().Comparable)return f.Revision.Value.Estimate;
            return sequence.Combined;
        }

        // All episodes count, including those without an interval estimate.
        // Separate random streams keep the readings aligned across controls.
        static void SpacingSeries(SpacingCase mode){
            const int train=320,test=160,runs=48;
            int samples=0,used=0,ordered=0,wins=0,firsts=0;
            double prior=0,current=0,early=0,late=0;
            for(int run=0;run<runs;run++){
                var m=new StressCourse();var seen=new HashSet<int>();
                var pauses=new Random(1044107+run);var order=new Random(2978261+run);
                var level=new Random(2478052+run);var response=new Random(7156203+run);
                int t=0;bool word=false;double gain=0;
                for(int i=0;i<train+test;i++){
                    bool after=i>=train;
                    bool longer=pauses.NextDouble()<(mode==SpacingCase.Rare?.1:.5);
                    int gap=mode==SpacingCase.Single?8:longer?24:8;
                    if(after&&mode==SpacingCase.NewTimes)gap+=2;
                    bool first=seen.Add(gap);
                    bool repeat=mode==SpacingCase.FixedOrder?longer:order.Next(2)==0;
                    if(!repeat)word=!word;
                    bool positive=mode==SpacingCase.OrderOnly?repeat:longer;
                    if(after&&mode==SpacingCase.Reversed)positive=!positive;
                    double chance=positive?.8:.2;
                    if(mode==SpacingCase.Noise||after&&mode==SpacingCase.Lost)chance=.5;
                    if(mode==SpacingCase.Both)chance=.5*(chance+(repeat?.8:.2));
                    double x=.26+.26*level.NextDouble();int peak=level.Next(4);
                    SignalSequence(m,t+=gap,x,after?.8225:.821+.001*peak,word,response.NextDouble()<chance,.85);
                    if(!after)continue;
                    var row=m.Trend.Value;
                    var f=row.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                    if(!f.Blend.GetValueOrDefault().Comparable)throw new Exception("Missing reference forecast");
                    double previous=EarlierStress(f),now=previous;
                    if(first){
                        if(f.Spacing.HasValue)throw new Exception("Invented an unseen duration");
                        firsts++;
                    }
                    if(f.Order.HasValue||f.Borrowed.HasValue)ordered++;
                    if(f.Spacing.GetValueOrDefault().Comparable){
                        var p=f.Spacing.Value;
                        if(f.OrderGap!=gap||p.Start!=previous||!(p.Share>=0&&p.Share<=1&&Math.Abs(p.Adaptive)<=1))
                            throw new Exception("Wrong pause or baseline");
                        now=p.Adaptive;used++;
                    }
                    double a=Math.Pow((previous-row.LastChange)/TrendUnit,2);
                    double b=Math.Pow((now-row.LastChange)/TrendUnit,2);
                    prior+=a;current+=b;gain+=a-b;samples++;
                    if(i<train+16)early+=a-b;
                    if(i>=train+test-16)late+=a-b;
                }
                if(gain>1e-10)wins++;
            }
            Console.WriteLine("    Pause study {0} n {1} used {2} order {3} wins {4} firsts {5} error {6:F6} / {7:F6} early {8:F6} late {9:F6}",
                mode,samples,used,ordered,wins,firsts,prior/samples,current/samples,early/(16*runs),late/(16*runs));
            if(samples!=runs*test||!(prior>=0&&current>=0))throw new Exception("Missing pause forecasts");
            if(mode==SpacingCase.Duration||mode==SpacingCase.Both||mode==SpacingCase.Rare)
                Check(wins>runs*3/4&&current<prior&&used>0,mode+" · süreyle ilgili örüntü yeni uyarı düzeyinde de bilgi taşıyor");
            if(mode==SpacingCase.NewTimes)
                Check(firsts==2*runs&&used>0&&used<samples&&current<prior,
                    "Yeni süre ilk karşılaşmada katkı yapmıyor, aynı süre yeniden ölçüldükçe katkısı öğreniliyor");
            if(mode==SpacingCase.Single)
                Check(used==0&&current==prior,"Hep aynı aralık ölçülürse bir süre farkı çıkarılmıyor");
            if(mode==SpacingCase.FixedOrder)
                Check(ordered==0&&used==samples&&wins==runs,
                    "Sıra ve süre örtüştüğünde süreyle tahmin yapılabiliyor, ayrı bir sıra etkisi çıkarılmıyor");
            if(mode==SpacingCase.Reversed)
                Check(early<0&&late>0&&current<prior,"Süre ilişkisi tersine dönünce önceki tahmin önce yanıltıyor, sonra toparlanıyor");
            if(mode==SpacingCase.Lost)
                Check(early<0&&current>prior,"İlişki yok olduğunda önceki süre belleğinin maliyeti ölçülüyor");
        }

        struct PauseRow {
            internal int Gap;
            internal double Weight,Previous,Observed;
            internal StressCourse.Forecast? Frozen;
        }

        // Rebuild every weighted sum from confirmed rows, with no
        // access to the observer's clock, summaries or current outcome.
        static double PauseReference(List<PauseRow> past,PauseRow query){
            double n=0,n2=0,sum=0,other=0,other2=0,rest=0;
            double m=0,m2=0,baseLoss=0,loss=0,power=0,cross=0;
            for(int i=0;i<past.Count;i++){
                var a=past[i];
                double w=Math.Pow(.97,past.Count-1-i)*a.Weight;
                double y=a.Observed-a.Previous;
                if(a.Gap==query.Gap){n+=w;n2+=w*w;sum+=w*y;}
                else {other+=w;other2+=w*w;rest+=w*y;}
                if(!a.Frozen.HasValue)continue;
                double delta=a.Frozen.Value.WithCue-a.Previous;
                m+=w;m2+=w*w;
                baseLoss+=w*y*y;loss+=w*Math.Pow(a.Observed-a.Frozen.Value.Adaptive,2);
                power+=w*delta*delta;cross+=w*y*delta;
            }
            bool available=n>=1&&other>=1&&n*n>=6*n2&&other*other>=6*other2;
            if(available!=query.Frozen.HasValue)throw new Exception("Wrong support for an interval");
            if(!available)return 0;
            var p=query.Frozen.Value;
            bool scored=m>=1&&m*m>=6*m2;
            if(scored!=p.Comparable||p.Start!=query.Previous)throw new Exception("Unpaired interval errors");
            double gap=(sum/n-rest/other)*other/(n+other);
            double candidate=Math.Max(-1,Math.Min(1,query.Previous+gap));
            double worst=Math.Abs(candidate-p.WithCue);
            double share=0;
            if(scored){
                worst=Math.Max(worst,Math.Abs(Math.Sqrt(baseLoss/m)-p.StartError));
                worst=Math.Max(worst,Math.Abs(Math.Sqrt(loss/m)-p.AdaptiveError));
                if(power>1e-28*m){
                    double penalty=4*baseLoss/(m*m/m2),lo=0,hi=1;
                    for(int i=0;i<60;i++){
                        double x=(lo+hi)/2;
                        if(x*power-cross+x*penalty>0)hi=x;else lo=x;
                    }
                    share=(lo+hi)/2;
                }
            }
            worst=Math.Max(worst,Math.Abs(share-p.Share));
            return Math.Max(worst,Math.Abs((1-share)*query.Previous+share*candidate-p.Adaptive));
        }

        static void PauseBatch(){
            var m=new StressCourse();var rng=new Random(3194709);
            var prior=new[]{new List<PauseRow>(),new List<PauseRow>(),new List<PauseRow>(),new List<PauseRow>()};
            int t=0,lastBand=-1,found=0,scored=0;
            double worst=0,previous=0;
            for(int i=0;i<1600;i++){
                if(i==800){
                    m.Clear();lastBand=-1;
                    foreach(var list in prior)list.Clear();
                }
                if(i%73==0){m.Cancel();lastBand=-1;}
                int band=i/160%2,input=rng.Next(2),gap=rng.Next(2)==0?8:24;
                double w=.4+.6*rng.NextDouble();
                bool follow=rng.NextDouble()<(gap==8?.72:.28);
                SignalSequence(m,t+=gap,.24+.26*rng.NextDouble(),.82+.05*band+.001*rng.Next(5),input==1,follow,w);
                var outcome=m.Trend.Value;
                var f=outcome.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                if(lastBand==band&&f.Blend.GetValueOrDefault().Comparable){
                    var list=prior[2*band+input];
                    var e=new PauseRow{Gap=gap,Weight=w*previous,Previous=EarlierStress(f),
                        Observed=outcome.LastChange,Frozen=f.Spacing};
                    worst=Math.Max(worst,PauseReference(list,e));
                    if(e.Frozen.HasValue)found++;
                    if(e.Frozen.GetValueOrDefault().Comparable){
                        if(!CareReading.CourseReport(m,t+5.25).Contains(gap+" sn aralık da"))
                            throw new Exception("Missing pause in stress report");
                        scored++;
                    }
                    list.Add(e);
                }else if(f.Spacing.HasValue)throw new Exception("Pause crossed channels or an interruption");
                lastBand=band;previous=w;
            }
            Console.WriteLine("    Pause batch {0} scored {1} max {2:E8}",found,scored,worst);
            Check(found>1000&&scored>900&&worst<1e-10,
                "İki uyarı düzeyi ve iki işitsel yolda aralık tahmini yalnız önceki doğrulanmış çiftlerle uyuşuyor");
        }

        static void PauseClockChecks(){
            var m=new StressCourse();var rng=new Random(581008);
            int t=0;
            for(int i=0;i<320;i++){
                int gap=i%2==0?8:24;
                SignalSequence(m,t+=gap,.24+.26*rng.NextDouble(),.823,i%4<2,gap==8,.85);
            }
            Func<StressCourse.Forecast?> result=()=>m.Trend.Value.Peak.GetValueOrDefault()
                .Detail.GetValueOrDefault().Spacing;
            for(int i=0;i<6;i++){
                t+=8;
                m.Open(SoundCue,t+.1,.85);
                double second=SignalStep(.31,.823),rise=.003*(.823-.65)*(1-.31);
                m.Sample(t+1,.31);m.Sample(t+2,second,rise,.823);
                var pending=m.PendingPeak.GetValueOrDefault().Detail.GetValueOrDefault().Spacing;
                if(!pending.HasValue)throw new Exception("Missing forecast at second reading "+i);
                var early=pending.Value;
                if(!early.Comparable)throw new Exception("No interval before confirmation");
                m.Sample(t+2,second,rise,.823);
                m.Sample(t+3,.31);
                if(i==0)m.Cancel();
                else if(i==1)m.Close(SoundCue,t+3.1);
                else {
                    if(i!=2)m.Sample(t+4,.31);
                    m.Sample(t+5,i%2==0?.02:.94);
                    m.Close(SoundCue,t+(i==3?8.2:5.25));
                    if(i>=3&&!early.Equals(result().Value))
                        throw new Exception("Later outcome rewrote a pause forecast");
                }
                SignalSequence(m,t+=8,.31,.823,false,true,.85);
                if(result().HasValue!=(i>=4))throw new Exception("Pause crossed an incomplete pair");
                SignalSequence(m,t+=8,.31,.823,false,true,.85);
                if(!result().HasValue)throw new Exception("Missing resumption");
            }
            // Let the old 24-second examples fade while observing only
            // eight-second gaps. A previously seen gap can lose support.
            for(int i=0;i<400;i++)SignalSequence(m,t+=8,.24+.26*rng.NextDouble(),.823,i%2==0,true,.85);
            if(!m.Trend.Value.Peak.Value.Detail.Value.Blend.Value.Comparable)
                throw new Exception("Missing baseline for comparison with a faded interval");
            if(result().HasValue)throw new Exception("Only one recent spacing");
            SignalSequence(m,t+=24,.31,.823,false,true,.85);
            if(result().HasValue)throw new Exception("Stale pause restored on first return");
            Check(true,"Yarım kalan ölçüm aralık oluşturmuyor. Geç doğrulama ve aynı karenin tekrarı tahmini değiştirmiyor, eski kanıt zayıflıyor");
        }

        static void StressSpacingChecks(){
            PauseBatch();PauseClockChecks();StressBetweenChecks();
            foreach(SpacingCase mode in Enum.GetValues(typeof(SpacingCase)))SpacingSeries(mode);
        }
    }
}
