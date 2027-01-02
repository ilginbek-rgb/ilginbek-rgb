using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class OrderRow {
            internal int Gap;
            internal bool Same;
            internal double OldPeak,Peak,Error,Weight;
            internal double[] Design {
                get{
                    double x=200*(OldPeak-.825),y=200*(Peak-.825);
                    return new[]{1.0,x,y,x*y,x*x,y*y};
                }
            }
        }

        // Recreate the projection from individual earlier synthetic rows.
        // Solve for the repeat indicator alone, then sum products with
        // earlier errors directly. No incremental covariance in this check.
        static double? OrderBatch(List<OrderRow> history,OrderRow query,double keep){
            var fit=new double[6,7];double a=0,b=0,c=0,d=0;
            for(int i=0;i<history.Count;i++){
                var q=history[i];if(q.Gap!=query.Gap)continue;
                double w=q.Weight*Math.Pow(keep,history.Count-1-i);
                if(q.Same){a+=w;b+=w*w;}else{c+=w;d+=w*w;}
                var x=q.Design;
                for(int j=0;j<6;j++){
                    for(int k=0;k<6;k++)fit[j,k]+=w*x[j]*x[k];
                    if(q.Same)fit[j,6]+=w*x[j];
                }
            }
            if(a<1||c<1||a*a<6*b||c*c<6*d)return null;
            for(int i=0;i<6;i++){
                double pivot=fit[i,i];
                if(pivot<1e-10)throw new Exception("Insufficient variation in reference");
                for(int j=i;j<7;j++)fit[i,j]/=pivot;
                for(int k=0;k<6;k++)if(i!=k){
                    double mul=fit[k,i];
                    for(int j=i;j<7;j++)fit[k,j]-=fit[i,j]*mul;
                }
            }
            Func<OrderRow,double> residual=r=>{
                double z=r.Same?1:0;
                var row=r.Design;
                for(int j=0;j<6;j++)z-=fit[j,6]*row[j];
                return z;
            };
            double power=0,cross=0,now=residual(query);
            for(int i=0;i<history.Count;i++){
                var q=history[i];if(q.Gap!=query.Gap)continue;
                double w=q.Weight*Math.Pow(keep,history.Count-1-i),s=residual(q);
                power+=w*s*s;cross+=w*s*q.Error;
            }
            if(power<=1e-10*(a+c)||Math.Abs(now)>1+1e-10)return null;
            return now*cross/(1+power);
        }

        static void OrderReference(){
            var m=new StressCourse();var disconnected=new StressCourse();var rng=new Random(418122);
            var events=new[]{new List<OrderRow>(),new List<OrderRow>()};
            var scores=new[]{new List<TrendEvent>(),new List<TrendEvent>()};
            int t=0,lastInput=0,found=0,compared=0,absent=0,different=0;
            double prior=0,weight=0,worst=0;
            for(int i=0;i<900;i++){
                int gap=rng.Next(2)==0?8:24,input=rng.Next(2);
                t+=gap;
                double w=.33+.67*rng.NextDouble(),peak=.820+.009*rng.NextDouble();
                bool same=lastInput==input;
                double startLevel=.32+.1*rng.NextDouble();
                bool follow=rng.NextDouble()<(same==(gap==8)?.8:.2);
                SignalSequence(m,t,startLevel,peak,input==1,follow,w);
                disconnected.Cancel();
                SignalSequence(disconnected,t,startLevel,peak,input==1,follow,w);
                var result=m.Trend.Value;
                var detail=result.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                var control=disconnected.Trend.Value.Peak.GetValueOrDefault().Detail.GetValueOrDefault();
                if(control.Order.HasValue||!control.Blend.Equals(detail.Blend))
                    throw new Exception("Sequence changed the base prediction");
                if(detail.Blend.HasValue&&detail.Blend.Value.Comparable){
                    double start=detail.Blend.Value.Adaptive;
                    var row=new OrderRow{Gap=gap,Same=same,Weight=w*weight,Peak=peak,OldPeak=prior,
                        Error=result.LastChange-start};
                    var history=events[input];var log=scores[input];
                    var slow=OrderBatch(history,row,Math.Pow(.97,.1));
                    var fast=OrderBatch(history,row,.97);
                    if(slow.HasValue!=detail.Order.HasValue)throw new Exception("Wrong order support");
                    if(slow.HasValue){
                        var p=detail.Order.Value;
                        if(p.Level!=start||detail.OrderGap!=gap||detail.PreviousWord!=(lastInput==1)||
                            detail.CurrentWord!=(input==1))throw new Exception("Wrong order reference");
                        worst=Math.Max(worst,Math.Abs(p.Common-start-slow.Value));
                        worst=Math.Max(worst,Math.Abs(p.Local-start-(fast??slow.Value)));
                        if(!fast.HasValue)absent++;
                        if(p.Common!=p.Local)different++;
                        if(p.Comparable){TrendOptimum(log,0,p);compared++;}
                        found++;
                    }
                    history.Add(row);
                    log.Add(new TrendEvent{Before=detail.Order,Weight=row.Weight,Last=result.LastChange});
                }
                weight=w;prior=peak;lastInput=input;
            }
            Console.WriteLine("    Order batch {0} scored {1} different {2} recent missing {3} max {4:E5}",
                found,compared,different,absent,worst);
            Check(found>690&&compared>680&&different>300&&worst<1e-10,
                "Önceki ve şimdiki sinyallerin gücü ayrı hesaba katılıyor. İki bellek süresi ve hata ağırlıkları eski örneklerle uyuşuyor");
        }

        // Delayed confirmation, duplicate ticks, interrupted sequences,
        // new intervals and stream reset must not manufacture evidence.
        static void OrderContinuity(){
            var m=new StressCourse();var rng=new Random(340831);
            int t=0;
            for(int i=0;i<360;i++)
                SignalSequence(m,t+=8,.24+.31*rng.NextDouble(),.823,rng.Next(2)==0,rng.Next(2)==1,.8);
            Func<StressCourse.TrendForecast?> order=()=>m.Trend.Value.Peak.GetValueOrDefault()
                .Detail.GetValueOrDefault().Order;
            Action<bool> check=expected=>{
                SignalSequence(m,t+=8,.31,.823,false,true,.8);
                if(order().HasValue!=expected)throw new Exception("Wrong predecessor at "+t);
            };
            check(true);
            check(true);
            if(!CareReading.CourseReport(m,t+5.25).Contains("ses örüntüsü → ses örüntüsü · 8 sn arayla"))
                throw new Exception("Missing order in panel");
            m.Cancel();check(false);check(true);
            for(int i=0;i<9;i++){
                t+=8;
                double peak=i==4?.91:.823;
                int channel=i==2?FaceCue:SoundCue;
                m.Open(channel,t+.1,.8);
                m.Sample(t+1,.32);m.Sample(t+2,.33,.0004,peak);
                var saved=m.PendingPeak;
                m.Sample(t+2,.33,.0004,i==5?peak+.001:peak);
                if(i==6)m.Sample(t+2,.33,-.0004,peak);
                m.Sample(t+3,.31);
                if(i==0)m.Cancel();
                else if(i==1)m.Close(channel,t+3.1);
                else{
                    if(i!=3)m.Sample(t+4,.3);
                    m.Sample(t+5,.31);
                    if(i>=7&&!saved.Equals(m.PendingPeak))throw new Exception("Future tick changed forecast");
                    m.Close(channel,i==7?t+8.2:t+6.5);
                }
                check(i==8);check(true);
            }
            t+=4;check(false);check(true);
            m.Clear();check(false);
            if(m.Trend.Value.Peak.HasValue||CareReading.CourseReport(m,t+5.25).Contains("Baskın işitsel sinyal"))
                throw new Exception("Order survived clear");
            Check(true,"Kesintide, farklı kanalda veya henüz doğrulanmamış ölçümde iki uyarı eşleştirilmiyor");
        }

        static void StressOrderChecks(){
            OrderReference();OrderContinuity();StressOrderStudy();
        }
    }
}
