using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Transient geometry. It carries no reward, preference or information about another bird's mind.
    internal sealed partial class RoomTravel
    {
        internal NeighbourHabitat Peer,Nest;
        internal NestObservation NestReport=new NestObservation();
        // Navigation can keep a newer obstacle when a delayed packet arrives.
        // A contact interval requires the current observation from the reader.
        internal NeighbourHabitat ContactSample {get;private set;}
        readonly List<NeighbourHabitat> peerSamples=new List<NeighbourHabitat>();
        WireScene peerMesh,verifiedMesh;
        NeighbourHabitat verifiedPose;
        internal void MatchSurface(WireScene mesh,DateTime now){
            peerMesh=mesh;
            if(mesh==null||Peer==null||verifiedMesh!=null&&(!verifiedMesh.Current(Peer,now)||!Peer.SameMeasuredPose(verifiedPose))){
                verifiedMesh=null;verifiedPose=null;
            }
            if(Peer==null)return;
            // Geometry and pose packets are asynchronous. Keep the last confirmed
            // outline for an unchanged pose while its successor awaits a bracket.
            Peer.Outline=verifiedMesh==null?null:verifiedMesh.Outline;
            if(mesh==null||mesh.Outline==null||!mesh.Current(Peer,now)||!Peer.ContainsOutline(mesh.Outline.Bounds)){
                Peer.ClearRailSurface();return;
            }
            long stamp=NeighbourHabitat.Milliseconds(mesh.At);
            // Both reports surrounding the mesh must agree with today's pose.
            // A delayed wing or tail never makes a moving bird permeable.
            var before=peerSamples.LastOrDefault(s=>s.PublishedMs<=stamp);
            var after=peerSamples.FirstOrDefault(s=>s.PublishedMs>=stamp);
            if(before==Peer&&after==null&&Peer.Outline==null&&stamp-before.PublishedMs<=1200&&
                Peer.AwaitRailPose(mesh.Outline,NeighbourHabitat.Milliseconds(now)))return;
            Peer.ClearRailSurface();
            if(before==null||after==null||stamp-before.PublishedMs>1200||after.PublishedMs-stamp>1200)return;
            if(Peer.SameMeasuredPose(before)&&Peer.SameMeasuredPose(after)){
                verifiedMesh=mesh;verifiedPose=Peer;Peer.Outline=mesh.Outline;
            }else if(Peer.Outline==null)Peer.MatchBack(mesh.Outline,stamp,peerSamples,before);
        }
        internal void UpdatePeer(NeighbourHabitat sample){
            ContactSample=sample!=null&&Peer!=null&&sample.Session==Peer.Session&&sample.PublishedMs<Peer.PublishedMs?null:sample;
            if(sample==null||Peer==null||sample.Session!=Peer.Session){
                peerSamples.Clear();peerMesh=verifiedMesh=null;verifiedPose=null;
                ForgetWingSweep();
                observedWater=null;Rim=null;wetAt=double.NegativeInfinity;
            }
            if(sample!=null&&peerSamples.Count>0&&sample.PublishedMs<=peerSamples[peerSamples.Count-1].PublishedMs){
                if(peerMesh!=null)MatchSurface(peerMesh.Current(Peer,DateTime.UtcNow)?peerMesh:null,DateTime.UtcNow);
                return;
            }
            Peer=sample;if(sample==null)return;
            Peer.ClearRailSurface();
            peerSamples.Add(sample);
            peerSamples.RemoveAll(s=>sample.PublishedMs-s.PublishedMs>5000);
            if(peerSamples.Count>32)peerSamples.RemoveAt(0);
            if(peerMesh!=null)MatchSurface(peerMesh,DateTime.UtcNow);
        }
        internal PerchSight[] Sights=new PerchSight[0];
        internal PerchSight[] EyeSupports=new PerchSight[0];
        internal double[] ResidentSight;
        internal DateTime ResidentSightAt;
        IEnumerable<PerchSight> Supports {get{return EyeSupports.Concat(Sights);}}
        PerchSight intended;
        NeighbourHabitat launchSupport;
        internal Rect Seen=Rect.Empty;
        internal DateTime SeenAt;
        internal bool Abroad,Travelling,Blocked;
        internal bool Touchdown {get;private set;}
        bool outbound,recovering;
        string supportSession;
        internal string GripSession {get{return Abroad?supportSession:null;}}
        // CheckSupport can move the perch before the next body projection.
        // Keep only the displacement not yet included in 'displayed'.
        double pendingSupportX;
        BranchReport measuredSupport;
        SupportSpring supportSpring;
        double gripFraction;
        Point lastSupport;
        Place perchStation;
        // Read-only support report for the shared physical scene. Passing in
        // front of the opening does not put the body on its interior bough.
        internal bool InHollow {get{return Abroad&&!Travelling&&!Blocked&&Nest!=null&&Nest.Hollow&&
            !String.IsNullOrEmpty(supportSession)&&supportSession==Nest.Session;}}
        // Orthographic X/Y remain in desktop pixels. Z belongs to the actual
        // support, never to the body of a visitor on a different branch.
        double fromDepth,toDepth;
        double DepthAt(double u){
            if(gripClock.HasDepth&&u>0&&u<1)return gripClock.DepthAtTime(TimeAtDistance(u));
            return fromDepth+(toDepth-fromDepth)*AviaryGeometry.Smooth(0,1,u);
        }
        internal double Depth(Bird bird){
            return Travelling?DepthAt(AirProgress(LegProgress(bird))):Abroad?toDepth:0;
        }
        internal bool CanReachHome {get{return !Abroad&&!Travelling&&!Blocked&&displayed.LengthSquared<4;}}
        internal bool HasFootReference(BirdMotion pose){
            // Flight without load is a known absence of contact. A missing
            // landing surface or a collision correction is unknown instead.
            if(pose.Feet[0].Load<=0&&pose.Feet[1].Load<=0)return true;
            if(Blocked)return false;
            bool remote=Abroad;
            if(Travelling){
                if(pose.Progress<.5)remote=launchSupport!=null;
                else{
                    if(!Touchdown)return false;
                    remote=outbound;
                }
            }else if(!Abroad&&!CanReachHome)return false;
            foreach(var f in pose.Feet)if(f.Load>0){
                if(remote){
                    if(!(f.RemoteWeight>=.99&&f.RemoteRadius>0&&f.RemoteRight>f.RemoteLeft)||
                        !SensoryTrace.Finite(f.RemoteLeft)||!SensoryTrace.Finite(f.RemoteRight))return false;
                }else if(f.RemoteWeight>0)return false;
            }
            return true;
        }
        // Retain the report for the wood, not the visitor's changing outline.
        // The peer's depth describes its body. The hollow's depth is fixed
        // to the support itself.
        struct BranchReport {
            internal readonly string Session;
            internal readonly long At;
            readonly Point left,right;
            readonly double radius,measuredUnit;
            readonly double? depth;
            internal BranchReport(NeighbourHabitat surface,double unit){
                Session=surface.Session;At=surface.PublishedMs;
                measuredUnit=unit;
                left=surface.Left;right=surface.Right;radius=surface.Radius;
                depth=surface.Hollow?(double?)surface.DepthPx:null;
            }
            internal bool Matches(NeighbourHabitat other){
                return SameWood(other)&&At==other.PublishedMs;
            }
            internal bool SameWood(NeighbourHabitat other){
                return other!=null&&Session==other.Session&&
                    left==other.Left&&right==other.Right&&radius==other.Radius&&
                    depth==(other.Hollow?(double?)other.DepthPx:null);
            }
            internal bool ContinuesAt(NeighbourHabitat next,double fraction,Point previous,Point point,
                                      double unit,PlantarSense soles,double now,double poseAt){
                if(At<=0||Session!=next.Session||next.PublishedMs<=At||next.PublishedMs-At>3000||
                    depth!=(next.Hollow?(double?)next.DepthPx:null)||radius!=next.Radius||
                    !(unit>0&&SensoryTrace.Finite(unit)))return false;
                var before=right-left;var after=next.Right-next.Left;
                // Only a turn of the same piece of wood can explain a large
                // midpoint shift. Reject changed spans, endpoints in reverse
                // order and a second displacement before the next measurement.
                if(Math.Abs(before.X)<1||Math.Abs(after.X)<1||before.X*after.X<=0||
                    Math.Abs(before.Length-after.Length)>=unit*FootPose.TipPad||
                    (left+before*fraction-previous).Length>1e-6)return false;
                var shift=point-previous;
                if(shift.Length>=2*radius)return false;
                bool holds=false;
                for(int i=0;i<2;i++){
                    double x;
                    if(!soles.LoadedPalm(i,now,poseAt,out x))continue;
                    // Compare the recorded pressure centre at its original
                    // scale. A rescaled view can invalidate the correspondence.
                    if(!(Math.Abs(x*(unit-measuredUnit))<FootPose.TipPad*unit))return false;
                    double prior=x*measuredUnit/before.X,current=x*unit/after.X;
                    if(fraction+prior< -1e-9||fraction+prior>1+1e-9||
                        fraction+current< -1e-9||fraction+current>1+1e-9)return false;
                    // The cylinder sections must still overlap at every
                    // loaded palm. One must remain within the original radius.
                    double distance=(shift+after*current-before*prior).Length;
                    if(!(distance<2*radius))return false;
                    if(distance<=radius)holds=true;
                }
                return holds;
            }
        }
        // A step in measured support height is a change of base, not an
        // instantaneous translation of the bird's mass. Keep the transient
        // in world units. Never interpolate the shared wood or the soles.
        struct SupportSpring {
            internal const double Rate=25; // inverse seconds in the mechanical model
            BranchReport wood;
            double at,offset,velocity,pending;
            internal void Move(BranchReport next,double step,double measuredAt){
                if(wood.Session!=next.Session||at!=measuredAt||pending!=0){
                    this=default(SupportSpring);
                    at=measuredAt;
                }
                wood=next;
                pending=step;
            }
            internal double Sample(BirdMotion motion,NeighbourHabitat surface,double up){
                if(wood.Session==null)return 0;
                double dt=motion.SampledAt-at;
                if(!wood.SameWood(surface)||surface.PublishedMs<wood.At||
                    !(dt>=0&&dt<=.125+SensoryTrace.TimeTolerance&&up>=.1&&up<=1)||
                    !(motion.Feet[0].Load>0||motion.Feet[1].Load>0)){
                    this=default(SupportSpring);return 0;
                }
                // Exact critically damped response between observations.
                // Consume each base displacement on its first posed frame.
                if(dt>0){
                    double c=velocity+Rate*offset,decay=Math.Exp(-Rate*dt);
                    offset=(offset+c*dt)*decay;
                    velocity=(velocity-Rate*c*dt)*decay;
                    at=motion.SampledAt;
                }
                if(pending!=0){
                    offset+=pending/up;
                    pending=0;
                }
                double limited=FeedingPose.LegTravel(motion,offset);
                // Discard travel beyond a joint stop. After a rapid reversal
                // the old velocity must not carry the load past equilibrium.
                if(limited==0||limited!=offset)velocity=0;
                else if(velocity*limited<0&&Math.Abs(velocity)>Rate*Math.Abs(limited))velocity=-Rate*limited;
                offset=limited;
                if(Math.Abs(offset)<1e-8&&Math.Abs(velocity)<1e-7)this=default(SupportSpring);
                return offset;
            }
        }
        // Read after collision resolution. A pose usable for display can
        // still describe the previous grip, or an out-of-order publication.
        // In that case there is no pressure measurement for this frame.
        internal bool HasFootMeasurement(BirdMotion pose,DateTime utc){
            if(!HasFootReference(pose))return false;
            if(pose.Feet[0].Load<=0&&pose.Feet[1].Load<=0)return true;
            if(uncertainWingLoad)return false;
            // During push-off supportSession may already name a different
            // branch. Check the wood still under the loaded toes.
            bool departing=Travelling&&pose.Progress<.5;
            string session=supportSession;
            if(departing){
                if(launchSupport==null)return true;
                session=launchSupport.Session;
            }else if(Travelling?!outbound:!Abroad)return true;
            // A self-contained support has no publication clock.
            if(String.IsNullOrEmpty(session))return !departing;
            var surface=Surface(session);
            if(surface==null||surface.PublishedMs<=0)return false;
            long age=NeighbourHabitat.Milliseconds(utc)-surface.PublishedMs;
            if(age<0||age>3000)return false;
            var report=new BranchReport(surface,pixelsPerUnit);
            if(surface==Peer&&peerSamples.Count!=0&&!report.Matches(ContactSample))return false;
            if(surface.Session==measuredSupport.Session&&report.At<=measuredSupport.At&&
                !measuredSupport.Matches(surface))return false;
            measuredSupport=report;
            var grip=homeFeet+displayed;
            double gripX=grip.X,unit=pixelsPerUnit;
            var span=surface.Right-surface.Left;
            if(!(unit>0&&SensoryTrace.Finite(unit)&&Math.Abs(span.X)>=1))return false;
            double depth=surface.Hollow?surface.DepthPx:0;
            if(!(Math.Abs(depth-(departing?fromDepth:toDepth))<FootPose.TipPad*unit))return false;
            double slope=span.Y/span.X;
            double heightError=(surface.Left.Y-grip.Y+(gripX-surface.Left.X)*slope)/unit;
            double left=Math.Min(surface.Left.X,surface.Right.X),right=Math.Max(surface.Left.X,surface.Right.X);
            foreach(var foot in pose.Feet)if(foot.Load>0){
                // Compare in world units, before rounding a desktop window.
                // A late correction at the edge can unload a whole digit.
                if(!(Math.Abs(foot.RemoteLeft-pose.X-(left-gripX)/unit)<FootPose.TipPad&&
                    Math.Abs(foot.RemoteRight-pose.X-(right-gripX)/unit)<FootPose.TipPad&&
                    Math.Abs(foot.RemoteRadius-surface.Radius/unit)<FootPose.TipPad&&
                    foot.OnMeasuredBranch(pose.X,heightError,slope)))return false;
            }
            return true;
        }
        Vector restOffset,to;
        Rect previous=Rect.Empty,homeBody=Rect.Empty;
        Rect[] parts,previousParts;
        // The touch projection already groups every triangle of part zero
        // into one or more stable patches. Leave the public body bands and
        // the flight planner's silhouette intact.
        static readonly int[] TrunkSites={(int)ContactSite.Body,(int)ContactSite.LeftWing,(int)ContactSite.RightWing,
            ContactSweep.BodyBands,ContactSweep.BodyBands+1,ContactSweep.BodyBands+2};
        readonly Rect[] contactParts=new Rect[BodyProjection.PartCount+TrunkSites.Length-1];
        readonly Rect[] lastContactParts=new Rect[BodyProjection.PartCount+TrunkSites.Length-1];
        bool hasTrunk,hadTrunk;
        // The fixed skull, upper bill and moving jaw each have a stable
        // triangle assignment in Plumage. Keep the public head box intact.
        static readonly int[] HeadSites={(int)ContactSite.Head,(int)ContactSite.Beak,ContactSweep.Jaw};
        readonly Rect[] strideParts=new Rect[BodyProjection.PartCount+TrunkSites.Length+HeadSites.Length-2];
        readonly Rect[] lastStride=new Rect[BodyProjection.PartCount+TrunkSites.Length+HeadSites.Length-2];
        bool hasStride,hadStride,hadFlightHead;
        readonly Rect[] headEdges=new Rect[HeadSites.Length],lastHeadEdges=new Rect[HeadSites.Length];
        bool hasHeadEdges,hadHeadEdges;
        // The shared body still has one tail band. Keep the local, ordered
        // feather strips for sweeps between two measured flight poses only.
        readonly Rect[] tailPanels=new Rect[TailFeathers.PanelCount],lastTail=new Rect[TailFeathers.PanelCount];
        readonly Rect[] proposedTail=new Rect[TailFeathers.PanelCount];
        bool hasTail,hadTail,hasMesh,hadMesh;
        readonly Point[] tailMesh=new Point[TailFeathers.VertexCount],lastMesh=new Point[TailFeathers.VertexCount];
        readonly Point[] proposedMesh=new Point[TailFeathers.VertexCount];
        Point homeFeet;
        // Contact along the resident branch is one-dimensional. Keep the grip
        // when the neighbouring silhouette changes instead of pushing against
        // the same occupied location on every frame.
        Point[] rail;
        Rect[] localFixtures;
        double gripShift,gripHeight;
        Vector GripOffset(Point[] line,double x,double weight=1){
            return OnRail(line,x+gripShift*weight)-OnRail(line,x)+new Vector(0,gripHeight*weight);
        }
        NeighbourHabitat plantedPeer;
        Point plantedAt;
        // Freeze the overlap on this body, not the entire remote wing. A
        // second pass over another site is not evidence of sustained load.
        struct WingPatch {
            internal Rect Area,Envelope;
            internal int Site;
            internal bool Gap;
            internal bool Continues(WingPatch previous){
                // Site -1 is the unsplit torso. Only its own finer patches
                // can match it when trunk detail changes between samples.
                return (Site==previous.Site||Site==-1&&Trunk(previous.Site)||
                    previous.Site==-1&&Trunk(Site))&&NeighbourHabitat.Penetrates(Area,previous.Area);
            }
            static bool Trunk(int site){return site==0||site>=BodyProjection.PartCount;}
        }
        List<WingPatch> heldWing=new List<WingPatch>(),nextWing=new List<WingPatch>();
        bool uncertainWingLoad;
        internal bool UncertainHomeLoad {get{return uncertainWingLoad&&CanReachHome&&
            Peer!=null&&Peer==plantedPeer&&Peer.Outline==null&&ContactSample!=null&&
            Peer.PublishedMs==ContactSample.PublishedMs&&Peer.SameMeasuredPose(ContactSample);}}
        void ForgetWingSweep(){
            plantedPeer=null;uncertainWingLoad=false;heldWing.Clear();nextWing.Clear();
        }
        // A grazing projection can flicker at a pixel boundary while the
        // toes stay put. Keep only the original patch, never the clear frame
        // as a pressure reading from the wing. A new report ends this grace.
        bool NearWingEdge(WingPatch prior,Rect[] regions,Vector shown){
            var shape=ContactShape(regions,prior.Envelope);
            int i=prior.Site<0?0:prior.Site;
            if(i>=shape.Length||shape[i].IsEmpty||i==0&&(prior.Site<0)!=(shape==regions))return false;
            var part=shape[i];part.Offset(shown);
            double pixel=Math.Max(1,Peer.Scale);
            part.Inflate(pixel,pixel);
            return part.Contains(prior.Area);
        }
        // Two projected wings can cover different sites in the same report.
        // A continuing overlap at one cannot turn a brief loss at the other
        // into a new impact. Pressure is still unknown while either covers us.
        void TrackWingEdges(Rect[] regions,Vector shown,HeadContour head,bool continuous){
            bool anchored=continuous&&homeFeet+shown==plantedAt;
            Rect envelope=Rect.Empty;
            bool covered=false;
            for(int i=heldWing.Count-1;i>=0;i--){
                var prior=heldWing[i];
                if(prior.Envelope!=envelope){
                    envelope=prior.Envelope;
                    covered=uncertainWingLoad&&OverlapsPart(regions,shown,envelope,head);
                }
                if(!covered&&(!anchored||!NearWingEdge(prior,regions,shown))){
                    heldWing.RemoveAt(i);continue;
                }
                prior.Gap=!covered;
                heldWing[i]=prior;
            }
        }
        double? loadedRailX;
        bool shiftedInTransit;
        bool measuredDishes;
        double[] dishReach;
        internal void SetRail(Point[] samples,Rect[] fixtures,bool modelDishes=false){
            rail=samples;localFixtures=fixtures;measuredDishes=modelDishes;
        }
        bool ClearOfDish(int part,Vector delta,Rect solid,Vector? start=null){
            if(!measuredDishes||dishReach==null||dishReach.Length!=3*BodyProjection.PartCount||
                part>=BodyProjection.PartCount||!screenRight.HasValue||!screenUp.HasValue)return false;
            double extent=dishReach[part];
            if(!SensoryTrace.Finite(extent))return false;
            var moved=screenRight.Value*delta.X-screenUp.Value*delta.Y;
            const double back=PerchFurniture.DishZ-PerchFurniture.RimRadius;
            const double top=PerchFurniture.Bottom+.221*PerchFurniture.Depth;
            double change=moved.Z-moved.Y;
            // A whole linear sweep needs one separating plane in common.
            // Its closest approach on each plane is at one of the endpoints.
            var prior=start.HasValue?screenRight.Value*start.Value.X-screenUp.Value*start.Value.Y:moved;
            double initial=prior.Z-prior.Y;
            if(extent+Math.Max(change,initial)<back-top)return true;
            // A corner of the trunk's screen box may appear to cover the
            // lip. Test oblique support planes against the full round rim.
            if(localFixtures.Length!=2)return false;
            double x=solid==localFixtures[0]?PerchFurniture.FoodX:PerchFurniture.WaterX;
            double bound=PerchFurniture.DishZ-top-Math.Sqrt(2)*PerchFurniture.RimRadius;
            return dishReach[BodyProjection.PartCount+part]+Math.Max(change-moved.X,initial-prior.X)<bound-x||
                dishReach[2*BodyProjection.PartCount+part]+Math.Max(change+moved.X,initial+prior.X)<bound+x;
        }
        bool HitsFixture(Rect[] regions,Vector offset,Vector? start=null){
            if(localFixtures==null||localFixtures.Length==0)return false;
            for(int i=0;i<regions.Length;i++){
                if(regions[i].IsEmpty)continue;
                var end=regions[i];end.Offset(offset);
                var first=regions[i];if(start.HasValue)first.Offset(start.Value);
                foreach(var solid in localFixtures){
                    if(!NeighbourHabitat.Penetrates(end,solid)&&
                        (!start.HasValue||!NeighbourHabitat.Blocks(first,end,solid)))continue;
                    if(!ClearOfDish(i,offset,solid,start))return true;
                }
            }
            return false;
        }
        internal static Point OnRail(Point[] points,double x){
            int last=points.Length-1;
            double t=Life.Unit((x-points[0].X)/(points[last].X-points[0].X))*last;
            int i=Math.Min(last-1,(int)t);
            return points[i]+(points[i+1]-points[i])*(t-i);
        }
        bool OverlapsPart(Rect[] regions,Vector shift,Rect obstacle,HeadContour head,bool stride=false){
            var shape=stride&&StrideSurface(obstacle)?strideParts:ContactShape(regions,obstacle);
            for(int i=0;i<shape.Length;i++){
                var moved=shape[i];if(moved.IsEmpty)continue;
                moved.Offset(shift);
                if(NeighbourHabitat.Penetrates(moved,obstacle)&&
                    (head==null||i!=BodyProjection.Head||head.Intersects(obstacle,shift)))return true;
            }
            return false;
        }
        bool Overlap(Rect[] regions,Vector shift,Rect[] solids,HeadContour head=null,bool stride=false){
            if(solids!=null)foreach(var obstacle in solids)
                if(OverlapsPart(regions,shift,obstacle,head,stride))return true;
            return false;
        }
        bool CrossesSolid(Rect[] regions,Vector from,Vector to,Rect[] solids){
            if(solids==null)return false;
            foreach(var solid in solids){
                var shape=ContactShape(regions,solid);
                bool dish=solids==localFixtures&&regions==parts&&shape==regions&&measuredDishes;
                for(int i=0;i<shape.Length;i++){
                    var region=shape[i];if(region.IsEmpty)continue;
                    var start=region;start.Offset(from);
                    var end=region;end.Offset(to);
                    if(!NeighbourHabitat.Blocks(start,end,solid))continue;
                    if(dish&&ClearOfDish(i,to,solid,from))continue;
                    if(!NeighbourHabitat.Penetrates(start,solid))return true;
                    // Under pressure the toes may slip out on the contacting
                    // side. An empty grip beyond the far face is unreachable.
                    double side=(start.Left+start.Right)-(solid.Left+solid.Right);
                    if(side*(to.X-from.X)<0&&
                        (start.Left<solid.Left&&end.Left>=solid.Right||
                         start.Right>solid.Right&&end.Right<=solid.Left))return true;
                }
            }
            return false;
        }
        Point[] SupportLine(){
            if(Travelling)return null;
            var remote=Abroad?Surface(supportSession):null;
            if(Abroad&&remote==null||!Abroad&&(rail==null||rail.Length<2))return null;
            return Abroad?new[]{remote.Left,remote.Right}:rail;
        }
        bool GripProjection(Point feet,out Vector hold,out Vector shift){
            hold=shift=new Vector();
            var line=SupportLine();
            if(line==null||!(line[line.Length-1].X>line[0].X))return false;
            double x=feet.X+restOffset.X;
            hold=restOffset+GripOffset(line,x,shiftedInTransit?0:1);
            shift=new Vector(Math.Round(hold.X),Math.Round(hold.Y));
            return true;
        }
        internal bool StationaryGrip(Point feet,out Vector shift){
            Vector hold;
            return GripProjection(feet,out hold,out shift);
        }
        // A newly reported wing box can span both already loaded feet in one
        // packet. Its depth and pressure are unknown. Only keep an existing
        // foothold under that sweep. Never open a path through the wing.
        bool SingleWingSweep(Rect[] regions,Vector shown,Rect[] solids,HeadContour head){
            if(plantedPeer==null||Peer==null||Peer.Outline!=null||previousParts==null||
                (homeFeet+shown-plantedAt).LengthSquared>1||peerSamples.Count<2||
                peerSamples[peerSamples.Count-1]!=Peer)return false;
            bool repeat=Peer==plantedPeer;
            if(repeat){
                if(heldWing.Count==0)return false;
            }else if(peerSamples[peerSamples.Count-2]!=plantedPeer||
                     Peer.PublishedMs-plantedPeer.PublishedMs>3000)return false;
            foreach(var solid in solids){
                if(!OverlapsPart(regions,shown,solid,head))continue;
                if(!Peer.WingEnvelope(solid)||Nest!=null&&solid==Nest.Body)return false;
                if(repeat){
                    bool found=false,gap=false;
                    foreach(var prior in heldWing)if(prior.Envelope==solid){
                        found=true;gap=prior.Gap;break;
                    }
                    if(!found)return false;
                    if(!gap)continue;
                    if(homeFeet+shown!=plantedAt)return false;
                }else if(!OverlapsPart(previousParts,new Vector(),solid,null))return false;
                var shape=ContactShape(regions,solid);
                for(int i=0;i<shape.Length;i++){
                    var part=shape[i];if(part.IsEmpty)continue;
                    part.Offset(shown);
                    if(!NeighbourHabitat.Penetrates(part,solid)||
                        i==BodyProjection.Head&&head!=null&&!head.Intersects(solid,shown))continue;
                    var patch=new WingPatch{Area=Rect.Intersect(part,solid),Envelope=solid,
                        Site=i==0&&shape==regions?-1:i};
                    if(repeat){
                        // Re-entry must fit entirely inside this same site's
                        // original uncertainty. No new space can be gained.
                        bool known=false;
                        foreach(var prior in heldWing)
                            if(prior.Site==patch.Site&&prior.Envelope==solid&&prior.Area.Contains(patch.Area)){
                                known=true;break;
                            }
                        if(!known)return false;
                        continue;
                    }
                    foreach(var prior in heldWing)if(patch.Continues(prior))return false;
                    nextWing.Add(patch);
                }
            }
            return repeat||nextWing.Count!=0;
        }
        // Session-only observation of the solver's offset relative to the
        // previously retained grip. No changes in the anchor or the pose
        // are counted as a shift. A pending wing is context, not a cause.
        [Flags]
        internal enum RailSurfaceKind { None=0,WingBox=1,PeerShape=2,Fixture=4,Nest=8,Other=16 }
        [Flags]
        internal enum RailArea { None=0,Body=1,Head=2,Wing=4,Tail=8,Legs=16 }
        // After selection only. Which projected parts would still overlap
        // a peer wing box one horizontal pixel short of the chosen offset?
        // This is the rounded position on the rail, not a second solver.
        RailArea WingInset(Rect[] regions,Vector offset,Rect[] solids,HeadContour head){
            var result=RailArea.None;
            foreach(var solid in solids){
                if(!Peer.WingEnvelope(solid))continue;
                var shape=ContactShape(regions,solid);
                for(int i=0;i<shape.Length;i++){
                    if(shape[i].IsEmpty||!NeighbourHabitat.Penetrates(Rect.Offset(shape[i],offset),solid))continue;
                    if(i==BodyProjection.Head){
                        if(head==null||head.Intersects(solid,offset))result|=RailArea.Head;
                    }else if(i==BodyProjection.Feet)result|=RailArea.Legs;
                    else if(i==BodyProjection.Tail)result|=RailArea.Tail;
                    else if(i>=BodyProjection.LeftWing&&i<BodyProjection.Feet)result|=RailArea.Wing;
                    else if(i>=BodyProjection.PartCount){
                        int site=TrunkSites[i-BodyProjection.PartCount+1];
                        result|=site==(int)ContactSite.LeftWing||site==(int)ContactSite.RightWing?RailArea.Wing:RailArea.Body;
                    }else result|=RailArea.Body;
                }
            }
            return result;
        }
        RailSurfaceKind ShiftSurfaces(Rect[] regions,Vector at,Rect[] solids,HeadContour head,out NeighbourHabitat.BowlKind bowls){
            bowls=NeighbourHabitat.BowlKind.None;
            var result=RailSurfaceKind.None;
            foreach(var solid in solids){
                if(!OverlapsPart(regions,at,solid,head))continue;
                if(Nest!=null&&solid==Nest.Body)result|=RailSurfaceKind.Nest;
                else if(Peer!=null&&Array.IndexOf(Peer.Fixtures,solid)>=0){
                    result|=RailSurfaceKind.Fixture;bowls|=Peer.BowlAt(solid);
                }
                else if(Peer!=null&&Peer.WingEnvelope(solid))result|=RailSurfaceKind.WingBox;
                else if(Peer!=null&&(Peer.IsBodyPart(solid)||Peer.Body==solid))result|=RailSurfaceKind.PeerShape;
                else result|=RailSurfaceKind.Other;
            }
            return result;
        }
        internal struct RailShiftReading
        {
            internal double At;
            internal Vector Offset;
            internal Vector RetainedPixels,ResolvedPixels;
            internal ShiftedSoles? Geometry;
            internal bool AfterWing;
            internal RailSurfaceKind Surfaces;
            internal RailArea? Inset;
            internal bool InsetSweep,Level;
            internal RailTrace? Trace;
            internal NeighbourHabitat.BowlKind PeerBowls;
            internal long Sequence;
        }
        long shiftSequence;
        RailShiftReading? lastRailShift;
        Rect[] shiftObstacles;
        internal RailShiftReading? RecentRailShift(double now){
            if(!lastRailShift.HasValue)return null;
            double age=now-lastRailShift.Value.At;
            return age>=0&&age<=120?lastRailShift:null;
        }
        bool Supported(Bird bird,Rect[] regions,Rect[] solids,ref Vector desired,HeadContour head,
            BirdMotion pose,Plumage rig,out bool pending){
            pending=false;
            if(shiftedInTransit&&!bird.Moving){gripShift=gripHeight=0;shiftedInTransit=false;}
            var line=SupportLine();if(line==null)return false;
            double left=line[0].X,right=line[line.Length-1].X;
            if(right<=left)return false;
            if(bird.Moving){
                if(gripShift!=0){
                    shiftedInTransit=true;
                    double weight=1-AviaryGeometry.Smooth(0,1,(bird.Elapsed+bird.ObservedFraction)/Math.Max(1,bird.Duration));
                    double x=homeFeet.X+desired.X;
                    desired+=GripOffset(line,x,weight);
                }
                return false;
            }
            var start=homeFeet+desired;
            var initial=OnRail(line,start.X);
            var keep=desired+GripOffset(line,start.X);
            var shown=new Vector(Math.Round(keep.X),Math.Round(keep.Y));
            var constraints=solids;
            if(Peer!=null&&AtOtherWater&&bird.DrinkingAway&&Rim!=null&&!Rim.Hit&&(displayed-keep).Length<.01)
                constraints=solids.Where(s=>s!=Rim.Bounds||Peer.IsBodyPart(s)).ToArray();
            bool overlap=Overlap(regions,shown,constraints,head);
            if(overlap&&SingleWingSweep(regions,shown,constraints,head)&&(Abroad||!HitsFixture(regions,shown))){
                pending=true;desired=keep;return true;
            }
            if(!overlap&&(Abroad||gripShift==0||!HitsFixture(regions,shown))){
                desired=keep;return true;
            }
            var feet=regions.Length>BodyProjection.Feet?regions[BodyProjection.Feet]:Rect.Empty;
            double margin=feet.IsEmpty?12:Math.Max(6,feet.Width*.55);
            double centre=start.X+gripShift;
            int leftSweep=0,rightSweep=0;
            for(int distance=1;distance<=right-left;distance++){
                for(int side=-1;side<=1;side+=2){
                    double x=centre+distance*side;
                    if(x<left+margin||x>right-margin)continue;
                    var shift=desired+OnRail(line,x)-initial;
                    var rounded=new Vector(Math.Round(shift.X),Math.Round(shift.Y));
                    if(Overlap(regions,rounded,solids,head)||Overlap(regions,shift,solids,head)||
                        !Abroad&&HitsFixture(regions,rounded))continue;
                    // The initial grip has no travel segment. A sweep only
                    // exists once a previous body position has been observed.
                    double height=0;
                    if(!previous.IsEmpty&&(CrossesSolid(regions,shown,rounded,solids)||
                        !Abroad&&CrossesSolid(regions,shown,rounded,localFixtures))){
                        bool first=side<0?leftSweep==0:rightSweep==0;
                        if(!first||!LevelSupport(bird,pose,rig,regions,solids,head,shown,rounded,new Vector(shift.X,keep.Y))){
                            if(side<0)leftSweep=distance;else rightSweep=distance;
                            continue;
                        }
                        height=keep.Y-shift.Y;
                        shift.Y=keep.Y;rounded.Y=shown.Y;
                    }
                    if(!previous.IsEmpty&&!bird.Paused&&bird.Vitals.Alive&&(shift-keep).LengthSquared>1e-8){
                        NeighbourHabitat.BowlKind bowls;
                        var surfaces=ShiftSurfaces(regions,shown,constraints,head,out bowls);
                        // Keep this observation's rectangles even if another
                        // bird publishes a new outline before the readout.
                        shiftObstacles=Abroad?null:solids.Concat(localFixtures??new Rect[0]).ToArray();
                        if(!Abroad&&gripShift!=0&&HitsFixture(regions,shown))surfaces|=RailSurfaceKind.Fixture;
                        RailArea? inset=null;
                        RailTrace? trace=null;
                        if(!Abroad&&distance>1&&regions.Length==BodyProjection.PartCount&&
                            (surfaces&RailSurfaceKind.WingBox)!=0){
                            var shorter=desired+OnRail(line,x-side)-initial;
                            var pixel=new Vector(Math.Round(shorter.X),Math.Round(shorter.Y));
                            inset=WingInset(regions,pixel,constraints,head);
                            if(head!=null&&head.Peer==Peer)
                                trace=RailTrace.Compare(head,constraints,line,centre,x,shown,pixel,rounded);
                        }
                        lastRailShift=new RailShiftReading{At=bird.ObservationTime,Offset=shift-keep,
                            RetainedPixels=shown,ResolvedPixels=rounded,Inset=inset,Trace=trace,Level=height!=0,
                            InsetSweep=inset.HasValue&&(side<0?leftSweep:rightSweep)==distance-1,
                            AfterWing=uncertainWingLoad,Surfaces=surfaces,PeerBowls=bowls,Sequence=++shiftSequence};
                    }
                    gripShift=x-start.X;gripHeight=height;desired=shift;return true;
                }
            }
            // A completely obstructed rail cannot provide another contact.
            // Preserve the existing grip, leaving the obstruction observable.
            Blocked=true;desired=keep;return true;
        }
        Point departure;
        readonly List<Overflight> crossings=new List<Overflight>();
        Rect[] plannedSolids=new Rect[0];
        double plannedScale;
        const int PathSegments=512;
        readonly double[] pathLength=new double[PathSegments+1];
        double[] turnTime,turnRates;
        internal double LaunchGrade {get;private set;}
        bool FreshLaunch {get{return footTurn<0&&routeStart==0&&PushOff>0;}}
        double[] TravelClock {get{return turnTime??pathLength;}}
        readonly double[] pathRise=new double[PathSegments+1];
        // Concentrate arc-length samples at the two grips. Uniform horizontal
        // sampling can jump an entire bend on a steep takeoff or descent.
        double Knot(int i){
            double t=i/(double)PathSegments;
            return t*t*(3-2*t);
        }
        Rect foldedAtFeet;
        Rect residentFolded=Rect.Empty;
        bool? residentLeft;
        double layoutScale,launchScale,residentScale;
        bool? pendingStandingPose;
        Rect foldedInBranchUnits=Rect.Empty;
        bool? foldedFacingLeft;
        const double PoseContinuity=.18;
        double lastPartsAt=double.NegativeInfinity;
        readonly WingSpanTrace wingTrace=new WingSpanTrace();
        Rect[] launchParts;
        Point launchFeet;
        FlightPath localFlight;
        internal FlightPath CrossingPath {get{return localFlight;}}
        double footTurn=-1,previousDirection,previousReach;
        double launchLead,impulseDuration,impulseFraction,carriedLead;
        double releaseRate=FlightPath.ReleaseRate;
        double launchRise,riseSpan,carriedRise;
        Vector3D? screenRight,screenUp;
        Vector3D carriedTravel;
        static double PixelsPerUnitAt(double scale){
            return scale/Math.Abs(AviaryGeometry.WorldX(Life.X(Place.Suluk))-AviaryGeometry.WorldX(Life.X(Place.Tunek)));
        }
        double pixelsPerUnit {get{return PixelsPerUnitAt(branchScale);}}
        double? projectedRise;
        double? worldHeightPerPixel;
        double heightScale {get{return projectedRise??pixelsPerUnit;}}
        double plannedHeightScale;
        double routeStart,entryRate;
        Vector revisionVelocity;
        // A series of support reports may arrive before the flight clock
        // advances. Keep the route from before the first small adjustment.
        double supportPhase=-1;
        Vector supportOffset;
        double legFraction,recoverySeconds,interruptedPhase,liftOffset;
        StrokeClock carriedStroke;
        double strokeStart;
        Vector displayed,previousRounding;
        FlightTimingTrace timing;
        FlightTimingTrace.MovingSupport movingSupport;
        readonly FlightBend flightBend=new FlightBend();
        internal FlightBend.Report ProjectedBend {get{return flightBend.Read();}}
        internal double? LastShiftedNear {get;private set;}
        internal FlightTimingTrace.NearChange? LastRelativeApproach {get;private set;}
        void BeginShiftedTrace(Point from,Point goal,double scale,double now){
            LastShiftedNear=null;LastRelativeApproach=null;
            movingSupport=outbound?new FlightTimingTrace.MovingSupport(from,goal,scale,now,supportSession):null;
        }
        // Only displayed positions can carry evidence. A succession of
        // provisional endpoints inside CheckSupport consumes no time.
        void ObserveShiftedTrace(Point goal,double now,bool deflected){
            if(movingSupport==null)return;
            if(!outbound||Blocked||recovering||deflected||!ValidSupport){
                movingSupport=null;return;
            }
            movingSupport.Observe(homeFeet+displayed,goal,now,supportSession);
        }
        void EndShiftedTrace(double now){
            if(movingSupport==null)return;
            if(timing==null&&outbound&&Touchdown&&!Blocked&&!recovering&&ValidSupport){
                FlightTimingTrace.NearChange? measured;
                LastShiftedNear=movingSupport.TakeNear(lastSupport,now,supportSession,out measured);
                LastRelativeApproach=measured;
            }
            movingSupport=null;
        }
        internal double? ApproachRemaining(double now){
            return Travelling&&!Blocked&&!recovering&&timing!=null?timing.Remaining(now):null;
        }
        internal double? TouchdownRemaining(double now){
            return Travelling&&!Blocked&&!recovering&&!Touchdown&&timing!=null?timing.TouchdownRemaining(now):null;
        }
        LandingReach reach;
        LandingReachTrace reachTrace;
        RouteEffort routeEffort=new RouteEffort();
        FlightContact contact;
        internal bool Stalled {get{return contact!=null&&contact.Stalled;}}
        Point attemptFrom,attemptTo;
        double attemptStart;
        double branchScale {get{return measured[(int)Place.Tunek]&&measured[(int)Place.Suluk]?
            (HomeAnchor(Place.Suluk)-HomeAnchor(Place.Tunek)).Length:0;}}
        internal double ExpectedTravel(Bird b,Place goal){
            reach=b.Mind.Travel.Motor.Reach;
            double prior=b.Mind.Travel.ExpectedSeconds(b.Station,goal);
            if(Travelling||branchScale<1)return prior;
            NeighbourHabitat surface;bool atHome;
            var now=DateTime.UtcNow;
            var contact=Candidate(now,out surface,out atHome);
            if(!contact.HasValue){
                if(Abroad&&atHome)return DurationForDistance((HomeAnchor(goal)-(homeFeet+displayed)).Length);
                // Cost the physical support before the next intention is recruited.
                // The nearest station name may be underneath the other body.
                if(atHome){
                    var grip=ResidentDestination(goal,true,now);
                    if(!grip.HasValue)return 0;
                    double span=Math.Abs(grip.Value-b.Mind.Travel.From(b.Station));
                    return span<.0001?0:b.Mind.Travel.ExpectedSpan(span);
                }
                return surface!=null?0:prior;
            }
            double distance=(contact.Value-(homeFeet+displayed)).Length;
            if(Abroad&&surface.Session==supportSession&&distance<=GripWidth)return 0;
            // Two different physical branches may have the same local station label.
            return b.Mind.Travel.Timing.RoomEstimate(distance/branchScale,DurationForDistance(distance),false)
                +routeEffort.Estimate(surface.Session,homeFeet+displayed,contact.Value,branchScale,b.ObservationTime);
        }
        internal void Layout(Rect body,Point feet,Rect[] regions=null,double? risePerUnit=null,double? heightPerPixel=null,
                             bool trunkAligned=true,Vector3D? rightPerPixel=null,Vector3D? upPerPixel=null,double[] reachAtDish=null){
            dishReach=reachAtDish;
            Rim=null;
            screenRight=screenUp=null;
            if(rightPerPixel.HasValue&&upPerPixel.HasValue){
                double right=rightPerPixel.Value.LengthSquared,up=upPerPixel.Value.LengthSquared;
                if(right>0&&up>0&&SensoryTrace.Finite(right+up)){
                    screenRight=rightPerPixel;screenUp=upPerPixel;
                }
            }
            homeBody=body;homeFeet=feet;parts=regions;hasTail=hasMesh=hasTrunk=hasStride=hasHeadEdges=false;
            layoutScale=branchScale;pendingStandingPose=trunkAligned?(bool?)null:false;
            projectedRise=risePerUnit.HasValue&&risePerUnit.Value>=0&&SensoryTrace.Finite(risePerUnit.Value)?risePerUnit:null;
            worldHeightPerPixel=heightPerPixel.HasValue&&heightPerPixel.Value>=0&&SensoryTrace.Finite(heightPerPixel.Value)?heightPerPixel:null;
        }
        static Rect MapPanel(Rect panel,Point origin,Point feet,double scale){
            return new Rect(feet+(panel.TopLeft-origin)*scale,feet+(panel.BottomRight-origin)*scale);
        }
        internal void LayoutTrunk(Rect[] surfaces,Point localFeet,double scale){
            hasTrunk=hasStride=hasHeadEdges=false;
            if(parts==null||parts.Length!=BodyProjection.PartCount||parts[0].IsEmpty||
                surfaces==null||surfaces.Length!=ContactSweep.Count||!(scale>0&&SensoryTrace.Finite(scale)))return;
            // Keep the head, feet, tail and free wings at their normal indices.
            // Replace the trunk with its first patch and append the others.
            var bounds=Rect.Empty;
            for(int j=0;j<TrunkSites.Length;j++){
                var local=surfaces[TrunkSites[j]];
                if(local.IsEmpty||!SensoryTrace.Finite(local.Left+local.Top+local.Right+local.Bottom))return;
                var band=MapPanel(local,localFeet,homeFeet,scale);
                contactParts[j==0?0:parts.Length+j-1]=band;
                bounds.Union(band);
            }
            // Incomplete or differently scaled measurements keep the coarse guard.
            if(!((bounds.TopLeft-parts[0].TopLeft).Length<.0001&&(bounds.BottomRight-parts[0].BottomRight).Length<.0001))return;
            Array.Copy(parts,1,contactParts,1,parts.Length-1);
            hasTrunk=true;
            var head=parts[BodyProjection.Head];
            if(head.IsEmpty)return;
            bounds=Rect.Empty;
            for(int j=0;j<HeadSites.Length;j++){
                var local=surfaces[HeadSites[j]];
                if(local.IsEmpty||!SensoryTrace.Finite(local.Left+local.Top+local.Right+local.Bottom))return;
                var band=MapPanel(local,localFeet,homeFeet,scale);
                strideParts[j==0?BodyProjection.Head:contactParts.Length+j-1]=band;
                bounds.Union(band);
            }
            if(!((bounds.TopLeft-head.TopLeft).Length<.0001&&(bounds.BottomRight-head.BottomRight).Length<.0001))return;
            for(int i=0;i<contactParts.Length;i++)
                if(i!=BodyProjection.Head)strideParts[i]=contactParts[i];
            hasStride=true;
            if(!Travelling)return;
            var origin=ContactSweep.Oblique(localFeet);
            var grip=ContactSweep.Oblique(homeFeet);
            for(int j=0;j<HeadSites.Length;j++){
                var site=HeadSites[j];
                var edge=surfaces[site+ContactSweep.Diagonal];
                if(!ValidEdges(surfaces[site],edge))return;
                headEdges[j]=MapPanel(edge,origin,grip,scale);
            }
            hasHeadEdges=true;
        }
        // Each measured extremum must fit the other projection. Check
        // both directions, with (u,v)=(x+y,y-x), before narrowing a box.
        static bool ValidEdges(Rect box,Rect edge){
            if(edge.IsEmpty||edge.Width<=0||edge.Height<=0||
                !SensoryTrace.Finite(edge.Left+edge.Right+edge.Top+edge.Bottom))return false;
            const double e=1e-7;
            return edge.Left>=box.Left+box.Top-e&&edge.Right<=box.Right+box.Bottom+e&&
                edge.Top>=box.Top-box.Right-e&&edge.Bottom<=box.Bottom-box.Left+e&&
                edge.Left-edge.Bottom<=2*box.Left+e&&edge.Right-edge.Top>=2*box.Right-e&&
                edge.Left+edge.Top<=2*box.Top+e&&edge.Right+edge.Bottom>=2*box.Bottom-e;
        }
        static Vector ObliqueShift(Vector shift){
            return new Vector(shift.X+shift.Y,shift.Y-shift.X);
        }
        // A vertex moves along a chord between matching samples. Its
        // projection on each axis stays between interpolated support
        // planes. A real hit requires all four axes at the same instant.
        internal static bool HeadInterval(Rect start,Rect end,Rect from,Rect to,Rect obstacle,out double enter){
            enter=0;double exit=1;
            if(!NeighbourHabitat.ClipContact(start,end,obstacle,ref enter,ref exit))return false;
            if(from.IsEmpty||to.IsEmpty)return true;
            return NeighbourHabitat.ClipContact(from,to,Slanted(obstacle),ref enter,ref exit);
        }
        static Rect Slanted(Rect box){
            double span=box.Width+box.Height;
            return new Rect(box.Left+box.Top,box.Top-box.Right,span,span);
        }
        // An axial corner may already cover the obstacle while the
        // diagonal is still outside. Preserve the actual entering face
        // even on a fast pass that clears the far edge within one frame.
        bool EnteringCorner(int patch,Rect start,Rect end,Rect obstacle,Vector shift,Vector drawn,
                            bool pixels,out Vector stop){
            stop=shift;
            if(!NeighbourHabitat.Penetrates(start,obstacle))return false;
            var before=lastHeadEdges[patch];
            if(pixels)before.Offset(ObliqueShift(previousRounding));
            var edge=headEdges[patch];var strip=Slanted(obstacle);
            int x,y;double gap;
            if(before.Right<=strip.Left){x=y=-1;gap=edge.Right-strip.Left;}
            else if(before.Left>=strip.Right){x=y=1;gap=strip.Right-edge.Left;}
            else if(before.Bottom<=strip.Top){x=1;y=-1;gap=edge.Bottom-strip.Top;}
            else if(before.Top>=strip.Bottom){x=-1;y=1;gap=strip.Bottom-edge.Top;}
            else return false;
            // The free side satisfies x*shift.X + y*shift.Y >= gap.
            // Keep the smaller advance free. Satisfy the inequality for
            // both its continuous and its rounded value.
            double dx=x<0?end.Right-start.Right:start.Left-end.Left;
            double dy=y<0?end.Bottom-start.Bottom:start.Top-end.Top;
            if(dx>=dy){
                double limit=x*(gap-Math.Min(y*shift.Y,y*drawn.Y)+1e-8);
                stop.X=StopPixel(0,0,limit,limit,x,true);
            }
            else{
                double limit=y*(gap-Math.Min(x*shift.X,x*drawn.X)+1e-8);
                stop.Y=StopPixel(0,0,limit,limit,y,true);
            }
            return true;
        }
        int FlightHeadPatch(Rect[] shape,int i){
            if(!Travelling||shape!=strideParts||!hasHeadEdges||!hadHeadEdges||i>=shape.Length)return -1;
            if(i==BodyProjection.Head)return 0;
            return i>=contactParts.Length?i-contactParts.Length+1:-1;
        }
        bool HeadCrossing(int patch,Rect start,Rect end,Rect obstacle,Vector shift,bool pixels,ref double entry){
            var from=lastHeadEdges[patch];
            var to=headEdges[patch];
            if(pixels)from.Offset(ObliqueShift(previousRounding));
            to.Offset(ObliqueShift(shift));
            double clipped;
            if(!HeadInterval(start,end,from,to,obstacle,out clipped))return false;
            // Keep the original entry for a stop on a straight face.
            // Inside its box the slanted edge supplies the missing time.
            if(NeighbourHabitat.Penetrates(start,obstacle))entry=clipped;
            return true;
        }
        bool StrideSurface(Rect obstacle){
            return Peer!=null&&Peer.Measured&&Peer.IsBodyPart(obstacle)&&NotFixture(obstacle);
        }
        bool NotFixture(Rect obstacle){
            return !Peer.Fixtures.Contains(obstacle)&&(Nest==null||Nest.Body!=obstacle)&&
                (localFixtures==null||!localFixtures.Contains(obstacle));
        }
        // Only use the refinement on a measured peer silhouette. Fixed obstacles,
        // hypothetical routes and projections without a matching pose keep
        // their original margins. Never pair a patch with a whole torso.
        Rect[] ContactShape(Rect[] regions,Rect obstacle){
            var detail=hadTrunk&&regions==previousParts?lastContactParts:
                hasTrunk&&regions==parts?contactParts:null;
            return detail!=null&&Peer!=null&&Peer.IsBodyPart(obstacle)?detail:regions;
        }
        Rect[] SweepShape(Rect[] regions,Rect obstacle,out Rect[] prior,bool splitHead=false){
            prior=previousParts;
            if(!hadTrunk||!hasTrunk||regions!=parts||Peer==null||!Peer.IsBodyPart(obstacle))return regions;
            if(splitHead&&(Travelling?Peer.Outline!=null:Peer.Measured)&&NotFixture(obstacle)){
                prior=lastStride;
                return strideParts;
            }
            prior=lastContactParts;
            return contactParts;
        }
        static bool MapTail(Rect[] local,Point origin,Point feet,double scale,Rect band,Rect[] target){
            if(local==null||local.Length!=target.Length||!(scale>0&&SensoryTrace.Finite(scale))||band.IsEmpty)return false;
            var bounds=Rect.Empty;
            for(int i=0;i<local.Length;i++){
                if(local[i].IsEmpty||!SensoryTrace.Finite(local[i].X+local[i].Y+local[i].Width+local[i].Height))return false;
                target[i]=MapPanel(local[i],origin,feet,scale);
                bounds.Union(target[i]);
            }
            // Stale projections and changes of frame retain the coarse guard.
            return (bounds.TopLeft-band.TopLeft).Length<.0001&&(bounds.BottomRight-band.BottomRight).Length<.0001;
        }
        static bool MapTailMesh(Point[] mesh,Rect[] local,Point origin,Point feet,double scale,Point[] target){
            if(mesh==null||mesh.Length!=target.Length)return false;
            for(int i=0;i<mesh.Length;i++){
                if(!SensoryTrace.Finite(mesh[i].X+mesh[i].Y))return false;
                target[i]=feet+(mesh[i]-origin)*scale;
            }
            // Only refine a strip when the supplied vertices reproduce its
            // bounds. Missing or stale geometry keeps the existing guard.
            for(int j=0;j<local.Length;j++){
                int first=TailFeathers.PanelStart(j);var box=Rect.Empty;
                for(int k=0;k<2*TailFeathers.Stride;k++)box.Union(mesh[first+k]);
                if((box.TopLeft-local[j].TopLeft).Length>.0001||(box.BottomRight-local[j].BottomRight).Length>.0001)return false;
            }
            return true;
        }
        internal void LayoutTail(Rect[] local,Point feet,double scale,Point[] mesh=null){
            hasTail=Travelling&&parts!=null&&parts.Length==BodyProjection.PartCount&&
                MapTail(local,feet,homeFeet,scale,parts[BodyProjection.Tail],tailPanels);
            hasMesh=hasTail&&MapTailMesh(mesh,local,feet,homeFeet,scale,tailMesh);
        }
        static bool StandingPose(Act action){
            return action==Act.Bakiniyor||action==Act.Izliyor||action==Act.Dinleniyor;
        }
        void MeasureFoldedProfile(Bird bird,Rect body,bool atLaunch=false){
            // Classify each projection once. A change of activity before the
            // next rendered frame cannot turn a feeding pose into a height sample.
            if(!pendingStandingPose.HasValue)
                pendingStandingPose=!Travelling&&StandingPose(bird.Action)&&(!Abroad||ValidSupport);
            // On a shared perch a limited turn foreshortens the silhouette.
            // Keep the arrival reference until departure, or the limited
            // turn itself would open more room for the very next turn.
            if(!pendingStandingPose.Value||Abroad&&!atLaunch)return;
            pendingStandingPose=false;
            if(RestrictedStance())return;
            if(!(layoutScale>=1&&body.Height>1)||!SensoryTrace.Finite(layoutScale)||!SensoryTrace.Finite(body.Height))return;
            body.Offset(-(Vector)homeFeet);
            if(!SensoryTrace.Finite(body.Left)||!SensoryTrace.Finite(body.Right)||
                !SensoryTrace.Finite(body.Top)||!SensoryTrace.Finite(body.Bottom))return;
            body.Scale(1/layoutScale,1/layoutScale);
            foldedInBranchUnits=body;foldedFacingLeft=BodyProjection.FacingLeft(parts);
        }
        Rect FoldedAtScale(Rect fallback,double fallbackScale=0){
            double scale=branchScale;
            if(!(scale>=1)||!SensoryTrace.Finite(scale))return fallback;
            if(foldedInBranchUnits.IsEmpty){
                // A provisional outline still belongs to the projection that
                // produced it. LandingBody already works in current pixels.
                if(!fallback.IsEmpty&&fallbackScale>=1){
                    double ratio=ProjectionRatio(fallbackScale);
                    fallback.Scale(ratio,ratio);
                }
                return fallback;
            }
            var profile=foldedInBranchUnits;
            profile.Scale(scale,scale);
            return profile;
        }
        bool Identified(DateTime now){
            if(Peer==null||Seen.IsEmpty||now<SeenAt||(now-SeenAt).TotalSeconds>3)return false;
            var observed=Peer.Body;
            if(Peer.PublishedMs>0){
                long at=NeighbourHabitat.Milliseconds(SeenAt);
                var sample=peerSamples.LastOrDefault(s=>s.PublishedMs<=at);
                if(sample==null||at-sample.PublishedMs>1500)return false;
                observed=sample.Body;
            }
            var overlap=Rect.Intersect(observed,Seen);
            return !overlap.IsEmpty&&overlap.Width*overlap.Height>.38*Math.Min(Seen.Width*Seen.Height,observed.Width*observed.Height);
        }
        internal Point? Candidate(DateTime now){
            NeighbourHabitat surface;bool atHome;
            return Candidate(now,out surface,out atHome);
        }
        double GripWidth {get{return Math.Max(2,2*FlightPath.FootOffset*pixelsPerUnit);}}
        static double FootGapSquared(Rect feet,Point p){
            double dx=Math.Max(0,Math.Max(feet.Left-p.X,p.X-feet.Right));
            double dy=Math.Max(0,Math.Max(feet.Top-p.Y,p.Y-feet.Bottom));
            return dx*dx+dy*dy;
        }
        internal static double GapToFeet(Rect feet,Point a,Point b){
            var line=b-a;
            double best=Math.Min(FootGapSquared(feet,a),FootGapSquared(feet,b));
            double lengthSquared=line.LengthSquared;
            if(best==0||lengthSquared==0)return Math.Sqrt(best);
            // For disjoint shapes the closest pair contains a segment end
            // or a box corner. A corner projects onto the finite branch only
            // when its perpendicular falls between the two reported ends.
            double low=double.PositiveInfinity,high=double.NegativeInfinity;
            for(int i=0;i<4;i++){
                var corner=new Point((i&1)==0?feet.Left:feet.Right,i<2?feet.Top:feet.Bottom);
                var offset=corner-a;
                double side=Vector.CrossProduct(line,offset);
                low=Math.Min(low,side);high=Math.Max(high,side);
                double along=Vector.Multiply(line,offset);
                if(along>=0&&along<=lengthSquared)best=Math.Min(best,side*side/lengthSquared);
            }
            // Overlap on the two box axes and the branch normal establishes
            // intersection. Equality also includes a single point of contact.
            if(low<=0&&high>=0&&feet.IntersectsWith(new Rect(a,b)))return 0;
            return Math.Sqrt(best);
        }
        internal bool PeerOnHome(DateTime now){
            return Identified(now)&&OccupiedSupport()==null;
        }
        NeighbourHabitat OccupiedSupport(){
            if(Peer.Feet.IsEmpty)return Peer;
            var feet=Peer.Feet;
            var best=Peer;double gap=GapToFeet(feet,Peer.Left,Peer.Right);
            if(Nest!=null){
                double other=GapToFeet(feet,Nest.Left,Nest.Right);
                if(other<gap){gap=other;best=Nest;}
            }
            if(rail!=null)for(int i=1;i<rail.Length;i++)
                if(GapToFeet(feet,rail[i-1],rail[i])<gap)return null;
            return best;
        }
        Point? Candidate(DateTime now,out NeighbourHabitat surface,out bool atHome){
            surface=null;atHome=false;
            if(homeBody.IsEmpty||!Identified(now))return null;
            surface=OccupiedSupport();atHome=surface==null;
            if(atHome)return null;
            var bounds=Peer.Feet.IsEmpty?Peer.Body:Peer.Feet;
            var centre=new Point(bounds.X+.5*bounds.Width,bounds.Y+.5*bounds.Height);
            return NearestGrip(surface.Session,now,centre);
        }
        Point? NearestGrip(string session,DateTime now,Point? closerTo=null){
            Point? nearest=null;var feet=homeFeet+displayed;
            // Grip uses the feet as its reference until individual body parts
            // are measurable. Compare separate runs in that same frame.
            var measuredParts=Travelling?launchParts:parts;
            var reference=closerTo.HasValue&&BodyProjection.FacingLeft(measuredParts).HasValue?
                closerTo.Value:feet;
            foreach(var sight in Supports){
                if(sight.Surface.Session!=session)continue;
                var grip=Grip(sight,now,closerTo);
                if(!grip.HasValue)continue;
                double d=(grip.Value-reference).LengthSquared;
                if(!nearest.HasValue||d<(nearest.Value-reference).LengthSquared||
                    d==(nearest.Value-reference).LengthSquared&&(grip.Value-feet).LengthSquared<(nearest.Value-feet).LengthSquared)nearest=grip;
            }
            return nearest;
        }
        NeighbourHabitat Surface(string session){
            if(Peer!=null&&Peer.Session==session)return Peer;
            return Nest!=null&&Nest.Session==session?Nest:null;
        }
        Rect Envelope(Rect folded,bool left,double spread,double standingHeight){
            double ahead=(reach==null?.90:reach.Ahead)*standingHeight,behind=(reach==null?1.18:reach.Behind)*standingHeight;
            double x=folded.Left+spread*(Math.Min(folded.Left,-(left?ahead:behind))-folded.Left);
            double right=folded.Right+spread*(Math.Max(folded.Right,left?behind:ahead)-folded.Right);
            return new Rect(x,folded.Y,right-x,folded.Height);
        }
        double ProjectionRatio(double acquired){
            if(!(acquired>=1)||!measured[(int)Place.Tunek]||!measured[(int)Place.Suluk])return 1;
            double current=branchScale;
            return current>=1&&SensoryTrace.Finite(current)&&SensoryTrace.Finite(acquired)?current/acquired:1;
        }
        Rect LandingBody(double ratio){
            var body=Travelling?foldedAtFeet:homeBody;
            if(!Travelling)body.Offset(-(Vector)homeFeet);
            body.Scale(ratio,ratio);
            return body;
        }
        Rect[] LandingParts(bool left,Rect folded,double ratio){
            var source=Travelling?launchParts:parts;
            var origin=Travelling?launchFeet:homeFeet;
            var facing=BodyProjection.FacingLeft(source);
            if(!facing.HasValue)return new[]{folded};
            bool mirror=left!=facing.Value;
            return source.Select(part=>{
                if(part.IsEmpty)return part;
                part.Offset(-(Vector)origin);
                part.Scale(ratio,ratio);
                if(mirror)part.X=-part.Right;return part;
            }).ToArray();
        }
        Point? Grip(PerchSight sight,DateTime now,Point? closerTo){
            if(sight==null||homeBody.IsEmpty)return null;
            var surface=Surface(sight.Surface.Session);
            if(!sight.Matches(surface,now))return null;
            double span=branchScale*2*FlightPath.FootOffset/
                Math.Abs(AviaryGeometry.WorldX(Life.X(Place.Suluk))-AviaryGeometry.WorldX(Life.X(Place.Tunek)));
            var blockers=new List<Rect>();if(Peer!=null){blockers.AddRange(Peer.OccupiedBody);blockers.AddRange(Peer.Fixtures);}
            if(Nest!=null&&surface!=Nest&&!Nest.BehindRails)blockers.Add(Nest.Body);
            var feet=homeFeet+displayed;
            var middle=surface.Left+(surface.Right-surface.Left)*(.5*(sight.Start+sight.End));
            double ratio=ProjectionRatio(Travelling?launchScale:layoutScale);var shape=LandingBody(ratio);
            bool left=middle.X<feet.X;
            if((BodyProjection.FacingLeft(Travelling?launchParts:parts)??left)!=left)shape.X=-shape.Right;
            // Both toes can fit into much smaller spaces than the extended flight feathers.
            // Keep a tight grip available if this visible run cannot take the entire flare.
            var landingParts=LandingParts(left,shape,ratio);
            var upper=shape;
            if(landingParts.Length==BodyProjection.PartCount){
                var near=landingParts[BodyProjection.LeftWing];var far=landingParts[BodyProjection.RightWing];
                if(!near.IsEmpty&&!far.IsEmpty)upper.Height=Math.Max(1,Math.Max(near.Bottom,far.Bottom)-upper.Top);
            }
            // Wing reach belongs at the height of the wings. At rim height the
            // feet, tail and lower body have their own measured projections.
            // Once the toes grip the wood the body can pivot around them. Prefer
            // room for both folded orientations, including the low tail at a rim.
            var footprint=landingParts;
            if(landingParts.Length==BodyProjection.PartCount)
                footprint=landingParts.Concat(LandingParts(!left,shape,ratio)).ToArray();
            // Only an existing directed approach supplies a spatial reference.
            // On a wide support, projecting the takeoff point instead puts the
            // feet at the near end even with clear wood all the way to the goal.
            var reference=landingParts.Length==BodyProjection.PartCount&&closerTo.HasValue?closerTo.Value:feet;
            // Reach is learned in standing heights. The current pose still
            // sets the physical outline, but crouching cannot shorten a wing.
            double standingHeight=FoldedAtScale(shape).Height;
            Func<double,Point?> available=spread=>{
                var envelope=Envelope(shape,left,spread,standingHeight);envelope.Y=upper.Y;envelope.Height=upper.Height;
                var shapes=spread==0&&landingParts.Length==BodyProjection.PartCount?footprint:footprint.Concat(new[]{envelope}).ToArray();
                var point=surface.Landing(shapes,reference,blockers,sight.Start,sight.End,span,Peer);
                // A full flare may put the feet farther away even though a tucked
                // landing on the same visible run satisfies the chosen direction.
                if(point.HasValue&&closerTo.HasValue&&(point.Value-closerTo.Value).LengthSquared>=(feet-closerTo.Value).LengthSquared)
                    return null;
                return point;
            };
            if(footprint!=landingParts){
                var pivot=available(0);
                if(!pivot.HasValue){
                    // A one-way slot leaves no room to pivot. Keep the safer
                    // entry-side grip and check the flare before entering it.
                    footprint=landingParts;
                }else if(closerTo.HasValue)return pivot;
            }
            var grip=available(1);
            if(grip.HasValue)return grip;
            grip=available(0);
            if(!grip.HasValue)return null;
            double low=0,high=1;
            for(int i=0;i<7;i++){
                double mid=(low+high)*.5;
                var test=available(mid);
                if(test.HasValue){low=mid;grip=test;}else high=mid;
            }
            return grip;
        }
        internal void ClearChoice(){intended=null;}
        internal void LoseSight(){
            ForgetWingSweep();
            observedWater=null;wetAt=double.NegativeInfinity;
            ResidentSight=null;
            intended=null;Sights=EyeSupports=new PerchSight[0];Seen=Rect.Empty;SeenAt=DateTime.MinValue;
            peerSamples.Clear();
        }
        internal bool ChooseOutside(Bird bird,int localOptions){
            int local;return ChooseOutside(bird,localOptions,out local);
        }
        internal bool ChooseOutside(Bird bird,int localOptions,out int local){
            reach=bird.Mind.Travel.Motor.Reach;
            intended=null;var now=DateTime.UtcNow;
            var surfaces=Supports.GroupBy(edge=>edge.Surface.Session).Select(group=>group.First()).ToArray();
            local=-1;
            if(surfaces.Length+localOptions==0)return false;
            var pool=new MotorPool(localOptions+surfaces.Length);pool.Open(bird.Time);
            for(int i=0;i<localOptions;i++){pool.Enable(i);pool.Project(i,bird.Curiosity);}
            for(int i=0;i<surfaces.Length;i++){
                var sight=surfaces[i];
                if(Abroad&&sight.Surface.Session==supportSession)continue;
                var grip=ExplorationGrip(sight.Surface.Session,now);if(!grip.HasValue)continue;
                double distance=(grip.Value-(homeFeet+displayed)).Length;
                int directSeconds=branchScale>=1?DurationForDistance(distance):0;
                double cost=bird.Mind.Travel.Timing.RoomEstimate(distance/Math.Max(1,branchScale),directSeconds,true)
                    +routeEffort.Estimate(sight.Surface.Session,homeFeet+displayed,grip.Value,branchScale,bird.ObservationTime);
                pool.Enable(localOptions+i);
                pool.Project(localOptions+i,bird.Curiosity);
                pool.Project(localOptions+i,cost/(cost+10),-(bird.Fatigue+bird.Stress));
            }
            int fired=pool.Recruit(bird);
            if(fired>=localOptions)intended=surfaces[fired-localOptions];
            else local=fired;
            return intended!=null;
        }
        Point? ExplorationGrip(string session,DateTime now){
            var surface=Surface(session);
            var central=EyeSupports.Where(s=>s.Surface.Session==session&&s.Matches(surface,now)&&!double.IsPositiveInfinity(s.GazeDistance))
                .OrderBy(s=>s.GazeDistance).FirstOrDefault();
            if(central!=null){
                var grip=NearestGrip(session,now,central.GazePoint);
                if(grip.HasValue)return grip;
            }
            return NearestGrip(session,now);
        }
        Point RailPoint(double fraction){
            double world=AviaryGeometry.WorldX(fraction);
            double t=Life.Unit(.5+.5*world/PerchSurface.HalfLength)*(rail.Length-1);
            int i=Math.Min(rail.Length-2,(int)t);
            return rail[i]+(rail[i+1]-rail[i])*(t-i);
        }
        double RailFraction(double x){
            // Screen samples need not be evenly spaced after projection.
            double lo=0,hi=1;
            for(int i=0;i<32;i++){
                double middle=(lo+hi)*.5;
                if(RailPoint(middle).X<x)lo=middle;else hi=middle;
            }
            return (lo+hi)*.5;
        }
        internal double? LocalGrip(Bird bird,Place goal,Act activity){
            var now=DateTime.UtcNow;
            if(Abroad||Travelling)return null;
            bool social=activity==Act.Izliyor&&bird.Mind.Intention==Intent.Meet&&bird.Attention.SocialFocus.Peer(bird)&&PeerOnHome(now);
            bool exploring=activity==Act.Bakiniyor&&bird.Mind.Intention==Intent.Look&&bird.Mind.Travel.ExploreSite==(int)goal&&goal!=bird.Station;
            if(!social&&!exploring)return null;
            var grip=ResidentDestination(goal,social,now);
            // If contact geometry changed after the estimate, don't let an empty
            // result fall through to a completely unrelated station coordinate.
            if(social&&!grip.HasValue)return bird.Mind.Travel.From(bird.Station);
            return grip;
        }
        double? ResidentDestination(Place goal,bool social,DateTime now){
            if(rail==null||rail.Length<2||rail[rail.Length-1].X<=rail[0].X||homeBody.IsEmpty)return null;
            bool recent=ResidentSight!=null&&ResidentSight.Length>=2&&CareReading.Recent(now,ResidentSightAt,1.5);
            if(!recent&&!social)return null;
            var feet=homeFeet+displayed;
            var target=social?new Point(Peer.Feet.X+Peer.Feet.Width*.5,Peer.Feet.Y+Peer.Feet.Height*.5):feet;
            var obstacles=Solids().Concat(localFixtures??new Rect[0]).ToArray();
            double ratio=ProjectionRatio(layoutScale);var folded=LandingBody(ratio);
            var left=LandingParts(true,folded,ratio);var right=LandingParts(false,folded,ratio);
            double unit=AviaryGeometry.WorldX(1)-AviaryGeometry.WorldX(0),best=double.PositiveInfinity;
            var sites=(Place[])Enum.GetValues(typeof(Place));
            int samples=recent?ResidentSight.Length:0;
            int margin=(int)Math.Ceiling(FlightPath.FootOffset*(samples-1)/(2*PerchSurface.HalfLength));
            double? chosen=null,across=null;
            double bestAcross=double.PositiveInfinity;
            for(int i=margin;i<samples-margin;i++){
                double score=ResidentSight[i];if(double.IsPositiveInfinity(score))continue;
                bool clear=true;
                for(int j=i-margin;j<=i+margin;j++)if(double.IsPositiveInfinity(ResidentSight[j])){clear=false;break;}
                if(!clear)continue;
                double world=PerchSurface.HalfLength*(2.0*i/(samples-1)-1);
                double fraction=(world-AviaryGeometry.WorldX(0))/unit;
                if(fraction<0||fraction>1)continue;
                if(!social&&sites.Any(p=>Math.Abs(fraction-Life.X(p))<Math.Abs(fraction-Life.X(goal))))continue;
                var grip=RailPoint(fraction);
                if(social){
                    score=(grip-target).LengthSquared;
                    if(score>=(feet-target).LengthSquared)continue;
                }
                if(score>=best||(grip-feet).Length<GripWidth)continue;
                var facing=grip.X<feet.X?left:right;
                if(Overlap(facing,(Vector)grip,obstacles))continue;
                // End-point distance alone can prefer the far side of the
                // very same body by a fraction of a sample. Distinguish a
                // continuous support from a grip that needs an overflight.
                if(social&&CrossesSolid(facing,(Vector)feet,(Vector)grip,obstacles)){
                    if(score<bestAcross){across=fraction;bestAcross=score;}
                    continue;
                }
                chosen=fraction;best=score;
            }
            if(chosen.HasValue||!social||across.HasValue)return chosen??across;
            // The feet still have a continuous support when the head turns
            // away. Clip an existing station estimate to its unobstructed
            // approach on this rail only. Never infer a gap beyond the peer.
            double end=Life.X(goal);
            var nominal=RailPoint(end);
            var body=nominal.X<feet.X?left:right;
            int steps=Math.Max(1,(int)Math.Ceiling(Math.Abs(nominal.X-feet.X)));
            double origin=RailFraction(feet.X);
            for(int i=steps;i>0;i--){
                double fraction=origin+(end-origin)*(i/(double)steps);
                if(fraction<0||fraction>1)continue;
                var grip=RailPoint(fraction);
                if((grip-feet).Length<GripWidth||(grip-target).LengthSquared>=(feet-target).LengthSquared)continue;
                if(Overlap(body,(Vector)grip,obstacles)||CrossesSolid(body,(Vector)feet,(Vector)grip,obstacles))continue;
                return fraction;
            }
            return null;
        }
        internal int Begin(Bird s,Place goal,Act activity){
            if(Travelling||homeBody.IsEmpty)return 0;
            drinking=null;wetAt=double.NegativeInfinity;
            reach=s.Mind.Travel.Motor.Reach;
            bool approaching=activity==Act.Izliyor&&s.Mind.Intention==Intent.Meet&&s.Attention.SocialFocus.Peer(s);
            var now=DateTime.UtcNow;
            var explore=s.Mind.Intention==Intent.Look&&activity==Act.Bakiniyor?intended:null;
            intended=null;
            NeighbourHabitat selected=null;Point? landing=null;bool atHome=false;
            if(activity==Act.Iciyor&&s.Mind.Intention==Intent.Drink){
                landing=WaterChoice(s,now);
                if(landing.HasValue){
                    selected=Peer;
                    if(AtOtherWater&&(landing.Value-(homeFeet+displayed)).Length<.01)return 0;
                }
            }
            else if(explore!=null){selected=Surface(explore.Surface.Session);landing=ExplorationGrip(explore.Surface.Session,now);}
            else if(approaching)landing=Candidate(now,out selected,out atHome);
            bool newSupport=landing.HasValue&&selected!=null&&(!Abroad||selected.Session!=supportSession||
                (landing.Value-(homeFeet+displayed)).Length>GripWidth);
            if(!newSupport&&!atHome&&Abroad&&ValidSupport&&(approaching||goal==s.Station)&&activity!=Act.Yiyor&&activity!=Act.Iciyor&&activity!=Act.Oynuyor)return 0;
            if(!Abroad&&!landing.HasValue)return 0;
            fromDepth=Depth(s);
            toDepth=newSupport&&selected.Hollow?selected.DepthPx:0;
            launchSupport=Abroad?Surface(supportSession):null;
            outbound=newSupport;
            if(outbound){
                supportSession=selected.Session;perchStation=goal;lastSupport=landing.Value;
                gripFraction=(lastSupport-selected.Left).Length/(selected.Right-selected.Left).Length;
            }
            to=outbound?landing.Value-HomeAnchor(goal):new Vector();
            return Launch(s,goal,explore!=null);
        }
        // A body between two grips can be flown over. A body occupying
        // the grip itself leaves no room for planted feet.
        internal bool LandingAvailable(Place goal){
            if(Peer==null||homeBody.IsEmpty||!measured[(int)goal])return true;
            var end=HomeAnchor(goal);
            if(!Abroad&&CanReachHome&&(homeFeet-end).Length<2)return true;
            double margin=GripWidth*.5;
            var feet=new Rect(end.X-margin,end.Y-2*margin,2*margin,2*margin);
            return !Peer.OccupiedBody.Any(p=>NeighbourHabitat.Penetrates(feet,p));
        }
        Point ResidentGrip(Place goal,double? fraction){
            return fraction.HasValue&&rail!=null&&rail.Length>=2?RailPoint(fraction.Value):HomeAnchor(goal);
        }
        // Test the actual point of support, not the space between the two
        // feet, a wing passing overhead, or a coarse screen rectangle.
        internal bool OccupiedFoothold(Place goal,double? fraction,DateTime now){
            if(Abroad||Travelling||Peer==null||!Peer.Measured||Peer.Feet.IsEmpty||
                rail==null||rail.Length<2||homeBody.IsEmpty||!measured[(int)goal])return false;
            long age=NeighbourHabitat.Milliseconds(now)-Peer.PublishedMs;
            if(age<0||age>3000)return false;
            var end=ResidentGrip(goal,fraction);
            return (homeFeet+displayed-end).Length>=2&&Peer.CoversGrip(end);
        }
        // Called only after both destination and gait have been chosen.
        // On the same branch the ordinary animation does not know about
        // intervening bodies. Use the room solver for a measured crossing.
        internal int ResidentOverflight(Bird s){
            if(s.Action!=Act.Ucuyor||Travelling||Abroad||Peer==null||homeBody.IsEmpty||rail==null||branchScale<1||
                rail.Length<2||!measured[(int)s.Target])return 0;
            var start=homeFeet+displayed;var end=ResidentGrip(s.Target,s.Mind.Travel.GoalGrip);
            var line=end-start;
            if(line.Length<=GripWidth)return 0;
            bool crossing=false;
            foreach(var solid in Peer.OccupiedBody){
                if(solid.IsEmpty||solid.Bottom<Math.Min(start.Y,end.Y)-homeBody.Height||
                    solid.Top>Math.Max(start.Y,end.Y))continue;
                double centre=(solid.Left+solid.Right)*.5;
                if((centre-start.X)*(centre-end.X)<0){crossing=true;break;}
            }
            if(!crossing)return 0;
            // Before the landing turn, the full side view overestimates
            // the space behind the toes. Require room for the shoulders
            // and both feet, then sweep every articulated part in flight.
            double balance;
            if(!FitShoulders(end,line.X,out balance))return 0;
            reach=s.Mind.Travel.Motor.Reach;
            lastSupport=end;
            fromDepth=toDepth=0;launchSupport=null;outbound=false;to=end-HomeAnchor(s.Target);
            return Launch(s,s.Target,false,balance);
        }
        int Launch(Bird s,Place goal,bool exploring,double balance=0){
            BeginBalance(s.ObservationTime,balance);
            flightNeck.Clear();
            supportSpring=default(SupportSpring);
            lastCurve=default(ToeCurve);
            departure=homeFeet+displayed;var arrival=HomeAnchor(goal)+to;
            attemptStart=s.ObservationTime;attemptFrom=departure;attemptTo=arrival;
            flightBend.Begin(attemptStart);
            contact=outbound?new FlightContact():null;
            foldedAtFeet=homeBody;foldedAtFeet.Offset(-(Vector)homeFeet);
            MeasureFoldedProfile(s,homeBody,true);
            launchParts=parts;launchFeet=homeFeet;launchScale=layoutScale;
            // A stride or extended wing at departure is not a standing-height reference.
            // Moving the shoulders relative to the claws changes the inferred
            // span. This landing is not evidence of unconstrained reach.
            reachTrace=foldedInBranchUnits.IsEmpty||balance!=0||departingBalance!=0?
                null:new LandingReachTrace(foldedInBranchUnits.Height);
            footTurn=-1;localFlight=Crossing(s,goal,arrival);
            legFraction=recoverySeconds=interruptedPhase=strokeStart=liftOffset=0;
            carriedStroke=default(StrokeClock);
            revisionVelocity=new Vector();
            supportPhase=-1;
            routeStart=entryRate=0;PlanClearance(arrival);
            // Read only the accepted arc, never a trial sweep. Replanning
            // after toe-off must not rotate the body back to a new push.
            LaunchGrade=ClearanceGrade(arrival);
            NestReport.Begin(outbound&&Nest!=null&&supportSession==Nest.Session&&Nest.Hollow,DateTime.UtcNow);
            // A fresh leg starts at the life step (legFraction == 0). Its
            // first observed pose may already include part of a frame.
            // Keep the observation clock for the attempt, but measure the
            // leg from the same origin as LegProgress, including that gap.
            BeginShiftedTrace(departure,arrival,branchScale,s.Time);
            timing=new FlightTimingTrace(departure,arrival,branchScale,s.Time,s.Mind.Travel.Timing,
                branchScale>=1?DurationForDistance((arrival-departure).Length):0,exploring);
            Travelling=true;Touchdown=false;hasTail=hadTail=hadFlightHead=hasHeadEdges=hadHeadEdges=false;
            return TravelDuration();
        }
        double ProjectedPace {
            // The nominal 630-pixel habitat spans 6.32 world units. Preserve
            // its calibrated pace when another projection draws the same room.
            get{return branchScale>=1?pixelsPerUnit*(420*6.32/630):420;}
        }
        int DurationForDistance(double distance){
            return Math.Max(2,Math.Min(16,(int)Math.Ceiling(distance/ProjectedPace)+1));
        }
        int TravelDuration(){return DurationForDistance(TravelClock[PathSegments]);}
        FlightPath Crossing(Bird bird,Place goal,Point arrival){
            double unit=pixelsPerUnit;
            double span=unit>0&&SensoryTrace.Finite(unit)?Math.Sqrt((arrival-departure).LengthSquared+(toDepth-fromDepth)*(toDepth-fromDepth))/unit:double.PositiveInfinity;
            return new FlightPath(FlightPlan.Capture(bird,goal),span);
        }
        internal void FootApproach(Bird bird,double leg,out double direction,out double reachAhead){
            direction=GoingLeft(bird)?-1:1;
            reachAhead=0;
            if(leg>=FlightPath.Contact||!(pixelsPerUnit>0))return;
            // The target may be on either side of the projected local station.
            // The foot reaches forward by at most half the stance width and
            // stays on the measured contact as the remaining gap closes.
            var goal=FlightGoal(bird);
            double u=AirProgress(leg);
            double dx=(gripClock.Lateral?goal.X-OnPath(goal,u).X:(goal.X-departure.X)*(1-u))/pixelsPerUnit;
            reachAhead=FlightPath.FootOffset*Math.Tanh(dx/FlightPath.FootOffset);
            if(footTurn<0)return;
            // A change of route does not instantaneously reverse a folded
            // leg. Preserve its previous heading and reach, including if
            // another correction arrives while the feet are still turning.
            double end=Math.Min(FlightPath.Contact,footTurn+.18/LegSeconds(bird));
            double blend=AviaryGeometry.Smooth(footTurn,end,leg);
            direction=AviaryGeometry.Mix(previousDirection,direction,blend);
            reachAhead=AviaryGeometry.Mix(previousReach,reachAhead,blend);
        }
        internal Point FlightGoal(Bird bird){return HomeAnchor(bird.Target)+to;}
        // Displacement of the drawing origin, in the same frame as the
        // claws. Include the bent path, not just the line to the destination.
        Vector3D TravelSinceRelease(Point arrival,double u){
            var moved=OnPath(arrival,u)-departure;
            var travel=footTurn<0?new Vector3D():carriedTravel;
            if(screenRight.HasValue&&screenUp.HasValue)
                return travel+screenRight.Value*moved.X-screenUp.Value*moved.Y;
            if(!(pixelsPerUnit>0))return travel;
            return travel+new Vector3D(moved.X,-moved.Y,0)/pixelsPerUnit;
        }
        // The support is stationary through toe-off. Cancel the initial
        // translation to first order, then yield as the unloaded legs rise.
        // The whole foot moves together and no pressure sample is added.
        internal Vector3D ReleaseShift(Bird bird,double leg,double liftOff){
            if(!(liftOff>0&&liftOff<1))return new Vector3D();
            return ReleaseShift(FlightGoal(bird),AirProgress(leg),liftOff);
        }
        Vector3D ReleaseShift(Point arrival,double u,double liftOff){
            var travel=TravelSinceRelease(arrival,u);
            if(!SensoryTrace.Finite(travel.LengthSquared))return new Vector3D();
            const double radius=FootPose.DigitRadius;
            return travel*((liftOff-1)*radius/Math.Sqrt(radius*radius+travel.LengthSquared));
        }
        // The horizontal leg impulse already matches the first path
        // tangent. Share the remaining vertical velocity equally on both
        // sides of toe-off. The slope change cancels that of the moving
        // frame. Value, slope and curvature all vanish at the outer edges.
        internal double ReleaseRise(double leg){
            if(footTurn>=0){
                // A revised route starts at the displayed pose. Do not
                // start a second push or let replanning prolong this lift.
                if(carriedRise==0)return 0;
                double start=PoseProgress(footTurn),pose=PoseProgress(leg);
                if(pose>=FlightPath.ReleaseEnd)return 0;
                return carriedRise*(1-AviaryGeometry.Smooth(start,FlightPath.ReleaseEnd,pose));
            }
            if(riseSpan<=0)return 0;
            return launchRise*ImpulseWeight(Math.Abs(leg-FlightPath.Push)/riseSpan);
        }

        // Each side of release contributes half the initial path velocity.
        // This curve has slope -2.5 at zero and reaches rest with zero
        // acceleration at one. Thus offset = velocity * span / (2 * 2.5).
        const double ImpulseScale=5;
        static double ImpulseWeight(double q){
            if(q>=1)return 0;
            double rest=1-q;
            return rest*rest*rest*(1+.5*q);
        }
        // Foreshortening of the local X axis is independent of the slope
        // and depth of the two branch anchors used to estimate scene size.
        Vector LeadAxis(double scale){
            if(screenRight.HasValue&&screenUp.HasValue){
                var right=screenRight.Value;var up=screenUp.Value;
                var projected=new Vector(right.X/right.LengthSquared,-up.X/up.LengthSquared);
                if(right.X>1e-6*right.Length&&SensoryTrace.Finite(projected.LengthSquared))return projected;
            }
            return new Vector(PixelsPerUnitAt(scale),0);
        }
        void ContinueFeet(Bird bird,double oldLeg,double newLeg){
            carriedTravel=TravelSinceRelease(FlightGoal(bird),AirProgress(oldLeg));
            double direction,reachAhead;
            FootApproach(bird,oldLeg,out direction,out reachAhead);
            carriedLead=BodyLead(oldLeg);carriedRise=ReleaseRise(oldLeg);
            // The new impulse already includes the departing weight shift.
            departingBalance=0;
            previousDirection=direction;previousReach=reachAhead;footTurn=newLeg;
        }
        readonly Point[] anchors=new Point[5];
        readonly bool[] measured=new bool[5];
        internal void SetAnchor(Place station,Point point){
            if((point-anchors[(int)station]).Length>1.5){timing=null;movingSupport=null;}
            anchors[(int)station]=point;measured[(int)station]=true;
        }
        Point HomeAnchor(Place p){return anchors[(int)p];}
        bool ValidSupport {get{return Surface(supportSession)!=null;}}
        struct ToeCurve {
            public double Phase,Weight,Radius,Slope,Left,Right;
        }
        ToeCurve lastCurve;
        // Local joint shape at the instant of release. No world position,
        // support identity or contact signal follows the toes through space.
        internal void ReleaseToes(BirdMotion motion,double leg){
            if(outbound||interruptedPhase<FlightPath.ExtensionStart||lastCurve.Weight<=0||
                leg>=FlightPath.OpenWing)return;
            double fade=1-FlightPath.SupportBlend(0,FlightPath.OpenWing,leg);
            foreach(var foot in motion.Feet)if(foot.Load==0){
                foot.ReleasedCurve=lastCurve.Weight*fade;
                foot.RemoteX=motion.X;foot.RemoteRadius=lastCurve.Radius;foot.RemoteSlope=lastCurve.Slope;
                foot.RemoteLeft=motion.X+lastCurve.Left;foot.RemoteRight=motion.X+lastCurve.Right;
            }
        }
        internal void PlaceFeet(BirdMotion motion,double cameraUp){
            motion.SupportDeflection=0;
            var support=Abroad?Surface(supportSession):null;double weight=1;
            if(Travelling){
                if(motion.Progress<.5){support=launchSupport;weight=1-AviaryGeometry.Smooth(.10,.30,motion.Progress);}
                else{support=outbound?Surface(supportSession):null;weight=AviaryGeometry.Smooth(.65,FlightPath.Contact,motion.Progress);}
            }
            if(support==null||branchScale<1||Math.Abs(support.Right.X-support.Left.X)<1){
                supportSpring=default(SupportSpring);return;
            }
            if(Blocked)supportSpring=default(SupportSpring);
            double units=1/pixelsPerUnit;
            double gripX=Travelling?(motion.Progress<.5?departure.X:lastSupport.X):(homeFeet+displayed).X+pendingSupportX;
            double left=motion.X+(Math.Min(support.Left.X,support.Right.X)-gripX)*units;
            double right=motion.X+(Math.Max(support.Left.X,support.Right.X)-gripX)*units;
            foreach(var foot in motion.Feet){
                foot.RemoteWeight=weight;foot.RemoteX=motion.X;foot.RemoteRadius=support.Radius*units;
                foot.RemoteLeft=left;foot.RemoteRight=right;
                foot.RemoteUp=Math.Max(.1,cameraUp);
                foot.RemoteSlope=-(support.Right.Y-support.Left.Y)/(support.Right.X-support.Left.X)/foot.RemoteUp;
            }
            if(Travelling&&outbound&&motion.Progress>=FlightPath.ExtensionStart)
                lastCurve=new ToeCurve{Phase=motion.Progress,Weight=weight,Radius=motion.Feet[0].RemoteRadius,
                    Slope=motion.Feet[0].RemoteSlope,Left=left-motion.X,Right=right-motion.X};
            motion.FitRelease();
            motion.SupportDeflection=supportSpring.Sample(motion,support,cameraUp);
        }
        // A provisional report can be corrected back to the original
        // grip before the next physical step. Repeating the velocity
        // estimate then would keep moving the braking curve on a fixed
        // perch. Retain only the inputs of a clear, unloaded direct path.
        // Curves around solids and contact loads never use this shortcut.
        struct DirectApproach {
            internal bool Valid,Swept;
            internal Rect[] Solids;
            internal Point Goal,Start,Feet;
            internal Vector Shown,Velocity;
            internal Vector3D Travel;
            internal double Begin,Rate,Depth,EndDepth,Turn,Direction,Reach,Lead,Rise,Balance;
            internal double Scale,Height,PartsAt;
            internal FlightTimingTrace Timing;
            internal GripClock Clock;
            internal GripDepth Arc;
            internal double DepthSpeed;
            internal LandingReachTrace ReachTrace;
            internal string Session;
        }
        DirectApproach direct;
        GripClock gripClock;
        bool OriginalGrip(double phase,bool same,Point point,bool occupied,Rect[] solids){
            if(occupied||Blocked||!double.IsNegativeInfinity(contactAt)||turnTime!=null||crossings.Count!=0||
                branchScale!=plannedScale||heightScale!=plannedHeightScale){
                direct.Valid=false;return false;
            }
            if(!same){
                direct=new DirectApproach{
                    Valid=(OnPath(lastSupport,AirProgress(phase))-(homeFeet+displayed)).LengthSquared<=1e-14,
                    Goal=lastSupport,Start=departure,Feet=homeFeet,Solids=solids,
                    Shown=displayed,Velocity=revisionVelocity,Travel=carriedTravel,
                    Begin=routeStart,Rate=entryRate,Depth=fromDepth,EndDepth=toDepth,Clock=gripClock,
                    Turn=footTurn,Direction=previousDirection,Reach=previousReach,Lead=carriedLead,
                    Rise=carriedRise,Balance=departingBalance,Timing=timing,ReachTrace=reachTrace,
                    Scale=branchScale,Height=heightScale,PartsAt=lastPartsAt,Session=supportSession};
                return false;
            }
            if(!direct.Valid)return false;
            if(!solids.SequenceEqual(direct.Solids)||direct.Session!=supportSession||
                direct.Shown!=displayed||direct.Feet!=homeFeet||
                direct.EndDepth!=toDepth||direct.Scale!=branchScale||direct.Height!=heightScale||
                direct.PartsAt!=lastPartsAt||(direct.Goal-(HomeAnchor(perchStation)+supportOffset)).LengthSquared>1e-14){
                direct.Valid=false;return false;
            }
            if(phase!=routeStart||point!=direct.Goal||point==lastSupport||
                !direct.Swept||!plannedSolids.SequenceEqual(direct.Solids))return false;
            departure=direct.Start;revisionVelocity=direct.Velocity;carriedTravel=direct.Travel;
            routeStart=direct.Begin;entryRate=direct.Rate;fromDepth=direct.Depth;
            footTurn=direct.Turn;previousDirection=direct.Direction;previousReach=direct.Reach;
            carriedLead=direct.Lead;carriedRise=direct.Rise;departingBalance=direct.Balance;
            timing=direct.Timing;reachTrace=direct.ReachTrace;gripClock=direct.Clock;
            MeasurePath(point);
            return true;
        }
        void CaptureApproach(double phase,double seconds){
            if(!direct.Valid||direct.Swept)return;
            // A neighbour or fixture may have moved since the previous
            // plan. Test the original clock against this report without
            // changing the obstacle history used by NewObstruction.
            if(direct.Solids.Length!=0&&(direct.Begin<=0||direct.Turn<0||
                !ClearSweep(direct.Goal,phase,.5,snapshot:direct.Solids))){
                direct.Valid=false;
                return;
            }
            direct.Swept=true;
            if(fromDepth!=toDepth&&routeStart>0&&routeStart>=PushOff&&
                phase>routeStart&&(lastSupport-departure).Length>=1){
                // Take this sample before the clearance planner changes
                // the arc. Repeated reports at this instant share it.
                double window=Math.Min(.025,(phase-routeStart)*seconds);
                direct.DepthSpeed=(DepthAt(AirProgress(phase))-
                    DepthAt(AirProgress(phase-window/seconds)))/window;
                if(!gripClock.HasDepth)direct.Arc=new GripDepth(pathLength,fromDepth,toDepth);
            }
        }
        void ContinueGripClock(Point point,double phase,double remaining,Vector measured){
            // Only a straight, previously revised leg has the
            // reference clock used here. Always run the clearance planner
            // first. Keep its solution on a turn, load or uncertain bound.
            if(!direct.Valid||direct.Begin<=0||direct.Begin<PushOff||direct.Turn<0||
                direct.EndDepth!=toDepth||
                !direct.Swept||!plannedSolids.SequenceEqual(direct.Solids)||
                turnTime!=null||crossings.Count!=0||Blocked)return;
            // Once the path curves, keep the same reference axes. A new
            // chord would inject lateral velocity at every observation.
            Vector line=direct.Goal-direct.Start,shift=point-direct.Goal,chord=point-departure;
            double length=line.Length;
            if(!(length>=1&&shift.Length<=1.5))return;
            Vector axis=direct.Clock.Lateral?direct.Clock.Axis:line/length;
            double distance=Vector.Multiply(axis,chord);
            if(!(distance>=1&&SensoryTrace.Finite(measured.LengthSquared)&&SensoryTrace.Finite(direct.DepthSpeed)))return;
            bool within=Vector.Multiply(axis,measured)*remaining<=2.8*distance;
            bool spatial=direct.Depth!=toDepth;
            if(spatial&&direct.Arc==null&&!direct.Clock.HasDepth)return;
            var next=direct.Clock.Redirect(axis,shift,chord,length,direct.Rate,
                (FlightPath.Contact-phase)/(FlightPath.Contact-direct.Begin),direct.Arc);
            if(!next.Active)return;
            double dz=toDepth-fromDepth,chord2=chord.LengthSquared+dz*dz;
            if(next.Projected){
                double along=next.EntryRate*distance;
                double slope2=along*along+next.SideSlope*next.SideSlope+next.DepthSlope*next.DepthSlope;
                if(spatial&&!(Math.Abs(next.DepthAtTime(0)-fromDepth)<=1e-8))return;
                // Only the forward and depth coordinates are monotone.
                // Reserve travel even if the lateral shift cancels out.
                if(!(distance+Math.Abs(dz)+next.SideTravelBound<=remaining*RevisionPixelsPerSecond&&
                    slope2<=2.8*2.8*chord2))return;
                within&=(measured.LengthSquared+direct.DepthSpeed*direct.DepthSpeed)*remaining*remaining<=2.8*2.8*chord2;
            }
            // Even before the first small shift, this straight airborne
            // revision has the two-part DistanceAtTime curve. Redirect
            // verified its remaining distance against the displayed pose.
            // The launch, turns and loaded paths were excluded above.
            if(!within&&!next.BoundedTangent(chord2))return;
            // A different clock can bring the same path position
            // to a different height. Check the corrected sweep as well.
            // Roll back to the just-planned trajectory if it is too close.
            double plannedRate=entryRate;
            gripClock=next;entryRate=next.EntryRate;
            if(next.Projected)IntegratePath(point);
            if(pathLength[PathSegments]>remaining*RevisionPixelsPerSecond||
                plannedSolids.Length!=0&&!ClearSweep(point,phase,.5)){
                gripClock=default(GripClock);entryRate=plannedRate;
                if(next.Projected)IntegratePath(point);
            }
        }
        internal void CheckSupport(Bird b){
            // The resident grip is fixed, but its approach can change
            // after toe-off, just like the approach to a foreign rail.
            if(Travelling&&!outbound){CheckCrossing(b);return;}
            if(!Travelling&&!Abroad)return;
            var surface=Surface(supportSession);
            if(surface!=null){
                Point point=surface.Left+(surface.Right-surface.Left)*gripFraction;
                if((point-lastSupport).Length<Math.Max(25,surface.Scale*50)){
                    bool measured=(!Travelling||Touchdown)&&point!=lastSupport&&
                        (surface!=Peer||new BranchReport(surface,pixelsPerUnit).Matches(ContactSample))&&
                        measuredSupport.ContinuesAt(surface,gripFraction,lastSupport,point,
                            pixelsPerUnit,b.Attention.Soles,b.ObservationTime,lastPartsAt);
                    if(Travelling){
                        var solids=Solids().ToArray();
                        // During load transfer the toes already carry the body.
                        // Check the measured pose, not the shape at takeoff.
                        double phase=LegProgress(b);
                        bool loading=phase>=FlightPath.Contact&&previousParts!=null&&!previous.IsEmpty;
                        bool occupied=loading
                            ?Overlap(previousParts,point-(homeFeet+displayed),solids)
                            :!FitsAt(point,point.X<departure.X,solids);
                        if(occupied){
                            var alternative=NearestGrip(supportSession,DateTime.UtcNow);
                            if(!alternative.HasValue){Recover(b);return;}
                            point=alternative.Value;
                            gripFraction=Vector.Multiply(point-surface.Left,surface.Right-surface.Left)/(surface.Right-surface.Left).LengthSquared;
                        }
                        var shift=point-lastSupport;
                        bool carried=Touchdown&&!occupied&&(shift.Length<=Math.Max(2,surface.Radius)||measured)
                            &&previousParts!=null&&!solids.Any(s=>ContactShape(previousParts,s).Any(part=>{
                                if(part.IsEmpty)return false;
                                var next=part;next.Offset(shift);return NeighbourHabitat.Blocks(part,next,s);
                            }));
                        measured&=carried;
                        bool airborne=phase>PushOff&&phase<FlightPath.Contact;
                        bool same=airborne&&phase==supportPhase;
                        if(!same){supportPhase=phase;supportOffset=to;}
                        // Several sub-threshold shifts can add up. After a
                        // replan even a small final change of tangent matters.
                        bool edited=same&&shift.LengthSquared>0&&(phase==routeStart||
                            (point-(HomeAnchor(perchStation)+supportOffset)).Length>1.5);
                        // A small moving endpoint also changes the position
                        // already drawn by u * shift. Rebase it on that pose
                        // while the same grip is reachable in the time left.
                        // Preserve the load solver and its existing tolerance
                        // at contact, including sub-frame registration noise.
                        bool fine=airborne&&!Blocked&&!occupied&&double.IsNegativeInfinity(contactAt)&&
                            shift.LengthSquared>1e-14&&
                            shift.LengthSquared<=1.5*1.5&&CanReviseGrip(b,point,phase);
                        bool restored=airborne&&OriginalGrip(phase,same,point,occupied,solids);
                        if(!restored&&!carried&&(edited||fine||shift.Length>1.5||NewObstruction(b,point,phase))){
                            double seconds=LegSeconds(b);
                            double remaining=seconds*(FlightPath.Contact-phase);
                            if(remaining<=0){Recover(b);return;}
                            // Start the revised path at the last displayed position. The
                            // wingbeat and foot phases keep the same clock through this correction.
                            // A provisional endpoint has had no time to
                            // change either the velocity or the foot pose.
                            if(same&&phase!=routeStart)to=supportOffset;
                            var oldGoal=HomeAnchor(perchStation)+to;
                            if(airborne)CaptureApproach(phase,seconds);
                            var velocity=RevisionSpeed(oldGoal,phase,seconds);
                            ContinueFeet(b,phase,phase);
                            fromDepth=Depth(b);
                            departure=homeFeet+displayed;routeStart=phase;
                            ReplanClearance(point,velocity,remaining);
                            if(pathLength[pathLength.Length-1]>remaining*RevisionPixelsPerSecond){Recover(b);return;}
                            if(airborne)ContinueGripClock(point,phase,remaining,velocity);
                            timing=null;reachTrace=null;
                        }
                    }
                    if(measured)supportSpring.Move(new BranchReport(surface,pixelsPerUnit),
                        (point.Y-lastSupport.Y)/pixelsPerUnit,lastPartsAt);
                    if(!Travelling)pendingSupportX+=point.X-lastSupport.X;
                    lastSupport=point;
                    if(Travelling)to=point-HomeAnchor(perchStation);else restOffset=point-HomeAnchor(perchStation);
                    return;
                }
            }
            // A withdrawn support cannot receive a landing. Recover onto the resident branch.
            Recover(b);
        }
        bool CanReviseGrip(Bird b,Point point,double phase){
            double seconds=LegSeconds(b);
            double remain=FlightPath.Contact-phase;
            // Do not turn a tiny correction into a failed flight when
            // there is no time for another independent segment. Include
            // depth in this preliminary bound. The planned curve still
            // goes through the full obstacle and length checks.
            if(remain<.0001||remain*seconds*RevisionPixelsPerSecond<=1.5)return false;
            double distance=(point-(homeFeet+displayed)).Length+Math.Abs(toDepth-Depth(b));
            return distance<=remain*seconds*RevisionPixelsPerSecond;
        }
        internal bool FitsAt(Point point,bool left,Rect[] solids){
            double ratio=ProjectionRatio(Travelling?launchScale:layoutScale);
            foreach(var part in LandingParts(left,LandingBody(ratio),ratio)){
                if(part.IsEmpty)continue;
                var placed=part;placed.Offset((Vector)point);
                if(solids.Any(s=>NeighbourHabitat.Penetrates(placed,s)))return false;
            }
            return true;
        }
        // A collision can stop the torso short of the intended site while
        // the toes are already supporting weight on the resident branch.
        // Rebase the next pose on that measured grip, never on a free point
        // across the obstacle or on the unreachable end of the original path.
        internal bool RetainResidentGrip(Bird b){
            // A crossing can end on this same piece of wood. The nominal
            // goal may be obstructed even when the feet have a sound grip.
            // Never transfer a foreign landing onto the projected home rail.
            if(!Blocked||!b.Moving||rail==null||rail.Length<2||
                previousParts==null||previousParts.Length!=BodyProjection.PartCount||parts==null||parts.Length!=previousParts.Length||
                b.Duration<=0)return false;
            if(Travelling){
                if(outbound||b.Action!=Act.Ucuyor||LegProgress(b)<1)return false;
            }else if(Abroad||b.Elapsed<b.Duration)return false;
            double age=(Travelling?b.ObservationTime:b.Time)-lastPartsAt;
            if(!(age>=0&&age<=Math.Min(.5,b.Duration*(1-FlightPath.Contact))))return false;
            var feet=previousParts[BodyProjection.Feet];
            var contact=homeFeet+displayed;
            if(feet.IsEmpty||!feet.Contains(contact))return false;
            double margin=pixelsPerUnit*FlightPath.FootOffset;
            if(!(margin>0&&contact.X>=rail[0].X+margin&&contact.X<=rail[rail.Length-1].X-margin))return false;
            // Invert the same projected profile used by LocalGrip. The
            // model's fraction is not a fraction of the full length of wood.
            double fraction=RailFraction(contact.X);
            var grip=RailPoint(fraction);
            if(Math.Abs(grip.X-contact.X)>.01||!feet.Contains(grip)||
                Math.Abs(grip.Y-contact.Y)>margin)return false;
            var solids=Solids(b.Action==Act.Yuruyor).ToArray();
            var adjustment=grip-contact;
            if(HitsFixture(parts,displayed+adjustment,displayed))return false;
            if(Overlap(previousParts,adjustment,solids)||CrossesSolid(previousParts,new Vector(),adjustment,solids))return false;
            // Neither the missed destination nor the nominal brake error is
            // evidence of an unimpeded landing. Keep the existing intention.
            // The verified grip still ends the free stroke.
            if(b.Action==Act.Ucuyor)wingTrace.Interrupt(b.ObservationTime,true);
            if(Travelling){
                // End the interrupted crossing without a success sample, motor
                // reward or a second launch. RestGrip owns the following pose.
                timing=null;movingSupport=null;reachTrace=null;Touchdown=false;
                Arrive(b);ClearLoad();
            }
            var movement=b.Mind.Travel;
            movement.RestGrip=fraction;movement.GoalGrip=null;movement.Active=-1;movement.Motor.Pending=null;
            b.Attention.Flock.InterruptApproach();
            homeFeet=contact;homeBody=previous;parts=previousParts;hasTail=hasTrunk=false;
            gripShift=gripHeight=0;loadedRailX=null;shiftedInTransit=false;displayed=restOffset=new Vector();Blocked=false;
            return true;
        }
        internal void Recover(Bird b){
            if(!Travelling)flightBend.Begin(b.ObservationTime);
            supportSpring=default(SupportSpring);
            drinking=null;wetAt=double.NegativeInfinity;
            NestReport.End(false);
            fromDepth=Depth(b);toDepth=0;
            double oldLeg=LegProgress(b),oldPhase=PoseProgress(oldLeg);
            // The nominal contact time can pass with the landing blocked.
            // Without a measured foothold the body still carries its airborne
            // stroke, lift and reach, even in the final part of the flare.
            bool moving=Travelling&&b.Action==Act.Ucuyor&&!Touchdown&&oldPhase>0;
            bool airborne=moving&&oldPhase>FlightPath.Push;
            bool pushing=moving&&!airborne;
            if(!airborne||!outbound||lastCurve.Phase!=oldPhase)lastCurve=default(ToeCurve);
            var oldStroke=moving?StrokeAt(b,oldLeg):default(StrokeClock);
            double oldLift=moving?localFlight.Height(oldPhase)+LiftCorrection(oldLeg):0;
            if(moving)ContinueFeet(b,oldLeg,pushing?oldLeg:0);else footTurn=-1;
            // ContinueFeet has already captured the entire airborne lead.
            BeginBalance(b.ObservationTime,0);
            if(Travelling&&outbound){
                double now=b.ObservationTime;
                routeEffort.Record(supportSession,attemptFrom,attemptTo,branchScale,now,now-attemptStart,false);
            }
            timing=null;movingSupport=null;reachTrace=null;contact=null;
            if(!Travelling){
                foldedAtFeet=homeBody;if(!foldedAtFeet.IsEmpty)foldedAtFeet.Offset(-(Vector)homeFeet);
                launchParts=parts;launchFeet=homeFeet;launchScale=layoutScale;
            }
            b.Attention.Flock.InterruptApproach();
            // Rebase the new flight at the visible contact point instead of finishing a blocked route.
            if(!pushing)launchSupport=null;
            Touchdown=false;
            to=new Vector();outbound=false;recovering=Travelling=true;
            departure=(previous.IsEmpty?HomeAnchor(b.Station):homeFeet)+displayed;
            Place safe=b.Station;double nearest=Double.PositiveInfinity;
            var solids=Solids().ToArray();
            foreach(Place p in Enum.GetValues(typeof(Place))){
                if(!measured[(int)p])continue;
                var point=HomeAnchor(p);
                double distance=(point-departure).Length;
                if(distance<nearest&&FitsAt(point,point.X<departure.X,solids)){nearest=distance;safe=p;}
            }
            b.Target=safe;b.Mind.Travel.GoalGrip=null;localFlight=Crossing(b,safe,HomeAnchor(safe));
            // A recovery can start between two life ticks. Keep the fractional
            // life clock and date the new leg from the last physical frame.
            legFraction=b.ObservedFraction;
            interruptedPhase=airborne?oldPhase:0;
            carriedStroke=oldStroke;strokeStart=pushing?oldLeg:0;
            liftOffset=moving?oldLift-localFlight.Height(oldPhase):0;
            // A support can disappear while the toes are still uncurling.
            // Retain that fraction of the push on the replacement path,
            // rather than folding both wings and loading the toes again.
            if(pushing)liftOffset/=1-AviaryGeometry.Smooth(0,.60,oldLeg);
            revisionVelocity=new Vector();
            supportPhase=-1;
            routeStart=entryRate=0;PlanClearance(HomeAnchor(safe));b.Elapsed=0;
            if(!moving)LaunchGrade=ClearanceGrade(HomeAnchor(safe));
            recoverySeconds=TravelDuration();
            if(pushing)legFraction-=oldLeg*recoverySeconds;
            b.Duration=(int)Math.Ceiling(recoverySeconds+legFraction);b.Action=Act.Ucuyor;
            b.Mind.Travel.Active=-1;b.Mind.Travel.Motor.Pending=null;
        }
        double LegSeconds(Bird bird){return Travelling&&recoverySeconds>0?recoverySeconds:Math.Max(1,bird.Duration);}
        internal double LegProgress(Bird bird){
            double origin=Travelling?legFraction:0;
            return Life.Unit((bird.Elapsed+bird.ObservedFraction-origin)/LegSeconds(bird));
        }
        internal double PoseProgress(double leg){
            if(!Travelling)return leg;
            double carried=leg+interruptedPhase*(1-leg)*(1-AviaryGeometry.Smooth(0,.60,leg));
            if(interruptedPhase<=FlightPath.Unfold||leg>=.60)return carried;
            // A late interruption must not advance the old pose through
            // contact. Blend the two postures inside their interval, joining
            // the new clock with matching speed and acceleration.
            // Return the folded part of the wing over two opening intervals.
            // The stroke clock itself keeps running forward through the turn.
            double folded=1-FlightPath.WingSpread(interruptedPhase);
            double release=folded*FlightPath.OpenWing*FlightPath.SupportBlend(0,2*FlightPath.OpenWing,leg);
            double flare=AviaryGeometry.Mix(interruptedPhase-release,leg,FlightPath.SupportBlend(0,.60,leg));
            return AviaryGeometry.Mix(carried,flare,
                FlightPath.SupportBlend(FlightPath.Unfold,FlightPath.ExtensionStart,interruptedPhase));
        }
        internal double LiftCorrection(double leg){
            return Travelling?liftOffset*(1-AviaryGeometry.Smooth(0,.60,leg)):0;
        }
        // Phase in turns and its derivative in turns per physical second.
        // Integrate the speed transition analytically. Neither a slow frame
        // nor a second read for body sensing advances the oscillator.
        struct StrokeClock
        {
            public double Turns,Rate;
            const double Cruise=3.65,BrakeAt=.58,BrakeSlope=5.7;
            const double Release=.46,Transition=.5/Cruise;
            void Advance(double time,double span,double endRate){
                // Integral of 1 - smoothstep, constant after the transition.
                double q=Math.Min(time/span,1);
                double area=span*q*(1-q*q*(1-.5*q));
                Turns+=endRate*time+(Rate-endRate)*area;
                Rate+=(endRate-Rate)*q*q*(3-2*q);
            }
            // In the second half of a leg the release ramp has already
            // finished, even after a change of support. Count any cruise
            // before braking, then invert the same phase integral as At.
            internal static double LandingEnd(double leg,double seconds){
                double remaining=1/seconds; // One turn in normalized leg time.
                if(leg<BrakeAt){
                    double steady=(BrakeAt-leg)*Cruise;
                    if(remaining<=steady)return leg+remaining/Cruise;
                    remaining-=steady;
                    leg=BrakeAt;
                }
                double speed=Cruise-BrakeSlope*(leg-BrakeAt);
                double span=FlightPath.Contact-leg;
                if(remaining>=span*(speed-.5*BrakeSlope*span))return FlightPath.Contact;
                // Smaller root without cancellation for a short remaining arc.
                double step=2*remaining/(speed+Math.Sqrt(speed*speed-2*BrakeSlope*remaining));
                return Math.Min(FlightPath.Contact,leg+step);
            }
            public StrokeClock At(double leg,double seconds,double push,double start){
                double lead=0;
                if(Rate==0&&push>0){
                    // A short hop has less time to open the wing than the
                    // release phase would take at cruise. Start the folded
                    // wing at the necessary phase, without overspeeding it.
                    lead=Math.Max(0,Release-Cruise*push*seconds);
                    Rate=(Release-lead)/(push*seconds);
                    Turns=lead+(Release-lead)*Math.Min(1,leg/push);
                }else if(start<push){
                    // A change of support during push-off can change the
                    // remaining time. Fit the remaining turns with a positive
                    // speed, allowing for the mean speed during the ramp.
                    double time=(push-start)*seconds,left=Release-Turns;
                    double span=(2.0/3)*Math.Min(time,left/Rate);
                    if(span>0){
                        double endRate=(left-.5*span*Rate)/(time-.5*span);
                        // A last-millisecond change must not force a whole
                        // speed correction before release. Carry the small
                        // residual phase difference into free flight instead.
                        double limit=span*Cruise/Transition;
                        endRate=Rate+Math.Max(-limit,Math.Min(limit,endRate-Rate));
                        Advance(Math.Max(0,Math.Min(leg,push)-start)*seconds,span,endRate);
                    }
                }
                if(leg<=push)return this;
                // Keep the accumulated phase. Catching up to an unrelated
                // absolute phase can nearly double the rate on long routes.
                Advance((leg-push)*seconds,Transition,Cruise);
                if(lead>0){
                    // Preserve the short hop's original airborne stroke.
                    // Shedding a positive lead only slows the oscillator.
                    double span=.22-push,q=Life.Unit((leg-push)/span);
                    Turns-=lead*q*q*(3-2*q);
                    Rate-=lead*6*q*(1-q)/(span*seconds);
                }
                double approach=Math.Max(0,leg-BrakeAt);
                Turns-=seconds*(.5*BrakeSlope)*approach*approach;
                Rate-=BrakeSlope*approach;
                return this;
            }
        }
        StrokeClock StrokeAt(Bird bird,double leg){
            var clock=Travelling?carriedStroke:default(StrokeClock);
            return clock.At(leg,LegSeconds(bird),PushOff,Travelling?strokeStart:0);
        }
        internal double StrokeTurns(Bird bird,double leg){return StrokeAt(bird,leg).Turns;}
        internal double LandingStrokeEnd(Bird bird,double leg){return StrokeClock.LandingEnd(leg,LegSeconds(bird));}
        double PushOff {get{return Travelling&&interruptedPhase>0?0:FlightPath.Push;}}
        internal bool GoingLeft(Bird b){return Travelling?HomeAnchor(b.Target).X+to.X<departure.X:b.ScreenLeft;}
        internal double SupportedYaw(double yaw,double progress,bool moving=false){
            bool departing=Travelling&&launchSupport!=null&&progress<.45;
            bool residentLanding=Travelling&&!outbound&&!recovering&&launchSupport==null;
            bool resident=!Travelling&&!Abroad&&!moving&&Peer!=null;
            var folded=FoldedAtScale(resident?residentFolded:foldedAtFeet,resident?residentScale:launchScale);
            if(!(resident||residentLanding||(Travelling?outbound||departing:Abroad))||folded.IsEmpty||folded.Height<1)return yaw;
            double approach=departing?1-AviaryGeometry.Smooth(.17,.40,progress):
                Travelling?AviaryGeometry.Smooth(.45,.68,progress):1;
            if(approach==0)return yaw;
            // A tail behind the toes sweeps toward the rim as the body turns.
            // Use the folded silhouette at launch and allow for the braking fan.
            double height=folded.Height;
            double reach=Math.Max(-folded.Left,folded.Right);
            if(Travelling)reach+=.20*height*(1-AviaryGeometry.Smooth(.80,.96,progress));
            var anchor=resident?homeFeet+displayed:departing?departure:lastSupport;
            double clearance=reach;
            foreach(var solid in resident?Peer.OccupiedBody:Solids()){
                if(solid.Bottom<anchor.Y-.55*height||solid.Top>anchor.Y+folded.Bottom)continue;
                double behind=yaw<0?solid.Left-anchor.X:anchor.X-solid.Right;
                if(behind>=0)clearance=Math.Min(clearance,behind-4);
            }
            double shoulder=Math.Min(.3*height,.60*reach);
            double room=Life.Unit((clearance-shoulder)/Math.Max(1,reach-shoulder));
            return yaw*(1-approach*(1-room));
        }
        IEnumerable<Rect> Solids(bool onRail=false){
            if(Peer!=null){
                foreach(var part in onRail?Peer.RailBody:Peer.OccupiedBody)yield return part;
                foreach(var bowl in Peer.Fixtures)yield return bowl;
            }
            // The rear hollow is clear of flights between the two front rails.
            // Legacy flat scenes still need the old projected obstacle.
            if(Nest!=null&&!Nest.BehindRails&&!Nest.Body.IsEmpty&&Nest.Session!=supportSession&&
                (launchSupport==null||Nest.Session!=launchSupport.Session))yield return Nest.Body;
        }
        const double LiftMargin=.28, RampPower=.40, RevisionPixelsPerSecond=540;
        struct Overflight {internal double First,Last,Height,Bend,MaxStretch,ClimbPower,ApproachSpan,EntryLift,ExitLift,SampleSpan;}
        static void SubtractSurface(List<Rect> pieces,Rect known){
            for(int i=pieces.Count-1;i>=0;i--){
                var part=pieces[i];
                if(!NeighbourHabitat.Penetrates(part,known))continue;
                var cut=Rect.Intersect(part,known);pieces.RemoveAt(i);
                if(part.Left<cut.Left)pieces.Add(new Rect(part.TopLeft,new Point(cut.Left,part.Bottom)));
                if(cut.Right<part.Right)pieces.Add(new Rect(new Point(cut.Right,part.Top),part.BottomRight));
                if(part.Top<cut.Top)pieces.Add(new Rect(new Point(cut.Left,part.Top),cut.TopRight));
                if(cut.Bottom<part.Bottom)pieces.Add(new Rect(cut.BottomLeft,new Point(cut.Right,part.Bottom)));
            }
        }
        internal static bool EntersChangedSpace(Rect from,Rect to,Rect[] solids,Rect[] prior){
            foreach(var solid in solids){
                if(!NeighbourHabitat.Blocks(from,to,solid))continue;
                var area=Rect.Intersect(Rect.Union(from,to),solid);
                if(area.Width<=0||area.Height<=0||prior.Any(p=>p.Contains(area)))continue;
                if(!prior.Any(p=>NeighbourHabitat.Penetrates(area,p)))return true;
                // A new silhouette may split an occupied strip or extend it.
                // Only its newly occupied interior can obstruct this route.
                var pieces=new List<Rect>{area};
                foreach(var known in prior){
                    SubtractSurface(pieces,known);
                    if(pieces.Count==0)break;
                }
                if(pieces.Any(p=>NeighbourHabitat.Blocks(from,to,p)))return true;
            }
            return false;
        }
        Rect LaunchBody(){
            var body=foldedAtFeet;
            double ratio=ProjectionRatio(launchScale);
            body.Scale(ratio,ratio);
            return body;
        }
        double TurnShift(Point arrival,Rect body){
            bool left=arrival.X<departure.X;
            return (BodyProjection.FacingLeft(launchParts)??left)==left?0:-body.Right-body.Left;
        }
        static Rect FlightSilhouette(Rect span,double u,double turnShift){
            span.X+=turnShift*AviaryGeometry.Smooth(0,.35,u);
            span.Inflate(.08*span.Height*Math.Sin(Math.PI*u),0);
            return span;
        }
        Vector ForecastOffset(double phase,double u){
            double pose=PoseProgress(phase);
            double lift=localFlight.Height(pose)+LiftCorrection(phase)+ReleaseRise(phase);
            return LeadAxis(branchScale)*BodyLead(phase,u)-new Vector(0,heightScale*lift);
        }
        internal Rect ForecastBody(Point arrival,double phase){
            double u=AirProgress(phase);
            var body=LaunchBody();
            var span=FlightSilhouette(body,u,TurnShift(arrival,body));
            span.Offset((Vector)OnPath(arrival,u));
            span.Offset(ForecastOffset(phase,u));
            return span;
        }
        internal bool NewObstruction(Bird bird,Point arrival,double phase){
            if(phase>=FlightPath.Contact)return false;
            var solids=Solids().ToArray();
            if(solids.Length==0)return false;
            bool resized=branchScale!=plannedScale||heightScale!=plannedHeightScale;
            if(!resized&&solids.SequenceEqual(plannedSolids))return false;
            var previousSpan=ForecastBody(arrival,phase);
            for(int i=1;i<=8;i++){
                double ahead=Math.Min(FlightPath.Contact,phase+i*.1/LegSeconds(bird));
                var span=ForecastBody(arrival,ahead);
                // A fixed surface can enter the new body's swept volume even
                // when its own coordinates are unchanged since takeoff.
                if(resized?solids.Any(s=>NeighbourHabitat.Blocks(previousSpan,span,s)):
                    EntersChangedSpace(previousSpan,span,solids,plannedSolids))return true;
                previousSpan=span;
                if(ahead==FlightPath.Contact)break;
            }
            return false;
        }
        Rect UnraisedBody(Point arrival,Rect body,double turnShift,double push,double u){
            double phase=push+(FlightPath.Contact-push)*TimeAtDistance(u);
            var span=FlightSilhouette(body,u,turnShift);
            span.Offset((Vector)(departure+(arrival-departure)*u));
            span.Offset(ForecastOffset(phase,u));
            return span;
        }
        // Only a support revision carries an incoming velocity through
        // the search. Each candidate has its own tangent and arc length.
        struct IncomingMotion
        {
            internal Vector Velocity;
            internal double Seconds;
        }
        IncomingMotion? incoming;
        Vector RevisionSpeed(Point goal,double phase,double seconds){
            const double window=.025;
            // Keep the planted push in the ordinary launch measurement.
            // A revised airborne segment has no history before its own start.
            if(routeStart>0&&routeStart>=PushOff){
                double age=(phase-routeStart)*seconds;
                // Two support reports can describe one instant. No travel
                // occurred along the first report's provisional tangent.
                if(age==0)return revisionVelocity;
                if(age<0)return new Vector();
                if(age<window){
                    double u=AirProgress(phase);
                    if(gripClock.Lateral)return (OnPath(goal,u)-departure)/age;
                    var displacement=(goal-departure)*u;
                    displacement.Y-=Loft(u);
                    return displacement/age;
                }
            }
            return (OnPath(goal,AirProgress(phase))-OnPath(goal,AirProgress(phase-window/seconds)))/window;
        }
        void ReplanClearance(Point arrival,Vector velocity,double remaining){
            revisionVelocity=Blocked?new Vector():velocity;
            incoming=new IncomingMotion{Velocity=velocity,Seconds=remaining};
            try{PlanClearance(arrival);}
            finally{incoming=null;}
        }
        void ProjectEntry(Point arrival,IncomingMotion motion){
            var tangent=OnPath(arrival,Knot(1))-departure;
            entryRate=tangent.Length>.00001&&!Blocked?Math.Max(0,Math.Min(2.8,
                Vector.Multiply(motion.Velocity,tangent/tangent.Length)*motion.Seconds/Math.Max(1,pathLength[PathSegments]))):0;
        }
        void PlanClearance(Point arrival){
            crossingLift.Clear();
            gripClock=default(GripClock);
            // A new segment already starts at the last displayed position.
            ClearLoad();
            crossings.Clear();
            var body=LaunchBody();
            double turnShift=TurnShift(arrival,body);
            plannedScale=branchScale;
            plannedHeightScale=heightScale;
            plannedSolids=Solids().ToArray();
            double push=Math.Max(PushOff,routeStart);
            // Clearance is measured above the ordinary flight arc. Estimate
            // phase from travelled distance, first on the direct segment and then
            // on the bent route. The contact solver still sweeps the rendered pose.
            MeasurePath(arrival);
            for(int pass=0;pass<2;pass++){
                const int segments=80;
                var shapes=new Rect[segments+1];
                for(int i=0;i<shapes.Length;i++)
                    shapes[i]=UnraisedBody(arrival,body,turnShift,push,i/(double)segments);
                var prior=pass==1?crossings.ToArray():null;
                crossings.Clear();
                bool reserveHit=FindCrossings(arrival,body,shapes);
                if(pass==0){
                    if(crossings.Count==0)return;
                    // If only the added clearance reached the underside of
                    // a second solid, check the gap on the direct clock.
                    // A revised leg keeps its original time and speed limit.
                    if(reserveHit&&incoming.HasValue&&!FreshLaunch){
                        double run=Math.Abs(arrival.X-departure.X);
                        if(run>0&&body.Height>0&&
                            TryCorridor(arrival,push,run,new double[pathRise.Length],false,narrow:true)&&
                            pathLength[PathSegments]<=incoming.Value.Seconds*RevisionPixelsPerSecond)return;
                    }
                    // Restore the original first arc and its own clock
                    // after any failed attempt, including an overlong fit.
                    MeasurePath(arrival);
                    continue;
                }
                if(TryClearance(arrival,push,body.Height))return;
                // The second clock assumes the first arc. Losing a corner
                // on that clock does not prove a direct flight can clear it.
                // Recheck the first solution on its own final clock.
                var fallback=crossings.ToArray();
                crossings.Clear();crossings.AddRange(prior);
                if(TryClearance(arrival,push,body.Height))return;
                // A lower passage must clear the same swept solids. If
                // there is none, leave the original contact unresolved.
                crossings.Clear();crossings.AddRange(fallback);
                MeasurePath(arrival);
                if(crossings.Count>0&&plannedSolids.Length>1)RoundClearance(arrival,push,body.Height,true);
            }
        }
        bool TryClearance(Point arrival,double push,double height){
            bool bridge=crossings.Count>1;
            // Prefer the smooth upper envelope when the whole path fits.
            if(bridge){
                MeasurePath(arrival,true);
                if(ClearSweep(arrival,push))return true;
            }
            MeasurePath(arrival);
            if(ClearSweep(arrival,push)){
                if(bridge)RoundClearance(arrival,push,height);
                return true;
            }
            if(crossings.Count==0||plannedSolids.Length<2)return false;
            if(bridge){
                BridgeClearance();IntegratePath(arrival);
                if(FitUnderCeiling(arrival,push,height))return true;
                MeasurePath(arrival);
            }
            if(!FitUnderCeiling(arrival,push,height))return false;
            if(bridge)RoundClearance(arrival,push,height);
            return true;
        }
        // A straight bridge can meet a ceiling. Round only the inward
        // bends, trying projected radii from eight body heights down to
        // one. Each candidate gets its own arc length, impulse and clock.
        void RoundClearance(Point arrival,double push,double height,bool lowerGap=false){
            double run=Math.Abs(arrival.X-departure.X);
            if(!(run>0&&height>0))return;
            double bend=.5*run*run/height;
            var saved=(double[])pathRise.Clone();
            if(lowerGap){
                // If the approach already uses part of the lift allowance,
                // uniformly lowering both ends can clip the last obstacle.
                // Keep the original solution first, then retry with intact
                // ramps and with the measured headroom at the inner edges.
                double pad=LiftMargin*height;
                var baseline=new double[pathRise.Length];
                if(crossings.Count>1&&(TryGap(arrival,push,bend,baseline,.5*pad,0)||
                   TryGap(arrival,push,bend,baseline,0,0)||
                   TryGap(arrival,push,bend,baseline,.5*pad,.5*pad)||
                   TryGap(arrival,push,bend,baseline,0,pad)))return;
                if(TryCorridor(arrival,push,run,baseline,false))return;
                // A slightly higher crest can turn more gradually. Only a
                // new launch can budget the extra time. An airborne replan
                // must keep its entry speed and previously allotted time.
                if(FreshLaunch){
                    saved.CopyTo(pathRise,0);
                    IntegratePath(arrival);
                    if(TryCorridor(arrival,push,run,baseline,true))return;
                    // If the original arc crossed suspended objects, the
                    // gap below may be too tight for a turn. Allow their
                    // tops to become lower bounds for one more fit. Keep
                    // every unrelated ceiling, and still sweep all solids.
                    saved.CopyTo(pathRise,0);
                    IntegratePath(arrival);
                    var over=new HashSet<Rect>();
                    if(!ClearSweep(arrival,push,0,over)){
                        // The folded silhouette can overlap a neighbour even
                        // when its separately measured parts leave room.
                        bool measured=ArticulatedLaunch&&Peer!=null&&Peer.Measured&&over.All(Peer.IsBodyPart);
                        int duration=TravelDuration();
                        double peak=measured?ApproachTurn(arrival,push):0;
                        if(TryCorridor(arrival,push,run,baseline,true,over))return;
                        if(measured&&TryEasedApproach(arrival,push,over,duration,peak))return;
                    }
                }
            }else if(TryBridge(arrival,push,bend,saved))return;
            saved.CopyTo(pathRise,0);
            IntegratePath(arrival);
        }
        // Compare second differences on the same airborne clock. Sampling
        // at equal horizontal intervals would hide a turn near a steep grip.
        double ApproachTurn(Point arrival,double push){
            double peak=0;
            var previous=departure;
            var velocity=new Vector();
            for(int i=PathSegments/2-2;i<=PathSegments;i++){
                double phase=push+(FlightPath.Contact-push)*i/PathSegments;
                var next=OnPath(arrival,AirProgress(phase));
                var step=next-previous;
                if(i>=PathSegments/2)peak=Math.Max(peak,(step-velocity).LengthSquared);
                velocity=step;previous=next;
            }
            return peak;
        }
        bool TryEasedApproach(Point arrival,double push,HashSet<Rect> over,int duration,double peak){
            var revised=new HashSet<Rect>();
            bool eased=IndividualDescent(arrival,push,over,duration,peak,revised);
            // Compare against the best accepted path, including its set
            // of residual silhouette contacts, not just the original arc.
            if(eased)peak=ApproachTurn(arrival,push);
            var prior=eased?(double[])pathRise.Clone():null;
            if(SharedDescent(arrival,push,eased?revised:over,duration,peak))return true;
            if(!eased)return false;
            prior.CopyTo(pathRise,0);
            IntegratePath(arrival);
            return true;
        }
        // Invert the descending sine at an observed edge. A single crest
        // over several parts must meet every part's own clearance there.
        static double DescentLimit(double height,double gap,double lift){
            if(lift<=0)return double.PositiveInfinity;
            double level=2/Math.PI*Math.Asin(Life.Unit(lift/height));
            return gap*Math.Pow(level,-1/RampPower);
        }
        void FitDescent(Point arrival,double height,double width){
            for(int i=1;i<=PathSegments;i++){
                double gap=1-Knot(i);
                pathRise[i]=gap>=width?ClearanceHeight(Knot(i)):
                    height*Math.Sin(Math.PI/2*Math.Pow(gap/width,RampPower));
            }
            IntegratePath(arrival);
        }
        bool SharedDescent(Point arrival,double push,HashSet<Rect> over,int duration,double peak){
            // The pointwise maximum of separately safe approaches can
            // switch tangent when the head and lower trunk overlap.
            // Replace only the descent after a shared, full-height crest.
            double height=crossings.Max(c=>c.Height),span=1,minimum=0;
            var body=LaunchBody();
            double slack=LiftMargin*body.Height+Math.Max(0,body.Bottom);
            foreach(var c in crossings){
                double gap=1-c.Last;
                // Keep the entire earlier ramp when the linear and
                // rounded profiles are already blending at its edge.
                if(gap>=.10){
                    span=Math.Min(span,gap);
                    continue;
                }
                if(c.Height==height){
                    if(c.Bend<gap)return false;
                    minimum=Math.Max(minimum,Math.Min(gap+c.Bend,gap*c.MaxStretch));
                    span=Math.Min(span,c.ApproachSpan);
                }
                // A thin swept strip has no extra sampled interval.
                span=Math.Min(span,DescentLimit(height,gap+c.SampleSpan,c.Height-slack));
                span=Math.Min(span,DescentLimit(height,gap,c.ExitLift-slack));
            }
            if(!(span>minimum&&minimum>0)||ClearanceHeight(1-span)<height-1e-8)return false;

            // A wider braking arc can shorten the route. Refine the last
            // usable width without crossing the existing clock boundary.
            double width=span,best=0;
            for(int probe=0;probe<6;probe++){
                FitDescent(arrival,height,width);
                if(TravelDuration()==duration){
                    best=minimum=width;
                    if(probe==0)break;
                }else if(TravelDuration()<duration)span=width;
                else break;
                width=(span+minimum)/2;
            }
            if(best==0||ClearanceHeight(1-best)<height-1e-8)return false;
            if(TravelDuration()!=duration)FitDescent(arrival,height,best);
            if(TravelDuration()!=duration||!(ApproachTurn(arrival,push)<peak))return false;
            var tested=new HashSet<Rect>();
            ClearSweep(arrival,push,.5,tested);
            return tested.IsSubsetOf(over);
        }
        bool IndividualDescent(Point arrival,double push,HashSet<Rect> over,int duration,double peak,HashSet<Rect> revised){
            double last=crossings.Max(c=>c.Last);
            // A slightly shorter bend can cross a whole-second boundary.
            // Back off the extension of the braking distance, keeping the
            // original time budget and both heights at the obstacle edge.
            for(double share=1;share>=.125;share*=.5){
                for(int i=1;i<=PathSegments;i++)pathRise[i]=ClearanceHeight(Knot(i),last,share);
                IntegratePath(arrival);
                if(TravelDuration()==duration)break;
            }
            if(TravelDuration()!=duration||!(ApproachTurn(arrival,push)<peak))return false;
            // Even with half a pixel of rounding, no additional surface may
            // enter the sweep. The rendered parts still resolve every contact.
            ClearSweep(arrival,push,.5,revised);
            return revised.IsSubsetOf(over);
        }
        // Adjacent lower bodies can form one crossing. A single peak for
        // both loses the opening over the shorter one. Fit the local bounds
        // after simpler paths fail, or before committing a revised leg
        // to an extra climb caused by padding alone. Keep both grips fixed.
        bool TryCorridor(Point arrival,double push,double run,double[] floor,bool fullPad,
            HashSet<Rect> over=null,bool narrow=false){
            var body=LaunchBody();
            double shift=TurnShift(arrival,body),pad=LiftMargin*body.Height;
            // Crossing over a suspended piece can require lifting the
            // entire silhouette from below it. Budget at most one extra
            // body height and keep the same turning diameter and guards.
            double margin=over!=null?body.Height:(fullPad?pad:.5*pad);
            double cap=crossings.Max(c=>c.Height)+margin;
            var ceiling=new double[PathSegments+1];
            var spline=new ClearanceSpline();
            floor[0]=floor[PathSegments]=0;
            bool liftedCeiling=false;
            // Re-evaluate the ordinary flight arc on the candidate's clock
            // if the first sweep clips an edge. Keep the final half pixel
            // guard independent of the fitting allowance.
            for(int pass=0;pass<2;pass++){
                // The tight retry uses the existing one-pixel minimum for
                // fitting. Never relax the half-pixel verification sweep.
                double padding=narrow&&pass>0?1:Math.Max(1,((pass==0||fullPad) ? .125 : .25)*pad);
                bool feasible=true;
                liftedCeiling=false;
                for(int i=1;i<PathSegments;i++){
                    var span=UnraisedBody(arrival,body,shift,push,i/(double)PathSegments);
                    span.Inflate(.5*run/PathSegments,0);
                    double low=0,high=cap;
                    foreach(var solid in plannedSolids){
                        if(solid.Right<span.Left||solid.Left>span.Right)continue;
                        if(solid.Bottom<=span.Top){
                            if(over==null||!over.Contains(solid)){
                                high=Math.Min(high,span.Top-solid.Bottom-padding);
                                continue;
                            }
                            liftedCeiling=true;
                        }
                        low=Math.Max(low,span.Bottom-solid.Top+padding);
                    }
                    if(high<low){feasible=false;break;}
                    floor[i]=low;ceiling[i]=high;
                }
                if(!feasible){
                    if(narrow&&pass==0)continue;
                    return false;
                }
                if(!spline.Fit(floor,ceiling))break;
                for(int i=1;i<=PathSegments;i++)pathRise[i]=spline.At(Knot(i)*PathSegments);
                if(!FitsTurns(arrival,body.Height,cap))break;
                if(FreshLaunch){
                    IntegratePath(arrival,body.Height);
                    if(turnTime==null)return false;
                    if(ClearSweep(arrival,push,.5))return true;
                    // Refit on this clock if extra headroom was needed.
                    if(fullPad)continue;
                }
                // The original, lower route may still fit at its old pace.
                IntegratePath(arrival);
                if(ClearSweep(arrival,push,.5))return true;
            }
            // Only use a high crest for an actual overhead obstruction. A hit on a
            // low post alone must not replace the ordinary approach with a steep drop.
            return liftedCeiling&&TryRoundedCrest(arrival,push,run,body.Height,cap,floor,ceiling);
        }
        bool FitsTurns(Point arrival,double height,double cap){
            Vector prior=new Vector();
            for(int i=1;i<=PathSegments;i++){
                double rise=pathRise[i];
                if(!(rise>=-.01&&rise<=cap+.01))return false;
                pathRise[i]=Math.Max(0,rise);
                var v=OnPath(arrival,Knot(i))-OnPath(arrival,Knot(i-1));
                // Even an open gap can require an abrupt reversal of
                // slope. The projected turning diameter must fit the body.
                if(!(v.Length>0))return false;
                if(i>1&&height*(v/v.Length-prior/prior.Length).Length>v.Length+prior.Length)return false;
                prior=v;
            }
            return true;
        }
        // A post close to either grip can make dy/dx very large even on a
        // straight tangent. Round the two corners by distance along those
        // tangents instead of penalising the rate of change of slope in x.
        bool TryRoundedCrest(Point arrival,double push,double run,double height,double cap,double[] floor,double[] ceiling){
            int first=Array.FindIndex(floor,v=>v>0),last=Array.FindLastIndex(floor,v=>v>0);
            if(first<1||last>=PathSegments)return false;
            double left=(first-.5)*run/PathSegments,right=(PathSegments-last-.5)*run/PathSegments;
            // Keep at least one body height of straight approach on each
            // side and never overlap the two turns on the crest.
            double trim=Math.Min(cap-height,.5*(run-left-right));
            if(!(trim>0))return false;
            for(int i=1;i<=PathSegments;i++){
                double u=Knot(i);
                pathRise[i]=Math.Min(RoundedLift(u*run,left,cap,trim),RoundedLift((1-u)*run,right,cap,trim));
            }
            if(!FitsTurns(arrival,height,cap))return false;
            // Bounds were measured on uniform horizontal intervals, unlike
            // pathRise. Keep unrelated ceilings, then recheck the complete
            // silhouette against all solids on the new clock.
            for(int i=1;i<PathSegments;i++)
                if(ceiling[i]<cap&&SamplePath(pathRise,i/(double)PathSegments)>ceiling[i])return false;
            IntegratePath(arrival,height);
            if(turnTime==null)return false;
            if(ClearSweep(arrival,push,.5))return true;
            if(!FreshLaunch||!ArticulatedLaunch||!(pixelsPerUnit>0&&branchScale>=1))return false;
            bool toLeft=arrival.X<departure.X;
            double rear;
            if(launchSupport!=null)rear=toLeft?launchSupport.Right.X:launchSupport.Left.X;
            else if(rail!=null&&rail.Length>=2)rear=toLeft?rail[rail.Length-1].X:rail[0].X;
            else return false;
            double room=(toLeft?rear-departure.X:departure.X-rear)-.5*GripWidth;
            if(!(room>0))return false;
            var poses=new Rect[PathSegments+1];
            for(int i=0;i<poses.Length;i++){
                double phase=push+(FlightPath.Contact-push)*i/PathSegments;
                poses[i]=ForecastBody(arrival,phase);
                poses[i].Inflate(.5,.5);
            }
            double width=Math.Min(room,GripWidth);
            double interval=(FlightPath.Contact-push)*TravelDuration()/PathSegments;
            int span=LaunchLoadSpan(width,run,interval,ReleaseSpeed);
            return LaunchSlide(poses,plannedSolids,width,toLeft,span);
        }
        // OnPath stays between the two grip X coordinates. Give the
        // contact spring the full run as lost travel and the full stance
        // as deflection. Hold its phase at zero for maximum damping time.
        // Retire that allowance only after even this load has cleared.
        internal static int LaunchLoadSpan(double width,double run,double interval,double speed){
            var load=new FlightLoad();
            load.Measure(0,0,run,0,width);
            for(int i=1;i<=PathSegments;i++)
                if(load.Release(i*interval,0,0,speed)==0)return i;
            return PathSegments;
        }
        // A body already against a post can rise along its near face.
        // Test an entire folded silhouette, with room for the lateral
        // contact reaction. This does not move the launch or landing point.
        internal static bool LaunchSlide(Rect[] poses,Rect[] solids,double width,bool left,int loadSpan=PathSegments){
            if(!(width>0))return false;
            var first=poses[0];
            var contacts=new HashSet<Rect>();
            double limit=Math.Min(width,.5*first.Width);
            double forward=left?-first.Left:first.Right;
            double shift=0;
            int last=0;
            for(int i=1;i<poses.Length;i++){
                var a=poses[i-1];var b=poses[i];
                foreach(var solid in solids){
                    if(!NeighbourHabitat.Blocks(a,b,solid))continue;
                    double edge=left?-solid.Right:solid.Left;
                    if(solid.Top>=first.Bottom||Math.Abs(edge-forward)>limit)return false;
                    double reach=left?-Math.Min(a.Left,b.Left):Math.Max(a.Right,b.Right);
                    shift=Math.Max(shift,reach-edge+1);
                    if(shift>limit)return false;
                    contacts.Add(solid);
                    last=i;
                }
            }
            if(last==0||!(shift>0)||last+1>=poses.Length)return false;
            // Split rectangles on one face form the same post. Do not
            // bridge an air gap to a separate hanging edge.
            foreach(var face in contacts.GroupBy(s=>left?s.Right:s.Left)){
                if(face.Max(s=>s.Bottom)<=first.Top)return false;
                double top=first.Top;
                foreach(var piece in face.OrderByDescending(s=>s.Bottom)){
                    if(piece.Bottom<top)return false;
                    top=Math.Min(top,piece.Top);
                }
            }
            // Keep the rise nearly vertical up to clearance. Reject a
            // horizontal transit through a post, a lid or a descending leg.
            for(int i=1;i<=last;i++){
                var p=poses[i];
                if(p.Bottom>=poses[i-1].Bottom||
                    Math.Abs((p.Left-first.Left)+(p.Right-first.Right))>2*limit)return false;
            }
            // Sweep against every solid again. Beyond the post the
            // reaction may decay at any rate within the tested interval.
            double dx=left?shift:-shift;
            var prior=first;prior.Offset(dx,0);
            for(int i=1;i<poses.Length;i++){
                var body=poses[i];
                // Sweep the union for one full clearance interval, then
                // keep checking the unshifted silhouette through touchdown.
                if(i-last<=loadSpan){
                    body.Offset(dx,0);
                    if(i>last)body.Union(poses[i]);
                }
                foreach(var solid in solids)
                    if(NeighbourHabitat.Blocks(prior,body,solid))return false;
                prior=body;
            }
            return true;
        }
        static double RoundedLift(double x,double corner,double cap,double trim){
            double span=Math.Sqrt(corner*corner+cap*cap),take=trim*corner/span;
            if(x>=corner+trim)return cap;
            if(x<=corner-take)return x*cap/corner;
            // Quartic Bezier with the middle control at the corner and the
            // others halfway along each trimmed tangent. Both ends have zero
            // curvature. Horizontal progress is monotone, so invert it in place.
            double low=0,high=1;
            for(int i=0;i<28;i++){
                double t=.5*(low+high),q=1-t;
                if(corner-take*q*q*q*(1+t)+trim*t*t*t*(1+q)<x)low=t;else high=t;
            }
            double back=1-.5*(low+high);
            return cap-trim*cap/span*back*back*back*(2-back);
        }
        bool TryBridge(Point arrival,double push,double bend,double[] baseline){
            for(int span=8;span>=1;span/=2){
                BridgeClearance(bend/span);
                IntegratePath(arrival);
                if(ClearSweep(arrival,push,.5))return true;
                if(span>1)baseline.CopyTo(pathRise,0);
            }
            return false;
        }
        // Only after both full profiles failed. Keep the two outer ramps.
        // On the inside, starting the parabola a distance d before an edge
        // spends bend*d*d there. A sloping crossing can afford more at the
        // end that required less lift. Reserve a pixel for the padded sweep
        // and let the full recomputed trajectory decide whether it fits.
        bool TryGap(Point arrival,double push,double bend,double[] baseline,double trim,double allowance){
            double first=crossings.Min(c=>c.First),last=crossings.Max(c=>c.Last);
            double room=Math.Max(0,allowance-1);
            Array.Clear(pathRise,0,pathRise.Length);
            foreach(var cross in crossings){
                double h=cross.Height-trim,half=.5*(cross.Last-cross.First);
                double left=allowance>0?Math.Min(half,Math.Sqrt((cross.Height-cross.EntryLift+room)/bend)):0;
                double right=allowance>0?Math.Min(half,Math.Sqrt((cross.Height-cross.ExitLift+room)/bend)):0;
                for(int i=1;i<PathSegments;i++){
                    double u=Knot(i);
                    double before=cross.First>first?cross.First+left-u:0;
                    double after=cross.Last<last?u-cross.Last+right:0;
                    double offset=Math.Max(0,Math.Max(before,after));
                    pathRise[i]=Math.Max(pathRise[i],Math.Min(h*ClearanceBlend(cross,u),h-bend*offset*offset));
                }
            }
            pathRise.CopyTo(baseline,0);
            return TryBridge(arrival,push,bend,baseline);
        }
        double SamplePath(double[] values,double u){
            int low=0,high=PathSegments;
            while(high-low>1){
                int mid=(low+high)/2;
                if(Knot(mid)<u)low=mid;else high=mid;
            }
            double fraction=(u-Knot(low))/(Knot(high)-Knot(low));
            if(turnTime!=null&&values==turnTime)
                fraction=FlightPace.Within(fraction,high,pathLength,turnTime,turnRates,true);
            return AviaryGeometry.Mix(values[low],values[high],fraction);
        }
        double TimeAtDistance(double u){
            double length=TravelClock[PathSegments];
            if(!gripClock.Projected&&length<.01||u==0||u==1)return u;
            // Projected progress is measured on the original approach
            // axis, independent of the arc table being integrated.
            double target=gripClock.Projected?u:SamplePath(TravelClock,u)/length;
            // Split once at the junction of the launch and braking curves.
            double centre=DistanceAtTime(.5);
            if(target==centre)return .5;
            double lo=target<centre?0:.5,hi=lo+.5;
            double fa=(lo==0?0:centre)-target,fb=(hi==1?1:centre)-target;
            // ab and bt are slopes of time with respect to distance.
            double ab=.5/(fb-fa),t=lo-fa*ab;
            // Invert the same progress curve used for drawing. Three recent
            // (distance, time) pairs give an inverse quadratic estimate.
            // Keep a separate bracket, even if all three are on one side.
            double b=hi;
            const double tolerance=2e-15;
            for(int i=0;i<10;i++){
                double f=DistanceAtTime(t)-target;
                if(Math.Abs(f)<=tolerance)return t;
                if(f<0)lo=t;else hi=t;
                if(f==fa||f==fb)break;
                double bt=(t-b)/(f-fb);
                double next=t-f*(bt-fb*(bt-ab)/(f-fa));
                ab=bt;fa=fb;b=t;fb=f;
                t=next>lo&&next<hi?next:(lo+hi)*.5;
            }
            // Near zero speed the inverse can be very steep. Bisection
            // still converges when two samples round to the same distance.
            for(int i=0;i<40;i++){
                double mid=(lo+hi)*.5;
                double f=DistanceAtTime(mid)-target;
                if(Math.Abs(f)<=tolerance)return mid;
                if(f<0)lo=mid;else hi=mid;
            }
            return (lo+hi)*.5;
        }
        // In fractions of airborne time and path length the release term
        // r*(1-smoothstep(2t))*t*(1-t)^2 loses 3r of acceleration at t=.5.
        // Adjust only the middle fifth. Keep the timing of the push and
        // braking arcs, where a different speed changes wing clearance.
        static double MidpointBlend(double time,double r){
            const double width=.10;
            double x=time-.5,u=Math.Abs(x)/width;
            if(u>=1)return 0;
            // Right minus left derivatives of the uncorrected distance.
            double accel=-3*r,jerk=36+6*r,snap=-576+240*r;
            // Two quintic corrections. The cubic zero at each outside edge
            // preserves distance, speed and acceleration. Keep half distance
            // at x=0 and cancel the jumps through the fourth derivative there.
            double velocity=-width*(snap*width*width-36*accel)/384;
            double quadratic=jerk*width/36+(x<0?accel:-accel)/4;
            double s=1-u;
            return x*s*s*s*(velocity*(1+3*u)+x*quadratic);
        }
        double DistanceAtTime(double time){
            if(gripClock.Active)return gripClock.Progress(time);
            bool launch=FreshLaunch;
            double blend=launch?MidpointBlend(time,releaseRate):0;
            if(time<=.5){
                double rate=launch?releaseRate*(1-AviaryGeometry.Smooth(0,.5,time)):entryRate;
                double normal=AviaryGeometry.Smooth(0,1,time)+rate*time*(1-time)*(1-time)+blend;
                if(launch&&releaseRate<FlightPath.ReleaseRate){
                    // Recover some distance before the turn instead of
                    // concentrating the catch-up at the top of a steep rise.
                    // In half-flight time x, W=x^3(1-x)^6 preserves through
                    // acceleration at release and through snap at midflight.
                    // For F=x(2-x)^2(1-x)^2(1+2x)/8 (unit release term),
                    // integral(F'W') / (2 integral(W'^2)) on [0,1] gives
                    // the least-squares fit to half the missing speed.
                    double x=2*time,y=1-x,window=x*y*y;
                    normal+=(FlightPath.ReleaseRate-releaseRate)*(5423.0/576)*window*window*window;
                }
                if(interruptedPhase<=FlightPath.FoldWing||routeStart>0||entryRate!=0)return normal;
                // With no push and a folded hand, the climb cannot have the
                // initial acceleration of a full wing. Integrate a quintic
                // speed ramp up to the existing midpoint speed of 1.5. There
                // position, speed and acceleration join the same braking arc.
                double u=3*time;
                double opening=u<1?.5*u*u*u*u*(2.5+u*(u-3)):1.5*time-.25;
                return AviaryGeometry.Mix(opening,normal,FlightPath.WingSpread(interruptedPhase));
            }
            // A revised route keeps its entry speed. For a fixed entry rate
            // the two halves already match through acceleration. Compute the
            // remaining gap to avoid overshooting by an ulp at touchdown.
            double gap=1-time,v=launch?0:entryRate;
            return 1-gap*gap*gap*(16-5*v-(3-v)*gap*(12-8*gap))+blend;
        }
        double ExtraLift(Rect pose,ref bool reserveHit){
            var raised=pose;
            // Several touching strips may be the same solid. Continue up only
            // while the displaced body actually overlaps another surface.
            for(int i=0;i<plannedSolids.Length;i++){
                double top=double.PositiveInfinity;
                foreach(var solid in plannedSolids){
                    if(!NeighbourHabitat.Penetrates(raised,solid))continue;
                    // Removing the last pad would leave at least half a
                    // pixel on both sides. The full sweep still has to fit.
                    if(i>0&&solid.Bottom<=raised.Top+LiftMargin*pose.Height-1)reserveHit=true;
                    top=Math.Min(top,solid.Top);
                }
                if(double.IsPositiveInfinity(top))break;
                raised.Offset(0,top-raised.Bottom-LiftMargin*pose.Height);
            }
            return pose.Bottom-raised.Bottom;
        }
        // The first pose inside a solid is already too late for a steep climb.
        // Refine both edges of an occupied run, including the reverse sweep.
        double EntryFraction(Rect outside,Rect inside,bool atGrip){
            double first=1;
            foreach(var solid in plannedSolids){
                double enter;
                if(NeighbourHabitat.Penetrates(inside,solid)&&NeighbourHabitat.ContactTime(outside,inside,solid,out enter)){
                    // Landing can move a tangent a quarter pixel outwards.
                    // Give that pose the same ramp as exact contact, then
                    // blend back to the measured edge by half a pixel.
                    // Only the endpoint estimate changes. A fixture, a
                    // thin swept strip and the final solid tests stay exact.
                    if(atGrip&&ArticulatedLaunch&&Peer!=null&&Peer.IsBodyPart(solid)){
                        double x=Math.Max(outside.Left-solid.Right,solid.Left-outside.Right);
                        double y=Math.Max(outside.Top-solid.Bottom,solid.Top-outside.Bottom);
                        double gap=Math.Max(x,y);
                        if(gap>=0&&gap<.5)
                            enter=AviaryGeometry.Mix(1,enter,AviaryGeometry.Smooth(NeighbourHabitat.LandingNudge,.5,gap));
                    }
                    first=Math.Min(first,enter);
                }
            }
            return first;
        }
        bool ArticulatedLaunch {
            get{return launchParts!=null&&launchParts.Length==BodyProjection.PartCount&&
                !launchParts[0].IsEmpty&&!launchParts[BodyProjection.Feet].IsEmpty;}
        }
        bool FindCrossings(Point arrival,Rect body,Rect[] shapes){
            bool reserveHit=false;
            var cross=new Overflight();
            int segments=shapes.Length-1;
            // A tangent at the grip can return 0.9999999999999998
            // after the reverse sweep. Treat it as the endpoint when
            // choosing the ramp, or the entire drop lands in one knot.
            // Only normalized ramp coordinates are rounded. The swept
            // contact and final pixel tests still use the full geometry.
            const double gripRoundoff=1e-12;
            double distance=(arrival-departure).Length;
            // With separate body and foot measurements the bounding box can
            // include a low tail beside the grip. Allow smoothing to spend the
            // margin and that overhang, never the height needed by the feet.
            // A single solid rectangle has no evidence of a free corner.
            double slack=ArticulatedLaunch?LiftMargin*body.Height+Math.Max(0,body.Bottom):0;
            for(int i=1;i<=segments;i++){
                var from=shapes[i-1];var to=shapes[i];
                double lift=i<segments?ExtraLift(shapes[i],ref reserveHit):0;
                if(lift>0){
                    double u=i/(double)segments;
                    if(cross.Height==0){
                        double first=(i-1+EntryFraction(from,to,i==1))/segments;
                        cross.First=first>gripRoundoff?first:u;
                        cross.EntryLift=lift;
                    }
                    cross.Last=u;cross.ExitLift=lift;cross.Height=Math.Max(cross.Height,lift);
                }else if(cross.Height>0){
                    double last=(i-EntryFraction(to,from,i==segments))/segments;
                    if(last<1-gripRoundoff)cross.Last=last;
                    AddCrossing(cross,body.Height,distance,slack,1.0/segments);cross=new Overflight();
                }
                // A slender surface can lie entirely between two planned
                // poses. Find the portion of the sweep that enters it.
                foreach(var solid in plannedSolids){
                    if(NeighbourHabitat.Penetrates(from,solid)||NeighbourHabitat.Penetrates(to,solid))continue;
                    double enter,reverse;
                    if(!NeighbourHabitat.ContactTime(from,to,solid,out enter)||
                        !NeighbourHabitat.ContactTime(to,from,solid,out reverse))continue;
                    double exit=1-reverse;
                    var span=Rect.Union(FlightShapeAt(from,to,enter),FlightShapeAt(from,to,exit));
                    double extra=ExtraLift(span,ref reserveHit);
                    if(extra<=0)continue;
                    double first=(i-1+enter)/segments,last=(i-1+exit)/segments;
                    double middle=(first+last)*.5;
                    AddCrossing(new Overflight{First=first>gripRoundoff?first:middle,Last=last<1-gripRoundoff?last:middle,
                        Height=extra,EntryLift=extra,ExitLift=extra},body.Height,distance,slack);
                }
            }
            return reserveHit;
        }
        static Rect FlightShapeAt(Rect from,Rect to,double t){
            return new Rect(from.TopLeft+(to.TopLeft-from.TopLeft)*t,from.BottomRight+(to.BottomRight-from.BottomRight)*t);
        }
        void AddCrossing(Overflight cross,double height,double distance,double slack,double sample=0){
            cross.SampleSpan=sample;
            double high=AviaryGeometry.Smooth(.75*height,1.15*height,cross.Height);
            cross.Bend=high*Math.Min(.27,.45*cross.Height/Math.Max(1,distance));
            // Invert the sine and power in ClearanceHeight and Ramp once per
            // crossing. At the edge the lift must still reach Height - slack.
            double edge=2/Math.PI*Math.Asin(Life.Unit(1-slack/cross.Height));
            cross.MaxStretch=edge>0?Math.Pow(edge,-1/RampPower):double.PositiveInfinity;
            // A lower trailing edge can allow braking to begin earlier.
            // Preserve its own required lift and the full height one sample
            // before it. A thin swept strip has no extra sampled interval.
            double gap=1-cross.Last;
            if(gap>0&&gap<.20&&cross.Bend>0&&ArticulatedLaunch&&FreshLaunch){
                double limit=(gap+sample)*cross.MaxStretch;
                double last=2/Math.PI*Math.Asin(Life.Unit((cross.ExitLift-slack)/cross.Height));
                if(last>0)limit=Math.Min(limit,gap*Math.Pow(last,-1/RampPower));
                cross.ApproachSpan=Math.Min(limit,gap+high*Math.Min(.27,cross.Height/Math.Max(1,distance)));
            }
            // A fractional power at release gave even a wide gap a nearly
            // vertical first tangent. During push-off fit a finite slope to
            // the measured run. At the first obstruction 1-(1-t)^p must
            // reach at least edge, with the crest flattening continuously.
            if(cross.Bend>0&&cross.First>0&&cross.First<.20&&routeStart==0&&footTurn<0){
                double run=Math.Min(cross.First+cross.Bend,cross.First*cross.MaxStretch);
                double t=cross.First/run;
                if(t>0&&t<1&&edge<1){
                    double power=Math.Log(1-edge)/Math.Log(1-t);
                    if(SensoryTrace.Finite(power))cross.ClimbPower=Math.Max(1.5,power);
                }
            }
            crossings.Add(cross);
        }
        // Subtract bend*u^2 before taking the upper hull, then add it
        // back. With zero bend this gives the taut bridge. Otherwise each
        // exposed corner gets only as much lift as is needed to bound the
        // increase of slope. Work in the nonuniform distance coordinate.
        void BridgeClearance(double bend=0){
            int[] hull=new int[PathSegments+1];
            int top=0;
            for(int i=1;i<=PathSegments;i++){
                while(top>0){
                    int a=hull[top-1],b=hull[top];
                    double left=Knot(b)-Knot(a),right=Knot(i)-Knot(b);
                    if((pathRise[b]-pathRise[a])*right+bend*left*right*(left+right)>=
                       (pathRise[i]-pathRise[b])*left)break;
                    top--;
                }
                hull[++top]=i;
            }
            for(int j=1;j<=top;j++){
                int a=hull[j-1],b=hull[j];
                if(b-a<=1)continue;
                double u=Knot(a),width=Knot(b)-u;
                for(int i=a+1;i<b;i++){
                    double dx=Knot(i)-u;
                    double rise=AviaryGeometry.Mix(pathRise[a],pathRise[b],dx/width)-bend*dx*(width-dx);
                    pathRise[i]=Math.Max(pathRise[i],rise);
                }
            }
        }
        // A higher path could meet a ceiling or a suspended fixture.
        // Keep the original solution unless the entire revised sweep fits.
        bool ClearSweep(Point arrival,double push,double padding=0,HashSet<Rect> hits=null,Rect[] snapshot=null){
            if(hits!=null)hits.Clear();
            var before=ForecastBody(arrival,push);
            if(padding>0)before.Inflate(padding,padding);
            for(int i=1;i<=PathSegments;i++){
                double phase=push+(FlightPath.Contact-push)*i/PathSegments;
                var after=ForecastBody(arrival,phase);
                if(padding>0)after.Inflate(padding,padding);
                foreach(var solid in snapshot??plannedSolids){
                    if(!NeighbourHabitat.Blocks(before,after,solid))continue;
                    if(hits==null)return false;
                    hits.Add(solid);
                }
                before=after;
            }
            return hits==null||hits.Count==0;
        }
        // A climbing arc can use up headroom under a suspended surface.
        // Estimate how much of its padding to yield from the observed
        // overlap. Scale the entire arc so both ends and slopes stay joined.
        bool FitUnderCeiling(Point arrival,double push,double height){
            double trim=0;
            var before=ForecastBody(arrival,push);
            double previous=0;
            for(int i=1;i<=PathSegments;i++){
                double phase=push+(FlightPath.Contact-push)*i/PathSegments;
                var after=ForecastBody(arrival,phase);
                double rise=Loft(AirProgress(phase));
                foreach(var solid in plannedSolids){
                    if(!NeighbourHabitat.Blocks(before,after,solid))continue;
                    double available=Math.Min(previous,rise);
                    double drop=solid.Bottom-Math.Min(before.Top,after.Top)+1;
                    if(!(available>drop))return false;
                    trim=Math.Max(trim,drop/available);
                }
                previous=rise;before=after;
            }
            if(!(trim>0&&trim*pathRise.Max()<=LiftMargin*height))return false;
            for(int i=1;i<pathRise.Length;i++)pathRise[i]*=1-trim;
            // Recompute distance, impulse and phase before accepting. A
            // half pixel covers rounding on either side of the drawn pose.
            IntegratePath(arrival);
            return ClearSweep(arrival,push,.5);
        }
        void MeasurePath(Point arrival,bool bridge=false){
            for(int i=1;i<pathRise.Length;i++)pathRise[i]=ClearanceHeight(Knot(i));
            if(bridge)BridgeClearance();
            IntegratePath(arrival);
        }
        double ClearanceGrade(Point arrival){
            // Only the extra upward part of a measured clearance counts.
            // The first segment includes depth. Neither a higher branch
            // alone nor the empty corners of a coarse box imply a steep push.
            if(!FreshLaunch||!ArticulatedLaunch||!(pixelsPerUnit>0&&pathLength[1]>0&&pathRise[1]>0)||
                (Peer!=null&&!Peer.Measured&&!Peer.Body.IsEmpty))return 0;
            double rise=pathRise[1]-(arrival.Y-departure.Y)*Knot(1);
            if(!(rise>0))return 0;
            double grade=Life.Unit(Math.Min(pathRise[1],rise)/pathLength[1]);
            return grade*AviaryGeometry.Smooth(.5,.85,grade);
        }
        void IntegratePath(Point arrival,double turnHeight=0){
            var arc=turnHeight>0?new Point3D[pathLength.Length]:null;
            var previousPoint=departure;
            double previousDepth=fromDepth;
            for(int i=1;i<pathLength.Length;i++){
                double u=Knot(i);
                var p=departure+(arrival-departure)*u;p.Y-=pathRise[i];
                if(gripClock.Lateral)p+=gripClock.Offset(u,TimeAtDistance(u));
                double z=DepthAt(u),dz=z-previousDepth;
                previousDepth=z;
                if(arc!=null)arc[i]=new Point3D(p.X-departure.X,p.Y-departure.Y,z-fromDepth);
                pathLength[i]=pathLength[i-1]+Math.Sqrt((p-previousPoint).LengthSquared+dz*dz);
                previousPoint=p;
            }
            if(arc!=null&&turnRates==null)turnRates=new double[pathLength.Length];
            turnTime=arc==null?null:FlightPace.Integrate(arc,pathLength,turnHeight,turnRates);
            // Set the clock before the first silhouette or sweep can be
            // queried, even on a direct path or a restored alternative.
            if(incoming.HasValue)ProjectEntry(arrival,incoming.Value);
            // The planted push and the first free segment use the same
            // distance-to-time ratio, including any turn allowance.
            var clock=TravelClock;
            // The feet stay planted while the trunk accelerates in the
            // horizontal direction of the first tangent. Share this impulse
            // across release just as for its vertical component.
            launchLead=impulseDuration=launchRise=riseSpan=0;
            releaseRate=FlightPath.ReleaseRate;
            impulseFraction=1;
            if(!(pixelsPerUnit>0)||!(pathLength[1]>0))return;
            var axis=LeadAxis(branchScale);
            double dx=(arrival.X-departure.X)/axis.X;
            if(footTurn>=0){
                // Ease out any lean already in progress over at least one
                // stance width, or the remaining trip if that is shorter.
                double run=Math.Max(2*FlightPath.FootOffset,ImpulseScale*Math.Abs(carriedLead));
                impulseFraction=Math.Abs(dx)>run?run/Math.Abs(dx):1;
                return;
            }
            // Resolve the first segment in the same projection as the
            // collision forecast. The segment may already bend over a solid.
            double dy=(arrival.Y-departure.Y)*Knot(1)-pathRise[1];
            // A steep clearance arc used to deliver its entire initial
            // path speed as an upward kick. Apply FlightPace's grade cost
            // to the push only. The remaining distance is gained in flight.
            // Timed bends already include this cost, but still have a slope.
            if(turnTime==null){
                double grade=ClearanceGrade(arrival);
                releaseRate/=Math.Sqrt(1+2*grade*grade);
            }
            double tangent=dx*Knot(1)/clock[1];
            double velocity=tangent*clock[PathSegments]*releaseRate/(FlightPath.Contact-FlightPath.Push);
            double down=dy/clock[1]*clock[PathSegments]*releaseRate/(FlightPath.Contact-FlightPath.Push);
            double rise=(axis.Y*velocity-down)/heightScale;
            if(SensoryTrace.Finite(rise)&&Math.Abs(rise)>1e-8){
                // Bound travel to one digit radius even on a steep climb.
                riseSpan=Math.Min(FlightPath.ReleaseEnd-FlightPath.Push,ImpulseScale*FootPose.DigitRadius/Math.Abs(rise));
                launchRise=rise*riseSpan/ImpulseScale;
            }
            if(!SensoryTrace.Finite(velocity)||Math.Abs(velocity)<1e-8)return;
            // Limit the extension of a planted leg. On short flights also
            // bound the share of the route already covered by the torso.
            double limit=Math.Min(.8*FlightPath.FootOffset,.05*Math.Abs(dx));
            impulseDuration=Math.Min(FlightPath.Push,ImpulseScale*limit/Math.Abs(velocity));
            launchLead=velocity*impulseDuration/ImpulseScale;
            // Use the fraction of travel that has the same initial
            // slope as the time-based impulse on the planted side.
            impulseFraction=ImpulseScale*launchLead/dx;
        }
        double BodyLead(double leg,double u){
            return ImpulseLead(leg,u)+FlightBalance(leg);
        }
        double ImpulseLead(double leg,double u){
            // A replan inherits the current pose. Let motion along the
            // new path absorb it, even if the feet are still planted.
            if(footTurn>=0)return carriedLead*(1-AviaryGeometry.Smooth(0,impulseFraction,u));
            if(launchLead==0)return 0;
            // Before release only the trunk moves. Afterwards the feet
            // catch up by distance so a slow climb cannot pull it back.
            double q=leg<FlightPath.Push?(FlightPath.Push-leg)/impulseDuration:u/impulseFraction;
            return launchLead*ImpulseWeight(q);
        }
        internal double BodyLead(double leg){
            return Travelling?BodyLead(leg,AirProgress(leg)):0;
        }
        static double Ramp(double u,double gap,Overflight cross,double climbPower,double lastEdge=0,double share=1){
            double plain=Math.Min(1,u/gap);
            if(cross.Bend<=0||gap>=.20)return plain;
            double extent=Math.Min(gap+cross.Bend,gap*cross.MaxStretch);
            // Only the last edge faces the grip. An earlier ramp still has
            // to clear the next crossing at the original height allowance.
            if(lastEdge>0&&cross.ApproachSpan>extent){
                double limit=cross.Last<lastEdge?Math.Min(cross.ApproachSpan,gap*cross.MaxStretch):cross.ApproachSpan;
                extent=share==1?limit:AviaryGeometry.Mix(extent,limit,share);
            }
            double t=Life.Unit(u/extent);
            double rounded=climbPower>0?1-Math.Pow(1-t,climbPower):Math.Pow(t,RampPower);
            return AviaryGeometry.Mix(plain,rounded,(1-AviaryGeometry.Smooth(.10,.20,gap))*Math.Min(1,cross.Bend/gap));
        }
        static double ClearanceBlend(Overflight cross,double u,double lastEdge=0,double share=1){
            return Math.Sin(.5*Math.PI*Math.Min(Ramp(u,cross.First,cross,cross.ClimbPower),
                Ramp(1-u,1-cross.Last,cross,0,lastEdge,share)));
        }
        double ClearanceHeight(double u,double lastEdge=0,double share=1){
            double height=0;
            foreach(var cross in crossings)height=Math.Max(height,ClearanceBlend(cross,u,lastEdge,share)*cross.Height);
            return height;
        }
        double Loft(double u){
            // AirProgress inverts distance along straight segments. Use the same
            // segments for altitude, too. Reapplying the fractional-power ramp
            // here gives an unbounded vertical speed next to either grip.
            double rise=crossings.Count==0?0:SamplePath(pathRise,u);
            foreach(var lift in crossingLift)rise+=lift.Height*lift.Weight(u);
            return rise;
        }
        Point OnPath(Point arrival,double u){
            var p=departure+(arrival-departure)*u;p.Y-=Loft(u);
            return gripClock.Lateral?p+gripClock.Offset(u,TimeAtDistance(u)):p;
        }
        double AirProgress(double progress){
            double push=Math.Max(PushOff,routeStart);
            double time=Life.Unit((progress-push)/Math.Max(.0001,FlightPath.Contact-push));
            var clock=TravelClock;
            int last=clock.Length-1;
            if(time==0||time==1||clock[last]<.01)return time;
            if(gripClock.Projected)return gripClock.Progress(time);
            double distance=clock[last]*DistanceAtTime(time);
            int i=Array.BinarySearch(clock,distance);
            if(i>=0)return Knot(i);
            i=~i;
            double fraction=(distance-clock[i-1])/(clock[i]-clock[i-1]);
            if(turnTime!=null)fraction=FlightPace.Within(fraction,i,pathLength,turnTime,turnRates,false);
            return AviaryGeometry.Mix(Knot(i-1),Knot(i),fraction);
        }
        Vector ResidentShift(Bird bird,double x){
            var shift=restOffset;
            if(gripShift!=0&&rail!=null&&rail.Length>=2){
                double weight=1-AviaryGeometry.Smooth(0,1,LegProgress(bird));
                shift+=GripOffset(rail,x+shift.X,weight);
            }
            return shift;
        }
        IEnumerable<Rect> WingObstacles(){
            foreach(var solid in Solids())yield return solid;
            if(!Travelling&&!Abroad&&localFixtures!=null)
                foreach(var fixture in localFixtures)if(!fixture.IsEmpty)yield return fixture;
        }
        internal void FeelWings(Bird bird,double spread,int free,double projectedLead=0,double pitch=double.NaN,
            double yaw=double.NaN){
            double now=bird.ObservationTime;
            if(bird.Action!=Act.Ucuyor||bird.Paused||Blocked||lastPartsAt!=now||spread<.90||free==0){
                wingTrace.Interrupt(now,bird.Action!=Act.Ucuyor);return;
            }
            // Both the bearing threshold and the wing reach refer to the
            // standing body in the projection which produced these parts.
            double height=foldedInBranchUnits.Height*layoutScale;
            if(!(layoutScale>=1&&height>=1)||!SensoryTrace.Finite(height)){wingTrace.Interrupt(now);return;}
            var facing=BodyProjection.FacingLeft(parts,.125*height);
            if(!facing.HasValue){wingTrace.Interrupt(now);return;}
            double leg=LegProgress(bird);
            // Use the lean of this rendered pose, not a later route estimate.
            var axis=homeFeet+projectedLead*LeadAxis(layoutScale);
            var motor=bird.Mind.Travel.Motor;
            wingTrace.Observe(motor.Wings,parts,axis,height,facing.Value,
                bird.ObservationTime,StrokeTurns(bird,leg),free,bird.Traits.LearningRate,pitch,yaw,
                motor.Reach.Ahead,motor.Reach.Behind);
        }
        readonly double[] wristRoom={1,1};
        readonly Vector[] landingSweep=new Vector[32];
        // Reuse a single stroke of the trunk path for every solid. The
        // final swept collision check still uses the rendered wing panels.
        int LandingSweep(Bird bird,Point arrival,double progress){
            if(!Travelling||progress<=.50||progress>=FlightPath.Contact)return 0;
            double end=LandingStrokeEnd(bird,progress);
            double u=AirProgress(progress);
            var origin=OnPath(arrival,u)+ForecastOffset(progress,u);
            for(int i=1;i<=landingSweep.Length;i++){
                double phase=progress+(end-progress)*i/landingSweep.Length;
                double v=AirProgress(phase);
                landingSweep[i-1]=OnPath(arrival,v)+ForecastOffset(phase,v)-origin;
            }
            return landingSweep.Length;
        }
        internal double WingExtension(int side){return wristRoom[side];}
        internal double WingOpening(Bird bird,double progress,double bodyLift,out double overhead,double pitch=double.NaN,
            double yaw=double.NaN){
            overhead=1;wristRoom[0]=wristRoom[1]=1;
            double scale=branchScale;
            if(!(scale>=1)||!SensoryTrace.Finite(scale)||!Travelling&&Abroad)return 1;
            var core=FoldedAtScale(Travelling?foldedAtFeet:residentFolded,Travelling?launchScale:residentScale);
            bool? facing=foldedInBranchUnits.IsEmpty?(Travelling?BodyProjection.FacingLeft(launchParts):residentLeft):foldedFacingLeft;
            if(core.IsEmpty||core.Height<=0)return 1;
            reach=bird.Mind.Travel.Motor.Reach;
            var from=Travelling?departure:HomeAnchor(bird.Station);
            var arrival=HomeAnchor(bird.Target)+(Travelling?to:new Vector());
            if(!Travelling&&rail!=null&&rail.Length>=2){
                if(bird.Mind.Travel.RestGrip.HasValue)from=RailPoint(bird.Mind.Travel.RestGrip.Value);
                if(bird.Mind.Travel.GoalGrip.HasValue)arrival=RailPoint(bird.Mind.Travel.GoalGrip.Value);
            }
            Point feet;
            if(Travelling){
                double u=AirProgress(progress);
                feet=OnPath(arrival,u)+ContactOffset(bird,progress);
                feet+=BodyLead(progress,u)*LeadAxis(branchScale);
            }
            else{
                feet=from+(arrival-from)*bird.Mind.Travel.Motor.Path(bird).Travel(progress);
                if(rail!=null&&rail.Length>=2)feet=OnRail(rail,feet.X);
                feet+=ResidentShift(bird,feet.X);
            }
            double unit=pixelsPerUnit;
            feet.Y-=bodyLift*heightScale;
            // Turning away from the launch pose swaps the head and tail margins.
            // Blend the folded reference as the torso aligns with the flight.
            bool left=arrival.X<from.X;
            bool turning=(facing??left)!=left;
            double aligned=AviaryGeometry.Smooth(.10,.35,progress);
            if(turning)core.X=AviaryGeometry.Mix(core.Left,-core.Right,aligned);
            var full=Envelope(core,left,1,core.Height);
            // A replacement leg restarts its clock, but retains the body's
            // current landing posture and the ongoing stroke.
            var wings=bird.Mind.Travel.Motor.Wings;
            var prior=full;
            double turns=StrokeTurns(bird,progress),settling=FlightPath.WingSettling(PoseProgress(progress));
            full=wings.Envelope(core,prior,left,turns,settling,pitch,yaw);
            // The stroke narrows into the supported pose after toe contact.
            // Let the same settling curve retire the allowance continuously.
            double reserve=0;
            if(Travelling&&progress>.50&&settling<1&&Peer!=null)
                reserve=wings.StrokeReserve(core,prior,left,settling,pitch,yaw,full)*
                    Math.Min(1,Math.Abs(arrival.X-from.X)/core.Height);
            if(turning&&aligned<1){
                // Broadside during a turn, either wrist can sweep the full semispan.
                var measured=full;
                if(wings.Turn!=null)full=wings.Envelope(core,prior,left,turns,settling,pitch);
                double span=FeatherWing.SpanMax*unit;
                double margin=Math.Max(0,span-Math.Min(-full.Left,full.Right))*(1-aligned);
                full.Inflate(margin,0);
                if(wings.Turn!=null)full.Union(measured);
            }
            core.Offset((Vector)feet);full.Offset((Vector)feet);
            int samples=-1;
            double anticipation=AviaryGeometry.Smooth(.50,.64,progress);
            // A flank beside the starting grip restricts the near wrist
            // while the far shoulder can still raise a wing. Transfer the
            // reference between grips only when both weights vanish.
            double departureWeight=Travelling&&FreshLaunch&&ArticulatedLaunch&&unit>0?
                1-AviaryGeometry.Smooth(.22,.50,progress):0;
            double opening=1;
            foreach(var solid in WingObstacles()){
                double verticalGap=Math.Max(solid.Top-core.Bottom,core.Top-solid.Bottom);
                // The hand can sweep below the centre of mass during the
                // downstroke. Start retracting before the trunk reaches it.
                double level=1-AviaryGeometry.Smooth(.12*core.Height,.54*core.Height,verticalGap);
                // A lateral obstruction narrows one wrist first. A surface
                // spanning the grip still constrains both shoulders. Blend
                // between the two as the trunk turns into the landing.
                bool measuredFlank=Travelling&&Peer!=null&&Peer.IsBodyPart(solid);
                double side=measuredFlank?
                    anticipation*AviaryGeometry.Smooth(.10*core.Height,.30*core.Height,
                        Math.Max(arrival.X-solid.Right,solid.Left-arrival.X)):0;
                // Require a tall surface beside the supported trunk and
                // within wing reach. A rim below the bird, a roof or a
                // surface spanning the grip still limits both shoulders.
                if(measuredFlank&&departureWeight>0){
                    double edgeGap=Math.Max(from.X-solid.Right,solid.Left-from.X);
                    double wall=AviaryGeometry.Smooth(.12*core.Height,.50*core.Height,from.Y-solid.Top)*
                        AviaryGeometry.Smooth(0,.25*core.Height,solid.Bottom-from.Y+core.Height);
                    double span=FeatherWing.SpanMax*unit;
                    double nearGrip=1-AviaryGeometry.Smooth(span,span*1.5,edgeGap);
                    side=wall*nearGrip*departureWeight*AviaryGeometry.Smooth(.25*core.Height,.50*core.Height,edgeGap);
                }
                // Measure gaps from the folded silhouette. Reserve learned
                // reach only on the approaching side, beyond the final grip.
                double rightSpan=full.Right-core.Right,leftSpan=core.Left-full.Left;
                if(left&&solid.Right<arrival.X&&solid.Right<core.Left)leftSpan+=side*reserve;
                if(!left&&solid.Left>arrival.X&&solid.Left>core.Right)rightSpan+=side*reserve;
                rightSpan=Math.Max(1,rightSpan);leftSpan=Math.Max(1,leftSpan);
                double gapRight=(solid.Left-core.Right-5)/rightSpan;
                double gapLeft=(core.Left-solid.Right-5)/leftSpan;
                double gapNow=Math.Max(gapLeft,gapRight);
                double allowed=Life.Unit(gapNow);
                level*=1-.38*side;
                opening=Math.Min(opening,1-level*(1-allowed));
                // The upstroke can clear a corner on either axis. Keep the
                // part above the shoulder in view when the lower edge crosses
                // the crown, then fade as the whole surface moves below it.
                double band=.35*core.Height,below=solid.Top-core.Top;
                double upper=1-AviaryGeometry.Smooth(0,band,below);
                double vertical=Life.Unit((core.Top-solid.Bottom-2)/(FeatherWing.SpanMax*unit));
                double clear=Math.Max(allowed,vertical);
                double present=upper*(1-clear),narrow=present;
                // The wrist can close on a flank during level flight too.
                // Only anticipate a surface on the same side of the current
                // silhouette and the final grip. Limit the rounding interval
                // to the lateral travel in the first quarter of this sweep.
                int wing=solid.Right<(departureWeight>0?from.X:arrival.X)?0:1;
                bool flank=side>0&&(wing==0?gapLeft:gapRight)>0&&gapNow<2;
                if(samples<0&&(narrow<1-clear||flank))samples=LandingSweep(bird,arrival,progress);
                double ramp=0,wrist=0,edge=Math.Abs(gapNow-1);
                if(flank&&samples>0){
                    double x=landingSweep[samples/4-1].X;
                    ramp=Math.Min(1,gapNow-Math.Max(gapLeft+x/leftSpan,gapRight-x/rightSpan));
                }
                // Both the downward and lateral limits use height
                // and horizontal separation from the same future pose.
                for(int i=0;i<samples&&(narrow<1-clear||ramp>edge);i++){
                    var shift=landingSweep[i];
                    if(shift.Y<=0&&ramp<=edge)continue;
                    double gap=Math.Max(gapLeft+shift.X/leftSpan,gapRight-shift.X/rightSpan);
                    if(gap>=1)continue;
                    double near=1-AviaryGeometry.Smooth(0,band+Math.Max(0,shift.Y),below-shift.Y);
                    if(shift.Y>0)narrow=Math.Max(narrow,near*(1-Math.Max(clear,gap)));
                    if(ramp<=edge||gap>=gapNow)continue;
                    double under=Life.Unit((core.Top+shift.Y-solid.Bottom-2)/(FeatherWing.SpanMax*unit));
                    double width=Math.Min(ramp,gapNow-Math.Max(gap,under));
                    if(width<=edge)continue;
                    // Round max(0,1-gapNow) with a quadratic tangent at
                    // both ends. Only a simultaneous loss of clearance
                    // can tighten the wrist. The shoulder stays independent.
                    double extra=width-edge;
                    double levelAt=near>upper?upper+anticipation*(near-upper):near;
                    wrist=Math.Max(wrist,levelAt*(1-Math.Max(clear,under)+extra*extra/(4*width)));
                }
                // Fade in the extra constraint as the torso aligns.
                // Compressing the path instead delays and steepens wrist flexion.
                narrow=present+anticipation*(narrow-present);
                overhead=Math.Min(overhead,1-narrow*(1-side));
                wristRoom[wing]=Math.Min(wristRoom[wing],1-Math.Max(narrow,wrist)*side);
            }
            if(Math.Min(opening,overhead)<.98)WingLimited(progress);
            return opening;
        }
        internal void WingLimited(double progress){
            if(reachTrace!=null)reachTrace.WingLimited(progress);
        }
        internal double AdditionalHeight(double progress){
            if(!Travelling||branchScale<1)return 0;
            double units=worldHeightPerPixel??(1/pixelsPerUnit);
            return units*Loft(AirProgress(progress));
        }
        internal static bool WingBlocked(Rect start,Rect end,Rect drawn,Rect solid,Vector priorRounding=default(Vector)){
            // A newly visible band has no sweep, but still occupies space.
            if(start.IsEmpty)return NeighbourHabitat.Penetrates(end,solid)||NeighbourHabitat.Penetrates(drawn,solid);
            if(!NeighbourHabitat.Penetrates(start,solid)){
                if(NeighbourHabitat.Blocks(start,end,solid))return true;
                if(priorRounding.LengthSquared==0)return drawn!=end&&NeighbourHabitat.Blocks(start,drawn,solid);
                start.Offset(priorRounding);
                return WingBlocked(start,drawn,drawn,solid);
            }
            // A fresh outline can cover the previous tip. A sweep starting
            // inside always reports contact, even when the new stroke pulls
            // clear. Accept only a retreat through the same exposed face for
            // both projections. Never let a band exit through the far side.
            bool left=start.Left<solid.Left&&start.Right<solid.Right;
            bool right=start.Right>solid.Right&&start.Left>solid.Left;
            bool above=start.Top<solid.Top&&start.Bottom<solid.Bottom;
            bool below=start.Bottom>solid.Bottom&&start.Top>solid.Top;
            if(left&&Math.Max(end.Left,drawn.Left)>=solid.Right||right&&Math.Min(end.Right,drawn.Right)<=solid.Left||
                above&&Math.Max(end.Top,drawn.Top)>=solid.Bottom||below&&Math.Min(end.Bottom,drawn.Bottom)<=solid.Top)return true;
            return !(left&&Math.Max(end.Right,drawn.Right)<=solid.Left||right&&Math.Min(end.Left,drawn.Left)>=solid.Right||
                above&&Math.Max(end.Bottom,drawn.Bottom)<=solid.Top||below&&Math.Min(end.Top,drawn.Top)>=solid.Bottom);
        }
        // A leg can yield between supports. Preserve toe-off and restore
        // the full reach before the final descent toward the next grip.
        internal double FreeLegRange(Bird bird){
            double leg=LegProgress(bird);
            if(!Travelling||leg<PushOff)return 0;
            return 1-FlightPath.SupportBlend(FlightPath.Unfold,FlightPath.FootDescent,leg);
        }
        // A band can pass above a crown yet have no clear return as
        // the wing lowers. Allow as much lateral overhang as there is
        // vertical room below the folded band (diagonal clearance).
        // This is a fit preference, never extra contact area.
        internal static bool Overhang(Rect raised,Rect folded,Rect solid){
            if(folded.IsEmpty||raised.IsEmpty||solid.IsEmpty||raised.Bottom>=folded.Bottom||
                raised.Bottom>solid.Top||folded.Top>=solid.Bottom)return false;
            double gap=Math.Max(0,solid.Top-folded.Bottom);
            if(folded.Left>=solid.Right)return raised.Left+gap<solid.Right&&raised.Right>solid.Left;
            if(folded.Right<=solid.Left)return raised.Right-gap>solid.Left&&raised.Left<solid.Right;
            return false;
        }
        // Use the same physical pixels and translated window origin for
        // the free head, wings, toes and tail. The overlay rounds only
        // its displacement, not the absolute position of a body part.
        Point ProjectFeet(Bird bird,Point localFeet,Point? localGrip,double scale,out Vector rounding){
            var home=localGrip.HasValue?HomeAnchor(Place.Tunek)+(localFeet-localGrip.Value)*scale:default(Point);
            Point feet;
            if(Travelling){
                double leg=LegProgress(bird);
                feet=OnPath(HomeAnchor(bird.Target)+to,AirProgress(leg))+ContactOffset(bird,leg);
            }
            else feet=home+ResidentShift(bird,home.X);
            rounding=new Vector();
            if(localGrip.HasValue){
                var translation=feet-home;
                rounding=new Vector(Math.Round(translation.X)-translation.X,Math.Round(translation.Y)-translation.Y);
            }
            return feet;
        }
        // The same attached shafts can yield while the toes are loaded.
        // This only fits the mesh. Position still tests the resulting pose
        // against the current scene and resolves any pressure left over.
        internal Func<Rect[],int,bool> PlantedTail(Bird b,Point localFeet,Point localGrip,double reference){
            if(b.Moving||b.Paused||!b.Vitals.Alive||Travelling||Peer==null||!Peer.Measured||
                !(branchScale>=1&&reference>=1&&SensoryTrace.Finite(branchScale+reference))||
                previousParts==null||previousParts.Length!=BodyProjection.PartCount||
                previousParts[BodyProjection.Tail].IsEmpty||previousParts[BodyProjection.Feet].IsEmpty||
                !(b.ObservationTime>=lastPartsAt&&b.ObservationTime-lastPartsAt<=PoseContinuity))return null;
            double scale=branchScale/reference;
            var home=HomeAnchor(Place.Tunek)+(localFeet-localGrip)*scale;
            Vector shift,pixel;
            if(!GripProjection(home,out shift,out pixel))return null;
            var start=previousParts[BodyProjection.Tail];
            var skin=Abroad?Peer.OccupiedBody:Peer.RailBody;
            Rect[] barriers=null;
            return (bands,index)=>{
                var band=bands[index];
                if(band.IsEmpty)return false;
                var end=MapPanel(band,localFeet,home+shift,scale);
                var drawn=MapPanel(band,localFeet,home+pixel,scale);
                if(barriers==null){
                    // Only an actual overlap with a measured body can load
                    // the relaxed projection. A wing envelope is uncertain.
                    bool loaded=false;
                    foreach(var part in skin){
                        if((NeighbourHabitat.Penetrates(end,part)||NeighbourHabitat.Penetrates(drawn,part))&&
                           !Peer.WingEnvelope(part)&&NotFixture(part)){loaded=true;break;}
                    }
                    if(!loaded)return true;
                    barriers=(Abroad?Solids():PressureSurfaces()).ToArray();
                }
                foreach(var solid in barriers)
                    if(WingBlocked(start,end,drawn,solid,previousRounding))return false;
                return true;
            };
        }
        readonly FlightNeck flightNeck=new FlightNeck();
        internal double HeadCompression(Bird bird,Rect head,Point localFeet,Point localGrip,double reference){
            double leg=LegProgress(bird);
            if(!Travelling||bird.Paused||leg<=PushOff||leg>=FlightPath.Contact||
               !(reference>=1&&branchScale>=1)||!SensoryTrace.Finite(reference+branchScale)||head.IsEmpty||
               previousParts==null||previousParts.Length!=BodyProjection.PartCount){
                flightNeck.Clear();return 0;
            }
            double scale=branchScale/reference;
            Vector rounding;
            var feet=ProjectFeet(bird,localFeet,localGrip,scale,out rounding);
            var free=MapPanel(head,localFeet,feet,scale);
            double unloaded=1-FlightPath.SupportBlend(FlightPath.FootDescent,FlightPath.Contact,leg);
            // A lateral discrepancy belongs to the neck only if the
            // folded body clears this surface for the duration of a
            // relaxation time. A direct body impact still loads the trunk.
            var goal=HomeAnchor(bird.Target)+to;
            double later=Math.Min(FlightPath.Contact,leg+NeckContact.ReleaseTime/LegSeconds(bird));
            var core=ForecastBody(goal,leg);var next=ForecastBody(goal,later);
            var deflection=ContactOffset(bird,leg);
            core.Offset(deflection);next.Offset(deflection);
            return flightNeck.Fit(previousParts[BodyProjection.Head],free,rounding,feet.X,core,next,
                Solids(),bird.ObservationTime,pixelsPerUnit,unloaded,previousRounding)/scale;
        }
        // Map the three wing bands or one tail or leg band to the same
        // physical-pixel frame as the swept body solver.
        internal Func<Rect[],int,bool> WingTest(Bird bird,Point localFeet,double reference,Point? localGrip=null,
                                                TailFeathers.Trial trialTail=null,Rect[] withdrawn=null){
            if(reference<1||branchScale<1||!Travelling&&(Abroad||!localGrip.HasValue))return null;
            var solids=WingObstacles().ToArray();if(solids.Length==0)return null;
            double scale=branchScale/reference;
            Vector rounding;
            var feet=ProjectFeet(bird,localFeet,localGrip,scale,out rounding);
            return (bands,first)=>{
                bool single=first==BodyProjection.Tail||first==BodyProjection.Feet;
                int count=single?1:3;
                for(int j=first;j<first+count;j++){
                    var band=bands[j];if(band.IsEmpty)continue;
                    var end=MapPanel(band,localFeet,feet,scale);
                    var start=previousParts!=null&&previousParts.Length==BodyProjection.PartCount?previousParts[j]:Rect.Empty;
                    var padded=end;padded.Inflate(1,1);
                    var drawn=end;drawn.Offset(rounding);
                    var fold=!single&&withdrawn!=null&&!withdrawn[j].IsEmpty?
                        MapPanel(withdrawn[j],localFeet,feet,scale):Rect.Empty;
                    var pixelFold=fold;if(!fold.IsEmpty)pixelFold.Offset(rounding);
                    bool fan=j==BodyProjection.Tail&&Travelling&&hadTail&&trialTail!=null&&
                        MapTail(trialTail.Panels,localFeet,feet,scale,end,proposedTail);
                    double overlap=0;bool blocked=false;
                    bool? mapped=null;
                    var sweep=Rect.Union(start,end);sweep.Union(drawn);
                    if(fan&&!start.IsEmpty)sweep.Union(Rect.Offset(start,previousRounding));
                    foreach(var solid in solids){
                        if(fan&&Peer!=null&&Peer.IsBodyPart(solid)){
                            if(!sweep.IntersectsWith(solid))continue;
                            for(int i=0;i<proposedTail.Length;i++){
                                var strip=proposedTail[i];
                                var pixel=strip;pixel.Offset(rounding);
                                if(!WingBlocked(lastTail[i],strip,pixel,solid,previousRounding))continue;
                                if(hadMesh&&!NeighbourHabitat.Penetrates(strip,solid)&&!NeighbourHabitat.Penetrates(pixel,solid)){
                                    if(!mapped.HasValue)mapped=MapTailMesh(trialTail.Vertices,trialTail.Panels,
                                        localFeet,feet,scale,proposedMesh);
                                    if(mapped.Value&&TailSweepClear(i,proposedMesh,new Vector(),rounding,solid))continue;
                                }
                                // Keep the sweep blocked even if the strip has already
                                // left the obstacle. Only endpoint contact loads the fan.
                                var a=Rect.Intersect(strip,solid);var b=Rect.Intersect(pixel,solid);
                                double area=Math.Max(a.IsEmpty?0:a.Width*a.Height,b.IsEmpty?0:b.Width*b.Height);
                                blocked=true;
                                overlap+=area;
                            }
                            continue;
                        }
                        // The wrist's extra pixel of clearance at a fixture
                        // cannot supply pressure to the feet or tail.
                        if(single||Peer!=null&&Peer.IsBodyPart(solid)){
                            if(WingBlocked(start,end,drawn,solid,previousRounding))return false;
                            if(!fold.IsEmpty&&(Overhang(end,fold,solid)||Overhang(drawn,pixelFold,solid)))return false;
                        }else if(WingBlocked(start,padded,padded,solid))return false;
                    }
                    if(blocked){
                        if(overlap>0)trialTail.Overlap=overlap;
                        return false;
                    }
                }
                return true;
            };
        }
        // Check the whole adjustment in both coordinate systems. A clear
        // rounded endpoint alone does not exclude crossing a thin corner.
        bool ClearGripSweep(Rect[] regions,Rect[] solids,Vector shift,bool flightHead){
            var drawn=new Vector(Math.Round(shift.X),Math.Round(shift.Y));
            bool pixels=shift!=drawn||previousRounding.LengthSquared!=0;
            foreach(var obstacle in solids){
                Rect[] prior;var shape=SweepShape(regions,obstacle,out prior,flightHead);
                for(int i=0;i<shape.Length;i++){
                    if(shape[i].IsEmpty)continue;
                    var start=prior[i];
                    int patch=FlightHeadPatch(shape,i);
                    for(int pass=0;pass<(pixels?2:1);pass++){
                        var offset=pass==0?shift:drawn;
                        var end=shape[i];end.Offset(offset);
                        if(start.IsEmpty){
                            if(NeighbourHabitat.Penetrates(end,obstacle))return false;
                            continue;
                        }
                        if(pass!=0)start.Offset(previousRounding);
                        double entry;
                        if(NeighbourHabitat.ContactTime(start,end,obstacle,out entry)&&
                            (patch<0||HeadCrossing(patch,start,end,obstacle,offset,pass!=0,ref entry)))return false;
                    }
                }
            }
            return true;
        }
        // A small tangential correction while loading a foot is still a
        // landing. Only accept a support point reachable by both feet without
        // crossing any solid, including after the window rounds to pixels.
        bool SettleGrip(Bird bird,Rect[] regions,Rect[] solids,Vector requested,bool flightHead){
            if(!Travelling||!outbound||LegProgress(bird)<FlightPath.Contact||previousParts==null||
                previousParts.Length!=regions.Length)return false;
            var surface=Surface(supportSession);
            if(surface==null)return false;
            var line=surface.Right-surface.Left;double length=line.Length;
            double margin=pixelsPerUnit*FlightPath.FootOffset;
            if(length<=2*margin||margin<=0)return false;
            double distance=Vector.Multiply(displayed-requested,line)/length;
            if(Math.Abs(distance)>margin||Math.Abs(displayed.Y-requested.Y)>margin)return false;
            int sign=distance>=0?1:-1;
            for(int step=1;step<=Math.Ceiling(margin);step++)for(int side=1;side>=-1;side-=2){
                double fraction=gripFraction+sign*side*step/length;
                if(fraction*length<margin||(1-fraction)*length<margin)continue;
                var grip=surface.Left+line*fraction;
                var shift=grip-homeFeet;
                if(!ClearGripSweep(regions,solids,shift,flightHead))continue;
                supportSpring=default(SupportSpring);
                gripFraction=fraction;lastSupport=grip;to=grip-HomeAnchor(perchStation);
                displayed=shift;timing=null;movingSupport=null;reachTrace=null;
                return true;
            }
            return false;
        }
        // A body moving along the branch can meet a corner with its head
        // just above the top face and its breast already against the side.
        // Preserve the side constraint if a complete swept pose fits. A
        // vertical push in that case would lift the feet off the support.
        bool AlongRail(Rect[] regions,Vector desired,Rect[] solids,double? loadedX,out Vector resolved,bool stride){
            resolved=desired;
            if(rail==null||rail.Length<2||previousParts==null||previousParts.Length!=regions.Length||
                regions.Length!=BodyProjection.PartCount||regions[BodyProjection.Feet].IsEmpty)return false;
            double low=rail[0].X+pixelsPerUnit*FlightPath.FootOffset-homeFeet.X;
            double high=rail[rail.Length-1].X-pixelsPerUnit*FlightPath.FootOffset-homeFeet.X;
            if(low>high)return false;
            // Tightening one side can expose a second contact. Recheck all
            // segments, including the final rounded overlay, before accepting.
            for(int pass=0;pass<4;pass++){
                bool clear=true;
                var rounded=new Vector(Math.Round(resolved.X),Math.Round(resolved.Y));
                foreach(var obstacle in solids){
                    Rect[] prior;var shape=SweepShape(regions,obstacle,out prior,stride);
                    for(int i=0;i<shape.Length;i++){
                        var part=shape[i];if(part.IsEmpty)continue;
                        var start=prior[i];
                        var end=part;end.Offset(resolved);
                        var drawn=part;drawn.Offset(rounded);
                        if(!NeighbourHabitat.Blocks(start,end,obstacle)&&!NeighbourHabitat.Blocks(start,drawn,obstacle))continue;
                        double pad=Peer!=null&&Peer.IsBodyPart(obstacle)?0:1;
                        // While a real contact is still carrying the load, a
                        // change of the touching part must not release all lost
                        // distance in one frame. A clear sweep drops this bound.
                        // A more complete outline can arrive while a foot is loaded.
                        // In that case the previous head box may already overlap.
                        // Resolve on the original side, never by lifting the rail.
                        bool inside=NeighbourHabitat.Penetrates(start,obstacle);
                        bool left=start.Right<=obstacle.Left||inside&&start.Left<obstacle.Left&&start.Right<obstacle.Right;
                        bool right=start.Left>=obstacle.Right||inside&&start.Right>obstacle.Right&&start.Left>obstacle.Left;
                        // A patch above a step has no unambiguous side. If the
                        // feet were clear to one side, let a lateral contact
                        // limit the step first. No displacement means failure.
                        // Otherwise the next pass must clear the entire sweep.
                        if(pass==0&&!left&&!right&&stride&&StrideSurface(obstacle)){
                            var foot=prior[BodyProjection.Feet];
                            if(!foot.IsEmpty&&(foot.Right<=obstacle.Left||foot.Left>=obstacle.Right)){
                                clear=false;continue;
                            }
                        }
                        if(inside&&(left&&Math.Max(end.Right,drawn.Right)<=obstacle.Left||
                            right&&Math.Min(end.Left,drawn.Left)>=obstacle.Right))continue;
                        clear=false;
                        if(left){
                            high=Math.Min(high,Math.Floor(obstacle.Left-part.Right-pad));
                            if(loadedX.HasValue)high=Math.Min(high,loadedX.Value-homeFeet.X);
                        }
                        else if(right){
                            low=Math.Max(low,Math.Ceiling(obstacle.Right-part.Left+pad));
                            if(loadedX.HasValue)low=Math.Max(low,loadedX.Value-homeFeet.X);
                        }
                        else return false;
                        if(low>high)return false;
                    }
                }
                if(clear)return pass>0&&!Overlap(regions,resolved,solids,null,stride)&&!Overlap(regions,rounded,solids,null,stride)&&
                    !HitsFixture(regions,resolved)&&!HitsFixture(regions,rounded);
                double x=Math.Max(low,Math.Min(high,desired.X));
                if(x==resolved.X)return false;
                double height=OnRail(rail,homeFeet.X+x).Y-OnRail(rail,homeFeet.X).Y;
                resolved=new Vector(x,height);
            }
            return false;
        }
        // Only the loaded axis loses forward travel. Contact with a
        // horizontal edge must not restart release at a vertical edge.
        const double ReleaseInterval=.065;
        struct FlightLoad {
            double at,phase,origin,offset;
            internal void Measure(double now,double leg,double free,double shifted,double correction){
                if(correction==0){
                    if(shifted==0&&now>at)offset=0;
                    return;
                }
                at=now;phase=leg;origin=free;offset=shifted+correction;
            }
            internal double Release(double now,double leg,double free,double speed){
                double elapsed=now-at;
                if(offset==0||!(elapsed>=0))return 0;
                if(elapsed==0)return offset;
                double sign=Math.Sign(offset);
                double damped=0;
                if(elapsed<1&&leg<FlightPath.FootDescent){
                    double t=elapsed/ReleaseInterval;
                    damped=(1+t)*Math.Exp(-t)*
                        (1-FlightPath.SupportBlend(Math.Max(FlightPath.Unfold,phase),FlightPath.FootDescent,leg));
                }
                return sign*HeldDistance(Math.Abs(offset),(origin-free)*sign,elapsed,speed,damped);
            }
        }
        FlightLoad horizontalLoad,verticalLoad;
        double contactAt=double.NegativeInfinity;
        Rect contactEdge=Rect.Empty;
        // A second render at this instant must not treat a partially
        // separated body as the starting measurement for another impulse.
        // Compare both the actual surfaces and the parts used by the sweep.
        Rect[] impactSolids;
        PeerSilhouette impactOutline;
        bool SameProjection(Rect[] current,Rect[] prior,bool oblique=false){
            if(prior==null||current.Length!=prior.Length)return false;
            var shift=oblique?ObliqueShift(displayed):displayed;
            for(int i=0;i<current.Length;i++){
                var part=current[i];
                if(!part.IsEmpty)part.Offset(shift);
                if(part!=prior[i])return false;
            }
            return true;
        }
        bool SameImpact(Rect[] regions,Rect[] solids,Vector desired){
            if(impactOutline==null||Peer==null||Peer.Outline!=impactOutline||
                (desired-displayed).LengthSquared>1e-14||!solids.SequenceEqual(impactSolids)||
                hadTrunk!=hasTrunk||hadTail!=hasTail||hadMesh!=hasMesh||
                hadFlightHead!=hasStride||hasStride&&!SameProjection(strideParts,lastStride)||
                hadHeadEdges!=hasHeadEdges||hasHeadEdges&&!SameProjection(headEdges,lastHeadEdges,true)||
                !SameProjection(regions,previousParts)||hasTrunk&&!SameProjection(contactParts,lastContactParts)||
                hasTail&&!SameProjection(tailPanels,lastTail))return false;
            if(hasMesh)for(int i=0;i<lastMesh.Length;i++)
                if(lastMesh[i]!=tailMesh[i]+displayed)return false;
            return true;
        }
        void ClearLoad(){
            impactSolids=null;impactOutline=null;
            horizontalLoad=verticalLoad=default(FlightLoad);
            contactAt=double.NegativeInfinity;contactEdge=Rect.Empty;
        }
        // Limit the normal distance since the last loaded pose. While
        // contact holds, the flight clock continues underneath the body.
        // Simply easing the old displacement adds the entire free velocity
        // in the first clear frame. Keep the tangential component free.
        internal static double HeldDistance(double distance,double advance,double elapsed,double speed,double damped){
            const double ramp=ReleaseInterval;
            double t=elapsed/ramp;
            // Integral of smoothstep during the initial acceleration.
            double available=speed*(elapsed<ramp?elapsed*t*t*(1-.5*t):elapsed-.5*ramp);
            // The speed bound and the relaxing load have different
            // velocities. Round their join relative to the moving load,
            // using only the fraction of travel already released.
            double residual=distance*damped;
            double lower=distance+advance-available;
            double gap=lower-residual;
            // Include the free path that ran ahead of the held pose.
            // Smoothing only over the first indentation makes a light
            // brush followed by rapid descent snap back. Retreating
            // motion contributes no additional compression.
            double width=Math.Min(distance+Math.Max(0,advance),ramp*speed)*(1-damped);
            if(gap<=-width)return residual;
            if(gap>=width)return lower;
            return residual+(gap+width)*(gap+width)/(4*width);
        }
        double ReleaseSpeed {get{return 1.5*ProjectedPace;}}
        Vector ContactOffset(Bird bird,double leg){
            if(double.IsNegativeInfinity(contactAt))return new Vector();
            var free=OnPath(FlightGoal(bird),AirProgress(leg));
            // The ordinary distance curve reaches 1.5 times its mean
            // speed at mid flight. Use the same factor on the calibrated
            // pace of this projection, independent of the missed distance.
            double speed=ReleaseSpeed,now=bird.ObservationTime;
            return new Vector(horizontalLoad.Release(now,leg,free.X,speed),verticalLoad.Release(now,leg,free.Y,speed));
        }
        // Every intermediate point of a linearly swept triangle lies in
        // the convex hull of its six endpoint vertices. One separating
        // axis therefore proves clearance for the entire interval.
        struct TailFace {
            readonly Point a,b,c;
            readonly Rect Bounds;
            internal TailFace(Point a,Point b,Point c){
                this.a=a;this.b=b;this.c=c;
                var box=new Rect(a,b);box.Union(c);Bounds=box;
            }
            bool Beyond(Vector axis,Point center,double extent){
                double x=(a-center)*axis,y=(b-center)*axis,z=(c-center)*axis;
                return Math.Min(x,Math.Min(y,z))>=extent;
            }
            bool Separates(TailFace other,Rect box,Vector edge){
                var normal=new Vector(-edge.Y,edge.X);
                if(normal.LengthSquared<1e-16)return false;
                var center=new Point(box.Left+.5*box.Width,box.Top+.5*box.Height);
                double extent=.5*(Math.Abs(normal.X)*box.Width+Math.Abs(normal.Y)*box.Height);
                return Beyond(normal,center,extent)&&other.Beyond(normal,center,extent)||
                       Beyond(-normal,center,extent)&&other.Beyond(-normal,center,extent);
            }
            bool Outside(TailFace other,Rect box){
                return Separates(other,box,b-a)||Separates(other,box,c-b)||Separates(other,box,a-c);
            }
            internal bool Clears(TailFace end,Rect box){
                double entry;
                if(!NeighbourHabitat.ContactTime(Bounds,end.Bounds,box,out entry))return true;
                // Only an incoming surface may cover the original triangle.
                // A contact inside the interval cannot count as a retreat.
                if(NeighbourHabitat.Penetrates(Bounds,box)&&!Outside(this,box))
                    return !WingBlocked(Bounds,end.Bounds,end.Bounds,box);
                // Bound the work to at most 32 subintervals for a face.
                return ClearInterval(end,box,entry,5);
            }
            bool ClearInterval(TailFace end,Rect box,double entry,int splits){
                if(Outside(end,box)||end.Outside(this,box)||
                    Separates(end,box,end.a-a)||Separates(end,box,end.b-b)||Separates(end,box,end.c-c))return true;
                // At the limit check the remaining pairs of endpoint
                // vertices. Without a separating axis keep the guard.
                if(splits==0)return Separates(end,box,end.a-b)||Separates(end,box,end.a-c)||
                    Separates(end,box,end.b-a)||Separates(end,box,end.b-c)||
                    Separates(end,box,end.c-a)||Separates(end,box,end.c-b);
                // Split near possible contact. A clear midpoint proves
                // nothing by itself. Both intervals must be clear.
                double reverseEntry;
                if(!NeighbourHabitat.ContactTime(end.Bounds,Bounds,box,out reverseEntry))return false;
                double t=.5*(entry+1-reverseEntry);
                if(!(t>0&&t<1))return false;
                var mid=new TailFace(a+t*(end.a-a),b+t*(end.b-b),c+t*(end.c-c));
                if(NeighbourHabitat.Penetrates(mid.Bounds,box)&&!mid.Outside(mid,box))return false;
                double from;
                if(NeighbourHabitat.ContactTime(Bounds,mid.Bounds,box,out from)&&
                    !ClearInterval(mid,box,from,splits-1))return false;
                return !NeighbourHabitat.ContactTime(mid.Bounds,end.Bounds,box,out from)||
                    mid.ClearInterval(end,box,from,splits-1);
            }
        }
        internal static bool ClearTailPanel(int panel,Point[] old,Point[] current,Vector shift,Rect solid,
                                            Vector priorShift=default(Vector)){
            const int stride=TailFeathers.Stride;
            int first=TailFeathers.PanelStart(panel);
            for(int i=first;i<first+stride-1;i++){
                int a=i+1,c=i+stride;
                for(int face=0;face<2;face++){
                    int b=face==0?i:c+1;
                    var start=new TailFace(old[a]+priorShift,old[b]+priorShift,old[c]+priorShift);
                    var end=new TailFace(current[a]+shift,current[b]+shift,current[c]+shift);
                    if(!start.Clears(end,solid))return false;
                }
            }
            return true;
        }
        // Keep the conservative endpoint checks. Only a sweep with both
        // final projections clear can be refined, in continuous and pixel space.
        bool TailSweepClear(int panel,Point[] next,Vector shift,Vector rounded,Rect solid){
            return ClearTailPanel(panel,lastMesh,next,shift,solid)&&
                (shift==rounded&&previousRounding.LengthSquared==0||
                    ClearTailPanel(panel,lastMesh,next,rounded,solid,previousRounding));
        }
        // A trailing strip descending onto a corner can continue to
        // slide out along the top face. Preserve the normal correction.
        // Never reverse lateral motion, span the obstacle or displace
        // further than one strip width or the contact itself.
        internal static double TailSlide(Rect start,Rect end,Rect fan,Rect solid,double requested,double rise){
            if(!(rise>0&&start.Bottom<=solid.Top&&end.Bottom>solid.Top))return 0;
            double mid=solid.Left+.5*solid.Width;
            double limit=Math.Min(rise,end.Width);
            if(start.Left>mid&&start.Left<solid.Right&&end.Left>start.Left){
                double dx=Math.Ceiling(solid.Right-fan.Left)-requested;
                if(dx>0&&dx<=limit)return dx;
            }
            if(start.Right<mid&&start.Right>solid.Left&&end.Right<start.Right){
                double dx=Math.Floor(solid.Left-fan.Right)-requested;
                if(dx<0&&-dx<=limit)return dx;
            }
            return 0;
        }
        // Use the two unshifted edges. Cancelling a fractional requested
        // offset in an already shifted rectangle can put an exact contact
        // one ulp outside the pixel, introducing an extra pixel of recoil.
        // Test the rounded shift in the same order as Rect.Offset.
        internal static double StopPixel(double origin,double extent,double low,double high,double push,bool airborne){
            bool negative=push<0;
            double stop=negative?low-(origin+extent):high-origin;
            double pixel=Math.Round(stop);
            if(negative&&origin+pixel+extent>low)pixel--;
            if(!negative&&origin+pixel<high)pixel++;
            if(!airborne||(negative?origin+pixel+extent==low:origin+pixel==high))return pixel;
            // Keep the continuous pose against the surface, even where
            // the nearest admissible whole pixel leaves a small gap.
            // Stay just inside the half-pixel when exact contact would
            // round through the surface (including ties to even).
            const double tolerance=1e-7,half=.5-tolerance;
            double limit=negative?Math.Min(stop,pixel+half):Math.Max(stop,pixel-half);
            if(negative&&origin+limit+extent>low)limit-=tolerance;
            if(!negative&&origin+limit<high)limit+=tolerance;
            return limit;
        }
        // Only a currently loaded normal can carry the remaining reaction
        // from the previous pose. Sliding, release and a change of side
        // must not borrow pressure from a decaying drawing offset.
        internal static Vector ContactLoad(Vector resisted,Vector deflection){
            if(resisted.X*deflection.X<0)resisted.X-=deflection.X;
            if(resisted.Y*deflection.Y<0)resisted.Y-=deflection.Y;
            return resisted;
        }
        // Fixed furnishings already stop the continuous pose one pixel
        // short. On the next frame a small inward displacement can remain
        // entirely inside that margin. Keep the existing support plane
        // only for a body part still pressed against its original face.
        static bool PaddedPressure(Rect start,Rect end,Rect solid){
            const double tolerance=1e-7;
            if(start.IsEmpty||end.IsEmpty||solid.IsEmpty)return false;
            if(Math.Min(start.Bottom,end.Bottom)>solid.Top&&Math.Max(start.Top,end.Top)<solid.Bottom){
                if(Math.Abs(start.Right+1-solid.Left)<tolerance&&end.Right+1>solid.Left+tolerance)return true;
                if(Math.Abs(start.Left-1-solid.Right)<tolerance&&end.Left-1<solid.Right-tolerance)return true;
            }
            if(Math.Min(start.Right,end.Right)>solid.Left&&Math.Max(start.Left,end.Left)<solid.Right){
                if(Math.Abs(start.Bottom+1-solid.Top)<tolerance&&end.Bottom+1>solid.Top+tolerance)return true;
                if(Math.Abs(start.Top-1-solid.Bottom)<tolerance&&end.Top-1<solid.Bottom-tolerance)return true;
            }
            return false;
        }
        Vector Resolve(Rect[] regions,Vector desired,Rect[] solids,bool airborne,bool canSlide,out Rect pressure,bool splitHead,bool nextPose){
            bool clear;
            var result=ResolveShape(regions,desired,solids,airborne,canSlide,out pressure,splitHead,out clear,nextPose);
            if(pressure.IsEmpty)return result;
            if(airborne&&splitHead){
                // The enclosing band can hide a new crossing if its empty
                // corner was already loaded. Never treat its silence as
                // clearance. Prefer the full guard on ties, unless that
                // candidate would cross an initially clear head surface.
                Rect guard;bool guarded;
                var whole=ResolveShape(regions,desired,solids,airborne,canSlide,out guard,false,out guarded,nextPose);
                if(!guard.IsEmpty&&(!clear||!SmallerCorrection(regions,desired,whole,result)&&
                    (whole==result||!CrossesHead(whole)))){
                    // A straight wing chord can lift both sweeps over a
                    // corner. A coarse guard can also exhaust its passes
                    // while a narrower head sweep still resolves above it.
                    // Try a verified shorter exit from the selected stop.
                    bool lift=clear&&whole.Y<desired.Y&&(!guarded||whole==result&&whole.X==desired.X);
                    pressure=guard;
                    result=whole;
                    if((lift||!clear&&!guarded)&&Peer.IsBodyPart(guard)&&NotFixture(guard))
                        result=LoadedFlank(regions,desired,solids,whole,lift);
                }
            }
            Blocked=true;
            return result;
        }
        // A sudden overlap can make both sweeps oscillate between rows.
        // The last intermediate push is not a verified pose. Try preserving
        // the free height and withdrawing on the already exposed flank.
        Vector LoadedFlank(Rect[] regions,Vector desired,Rect[] solids,Vector failed,bool lift){
            var old=previousParts[0];var body=regions[0];var outline=Peer.Outline;
            if(old.IsEmpty||body.IsEmpty||!hadHeadEdges||!hasHeadEdges)return failed;
            var axis=outline.EscapeAxis(lastStride,hadTail&&hasTail?lastTail:null);
            var step=((body.TopLeft-old.TopLeft)+(body.BottomRight-old.BottomRight))*.5;
            var bounds=outline.Bounds;
            double side=Math.Sign(old.Left+old.Right-bounds.Left-bounds.Right);
            if(side==0||axis.X*side<0||Math.Abs(step.Y+desired.Y)>Math.Abs(step.Y+failed.Y))return failed;
            // With no initial penetration there is no normal to push along.
            // A folding tip can still clip a corner on the straight chord.
            // Keep the free body step only if its full sweep is verified.
            if(axis.LengthSquared==0||lift){
                if(hasMesh&&hadMesh&&SmallerCorrection(regions,desired,failed,desired)&&
                    ClearFlank(regions,desired,solids,axis,side))return desired;
                // A moving outline may already cover the previous wrist.
                // Only an exposed lateral normal can justify sliding instead
                // of the selected lift. Retain it if the sweep fails.
                if(axis.X==0)return failed;
            }
            var result=FlankStep(regions,desired,solids,failed,step,axis,side,false);
            // Keep every already verified slide. Only reconsider the last
            // unresolved push when both head sweeps failed and a measured
            // wing still intersects the silhouette on this side.
            if(result!=failed||lift||axis.X==0||!hasMesh||!hadMesh||!TrappedWing(failed))return result;
            return FlankStep(regions,desired,solids,failed,step,axis,side,true);
        }
        Vector FlankStep(Rect[] regions,Vector desired,Rect[] solids,Vector failed,Vector step,
                         Vector axis,double side,bool pinned){
            double low=Math.Max(0,side*(step.X+desired.X)),high=.5*previousParts[0].Width;
            // If both sweeps exhausted their passes with a wing still
            // inside, a small correction into the flank is not a valid
            // bound on the opposing impulse. Keep the actual trunk travel
            // bounded even then, including the displayed pixel step.
            double y=step.Y+desired.Y;
            double reach=Math.Sqrt(Math.Max(0,(step+failed).LengthSquared-y*y));
            if(!pinned)reach=Math.Min(reach,side*(step.X+desired.X)+(failed-desired).Length);
            high=Math.Min(high,reach-1e-7);
            if(high<=low)return failed;
            var proposed=new Vector(side*high-step.X,desired.Y);
            if(!pinned&&!SmallerCorrection(regions,desired,failed,proposed))return failed;
            bool clear=ClearFlank(regions,proposed,solids,axis,side);
            if(!clear&&pinned){
                // During folding a longer retreat can close the gap at
                // the wrist. Look inside the interval before giving up.
                // Bound the extra work even for a deep initial overlap.
                const int spans=8;
                for(int n=1;n<spans;n++){
                    double distance=low+n*(high-low)/spans;
                    var trial=new Vector(side*distance-step.X,desired.Y);
                    if(!ClearFlank(regions,trial,solids,axis,side))continue;
                    high=distance;proposed=trial;clear=true;break;
                }
            }
            if(!clear){
                // A descending crown already under the bottom lip can
                // clear it vertically while the wing withdraws sideways.
                // Keep the original sweep if a lateral exit was possible.
                double drop;
                if(axis.Y<0||y<=0||!CrownExit(desired,out drop))return failed;
                proposed.Y=drop;
                if(step.Y+drop>Math.Abs(step.Y+failed.Y)||
                    !SmallerCorrection(regions,desired,failed,proposed)||
                    !ClearFlank(regions,proposed,solids,axis,side))return failed;
            }
            var lower=new Vector(desired.X,proposed.Y);
            if(low>0&&ClearFlank(regions,lower,solids,axis,side)){
                proposed=lower;high=low;
            }
            // Keep a proven upper bound. An occluded gap can be missed
            // but no interpolated, untested pose can ever be returned.
            while(high-low>.5){
                double mid=low+(high-low)*.5;
                if(mid<=low||mid>=high)break;
                var test=new Vector(side*mid-step.X,proposed.Y);
                if(ClearFlank(regions,test,solids,axis,side)){
                    high=mid;proposed=test;
                }else low=mid;
            }
            if(pinned){
                var pixel=step-previousRounding;
                var before=pixel+new Vector(Math.Round(failed.X),Math.Round(failed.Y));
                var after=pixel+new Vector(Math.Round(proposed.X),Math.Round(proposed.Y));
                if(after.LengthSquared>before.LengthSquared)return failed;
            }
            return proposed;
        }
        bool TrappedWing(Vector pose){
            var pixel=new Vector(Math.Round(pose.X),Math.Round(pose.Y));
            for(int i=BodyProjection.LeftWing;i<BodyProjection.Feet;i++){
                if(parts[i].IsEmpty)continue;
                var exact=Rect.Offset(parts[i],pose);var drawn=Rect.Offset(parts[i],pixel);
                foreach(var row in Peer.Outline.Strips)
                    if(NeighbourHabitat.Penetrates(exact,row)||NeighbourHabitat.Penetrates(drawn,row))return true;
            }
            return false;
        }
        // A box corner alone is not evidence that the head is loaded.
        // Require one shared bottom strip in both projections, at both
        // ends of the free step. Never cross the centre of the head.
        bool CrownExit(Vector desired,out double drop){
            var head=strideParts[BodyProjection.Head];
            var prior=lastStride[BodyProjection.Head];
            double edge=Peer.Outline.Bounds.Bottom;
            drop=StopPixel(head.Top,head.Height,edge,edge,1,true);
            if(drop<=desired.Y||Math.Min(prior.Top+.5*prior.Height+Math.Min(0,previousRounding.Y),
                head.Top+.5*head.Height+Math.Min(desired.Y,Math.Round(desired.Y)))<edge)return false;
            var pixel=new Vector(Math.Round(desired.X),Math.Round(desired.Y));
            foreach(var row in Peer.Outline.Strips){
                if(Math.Abs(row.Bottom-edge)>1e-8||!NotFixture(row))continue;
                if(CrownLoaded(prior,lastHeadEdges[0],row,new Vector())&&
                   CrownLoaded(prior,lastHeadEdges[0],row,previousRounding)&&
                   CrownLoaded(head,headEdges[0],row,desired)&&CrownLoaded(head,headEdges[0],row,pixel))return true;
            }
            return false;
        }
        internal static bool CrownLoaded(Rect head,Rect bevel,Rect row,Vector shift){
            return !head.IsEmpty&&!bevel.IsEmpty&&NeighbourHabitat.Penetrates(Rect.Offset(head,shift),row)&&
                   NeighbourHabitat.Penetrates(Rect.Offset(bevel,ObliqueShift(shift)),Slanted(row));
        }
        // When an incoming flank loads the inner wing, the free hand can
        // still be above the crown. A chord from there to the folded hand
        // can cut straight through the corner. Keep the trunk on its chord
        // and let the horizontal component of folding lead the vertical one.
        // Solve for the least lead that clears the corner at mid-frame.
        internal static bool FoldLead(Rect start,Rect end,Vector trunk,Rect bounds,double side,ref double lead){
            if(start.IsEmpty||end.IsEmpty||bounds.IsEmpty||side==0||start.Bottom>bounds.Top||
                (start.Left+start.Right-bounds.Left-bounds.Right)*side<=0)return false;
            double a=side>0?start.Left-bounds.Right:bounds.Left-start.Right;
            double b=side>0?end.Left-bounds.Right:bounds.Left-end.Right;
            double across=b-a-trunk.X*side,down=end.Bottom-start.Bottom-trunk.Y;
            if(!(a<0&&b>=0&&across>0&&down>0&&end.Bottom>bounds.Top))return false;
            const double epsilon=1e-7;
            lead=Math.Max(lead,Math.Max((epsilon-.5*(a+b))/across,
                (.5*(start.Bottom+end.Bottom)-bounds.Top+epsilon)/down));
            return lead>=0&&lead<=.5;
        }
        // The middle of the stroke need not clear the corner of the
        // entire bounding box. A raised tip can pass a narrow upper row
        // while it is still above a wider row. If the body is withdrawing
        // faster than the tip, retaining the wrist helps on both axes.
        internal static bool RowLead(Rect start,Rect end,Vector trunk,Rect[] rows,double side,out double phase){
            phase=0;
            if(start.IsEmpty||end.IsEmpty||side==0||rows==null||rows.Length==0)return false;
            double lateral=side>0?end.Left-start.Left:start.Right-end.Right;
            double relative=lateral-side*trunk.X;
            double across=Math.Abs(relative),down=end.Bottom-start.Bottom-trunk.Y;
            if(!(lateral>0&&end.Bottom>start.Bottom&&down>0))return false;
            foreach(var row in rows){
                double a=side>0?start.Left-row.Right:row.Left-start.Right;
                double b=side>0?end.Left-row.Right:row.Left-end.Right;
                double c=row.Top-start.Bottom,d=row.Top-end.Bottom;
                if(a>=0||d>=0)continue;
                // Start above and finish beside this row. An initially
                // buried tip or a pass underneath cannot use this turn.
                if(c<0||b<0)return false;
                double cut=a*d-b*c;
                if(cut<=0)continue;
                // Signed gaps follow (a,c) to (b,d) plus the shared
                // phase magnitude times 2*min(t,1-t)*(across,down).
                // The binding time is where the two required delays
                // coincide. Take the largest constraint over all rows.
                double divisor=2*Math.Min(c*across-a*down,b*down-d*across);
                if(!(divisor>0&&cut<=.5*divisor))return false;
                phase=Math.Max(phase,Math.Min(.5,cut/divisor+1e-8));
            }
            if(relative<0)phase=-phase;
            return true;
        }
        // Positive phase advances horizontal folding. Negative phase
        // delays both components. The shoulder travels with the trunk.
        internal static Rect WingHalf(Rect start,Rect end,Vector trunk,double lead){
            var lo=end.TopLeft-start.TopLeft;
            var hi=end.BottomRight-start.BottomRight;
            double delay=Math.Abs(lead);
            return new Rect(start.TopLeft+lo*.5+new Vector(lead*(lo.X-trunk.X),delay*(trunk.Y-lo.Y)),
                start.BottomRight+hi*.5+new Vector(lead*(hi.X-trunk.X),delay*(trunk.Y-hi.Y)));
        }
        // Right derivative of the overlap length with a fixed interval.
        // At a tie only inward changes of the clipped span count.
        static double SpanRate(double a,double b,double x,double y,double low,double high){
            return (b<high?y-b:b>high?0:Math.Min(0,y-b))-
                   (a>low?x-a:a<low?0:Math.Max(0,x-a));
        }
        // A newly arriving surface may already cover the distal band.
        // Permit an exit only on the loaded side, with strictly shrinking
        // area on every contacted row. Each clipped span is concave until
        // separation, so the log of the overlap area is concave as well.
        // Its initial slope bounds the slope throughout this half-sweep.
        internal static bool UnloadingTip(Rect start,Rect mid,Rect row,double side){
            if(!NeighbourHabitat.Penetrates(start,row)||mid.IsEmpty||side==0)return false;
            double centre=(row.Left+row.Right)*.5;
            if(side>0?start.Left<row.Left||start.Right<=centre||mid.Left<row.Right:
                      start.Right>row.Right||start.Left>=centre||mid.Right>row.Left)return false;
            var overlap=Rect.Intersect(start,row);
            double dw=SpanRate(start.Left,start.Right,mid.Left,mid.Right,row.Left,row.Right);
            double dh=SpanRate(start.Top,start.Bottom,mid.Top,mid.Bottom,row.Top,row.Bottom);
            return dw<0&&dw*overlap.Height+dh*overlap.Width<0;
        }
        // A full half-frame delay carries the hand vertically with the
        // trunk. If the hand is moving the other way, this can make it
        // enter a fresh row before it clears its old load. Reduce the
        // delay just enough to hold the leading edge level in the more
        // restrictive projection. Motion relative to the trunk is the
        // same before and after rounding the window position.
        internal static double LoadedDelay(Rect start,Rect end,Vector trunk,Vector pixelTrunk){
            double up=Math.Min(0,Math.Min(trunk.Y,pixelTrunk.Y));
            double down=Math.Max(0,Math.Max(trunk.Y,pixelTrunk.Y));
            double top=end.Top-start.Top-trunk.Y,bottom=end.Bottom-start.Bottom-trunk.Y;
            double delay=.5;
            if(up<0&&top>0)delay=Math.Min(delay,.5*(1+up/top));
            if(down>0&&bottom<0)delay=Math.Min(delay,.5*(1+down/bottom));
            return Math.Max(0,delay);
        }
        static bool AroundLowerEdge(Rect start,Rect end,Rect bounds,double side){
            double centre=(bounds.Left+bounds.Right)*.5;
            return start.Bottom<=bounds.Bottom&&end.Top>=bounds.Bottom&&
                (side>0?Math.Min(start.Left,end.Left)>=centre:Math.Max(start.Right,end.Right)<=centre);
        }
        // With delay d, the lateral gap at half time is the average
        // endpoint gap minus d times the motion relative to the trunk.
        // The relative motion is identical in the pixel projection.
        // Intersect the permitted intervals before testing either sweep.
        internal static bool FlankWindow(double first,double last,double travel,double rounding,
            ref double low,ref double high){
            double relative=last-first-travel;
            double gap=.5*(first+last)+Math.Min(0,rounding)-1e-7;
            if(relative>0)high=Math.Min(high,gap/relative);
            else if(relative<0)low=Math.Max(low,gap/relative);
            else if(!(gap>=0))return false;
            return low<=high;
        }
        double FlankDelay(int tip,Vector pose,Vector rounded,Vector trunk,double side){
            double low=0,high=.5;
            double rounding=.5*side*(previousRounding.X+rounded.X-pose.X);
            var bounds=Peer.Outline.Bounds;
            for(int i=tip-2;i<=tip;i++){
                var start=previousParts[i];var end=parts[i];
                if(start.IsEmpty||end.IsEmpty)return 0;
                double first=side>0?start.Left-bounds.Right:bounds.Left-start.Right;
                double last=(side>0?end.Left-bounds.Right:bounds.Left-end.Right)+side*pose.X;
                if(!FlankWindow(first,last,side*trunk.X,rounding,ref low,ref high))return 0;
            }
            return high;
        }
        bool FoldSweep(int tip,Vector pose,Rect[] solids,Vector axis,double side){
            var outline=Peer.Outline;
            var body=parts[0];var old=previousParts[0];
            var trunk=((body.TopLeft-old.TopLeft)+(body.BottomRight-old.BottomRight))*.5+pose;
            var rounded=new Vector(Math.Round(pose.X),Math.Round(pose.Y));
            var pixelTrunk=trunk+(rounded-pose)-previousRounding;
            var hand=parts[tip];var start=previousParts[tip];
            if(hand.IsEmpty||start.IsEmpty)return false;
            double lead=0;
            bool covered=false;
            var end=Rect.Offset(hand,pose);
            var priorPixel=Rect.Offset(start,previousRounding);var nextPixel=Rect.Offset(hand,rounded);
            if(!FoldLead(start,end,trunk,outline.Bounds,side,ref lead)||
               !FoldLead(priorPixel,nextPixel,pixelTrunk,outline.Bounds,side,ref lead)){
                var bounds=outline.Bounds;
                if(side>0?Math.Min(start.Left,priorPixel.Left)<bounds.Left:
                          Math.Max(start.Right,priorPixel.Right)>bounds.Right)return false;
                double pixel;
                if(RowLead(start,end,trunk,outline.Strips,side,out lead)&&
                   RowLead(priorPixel,nextPixel,pixelTrunk,outline.Strips,side,out pixel)){
                    if(lead*pixel<0)return false;
                    if(Math.Abs(pixel)>Math.Abs(lead))lead=pixel;
                    if(lead==0)return false;
                }else{
                    // Finish the withdrawal before lowering the hand.
                    // Both projections must prove a prior tip load.
                    covered=true;lead=.5;
                }
            }
            // A wider row may still catch the wrist. The limiting case
            // delays lowering for half a frame. Neither axis reverses
            // or exceeds twice its mean speed relative to the trunk.
            for(int pass=0;pass<2;pass++){
                if(FoldClear(tip,solids,axis,side,lead,trunk,new Vector(),pose,covered)&&
                   FoldClear(tip,solids,axis,side,lead,pixelTrunk,previousRounding,rounded,covered))return true;
                if(pass!=0)break;
                if(covered){
                    double across=side>0?end.Left-start.Left-trunk.X:start.Right-end.Right+trunk.X;
                    if(across<0&&end.Top-start.Top>trunk.Y&&
                       AroundLowerEdge(start,end,outline.Bounds,side)&&
                       AroundLowerEdge(priorPixel,nextPixel,outline.Bounds,side)){
                        // The hand can finish below the last row. Let the
                        // shoulder carry it around the flank. This path
                        // requires an entirely clear tip in both sweeps.
                        // Waiting the entire half-frame can leave the
                        // shoulder loaded as the hand descends. Keep the
                        // full delay if it works, then try the longest
                        // common delay with all three bands outside.
                        if(FoldClear(tip,solids,axis,side,-.5,trunk,new Vector(),pose,false)&&
                           FoldClear(tip,solids,axis,side,-.5,pixelTrunk,previousRounding,rounded,false))return true;
                        double delay=FlankDelay(tip,pose,rounded,trunk,side);
                        if(!(delay>0&&delay<.5))break;
                        covered=false;lead=-delay;
                    }else{
                        double delay=LoadedDelay(start,end,trunk,pixelTrunk);
                        if(delay<=0||delay==.5)break;
                        lead=across<0?-delay:delay;
                    }
                }else{
                    if(Math.Abs(lead)==.5)break;
                    lead=lead<0?-.5:.5;
                }
            }
            return false;
        }
        // All three bands must follow the same phase in both projections.
        // Never bend around a fixed fixture or an isolated, unloaded tip.
        internal static bool RecedingTip(Rect a,Rect b,Rect bounds,double side){
            if(a.IsEmpty||b.IsEmpty||bounds.IsEmpty||side==0)return false;
            double centre=bounds.Left+bounds.Right;
            return (a.Left+a.Right-centre)*side>0&&(b.Left+b.Right-centre)*side>0&&
                   (side>0?b.Left>a.Left:b.Right<a.Right)&&b.Top>=a.Top&&b.Bottom>a.Bottom;
        }
        enum FoldPath { Relative, Loaded, IsolatedTip }
        // A loaded hand may have no room to descend even a fraction
        // of a pixel with the trunk. Test a lateral withdrawal followed
        // by lowering in screen space. Each edge moves at most twice
        // its mean speed and never reverses. Keep the chain connected
        // at the intermediate pose in both projections.
        bool LevelFold(int tip,Vector pose,Rect[] solids,Vector axis,double side){
            return LevelSweep(tip,pose,solids,axis,side,FoldPath.Loaded);
        }
        bool LevelSweep(int tip,Vector pose,Rect[] solids,Vector axis,double side,FoldPath path){
            var pixel=new Vector(Math.Round(pose.X),Math.Round(pose.Y));
            return FoldClear(tip,solids,axis,side,0,new Vector(),new Vector(),pose,true,path)&&
                   FoldClear(tip,solids,axis,side,0,new Vector(),previousRounding,pixel,true,path);
        }
        bool ShoulderAttached(Rect a,Rect mid,Rect b,Vector from,Vector to){
            // The same band must overlap the shoulder throughout.
            // Overlap on each axis at both ends of a linear leg is
            // sufficient for the entire leg.
            for(int j=0;j<TrunkSites.Length;j++){
                int k=j==0?0:parts.Length+j-1;
                var start=lastStride[k];var end=strideParts[k];
                if(start.IsEmpty||end.IsEmpty)continue;
                start.Offset(from);end.Offset(to);
                if(NeighbourHabitat.Penetrates(start,a)&&NeighbourHabitat.Penetrates(end,b)&&
                   NeighbourHabitat.Penetrates(WingHalf(start,end,new Vector(),0),mid))return true;
            }
            return false;
        }
        bool FoldClear(int tip,Rect[] solids,Vector axis,double side,double lead,Vector trunk,Vector from,Vector to,bool covered,
                       FoldPath path=FoldPath.Relative){
            bool loaded=false,tipLoad=false;
            bool level=path!=FoldPath.Relative,isolated=path==FoldPath.IsolatedTip;
            var link=Rect.Empty;
            for(int i=tip-2;i<=tip;i++){
                var a=previousParts[i];var b=parts[i];
                if(a.IsEmpty||b.IsEmpty)return false;
                a.Offset(from);b.Offset(to);
                var mid=level?new Rect(b.Left,a.Top,b.Width,a.Height):WingHalf(a,b,trunk,lead);
                if(level){
                    if(isolated){
                        // As a wing narrows its outer edge can retreat in
                        // the opposite direction. Only the near edge must
                        // move away, and the inner bands must stay free.
                        if(i==tip&&!RecedingTip(a,b,Peer.Outline.Bounds,side))return false;
                    }else if(side*(b.Left-a.Left)<=0||side*(b.Right-a.Right)<=0||b.Top<a.Top||b.Bottom<a.Bottom)return false;
                    if(i==tip-2){
                        if(!ShoulderAttached(a,mid,b,from,to))return false;
                    }else if(!NeighbourHabitat.Penetrates(previousParts[i-1],previousParts[i])||
                             !NeighbourHabitat.Penetrates(link,mid)||
                             !NeighbourHabitat.Penetrates(parts[i-1],parts[i]))return false;
                    link=mid;
                }
                foreach(var solid in solids){
                    if(NeighbourHabitat.Blocks(mid,b,solid))return false;
                    if(!NeighbourHabitat.Blocks(a,mid,solid))continue;
                    if(isolated&&i!=tip)return false;
                    if(!Peer.IsBodyPart(solid)||!NotFixture(solid))return false;
                    // Only slide off the exposed side of an occupied strip.
                    if(level&&(side>0?a.Right<solid.Right||mid.Left<solid.Right:a.Left>solid.Left||mid.Right>solid.Left))
                        return false;
                    if(i==tip){
                        if(!covered||!UnloadingTip(a,mid,solid,side))return false;
                        tipLoad=true;continue;
                    }
                    if(NeighbourHabitat.Penetrates(a,solid))loaded=true;
                    else if(!Peer.Outline.LoadedFace(a,mid,solid,axis,true)&&
                            !Peer.Outline.WithdrawingWing(a,mid,solid,side))return false;
                }
            }
            // The isolated tip can be entirely clear at the start.
            // Every actual overlap still had to pass UnloadingTip.
            return isolated||loaded&&(covered==tipLoad);
        }
        bool ClearFlank(Rect[] regions,Vector pose,Rect[] solids,Vector axis,double side){
            Rect hit;bool clear;
            SolveSweep(regions,pose,solids,true,false,out hit,true,axis,out clear,verifyFlank:side);
            return clear&&hit.IsEmpty&&!CrossesHead(pose);
        }
        // A shorter correction of the full band can still cut through
        // a real patch, especially if the previous band was already loaded.
        bool CrossesHead(Vector guard){
            if(!hasHeadEdges||!hadHeadEdges)return false;
            var drawn=new Vector(Math.Round(guard.X),Math.Round(guard.Y));
            foreach(var wall in Peer.Outline.Strips){
                if(!NotFixture(wall))continue;
                for(int j=0;j<HeadSites.Length;j++){
                    int i=j==0?BodyProjection.Head:contactParts.Length+j-1;
                    var start=lastStride[i];var from=lastHeadEdges[j];
                    for(int pixel=0;pixel<2;pixel++){
                        var end=strideParts[i];var to=headEdges[j];
                        var shift=pixel==0?guard:drawn;
                        end.Offset(shift);to.Offset(ObliqueShift(shift));
                        if(pixel!=0){
                            start.Offset(previousRounding);from.Offset(ObliqueShift(previousRounding));
                        }
                        double t;
                        if(HeadInterval(start,end,from,to,wall,out t)&&
                           (!NeighbourHabitat.Penetrates(start,wall)||!NeighbourHabitat.Penetrates(from,Slanted(wall))))return true;
                    }
                }
            }
            return false;
        }
        bool SmallerCorrection(Rect[] regions,Vector desired,Vector result,Vector other){
            if((other-desired).LengthSquared>=(result-desired).LengthSquared||
                regions[0].IsEmpty||previousParts[0].IsEmpty)return false;
            var step=((regions[0].TopLeft-previousParts[0].TopLeft)+(regions[0].BottomRight-previousParts[0].BottomRight))*.5;
            return (step+other).LengthSquared<=(step+result).LengthSquared;
        }
        // If a newly covered tip is in a wider row, a purely lateral
        // escape can skip the whole ledge. Find a nearer exposed corner
        // on that same flank. This only proposes a pose for a full sweep.
        Vector TailCorner(Rect[] regions,Vector desired,Vector stop,Rect wall,double side){
            bool right=side>0;
            var best=stop;
            for(int i=0;i<lastTail.Length;i++){
                var start=lastTail[i];var part=tailPanels[i];
                if(!NeighbourHabitat.Penetrates(start,wall)||
                    StopPixel(part.X,part.Width,wall.Left,wall.Right,side,true)!=stop.X)continue;
                // An incoming surface can cover the old tip. Leave through
                // its nearer edge only, never through the opposite face.
                bool up=start.Top+start.Bottom<wall.Top+wall.Bottom;
                foreach(var row in Peer.Outline.Strips){
                    if(up?Math.Abs(row.Bottom-wall.Top)>1e-8||start.Top<wall.Top:
                          Math.Abs(row.Top-wall.Bottom)>1e-8||start.Bottom>wall.Bottom)continue;
                    if(row.Right<=start.Left||row.Left>=start.Right||
                        (right?row.Right>=wall.Right||row.Right<=wall.Left:
                               row.Left<=wall.Left||row.Left>=wall.Right))continue;
                    double x=Math.Round(StopPixel(part.X,part.Width,row.Left,row.Right,side,true));
                    if((x-desired.X)*side<=0||(stop.X-x)*side<=0)continue;
                    double y=StopPixel(part.Y,part.Height,wall.Top,wall.Bottom,up?-1:1,true);
                    if(up?y>=desired.Y:y<=desired.Y)continue;
                    var corner=new Vector(x,y);
                    if(SmallerCorrection(regions,desired,best,corner))best=corner;
                }
            }
            return best;
        }
        Vector ResolveShape(Rect[] regions,Vector desired,Rect[] solids,bool airborne,bool canSlide,out Rect pressure,
                            bool splitHead,out bool clear,bool nextPose){
            var result=SolveSweep(regions,desired,solids,airborne,canSlide,out pressure,splitHead,new Vector(),out clear,
                allowCorner:nextPose);
            if(pressure.IsEmpty)return result;
            if(!airborne||regions.Length==0||Peer==null||Peer.Outline==null||previousParts==null||
                previousParts.Length!=regions.Length||clear&&(result.Y==desired.Y||!splitHead&&result.X==desired.X))return result;

            // Opposing normals at interior seams can alternate until the
            // pass limit, or add lift to a side impact. Try one common
            // normal from the original free pose. Both solves are read-only.
            var prior=splitHead?lastStride:hasTrunk&&hadTrunk&&regions==parts?lastContactParts:previousParts;
            var axis=Peer.Outline.EscapeAxis(prior,hasTail&&hadTail?lastTail:null);
            if(axis.LengthSquared==0)return result;
            Rect contact;bool separated;
            var other=SolveSweep(regions,desired,solids,airborne,canSlide,out contact,splitHead,axis,out separated);
            // A matched lateral exit can be completely free of load,
            // even when a row seam stopped the first vertical sweep.
            if(!separated||contact.IsEmpty&&(!splitHead||axis.X==0))return result;
            // A lateral stop can leave the tail above a lower row than
            // the one that first pushed it up. Sweep once more at the
            // corrected X. Keep the same screen column and normal.
            // Both the fractional pose and the rounded one still have
            // to clear the whole sweep, including stationary fixtures.
            if(axis.Y!=0&&other.X!=desired.X&&(other.Y-desired.Y)*axis.Y>0&&
                hasMesh&&hadMesh&&hadTail&&Peer.IsBodyPart(contact)&&NotFixture(contact)){
                Rect support;bool safe;
                var retry=SolveSweep(regions,new Vector(other.X,desired.Y),solids,airborne,false,
                    out support,splitHead,axis,out safe,tailSeam:true);
                if(safe&&Math.Round(retry.X)==Math.Round(other.X)&&(retry.X-other.X)*(other.X-desired.X)>=0&&
                    (retry.Y-desired.Y)*axis.Y>0&&
                    Peer.IsBodyPart(support)&&NotFixture(support)&&SmallerCorrection(regions,desired,other,retry)){
                    other=retry;contact=support;
                }
            }
            else if(!clear&&axis.X!=0&&other.Y==desired.Y&&hasMesh&&hadMesh&&hadTail&&
                Peer.IsBodyPart(contact)&&NotFixture(contact)){
                var corner=TailCorner(regions,desired,other,contact,axis.X);
                if(corner!=other){
                    // With no shared normal, even the ordinary solver must
                    // accept the corner without any further correction.
                    Rect hit;bool safe;
                    var check=SolveSweep(regions,corner,solids,airborne,false,out hit,splitHead,new Vector(),out safe);
                    if(safe&&hit.IsEmpty&&check==corner)other=corner;
                }
            }
            // Keep a valid solution unless both the motor correction
            // shrinks and the trunk moves no farther.
            if(clear&&!SmallerCorrection(regions,desired,result,other))return result;
            clear=true;
            pressure=contact;
            return other;
        }

        Vector SolveSweep(Rect[] regions,Vector desired,Rect[] solids,bool airborne,bool canSlide,out Rect pressure,
                          bool splitHead,Vector axis,out bool clear,bool tailSeam=false,double verifyFlank=0,bool allowCorner=false){
            pressure=Rect.Empty;clear=false;
            int passes=verifyFlank!=0?1:2*solids.Length+2;
            int folded=0;
            var free=desired;
            bool sliding=false;
            double cornerReach=0;
            for(int pass=0;pass<passes;pass++){
                double first=2;Vector resolved=desired;
                bool slide=false;
                var measured=Rect.Empty;
                var drawn=new Vector(Math.Round(desired.X),Math.Round(desired.Y));
                bool fan=Travelling&&hasTail&&hadTail;
                var sweep=Rect.Empty;
                if(fan){
                    sweep=regions[BodyProjection.Tail];sweep.Offset(desired);
                    sweep.Union(previousParts[BodyProjection.Tail]);sweep.Inflate(.5,.5);
                }
                foreach(var obstacle in solids){
                    // A zero-time contact wins all subsequent ties.
                    if(first==0)break;
                    bool skin=Peer!=null&&Peer.IsBodyPart(obstacle);
                    bool shared=axis.LengthSquared!=0&&skin&&NotFixture(obstacle);
                    // An empty corner of the entire fan must not push the
                    // trunk. Sweep matching strips, including the pixel pose.
                    bool detailed=fan&&skin&&sweep.IntersectsWith(obstacle);
                    Rect[] prior;var shape=SweepShape(regions,obstacle,out prior,splitHead);
                    int count=shape.Length+(detailed?tailPanels.Length:0);
                    for(int i=0;i<count&&first>0;i++){
                        if(fan&&skin&&i==BodyProjection.Tail)continue;
                        int index=i-shape.Length;
                        var part=index>=0?tailPanels[index]:shape[i];if(part.IsEmpty)continue;
                        var end=part;end.Offset(desired);
                        bool matched=prior!=null&&prior.Length==shape.Length;
                        var start=index>=0?lastTail[index]:matched?prior[i]:end;
                        bool known=(index>=0||matched)&&!start.IsEmpty;
                        double entry;
                        if(start.IsEmpty&&Travelling)start=end;
                        bool pixelHit=false;
                        bool hit=NeighbourHabitat.ContactTime(start,end,obstacle,out entry);
                        int patch=FlightHeadPatch(shape,i);
                        if(hit&&patch>=0&&!HeadCrossing(patch,start,end,obstacle,desired,false,ref entry))hit=false;
                        if(!hit&&!skin&&Travelling&&obstacle==contactEdge&&PaddedPressure(start,end,obstacle)){
                            hit=true;entry=0;
                        }
                        bool withdrawing=verifyFlank!=0&&i>=BodyProjection.LeftWing&&i<BodyProjection.Feet;
                        bool loaded=shared&&known&&hit&&(Peer.Outline.LoadedFace(start,end,obstacle,axis,splitHead)||
                            withdrawing&&Peer.Outline.WithdrawingWing(start,end,obstacle,verifyFlank));
                        Vector stop=desired;
                        bool corner=patch>=0&&hit&&EnteringCorner(patch,start,end,obstacle,desired,drawn,false,out stop);
                        if(!hit||!corner&&(loaded||NeighbourHabitat.Penetrates(start,obstacle))&&!NeighbourHabitat.Penetrates(end,obstacle)){
                            // The mesh can be clear in the continuous projection
                            // but penetrate a thin strip in the whole-pixel window.
                            // Compare like projections. A chord from a fractional
                            // start to a rounded end can clip a corner that both
                            // actual sweeps clear, or miss a real pixel crossing.
                            bool walkingHead=shape==strideParts&&(i==BodyProjection.Head||i>=contactParts.Length);
                            if(!(Travelling||walkingHead)||drawn==desired&&previousRounding.LengthSquared==0)continue;
                            pixelHit=true;
                            end=part;end.Offset(drawn);
                            if(known)start.Offset(previousRounding);else start=end;
                            if(!NeighbourHabitat.ContactTime(start,end,obstacle,out entry)||
                                patch>=0&&!HeadCrossing(patch,start,end,obstacle,drawn,true,ref entry))continue;
                            // Use the same normal but prove continuity again in pixels.
                            loaded=shared&&known&&(Peer.Outline.LoadedFace(start,end,obstacle,axis,splitHead)||
                                withdrawing&&Peer.Outline.WithdrawingWing(start,end,obstacle,verifyFlank));
                            corner=patch>=0&&EnteringCorner(patch,start,end,obstacle,desired,drawn,true,out stop);
                        }
                        if(entry>=first)continue;
                        // Only the single verification pass for a shorter
                        // lateral exit can replace a chord with two fully
                        // checked sweeps. No change to a regular flight.
                        if(withdrawing&&skin&&!loaded&&NotFixture(obstacle)&&!NeighbourHabitat.Penetrates(end,obstacle)){
                            int tip=i<BodyProjection.RightWing?BodyProjection.RightWing-1:BodyProjection.Feet-1;
                            if((folded&(1<<tip))!=0)continue;
                            bool isolated=i==tip&&hasMesh&&hadMesh;
                            if((shared&&(FoldSweep(tip,desired,solids,axis,verifyFlank)||
                                         LevelFold(tip,desired,solids,axis,verifyFlank)))||
                               (isolated&&LevelSweep(tip,desired,solids,axis,verifyFlank,FoldPath.IsolatedTip))){
                                folded|=1<<tip;
                                continue;
                            }
                        }
                        if(corner){
                            first=entry;measured=obstacle;resolved=stop;slide=false;
                            continue;
                        }
                        if(index>=0&&hasMesh&&hadMesh&&!NeighbourHabitat.Penetrates(end,obstacle)){
                            var exact=part;exact.Offset(desired);
                            var pixel=part;pixel.Offset(drawn);
                            if(!NeighbourHabitat.Penetrates(exact,obstacle)&&!NeighbourHabitat.Penetrates(pixel,obstacle)&&
                                TailSweepClear(index,tailMesh,desired,drawn,obstacle))continue;
                        }
                        Vector push;
                        const double tolerance=.00001;
                        double pad=skin?0:1;
                        if(loaded){
                            if(!NeighbourHabitat.Penetrates(end,obstacle))continue;
                            // A strip starting beside this row can be loaded
                            // only through a neighbouring row. On the retry
                            // stop it at that side instead of lifting it over
                            // the row. A covered start keeps the common normal.
                            if(tailSeam&&index>=0&&start.Left>=obstacle.Right)
                                push=new Vector(obstacle.Right-end.Left,0);
                            else if(tailSeam&&index>=0&&start.Right<=obstacle.Left)
                                push=new Vector(obstacle.Left-end.Right,0);
                            else push=axis.X!=0?new Vector(axis.X<0?obstacle.Left-end.Right:obstacle.Right-end.Left,0):
                                new Vector(0,axis.Y<0?obstacle.Top-end.Bottom:obstacle.Bottom-end.Top);
                        }
                        else if(start.Right<=obstacle.Left&&start.Right+(end.Right-start.Right)*entry<=obstacle.Left+tolerance)push=new Vector(obstacle.Left-end.Right-pad,0);
                        else if(start.Left>=obstacle.Right&&start.Left+(end.Left-start.Left)*entry>=obstacle.Right-tolerance)push=new Vector(obstacle.Right-end.Left+pad,0);
                        else if(start.Bottom<=obstacle.Top&&start.Bottom+(end.Bottom-start.Bottom)*entry<=obstacle.Top+tolerance)push=new Vector(0,obstacle.Top-end.Bottom-pad);
                        else if(start.Top>=obstacle.Bottom&&start.Top+(end.Top-start.Top)*entry>=obstacle.Bottom-tolerance)push=new Vector(0,obstacle.Bottom-end.Top+pad);
                        else{
                            if(!NeighbourHabitat.Penetrates(end,obstacle))continue;
                            // A moving surface can already cover the previous
                            // pose. Infer the exposed side there, before the free
                            // pose sinks deeper and switches to another face.
                            var contact=Travelling&&pad==0&&!start.IsEmpty?start:end;
                            double x=contact.Right-obstacle.Left,y=contact.Bottom-obstacle.Top;
                            double rx=obstacle.Right-contact.Left,ry=obstacle.Bottom-contact.Top;
                            double dx=x<rx?obstacle.Left-end.Right-pad:obstacle.Right-end.Left+pad;
                            double dy=y<ry?obstacle.Top-end.Bottom-pad:obstacle.Bottom-end.Top+pad;
                            push=Math.Min(x,rx)<Math.Min(y,ry)?new Vector(dx,0):new Vector(0,dy);
                        }
                        // The overlay rounds its offset to whole screen pixels.
                        // A fractional stop must round toward the free side, with
                        // no extra gap when the surfaces already meet on a pixel.
                        resolved=desired+push;
                        if(pixelHit&&!skin){
                            if(push.X!=0)resolved.X=drawn.X+push.X;
                            if(push.Y!=0)resolved.Y=drawn.Y+push.Y;
                        }
                        if(skin){
                            // Descending toes do not carry the body until
                            // the grip has actually accepted its weight.
                            if(push.X!=0)resolved.X=StopPixel(part.X,part.Width,obstacle.Left,obstacle.Right,push.X,airborne);
                            if(push.Y!=0)resolved.Y=StopPixel(part.Y,part.Height,obstacle.Top,obstacle.Bottom,push.Y,airborne);
                        }
                        // Only the earliest collision on this pass wins.
                        // A second tip strip can tighten the height against
                        // the same face. A new wall or normal ends the slide.
                        slide=sliding&&index>=0&&obstacle==pressure&&push.Y<0;
                        if(canSlide&&hasMesh&&hadMesh&&index>=0&&pass==0&&resolved.Y<desired.Y){
                            cornerReach=0;
                            resolved.X=desired.X+TailSlide(start,end,regions[BodyProjection.Tail],obstacle,desired.X,desired.Y-resolved.Y);
                            if(airborne&&axis.LengthSquared==0&&resolved.X!=desired.X){
                                resolved=TailTangent(regions,solids,obstacle,desired,resolved,part.Width,splitHead);
                                slide=allowCorner&&NotFixture(obstacle);
                            }else if(airborne&&allowCorner&&axis.LengthSquared==0&&NotFixture(obstacle)){
                                // Keep the normal stop for now. Only the winning
                                // surface may offer a shorter exit after all passes.
                                cornerReach=ExposedCorner(start,end,obstacle);
                                slide=cornerReach!=0;
                            }
                        }
                        first=entry;measured=obstacle;
                    }
                }
                if(first>1){clear=true;break;}
                if(!measured.IsEmpty)pressure=measured;
                sliding=slide;
                desired=resolved;
            }
            if(clear&&sliding)return CornerSlide(regions,solids,free,desired,splitHead,pressure,cornerReach);
            return desired;
        }
        internal bool Arrive(Bird bird){
            // Another launch can precede the next rendered resting pose.
            // Close the measured stroke at the completed movement, before
            // a new oscillator starts at zero. A pause or a flare is not enough.
            if(bird.Action==Act.Ucuyor&&!Blocked&&
                (Travelling?Touchdown&&LegProgress(bird)>=1:bird.Duration>0&&bird.Elapsed>=bird.Duration))
                wingTrace.Interrupt(bird.ObservationTime,true);
            if(!Travelling)return false;
            NestReport.End(outbound&&Touchdown&&!Blocked&&Nest!=null&&Nest.Hollow&&supportSession==Nest.Session
                &&(homeFeet+displayed-lastSupport).Length<3);
            if(outbound&&ValidSupport&&!Blocked&&(homeFeet+displayed-lastSupport).Length<3)
                routeEffort.Record(supportSession,attemptFrom,lastSupport,branchScale,bird.ObservationTime,0,true);
            EndShiftedTrace(bird.ObservationTime);
            flightBend.Finish();
            if(timing!=null&&(!outbound||ValidSupport)&&(!AdjustedCrossing||Touchdown&&!Blocked&&!recovering)){
                var history=AdjustedCrossing?bird.Mind.Travel.CrossingTiming:bird.Mind.Travel.Timing;
                timing.Finish(history,bird.ObservationTime,bird.Traits.LearningRate);
            }
            if(reachTrace!=null&&Touchdown&&!Blocked&&(!outbound||ValidSupport))
                reachTrace.Finish(bird.Mind.Travel.Motor.Reach,bird.Traits.LearningRate);
            reachTrace=null;
            timing=null;
            // On our own branch TravelLearning.Arrive has already moved
            // the pose origin to the chosen grip. Do not shift it twice.
            LandBalance(Touchdown&&!Blocked);
            Abroad=outbound;restOffset=outbound?to:new Vector();Travelling=false;contact=null;gripShift=gripHeight=0;pendingSupportX=0;
            launchSupport=null;if(!Abroad)supportSession=null;
            bool retry=recovering;recovering=false;return retry;
        }
        internal Vector Position(Bird bird,Rect home,HeadContour head=null,BirdMotion pose=null,Plumage rig=null){
            // Read the same loaded geometry as the pose, before replacing
            // the preceding grip and contact patches with this frame's.
            var balance=SampleBalance(bird.ObservationTime,bird);
            bool continuous=bird.ObservationTime>=lastPartsAt&&bird.ObservationTime-lastPartsAt<=PoseContinuity;
            bool nextPose=continuous&&!bird.Paused&&bird.ObservationTime-lastPartsAt>SensoryTrace.TimeTolerance;
            // A missed frame cannot corroborate a packet already being held.
            if(!continuous&&!(uncertainWingLoad&&Peer==plantedPeer&&bird.ObservationTime>=lastPartsAt))
                plantedPeer=null;
            if(!continuous&&heldWing.Count!=0)heldWing.RemoveAll(p=>p.Gap);
            double? loaded=continuous?loadedRailX:null;
            loadedRailX=null;
            lastPartsAt=bird.ObservationTime;
            MeasureFoldedProfile(bird,home);
            // A first crouched silhouette still occupies space before the
            // first usable standing measurement.
            if(!Travelling&&!Abroad&&!bird.Moving&&!home.IsEmpty&&home.Height>1&&
                (residentFolded.IsEmpty||StandingPose(bird.Action))){
                residentFolded=home;residentFolded.Offset(-(Vector)homeFeet);residentLeft=BodyProjection.FacingLeft(parts);
                residentScale=layoutScale;
            }
            Vector desired=restOffset,deflection=new Vector();
            double part=Travelling?LegProgress(bird):0;
            double pathY=0,goalY=0;
            if(Travelling){
                var arrival=HomeAnchor(bird.Target)+to;
                double u=AirProgress(part);
                deflection=ContactOffset(bird,part);
                var path=OnPath(arrival,u);
                pathY=path.Y;goalY=arrival.Y;
                desired=path-homeFeet+deflection;
            }
            Blocked=false;
            var regions=parts??new[]{home};
            bool onRail=!Travelling&&!Abroad&&rail!=null&&rail.Length>=2&&(!bird.Moving||bird.Action==Act.Yuruyor);
            var solids=Solids(onRail).ToArray();
            bool pending;
            bool sameGrip=continuous&&plantedPeer!=null&&!uncertainWingLoad&&homeFeet+displayed==plantedAt;
            bool held=Supported(bird,regions,solids,ref desired,head,continuous?pose:null,rig,out pending);
            uncertainWingLoad=pending;
            if(pending&&Peer!=plantedPeer){
                var old=heldWing;heldWing=nextWing;nextWing=old;
            }else if(heldWing.Count!=0){
                if(!held||Blocked||Peer==null||Peer!=plantedPeer||Peer.Outline!=null)heldWing.Clear();
                else TrackWingEdges(regions,new Vector(Math.Round(desired.X),Math.Round(desired.Y)),head,continuous);
            }
            nextWing.Clear();
            plantedPeer=held&&!Blocked&&Peer!=null&&Peer.Measured&&regions.Length>=BodyProjection.PartCount&&
                !regions[BodyProjection.Feet].IsEmpty?Peer:null;
            if(held){
                displayed=desired;
                if(!pending)plantedAt=homeFeet+new Vector(Math.Round(desired.X),Math.Round(desired.Y));
            }
            else{
                Rect pressure;
                bool airborne=Travelling&&!Touchdown&&part>PushOff;
                // Toe loading changes the collision response, not the
                // measured skull and bill. Dropping the patches on the
                // first loaded frame can alternate support and blockage.
                bool flightHead=Travelling&&part>PushOff&&continuous&&hasStride&&hadFlightHead&&Peer!=null&&Peer.Outline!=null;
                bool stride=bird.Action==Act.Yuruyor&&!Travelling&&!Abroad&&continuous&&
                    hasTrunk&&hadTrunk&&hasStride&&hadStride;
                if(airborne&&contactAt==bird.ObservationTime&&SameImpact(regions,solids,desired)){
                    pressure=contactEdge;Blocked=true;
                }else{
                    impactSolids=null;impactOutline=null;
                    displayed=Resolve(regions,desired,solids,airborne,airborne&&part<FlightPath.FootDescent,
                        out pressure,stride||flightHead,nextPose);
                }
                // Re-reading the same surface at the same instant must not
                // turn a constrained sample into evidence of free flight.
                if(Travelling&&contactAt==bird.ObservationTime&&solids.Contains(contactEdge))Blocked=true;
                if(airborne&&bird.ObservationTime>contactAt&&(!pressure.IsEmpty||!double.IsNegativeInfinity(contactAt))){
                    var free=homeFeet+(desired-deflection);
                    var correction=displayed-desired;
                    if(!pressure.IsEmpty){
                        contactAt=bird.ObservationTime;contactEdge=pressure;
                        impactOutline=Peer!=null&&Peer.Outline!=null&&Peer.IsBodyPart(pressure)?Peer.Outline:null;
                        impactSolids=impactOutline==null?null:solids;
                    }
                    else if(deflection.LengthSquared==0)ClearLoad();
                    horizontalLoad.Measure(bird.ObservationTime,part,free.X,deflection.X,correction.X);
                    verticalLoad.Measure(bird.ObservationTime,part,free.Y,deflection.Y,correction.Y);
                }
                Vector side;
                bool bearing=bird.Action!=Act.Ucuyor||LegProgress(bird)<=FlightPath.Push||LegProgress(bird)>=FlightPath.Contact;
                if(Blocked&&!Travelling&&!Abroad&&bird.Moving&&bearing&&AlongRail(regions,desired,solids,loaded,out side,stride)){
                    displayed=side;loadedRailX=homeFeet.X+side.X;
                }
                if(Blocked&&SettleGrip(bird,regions,solids,desired-deflection,flightHead)){
                    Blocked=false;ClearLoad();
                }
                if(Travelling||bird.Moving&&bird.Elapsed+bird.ObservedFraction>=bird.Duration-.05)gripShift=gripHeight=0;
            }
            if(contact!=null){
                // The solver only corrects the residual error after damping.
                // That error shrinks with the frame interval even if the body
                // is still pressed against the same surface.
                var load=ContactLoad(desired-displayed,deflection);
                contact.Observe(bird.ObservationTime,homeFeet+displayed,homeFeet+displayed+load,Blocked,LaunchBody().Height);
            }
            if(!Travelling&&!Abroad&&bird.Action==Act.Ucuyor&&
                (Blocked||Math.Round(displayed.X)!=0||Math.Round(displayed.Y)!=0))
                bird.Mind.Travel.Motor.Deflected(bird,LegProgress(bird));
            if(Travelling){
                Touchdown=!Blocked&&LegProgress(bird)>=FlightPath.Contact
                    &&(homeFeet+displayed-(HomeAnchor(bird.Target)+to)).Length<=2;
                if(outbound&&!Blocked&&LegProgress(bird)>FlightPath.Push&&(homeFeet+displayed-departure).Length>2)
                    NestReport.Airborne();
            }
            pendingSupportX=0;
            previous=home;previous.Offset(displayed);
            previousRounding=new Vector(Math.Round(displayed.X)-displayed.X,Math.Round(displayed.Y)-displayed.Y);
            previousParts=(Rect[])regions.Clone();
            for(int i=0;i<previousParts.Length;i++)if(!previousParts[i].IsEmpty)previousParts[i].Offset(displayed);
            hadTrunk=hasTrunk;
            hadStride=hasTrunk&&hasStride&&!Travelling&&!Abroad;
            hadFlightHead=hasTrunk&&hasStride&&Travelling;
            hadHeadEdges=hadFlightHead&&hasHeadEdges;
            if(hadHeadEdges)for(int j=0;j<headEdges.Length;j++){
                lastHeadEdges[j]=headEdges[j];
                lastHeadEdges[j].Offset(ObliqueShift(displayed));
            }
            if(hadStride||hadFlightHead)for(int i=0;i<strideParts.Length;i++){
                lastStride[i]=strideParts[i];
                if(!lastStride[i].IsEmpty)lastStride[i].Offset(displayed);
            }
            if(hadTrunk)for(int i=0;i<contactParts.Length;i++){
                lastContactParts[i]=contactParts[i];
                if(!lastContactParts[i].IsEmpty)lastContactParts[i].Offset(displayed);
            }
            hadTail=Travelling&&hasTail;
            hadMesh=hadTail&&hasMesh;
            if(hadMesh)for(int i=0;i<lastMesh.Length;i++)lastMesh[i]=tailMesh[i]+displayed;
            if(hadTail)for(int i=0;i<lastTail.Length;i++){
                lastTail[i]=tailPanels[i];lastTail[i].Offset(displayed);
            }
            // A launch collision spoils the time of the whole trip. The
            // subsequent landing can still provide an independent span
            // measurement, but only after the load actually releases.
            if(Blocked)timing=null;
            if(reachTrace!=null)reachTrace.Observe(part,home,homeFeet,parts,layoutScale,
                Blocked||!double.IsNegativeInfinity(contactAt)||deflection.LengthSquared>0);
            if(timing!=null)timing.Observe(homeFeet+displayed,HomeAnchor(bird.Target)+to,bird.ObservationTime,Touchdown);
            if(movingSupport!=null)ObserveShiftedTrace(HomeAnchor(bird.Target)+to,bird.ObservationTime,
                !double.IsNegativeInfinity(contactAt)||deflection.LengthSquared>0);
            // The timing observer rejects blocked flights. Keep a separate
            // measurement of the actual placement, even on those frames.
            if(Travelling){
                if(bird.Paused||parts==null||parts.Length!=BodyProjection.PartCount||parts[0].IsEmpty)
                    flightBend.Finish();
                else flightBend.Observe(new FlightBend.Sample(bird.ObservationTime,pathY,deflection.Y,
                    homeFeet.Y,displayed.Y,parts[0].Top+.5*parts[0].Height,goalY,Blocked,recovering));
            }
            SenseBalance(bird,balance,sameGrip);
            return displayed;
        }
        internal void Reset(){
            lastRailShift=null;shiftObstacles=null;
            crossingLift.Clear();
            LandBalance(false);
            ForgetWingSweep();
            previousRounding=new Vector();
            flightNeck.Clear();
            movingSupport=null;LastShiftedNear=null;LastRelativeApproach=null;
            flightBend.Begin(double.NaN);
            supportPhase=-1;direct=default(DirectApproach);gripClock=default(GripClock);
            turnTime=null;releaseRate=FlightPath.ReleaseRate;LaunchGrade=0;
            revisionVelocity=new Vector();
            hasTail=hadTail=hasMesh=hadMesh=hasTrunk=hadTrunk=hasStride=hadStride=hadFlightHead=hasHeadEdges=hadHeadEdges=false;
            ClearLoad();
            lastCurve=default(ToeCurve);
            observedWater=drinking=null;wetAt=double.NegativeInfinity;dishReach=null;measuredDishes=false;
            footTurn=-1;carriedTravel=new Vector3D();screenRight=screenUp=null;
            fromDepth=toDepth=0;
            NestReport=new NestObservation();
            loadedRailX=null;
            ResidentSight=null;
            EyeSupports=new PerchSight[0];
            peerMesh=verifiedMesh=null;verifiedPose=null;
            residentFolded=Rect.Empty;residentLeft=null;lastPartsAt=double.NegativeInfinity;wingTrace.Clear();
            layoutScale=launchScale=residentScale=0;pendingStandingPose=false;foldedInBranchUnits=Rect.Empty;foldedFacingLeft=null;
            projectedRise=worldHeightPerPixel=null;
            ContactSample=null;measuredSupport=default(BranchReport);pendingSupportX=0;
            supportSpring=default(SupportSpring);
            rail=null;localFixtures=null;gripShift=gripHeight=0;parts=previousParts=null;intended=null;Sights=new PerchSight[0];Nest=Peer=null;peerSamples.Clear();routeEffort=new RouteEffort();contact=null;timing=null;reachTrace=null;reach=null;supportSession=null;Seen=previous=homeBody=Rect.Empty;Abroad=Travelling=Blocked=recovering=Touchdown=false;restOffset=displayed=new Vector();Array.Clear(measured,0,measured.Length);
        }
    }
}
