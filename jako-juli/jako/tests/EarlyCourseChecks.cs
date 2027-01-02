using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void EarlyCourseClock(){
            var m=new StressCourse();
            for(int i=0;i<10;i++){
                double t=i*10;
                m.Open(0,t+.75,.6);
                m.Sample(t+1,.4);m.Sample(t+2,.5);
                if(i==0){m.Close(0,t+2);continue;}
                m.Sample(t+3,.4);
                if(i==1)m.Cancel();
                if(i==2)m.Clear();
                if(i==3)m.Sample(t+3,.5);
                if(i==4)m.Sample(t+5,.4);
                if(i==5)m.Sample(t+4,double.NaN);
                m.Close(i==6?1:0,t+(i==7?2:i==8?4:i==9?double.NaN:3));
            }
            if(m.Early.HasValue||m.Latest.HasValue)throw new Exception("Invalid prefix counted");
            m.Open(SoundCue,102.25);
            for(int k=1;k<=5;k++)m.Sample(102+k,k==2?.625:k==4?.375:.5);
            if(m.Early.HasValue||m.Latest.HasValue)throw new Exception("Before validation");
            m.Close(SoundCue,107.25);
            var early=m.Early.Value;var full=m.Latest.Value;
            string line=CareReading.CourseReport(m,107.25);
            if(early.At!=105||full.At!=107||early.Deviation!=.125||full.Deviation!=0||
                early.ConfirmedAt!=107.25||full.ConfirmedAt!=107.25||CareReading.CourseReport(m,107.2)!=""||
                !line.Contains("İlk 3")||!line.Contains("İlk 5"))throw new Exception("Two times, one result");
            m.Open(FaceCue,107.5);
            for(int k=1;k<=4;k++)m.Sample(107+k,.5);
            m.Close(FaceCue,111);
            string next=CareReading.CourseReport(m,111);
            if(m.Early.Value.Deviation!=0||m.Early.Value.At!=110||!m.Latest.Equals(full)||
                !next.Contains("İlk 3")||next.Contains("İlk 5")||CareReading.CourseReport(m,117)!="")
                throw new Exception("Stitched unrelated stress readings");
            m.Clear();
            Check(!m.Early.HasValue&&!m.Latest.HasValue&&CareReading.CourseReport(m,111)=="",
                "Üç ve beş ölçüm birbirinden bağımsız, eksik adım atlanıyor ve sonuç doğrulanmadan gösterilmiyor");
        }

        static void SameCourseForecast(StressCourse.Forecast? left,StressCourse.Forecast? right){
            if(!left.HasValue&&!right.HasValue)return;
            var a=left.Value;var b=right.Value;
            if(a.Comparable!=b.Comparable||!NearToe(a.Start,b.Start)||!NearToe(a.WithCue,b.WithCue)||
                !NearToe(a.Adaptive,b.Adaptive)||!NearToe(a.Share,b.Share)||
                !NearToe(a.StartError,b.StartError)||!NearToe(a.AdaptiveError,b.AdaptiveError))
                throw new Exception("Forecasts learned from different episodes");
        }

        // Two independent five-step fits act as references. The first
        // repeats the early deviation on all three interior steps. The
        // second only sees complete five-step records. Both include gaps
        // in wall time, but no learning step for an absent measurement.
        static void EarlyCourseHistory(){
            var actual=new ReliefHistory();var prefix=new StressCourse();var complete=new StressCourse();
            var rng=new Random(19351);int shortCount=0,comparisons=0;
            var body=new[]{.5,.5,.5,.5,.5,.5};
            for(int i=0;i<320;i++){
                int t=90*i,channel=rng.Next(2),n=2+rng.Next(4);
                double x=.375+.25*rng.NextDouble();
                double d=.04*(channel==1?1:-1)+.01*(rng.NextDouble()-.5);
                double strength=.35+.55*rng.NextDouble();
                actual.Open(channel,t,t+.25,body,strength);
                var m=actual.Course;var prior=m.Early;var full=m.Latest;
                prefix.Open(channel,t+.25,strength);complete.Open(channel,t+.25,strength);
                for(int k=1;k<=n;k++){
                    double value=k==2?x+d:k==4?x-.5*d:x;
                    m.Sample(t+k,value);m.Sample(t+k,value);
                }
                for(int k=1;k<=5;k++){
                    prefix.Sample(t+k,k==1||k==5?x:x+d);
                    complete.Sample(t+k,k==2?x+d:k==4?x-.5*d:x);
                }
                if(m.PendingEarly.HasValue&&m.Pending.HasValue)comparisons++;
                SameCourseForecast(m.PendingEarly,prefix.Pending);
                SameCourseForecast(m.Pending,complete.Pending);
                if(!m.Early.Equals(prior)||!m.Latest.Equals(full))throw new Exception("Unsettled example");
                double end=t+n+.5+(n==5&&i%2==0?45:0);
                bool valid=i%13!=0;
                actual.Observe(end,0,valid?strength*Math.Exp(-(end-t-.25)/30):0,OpposedLoad.Measure(body,body));
                if(valid&&n>=3){
                    prefix.Close(channel,t+5);
                    if(!NearToe(m.Early.Value.Deviation,d)||m.Early.Value.At!=t+3)throw new Exception("Early score");
                    if(n<5)shortCount++;
                }else if(!m.Early.Equals(prior))throw new Exception("Short or invalid episode");
                if(valid&&n==5)complete.Close(channel,t+5);
                else if(!m.Latest.Equals(full))throw new Exception("Partial data in five-step history");
            }
            Check(comparisons>170&&shortCount>100,
                "320 farklı sürede kısa ve uzun geçmişler ayrı hesapla uyuşuyor. Sonraki bekleyiş erken kanıtı zayıflatmıyor");
        }

        // Real selection and outcome plumbing on a fresh synthetic trace.
        // The channel is generic. Alter only the reporting rate and the
        // number of quiet seconds between a fifth reading and validation.
        static double EarlyCourseReplay(int hz,int repeat,bool delayed){
            var bird=Fresh();var c=new SensoryCircuit();var trace=bird.Attention.Sequence;
            var course=trace.Relief.Course;var expected=new StressCourse();
            double sum=0;int t=0;
            var start=new[]{bird.Hunger,bird.Thirst,bird.Fatigue,bird.SleepNeed,bird.Social,bird.Stress};
            int seed=bird.Seed;var decision=bird.Mind.Intention;var action=bird.Action;
            for(int i=0;i<56;i++){
                int channel=i%2==0?SoundCue:FaceCue;
                int length=i%3==0?3:delayed&&i%4!=0?12:5;
                double salience=.35+.1*(i%6);
                double w=Math.Exp(-1.0/3)*(.35+.65*salience);
                expected.Open(channel,t+2,w);
                for(int k=0;k<=(length+2)*hz;k++){
                    double at=t+k/(double)hz;
                    for(int j=0;j<repeat;j++)trace.Sample(c,at,k==hz?1<<channel:0,1);
                    if(k==2*hz){trace.Prepare(at,salience);trace.Selected(2,at,bird,start);}
                    if(k%hz!=0||k<3*hz)continue;
                    double level=k==4*hz?.5+(i%2==0?.04:-.04)+.01*(i%3):.5;
                    expected.Sample(at,level);
                    for(int j=0;j<repeat;j++)course.Sample(at,level);
                }
                t+=length+2;
                SameCourseForecast(course.PendingEarly,expected.PendingEarly);
                SameCourseForecast(course.Pending,expected.Pending);
                expected.Close(channel,t);
                for(int j=0;j<repeat;j++)trace.Outcome(c,2,t,.03,1,0,bird,OpposedLoad.Measure(start,start));
                if(!course.Early.HasValue||course.Early.Value.At!=expected.Early.Value.At)throw new Exception("Missing prefix");
                if(i>=40)sum+=Math.Abs(course.Early.Value.Before.Value.Adaptive);
            }
            if(bird.Seed!=seed||bird.Mind.Intention!=decision||bird.Action!=action||c.Affect.Episodes!=56)
                throw new Exception("Early observer changed circuit");
            return sum;
        }
        static void EarlyCourseChecks(){
            EarlyCourseClock();EarlyCourseHistory();
            double slow=EarlyCourseReplay(4,1,false),fast=EarlyCourseReplay(40,3,true);
            Check(slow>0&&NearToe(slow,fast),
                "Geç onay ve yinelenen kareler üç adımlık tahmini değiştirmiyor, yeni seçim yapılmıyor");
            foreach(PrefixPattern pattern in Enum.GetValues(typeof(PrefixPattern)))EarlyCourseSeries(pattern);
        }
    }
}
