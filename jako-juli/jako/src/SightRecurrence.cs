using System;
using System.Xml.Serialization;

namespace Tunek
{
    // A competing forecast for complete triples. Pool the middle
    // outcome and both directions of change, keeping the word,
    // position and detector class separate. This can follow a change
    // before each of the four ordered rows has been seen again.
    public sealed class SightRecurrence
    {
        [XmlAttribute] public long Count;
        [XmlAttribute] public double Recent,Changes,RecentGain,Mass,Squares;
        public SightTriples.Contrast AgainstOrder=new SightTriples.Contrast();
        // Zero in older files. The error of a past forecast cannot be
        // reconstructed from the final counts without seeing its future.
        [XmlAttribute] public long Evaluated;
        [XmlAttribute] public double Evidence,Support;

        const double Floor=.01;
        static double Retain(long hearings){return Math.Pow(.5,hearings/8.0);}

        internal void Forecast(ref SightTriples.Trial t,long gap){
            double k=PairedSight.ShortWeight(gap);
            double change=(.5+k*Changes)/(1+k*Recent);
            t.Return=t.Row>=4?1-change:change;
            // Evidence against the actual earlier blend, with both
            // forecasts frozen before the current detection. Require
            // improvement at the short timescale as well.
            double gain=AgainstOrder.Gain(Mass,Squares,PairedSight.ScoreWeight(gap));
            double recent=Life.Unit(k*RecentGain/.25);
            t.Revised=Life.Unit(t.Blend+recent*gain*(t.Return-t.Blend));
            // A detector can become unpredictable without reversing.
            // Compare the unmodified estimate to equal odds. Negative
            // evidence can soften a forecast, never invert or amplify it.
            double logRatio=Retain(gap)*Evidence;
            t.Calibrated=logRatio>=0?t.Revised:.5+Math.Exp(2*logRatio)*(t.Revised-.5);
        }

        internal void Score(SightTriples.Trial t,bool hit,long elapsed,long late){
            double keep=PairedSight.ScoreWeight(elapsed),w=PairedSight.ScoreWeight(late);
            double k=PairedSight.ShortWeight(elapsed),r=PairedSight.ShortWeight(late);
            Recent=k*Recent+r;
            Changes=k*Changes+((t.Row>=4)==hit?0:r);
            RecentGain=k*RecentGain+r*(PairedSight.Loss(t.Blend,hit)-PairedSight.Loss(t.Return,hit));
            Mass=keep*Mass+w;Squares=keep*keep*Squares+w*w;
            AgainstOrder.Add(keep,w,t.Blend,t.Return,hit);
            // Score the forecast frozen at hearing time, not its softened
            // version. Clip only for scoring so a surprise cannot lock out
            // the older learner. Late reports keep their original age.
            double assigned=hit?t.Revised:1-t.Revised;
            double probability=Math.Max(Floor,Math.Min(1-Floor,assigned));
            double decay=Retain(elapsed),weight=Retain(late);
            Evidence=decay*Evidence+weight*Math.Log(2*probability);
            Support=decay*Support+weight;
            Evaluated++;
            Count++;
        }

        static double MaxRecent(long n){
            return (1-PairedSight.ShortWeight(n))/(1-PairedSight.ShortWeight(1));
        }
        internal bool Valid(SightTriples parent,long triples){
            const double tol=1e-10;
            // The older memory can include triples from before this
            // comparison existed. Do not assign those a synthetic age.
            if(Count<1||Count>triples||AgainstOrder==null||!AgainstOrder.Valid(Mass))return false;
            if(Evaluated<0||Evaluated>Count)return false;
            if(Evaluated==0){
                if(Support!=0||Evidence!=0)return false;
            }else if(!(Support>=1&&Support<=Mass+tol&&
                Support<=(1-Retain(Evaluated))/(1-Retain(1))+tol&&
                (Evaluated<Count||Support+tol>=Recent)&&
                Evidence>=Support*Math.Log(2*Floor)-tol&&Evidence<=Support*Math.Log(2*(1-Floor))+tol))return false;
            double changed=0,unchanged=0;
            for(int i=0;i<8;i++){
                if((i>=4)!=((i&1)!=0))changed+=parent.Weights[i];
                else unchanged+=parent.Weights[i];
            }
            double q=PairedSight.ScoreWeight(1);
            return Recent>=1&&Recent<=Math.Min(Mass,MaxRecent(Count))+tol&&
                Changes>=0&&Changes<=Math.Min(Recent,changed)+tol&&Recent-Changes<=unchanged+tol&&
                Math.Max(Changes,Recent-Changes)>=1-tol&&Math.Abs(RecentGain)<=Recent+tol&&
                RecentGain*RecentGain<=Recent*AgainstOrder.Second+tol&&
                Mass<=Math.Min(parent.Mass,(1-PairedSight.ScoreWeight(Count))/(1-q))+tol&&
                Squares>=1&&Squares<=Math.Min(parent.Squares,Mass)+tol&&Mass*Mass<=Count*Squares+tol&&
                Squares<=(1-PairedSight.ScoreWeight(2*Count))/(1-q*q)+tol&&
                (Count<triples||Math.Abs(Mass-parent.Mass)<=tol&&Math.Abs(Squares-parent.Squares)<=tol);
        }
    }
}
