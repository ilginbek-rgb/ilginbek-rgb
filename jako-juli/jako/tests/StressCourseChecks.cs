using System;
using System.IO;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void CourseTicks(StressCourse course,int index,int t,double x,double change,double credit){
            course.Open(index,t+.4,credit);
            for(int i=1;i<=5;i++)course.Sample(t+i,i==1||i==5?x:x+change);
            course.Close(index,t+5.25);
        }

        // Recompute from all earlier observations. Solve the normal
        // equations for (constant, initial level, indicator) directly.
        static void CourseBatch(){
            const int length=192;
            var trace=new StressCourse();var rng=new Random(41231);
            var x=new double[length];var y=new double[length];var weights=new double[length];
            var cue=new int[length];var forecasts=new StressCourse.Forecast?[length];
            int matches=0;
            for(int n=0;n<length;n++){
                cue[n]=rng.Next(3);x[n]=.2+.6*rng.NextDouble();
                y[n]=.08*(rng.NextDouble()-.5)+.07*(cue[n]-1)+.1*(x[n]-.5);
                weights[n]=.1+.85*rng.NextDouble();
                int t=7*n;
                trace.Open(cue[n],t+.7,weights[n]);trace.Sample(t+1,x[n]);
                var frozen=trace.Pending;
                forecasts[n]=frozen;
                if(frozen.HasValue&&frozen.Value.Comparable){
                    double total=0,sx=0,sy=0,xx=0,xy=0,sz=0,xz=0,zy=0;
                    double mass=0,cross=0,power=0,baseLoss=0,adaptiveLoss=0;
                    for(int i=0;i<n;i++){
                        double w=weights[i]*Math.Pow(.97,n-i-1);
                        total+=w;sx+=w*x[i];sy+=w*y[i];xx+=w*x[i]*x[i];xy+=w*x[i]*y[i];
                        if(cue[n]!=cue[i])continue;
                        sz+=w;xz+=w*x[i];zy+=w*y[i];
                        if(!forecasts[i].HasValue)continue;
                        var old=forecasts[i].Value;
                        double d=old.WithCue-old.Start,r=y[i]-old.Start,e=y[i]-old.Adaptive;
                        mass+=w;cross+=w*d*r;power+=w*d*d;baseLoss+=w*r*r;adaptiveLoss+=w*e*e;
                    }
                    double denom=total*xx-sx*sx;
                    double baseline=((xx*sy-sx*xy)+(total*xy-sx*sy)*x[n])/denom;
                    double zz=sz+1;
                    double det=total*(xx*zz-xz*xz)-sx*(sx*zz-sz*xz)+sz*(sx*xz-sz*xx);
                    double a=(sy*(xx*zz-xz*xz)-sx*(xy*zz-zy*xz)+sz*(xy*xz-zy*xx))/det;
                    double b=(total*(xy*zz-zy*xz)-sy*(sx*zz-sz*xz)+sz*(sx*zy-sz*xy))/det;
                    double c=(total*(xx*zy-xy*xz)-sx*(sx*zy-sz*xy)+sy*(sx*xz-sz*xx))/det;
                    double share=Life.Unit(cross/(power+1e-12*mass));
                    var p=frozen.Value;
                    if(!NearToe(p.Start,baseline)||!NearToe(p.WithCue,a+b*x[n]+c)||!NearToe(p.Share,share)||
                        !NearToe(p.Adaptive,baseline+share*(a+b*x[n]+c-baseline))||
                        !NearToe(p.StartError,Math.Sqrt(baseLoss/mass))||!NearToe(p.AdaptiveError,Math.Sqrt(adaptiveLoss/mass)))
                        throw new Exception("Stress course differs from weighted batch fit");
                    matches++;
                }
                for(int k=2;k<5;k++)trace.Sample(t+k,x[n]+y[n]);
                trace.Sample(t+5,x[n]);
                if(!trace.Pending.Equals(frozen))throw new Exception("Result leaked into forecast");
                trace.Close(cue[n],t+6);
                var r0=trace.Latest.Value;
                if(r0.At!=t+5||!r0.Before.Equals(frozen)||!NearToe(r0.Deviation,y[n])||trace.Pending.HasValue)
                    throw new Exception("Stress course recorded at wrong time");
            }
            Check(matches>130,"Beş ölçümlük stres tahminleri 192 örnekte geçmiş verilerle çözülen bağımsız denklemle uyuşuyor");
        }

        static void CourseClock(){
            var trace=new StressCourse();
            for(int n=0;n<96;n++){
                CourseTicks(trace,n%2,7*n,n%2==0?.25:.75,.02,1);
                if(trace.Latest.Value.Before.HasValue)throw new Exception("Cue duplicated initial stress");
            }
            trace.Clear();
            for(int i=0;i<32;i++)CourseTicks(trace,i%2,i*7,.4,i%2==0?.08:-.08,1);
            if(!trace.Latest.Value.Before.Value.Comparable)throw new Exception("Constant level lost cue effect");
            var settled=trace.Latest;
            StressCourse.Forecast? prior=null;
            for(int n=0;n<7;n++){
                int t=300+10*n;
                trace.Open(0,t+.2);trace.Sample(t+1,.4);
                if(!trace.Pending.HasValue||n>0&&!trace.Pending.Equals(prior))throw new Exception("Extra update");
                prior=trace.Pending;
                for(int k=2;k<=5;k++){
                    if(n==0&&k==3)continue;
                    trace.Sample(t+k,n==1&&k==2?double.NaN:.4);
                    if(n==2&&k==4)trace.Sample(t+k,.7);
                    if(n==3&&k==2)trace.Sample(t+1,.4);
                }
                if(n==4)trace.Cancel();
                trace.Close(n==5?1:0,n==6?t+4:t+6);
                if(!trace.Latest.Equals(settled)||trace.Pending.HasValue)throw new Exception("Learned a broken course");
            }
            CourseTicks(trace,0,390,.4,.06,0);
            if(!trace.Latest.Equals(settled))throw new Exception("Zero-weight course");
            trace.Clear();trace.Open(0,400.5);
            for(int i=1;i<=5;i++)trace.Sample(400+i,i*.125);
            trace.Close(0,420);
            var reading=trace.Latest.Value;
            Check(!reading.Before.HasValue&&reading.At==405&&NearToe(reading.Deviation,0)&&
                CareReading.CourseLine(reading,420)==""&&CareReading.CourseLine(reading,404)=="",
                "Çakışan başlangıç, eksik adım ve geç sonuç yeni stres bilgisi gibi görünmüyor");
        }

        // Same initial state and five body steps. Sampling the separate
        // fixture once a quarter second must not add training cases.
        static void CourseBodyClock(){
            var one=Fresh();var many=Fresh();var batch=Fresh();var plain=Fresh();
            var start=new[]{one.Hunger,one.Thirst,one.Fatigue,one.SleepNeed,one.Social,one.Stress};
            foreach(var bird in new[]{one,many,batch,plain}){
                Life.Advance(bird,.25);
                if(bird!=plain)bird.Attention.Sequence.Relief.Open(SoundCue,0,bird.ObservationTime,start);
            }
            double middle=0,first=0,second=0,fourth=0;
            for(int i=1;i<=5;i++){
                Life.Advance(one,1);
                if(i==1)first=one.Stress;
                else if(i!=5)middle+=one.Stress;
                if(i==2)second=one.Stress;
                if(i==4)fourth=one.Stress;
            }
            for(int i=0;i<20;i++)Life.Advance(many,.25);
            Life.Advance(batch,5);Life.Advance(plain,5);
            var end=new[]{one.Hunger,one.Thirst,one.Fatigue,one.SleepNeed,one.Social,one.Stress};
            var change=OpposedLoad.Measure(start,end).Value;
            foreach(var bird in new[]{one,many,batch}){
                var h=bird.Attention.Sequence.Relief;
                h.Observe(bird.ObservationTime,change.Down-change.Up,1,change);
                var r=h.Course.Latest.Value;
                var trend=h.Course.Trend.Value;
                if(r.At!=5||r.Deviation!=middle/3-.5*(first+one.Stress)||bird.Stress!=plain.Stress||
                    trend.FirstChange!=second-first||trend.LastChange!=one.Stress-fourth||trend.Before.HasValue||
                    bird.Water!=plain.Water||bird.Energy!=plain.Energy||bird.Seed!=plain.Seed||
                    bird.Action!=plain.Action||bird.Mind.Intention!=plain.Mind.Intention)
                    throw new Exception("Stress sampling changed body or clock");
                h.Open(FaceCue,5.1,5.5,end);
                for(int t=6;t<=10;t++)h.Course.Sample(t,.45);
                h.Observe(10,0,1,OpposedLoad.Measure(end,end));
                if(h.Course.Latest.Value.At!=5||!trend.Equals(h.Course.Trend.Value))
                    throw new Exception("Overlapping input was scored");
            }
            Check(!plain.Attention.Sequence.Relief.Course.Latest.HasValue,
                "Beş beden adımı tek seferde veya kesirli ilerleyince aynı ölçüm çıkıyor. Enerji, su ve stres değişmiyor");
        }

        static string CourseReplay(int hz,int copies,bool enabled,out double sum){
            var bird=Fresh();var c=new SensoryCircuit();var trace=bird.Attention.Sequence;
            var course=trace.Relief.Course;
            int seed=bird.Seed;var decision=bird.Mind.Intention;var action=bird.Action;var goal=bird.Target;
            sum=0;
            for(int n=0;n<64;n++){
                int t=7*n,index=n%2==0?SoundCue:FaceCue;
                bird.Stress=.4;
                var start=new[]{bird.Hunger,bird.Thirst,bird.Fatigue,bird.SleepNeed,bird.Social,bird.Stress};
                for(int i=0;i<=7*hz;i++){
                    double now=t+i/(double)hz;
                    for(int j=0;j<copies;j++)trace.Sample(c,now,i==hz?1<<index:0,1);
                    if(i==2*hz){trace.Prepare(now,.7);trace.Selected(2,now,bird,start);}
                    if(i>=3*hz&&i%hz==0&&enabled){
                        double level=i==3*hz||i==7*hz?.4:index==SoundCue?.46:.34;
                        for(int j=0;j<copies;j++)course.Sample(now,level);
                    }
                }
                for(int j=0;j<copies;j++)trace.Outcome(c,2,t+7,.03,1,0,bird,OpposedLoad.Measure(start,start));
                if(course.Latest.HasValue!=enabled)throw new Exception("Missing complete course");
                if(!enabled)continue;
                var r=course.Latest.Value;
                if(r.At!=t+7||!NearToe(r.Deviation,index==SoundCue?.06:-.06))throw new Exception("Wrong stress samples");
                if(n<48)continue;
                string line=CareReading.CourseLine(r,t+7);
                if(!r.Before.Value.Comparable||!line.Contains("önceki tahmin")||line!=CareReading.CourseLine(r,t+7))
                    throw new Exception("Missing or mutable course display");
                sum+=Math.Abs(r.Before.Value.Adaptive-r.Deviation);
            }
            if(!c.Valid()||c.Affect.Episodes!=64||bird.Seed!=seed||bird.Mind.Intention!=decision||bird.Action!=action||
                bird.Target!=goal||c.Affect.Tone!=0||c.Affect.Activation!=0)
                throw new Exception("Observer changed drive, action or outcome");
            trace.Clear();
            if(course.Latest.HasValue||course.Pending.HasValue)throw new Exception("Stale course");
            using(var output=new StringWriter()){
                new XmlSerializer(typeof(SensoryCircuit)).Serialize(output,c);
                return output.ToString();
            }
        }

        enum CourseMode { Transfer, Reversal, Start, Independent, Vanish }
        static void CourseSeries(CourseMode mode){
            double start=0,local=0,fitted=0,early=0,late=0;int wins=0;
            for(int run=0;run<32;run++){
                var rng=new Random(71017+run*113);var trace=new StressCourse();
                double extra=0;
                for(int i=0;i<256;i++){
                    int cue=rng.Next(2);
                    bool test=i>=128;
                    bool high=(rng.Next(4)>0)==(cue==1);
                    double x=.5+(high?1:-1)*(test?.18:.09);
                    double offset=cue==1?.04:-.04;
                    if(mode==CourseMode.Reversal&&test)offset=-offset;
                    if(mode==CourseMode.Start||mode==CourseMode.Vanish&&test)offset=0;
                    if(mode==CourseMode.Independent)offset=rng.Next(2)==0?.04:-.04;
                    double change=.16*(x-.5)+offset+.024*(rng.NextDouble()-.5);
                    CourseTicks(trace,cue,7*i,x,change,.8);
                    if(!test)continue;
                    var r=trace.Latest.Value;
                    var p=r.Before.Value;
                    if(!p.Comparable)throw new Exception("Missing prior errors");
                    double a=Math.Pow(change-p.Start,2),b=Math.Pow(change-p.WithCue,2),c=Math.Pow(change-p.Adaptive,2);
                    start+=a;local+=b;fitted+=c;extra+=c-a;
                    if(i<136)early+=c-a;
                    if(i>=192)late+=c-a;
                }
                if(extra<0)wins++;
            }
            Console.WriteLine("    Stress {0} baseline {1:F9} cue {2:F9} adaptive {3:F9} wins {4} first {5:F9} last {6:F9}",
                mode,start/4096,local/4096,fitted/4096,wins,early/256,late/2048);
            if(mode==CourseMode.Transfer)
                Check(wins==32&&fitted<.2*start,"Aynı ilişki yeni başlangıç düzeylerine taşındığında tahmin hatası düşüyor");
            if(mode==CourseMode.Reversal)
                Check(early>0&&late<0,"Duyumla bağlantı tersine dönünce eski beklenti önce hatayı artırıyor, yeni örneklerle düzeliyor");
            if(mode==CourseMode.Independent||mode==CourseMode.Start)
                Check(wins<16&&Math.Abs(fitted-start)<.03*start,"Bağımsız karşılaştırmada duyumun sürekli yararı yok · "+mode);
            if(mode==CourseMode.Vanish)
                Check(early>0&&fitted>start&&fitted<local,"Bağlantı kaybolunca alışılmış ipucunun maliyeti azalıyor ama tamamen silinmiyor");
        }
        static void StressCourseChecks(){
            CourseBatch();CourseClock();CourseBodyClock();
            double off,a,b;
            var baseline=CourseReplay(4,1,false,out off);
            var slow=CourseReplay(4,1,true,out a);var repeated=CourseReplay(40,4,true,out b);
            Check(a>0&&a<.3&&NearToe(a,b)&&baseline==slow&&slow==repeated,
                "4 ve 40 Hz, yinelenen duyum ve beden ölçümleri aynı stres tahminini veriyor. Kayıtlı bellek ve kararlar değişmedi");
            foreach(CourseMode mode in Enum.GetValues(typeof(CourseMode)))CourseSeries(mode);
        }
    }
}
