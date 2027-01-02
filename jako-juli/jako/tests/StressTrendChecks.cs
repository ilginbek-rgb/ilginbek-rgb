using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class TrendEvent {
            internal int Cue;
            internal double Start,First,Last,Weight;
            internal StressCourse.TrendForecast? Before;
        }
        // Three intercepts and three initial-level slopes. The early
        // change has zero, one shared or three separate coefficients.
        static double TrendSolve(List<TrendEvent> log,int cue,double x,double first,int extra){
            int n=6+extra;var a=new double[n,n+1];
            Func<int,double,double,double[]> design=(channel,initial,delta)=>{
                var z=new double[n];z[channel]=1;z[channel+3]=initial-.5;
                if(extra>0)z[extra==1?6:channel+6]=delta/TrendUnit;
                return z;
            };
            for(int i=0;i<log.Count;i++){
                var r=log[i];var z=design(r.Cue,r.Start,r.First);
                double w=r.Weight*Math.Pow(.97,log.Count-1-i);
                for(int j=0;j<n;j++){
                    for(int k=0;k<n;k++)a[j,k]+=w*z[j]*z[k];
                    a[j,n]+=w*z[j]*r.Last;
                }
            }
            for(int j=0;j<n;j++){
                double pivot=a[j,j];
                if(pivot<1e-7)throw new Exception("Insufficient independent changes");
                for(int k=j;k<=n;k++)a[j,k]/=pivot;
                for(int i=0;i<n;i++)if(i!=j){
                    double mul=a[i,j];
                    for(int k=j;k<=n;k++)a[i,k]-=mul*a[j,k];
                }
            }
            var input=design(cue,x,first);double answer=0;
            for(int i=0;i<n;i++)answer+=a[i,n]*input[i];
            return answer;
        }

        // Test the gradient toward all three vertices. A convex
        // quadratic cannot improve anywhere inside the triangle if
        // none of these directions is downhill at the reported fit.
        static void TrendOptimum(List<TrendEvent> log,int cue,StressCourse.TrendForecast p){
            double a=p.CommonWeight,b=p.LocalWeight;
            double mass=0,baseError=0,combinedError=0,du=0,dv=0,power=0;
            for(int i=0;i<log.Count;i++){
                var r=log[i];if(cue!=r.Cue||!r.Before.HasValue)continue;
                double w=r.Weight*Math.Pow(.97,log.Count-1-i);
                var old=r.Before.Value;double u=old.Common-old.Level,v=old.Local-old.Level;
                double error=old.Level+a*u+b*v-r.Last;
                mass+=w;baseError+=w*Math.Pow(old.Level-r.Last,2);
                combinedError+=w*Math.Pow(old.Combined-r.Last,2);
                du+=w*error*u;dv+=w*error*v;power+=w*(u*u+v*v);
            }
            du+=1e-6*power*a;dv+=1e-6*power*b;
            if(!(p.Comparable&&power>0&&a>=0&&b>=0&&a+b<=1&&
                Math.Min(0,Math.Min(du,dv))-a*du-b*dv>=-1e-8*power&&
                NearToe(p.LevelError,Math.Sqrt(baseError/mass))&&NearToe(p.CombinedError,Math.Sqrt(combinedError/mass))&&
                NearToe(p.Combined,p.Level+a*(p.Common-p.Level)+b*(p.Local-p.Level))))
                throw new Exception("Weights or prior errors do not match previous forecasts");
        }
        static void TrendBatch(){
            var m=new StressCourse();var rng=new Random(462913);
            var log=new List<TrendEvent>();int checkedRows=0;
            for(int i=0;i<344;i++){
                int t=20*i,cue=rng.Next(3);double x=.28+.44*rng.NextDouble();
                double first=TrendUnit*(rng.NextDouble()-.5+.5*(x-.5)+.1*cue);
                double last=TrendUnit*(.5*(rng.NextDouble()-.5)-.35*(x-.5))+(cue-1)*first;
                double w=.2+.8*rng.NextDouble();
                m.Open(cue,t+.25,w);m.Sample(t+1,x);m.Sample(t+2,x+first);m.Sample(t+2,x+first);
                var before=m.PendingTrend;
                if(log.Count>=80){
                    var p=before.Value;
                    if(!NearToe(p.Level,TrendSolve(log,cue,x,first,0))||
                       !NearToe(p.Common,TrendSolve(log,cue,x,first,1))||
                       !NearToe(p.Local,TrendSolve(log,cue,x,first,3)))
                        throw new Exception("Stress trends differ from batch equations");
                    TrendOptimum(log,cue,p);checkedRows++;
                }
                m.Sample(t+3,rng.NextDouble());
                if(i%11==0){m.Close(cue,t+3.5);continue;}
                if(i%13==0){m.Sample(t+5,x);m.Close(cue,t+5);continue;}
                m.Sample(t+4,.4);m.Sample(t+5,.4+last);
                if(i%17==0){m.Cancel();continue;}
                m.Close(cue,t+5+(i%2)*12);
                if(!before.Equals(m.Trend.Value.Before)||m.PendingTrend.HasValue)
                    throw new Exception("Incorrect confirmation or timing");
                log.Add(new TrendEvent{Cue=cue,Start=x,First=first,Last=last,Weight=w,Before=before});
            }
            Check(checkedRows>175,"Üç duyu kanalının geçmişinden çözülen bağımsız denklemler, tahmin ağırlıkları ve önceki hatalar doğrulandı");
        }

        static void TrendClock(){
            var m=new StressCourse();
            for(int i=0;i<96;i++){
                double x=i%4<2?.25:.75;
                TrendEpisode(m,i%2,8*i,x,(x-.5)*.0001,i%2==0?.00001:-.00001,.8);
                if(m.Trend.Value.Before.HasValue)throw new Exception("Change determined by initial level");
            }
            m.Clear();
            for(int i=0;i<96;i++){
                int t=8*i;double d=i%4<2?.0001:-.0001;
                // Noise confined to one reading gives adjacent changes
                // of opposite signs. The separate late change stays zero.
                m.Open(i%2,t+.25);m.Sample(t+1,.5);m.Sample(t+2,.5+d);
                m.Sample(t+3,.5);m.Sample(t+4,.5);m.Sample(t+5,.5);m.Close(i%2,t+5.25);
            }
            var p=m.Trend.Value.Before.Value;
            string report=CareReading.CourseReport(m,765.25);
            if(!p.Comparable||p.Common!=0||p.Local!=0||p.Combined!=0||p.CombinedError!=0||
               !report.Contains("4→5 tahmini")||!report.Contains("Aynı örneklerde geçmiş hata")||
               CareReading.CourseReport(m,765.2)!=""||
               CareReading.CourseReport(m,785)!="")throw new Exception("Adjacent noise or panel timing");
            m.Open(1,800);m.Sample(801,.5);m.Sample(802,.5001);m.Sample(803,.5);m.Close(1,803);
            if(m.Trend.HasValue||CareReading.CourseReport(m,803).Contains("4→5"))
                throw new Exception("Stale tail attached to a short course");
            m.Clear();m.Open(0,820);m.Sample(821,.5);m.Sample(822,.4999);
            Check(!m.PendingTrend.HasValue&&!m.Trend.HasValue,
                "Başlangıçtan hesaplanabilen fark, tek ölçümdeki gürültü ve kısa karşılaşma sonraki değişimin kanıtı sayılmıyor");
        }

        static void TrendScale(){
            var large=new StressCourse();var small=new StressCourse();
            var random=new Random(64015);int measured=0;
            const double factor=1024;
            for(int i=0;i<200;i++){
                int channel=i%2;double x=i%4<2?.375:.625;
                double first=(random.Next(17)-8)/4096.0;
                double last=first*(channel==0?.5:-.5)+(random.Next(17)-8)/16384.0;
                TrendEpisode(large,channel,8*i,x,first,last,.75);
                TrendEpisode(small,channel,8*i,x,first/factor,last/factor,.75);
                if(i<64)continue;
                var a=large.Trend.Value.Before.Value;var b=small.Trend.Value.Before.Value;
                var fa=a.Retention.Value;var fb=b.Retention.Value;
                if(!fa.Comparable||!fb.Comparable||!NearToe(fa.Prediction,factor*fb.Prediction)||
                    !NearToe(fa.PredictionError,factor*fb.PredictionError)||
                    Math.Abs(fa.LongShare-fb.LongShare)>1e-7||Math.Abs(fa.RecentShare-fb.RecentShare)>1e-7)
                    throw new Exception("Time scale comparison depends on amplitude units");
                if(!a.Comparable||!b.Comparable||!NearToe(a.CommonWeight,b.CommonWeight)||
                    !NearToe(a.LocalWeight,b.LocalWeight)||!NearToe(a.Combined,factor*b.Combined)||
                    !NearToe(a.CombinedError,factor*b.CombinedError))
                    throw new Exception("Trend depends on amplitude units");
                measured++;
            }
            Check(measured==136,"Değişimler 1024 kat küçüldüğünde aynı örneklerde birleşim ağırlıkları korunuyor");
        }
        static string TrendStream(int hz,int repeat,bool enabled,out double score){
            var bird=Fresh();var trace=bird.Attention.Sequence;var c=new SensoryCircuit();var m=trace.Relief.Course;
            int seed=bird.Seed;var decision=bird.Mind.Intention;var action=bird.Action;var goal=bird.Target;
            var start=new[]{bird.Hunger,bird.Thirst,bird.Fatigue,bird.SleepNeed,bird.Social,bird.Stress};
            score=0;
            for(int i=0;i<64;i++){
                int t=7*i,channel=i%2==0?SoundCue:FaceCue;
                double change=i%4<2?.0001:-.0001;
                for(int k=0;k<=7*hz;k++){
                    double now=t+k/(double)hz;
                    for(int j=0;j<repeat;j++)trace.Sample(c,now,k==hz?1<<channel:0,1);
                    if(k==2*hz){trace.Prepare(now,.7);trace.Selected(2,now,bird,start);}
                    if(!enabled||k<3*hz||k%hz!=0)continue;
                    double level=.5+(k==4*hz?change:k==7*hz?(i%2==0?change:-change):0);
                    for(int j=0;j<repeat;j++)m.Sample(now,level);
                }
                for(int j=0;j<repeat;j++)trace.Outcome(c,2,t+7,.03,1,0,bird,OpposedLoad.Measure(start,start));
                if(enabled&&i>=48){
                    if(!m.Trend.HasValue||!m.Trend.Value.Before.HasValue||!m.Trend.Value.Before.Value.Comparable)
                        throw new Exception("Missing forecast");
                    var p=m.Trend.Value.Before.Value;
                    if(!p.Retention.HasValue||!p.Retention.Value.Comparable)
                        throw new Exception("Missing comparison across time scales");
                    score+=Math.Abs(p.Retention.Value.Prediction);
                }
            }
            if(c.Affect.Episodes!=64||bird.Seed!=seed||bird.Mind.Intention!=decision||bird.Action!=action||
                bird.Target!=goal||!c.Valid())throw new Exception("Observer changed circuit");
            using(var output=new StringWriter()){
                new XmlSerializer(typeof(SensoryCircuit)).Serialize(output,c);
                return output.ToString();
            }
        }
        static void StressTrendChecks(){
            TrendBatch();TrendClock();TrendScale();
            double off,a,b;
            string raw=TrendStream(4,1,false,out off);
            string slow=TrendStream(4,1,true,out a),fast=TrendStream(40,4,true,out b);
            Check(raw==slow&&slow==fast&&a>0&&NearToe(a,b),
                "Aynı bedensel değişim 4 ve 40 Hz girişte aynı tahmini veriyor. Kayıt ve kararlar değişmedi");
            foreach(TrendPattern p in Enum.GetValues(typeof(TrendPattern)))TrendSeries(p,32,503017);
        }
    }
}
