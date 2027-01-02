using System;
using System.Collections.Generic;

namespace Tunek
{
    // Session-local comparisons for the observation panel. Score each
    // competing pair on the same later outcomes. No access to actions.
    internal sealed class BodyOrder
    {
        const int Pairs=BodyCoupling.Pairs;
        struct Row {
            internal double Same,Opposite,Total;
            internal void Add(int sign){
                const double keep=BodyDirections.Keep;
                Same=keep*Same+(sign>0?1:0);
                Opposite=keep*Opposite+(sign<0?1:0);
                Total=keep*Total+1;
            }
            internal BodyDirections.Distribution Estimate(){
                return new BodyDirections.Distribution(Same,Opposite,Total);
            }
            internal BodyDirections.Distribution AtMass(double mass){
                return new BodyDirections.Distribution(mass*(Same/Total),mass*(Opposite/Total),mass);
            }
        }

        // A run consists of consecutive completed episodes with the same
        // joint sign. Only an observed switch can establish either edge.
        // Keep weighted exits by length, never the episodes themselves.
        sealed class Exits {
            sealed class Bin {internal double Same,Opposite,Total;internal long Count;}
            readonly Dictionary<long,Bin> bins=new Dictionary<long,Bin>();
            internal void End(long length,int next){
                foreach(var b in bins.Values){
                    b.Same*=BodyDirections.Keep;
                    b.Opposite*=BodyDirections.Keep;
                    b.Total*=BodyDirections.Keep;
                }
                Bin row;
                if(!bins.TryGetValue(length,out row))bins.Add(length,row=new Bin());
                if(next>0)row.Same++;
                if(next<0)row.Opposite++;
                row.Total++;row.Count++;
            }
            internal Row After(long length,int prior,out long examples,out long longer){
                var row=new Row();
                examples=longer=0;
                foreach(var item in bins){
                    if(item.Key<length)continue;
                    var b=item.Value;
                    examples+=b.Count;
                    if(item.Key>length)longer+=b.Count;
                    // A longer completed run continued at this age. An
                    // equally long one ended with the recorded replacement.
                    row.Same+=item.Key==length?b.Same:prior>0?b.Total:0;
                    row.Opposite+=item.Key==length?b.Opposite:prior<0?b.Total:0;
                    row.Total+=b.Total;
                }
                return row;
            }
        }
        readonly Row[,] byCue=new Row[SensoryCircuit.Channels,Pairs],byPrior=new Row[3,Pairs];
        // The last two completed changes can predict the next one even
        // when all runs have length one. Count both alternatives only on
        // episodes with both predecessors. Stillness is a third outcome.
        readonly Row[,] byTransition=new Row[9,Pairs],lastOfTwo=new Row[3,Pairs];
        readonly Row[,] withTwo=new Row[SensoryCircuit.Channels,Pairs];
        readonly PairedForecastScore[,] transitionScores=new PairedForecastScore[SensoryCircuit.Channels,Pairs];
        readonly PairedForecastScore[,] scores=new PairedForecastScore[SensoryCircuit.Channels,Pairs];
        readonly PairedForecastScore[,] runScores=new PairedForecastScore[SensoryCircuit.Channels,Pairs];
        readonly Exits[,] exits=new Exits[3,Pairs];
        readonly long[] lengths=new long[Pairs];
        int[] older,previous;
        double completed;
        int Transition(int p){return 3*(older[p]+1)+previous[p]+1;}

