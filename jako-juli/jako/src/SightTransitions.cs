using System;
using System.Xml.Serialization;

namespace Tunek
{
    // At most two transient results per class and position. Save the
    // predecessor as it was known at decoding. A late camera delivery
    // cannot fill a gap in a newer slot or extend a chain retroactively.
    internal sealed class PairedDetection
    {
        internal readonly int Series;
        readonly sbyte[] results=new sbyte[LanguageMemory.Dimensions-LanguageMemory.ObjectStart];
        readonly sbyte[] earlier=new sbyte[LanguageMemory.Dimensions-LanguageMemory.ObjectStart];
        internal PairedDetection(int series){Series=series;}
        internal void Complete(int cue,bool hit,SightTransitions.Trial? sequence){
            int i=cue-LanguageMemory.ObjectStart;
            results[i]=(sbyte)(hit?1:-1);
            if(sequence.HasValue)earlier[i]=(sbyte)(sequence.Value.Previous?1:-1);
        }
        internal bool? Result(int cue,int series,bool older=false){
            int sign=(older?earlier:results)[cue-LanguageMemory.ObjectStart];
            return series!=Series||sign==0?(bool?)null:sign>0;
        }
    }

    // Aggregate transition evidence for one familiar word, position and
    // detector class. Both predictions use exactly the same resolved trials.
    public sealed class SightTransitions
    {
        [XmlAttribute] public long AfterHit,AfterMiss,HitHit,MissHit,Latest;
        [XmlAttribute] public double Weight,Squares,Power,FromBase,FromMean,BaseLoss,MeanLoss;
        [XmlAttribute] public double BaseSecond,MeanSecond;
        public SightChanges Changes;
        public SightTriples Triples;
        internal long Count {get{return AfterHit+AfterMiss;}}
        internal double Gain {
            get{
                // Downweight apparent alignment based on scattered products.
                // Consecutive trials overlap, so this is not a significance test.
                double a=OutcomeCalibration.PairedAdvantage(Weight,Squares,FromBase,BaseSecond);
                double b=OutcomeCalibration.PairedAdvantage(Weight,Squares,FromMean,MeanSecond);
                return Life.Unit(Math.Min(a,b)/(.25+Power));
            }
        }
        internal struct Trial {
            internal bool Previous;
            internal double Mean,Conditional,Adjusted,Recent,Mixed;
            internal SightTriples.Trial? Context;
        }
        internal static Trial Freeze(bool hit,double baseline,SightTransitions history,long hearing,bool? older=null){
            double mean=.5,conditional=.5,gain=0;
            if(history!=null){
                mean=(.5+history.HitHit+history.MissHit)/(1+history.Count);
                conditional=hit?(.5+history.HitHit)/(1+history.AfterHit):
                    (.5+history.MissHit)/(1+history.AfterMiss);
                gain=history.Gain;
            }
            var t=new Trial{Previous=hit,Mean=mean,Conditional=conditional,
                Adjusted=Life.Unit(baseline+gain*(conditional-mean)),Recent=.5};
            t.Mixed=t.Adjusted;
            if(history!=null&&history.Changes!=null)
                history.Changes.Forecast(ref t,Math.Max(0,hearing-history.Latest));
            if(older.HasValue)t.Context=SightTriples.Forecast(older.Value,hit,t.Mixed,hearing,
                history==null?null:history.Triples);
            return t;
        }
        internal void Score(Trial t,long hearing,double baseline,bool hit){
            long next=Math.Max(hearing,Latest);
            double keep=PairedSight.ScoreWeight(next-Latest),w=PairedSight.ScoreWeight(next-hearing);
            // Only admit the part of the conditional contrast that has
            // predicted residuals against BOTH the unconditioned estimate
            // and the existing four-way forecast. No fixed direction.
            double x=t.Conditional-t.Mean,y=hit?1:0;
            double a=y-baseline,b=y-t.Mean;
            Weight=keep*Weight+w;Squares=keep*keep*Squares+w*w;Power=keep*Power+w*x*x;
            FromBase=keep*FromBase+w*x*a;FromMean=keep*FromMean+w*x*b;
            BaseLoss=keep*BaseLoss+w*a*a;MeanLoss=keep*MeanLoss+w*b*b;
            BaseSecond=keep*BaseSecond+w*x*x*a*a;MeanSecond=keep*MeanSecond+w*x*x*b*b;
            if(Changes==null)Changes=new SightChanges();
            Changes.Score(t,hit,next-Latest,next-hearing);
            if(t.Context.HasValue){
                if(Triples==null)Triples=new SightTriples();
                Triples.Score(t.Context.Value,hearing,t.Mixed,hit);
            }
            if(t.Previous){AfterHit++;if(hit)HitHit++;}
            else{AfterMiss++;if(hit)MissHit++;}
            Latest=next;
        }
        internal bool Valid(PairedSight parent){
            const double tolerance=1e-10;
            // Each clear result can be a predecessor at most once. A
            // missing frame, pending delivery or new session breaks the chain.
            if(AfterHit<0||AfterHit>parent.Hits||AfterMiss<0||AfterMiss>parent.Count-parent.Hits||
                HitHit<0||HitHit>AfterHit||MissHit<0||MissHit>AfterMiss||
                Count<1||Count>=parent.Count||Latest<=Count||Latest>parent.Latest||
                HitHit+MissHit>parent.Hits||Count-HitHit-MissHit>parent.Count-parent.Hits)return false;
            double limit=(1-PairedSight.ScoreWeight(Count))/(1-PairedSight.ScoreWeight(1));
            return (Changes==null||Changes.Valid(this))&&(Triples==null||Triples.Valid(this))&&
                Weight>=1&&Weight<=limit+tolerance&&Power>=0&&Power<=Weight+tolerance&&
                Squares>=1&&Squares<=Weight+tolerance&&Weight*Weight<=Count*Squares+tolerance&&
                BaseLoss>=0&&BaseLoss<=Weight+tolerance&&MeanLoss>=0&&MeanLoss<=Weight+tolerance&&
                BaseSecond>=0&&BaseSecond<=Math.Min(Power,BaseLoss)+tolerance&&
                MeanSecond>=0&&MeanSecond<=Math.Min(Power,MeanLoss)+tolerance&&
                FromBase*FromBase<=Weight*BaseSecond+tolerance&&FromMean*FromMean<=Weight*MeanSecond+tolerance&&
                FromBase*FromBase<=Power*BaseLoss+tolerance&&FromMean*FromMean<=Power*MeanLoss+tolerance;
        }
    }
}
