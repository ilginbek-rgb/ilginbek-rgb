using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class OrderExample {
            internal double Credit,Limit,Observed;
            internal int Cue;
            internal OpposedLoad.Prediction? Before;
            internal double[] Ranks=new double[6];
            // Independent full tensor, including the mirrored entries.
            internal double Feature(int i,bool paired){
                return paired?Ranks[i/6]*Ranks[i%6]/Math.Sqrt(2.8):Ranks[i];
            }
            internal OrderExample(double[] start){
                Limit=OpposedMaximum(start);
                for(int i=0;i<6;i++)for(int j=0;j<6;j++){
                    double d=start[i]*start[i]-start[j]*start[j];
                    Ranks[i]+=Math.Sign(d)*Math.Min(.2,5*Math.Abs(d));
                }
            }
        }

        // Recreate the design from the full old history, including
        // intervals belonging to other cues. QR never forms covariances.
        static double OrderBatch(List<OrderExample> history,OrderExample query,bool paired=false){
            int width=paired?36:6;
            var rows=new List<double[]>();var mean=new double[width];
            double sum=0,age=0,total=0,squares=0,loss=0,newLoss=0,power=0,cross=0;
            for(int n=history.Count-1;n>=0;n--){
                var h=history[n];
                double w=(Math.Pow(.97,age)-Math.Pow(.97,age+h.Credit))/.03;
                double second=(Math.Pow(.97,2*age)-Math.Pow(.97,2*(age+h.Credit)))/(1-.97*.97);
                age+=h.Credit;
                var p=h.Before.GetValueOrDefault();
                if(h.Cue!=query.Cue||!p.Comparable)continue;
                double prior=paired&&p.Order.HasValue?p.Order.Value.Combined:p.Revised;
                double error=h.Observed-prior;
                double size=w*h.Limit*h.Limit;
                var v=new double[width+2];v[width]=error/h.Limit;v[width+1]=size;
                for(int i=0;i<width;i++){
                    mean[i]+=size*h.Feature(i,paired);v[i]=h.Feature(i,paired);
                }
                rows.Add(v);sum+=size;
                var saved=paired?p.Joint:p.Order;
                if(!saved.HasValue)continue;
                var q=saved.Value;
                total+=w;squares+=second;
                loss+=w*error*error;newLoss+=w*Math.Pow(h.Observed-q.Combined,2);
                power+=w*Math.Pow(q.Candidate-prior,2);cross+=w*error*(q.Candidate-prior);
            }
            var r=new double[width,width+1];
            for(int i=0;i<width;i++){mean[i]/=sum;r[i,i]=Math.Sqrt(.02);}
            foreach(var v in rows){
                double k=Math.Sqrt(v[width+1]/sum);
                for(int i=0;i<width;i++)v[i]=k*(v[i]-mean[i]);
                v[width]*=k;
                for(int i=0;i<width;i++){
                    double a=r[i,i],b=v[i],norm=Math.Sqrt(a*a+b*b);
                    for(int j=i;j<=width;j++){
                        double old=r[i,j];
                        r[i,j]=(a*old+b*v[j])/norm;v[j]=(a*v[j]-b*old)/norm;
                    }
                }
            }
            var beta=new double[width];double correction=0;
            for(int i=width-1;i>=0;i--){
                double v=r[i,width];
                for(int j=i+1;j<width;j++)v-=beta[j]*r[i,j];
                beta[i]=v/r[i,i];correction+=beta[i]*(query.Feature(i,paired)-mean[i]);
            }
            var baseline=paired?query.Before.Value.Order.Value.Combined:query.Before.Value.Revised;
            var order=paired?query.Before.Value.Joint.Value:query.Before.Value.Order.Value;
            double candidate=Math.Min(query.Limit,Math.Max(0,baseline+query.Limit*correction));
            double share=order.Comparable&&power>0?Math.Min(1,Math.Max(0,cross/(power+(paired?21:6)*loss*squares/(total*total)))):0;
            double worst=Math.Max(Math.Abs(candidate-order.Candidate),Math.Abs(share-order.Share));
            worst=Math.Max(worst,Math.Abs((1-share)*baseline+share*candidate-order.Combined));
            if(order.Comparable){
                worst=Math.Max(worst,Math.Abs(Math.Sqrt(loss/total)-order.BaseError));
                worst=Math.Max(worst,Math.Abs(Math.Sqrt(newLoss/total)-order.CombinedError));
            }
            return worst;
        }

        static void OrderHistory(){
            var history=new List<OrderExample>();var h=new ReliefHistory();
            var rng=new Random(928713);int cases=0,active=0,joints=0,used=0;double jointError=0;
            double worst=0;var feedback=new FeedbackReplay();
            for(int n=0;n<460;n++){
                var a=new double[6];var b=new double[6];
                for(int i=0;i<6;i++){a[i]=rng.NextDouble();b[i]=rng.NextDouble();}
                if(n%7==0)a[1]=a[3];
                if(n%11==0)a[4]=a[0]*.9999;
                var s=OpposedLoad.Measure(a,b).Value;
                var e=new OrderExample(a){Cue=rng.Next(3),Credit=n%23==0?1e-8:.1+.9*rng.NextDouble(),Observed=s.Offset};
                h.Open(e.Cue,n*4,n*4+1,a);
                e.Before=h.Balance.Pending;
                feedback.CheckBefore(history,e);
                if(e.Before.HasValue&&e.Before.Value.Order.HasValue){
                    var q=e.Before.Value.Order.Value;
                    cases++;if(q.Share>0)active++;
                    worst=Math.Max(worst,OrderBatch(history,e));
                    if(!(q.Candidate>=0&&q.Candidate<=e.Limit+1e-10&&q.Combined>=0&&q.Combined<=e.Limit+1e-10))
                        throw new Exception("Outside cancellation capacity");
                }
                if(e.Before.GetValueOrDefault().Joint.HasValue){
                    var j=e.Before.Value.Joint.Value;
                    joints++;if(j.Share>0)used++;
                    jointError=Math.Max(jointError,OrderBatch(history,e,true));
                    if(!e.Before.Value.Order.HasValue||!(j.Combined>=0&&j.Combined<=e.Limit+1e-10))
                        throw new Exception("Missing reference or invalid joint estimate");
                }
                // Opening values must be independent of the caller's buffer.
                Array.Clear(a,0,a.Length);
                if(n%37==0){h.Interrupt();continue;}
                bool missing=n%19==0;
                h.Observe(n*4+2,s.Down-s.Up,e.Credit,missing?(OpposedLoad.Shift?)null:s);
                if(missing){
                    if(h.Balance.Latest.HasValue)throw new Exception("Missing shift");
                    continue;
                }
                if(!h.Balance.Latest.Value.Before.Equals(e.Before))throw new Exception("Order changed at outcome");
                history.Add(e);
            }
            Console.WriteLine("    Order QR n={0} active={1} max={2:E6}",cases,active,worst);
            Check(cases>280&&active>20&&worst<1e-11,"İhtiyaç sırası ve hata payları ayrı QR hesabıyla eşleşiyor");
            Console.WriteLine("    Joint QR n={0} used={1} max={2:E6}",joints,used,jointError);
            Check(joints>180&&used>20&&jointError<1e-11,"Birleşik tahmin ve ağırlıkları tam 36 sütunlu bağımsız QR hesabıyla eşleşiyor");
            feedback.Report();
            h.Clear();
            var tied=new[]{.5,.5,.5,.5,.5,.5};
            for(int i=0;i<80;i++){
                h.Open(i%3,4*i,4*i+1,tied);
                var p=h.Balance.Pending.GetValueOrDefault();
                if(p.Order.HasValue||p.Joint.HasValue||p.Feedback.HasValue||i<6&&p.Comparable)throw new Exception("Invented rank variation");
                h.Observe(4*i+2,0,1,OpposedLoad.Measure(tied,tied));
            }
            Check(h.Balance.Latest.Value.Before.Value.Comparable,"Oturum sıfırlanınca tüm ihtiyaçlar eşitse sıra etkisi çıkmıyor");

            // Only the two middle ranks move. Swapping the extremes
            // instead is well outside the variation in those examples.
            var model=new OpposedLoad();
            for(int i=0;i<96;i++){
                var a=new[]{.1,.3,i%2==0 ? .5 : .6,i%2==0 ? .6 : .5,.8,.9};
                model.Open(0,a);
                model.Observe(0,i+1,0,1,OpposedLoad.Measure(a,a));
            }
            model.Open(0,new[]{.1,.3,.5,.6,.8,.9});
            bool familiar=model.Pending.Value.Order.Value.Comparable;
            model.Interrupt();
            model.Open(0,new[]{.9,.3,.5,.6,.8,.1});
            Check(familiar&&model.Pending.Value.Comparable&&!model.Pending.Value.Order.HasValue&&!model.Pending.Value.Joint.HasValue,
                "Sadece ortadaki iki düzey yer değiştirdiyse uçları ters çevirmek sıra düzeltmesini devre dışı bırakıyor");
        }

        static string OrderStream(int hz,int repeat,bool enabled,out double sum,List<double> feedback,bool pairs=false){
            var b=Fresh();var c=new SensoryCircuit();var t=new SensoryTrace();
            var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;int seed=b.Seed;
            sum=0;
            for(int n=0;n<128;n++){
                double at=n*3;
                b.Fatigue=n%2==0?.8:.2;b.Stress=1-b.Fatigue;
                if(pairs){
                    b.Water=28*((n&1)==0?.05:.95);b.Social=1-b.Thirst;
                    b.Fatigue=(n&2)==0?.85:.15;b.Stress=1-b.Fatigue;
                }
                var x=new[]{b.Hunger,b.Thirst,b.Fatigue,b.SleepNeed,b.Social,b.Stress};
                for(int i=0;i<=3*hz;i++){
                    double now=at+i/(double)hz;
                    for(int j=0;j<repeat;j++)t.Sample(c,now,i==hz?1<<SoundCue:0,1);
                    if(i==2*hz){t.Prepare(now,.7);t.Selected(2,now,b,x);}
                }
                if(pairs){
                    // Two simultaneous swaps give zero net movement and
                    // the same capacity as leaving every level unchanged.
                    if((x[1]>x[4])==(x[2]>x[5])){
                        b.Water=28*(1-x[4]);b.Social=x[1];b.Fatigue=x[5];b.Stress=x[2];
                    }
                }else if(n%2==0){b.Fatigue=.2;b.Stress=.8;}
                var y=new[]{b.Hunger,b.Thirst,b.Fatigue,b.SleepNeed,b.Social,b.Stress};
                for(int j=0;j<repeat;j++)t.Outcome(c,2,at+3,.03,1,0,b,enabled?OpposedLoad.Measure(x,y):null);
                var reading=t.Relief.Balance.Latest;
                if(reading.HasValue!=enabled)throw new Exception("Unavailable shift learned");
                if(!enabled||n<80)continue;
                var p=reading.Value.Before.Value;
                var line=CareReading.OpposedLine(reading,at+3);
                if(!p.Order.Value.Comparable||!line.Contains("Göreli düzeyler")||
                    CareReading.OpposedLine(reading,at+3)!=line||CareReading.OpposedLine(reading,at+9)!="")
                    throw new Exception("Missing or stale order comparison");
                if(!p.Feedback.HasValue||!p.Feedback.Value.Comparable||
                    !line.Contains("Son hatalara göre tahmin"))throw new Exception("Missing feedback");
                var f=p.Feedback.Value;
                feedback.AddRange(new[]{f.Gain,f.Interaction,f.Estimate,f.PriorError,f.AdjustedError});
                var pair=p.Joint.GetValueOrDefault();
                if(line.Contains("etkileşimin payı")!=pair.Comparable)throw new Exception("Stale interaction estimate");
                if(pairs){
                    if(!pair.Comparable)throw new Exception("Missing interaction after repeated examples");
                    sum+=Math.Abs(pair.Combined-p.Order.Value.Combined);
                }else sum+=Math.Abs(p.Order.Value.Combined-p.Revised);
            }
            if(!c.Valid()||c.Affect.Episodes!=128||b.Seed!=seed||b.Mind.Intention!=intent||
                b.Action!=action||b.Target!=goal||c.Affect.Tone!=0||c.Affect.Activation!=0)
                throw new Exception("Order observer changed state");
            using(var output=new StringWriter()){
                new XmlSerializer(typeof(SensoryCircuit)).Serialize(output,c);
                return output.ToString();
            }
        }
        static bool MatchedOrderFeedback(List<double> a,List<double> b){
            if(a.Count!=240||b.Count!=a.Count)return false;
            for(int i=0;i<a.Count;i++)if(!NearToe(a[i],b[i]))return false;
            return true;
        }
        static void OffsetOrderChecks(){
            OrderHistory();RankSymmetry();ExcludedRankings();AllRankings();OffsetOrderStudy();RecurringOffsets();
            double off,a,b;var x=new List<double>();var y=new List<double>();
            var plain=OrderStream(4,1,false,out off,null);
            var slow=OrderStream(4,1,true,out a,x);var fast=OrderStream(40,4,true,out b,y);
            Check(a>1&&NearToe(a,b)&&plain==slow&&slow==fast&&MatchedOrderFeedback(x,y),
                "Sıra düzeltmesi 4 ve 40 Hz ile yinelenen sonuçlarda aynı. Kayıt ve kararlar değişmedi");
            x.Clear();y.Clear();
            plain=OrderStream(4,1,false,out off,null,true);
            slow=OrderStream(4,1,true,out a,x,true);fast=OrderStream(40,4,true,out b,y,true);
            Check(a>1&&NearToe(a,b)&&plain==slow&&slow==fast&&MatchedOrderFeedback(x,y),
                "İki çiftin etkileşimi tahmini değiştiriyor. Ek kareler, yinelenen sonuçlar ve panel okumaları sonucu değiştirmiyor");
        }
    }
}
