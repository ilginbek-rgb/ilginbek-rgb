using System;

namespace Tunek
{
    // A session-local comparison for the observation panel. Both histories
    // see exactly the same completed transitions. Neither reads an action.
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
        }
        readonly Row[,] byCue=new Row[SensoryCircuit.Channels,Pairs],byPrior=new Row[3,Pairs];
        readonly PairedForecastScore[,] scores=new PairedForecastScore[SensoryCircuit.Channels,Pairs];
        int[] previous;
        double completed;

        internal sealed class Forecast {
            internal readonly BodyDirections.Distribution[] Cue=new BodyDirections.Distribution[Pairs];
            internal readonly BodyDirections.Distribution[] History=new BodyDirections.Distribution[Pairs];
            internal int Comparable,Supported;
            internal readonly int Channel;
            internal readonly int[] Previous;
            internal Forecast(int cue,int[] prior){Channel=cue;Previous=prior;}
            internal bool Confirms(int p,int sign){
                if((Supported&(1<<p))==0)return false;
                var row=Cue[p];
                return (sign>0?row.Same:sign<0?row.Opposite:row.Still)>.5;
            }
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
                var score=scores[cue,p];
                if(score!=null&&score.Checks>2&&OutcomeCalibration.PairedAdvantage(score.Checks,
                    score.WeightSquares,score.Advantage,score.GapSecond)>1e-10)f.Supported|=1<<p;
            }
            return f;
        }
        internal void Interrupt(){previous=null;}
        internal void Observe(int cue,double onset,double now,Forecast frozen,double[] before,double[] after){
            if(cue<0||cue>=SensoryCircuit.Channels||!SensoryTrace.Finite(onset)||!SensoryTrace.Finite(now)||
                !BodyOutcomes.Measured(before)||!BodyOutcomes.Measured(after)||!(now>onset)){
                Interrupt();return;
            }
            bool follows=Follows(onset);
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
                byCue[cue,p].Add(sign);
                byPrior[previous[p]+1,p].Add(sign);
            }
            previous=next;completed=now;
        }
    }
}
