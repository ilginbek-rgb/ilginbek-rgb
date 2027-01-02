using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class IntervalItem {
            internal double Seconds;
            internal int Cue,Sign,Prior;
        }
        // Reconstruct from raw examples in reverse order. A vote survives
        // the product of all later discounts for that cell.
        static double[] TimeVotes(List<IntervalItem> items,Func<IntervalItem,double> strength){
            var v=new double[3];double remaining=1;
            for(int i=items.Count-1;i>=0;i--){
                double w=strength(items[i]);
                v[items[i].Sign+1]+=remaining*w;
                remaining*=1-.05*w;
            }
            return v;
        }
        static double[] CellVotes(List<IntervalItem> items,double gap,bool novel){
            if(!novel)return TimeVotes(items,x=>Math.Round(1000*x.Seconds)==Math.Round(1000*gap)?1:0);
            var votes=new double[3];
            double location=8*Math.Log(gap)/Math.Log(2);
            for(int i=(int)Math.Floor(location);i<=Math.Ceiling(location);i++){
                var row=TimeVotes(items,x=>Math.Max(0,1-Math.Abs(8*Math.Log(x.Seconds)/Math.Log(2)-i)));
                for(int k=0;k<3;k++)votes[k]+=row[k]*(1-Math.Abs(location-i));
            }
            return votes;
        }
        static void CheckTimeVotes(BodyDirections.Distribution p,double[] v,double count){
            var expected=v.Select(x=>(.5+count*x/v.Sum())/(1.5+count)).ToArray();
            if(!NearToe(p.Opposite,expected[0])||!NearToe(p.Still,expected[1])||!NearToe(p.Same,expected[2]))
                throw new Exception("Unmatched timing forecast");
        }
        static void IntervalClockChecks(){
            var items=new List<IntervalItem>();
            var order=new BodyOrder();var rng=new Random(731915);
            var before=new double[7];var after=new double[7];
            before[2]=before[5]=.5;after[2]=.25;
            double end=0;
            int repeat=0,nearby=0,unknown=0,previous=0;
            int sameGap=0,similarGap=0,differentSign=0;
            const int bit=1<<12;
            for(int n=0;n<250;n++){
                int cue=rng.Next(3),sign=rng.Next(3)-1;
                after[5]=.5-.25*sign;
                bool reset=n%33==0;
                if(reset)order.Interrupt();
                // Exact powers of two, nearby durations and a new range.
                double gap=(n==240?32:n%5==1?1:.5+rng.Next(96)/1024.0);
                double onset=end+gap;
                var f=order.Freeze(cue,onset);
                if(reset!=(f==null))throw new Exception("Time crossed an interruption");
                end=onset+1;
                order.Observe(cue,onset,end,f,before,after);
                if(reset){previous=sign;continue;}
                var a=TimeVotes(items,x=>x.Cue==cue?1:0);
                bool novel=!items.Any(x=>Math.Round(1000*x.Seconds)==Math.Round(1000*gap));
                var b=CellVotes(items,gap,novel);
                double mass=Math.Min(a.Sum(),b.Sum());
                if((mass>0)!=((f.IntervalComparable&bit)!=0)||f.BroadInterval!=(novel&&b.Sum()>0))
                    throw new Exception("Time support or fallback");
                if(mass>0){
                    if(novel)nearby++;else repeat++;
                    CheckTimeVotes(f.IntervalCue[12],a,mass);
                    CheckTimeVotes(f.Interval[12],b,mass);
                }else unknown++;
                var matching=items.Where(x=>x.Prior==previous).ToList();
                var joint=CellVotes(matching,gap,novel);
                if(!novel){
                    if(joint.Sum()==0)differentSign++;else sameGap++;
                }else if(joint.Sum()>0)similarGap++;
                double common=Math.Min(a.Sum(),joint.Sum());
                if((common>0)!=((f.JointComparable&bit)!=0)||f.Previous[12]!=previous)
                    throw new Exception("Sign-conditioned interval coverage");
                if(common>0){
                    CheckTimeVotes(f.JointCue[12],a,common);
                    CheckTimeVotes(f.Joint[12],joint,common);
                }
                items.Add(new IntervalItem{Seconds=gap,Cue=cue,Sign=sign,Prior=previous});
                previous=sign;
                if(order.Freeze(cue,end)!=null)throw new Exception("Used a simultaneous outcome");
            }
            Check(repeat>0&&nearby>0&&unknown>0,
                "Süre hücreleri tek tek geçmiş gözlemlerle uyuşuyor. Aynı an, eksik geçmiş ve yakın süreler ayırt ediliyor");
            Check(sameGap>0&&similarGap>0&&differentSign>0,
                "Önceki değişimle süre birlikte sınanıyor. Aynı süredeki farklı bir değişim eksik gözlemin yerini almıyor");
        }

        sealed class IntervalResult {
            internal int Before,CorrectBefore,Shown,Correct,Matched,Nearby;
            internal double Cue,Time;
            internal int Prior,CorrectPrior,JointMatched,Missing,Early,EarlyCorrect,Last;
            internal int Probability,CorrectProbability;
            internal double JointCue,Joint;
        }
        enum GapLayout { Linked, Cue, Time, Neither, Independent, Varied, Close, Novel, Reversal, LateTime, Noise10, Noise20 }
        static string IntervalReplay(GapLayout layout,int seed,int hz,int copies,IntervalResult tally,
                                     GapInteraction interaction=GapInteraction.Off){
            var c=new SensoryCircuit();var trace=new SensoryTrace();var b=Fresh();
            var rng=new Random(seed);
            var startSeed=b.Seed;var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;
            double start=0;
            int previous=1;
            const int block=160;
            for(int n=0;n<2*block;n++){
                int label=2*rng.Next(2)-1,clock=2*rng.Next(2)-1,noise=2*rng.Next(2)-1;
                bool noisy=layout==GapLayout.Noise10||layout==GapLayout.Noise20;
                bool split=noisy||layout==GapLayout.Independent||layout==GapLayout.Reversal||layout==GapLayout.LateTime||n>=block&&
                    (layout==GapLayout.Cue||layout==GapLayout.Time||layout==GapLayout.Neither);
                int timing=split?clock:label;
                int sign=n<block?label:layout==GapLayout.Time||layout==GapLayout.LateTime?clock:
                    layout==GapLayout.Neither?noise:layout==GapLayout.Reversal?-label:label;
                if(noisy&&rng.NextDouble()<(layout==GapLayout.Noise10?.10:.20))sign=-sign;
                if(interaction!=GapInteraction.Off)
                    JointSchedule(interaction,n>=block,previous,label,clock,noise,ref timing,ref sign);
                int cue=label==1?SoundCue:FaceCue;
                double seconds=timing==1?.5:2;
                if(layout==GapLayout.Varied)seconds+=rng.Next(11)*.025;
                if(layout==GapLayout.Close)seconds=timing==1?1:1.01;
                if(layout==GapLayout.Novel&&n>=block)seconds+=.025;
                int ticks=(int)Math.Round(seconds*hz);
                if(!NearToe(seconds,ticks/(double)hz))throw new Exception("Unrepresentable interval");
                b.Stress=b.Fatigue=Math.Sqrt(.5);
                for(int i=0;i<=ticks+2*hz;i++){
                    double now=start+i/(double)hz;
                    for(int j=0;j<copies;j++)trace.Sample(c,now,i==ticks?1<<cue:0,1);
                    if(i!=ticks+hz)continue;
                    var p=trace.BodyExpectation(now);
                    if(n>=block){
                        var pair=p.Coupling;var freq=pair.Frequency;var next=p.Order;
                        if(next==null||!NearToe(next.Onset,start+seconds))
                            throw new Exception("Used confirmation time instead of onset");
                        var guess=freq.Majority(12);
                        bool prior=pair.First==2&&pair.Second==5&&guess.HasValue&&freq.Initial!=null&&
                            (freq.BeyondStart&(1<<12))!=0&&next.BeyondTransition(12,guess.Value);
                        if(prior){tally.Before++;if(guess.Value==sign)tally.CorrectBefore++;}
                        bool passed=prior&&next.BeyondInterval(12,guess.Value);
                        if(passed){tally.Prior++;if(guess.Value==sign)tally.CorrectPrior++;}
                        if(passed&&next.BeyondJoint(12,guess.Value)){
                            tally.Probability++;if(guess.Value==sign)tally.CorrectProbability++;
                        }
                        if((next.IntervalComparable&(1<<12))!=0){
                            tally.Matched++;if(next.BroadInterval)tally.Nearby++;
                            tally.Cue+=next.IntervalCue[12].Loss(sign);tally.Time+=next.Interval[12].Loss(sign);
                        }
                        var message=CareReading.BodyCouplingLine(p);
                        bool joint=(next.JointComparable&(1<<12))!=0;
                        if(joint){
                            tally.JointMatched++;
                            tally.JointCue+=next.JointCue[12].Loss(sign);tally.Joint+=next.Joint[12].Loss(sign);
                        }
                        if(next.Previous[12]!=previous)throw new Exception("Current outcome leaked into predecessor");
                        bool shown=message.Contains("Yakın geçmişte");
                        if(shown!=(prior&&next.Confirms(12,guess.Value))||
                           prior&&next.BroadInterval&&!message.Contains("yakın süreler"))
                            throw new Exception("Timing evidence on panel");
                        if(passed&&!shown){
                            if(!joint)tally.Missing++;
                            if(!message.Contains(joint?"birlikte hesaba":"bir arada henüz"))
                                throw new Exception("Missing context explanation");
                        }
                        if(shown&&n<block+20){tally.Early++;if(guess.Value==sign)tally.EarlyCorrect++;}
                        if(shown&&n>=2*block-20)tally.Last++;
                        if(shown){tally.Shown++;if(guess.Value==sign)tally.Correct++;}
                    }
                    trace.Prepare(now,.7);trace.Selected(2,now,b);
                }
                int first=2*rng.Next(2)-1;
                b.Stress=Math.Sqrt(.5-.18*first);b.Fatigue=Math.Sqrt(.5-.18*first*sign);
                start+=(ticks+2*hz)/(double)hz;
                for(int j=0;j<copies;j++)trace.Outcome(c,2,start,0,1,0,b);
                previous=sign;
            }
            if(!c.Valid()||c.Affect.Episodes!=2*block||c.Affect.Tone!=0||c.Affect.Activation!=0||
               b.Seed!=startSeed||b.Mind.Intention!=intent||b.Action!=action||b.Target!=goal||c.Consequences.Any(x=>x!=0))
                throw new Exception("Timing observer changed affect or action");
            return BodyXml(c.Affect.Body);
        }

        static void IntervalChecks(){
            IntervalClockChecks();
            JointIntervalChecks();
            var a=new IntervalResult();var b=new IntervalResult();
            if(IntervalReplay(GapLayout.Cue,438190,4,1,a)!=IntervalReplay(GapLayout.Cue,438190,40,4,b)||
                a.Matched!=b.Matched||a.Shown!=b.Shown||a.Correct!=b.Correct||a.Time!=b.Time||a.Cue!=b.Cue)
                throw new Exception("Frame count changed timing evidence");
            Check(true,"4 ve 40 Hz örnekler aynı süre tahminlerini veriyor. Aynı anı dört kez okumak yeni gözlem oluşturmuyor");
            foreach(GapLayout layout in Enum.GetValues(typeof(GapLayout))){
                var r=new IntervalResult();
                int rate=layout==GapLayout.Close?100:layout==GapLayout.Novel||layout==GapLayout.Varied?40:4;
                for(int run=0;run<12;run++)IntervalReplay(layout,951102+run,rate,1,r);
                Console.WriteLine("    Interval {0} · matched {1} nearby {2} · cue {3:F6} time {4:F6} · before {5}/{6} interval {7}/{8} joint {9}/{10}",
                    layout,r.Matched,r.Nearby,r.Cue/r.Matched,r.Time/r.Matched,r.CorrectBefore,r.Before,r.CorrectPrior,r.Prior,r.Correct,r.Shown);
                if(r.Matched!=1920||r.Shown>r.Before)throw new Exception("Unmatched interval series");
                switch(layout){
                    case GapLayout.Cue: case GapLayout.Independent:
                        if(r.Cue>=r.Time||r.Shown<.9*r.Matched||r.Shown!=r.Correct)
                            throw new Exception("Lost predictive cue");
                        break;
                    case GapLayout.Time:
                        if(r.Time>=r.Cue||r.Before==0||r.Shown!=0)throw new Exception("Clock mistaken for cue");
                        break;
                    case GapLayout.Neither:
                        if(r.Shown>=r.Before/4)throw new Exception("Independent predictions");
                        break;
                    case GapLayout.Reversal: case GapLayout.LateTime:
                        if(r.Shown-r.Correct>=r.Before-r.CorrectBefore||
                           layout==GapLayout.Reversal&&r.Correct<.9*r.CorrectBefore)
                            throw new Exception("Stale cue advantage");
                        break;
                    case GapLayout.Noise10: case GapLayout.Noise20:
                        if(r.Cue>=r.Time||r.CorrectBefore==0||r.Correct<.9*r.CorrectBefore)
                            throw new Exception("Lost noisy evidence");
                        break;
                    default:
                        if(r.Before!=r.Matched||r.Shown!=0||!NearToe(r.Cue,r.Time)||
                           layout==GapLayout.Novel&&r.Nearby!=24)
                            throw new Exception("Redundant cue reported as additional evidence");
                        break;
                }
            }
            Check(true,"Süre tek başına yeterliyken duyuma fazladan pay verilmiyor. Süreler karışınca korunan duyum bağı yeniden ayrılıyor");
        }
    }
}
