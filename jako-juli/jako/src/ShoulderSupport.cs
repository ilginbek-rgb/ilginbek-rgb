using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // A displacement of the trunk in model units. Neither the toes nor
        // the grip selected by the motor are translated by this amount.
        double landingBalance,departingBalance,heldBalance;
        double releaseAt=double.PositiveInfinity;
        const double ReleaseSeconds=.25;

        // A foreshortened view under load is not a new measurement of
        // free shoulder width or tail reach. Use the same clearance as
        // SupportedYaw, in current pixels, until a free pose is available.
        bool RestrictedStance(){
            if(Travelling||Abroad||foldedInBranchUnits.IsEmpty)return false;
            if(heldBalance!=0||departingBalance!=0)return true;
            if(Peer==null||!Peer.Measured||branchScale<1)return false;
            var profile=FoldedAtScale(Rect.Empty);
            var anchor=homeFeet+displayed;
            double reach=Math.Max(-profile.Left,profile.Right)+4;
            return Peer.OccupiedBody.Any(p=>p.Bottom>=anchor.Y-.55*profile.Height&&
                p.Top<=anchor.Y+profile.Bottom&&p.Right>anchor.X-reach&&p.Left<anchor.X+reach);
        }

        bool FitShoulders(Point end,double dx,out double balance){
            balance=0;
            double shoulder=Math.Max(GripWidth*.5,.30*homeBody.Height);
            var core=new Rect(end.X-shoulder,end.Y-homeBody.Height,2*shoulder,homeBody.Height);
            var solids=Solids().ToArray();
            if(!SensoryTrace.Finite(dx)||dx==0)return false;
            int side=Math.Sign(dx);
            double needed=0;
            foreach(var p in solids){
                if(!NeighbourHabitat.Penetrates(core,p))continue;
                if(Peer==null||!Peer.Measured||!Peer.IsBodyPart(p)||Peer.Fixtures.Contains(p)||
                    (Nest!=null&&!Nest.BehindRails&&p==Nest.Body)||
                    parts==null||parts.Length!=BodyProjection.PartCount||parts[0].IsEmpty||
                    parts[BodyProjection.Feet].IsEmpty)return false;
                // Only a trailing shoulder can yield. Reserve both feet and
                // one screen pixel for rounding. A fixture cannot yield.
                double gap=side<0?p.Left-end.X:end.X-p.Right;
                if(gap<=GripWidth*.5)return false;
                needed=Math.Max(needed,shoulder-gap+1);
            }
            if(needed==0)return true;
            var axis=LeadAxis(branchScale);
            if(!SensoryTrace.Finite(axis.LengthSquared)||axis.X<=0)return false;
            double load=side*needed/axis.X;
            if(Math.Abs(load)>FlightPath.FootOffset-FootPose.TipPad)return false;
            core.Offset(load*axis);
            if(solids.Any(p=>NeighbourHabitat.Penetrates(core,p))||
                localFixtures!=null&&localFixtures.Any(p=>NeighbourHabitat.Penetrates(core,p)))return false;
            balance=load;
            return true;
        }

        struct BalanceSample {
            internal double Load,Residual,From,Change,Rate;
            internal bool Interrupted;
        }
        // Only a committed, continuous two-foot measurement has an
        // interval. Reading ahead to pose the mesh cannot create one.
        internal struct ShoulderTransfer {
            internal double From,Until,Amount,Rate;
        }
        ShoulderTransfer pressure;
        double sharedLoad;
        internal ShoulderTransfer ShoulderPressure(double from,double until){
            return pressure.From==from&&pressure.Until==until&&until>from?
                pressure:default(ShoulderTransfer);
        }

        // A newer publication need not be a new surface. Check all
        // intervening reports, including refinements and fixed objects.
        Rect[] compressedScene;
        IEnumerable<Rect> PressureSurfaces(){
            var bodies=Solids(true);
            return localFixtures==null?bodies:bodies.Concat(localFixtures);
        }
        bool SamePressureSurface(){
            // A mesh can refine an existing report in place.
            if(Peer==null||plantedPeer==null||compressedScene==null||
                !PressureSurfaces().SequenceEqual(compressedScene))return false;
            if(Peer==plantedPeer)return true;
            if(Peer.PublishedMs-plantedPeer.PublishedMs>3000||peerSamples.Count<2||
                peerSamples[peerSamples.Count-1]!=Peer)return false;
            for(int i=peerSamples.Count-1;i>=0;i--){
                var p=peerSamples[i];
                if(p==plantedPeer)return true;
                if(!p.SameMeasuredPose(plantedPeer)||p.Scale!=plantedPeer.Scale||
                    p.DepthPx!=plantedPeer.DepthPx||p.Body!=plantedPeer.Body||
                    p.Left!=plantedPeer.Left||p.Right!=plantedPeer.Right||p.Radius!=plantedPeer.Radius||
                    !p.Fixtures.SequenceEqual(plantedPeer.Fixtures)||
                    !p.RailBody.SequenceEqual(plantedPeer.RailBody))return false;
            }
            return false;
        }

        // A centred trunk exerts no lateral load. The range demonstrated
        // on this grip is still available to the same two planted feet.
        // Never reconstruct pressure from this range alone.
        double residual,provenReach;
        double bilateralAt=double.NegativeInfinity;
        internal double PerchedBalance(double now,Bird bird=null){return SampleBalance(now,bird).Load;}
        BalanceSample SampleBalance(double now,Bird bird){
            var sample=new BalanceSample{From=lastPartsAt};
            if(!SensoryTrace.Finite(now))return sample;
            bool settling=residual!=0&&SamePressureSurface();
            // A second pressure can arrive before the first one has
            // unloaded. Only the unused part of the same grip's range
            // remains available, and only on a fresh measurement.
            if(!settling&&double.IsPositiveInfinity(releaseAt)&&provenReach!=0&&
                Math.Abs(provenReach)>Math.Abs(heldBalance)&&provenReach*heldBalance>=0&&
                now>lastPartsAt&&now-lastPartsAt<=PoseContinuity&&
                Peer!=null&&Peer.Measured&&Peer!=plantedPeer&&(bird==null||StandingPose(bird.Action))){
                sample.Load=CompressedBalance(heldBalance,provenReach,out sample.Residual,true);
                sample.Change=sample.Load-heldBalance;
                return sample;
            }
            if(heldBalance==0)return sample;
            if(double.IsPositiveInfinity(releaseAt)){
                sample.Load=heldBalance;
                // Only the elastic margin can settle over time. Do not
                // extend it across a new surface, lost grip or pose gap.
                double dt=now-lastPartsAt;
                if(settling&&dt>=0&&dt<=PoseContinuity){
                    sample.Residual=residual*Math.Exp(-SupportSpring.Rate*dt);
                    sample.Change=residual-sample.Residual;
                    sample.Rate=SupportSpring.Rate;
                    sample.Load+=sample.Change;
                    if(sample.Load+sample.Residual==sample.Load)sample.Residual=0;
                }
            }else{
                sample.Interrupted=InterruptedRelease(now);
                if(sample.Interrupted){
                    double last=Unloading(neutralAt);
                    sample.Load=CompressedBalance(last,heldBalance,out sample.Residual);
                    sample.Change=sample.Load-last;
                }else sample.Load=Unloading(now);
            }
            return sample;
        }
        double Unloading(double now){
            return heldBalance*(1-FlightPath.SupportBlend(0,ReleaseSeconds,now-releaseAt));
        }

        // A new solid may already overlap the last projected shoulder,
        // even after unloading. Yield within the range measured on this
        // grip. The rail solver handles any remaining displacement.
        double CompressedBalance(double last,double limit,out double remaining,bool steady=false){
            remaining=0;
            if(last==limit||Travelling||Abroad||Blocked||gripShift!=0||uncertainWingLoad||
                plantedPeer==null||peerSamples.Count<2||peerSamples[peerSamples.Count-2]!=plantedPeer||
                Peer.PublishedMs-plantedPeer.PublishedMs>3000||previousParts==null||
                previousParts.Length!=BodyProjection.PartCount||previousParts[BodyProjection.Feet].IsEmpty)return last;
            var axis=LeadAxis(branchScale);
            if(!(axis.X>0)||!SensoryTrace.Finite(axis.LengthSquared))return last;
            var shape=hadTrunk?lastContactParts:previousParts;
            double sign=Math.Sign(limit),needed=0;
            foreach(var solid in Peer.RailBody){
                for(int i=0;i<shape.Length;i++){
                    var p=shape[i];
                    if(!NeighbourHabitat.Penetrates(p,solid))continue;
                    if(i==BodyProjection.Feet||Peer.WingEnvelope(solid))return last;
                    double gap=sign>0?solid.Right-p.Left:p.Right-solid.Left;
                    if(gap*2>p.Width+solid.Width)return last;
                    if(i==BodyProjection.Head||i==BodyProjection.Tail)continue;
                    needed=Math.Max(needed,gap);
                }
            }
            double reserve=Math.Abs(limit-last);
            if(needed<=0)return last;
            if(needed>reserve*axis.X)
                return steady&&SharedClearance(shape,axis*(limit-last),needed-reserve*axis.X)?limit:last;
            // Validate the entire excursion, including a compliant margin
            // no wider than one pad. Keep the rounding margin within it.
            // A projected silhouette has up to half a pixel of
            // quantisation error. Keep it in the compliant part of the
            // correction instead of moving a planted foot a full pixel.
            double pad=Math.Min(needed+.5,FootPose.TipPad*axis.X);
            double shift=Math.Min(reserve,(needed+pad)/axis.X);
            var delta=axis*(sign*shift);
            if(!CanYield(shape,delta,Peer.RailBody,true)||
                !CanYield(previousParts,delta,Peer.Fixtures,false)||
                !CanYield(previousParts,delta,localFixtures,false)||
                Nest!=null&&!Nest.BehindRails&&!CanYield(previousParts,delta,new[]{Nest.Body},false))return last;
            // On a steady grip there is no unloading ramp to arrest.
            // Allow a quarter pixel (mean absolute error under
            // uniform rounding), still inside the checked elastic margin.
            double clearance=steady?needed+Math.Min(.25,pad*.5):Math.Ceiling(needed);
            double instant=Math.Min(shift,clearance/axis.X);
            remaining=sign*(shift-instant);
            return last+sign*instant;
        }

        // At the limit of shoulder travel the old grip may no longer fit.
        // Test a combined displacement against the last measured surface.
        // This is a feasibility check only. Supported resolves the actual
        // slip from the newly projected body and the current solids.
        bool SharedClearance(Rect[] shape,Vector trunk,double excess){
            var line=SupportLine();
            if(line==null||line[line.Length-1].X<=line[0].X)return false;
            var feet=previousParts[BodyProjection.Feet];
            double margin=Math.Max(6,feet.Width*.55);
            // Check one extra pixel for rounding on the next projection.
            double distance=Math.Ceiling(excess);
            return FitsSlide(shape,trunk,line,margin,distance)&&FitsSlide(shape,trunk,line,margin,distance+1);
        }
        bool FitsSlide(Rect[] shape,Vector trunk,Point[] line,double margin,double distance){
            double x=plantedAt.X+Math.Sign(trunk.X)*distance;
            if(x<line[0].X+margin||x>line[line.Length-1].X-margin)return false;
            var slip=OnRail(line,x)-OnRail(line,plantedAt.X);
            var shown=new Vector(Math.Round(slip.X),Math.Round(slip.Y));
            if(!SensoryTrace.Finite(slip.LengthSquared)||shown.X*trunk.X<=0||
                Math.Max(slip.Length,shown.Length)>2*FootPose.DigitSpan*pixelsPerUnit)return false;
            return SharedSweep(shape,trunk,slip)&&SharedSweep(shape,trunk,shown);
        }
        bool SharedSweep(Rect[] shape,Vector trunk,Vector slip){
            // A disjoint foothold cannot inherit a loaded stance.
            var feet=previousParts[BodyProjection.Feet];var next=feet;next.Offset(slip);
            if(!NeighbourHabitat.Penetrates(feet,next))return false;
            return CanYield(shape,trunk+slip,Peer.RailBody,true,slip)&&
                CanYield(previousParts,trunk+slip,Peer.Fixtures,false,slip)&&
                CanYield(previousParts,trunk+slip,localFixtures,false,slip)&&
                (Nest==null||Nest.BehindRails||CanYield(previousParts,trunk+slip,new[]{Nest.Body},false,slip));
        }

        static bool CanYield(Rect[] shape,Vector delta,IEnumerable<Rect> solids,bool contact,Vector slip=default(Vector)){
            if(solids==null)return true;
            foreach(var solid in solids)for(int i=0;i<shape.Length;i++){
                var p=shape[i];if(p.IsEmpty)continue;
                bool feet=i==BodyProjection.Feet;
                if(feet&&slip.LengthSquared==0)continue;
                var end=p;end.Offset(feet?slip:delta);
                if(NeighbourHabitat.Penetrates(end,solid))return false;
                if(!feet&&contact&&NeighbourHabitat.Penetrates(p,solid))continue;
                if(NeighbourHabitat.Blocks(p,end,solid))return false;
                if(!feet&&slip.LengthSquared>0){
                    var bent=p;bent.Offset(delta-slip);
                    if(NeighbourHabitat.Blocks(p,bent,solid)||NeighbourHabitat.Blocks(bent,end,solid))return false;
                }
            }
            return true;
        }

        // The lean is relative to the midpoint of the two grips. Move
        // only the load shared by both feet. This leaves the first grasp,
        // airborne toes and the total impulse of the landing unchanged.
        internal void ShareShoulderLoad(Bird bird,BirdMotion pose){
            var left=pose.Feet[0];var right=pose.Feet[1];
            sharedLoad=Math.Min(left.Load,right.Load);
            bilateralAt=!pose.RestingSupport&&!pose.Crossing&&!bird.Moving&&
                left.Load>0&&right.Load>0&&left.Lift==0&&right.Lift==0?
                pose.SampledAt:double.NegativeInfinity;
            if(pose.RestingSupport||!pose.Crossing&&bird.Moving)return;
            double offset=pose.Crossing?FlightBalance(LegProgress(bird)):pose.BodyLead;
            if(offset==0||!(Math.Abs(offset)<FlightPath.FootOffset))return;
            if(sharedLoad<=0||left.Lift>0||right.Lift>0)return;
            double transfer=sharedLoad*(offset/FlightPath.FootOffset);
            left.Load-=transfer;right.Load+=transfer;
        }

        void BeginBalance(double now,double arrival){
            // Leave from the load actually held at the support. A contact
            // first observed during launch cannot extend a stationary grip.
            pressure=default(ShoulderTransfer);compressedScene=null;
            departingBalance=Peer!=plantedPeer&&double.IsPositiveInfinity(releaseAt)?
                heldBalance:PerchedBalance(now);
            landingBalance=arrival;
            heldBalance=residual=provenReach=0;
            releaseAt=double.PositiveInfinity;neutralAt=double.NegativeInfinity;
        }

        double FlightBalance(double leg){
            return departingBalance*(1-FlightPath.SupportBlend(0,FlightPath.DriveEnd,leg))+
                landingBalance*FlightPath.SupportBlend(FlightPath.DriveEnd,
                    FlightPath.ExtensionStart-FlightPath.GraspInterval,leg);
        }

        void LandBalance(bool placed){
            pressure=default(ShoulderTransfer);compressedScene=null;
            heldBalance=placed?landingBalance:0;
            landingBalance=departingBalance=residual=provenReach=0;
            releaseAt=double.PositiveInfinity;neutralAt=double.NegativeInfinity;
        }

        // Last neutral silhouette at the planted grip, excluding the feet.
        // A fresh surface can arrive after this projection but before the
        // next pose. Do not extrapolate unloading through that surface.
        readonly Rect[] neutralStance=new Rect[BodyProjection.Feet+1];
        double neutralAt=double.NegativeInfinity;
        void ProjectNeutral(double current){
            var end=homeFeet+displayed;
            double height=foldedAtFeet.Height*ProjectionRatio(launchScale);
            double shoulder=Math.Max(GripWidth*.5,.30*height);
            neutralStance[BodyProjection.Feet]=new Rect(end.X-shoulder,end.Y-height,2*shoulder,height);
            var offset=displayed-current*LeadAxis(branchScale);
            for(int i=0;i<BodyProjection.Feet;i++){
                var region=parts[i];if(!region.IsEmpty)region.Offset(offset);
                neutralStance[i]=region;
            }
        }
        bool NeutralBlocked(NeighbourHabitat sample){
            foreach(var solid in sample.OccupiedBody)
                foreach(var region in neutralStance)
                    if(NeighbourHabitat.Penetrates(region,solid))return true;
            return false;
        }
        bool NeedsBalance(){
            if(NeutralBlocked(Peer))return true;
            // A single packet can outlast the unloading ramp. Require
            // clearance in the previous distinct measurement too, without
            // using it for collision resolution or route planning.
            int last=peerSamples.Count-1;
            if(last<=0||peerSamples[last]!=Peer)return false;
            var prior=peerSamples[last-1];
            return prior.Measured&&Peer.PublishedMs-prior.PublishedMs<=3000&&NeutralBlocked(prior);
        }
        bool InterruptedRelease(double now){
            return now>neutralAt&&now-neutralAt<=PoseContinuity&&Peer!=null&&Peer.Measured&&NeutralBlocked(Peer);
        }

        void SenseBalance(Bird bird,BalanceSample sample,bool sameGrip){
            if(Travelling||heldBalance==0&&provenReach==0)return;
            double now=bird.ObservationTime;
            double current=sample.Load;
            bool releasing=!double.IsPositiveInfinity(releaseAt);
            if(!SensoryTrace.Finite(now)||now<neutralAt||releasing&&now<releaseAt)return;
            // Keep the largest supported displacement, not the most
            // recent one. Smaller successive contacts on this same grip
            // must neither erode the reach nor add up to a larger one.
            bool supported=bilateralAt==now&&StandingPose(bird.Action)&&!Abroad&&!Blocked&&
                !uncertainWingLoad&&gripShift==0&&plantedPeer!=null;
            if(!supported||!sameGrip){
                provenReach=0;
                pressure=default(ShoulderTransfer);
            }else if(sample.From<now){
                pressure=new ShoulderTransfer{From=sample.From,Until=now,Rate=sample.Rate,
                    Amount=sharedLoad*(sample.Change/FlightPath.FootOffset)};
            }
            if(supported&&Math.Abs(current)>Math.Abs(provenReach))provenReach=current;
            if(sample.Residual==0)compressedScene=null;
            if(current==0){
                heldBalance=residual=0;
                releaseAt=double.PositiveInfinity;neutralAt=double.NegativeInfinity;
                return;
            }
            residual=0;
            neutralAt=double.NegativeInfinity;
            if(!bird.Moving&&parts!=null&&parts.Length==BodyProjection.PartCount){
                // Neutralise the *remaining* lean, not the original
                // landing load. Geometry already includes the transfer.
                ProjectNeutral(current);
                if(Peer!=null&&Peer.Measured&&NeedsBalance()){
                    heldBalance=current;
                    if(!Blocked&&!uncertainWingLoad&&gripShift==0&&plantedPeer==Peer){
                        residual=sample.Residual;
                        if(residual!=0&&sample.Rate==0)compressedScene=PressureSurfaces().ToArray();
                    }
                    releaseAt=double.PositiveInfinity;
                    return;
                }
                neutralAt=now;
            }
            // If the new pose itself cleared the constraint, continue
            // from the last rendered load, never from a missed interval.
            if(!releasing||sample.Interrupted){heldBalance=current;releaseAt=now;}
        }
    }
}
