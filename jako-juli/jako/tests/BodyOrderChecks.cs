using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Compute the probability directly from the ordered list instead
        // of using the online recurrence. Include unchanged observations.
        static void CheckOrderRow(List<int> observed,BodyDirections.Distribution row){
            double same=.5,opposite=.5,total=1.5;
            for(int i=0;i<observed.Count;i++){
                double w=Math.Pow(.95,observed.Count-1-i);
                if(observed[i]>0)same+=w;
                if(observed[i]<0)opposite+=w;
                total+=w;
            }
            if(!NearToe(row.Same,same/total)||!NearToe(row.Opposite,opposite/total)||
                !NearToe(row.Still,(total-same-opposite)/total))throw new Exception("History weight");
        }

        static void OrderClockChecks(){
            var order=new BodyOrder();
            var a=new double[7];var b=new double[7];
            a[2]=a[5]=.5;b[2]=.25;
            var rows=Enumerable.Range(0,5).Select(i=>new List<int>()).ToArray();
            int last=0;
            var rng=new Random(94612);
            for(int t=0;t<200;t++){
                int next=rng.Next(3)-1,channel=rng.Next(2);
                b[5]=.5-.25*next;
                var f=order.Freeze(channel,2*t);
                if(t==0&&f!=null)throw new Exception("Invented predecessor");
                if(t>0){
                    CheckOrderRow(rows[channel],f.Cue[12]);
                    CheckOrderRow(rows[3+last],f.History[12]);
                }
                order.Observe(channel,2*t,2*t+1,f,a,b);
                if(t>0){
                    CheckOrderRow(rows[channel],f.Cue[12]);
                    CheckOrderRow(rows[3+last],f.History[12]);
                    rows[channel].Add(next);rows[3+last].Add(next);
                }
                if(order.Freeze(channel,2*t+.95)!=null||order.Freeze(channel,2*t+1)!=null)
                    throw new Exception("Outcome during confirmation leaked into forecast");
                last=next;
            }
            var old=order.Freeze(0,400);
            order.Observe(0,400,401,old,null,b);
            if(order.Freeze(0,402)!=null)throw new Exception("Missing state joined two episodes");
            order.Observe(0,402,403,null,a,b);
            CheckOrderRow(rows[0],order.Freeze(0,404).Cue[12]);
            order.Interrupt();
            Check(order.Freeze(0,405)==null,
                "Sıra belleği işaretleri ve değişmeyen ölçümleri ayrı sayıyor, eksik örneği ve geç doğrulamayı atlıyor");
        }

        // Rebuild every closed stretch from the raw signs. -2 marks a
        // missing boundary. A stretch touching either boundary is censored.
        static int CheckRunHistory(List<int> signs,List<int> cue,BodyOrder.Forecast f){
            int end=signs.Count-1;
            if(end<0||signs[end]==-2){
                if(f!=null)throw new Exception("Invented a run across a break");
                return 0;
            }
            int last=signs[end],start=end;
            while(start>0&&signs[start-1]==last)start--;
            int age=end-start+1,finished=0,examples=0,longer=0;
            var weights=new double[3];
            for(int i=start-1;i>=0;i--){
                if(signs[i]!=last)continue;
                int right=i+1;
                while(i>0&&signs[i-1]==last)i--;
                if(i==0||signs[i-1]==-2||signs[right]==-2)continue;
                double weight=Math.Pow(.95,finished++);
                if(right-i<age)continue;
                examples++;
                if(right-i>age)longer++;
                weights[1+signs[i+age]]+=weight;
            }
            bool known=start>0&&signs[start-1]!=-2&&finished>0&&cue.Count>0;
            if(((f.RunComparable&(1<<12))!=0)!=known)throw new Exception("Run boundary");
            if(!known)return 1;
            if(f.Length[12]!=age||f.Examples[12]!=examples||f.Longer[12]!=longer||
                ((f.BackedOff&(1<<12))!=0)!=(examples==0))throw new Exception("Past run counts");
            if(examples==0){
                for(int s=-1;s<=1;s++)
                    if(!NearToe(f.Run[12].Loss(s),f.History[12].Loss(s)))throw new Exception("Unseen length");
                return 2;
            }
            var observed=new double[3];
            for(int i=0;i<cue.Count;i++)observed[cue[i]+1]+=Math.Pow(.95,cue.Count-1-i);
            double mass=Math.Min(observed.Sum(),weights.Sum());
            for(int i=0;i<2;i++){
                var w=i==0?weights:observed;
                var row=i==0?f.Run[12]:f.Matched[12];
                var actual=new[]{row.Opposite,row.Still,row.Same};
                for(int j=0;j<3;j++)
                    if(!NearToe(actual[j],(.5+mass*w[j]/w.Sum())/(1.5+mass)))throw new Exception("Run probability");
            }
            return examples==longer?3:longer==0?4:5;
        }

        static void RunClockChecks(){
            var order=new BodyOrder();
            var signs=new List<int>();var cue=new[]{new List<int>(),new List<int>()};
            var rng=new Random(714953);
            int covered=0;
            var a=new double[7];var b=new double[7];
            a[2]=a[5]=.5;b[2]=.25;
            for(int t=0;t<500;t++){
                int channel=rng.Next(2),sign=rng.Next(3)-1;
                var f=order.Freeze(channel,2*t);
                int kind=CheckRunHistory(signs,cue[channel],f);
                covered|=1<<kind;
                b[5]=.5-.25*sign;
                if(t%43==20){order.Interrupt();sign=-2;}
                else if(t%43==28){order.Observe(channel,2*t,2*t+1,f,a,null);sign=-2;}
                else order.Observe(channel,2*t,2*t+1,f,a,b);
                if(CheckRunHistory(signs,cue[channel],f)!=kind)throw new Exception("Forecast mutated");
                if(f!=null&&sign!=-2)cue[channel].Add(sign);
                signs.Add(sign);
            }
            Check(covered==63,"Dizinin başı, sonu, kesintiler ve süren örüntüler ham gözlemlerden bağımsız hesapla doğrulandı");
        }

        sealed class OrderResult {
            internal int All,Old,OldHits,PreviousShown,PreviousHits,Shown,Hits,Early,BackedOff;
            internal int AfterRun,RunHits,Unseen;
            internal double Cue,History,Transition,CueMatched;
        }

        // Training alternates in fixed runs. Test blocks use the same amounts
        // of each cue in a different order. Score before observing each body.
        static string OrderReplay(int layout,int seed,int hz,int copies,OrderResult result,int width=1,int phase=-1){
            var c=new SensoryCircuit();var trace=new SensoryTrace();var b=Fresh();
            int initial=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
            var rng=new Random(seed);
            // In the six-step schedule every run has length one and each
            // sign has two possible successors. Each ordered pair has one.
            int[] cycle={1,0,-1,1,-1,0};
            bool three=phase>=0;
            int block=three?180:160;
            var labels=Enumerable.Range(0,block).Select(i=>three?i%3-1:2*(i%2)-1);
            var shuffled=labels.OrderBy(i=>rng.Next()).ToArray();
            var other=labels.OrderBy(i=>rng.Next()).ToArray();
            for(int n=0;n<2*block;n++){
                int alternating=three?cycle[(n+phase)%6]:2*((n/width)%2)-1;
                int label=n<block||layout==0?alternating:shuffled[n-block];
                int sign=n<block||layout==0||layout==2?alternating:layout==1?label:layout==3?-label:other[n-block];
                int cue=label==1?SoundCue:label==0?NearCue:FaceCue;
                b.Stress=b.Fatigue=Math.Sqrt(.5);
                double start=3*n;
                for(int i=0;i<=3*hz;i++){
                    double now=start+i/(double)hz;
                    for(int j=0;j<copies;j++)trace.Sample(c,now,i==hz?1<<cue:0,1);
                    if(i!=2*hz)continue;
                    var p=trace.BodyExpectation(now);
                    if(n>=block){
                        var pair=p.Coupling;var freq=pair.Frequency;var next=p.Order;
                        if(next==null||(next.Comparable&(1<<12))==0)throw new Exception("Missing transition");
                        result.Cue+=next.Cue[12].Loss(sign);result.History+=next.History[12].Loss(sign);
                        if((next.TransitionComparable&(1<<12))==0)throw new Exception("Missing second comparison");
                        if((next.UnseenTransition&(1<<12))!=0)result.Unseen++;
                        result.Transition+=next.Transition[12].Loss(sign);
                        result.CueMatched+=next.TransitionCue[12].Loss(sign);
                        result.All++;
                        var guess=freq.Majority(12);
                        bool prior=pair.First==2&&pair.Second==5&&guess.HasValue&&freq.Initial!=null&&
                            (freq.BeyondStart&(1<<12))!=0;
                        if(prior){
                            result.Old++;if(guess.Value==sign)result.OldHits++;
                        }
                        if(prior&&next.BeyondPrevious(12,guess.Value)){
                            result.PreviousShown++;if(guess.Value==sign)result.PreviousHits++;
                        }
                        if((next.BackedOff&(1<<12))!=0)result.BackedOff++;
                        if(prior&&next.BeyondRun(12,guess.Value)){
                            result.AfterRun++;if(guess.Value==sign)result.RunHits++;
                        }
                        if(!three&&layout==0&&((next.RunComparable&(1<<12))==0||next.Examples[12]==0||
                            !NearToe(next.Run[12].Loss(sign),next.Matched[12].Loss(sign))))
                            throw new Exception("Predictable block scored as new information");
                        var text=CareReading.BodyCouplingLine(p);
                        if(prior&&text.Contains("bu uzunluğa ulaşan")!=(next.Examples[12]>0))
                            throw new Exception("Wrong history in panel");
                        if(three&&layout==0&&(next.Length[12]!=1||next.Longer[12]!=0||
                            !NearToe(next.Transition[12].Loss(sign),next.TransitionCue[12].Loss(sign))))
                            throw new Exception("A unique successor was treated as new evidence");
                        if(!three&&layout==0){
                            long age=(n-1)%width+1;
                            string direction=alternating*(n%width==0?-1:1)>0?"aynı yönde":"zıt yönlerde";
                            if(!text.Contains("son "+age+" gözlemde ikisi "+direction)||
                                next.Longer[12]!=(age==width?0:next.Examples[12]))throw new Exception("Wrong past direction");
                        }
                        bool shown=text.Contains("Yakın geçmişte");
                        if(shown!=(prior&&next.Confirms(12,guess.Value)))throw new Exception("Panel mismatch");
                        if(shown){
                            result.Shown++;if(guess.Value==sign)result.Hits++;
                            if(n<block+20)result.Early++;
                        }
                    }
                    trace.Prepare(now,.7);trace.Selected(2,now,b);
                }
                int first=2*rng.Next(2)-1;
                b.Stress=Math.Sqrt(.5-.18*first);b.Fatigue=Math.Sqrt(.5-.18*first*sign);
                for(int j=0;j<copies;j++)trace.Outcome(c,2,start+3,0,1,0,b);
            }
            if(!c.Valid()||c.Affect.Episodes!=2*block||c.Affect.Tone!=0||c.Affect.Activation!=0||
                b.Seed!=initial||b.Mind.Intention!=decision||b.Action!=action||b.Target!=goal||c.Consequences.Any(x=>x!=0))
                throw new Exception("Order comparison changed existing state");
            string xml=BodyXml(c.Affect.Body);
            trace.Clear();
            double restart=6*block+1;
            trace.Sample(c,restart,0,1);trace.Sample(c,restart+.2,1<<SoundCue,1);trace.Sample(c,restart+.4,0,1);
            if(trace.BodyExpectation(restart+.4).Order!=null||BodyXml(c.Affect.Body)!=xml)
                throw new Exception("Session history crossed a break");
            return xml;
        }

        static void BodyRunChecks(){
            RunClockChecks();
            var slow=new OrderResult();var fast=new OrderResult();
            if(OrderReplay(1,715180,4,1,slow,4)!=OrderReplay(1,715180,40,4,fast,4)||
                slow.Hits!=fast.Hits||slow.Shown!=fast.Shown||slow.BackedOff!=fast.BackedOff)
                throw new Exception("Frame count changed run evidence");
            foreach(int width in new[]{2,4,8})for(int layout=0;layout<5;layout++){
                var r=new OrderResult();
                for(int run=0;run<8;run++)OrderReplay(layout,715200+run,4,1,r,width);
                Console.WriteLine("    Runs {0} layout {1} n {2} previous {3}/{4} after {5}/{6} unseen {7}",
                    width,layout,r.All,r.PreviousHits,r.PreviousShown,r.Hits,r.Shown,r.BackedOff);
                if(r.All!=1280||r.Shown>r.PreviousShown)throw new Exception("Run sample count");
                if(layout==0&&(r.PreviousShown!=r.All||r.Shown!=0||r.BackedOff!=0))
                    throw new Exception("Predictable runs were assigned to the cue");
                if(layout==1&&(r.Shown<.8*r.All||r.Hits!=r.Shown))throw new Exception("Lost cue transfer");
                if(layout==2&&r.Shown!=0)throw new Exception("Body still follows blocks");
                if(layout==3&&(r.Shown<.4*r.All||r.Shown-r.Hits>=r.PreviousShown-r.PreviousHits))
                    throw new Exception("Reversed cues");
                if(layout==4&&r.Shown>=r.All/20)throw new Exception("Independent shuffles");
            }
            Check(true,"İki, dört ve sekizli dizilerde duyumun katkısı sıra bilgisinden ayrı izleniyor");
        }

        static void BodyOrderChecks(){
            IntervalChecks();
            TransitionChecks();
            BodyRunChecks();
            OrderClockChecks();
            var slow=new OrderResult();var fast=new OrderResult();
            if(OrderReplay(1,159146,4,1,slow)!=OrderReplay(1,159146,40,4,fast)||
                slow.Hits!=fast.Hits||slow.Shown!=fast.Shown||slow.Cue!=fast.Cue||slow.History!=fast.History)
                throw new Exception("Display rate or repeated sample changed the result");
            Check(true,"4 ve 40 Hz ölçümde ve dört tekrarda sıra karşılaştırması ve kayıtlı beden belleği aynı");
            for(int layout=0;layout<5;layout++){
                var r=new OrderResult();
                for(int run=0;run<16;run++)OrderReplay(layout,159500+run,4,1,r);
                Console.WriteLine("    Order {0} · n {1} cue {2:F7} previous {3:F7} before {4}/{5} after {6}/{7} first20 {8}",
                    layout,r.All,r.Cue/r.All,r.History/r.All,r.OldHits,r.Old,r.Hits,r.Shown,r.Early);
                if(r.All!=2560||r.Shown>r.Old)throw new Exception("Sample count");
                switch(layout){
                    case 0:
                        Check(NearToe(r.Cue,r.History)&&r.Old==r.All&&r.Shown==0,
                            "Kusursuz sırayla açıklanabilen değişim duyuma özgü sayılmıyor");
                        break;
                    case 1:
                        Check(r.Cue<r.History&&r.Shown>.9*r.All&&r.Hits==r.Shown&&r.Early<320,
                            "Duyumla bağ korunup sıra karışınca karşılaştırma zamanla ayrım yapıyor");
                        break;
                    case 2:
                        Check(r.Old>0&&r.History<r.Cue&&r.Shown==0,
                            "Duyumlar karışıp bedensel değişim sırayı izleyince sıklık iddiası geri çekiliyor");
                        break;
                    case 3:
                        Check(r.OldHits<r.Old&&r.Cue<r.History&&r.Early==0&&r.Shown>r.All/2&&r.Hits==r.Shown,
                            "Bağ tersine dönünce ilk 20 gözlemde ek sıklık iddiası yok, yeni yönde destek oluşabiliyor");
                        break;
                    default:
                        Check(r.Shown<r.Old/10&&r.Shown<r.All/100,
                            "İki bağımsız karıştırmada yanlış sıklık çıkarımları azalıyor");
                        break;
                }
            }
        }
    }
}
