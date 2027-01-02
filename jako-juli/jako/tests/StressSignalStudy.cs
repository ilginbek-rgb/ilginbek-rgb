using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        enum SignalPattern { Stable, Reversed, Lost, Independent }
        // Detached numerical sequence using the body's current stress
        // equation with trust .25 and illness zero. Both source labels
        // produce exactly the same early readings at a given level.
        static double SignalStep(double level,double peak){
            return level+(.29-level)*.00008+.003*Math.Max(0,peak-.65)*(1-level);
        }
        static StressCourse.Forecast? SignalSequence(StressCourse m,int t,double x,
            double peak,bool word,bool follow,double weight){
            var window=new StressWindow();
            double rise=.003*(peak-.65)*(1-x);
            window.Step(t+2,(.29-x)*.00008,rise,word ? .4 : peak,word ? peak : .4);
            double second=SignalStep(x,peak);
            m.Open(SoundCue,t+.1,weight);
            m.Sample(t+1,x);m.Sample(t+2,second,window.SignedRise(t+2),window.Peak(t+2));
            var before=m.PendingSignal;
            double third=SignalStep(second,0),fourth=SignalStep(third,0);
            m.Sample(t+3,third);m.Sample(t+4,fourth);
            m.Sample(t+5,SignalStep(fourth,follow ? .9 : 0));m.Close(SoundCue,t+5.25);
            if(!before.Equals(m.Trend.Value.Signal))throw new Exception("Signal forecast changed at confirmation");
            return before;
        }

        static void SignalSeries(SignalPattern pattern){
            const int train=240,test=120,runs=32;
            int wins=0,count=0;
            double level=0,withSource=0,blend=0,control=0,early=0,late=0;
            for(int run=0;run<runs;run++){
                var m=new StressCourse();var shuffled=new StressCourse();
                var rng=new Random(301002+run);var mix=new Random(451002+run);
                var word=new bool[train+test];var again=new bool[word.Length];
                for(int i=0;i<word.Length;i++){
                    word[i]=rng.Next(2)==0;
                    bool likely=word[i]^(pattern==SignalPattern.Reversed&&i>=train);
                    double p=pattern==SignalPattern.Independent||pattern==SignalPattern.Lost&&i>=train
                        ? .5 : likely ? .8 : .2;
                    again[i]=rng.NextDouble()<p;
                }
                // Shuffle only the assigned source at fixed starting
                // stress, first rise and phase. All five levels stay put.
                var perm=(bool[])word.Clone();
                foreach(int start in new[]{0,train})for(int g=0;g<6;g++){
                    var ix=Enumerable.Range(start,start==0?train:test).Where(i=>i%6==g).ToArray();
                    for(int j=ix.Length-1;j>0;j--){
                        int a=ix[j],b=ix[mix.Next(j+1)];
                        bool value=perm[a];perm[a]=perm[b];perm[b]=value;
                    }
                }
                double gain=0;
                for(int i=0;i<word.Length;i++){
                    double x=(i%2==0 ? .36 : .54)+(i>=train ? .02 : 0),peak=.73+.1*(i%3);
                    var p=SignalSequence(m,8*i,x,peak,word[i],again[i],.8);
                    var q=SignalSequence(shuffled,8*i,x,peak,perm[i],again[i],.8);
                    if(i<train)continue;
                    if(!p.HasValue||!q.HasValue||!p.Value.Comparable||!q.Value.Comparable||
                        !NearToe(p.Value.Start,q.Value.Start))throw new Exception("Unmatched auditory series");
                    double y=m.Trend.Value.LastChange;
                    if(y!=shuffled.Trend.Value.LastChange)throw new Exception("Level changed after shuffling");
                    double a=Math.Pow((y-p.Value.Start)/TrendUnit,2);
                    double b=Math.Pow((y-p.Value.WithCue)/TrendUnit,2);
                    double c=Math.Pow((y-p.Value.Adaptive)/TrendUnit,2);
                    double d=Math.Pow((y-q.Value.Adaptive)/TrendUnit,2);
                    level+=a;withSource+=b;blend+=c;control+=d;gain+=a-c;count++;
                    if(i<train+12)early+=c-a;
                    if(i>=train+test/2)late+=c-a;
                }
                if(gain>0)wins++;
            }
            Console.WriteLine("    Signal {0} n {1} body {2:F7} source {3:F7} adaptive {4:F7} shuffle {5:F7} wins {6} first {7:F7} late {8:F7}",
                pattern,count,level/count,withSource/count,blend/count,control/count,wins,early/(12*runs),late/(60*runs));
            if(pattern==SignalPattern.Stable&&!(blend<.85*level&&wins>=28&&blend<control))
                throw new Exception("Missed a stable auditory predictor");
            if(pattern==SignalPattern.Reversed&&!(early>0&&late<0))
                throw new Exception("No transition after source reversal");
            if(pattern==SignalPattern.Lost&&!(early>0&&Math.Abs(late)<5*early&&blend<withSource))
                throw new Exception("Persistent forecasting penalty after loss");
            if(pattern==SignalPattern.Independent&&!(Math.Abs(blend-level)<.02*level))
                throw new Exception("Large difference on independent sounds");
            Check(count==test*runs&&control>0,pattern+" · Kaynağın sırası değiştiğinde beş stres ölçümü korunuyor");
        }

        static void SignalEligibility(){
            var m=new StressCourse();
            for(int i=0;i<96;i++)
                SignalSequence(m,8*i,.3+.05*(i%3),.75+.1*(i%5)/2,i%2==0,i%2==0,.8);
            var before=SignalSequence(m,800,.35,.85,true,true,.8);
            if(!before.HasValue||!before.Value.Comparable)throw new Exception("Unsupported control");
            var copy=new StressCourse();
            for(int i=0;i<96;i++)
                SignalSequence(copy,8*i,.3+.05*(i%3),.75+.1*(i%5)/2,i%2==0,i%2==0,.8);
            for(int i=0;i<240;i++){
                int t=800+8*i;
                copy.Open(SoundCue,t+.1);copy.Sample(t+1,.35);
                // Zero includes ties and quiet. Invalid values and conflicting
                // duplicate sources must not age this channel either.
                double rise=i%4==0?0:i%4==1?double.NaN:i%4==2?2:.00039;
                copy.Sample(t+2,.35039,rise);
                if(i%4==3)copy.Sample(t+2,.35039,-rise);
                copy.Sample(t+3,.35);copy.Sample(t+4,.35);copy.Sample(t+5,.37);
                copy.Close(SoundCue,t+5);
                if(copy.Trend.Value.Signal.HasValue)throw new Exception("Spurious source comparison");
            }
            Check(before.Equals(SignalSequence(copy,2800,.35,.85,true,true,.8)),
                "İşitsel kaynak ayrılamadığında eski tahminin ağırlığı ve hatası korunuyor");
        }

        static void SignalBodyClock(bool word){
            var b=Fresh();var plain=Fresh();
            var m=b.Attention.Sequence.Relief.Course;
            for(int i=0;i<120;i++){
                double x=.3+.05*(i%3);
                SignalSequence(m,8*i,x,i%4<2 ? .8 : 1,i%2==0,i%2==0,.8);
            }
            foreach(var bird in new[]{b,plain}){
                bird.Time=1000;bird.Action=Act.Bakiniyor;bird.Trust=.25;
                Life.Advance(bird,.25);
                if(bird==b)m.Open(SoundCue,bird.ObservationTime);
                Life.Advance(bird,.75);
                if(word){
                    var scene=bird.Attention.Language;
                    scene.Recognized(bird,scene.Begin(bird,"study"),new System.Collections.Generic.List<HeardWord>{Symbol('x')});
                }else bird.Attention.Hear(bird,new Motif(),bird.Time);
                Life.Advance(bird,1);
                if(!(bird.RecentStress.SignedRise(1002)*(word?-1:1)>0)||bird.RecentStress.Peak(1002)!=1)
                    throw new Exception("Missing auditory rise");
                Life.Advance(bird,3);
            }
            m.Close(SoundCue,1005);
            var prior=m.Trend.Value.Signal;
            var text=CareReading.CourseReport(m,1005);
            if(!prior.HasValue||!prior.Value.Comparable||(prior.Value.WithCue-prior.Value.Start)*(word?1:-1)<=0||
                !m.Trend.Value.Peak.HasValue||!m.Trend.Value.Peak.Value.Source.HasValue||
                !text.Contains("benzer düzeylerle birlikte")||text!=CareReading.CourseReport(m,1005)||CareReading.CourseReport(m,1030)!=""||
                b.Stress!=plain.Stress||b.Water!=plain.Water||b.Energy!=plain.Energy||b.Seed!=plain.Seed||
                b.Action!=plain.Action||b.Target!=plain.Target||b.Mind.Intention!=plain.Mind.Intention)
                throw new Exception("Signal observer changed the body, clock or decisions");
            m.Clear();
            Check(!SignalSequence(m,1050,.4,.84,true,true,.8).HasValue,
                (word?"Sözcük yeniliği":"Ses örüntüsü")+" gözlemciye ulaşıyor. Stres, enerji, su ve kararlar değişmiyor, geçici bellek temizleniyor");
        }

        static void StressSignalChecks(){
            SignalReference();SignalBoundaries();SignalEligibility();SignalBodyClock(false);SignalBodyClock(true);
            foreach(SignalPattern p in Enum.GetValues(typeof(SignalPattern)))SignalSeries(p);
        }
    }
}
