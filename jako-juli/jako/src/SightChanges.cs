using System;
using System.Xml.Serialization;

namespace Tunek
{
    // A competing forecast asks whether the detection has tended to
    // change lately, pooling both directions of change. The long-term
    // table in SightTransitions still distinguishes them.
    public sealed class SightChanges
    {
        [XmlAttribute] public double Weight,Flips,Power,Cross,Loss,Strongest;

        internal void Forecast(ref SightTransitions.Trial t,long gap){
            double k=PairedSight.ShortWeight(gap);
            double flip=(.5+k*Flips)/(1+k*Weight);
            t.Recent=t.Previous?1-flip:flip;
            // Require support even without the single strongest positive
            // product. Keep the entire denominator, including that trial.
            double gain=Life.Unit(k*(Cross-Strongest)/(.25+k*Power));
            t.Mixed=Life.Unit(t.Adjusted+gain*(t.Recent-t.Adjusted));
        }

        internal void Score(SightTransitions.Trial t,bool hit,long elapsed,long late){
            double k=PairedSight.ShortWeight(elapsed),w=PairedSight.ShortWeight(late);
            double d=t.Recent-t.Adjusted,e=(hit?1:0)-t.Adjusted;
            Weight=k*Weight+w;
            Flips=k*Flips+(hit==t.Previous?0:w);
            Power=k*Power+w*d*d;
            double product=w*d*e;
            Cross=k*Cross+product;
            Strongest=Math.Max(k*Strongest,product);
            Loss=k*Loss+w*e*e;
        }

        static double MaxWeight(long count){
            return (1-PairedSight.ShortWeight(count))/(1-PairedSight.ShortWeight(1));
        }
        internal bool Valid(SightTransitions history){
            const double tol=1e-10;
            long flips=history.AfterHit-history.HitHit+history.MissHit;
            double recentLoss=Loss+Power-2*Cross;
            // Removing the largest positive term leaves at least its
            // absolute residual in the sum of absolute products.
            double minimum=Strongest+Math.Abs(Cross-Strongest);
            return Weight>=1&&Weight<=Math.Min(history.Weight,MaxWeight(history.Count))+tol&&
                Flips>=0&&Flips<=MaxWeight(flips)+tol&&Weight-Flips>=-tol&&
                Weight-Flips<=MaxWeight(history.Count-flips)+tol&&
                Power>=0&&Power<=Weight+tol&&Loss>=0&&Loss<=Weight+tol&&
                Strongest>=0&&Strongest<=1&&Cross<=history.Count*Strongest+tol&&
                minimum*minimum<=Power*Loss+tol&&recentLoss>=-tol&&recentLoss<=Weight+tol;
        }
    }
}
