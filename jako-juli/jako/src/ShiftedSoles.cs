using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Two placements of ONE articulated pose against the resident wood.
    // Radial tests at link midpoints are geometry, never load measurements.
    internal struct ShiftedSoles
    {
        internal struct Section
        {
            internal int Surface,Deep,PastEnd;
            internal int Opposed {
                get{
                    int n=0;
                    for(int i=0;i<24;i+=12)
                        if((Surface&(63<<i))!=0&&(Surface&(63<<(i+6)))!=0)n++;
                    return n;
                }
            }
            internal bool Sample(int index,Point3D centre,double radius){
                if(!SensoryTrace.Finite(centre.X)||!SensoryTrace.Finite(centre.Y)||!SensoryTrace.Finite(centre.Z))return false;
                int bit=1<<index;
                if(Math.Abs(centre.X)>PerchSurface.HalfLength){PastEnd|=bit;return true;}
                double gap=PerchSurface.RadialError(centre);
                if(!SensoryTrace.Finite(gap))return false;
                if(gap < -radius)Deep|=bit;
                else if(gap<=radius)Surface|=bit;
                return true;
            }
        }
        internal Section Retained,Rendered;
        internal BarkReach? Reach;
        internal LegProjection.Comparison? Silhouette;
        internal bool Fitted;
        internal static int Count(int mask){
            int n=0;
            for(;mask!=0;mask&=mask-1)n++;
            return n;
        }
        bool Pair(int k,Point3D a,Point3D b,double radius,Vector3D prior,Vector3D current){
            var centre=a+.5*(b-a);
            return Retained.Sample(k,centre+prior,radius)&&Rendered.Sample(k,centre+current,radius);
        }
        internal static ShiftedSoles? Compare(BirdMotion pose,Vector3D prior,Vector3D current){
            var pair=new ShiftedSoles();
            for(int i=0;i<2;i++){
                var f=pose.Feet[i];
                if(!(f.Load>=.01&&f.Load<=1&&f.Lift==0&&f.Grip>=.9&&f.Grip<=1&&
                    f.RemoteWeight==0&&f.ReleasedCurve==0&&f.Suspension==0))return null;
                var palm=f.Palm;
                for(int d=0;d<4;d++){
                    int k=12*i+3*d;
                    var a=f.Toe(d,FootPose.FirstJoint);
                    var b=f.Toe(d,FootPose.SecondJoint);
                    var c=f.Toe(d,FootPose.LastJoint);
                    if(!pair.Pair(k,palm,a,FootPose.DigitRadius,prior,current)||
                       !pair.Pair(k+1,a,b,FootPose.MiddleRadius,prior,current)||
                       !pair.Pair(k+2,b,c,FootPose.EndRadius,prior,current))return null;
                }
            }
            return pair;
        }
    }

    internal sealed partial class RoomTravel
    {
        // A rigid torso following the slope can drive the bill into a
        // passing wing. At the nearest free grip on each side, check whether
        // the two legs can instead take up the height difference. This is
        // a static contact correction, never an airborne path or a step.
        bool LevelSupport(Bird b,BirdMotion pose,Plumage rig,Rect[] regions,Rect[] solids,HeadContour head,
            Vector from,Vector rigid,Vector exact){
            if(Abroad||Travelling||b.Paused||b.Moving||!b.Vitals.Alive||gripShift!=0&&gripHeight==0||
                pose==null||rig==null||rig.LegsFlexed||Peer==null||head==null||head.Peer!=Peer||
                plantedPeer==null||regions.Length!=BodyProjection.PartCount||from.Y==rigid.Y||
                !screenRight.HasValue||!screenUp.HasValue)return false;
            var level=new Vector(rigid.X,from.Y);
            if(level.LengthSquared<4||Overlap(regions,level,solids,head)||
                Overlap(regions,exact,solids,head)||HitsFixture(regions,level,from)||
                CrossesSolid(regions,from,level,solids)||CrossesSolid(regions,from,level,localFixtures))return false;
            bool wing=false;
            foreach(var solid in solids){
                if(!Peer.IsBodyPart(solid)||head.Intersects(solid,from))continue;
                if(RailTrace.Pass(head,solid,from,level)!=RailTrace.Region.None)return false;
                if(Peer.WingEnvelope(solid)&&!head.Intersects(solid,rigid)&&
                    RailTrace.Pass(head,solid,from,rigid)!=RailTrace.Region.None)wing=true;
            }
            if(!wing)return false;
            var right=screenRight.Value;var up=screenUp.Value;
            var barriers=localFixtures==null?solids:solids.Concat(localFixtures).ToArray();
            var projection=LegProjection.Create(pose,barriers,homeFeet,right,up);
            if(!rig.FitBark(pose,right*level.X-up*level.Y,projection,false))return false;
            // Screen samples bound the spacing of the reach checks only.
            // No intermediate bone transforms or pressure readings are installed.
            int steps=(int)Math.Abs(level.X-from.X);
            for(int i=0;i<steps;i++){
                var reach=BarkReach.Estimate(pose,right*(from.X+(level.X-from.X)*i/steps)-up*from.Y);
                if(!reach.HasValue||reach.Value.Opposed!=2)return false;
            }
            return true;
        }

        // Post-placement geometry only. Retain the solver's grip, body
        // transform, collision history and missing pressure observation.
        internal bool MatchesHomePose(double now,Vector3D rendered){
            if(lastPartsAt!=now||Abroad||Travelling||Blocked||rail==null||
                !screenRight.HasValue||!screenUp.HasValue)return false;
            var expected=screenRight.Value*Math.Round(displayed.X)-screenUp.Value*Math.Round(displayed.Y);
            return (expected-rendered).LengthSquared<1e-16;
        }
        internal bool FitHomeLegs(Bird b,BirdMotion pose,Vector3D rendered,Plumage rig){
            // A new, unconfirmed wing can touch the trunk while both legs
            // still clear it. Retest the already levelled grip against that
            // packet too. Uncertainty continues to suppress pressure.
            if(CanReachHome||gripShift==0||uncertainWingLoad&&gripHeight==0||
                b.Moving||b.Paused||!b.Vitals.Alive||rig.LegsFlexed||!MatchesHomePose(b.ObservationTime,rendered))return false;
            // Capture the original rigid comparison before any bone is replaced.
            SenseHomeShift(b,pose,rendered,rig);
            var barriers=Solids(true);
            if(localFixtures!=null)barriers=barriers.Concat(localFixtures);
            var projection=LegProjection.Create(pose,barriers.ToArray(),homeFeet,screenRight.Value,screenUp.Value);
            if(!rig.FitBark(pose,rendered,projection))return false;
            if(lastRailShift.HasValue&&lastRailShift.Value.At==lastPartsAt&&lastRailShift.Value.Geometry.HasValue){
                var shift=lastRailShift.Value;
                var geometry=shift.Geometry.Value;geometry.Fitted=true;
                shift.Geometry=geometry;lastRailShift=shift;
            }
            return true;
        }
        internal void SenseHomeShift(Bird b,BirdMotion pose,Vector3D rendered,Plumage rig){
            if(!lastRailShift.HasValue||lastRailShift.Value.Geometry.HasValue||b.Paused||!b.Vitals.Alive||
                b.Moving||Abroad||Travelling||Blocked||uncertainWingLoad||!screenRight.HasValue||!screenUp.HasValue)return;
            var change=lastRailShift.Value;
            if(change.At!=b.ObservationTime||lastPartsAt!=change.At||
                Math.Round(displayed.X)!=change.ResolvedPixels.X||Math.Round(displayed.Y)!=change.ResolvedPixels.Y)return;
            // Habitat rounds the two desktop offsets separately. Undoing
            // an unrounded delta on the final mesh can put the old foot a pixel off.
            var prior=screenRight.Value*change.RetainedPixels.X-screenUp.Value*change.RetainedPixels.Y;
            var expected=screenRight.Value*change.ResolvedPixels.X-screenUp.Value*change.ResolvedPixels.Y;
            if(!((expected-rendered).LengthSquared<1e-16))return;
            var geometry=ShiftedSoles.Compare(pose,prior,rendered);
            if(!geometry.HasValue)return;
            var sample=geometry.Value;
            sample.Reach=BarkReach.Estimate(pose,rendered);
            if(sample.Reach.HasValue&&sample.Reach.Value.Opposed==2&&shiftObstacles!=null)
                sample.Silhouette=LegProjection.Compare(rig,pose,shiftObstacles,homeFeet,screenRight.Value,
                    screenUp.Value,change.RetainedPixels,change.ResolvedPixels,rendered);
            change.Geometry=sample;
            shiftObstacles=null;
            lastRailShift=change;
        }
    }
}
