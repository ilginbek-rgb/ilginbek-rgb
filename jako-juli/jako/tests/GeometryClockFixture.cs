using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Only the geometry, outline and the elapsed time reach the estimator.
        // Each run uses its own empty, short-lived camera grid.
        static double?[] GeometryClockScan(int cue,string schedule,int phase,bool invert){
            var first=CoverItem(41,0,1);
            var second=CoverItem(41,0,cue==2?0:1);
            SetCoverSize(first,40,24,20);
            SetCoverSize(second,cue==0?101:40,cue==1?42:24,cue==1?35:20);
            int colour=ColourPrediction.Region(first.Attributes);
            var memory=new RevealPlace();memory.Grid(144,96,CameraEpoch);
            int[] order={0,1,1,0,1,0,0,1,0,1,1,0};
            int[] visits={0,0};
            var probes=new double?[24];
            double centre=RevealPrediction.Clock(.65);
            for(int i=0;i<96;i++){
                int side=order[(i+phase)%order.Length];
                bool b=side==1;
                int n=visits[side]++;
                double dt=0;
                bool hit=b;
                switch(schedule){
                    case "middle":
                        // One side mostly in the middle, the other at the
                        // extremes. Both have the same mean and full range.
                        dt=!b&&n%12>1?0:n%2==0?-.035:.035;
                        hit=dt!=0;
                        break;
                    case "interleaved":
                        // Four ordered delays with alternating outcomes.
                        dt=(b?-.015:-.045)+(n%2==0?0:.06);
                        hit=dt>0&&dt<.03||dt<-.03;
                        break;
                    case "matched":
                        dt=(n%3-1)*.035;
                        break;
                    case "jitter":
                        dt=(n%3-1)*.035+(n%3==1?(b?.001:-.001):0);
                        break;
                    case "constant":break;
                    default:throw new ArgumentException("schedule");
                }
                var item=b?second:first;
                var trial=memory.Start(item,item,colour,CameraEpoch.AddSeconds(3*i));
                double clock=centre+dt;
                var before=trial.Estimate(clock);
                if(i>=72)probes[i-72]=before;
                trial.Finish(clock,hit^invert,.5,null);
                if(trial.Estimate(clock)!=before)throw new Exception("Dönüşten sonra önceki tahmin değişti");
            }
            return probes;
        }
    }
}
