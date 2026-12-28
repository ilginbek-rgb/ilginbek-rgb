using System;

namespace Tunek
{
    // Load changes with Life.Step. A second of redraws between two steps
    // provides no evidence that the last change will repeat. Only quiet
    // intervals can establish or validate a rate for a future encounter.
    internal struct SomaticDrift
    {
        double older,previous,recent;
        double first,second,third;
        int ticks;

        static double Median(double a,double b,double c){
            return Math.Max(Math.Min(a,b),Math.Min(Math.Max(a,b),c));
        }

        // Positive only when the prediction beats holding the level fixed.
        // One large change cannot dominate several independent comparisons.
        static double Skill(double predicted,double measured){
            double scale=Math.Max(Math.Abs(predicted),Math.Abs(measured));
            if(scale==0)return 0;
            double p=predicted/scale,y=measured/scale;
            double miss=y-p;
            return (y*y-miss*miss)/(y*y+miss*miss);
        }

        internal void Observe(double elapsed,double change){
            if(elapsed==0)return;
            if(elapsed!=1||!SensoryTrace.Finite(change)){
                this=new SomaticDrift();return;
            }
            if(ticks>=3){
                // Score the preceding three increments before admitting this one.
                first=second;second=third;third=Skill(Median(older,previous,recent),change);
            }
            older=previous;previous=recent;recent=change;
            if(ticks<6)ticks++;
        }

        internal double Estimate {
            get{
                if(ticks<6)return 0;
                double slope=Math.Max(-.005,Math.Min(.005,Median(older,previous,recent)));
                return slope*Math.Max(0,Median(first,second,third));
            }
        }
    }
}