        internal sealed class Forecast {
            internal readonly BodyDirections.Distribution[] Cue=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] History=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] Matched=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] Run=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] Transition=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] TransitionCue=new BodyDirections.Distribution[Pairs];
            // Report the raw counts separately from the discounted estimates.
            internal readonly long[] Length=new long[Pairs],Examples=new long[Pairs],Longer=new long[Pairs];
            internal int Comparable,Supported;
            internal int RunComparable,RunSupported,BackedOff;
            internal int TransitionComparable,TransitionSupported,UnseenTransition;
            internal readonly int Channel;
            internal readonly int[] Previous;
            internal Forecast(int cue,int[] prior){Channel=cue;Previous=prior;}
            internal bool BeyondPrevious(int p,int sign){
                if((Supported&(1<<p))==0)return false;
                var row=Cue[p];
                return (sign>0?row.Same:sign<0?row.Opposite:row.Still)>.5;
            }
            internal bool BeyondRun(int p,int sign){
                return BeyondPrevious(p,sign)&&(RunSupported&(1<<p))!=0;
            }
            internal bool Confirms(int p,int sign){
                if(!BeyondRun(p,sign)||(TransitionSupported&(1<<p))==0)return false;
                var row=TransitionCue[p];
                return (sign>0?row.Same:sign<0?row.Opposite:row.Still)>.5;
            }
        }

        static bool Supports(PairedForecastScore score){
            return score!=null&&score.Checks>2&&OutcomeCalibration.PairedAdvantage(score.Checks,
                score.WeightSquares,score.Advantage,score.GapSecond)>1e-10;
        }

        // The confirmation frame can arrive after another outcome. Never
        // use an episode that completed inside the cue collection window.
        bool Follows(double onset){
            return previous!=null&&onset-completed>SensoryTrace.TimeTolerance;
        }
        internal Forecast Freeze(int cue,double onset){
            if(cue<0||cue>=SensoryCircuit.Channels||!SensoryTrace.Finite(onset)||!Follows(onset))return null;
            var f=new Forecast(cue,previous);
            for(int p=0;p<Pairs;p++){
                var a=byCue[cue,p];var b=byPrior[previous[p]+1,p];
                f.Cue[p]=a.Estimate();
                f.History[p]=b.Estimate();
                if(a.Total==0||b.Total==0)continue;
                f.Comparable|=1<<p;
                if(Supports(scores[cue,p]))f.Supported|=1<<p;
                if(older!=null){
                    var aligned=withTwo[cue,p];
                    var transition=byTransition[Transition(p),p];
                    // A first encounter is informative about transfer.
                    // Score against the previous sign alone on that trial,
                    // using only episodes with two valid predecessors.
                    // Do not display a majority on an unseen transition.
                    bool unseen=transition.Total==0;
                    if(unseen){
                        f.UnseenTransition|=1<<p;
                        transition=lastOfTwo[previous[p]+1,p];
                    }
                    double common=Math.Min(aligned.Total,transition.Total);
                    if(common>0){
                        f.TransitionComparable|=1<<p;
                        f.TransitionCue[p]=aligned.AtMass(common);
                        f.Transition[p]=transition.AtMass(common);
                        if(!unseen&&Supports(transitionScores[cue,p]))f.TransitionSupported|=1<<p;
                    }
                }
                var runs=exits[previous[p]+1,p];
                if(lengths[p]==0||runs==null)continue;
                if(Supports(runScores[cue,p]))f.RunSupported|=1<<p;
                f.Length[p]=lengths[p];
                var r=runs.After(lengths[p],previous[p],out f.Examples[p],out f.Longer[p]);
                // The run can outlast all known examples. In that case the
                // order-only predictor still has the preceding observation.
                if(r.Total<=0){r=b;f.BackedOff|=1<<p;}
                // Equal smoothing prevents a cue seen every episode
                // winning just because runs end less frequently.
                double mass=Math.Min(a.Total,r.Total);
                f.Matched[p]=a.AtMass(mass);f.Run[p]=r.AtMass(mass);
                f.RunComparable|=1<<p;
            }
            return f;
        }
        internal void Interrupt(){older=previous=null;Array.Clear(lengths,0,Pairs);}
        internal void Observe(int cue,double onset,double now,Forecast frozen,double[] before,double[] after){
            if(cue<0||cue>=SensoryCircuit.Channels||!SensoryTrace.Finite(onset)||!SensoryTrace.Finite(now)||
                !BodyOutcomes.Measured(before)||!BodyOutcomes.Measured(after)||!(now>onset)){
                Interrupt();return;
            }
            bool follows=Follows(onset);
            if(!follows)Interrupt();
            bool score=follows&&frozen!=null&&frozen.Channel==cue&&frozen.Previous==previous;
            var next=new int[Pairs];
            int p=0;
            for(int i=1;i<before.Length;i++)for(int j=0;j<i;j++,p++){
                int sign=next[p]=Math.Sign(before[i]-after[i])*Math.Sign(before[j]-after[j]);
                if(!follows)continue;
                if(score&&(frozen.Comparable&(1<<p))!=0){
                    double gap=frozen.History[p].Loss(sign)-frozen.Cue[p].Loss(sign);
                    if(scores[cue,p]==null)scores[cue,p]=new PairedForecastScore();
                    scores[cue,p].Record(gap);
                }
                if(score&&(frozen.RunComparable&(1<<p))!=0){
                    double gap=frozen.Run[p].Loss(sign)-frozen.Matched[p].Loss(sign);
                    if(runScores[cue,p]==null)runScores[cue,p]=new PairedForecastScore();
                    runScores[cue,p].Record(gap);
                }
                if(older!=null){
                    if(score&&(frozen.TransitionComparable&(1<<p))!=0){
                        double gap=frozen.Transition[p].Loss(sign)-frozen.TransitionCue[p].Loss(sign);
                        if(transitionScores[cue,p]==null)transitionScores[cue,p]=new PairedForecastScore();
                        transitionScores[cue,p].Record(gap);
                    }
                    byTransition[Transition(p),p].Add(sign);
                    lastOfTwo[previous[p]+1,p].Add(sign);
                    withTwo[cue,p].Add(sign);
                }
                if(previous[p]!=sign){
                    if(lengths[p]>0){
                        int row=previous[p]+1;
                        if(exits[row,p]==null)exits[row,p]=new Exits();
                        exits[row,p].End(lengths[p],sign);
                    }
                    lengths[p]=1;
                }else if(lengths[p]>0)lengths[p]++;
                byCue[cue,p].Add(sign);
                byPrior[previous[p]+1,p].Add(sign);
            }
            older=previous;previous=next;completed=now;
        }
    }
}
