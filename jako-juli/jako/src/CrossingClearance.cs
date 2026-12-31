using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // A correction is measured along the existing horizontal path.
        // Neither the distance clock nor the wing and toe phases restart.
        // Both joins have zero slope and curvature. The two sides can
        // use different runs, depending on where the body needs space.
        struct CrossingGap {internal double From,To,Need;}
        struct CrossingLift
        {
            internal double Start,Height,Up,Down;
            internal double Weight(double u){
                return Math.Min(FlightPath.SupportBlend(0,Up,u-Start),
                    FlightPath.SupportBlend(0,Down,1-u));
            }
            // SupportBlend's maximum derivative is 1.5. Bound the total
            // extra vertical speed by the horizontal speed, even when
            // different reports have contributed overlapping corrections.
            internal double RequiredRun {get{return 1.5*Height/Math.Min(Up,Down);}}
            // Spend horizontal distance, never extra height, on a
            // shallow early or late contact. Find the longest ramp
            // fitting each constraint and keep the tightest bound.
            internal void Fit(CrossingGap gap){
                Up=Limit(Up,gap.From-Start,gap.Need);
                Down=Limit(Down,1-gap.To,gap.Need);
            }
            double Limit(double span,double room,double need){
                if(room>=span||Height*FlightPath.SupportBlend(0,span,room)>=need)return span;
                double lo=Math.Max(0,room),hi=span;
                for(int i=0;i<20;i++){
                    double mid=(lo+hi)*.5;
                    if(Height*FlightPath.SupportBlend(0,mid,room)>=need)lo=mid;else hi=mid;
                }
                return lo;
            }
        }
        readonly List<CrossingLift> crossingLift=new List<CrossingLift>();
        internal bool AdjustedCrossing {get{return Travelling&&crossingLift.Count>0;}}

        void CheckCrossing(Bird bird){
            if(bird.Action!=Act.Ucuyor||bird.Paused||Touchdown||Blocked||
               !double.IsNegativeInfinity(contactAt)||branchScale<1)return;
            double phase=LegProgress(bird);
            if(phase<=PushOff||phase>=FlightPath.Contact)return;
            var goal=FlightGoal(bird);
            if(!NewObstruction(bird,goal,phase))return;
            var solids=Solids().ToArray();
            var lift=new CrossingLift{Start=AirProgress(phase)};
            if(!(lift.Start<1))return;
            double run=Math.Abs(goal.X-departure.X);
            double travel=pathLength[PathSegments]-SamplePath(pathLength,lift.Start);
            foreach(var old in crossingLift){
                run-=old.RequiredRun;
                travel+=2*old.Height;
            }
            if(!(run>0))return;
            double budget=RevisionPixelsPerSecond*LegSeconds(bird)*(FlightPath.Contact-phase);
            // Measure the additional space required on every swept
            // interval, including immediately before and after the peak.
            // Do not respond to an overhead edge by climbing into it.
            var before=ForecastBody(goal,phase);
            double u=lift.Start;
            var gaps=new List<CrossingGap>();
            for(int i=1;i<=PathSegments;i++){
                double next=phase+(FlightPath.Contact-phase)*i/PathSegments;
                var after=ForecastBody(goal,next);
                double end=AirProgress(next),need=0;
                foreach(var solid in solids){
                    if(!NeighbourHabitat.Blocks(before,after,solid))continue;
                    if(solid.Top<=Math.Max(before.Top,after.Top))return;
                    double gap=Math.Max(before.Bottom,after.Bottom)-solid.Top;
                    need=Math.Max(need,gap+1);
                }
                if(need>0){
                    gaps.Add(new CrossingGap{From=u,To=end,Need=need});
                    lift.Height=Math.Max(lift.Height,need);
                }
                before=after;u=end;
            }
            if(!(lift.Height>0&&travel+2*lift.Height<=budget))return;
            lift.Up=lift.Down=(1-lift.Start)*.5;
            foreach(var gap in gaps)lift.Fit(gap);
            if(!(lift.RequiredRun<=run))return;
            // Recheck the entire proposal with half a pixel of display
            // rounding. A ceiling or an occupied destination vetoes it.
            crossingLift.Add(lift);
            if(!ClearSweep(goal,phase,.5,snapshot:solids)){
                crossingLift.RemoveAt(crossingLift.Count-1);
                return;
            }
            plannedSolids=solids;plannedScale=branchScale;plannedHeightScale=heightScale;
            // The previous frame is the last measured origin. Subsequent
            // reports belong to this same trial, never to extra flights.
            if(crossingLift.Count==1&&timing!=null){
                Point measured=homeFeet+displayed;
                timing=!previous.IsEmpty&&bird.ObservationTime>=lastPartsAt&&
                    CameraTimeline.WithinGap(bird.ObservationTime,lastPartsAt,FlightTimingTrace.FineSampleGap)?
                    new FlightTimingTrace(measured,goal,branchScale,lastPartsAt,
                        bird.Mind.Travel.CrossingTiming,DurationForDistance((goal-measured).Length)):null;
            }
        }
    }
}
