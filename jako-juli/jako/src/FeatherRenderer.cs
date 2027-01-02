using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // One world space and depth buffer for the bird, toes, perch and both bowls.
    public sealed class AviaryScene:Viewport3D
    {
        readonly PerchFurniture furniture=new PerchFurniture();
        readonly Plumage bird=new Plumage();
        readonly BirdMotion motion=new BirdMotion();
        readonly GazeMotion gaze=new GazeMotion();
        readonly CervicalMotor cervical=new CervicalMotor();
        readonly NeckContact pressure=new NeckContact();
        NeighbourHabitat neckPeer;
        Vector neckOffset;
        Vector3D neckView;
        bool neckConstrained;
        readonly OrthographicCamera lens=new OrthographicCamera();
        readonly Model3DGroup world=new Model3DGroup();
        readonly TranslateTransform3D localPosition=new TranslateTransform3D();
        readonly OrthographicCamera mobileLens=new OrthographicCamera();
        Viewport3D mobileView;
        Rect clippedView=Rect.Empty,clippedHome=Rect.Empty;
        bool wasLeft;
        Vector3D billDelta;
        double neckBaseError,poseAt=double.NaN;
        string poseOwner;
        Vector3D? unweighedPose;
        internal double VocalOpening;
        Rect[] parts;
        readonly Rect[] surfaces=new Rect[ContactSweep.Count];
        readonly double[] dishReach=new double[3*BodyProjection.PartCount];
        WaterRim opening;
        public AviaryScene(){
            AviaryGeometry.Light(world);
            bird.Root.Transform=localPosition;
            world.Children.Add(furniture.Root);world.Children.Add(bird.Root);
            Children.Add(new ModelVisual3D{Content=world});lens.NearPlaneDistance=.30;lens.FarPlaneDistance=23;Camera=lens;
            SetCamera(new Point3D(0,1.27,0),6.32,0,21);
        }
        public void SetCamera(Point3D target,double width,double azimuth,double elevation){
            parts=null;
            double a=azimuth*Math.PI/180,e=elevation*Math.PI/180;
            var offset=new Vector3D(Math.Sin(a)*Math.Cos(e),Math.Sin(e),Math.Cos(a)*Math.Cos(e))*10;
            lens.Position=target+offset;lens.LookDirection=-offset;lens.UpDirection=new Vector3D(0,1,0);lens.Width=width;
        }
        public void Pose(Bird s){Pose(s,null);}
        internal void Pose(Bird s,Action<Bird> place){
            neckPeer=null;
            if(s.Paused||s.Moving||s.Room.Travelling||s.Room.Peer==null||!s.Room.Peer.Measured)pressure.Clear();
            double t=s.ObservationTime;
            bool left=s.Moving?s.Mind.Travel.To(s.Target)<s.Mind.Travel.From(s.Station):s.Station==Place.Yemlik||s.Station!=Place.Suluk&&wasLeft;
            if(s.Room.Abroad&&!s.Moving)left=wasLeft;
            if(s.Action==Act.Izliyor&&s.Attention.SocialFocus.Peer(s))left=s.ScreenLeft;
            if(s.Room.Travelling)left=s.Room.GoingLeft(s);
            motion.Sample(s,t,left,VocalOpening,cervical);
            if(s.Action!=Act.Ucuyor){
                motion.Yaw=s.Room.SupportedYaw(motion.Yaw,motion.Progress,s.Moving);
                cervical.Body(motion,t);
            }
            var eye=-lens.LookDirection;eye.Normalize();
            s.Room.PlaceFeet(motion,Math.Sqrt(Math.Max(0,1-eye.Y*eye.Y)));
            wasLeft=left;gaze.Update(s,motion,t);
            s.Room.ShareShoulderLoad(s,motion);
            // The trunk can finish straightening before the head does.
            // Retain both landmarks across the same joint integration.
            var requested=FeedingPose.BodyTransform(motion);
            var requestedTip=requested.Transform(FeedingPose.LocalTip(motion));
            cervical.Head(motion,s);
            motion.FitRelease();
            var actual=FeedingPose.BodyTransform(motion);
            neckBaseError=(actual.Transform(FeedingPose.Neck)-requested.Transform(FeedingPose.Neck)).Length;
            billDelta=actual.Transform(FeedingPose.LocalTip(motion))-requestedTip;
            Func<Rect[],int,bool> fit=null;
            BodyProjection withdrawn=null;
            GeneralTransform3DTo2D camera=null;
            if(s.Action==Act.Ucuyor&&(motion.Spread>0||motion.Crossing)&&ActualWidth>0){
                var grip=Support(Place.Tunek);
                camera=((ModelVisual3D)Children[0]).TransformToAncestor(this);
                if(s.Room.Travelling&&s.Room.Peer!=null&&motion.Spread>0){
                    double leg=s.Room.LegProgress(s);
                    if(leg>.50&&leg<FlightPath.Contact)withdrawn=new BodyProjection(camera);
                }
                fit=s.Room.WingTest(s,GroundBelowFeet(),(grip-Support(Place.Suluk)).Length,grip,bird.TailTrial,
                    withdrawn==null?null:withdrawn.Parts);
            }
            bird.FitLegs(s,motion,camera,fit);
            Func<Rect[],int,bool> supported=null;
            if(camera==null&&!s.Moving&&s.Room.Peer!=null&&ActualWidth>0){
                var grip=Support(Place.Tunek);
                supported=s.Room.PlantedTail(s,GroundBelowFeet(),grip,(grip-Support(Place.Suluk)).Length);
            }
            bird.Pose(s,motion,eye,supported!=null);parts=null;
            opening=s.DrinkingAway&&s.Action==Act.Iciyor?s.Room.BowlOpening(motion):null;
            if(supported!=null){
                // Reuse the normal contact projection for a clear, unloaded
                // tail. Only a loaded fan needs the more costly angle search.
                bool clear=!bird.TailFlexed&&supported(ContactParts(),BodyProjection.Tail);
                if(clear)bird.FitTail(t,null,null);
                else{
                    bird.FitTail(t,((ModelVisual3D)Children[0]).TransformToAncestor(this),supported);
                    parts=null;
                }
            }
            if(camera!=null){
                if(motion.Crossing)bird.FitTail(t,camera,fit);
                // Do not learn free reach from a constrained silhouette.
                if(bird.TailFlexed||bird.LegsFlexed){
                    motion.FreeStroke=false;
                    s.Room.WingLimited(s.Room.LegProgress(s));
                }
                if(motion.Spread>0){
                    bird.FitWings(s,motion,camera,fit,withdrawn);
                    if(bird.FreeWings!=3)s.Room.WingLimited(s.Room.LegProgress(s));
                }
                if(motion.Crossing){
                    var grip=Support(Place.Tunek);
                    double give=s.Room.HeadCompression(s,ContactParts()[BodyProjection.Head],GroundBelowFeet(),
                        grip,(grip-Support(Place.Suluk)).Length);
                    if(give!=0){
                        bird.LoadNeck(ScreenShift(new Vector(give,0)),motion);
                        // Reproject the loaded mesh, including eyes, bill and touch surfaces.
                        parts=null;
                        motion.FreeStroke=false;
                        s.Room.WingLimited(s.Room.LegProgress(s));
                    }
                }
            }
            // Placement can load the neck, change support and translate the whole rig.
            // Commit one contact sample after all three transforms are final.
            bool fitted=false;
            unweighedPose=null;
            if(place!=null){
                place(s);
                var shift=new Vector3D(localPosition.OffsetX,localPosition.OffsetY,localPosition.OffsetZ);
                fitted=s.Room.FitHomeLegs(s,motion,shift,bird);
                if(fitted||s.Room.UncertainHomeLoad&&s.Room.MatchesHomePose(t,shift))
                    unweighedPose=shift;
                if(fitted)parts=null;
            }
            furniture.UpdatePlaced(s,motion,bird.SceneHook,localPosition.OffsetX,fitted);
            poseAt=t;poseOwner=s.Id;
        }
        internal Vector PlaceBody(Bird s,Rect home,HeadContour head){
            // Only this composition owns the posed legs. Never cache the
            // rig or use an earlier frame to certify a new contact.
            return s.Room.Position(s,home,head,motion,bird);
        }
        internal HeadContour FitHead(Bird s,Point origin,double scale,Point feet){
            neckPeer=null;
            Vector grip;
            var peer=s.Room.Peer;
            double pixelsPerUnit=scale*ActualWidth/lens.Width;
            if(peer==null||!peer.Measured||s.Moving||s.Paused||!(pixelsPerUnit>0)||!SensoryTrace.Finite(pixelsPerUnit)||
                !s.Room.StationaryGrip(feet,out grip)){pressure.Clear();return null;}
            var head=ContactParts()[BodyProjection.Head];
            if(head.IsEmpty){pressure.Clear();return null;}
            neckView=lens.LookDirection;
            var box=new Rect(origin+(Vector)head.TopLeft*scale+grip,origin+(Vector)head.BottomRight*scale+grip);
            bool near=pressure.Loaded;
            var barriers=s.Room.Abroad?peer.OccupiedBody:peer.RailBody;
            foreach(var region in barriers)if(NeighbourHabitat.Penetrates(box,region)){near=true;break;}
            if(!near){
                neckPeer=peer;neckOffset=new Vector();neckConstrained=false;
                return null;
            }
            var contour=new HeadContour(peer,origin,scale,barriers);
            bird.MeasureHead(((ModelVisual3D)Children[0]).TransformToAncestor(this),contour);
            var give=pressure.Fit(contour,grip,s.ObservationTime,pixelsPerUnit);
            if(!contour.Crown.Bounds.IsEmpty&&!contour.Beak.Bounds.IsEmpty){
                neckPeer=peer;neckOffset=give/pixelsPerUnit;neckConstrained=pressure.Constrained;
            }
            if(give.LengthSquared>0){
                bird.LoadNeck(ScreenShift(give/scale),motion);parts=null;
            }
            return contour;
        }
        internal void SenseFeathers(Bird s){
            // The projected layout may already have the new timestamp
            // while the mesh still belongs to the previous observation.
            if(poseAt!=s.ObservationTime||poseOwner!=s.Id){
                s.Attention.Soles.Clear();s.Attention.Neck.Clear();s.Attention.Bill.Clear();
                foreach(var joint in s.Attention.Hocks)joint.Clear();
                s.Attention.ReturningLoad.Interrupt();
                s.Attention.PadTouch.Clear();
                if(!s.Paused)s.Mind.Feathers.Contact.BeginTracking();
                return;
            }
            if(s.DrinkingAway)s.Room.WaterContact(s,motion);
            for(int i=0;i<2;i++){
                var joint=s.Attention.Hocks[i];
                if(s.Paused||!s.Vitals.Alive)joint.Clear();
                else joint.Observe(poseAt,bird.HockAngle(i));
            }
            if(s.Paused||!s.Vitals.Alive||s.Moving||s.Room.Travelling||s.Room.Abroad||
                neckPeer==null||s.Room.Peer!=neckPeer||neckView!=lens.LookDirection)s.Attention.Neck.Clear();
            else s.Attention.Neck.Observe(poseAt,neckPeer.Session,neckView,neckOffset,neckConstrained);
            var rendered=new Vector3D(localPosition.OffsetX,localPosition.OffsetY,localPosition.OffsetZ);
            if(!bird.LegsFlexed)s.Room.SenseHomeShift(s,motion,rendered,bird);
            s.Attention.Soles.Observe(s,motion);
            var shift=s.Room.RecentRailShift(poseAt);
            if(unweighedPose.HasValue||s.Room.UncertainHomeLoad||shift.HasValue&&shift.Value.At==poseAt){
                s.Attention.ReturningLoad.Interrupt();
                if(unweighedPose==rendered&&s.Room.MatchesHomePose(poseAt,rendered)&&
                    !s.Paused&&s.Vitals.Alive&&!s.Moving&&!motion.Crossing&&!bird.LegsFlexed&&
                    motion.Feet[0].RemoteWeight==0&&motion.Feet[1].RemoteWeight==0)
                    s.Attention.PadTouch.ObserveGeometry(poseAt,bird);
                else s.Attention.PadTouch.Clear();
            }else{
                s.Attention.ReturningLoad.Observe(poseAt,s.Attention.Hocks,s.Attention.Soles);
                if(s.Room.CanReachHome&&!motion.Crossing&&motion.Feet[0].RemoteWeight==0&&motion.Feet[1].RemoteWeight==0)
                    s.Attention.PadTouch.Observe(poseAt,bird,s.Attention.Soles);
                else s.Attention.PadTouch.Clear();
            }
            if(s.Paused||!s.Vitals.Alive||s.Room.Abroad||s.Room.Blocked||s.Room.Travelling)
                s.Attention.Bill.Clear();
            else{
                double? distance;BillContact contact;
                bool overlap=furniture.SampleBill(bird.Bill,bird.SceneSkull,out distance,out contact);
                s.Attention.Bill.Observe(s.ObservationTime,bird.SceneHook,furniture,s.Eaten,overlap,distance,contact,bird.Posture);
            }
            s.Room.FeelWings(s,motion.Spread,motion.FreeStroke?bird.FreeWings:0,motion.BodyLead,
                motion.WingPitch,motion.Yaw);
            if(!s.Paused)s.Mind.Feathers.Contact.Observe(s.ObservationTime,
                FeatherContact.At(bird.Hook,motion.Spread));
        }
        internal MeshFrame SampleSurfaces(SurfaceReader reader,EyePose pose,DateTime now){
            var sample=new MeshFrame(now);
            reader.Add(sample,furniture.Root,Matrix3D.Identity,2,false,null,furniture);
            var shift=Matrix3D.Identity;shift.Translate(pose.Shift);
            foreach(var child in bird.Root.Children)reader.Add(sample,bird.PhysicalPart(child),shift,1,false,bird,null);
            return sample;
        }
        internal EyePose ReadEyes(){
            var shift=new Vector3D(localPosition.OffsetX,localPosition.OffsetY,localPosition.OffsetZ);
            var sample=bird.Eyes(shift);sample.Shift=shift;
            // Delayed colour matching must refer to the same location on
            // the wood as the pads, even after the hips have shifted.
            if(!bird.LegsFlexed&&(!unweighedPose.HasValue||unweighedPose==shift)){
                if(motion.Feet[0].Lift==0&&motion.Feet[0].Grip>=.99)
                    sample.LeftPalm=unweighedPose.HasValue?bird.HomePalm(0):motion.Feet[0].Palm;
                if(motion.Feet[1].Lift==0&&motion.Feet[1].Grip>=.99)
                    sample.RightPalm=unweighedPose.HasValue?bird.HomePalm(1):motion.Feet[1].Palm;
            }
            var toward=-lens.LookDirection;toward.Normalize();
            var axis=Vector3D.CrossProduct(lens.UpDirection,toward);axis.Normalize();
            sample.SetProjection(axis,toward,PerchSurface.Surface(0,0));
            // Both the free-flight window and the stationary scene use the
            // home projection. The travel translation is already in Origin.
            if(ActualWidth>0&&PresentationSource.FromVisual(this)!=null){
                var pixel=((ModelVisual3D)Children[0]).TransformToAncestor(this).Transform(sample.Origin);
                sample.Desktop=PointToScreen(pixel);
                sample.PixelsPerUnit=(PointToScreen(new Point(ActualWidth,0))-PointToScreen(new Point())).Length/lens.Width;
            }
            return sample;
        }
        public Point VentOnScreen(){return ((ModelVisual3D)Children[0]).TransformToAncestor(this).Transform(bird.Vent);}
        internal Point3D? VentOnDesktop(EyePose pose){
            if(!(pose.PixelsPerUnit>0))return null;
            return pose.ToDesktop(bird.Vent+pose.Shift);
        }
        internal Viewport3D MobileView(){
            if(mobileView!=null)return mobileView;
            mobileView=new Viewport3D{Camera=mobileLens,Width=490,Height=268};
            var mobileWorld=new Model3DGroup();AviaryGeometry.Light(mobileWorld);
            mobileWorld.Children.Add(bird.Root);
            mobileView.Children.Add(new ModelVisual3D{Content=mobileWorld});return mobileView;
        }
        Vector3D ScreenShift(Vector offset){
            var forward=lens.LookDirection;forward.Normalize();
            var right=Vector3D.CrossProduct(forward,lens.UpDirection);right.Normalize();
            return (offset.X*right-offset.Y*Vector3D.CrossProduct(right,forward))*(lens.Width/ActualWidth);
        }
        internal void ComposeLocal(Vector offset){
            var shift=ScreenShift(offset);
            localPosition.OffsetX=shift.X;localPosition.OffsetY=shift.Y;localPosition.OffsetZ=shift.Z;
        }
        internal Point[] BranchProfile(){
            var projection=((ModelVisual3D)Children[0]).TransformToAncestor(this);
            var result=new Point[65];
            for(int i=0;i<result.Length;i++)
                result[i]=projection.Transform(PerchSurface.Surface(PerchSurface.HalfLength*(i/32.0-1),0));
            return result;
        }
        internal void ComposeMobile(Vector offset,Rect view){
            ComposeLocal(offset);
            var forward=lens.LookDirection;forward.Normalize();
            var right=Vector3D.CrossProduct(forward,lens.UpDirection);right.Normalize();
            var up=Vector3D.CrossProduct(right,forward);double units=lens.Width/ActualWidth;
            var centre=new Vector(view.X+(view.Width-ActualWidth)*.5,view.Y+(view.Height-ActualHeight)*.5);
            mobileLens.Position=lens.Position+(centre.X*right-centre.Y*up)*units;
            mobileLens.LookDirection=lens.LookDirection;mobileLens.UpDirection=lens.UpDirection;
            mobileLens.NearPlaneDistance=lens.NearPlaneDistance;mobileLens.FarPlaneDistance=lens.FarPlaneDistance;
            mobileLens.Width=view.Width*units;mobileView.Width=view.Width;mobileView.Height=view.Height;
            // Inside the resident viewport the bird and its perch always share
            // the original depth buffer. Only the part outside it needs a second surface.
            var home=new Rect(RenderSize);
            if(view==clippedView&&home==clippedHome)return;
            clippedView=view;clippedHome=home;
            var overlap=Rect.Intersect(home,view);
            if(overlap.IsEmpty||overlap.Width<=0||overlap.Height<=0){mobileView.Clip=null;return;}
            if(overlap==view){mobileView.Clip=Geometry.Empty;return;}
            overlap.Offset(-view.X,-view.Y);
            var clip=new GeometryGroup{FillRule=FillRule.EvenOdd};
            clip.Children.Add(new RectangleGeometry(new Rect(view.Size)));
            clip.Children.Add(new RectangleGeometry(overlap));clip.Freeze();mobileView.Clip=clip;
        }
        internal Point Support(Place station){
            double x=AviaryGeometry.WorldX(Life.X(station));
            return ((ModelVisual3D)Children[0]).TransformToAncestor(this).Transform(PerchSurface.Surface(x,0));
        }
        internal Point GroundBelowFeet(){
            return ((ModelVisual3D)Children[0]).TransformToAncestor(this).Transform(PerchSurface.Surface(motion.X,0));
        }
        internal Rect[] TailPanels {get{return bird.TailProjected?bird.TailPanels:null;}}
        internal void MeasureFlightLayout(RoomTravel room,Rect body,Point feet,Rect[] regions,double desktopScale){
            var forward=lens.LookDirection;forward.Normalize();
            double projectedRise=ActualWidth/lens.Width*Math.Sqrt(Math.Max(0,1-forward.Y*forward.Y));
            // A vertical lift and a translation in the image plane point
            // in different world directions when the camera is inclined.
            var up=ScreenShift(new Vector(0,-1))/desktopScale;
            var right=ScreenShift(new Vector(1,0))/desktopScale;
            // For a standing height sample only the vertical component
            // of bill motion matters. 'up' spans one desktop pixel.
            bool aligned=!bird.TailFlexed&&!bird.LegsFlexed&&neckBaseError*(ActualWidth/lens.Width)*desktopScale<=1&&
                Math.Abs(Vector3D.DotProduct(billDelta,up))<=up.LengthSquared;
            room.Layout(body,feet,regions,projectedRise*desktopScale,up.Y,aligned,right,up,parts==null?null:dishReach);
            if(parts!=null){
                var localFeet=GroundBelowFeet();
                room.LayoutTrunk(surfaces,localFeet,desktopScale);
                if(motion.Crossing&&bird.TailProjected)room.LayoutTail(bird.TailPanels,localFeet,desktopScale,bird.TailTrial.Vertices);
            }
            room.Rim=parts==null?null:opening;
        }
        internal Point BranchTip(bool right){
            var surface=PerchSurface.Surface((right?1:-1)*PerchSurface.HalfLength,0);
            return ((ModelVisual3D)Children[0]).TransformToAncestor(this).Transform(surface);
        }
        internal System.Drawing.Rectangle BowlRim(bool water,out double depth){
            double x=water?PerchFurniture.WaterX:PerchFurniture.FoodX;
            double y=PerchFurniture.Bottom+.209*PerchFurniture.Depth,radius=PerchFurniture.RimRadius;
            var projection=((ModelVisual3D)Children[0]).TransformToAncestor(this);
            var bounds=Rect.Empty;double lowest=Double.NegativeInfinity;
            for(int i=0;i<32;i++){
                double a=i*Math.PI/16;
                var vertex=new Point3D(x+radius*Math.Cos(a),y,PerchFurniture.DishZ+radius*Math.Sin(a));
                bounds.Union(PointToScreen(projection.Transform(vertex)));
                double baseRadius=.139*PerchFurniture.Width;
                var foot=new Point3D(x+baseRadius*Math.Cos(a),PerchFurniture.Bottom+.002*PerchFurniture.Depth,PerchFurniture.DishZ+baseRadius*Math.Sin(a));
                lowest=Math.Max(lowest,PointToScreen(projection.Transform(foot)).Y);
            }
            depth=Math.Max(0,lowest-(bounds.Top+.5*bounds.Height));
            return System.Drawing.Rectangle.FromLTRB((int)Math.Floor(bounds.Left),(int)Math.Floor(bounds.Top),(int)Math.Ceiling(bounds.Right),(int)Math.Ceiling(bounds.Bottom));
        }
        internal string VisiblePose {get{
            if(motion.Feet[0].Air>.35&&motion.Feet[1].Air>.35)return "airborne";
            if(motion.Spread>.28)return "wings-spread";
            if(motion.Dip>.35)return "head-down";
            if(motion.Feet[0].Lift>.024||motion.Feet[1].Lift>.024)return "stepping";
            if(Math.Abs(motion.HeadTurn)>55)return "head-turned-back";
            return "perched";
        }}
        internal Place ClosestStation(double targetX,Place current)
        {
            var view=((ModelVisual3D)Children[0]).TransformToAncestor(this);
            Place nearest=current;double best=Double.PositiveInfinity;
            foreach(Place station in Enum.GetValues(typeof(Place))){
                double x=AviaryGeometry.WorldX(Life.X(station));
                double projected=view.Transform(new Point3D(x,0,PerchSurface.CentreZ(x))).X;
                double distance=Math.Abs(targetX-projected)-(station==current?8:0);
                if(distance<best){best=distance;nearest=station;}
            }
            return nearest;
        }
        public Rect BirdBounds(){
            var bounds=Rect.Empty;foreach(var part in ContactParts())bounds.Union(part);return bounds;
        }
        internal Rect[] ContactParts(){
            return parts??(parts=bird.ContactParts(((ModelVisual3D)Children[0]).TransformToAncestor(this),surfaces,dishReach,opening));
        }
        internal Rect[] TouchParts(){
            ContactParts();return surfaces;
        }
        internal ContactSite ContactAt(Point point,bool mobile){
            var view=mobile?mobileView:this;
            if(view==null||!new Rect(view.RenderSize).Contains(point))return ContactSite.None;
            var hit=VisualTreeHelper.HitTest(view,point) as RayMeshGeometry3DHitTestResult;
            return hit==null?ContactSite.None:bird.SurfaceAt(hit);
        }
        // The orthographic projection fixes the length of a body unit in
        // the cursor plane. Bending the neck or lifting a wing changes the
        // hit surface, but not the scale of a measured stroke.
        internal double TouchSpan {get{return GreyMesh.Data.StandingHeight*ActualWidth/lens.Width;}}
        internal static double GapToParts(Rect[] parts,Point local){
            double gap=Double.PositiveInfinity;
            foreach(var part in parts){
                if(part.IsEmpty)continue;
                double dx=Math.Max(0,Math.Max(part.Left-local.X,local.X-part.Right));
                double dy=Math.Max(0,Math.Max(part.Top-local.Y,local.Y-part.Bottom));
                gap=Math.Min(gap,Math.Sqrt(dx*dx+dy*dy));
            }
            return gap;
        }
        internal void SensePointer(Bird state,Point cursor,Vector offset){
            var bounds=BirdBounds();
            if(bounds.IsEmpty||bounds.Height<1){state.Attention.Touch.Clear();return;}
            var parts=ContactParts();
            var local=PointFromScreen(cursor-offset);
            double gap=GapToParts(parts,local);
            bool mobile=!new Rect(RenderSize).Contains(PointFromScreen(cursor));
            var site=ContactSite.None;
            if(gap<=1){
                var view=mobile?mobileView:this;
                if(view!=null&&PresentationSource.FromVisual(view)!=null)
                    site=ContactAt(view.PointFromScreen(cursor),mobile);
            }
            double span=TouchSpan;
            // Derive a length without rounding two desktop positions to pixels.
            var source=PresentationSource.FromVisual(this);
            var toRoot=TransformToAncestor(source.RootVisual);
            var inRoot=toRoot.Transform(new Point(0,span))-toRoot.Transform(new Point());
            var size=source.CompositionTarget.TransformToDevice.Transform(inRoot).Length;
            var touch=state.Attention.Touch;
            double? originGap=null;
            if(site==ContactSite.None&&gap<.8*span&&touch.At!=Double.NegativeInfinity&&touch.PreviousPoint!=cursor)
                originGap=GapToParts(parts,PointFromScreen(touch.PreviousPoint-offset))/span;
            touch.Sample(cursor,size,gap/span,site,state.ObservationTime,originGap,TouchParts(),local);
        }
        internal Place? ContentsAt(Point point){
            var hit=VisualTreeHelper.HitTest(this,point) as RayMeshGeometry3DHitTestResult;
            return hit!=null&&furniture.IsContents(hit.ModelHit)?furniture.BowlFor(hit.ModelHit):null;
        }
        public Place? BowlAt(Point point){
            var hit=VisualTreeHelper.HitTest(this,point) as RayMeshGeometry3DHitTestResult;
            if(hit==null)return null;
            return furniture.BowlFor(hit.ModelHit);
        }
    }
}
