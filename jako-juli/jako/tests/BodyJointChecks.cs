using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        enum GapInteraction {
            Off, Together, Opposite, Cue, Context, Neither, ReversedCue, Later, Shifted, Jitter
        }

        // Synthetic only. A relation between two body changes is preserved
        // or reversed depending on the interval. Independently randomizing
        // the cue and pause then separates the competing predictions.
        static void JointSchedule(GapInteraction mode,bool second,int previous,int label,int clock,int independent,
                                  ref int timing,ref int sign){
            sign=label;
            timing=previous*label*(mode==GapInteraction.Opposite?-1:1);
            if(!second){
                if(mode==GapInteraction.Later)timing=clock;
                return;
            }
            switch(mode){
                case GapInteraction.Cue: timing=clock;break;
                case GapInteraction.Context: timing=clock;sign=previous*clock;break;
                case GapInteraction.Neither: timing=clock;sign=independent;break;
                case GapInteraction.ReversedCue: timing=clock;sign=-label;break;
            }
        }

        static int NamedOutcome(BodyDirections.Distribution row,int sign){
            double probability=sign==0?row.Still:sign==1?row.Same:row.Opposite;
            return probability>.5?1:0;
        }

        // Rebuild every pair's recent evidence directly from past wins.
        // A missing or mismatched forecast may train the rows but cannot
        // score a prediction or age an earlier win.
        static void BodyJointEvidenceChecks(){
            var history=new List<int>[3,21];
            for(int c=0;c<3;c++)for(int p=0;p<21;p++)history[c,p]=new List<int>();
            var order=new BodyOrder();var rng=new Random(412058);
            var before=new double[7];var after=new double[7];
            double end=0;
            int wins=0,losses=0,ties=0,skips=0,seen=0;
            for(int n=0;n<360;n++){
                int cue=rng.Next(3);
                double onset=end+(1+rng.Next(4))*.25;
                if(n%49==0)order.Interrupt();
                var f=order.Freeze(cue,onset);
                bool skip=n%13==0||n%17==0||n%19==0;
                var submitted=n%13==0?null:n%17==0?order.Freeze((cue+1)%3,onset):
                              n%19==0?order.Freeze(cue,onset+.125):f;
                for(int i=0;i<7;i++){
                    before[i]=.5;
                    after[i]=.25*(1+rng.Next(3));
                }
                if(f!=null){
                    int p=0;
                    for(int i=1;i<7;i++)for(int j=0;j<i;j++,p++){
                        var h=history[cue,p];
                        bool known=(f.JointComparable&(1<<p))!=0;
                        double total=0;
                        for(int k=0;k<h.Count;k++)total+=h[k]*Math.Pow(.5,h.Count-1-k);
                        if(((f.Distinct&(1<<p))!=0)!=(known&&total>1.0/256))
                            throw new Exception("Stale or shared directional evidence");
                        if(!known)continue;
                        if(skip){skips++;continue;}
                        int sign=Math.Sign((after[i]-.5)*(after[j]-.5));
                        int win=NamedOutcome(f.JointCue[p],sign)-NamedOutcome(f.Joint[p],sign);
                        h.Add(win);
                        if(win>0){wins++;seen|=1<<p;}else if(win<0)losses++;else ties++;
                    }
                }
                end=onset+1;
                order.Observe(cue,onset,end,submitted,before,after);
            }
            Check(seen==(1<<21)-1&&wins>0&&losses>0&&ties>0&&skips>0,
                "21 beden çiftinde ayrı yön kanıtı geçmiş sonuçlarla uyuşuyor. Eksik veya uyuşmayan tahminler sayılmıyor");
        }
        static void JointIntervalChecks(){
            BodyJointEvidenceChecks();
            var a=new IntervalResult();var b=new IntervalResult();
            if(IntervalReplay(GapLayout.Linked,732199,4,1,a,GapInteraction.Cue)!=
               IntervalReplay(GapLayout.Linked,732199,40,4,b,GapInteraction.Cue)||
               a.JointMatched!=b.JointMatched||a.Joint!=b.Joint||a.JointCue!=b.JointCue||
               a.Shown!=b.Shown||a.Correct!=b.Correct)
                throw new Exception("Joint comparison depended on frame rate");
            Check(true,"Önceki yön ve bekleme süresi karşılaştırması 4 ve 40 Hz ile yinelenen okumalarda aynı. Kalıcı kayıt da aynı");
            foreach(GapInteraction mode in Enum.GetValues(typeof(GapInteraction))){
                if(mode==GapInteraction.Off)continue;
                var layout=mode==GapInteraction.Shifted?GapLayout.Novel:
                           mode==GapInteraction.Jitter?GapLayout.Varied:GapLayout.Linked;
                int hz=layout==GapLayout.Linked?4:40;
                var r=new IntervalResult();
                const int runs=16;
                for(int trial=0;trial<runs;trial++)
                    IntervalReplay(layout,957130+trial,hz,1,r,mode);
                Console.WriteLine("    Joint {0} · matched {1} nearby {2} missing {3} · cue {4:F6} history {5:F6} · interval {6}/{7} score {8}/{9} joint {10}/{11} first20 {12}/{13} last20 {14}",
                    mode,r.JointMatched,r.Nearby,r.Missing,r.JointCue/r.JointMatched,r.Joint/r.JointMatched,
                    r.CorrectPrior,r.Prior,r.CorrectProbability,r.Probability,r.Correct,r.Shown,r.EarlyCorrect,r.Early,r.Last);
                if(r.Matched!=runs*160||r.JointMatched>r.Matched||r.Shown>r.Probability||r.Probability>r.Prior||r.Correct>r.CorrectPrior||
                   r.Shown-r.Correct>r.Prior-r.CorrectPrior)throw new Exception("Inconsistent report totals");
                switch(mode){
                    case GapInteraction.Cue:
                        if(r.Correct!=r.Shown||r.Shown<.9*r.Matched||r.JointCue>=r.Joint)
                            throw new Exception("Lost predictive signal when timing changed");
                        break;
                    case GapInteraction.Context:
                        if(r.Prior==0||r.Shown!=0||r.JointCue<=r.Joint)
                            throw new Exception("Pause and predecessor mistaken for the cue");
                        break;
                    case GapInteraction.Neither:
                        if(r.Shown>=r.Prior/3||r.Last!=0)throw new Exception("Unrelated labels");
                        break;
                    case GapInteraction.ReversedCue:
                        if(r.Correct<.9*r.CorrectPrior||r.Shown-r.Correct>=r.Prior-r.CorrectPrior)
                            throw new Exception("New relation not learned");
                        break;
                    case GapInteraction.Later:
                        if(r.Probability<.8*r.Matched||r.Early==0||r.Last!=0||r.Shown>=r.Probability/3)
                            throw new Exception("Stale advantage over joint context");
                        break;
                    default:
                        if(r.Prior!=r.Matched||r.Shown!=0||!NearToe(r.JointCue,r.Joint)||
                           mode==GapInteraction.Shifted&&(r.Nearby==0||r.Missing==0))
                            throw new Exception("Attributed a deterministic joint schedule to the label");
                        break;
                }
            }
            Check(true,"Önceki yön ve bekleme süresi birlikte yeterliyken duyuma fazladan pay verilmiyor. Süreler karıştığında bağımsız katkı öğrenilebiliyor");
        }
    }
}
