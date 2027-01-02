using System;
using System.Xml.Serialization;

namespace Tunek
{
    // A word alone and the same word in a pair can have opposite visual
    // associations. Each position keeps its own history of first encounters
    // with new companions. Only aggregate evidence survives the observation.
    public sealed class PairedSight
    {
        [XmlAttribute] public long Count,Hits,Latest;
        [XmlAttribute] public double Recent,RecentHits,Weight;
        [XmlAttribute] public double OriginalError,LongError,ShortError,OtherError;
        [XmlAttribute] public double OriginalLoss,LongLoss,ShortLoss,OtherLoss,AdaptiveLoss;
        public SightTransitions Transitions;

        internal struct Trial {
            internal long Hearing;
            internal double Original,Long,Short,Other,Adaptive;
            internal SightTransitions.Trial? Sequence;
        }
        // A clear speech window has unit weight in the session summary
        // whether it contains one eligible class or many. Do not retain
        // the words, classes or order in the panel.
        internal struct Comparison {
            internal long Windows,Classes;
            internal double Original,Adaptive,Mixed,Revised,Calibrated,Pattern,RateMix,Polarity,Damped,Background,Scoped;
            internal void Add(int count,double original,double adaptive,double mixed=0,double revised=0,double calibrated=0,
                double pattern=0,double rateMix=0,double polarity=0,double damped=0,double background=0,double scoped=0){
                if(count<=0)return;
                Windows++;Classes+=count;
                Original+=(original/count-Original)/Windows;
                Adaptive+=(adaptive/count-Adaptive)/Windows;
                Mixed+=(mixed/count-Mixed)/Windows;
                Revised+=(revised/count-Revised)/Windows;
                Calibrated+=(calibrated/count-Calibrated)/Windows;
                Pattern+=(pattern/count-Pattern)/Windows;
                RateMix+=(rateMix/count-RateMix)/Windows;
                Polarity+=(polarity/count-Polarity)/Windows;
                Damped+=(damped/count-Damped)/Windows;
                Background+=(background/count-Background)/Windows;
                Scoped+=(scoped/count-Scoped)/Windows;
            }
        }

        // Half-lives in independent hearings of the familiar word.
        // No camera frame counter, wall clock or other word advances them.
        const double ShortSpan=4,ScoreSpan=32;
        static double Keep(long gap,double span){return Math.Pow(.5,gap/span);}
        internal static double ShortWeight(long gap){return Keep(gap,ShortSpan);}
        internal static double ScoreWeight(long gap){return Keep(gap,ScoreSpan);}
        static double Smoothed(double hits,double total){return (hits+.5)/(total+1);}

        internal static Trial Freeze(long hearing,double original,SoloDirection local,SoloDirection opposite,
            bool? previous=null,bool? older=null){
            var own=local==null?null:local.Pairs;
            var other=opposite==null?null:opposite.Pairs;
            // Before the first resolved pair use the pre-existing estimate.
            // The partner in this trial has no independent history yet.
            var t=new Trial{Hearing=hearing,Original=original,
                Long=own==null?original:Smoothed(own.Hits,own.Count),
                Short=own==null?original:Smoothed(own.RecentHits,own.Recent),
                Other=other==null?original:Smoothed(other.Hits,other.Count)};
            if(own==null)t.Adaptive=(3*original+t.Other)/4;
            else{
                double best=Math.Min(Math.Min(own.OriginalError,own.LongError),Math.Min(own.ShortError,own.OtherError));
                double a=Math.Exp(2*(best-own.OriginalError)),b=Math.Exp(2*(best-own.LongError));
                double c=Math.Exp(2*(best-own.ShortError)),d=Math.Exp(2*(best-own.OtherError));
                t.Adaptive=Life.Unit((a*original+b*t.Long+c*t.Short+d*t.Other)/(a+b+c+d));
            }
            if(previous.HasValue&&own!=null)
                t.Sequence=SightTransitions.Freeze(previous.Value,t.Adaptive,own.Transitions,hearing,older);
            return t;
        }
        internal static double Loss(double value,bool hit){
            double residual=hit?1-value:value;
            return residual*residual;
        }
        internal void Score(Trial t,bool hit){
            // Delayed results can arrive in either order. Align both the
            // old aggregates and this contribution with the newest resolved
            // hearing. Never assign a late result the time of its delivery.
            long next=Math.Max(Latest,t.Hearing);
            double retain=ShortWeight(next-Latest),add=ShortWeight(next-t.Hearing);
            Recent=retain*Recent+add;
            RecentHits=retain*RecentHits+(hit?add:0);
            double keep=ScoreWeight(next-Latest),w=ScoreWeight(next-t.Hearing);
            double a=Loss(t.Original,hit),b=Loss(t.Long,hit),c=Loss(t.Short,hit),d=Loss(t.Other,hit);
            Weight=keep*Weight+w;
            OriginalError=keep*OriginalError+w*a;LongError=keep*LongError+w*b;
            ShortError=keep*ShortError+w*c;OtherError=keep*OtherError+w*d;
            OriginalLoss+=a;LongLoss+=b;ShortLoss+=c;OtherLoss+=d;AdaptiveLoss+=Loss(t.Adaptive,hit);
            Latest=next;Count++;if(hit)Hits++;
            if(t.Sequence.HasValue){
                if(Transitions==null)Transitions=new SightTransitions();
                Transitions.Score(t.Sequence.Value,t.Hearing,t.Adaptive,hit);
            }
        }

        static bool Bounded(double value,double upper){return value>=0&&value<=upper+1e-10;}
        static double Limit(long count,double span){
            return (1-Keep(count,span))/(1-Keep(1,span));
        }
        internal bool Valid(SoloDirection direction,long hearings){
            if(Count<1||Count>direction.Count||Hits<0||Hits>Count||Latest<Count||Latest>hearings||
                !(Recent>=1&&Weight>=Recent-1e-10&&RecentHits<=Recent&&
                    Recent-RecentHits<=Count-Hits+1e-10))return false;
            double rounding=1e-10*Math.Max(1L,direction.Count);
            // A discounted sum cannot exceed either its total loss or
            // the effective mass. A legacy direction may contain earlier
            // errors for which the order of the outcomes is unknown.
            return (Transitions==null||Transitions.Valid(this))&&
                Bounded(Recent,Limit(Count,ShortSpan))&&Bounded(RecentHits,Limit(Hits,ShortSpan))&&
                Bounded(Recent-RecentHits,Limit(Count-Hits,ShortSpan))&&
                Bounded(Weight,Limit(Count,ScoreSpan))&&Bounded(OriginalError,Math.Min(Weight,OriginalLoss))&&
                Bounded(LongError,Math.Min(Weight,LongLoss))&&Bounded(ShortError,Math.Min(Weight,ShortLoss))&&
                Bounded(OtherError,Math.Min(Weight,OtherLoss))&&
                Bounded(OriginalLoss,Count)&&Bounded(direction.CombinedLoss-OriginalLoss,direction.Count-Count+rounding)&&
                Bounded(LongLoss,Count)&&Bounded(ShortLoss,Count)&&Bounded(OtherLoss,Count)&&Bounded(AdaptiveLoss,Count);
        }
    }
}
