using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Tunek
{
    sealed class Plumage:AviaryGeometry
    {
        public readonly Model3DGroup Root=new Model3DGroup();
        readonly Model3DGroup body=new Model3DGroup(),head=new Model3DGroup(),wingSet=new Model3DGroup();
        readonly SkinPatch skin=new SkinPatch(),foldedWings=new SkinPatch(),jaw=new SkinPatch();
        readonly SkinPatch fixedBody=new SkinPatch(),fixedHead=new SkinPatch();
        readonly MatrixTransform3D torsoTransform=new MatrixTransform3D(),neckTransform=new MatrixTransform3D();
        readonly FeatherWing[] wings=new FeatherWing[2];
        readonly double[] extension={1,1};
        BodyProjection.WingSweep wingSweep;
        internal int FreeWings {get;private set;}
        double lastFlightFrame=double.NegativeInfinity;
        readonly LegRig[] legs=new LegRig[2];
        readonly Matrix3D[] fittedBones=new Matrix3D[2*LegRig.Bones];
        readonly LegCompliance legSpring=new LegCompliance();
        internal bool LegsFlexed {get{return legSpring.Left>0||legSpring.Right>0;}}
        readonly EyeRig[] eyes=new EyeRig[2];
        readonly TailFeathers rectrices=new TailFeathers();
        internal bool TailFlexed {get{return rectrices.Flexed;}}
        internal TailFeathers.Trial TailTrial {get{return rectrices.Load;}}
        internal Rect[] TailPanels {get{return rectrices.Panels;}}
        internal bool TailProjected {get{return rectrices.Projected;}}
        readonly NeckBend neckBend=new NeckBend();
        byte[] skullGroups;
        Matrix3D tailPose;
        readonly NapeTract nape;
        readonly GeometryModel3D[] loose=new GeometryModel3D[2];
        readonly Matrix3D[] releasePose=new Matrix3D[2];
        readonly double[] releaseTime=new double[2];
        bool wingsInMotion;
        readonly ScaleTransform3D morsel=new ScaleTransform3D();
        double lastGape=-1;
        internal readonly BillPatch Bill;
        public Plumage(){
            var d=GreyMesh.Data;
            for(int i=0;i<d.Faces.Length;i+=3){
                int f=d.Faces[i],g=d.Faces[i+1],h=d.Faces[i+2];
                if(d.TailMask[f]>.60&&d.TailMask[g]>.60&&d.TailMask[h]>.60&&
                    Math.Max(d.Position[f].Z,Math.Max(d.Position[g].Z,d.Position[h].Z))<-.49)continue;
                double a=SkinPatch.HeadWeight(d.Position[f]),b=SkinPatch.HeadWeight(d.Position[g]),c=SkinPatch.HeadWeight(d.Position[h]);
                SkinPatch patch;
                if(a==1&&b==1&&c==1){
                    patch=SkinPatch.JawWeight(d.Position[f])+SkinPatch.JawWeight(d.Position[g])+SkinPatch.JawWeight(d.Position[h])>0?jaw:fixedHead;
                }
                else if(a+b+c>0||SkinPatch.TailWeight(d.Position[f])+SkinPatch.TailWeight(d.Position[g])+SkinPatch.TailWeight(d.Position[h])>0||
                    SkinPatch.ContourWeight(d.Position[f])+SkinPatch.ContourWeight(d.Position[g])+SkinPatch.ContourWeight(d.Position[h])>0)patch=skin;
                else if(d.FlightOffset[f].LengthSquared+d.FlightOffset[g].LengthSquared+d.FlightOffset[h].LengthSquared>0)patch=foldedWings;
                else patch=fixedBody;
                patch.Add(f);patch.Add(g);patch.Add(h);
            }
            Bill=new BillPatch(fixedHead.Mesh,jaw.Mesh);
            body.Children.Add(Part(fixedBody.Mesh,d.Feather));head.Children.Add(Part(fixedHead.Mesh,d.Feather));
            head.Children.Add(new GeometryModel3D(jaw.Mesh,d.Feather){BackMaterial=d.Feather});
            body.Children.Add(new GeometryModel3D(skin.Mesh,d.Feather){BackMaterial=d.Feather});
            body.Children.Add(new GeometryModel3D(foldedWings.Mesh,d.Feather){BackMaterial=d.Feather});
            nape=new NapeTract(skin.Mesh);
            var pellet=Lathe(new double[,]{{0,-.8},{.67,-.7},{.90,-.32},{.85,.54},{.58,.78},{0,.8}},12);
            var held=new Transform3DGroup();held.Children.Add(morsel);held.Children.Add(new TranslateTransform3D(0,.892,.784));
            head.Children.Add(new GeometryModel3D(pellet,Texture("Pellets")){Transform=held});
            head.Transform=neckTransform;body.Children.Add(head);body.Transform=torsoTransform;Root.Children.Add(body);
            body.Children.Add(wingSet);body.Children.Add(rectrices.Model);
            for(int i=0;i<2;i++){
                wings[i]=new FeatherWing(i==0?-1:1);wingSet.Children.Add(wings[i].Model);
                eyes[i]=new EyeRig(i==0?-1:1);head.Children.Add(eyes[i].Root);
                legs[i]=new LegRig();Root.Children.Add(legs[i].Root);
            }
            // Draw the translucent feather tips after the opaque skull and wings.
            body.Children.Add(nape.Model);
        }
        internal EyePose Eyes(Vector3D shift){
            var skull=neckTransform.Matrix;skull.Append(torsoTransform.Matrix);skull.Translate(shift);
            return new EyePose(skull.Transform(eyes[0].PupilCentre),skull.Transform(eyes[1].PupilCentre),
                skull.Transform(V(0,1,0)),eyes[0].Elevation,eyes[0].Closure);
        }
        internal bool InsideHead(Model3D part){return part==head||part==nape.Model;}
        internal Model3D PhysicalPart(Model3D displayed){
            foreach(var leg in legs)if(displayed==leg.Root)return leg.FullShape;
            return displayed;
        }
        public Point3D Vent {get{return torsoTransform.Transform(P(0,.15,-.26));}}
        internal ContactSite SurfaceAt(RayMeshGeometry3DHitTestResult hit){
            var mesh=hit.MeshHit;
            if(mesh==jaw.Mesh)return ContactSite.Beak;
            if(mesh==fixedHead.Mesh){
                // Barycentric coordinates stay in the skull frame during a head turn.
                var positions=mesh.Positions;
                var p=(Vector3D)positions[hit.VertexIndex1]*hit.VertexWeight1
                    +(Vector3D)positions[hit.VertexIndex2]*hit.VertexWeight2
                    +(Vector3D)positions[hit.VertexIndex3]*hit.VertexWeight3;
                return HeadContour.Bill((Point3D)p)?ContactSite.Beak:ContactSite.Head;
            }
            if(mesh==nape.Model.Geometry)return ContactSite.Head;
            if(mesh==foldedWings.Mesh){
                // Resolve the contact in the bird's frame, even when it faces away.
                var points=mesh.Positions;
                double side=points[hit.VertexIndex1].X*hit.VertexWeight1
                    +points[hit.VertexIndex2].X*hit.VertexWeight2+points[hit.VertexIndex3].X*hit.VertexWeight3;
                return side<0?ContactSite.LeftWing:ContactSite.RightWing;
            }
            if(mesh==fixedBody.Mesh||mesh==skin.Mesh)return ContactSite.Body;
            if(mesh==rectrices.Model.Geometry)return ContactSite.Tail;
            for(int i=0;i<2;i++){
                if(eyes[i].Contains(mesh))return ContactSite.Head;
                if(mesh==wings[i].Model.Geometry)return i==0?ContactSite.LeftWing:ContactSite.RightWing;
                if(legs[i].Root.Children.Contains(hit.ModelHit))return ContactSite.Feet;
            }
            return ContactSite.None;
        }
        internal void MeasureHead(GeneralTransform3DTo2D camera,HeadContour contour){
            if(skullGroups==null)skullGroups=HeadContour.Groups(fixedHead.Mesh);
            var skull=neckTransform.Matrix;skull.Append(torsoTransform.Matrix);
            var projection=new BodyProjection(camera);
            projection.Add(fixedHead.Mesh,skull,BodyProjection.Head,null,contour,skullGroups);
            projection.Add(jaw.Mesh,skull,BodyProjection.Head,null,contour);
        }
        internal Point3D Hook {get{return neckTransform.Matrix.Transform(FeedingPose.Hook);}}
        // Same coordinate frame as the furniture, after any head correction.
        internal Point3D SceneHook {get{return Root.Transform.Transform(torsoTransform.Transform(Hook));}}
        internal BillPosture Posture {
            get{
                var body=torsoTransform.Matrix;
                body.Append(Root.Transform.Value);
                return new BillPosture(body,Hook);
            }
        }
        internal Matrix3D SceneSkull {
            get{
                var pose=neckTransform.Matrix;pose.Append(torsoTransform.Matrix);pose.Append(Root.Transform.Value);
                return pose;
            }
        }
        internal void PoseJaw(double gape){
            if(gape!=lastGape){
                var mandible=Matrix3D.Identity;mandible.RotateAt(new Quaternion(V(1,0,0),gape),P(0,1.04,.60));
                jaw.Flex(mandible,SkinPatch.JawWeight);lastGape=gape;
            }
        }
        internal void LoadNeck(Vector3D worldShift,BirdMotion m){
            var inverse=torsoTransform.Matrix;inverse.Invert();
            var headPose=neckTransform.Matrix;headPose.Translate(inverse.Transform(worldShift));
            neckTransform.Matrix=headPose;
            neckBend.Update(headPose);skin.Pose(neckBend,tailPose,m.Spread,neckBend.Mantle);
            nape.Pose(m.HeadTurn);
        }
        byte[] headSkin,foldedSkin,mobileSkin;
        readonly byte[][] featherSkin=new byte[2][];
        void TouchPatches(){
            if(headSkin!=null)return;
            // The skin mesh spans three independently moving regions.
            // Classify triangles on the undeformed model, once.
            mobileSkin=BodyProjection.Patches(skin.Mesh,skin.Mesh.Positions.Count,(a,b,c)=>{
                int group=skin.TouchRegion(a)|skin.TouchRegion(b)|skin.TouchRegion(c);
                return (group&1)!=0?1:(group&2)!=0?2:4;
            });
            var skull=fixedHead.Mesh.Positions;
            headSkin=BodyProjection.Patches(fixedHead.Mesh,skull.Count,
                (a,b,c)=>HeadContour.TouchSurfaces(skull[a],skull[b],skull[c]));
            foldedSkin=BodyProjection.Patches(foldedWings.Mesh,foldedWings.Mesh.Positions.Count,
                (a,b,c)=>foldedWings.WingSides(a)|foldedWings.WingSides(b)|foldedWings.WingSides(c));
            for(int i=0;i<2;i++){
                var bands=wings[i].ContactBands;
                // Give a crossing triangle to its middle span band.
                featherSkin[i]=BodyProjection.Patches((MeshGeometry3D)wings[i].Model.Geometry,bands.Length,
                    (a,b,c)=>1<<((bands[a]+bands[b]+bands[c]+1)/3));
            }
        }
        internal Rect[] ContactParts(GeneralTransform3DTo2D camera,Rect[] touch=null,double[] dishReach=null,WaterRim rim=null){
            if(touch!=null)TouchPatches();
            var projection=new BodyProjection(camera,touch!=null,dishReach){Rim=rim};var torso=torsoTransform.Matrix;
            var skull=neckTransform.Matrix;skull.Append(torso);
            projection.Add(fixedBody.Mesh,torso,0,patch:(int)ContactSite.Body);
            projection.Add(skin.Mesh,torso,0,patch:ContactSweep.BodyBands,patches:mobileSkin);
            projection.Add(foldedWings.Mesh,torso,0,patch:(int)ContactSite.LeftWing,patches:foldedSkin);
            projection.Add(fixedHead.Mesh,skull,BodyProjection.Head,patch:(int)ContactSite.Head,patches:headSkin);
            projection.Add(jaw.Mesh,skull,BodyProjection.Head,patch:ContactSweep.Jaw);
            var tail=rectrices.Model.Transform.Value;tail.Append(torso);
            projection.Add((MeshGeometry3D)rectrices.Model.Geometry,tail,BodyProjection.Tail,patch:(int)ContactSite.Tail);
            for(int i=0;i<2;i++){
                projection.Add((MeshGeometry3D)wings[i].Model.Geometry,torso,i==0?BodyProjection.LeftWing:BodyProjection.RightWing,
                    wings[i].ContactBands,patch:i==0?ContactSweep.LeftBands:ContactSweep.RightBands,patches:featherSkin[i]);
                foreach(GeometryModel3D bone in legs[i].FullShape.Children)
                    projection.Add((MeshGeometry3D)bone.Geometry,bone.Transform.Value,BodyProjection.Feet,
                        patch:i==0?(int)ContactSite.Feet:ContactSweep.OtherFoot);
            }
            // The nape and eyelids sense touch without enlarging the
            // collision envelope used by the flight solver.
            if(touch!=null){
                projection.Add((MeshGeometry3D)nape.Model.Geometry,torso,-1,patch:ContactSweep.Nape);
                foreach(var eye in eyes)eye.Touch(projection,skull);
                projection.TouchBounds(touch);
            }
            return projection.Parts;
        }
        internal void FitTail(double now,GeneralTransform3DTo2D camera,Func<Rect[],int,bool> fits){
            var tail=rectrices.Model.Transform.Value;tail.Append(torsoTransform.Matrix);
            rectrices.Fit(now,camera,tail,fits);
        }
        internal bool ReadLegs(LegProjection sample,BirdMotion m,Vector3D? fit){
            for(int i=0;i<2;i++){
                sample.Side=i;
                if(fit.HasValue){
                    var hip=torsoTransform.Matrix.Transform(FootPose.Hip(i))+fit.Value;
                    var f=BarkReach.OnBark(m.Feet[i],fit.Value.X);
                    if(f==null||!BarkReach.Fits(hip,f.Palm,m.Yaw))return false;
                    legs[i].Update(f,hip,m.Yaw,new Vector3D(),sample.Include);
                }else foreach(GeometryModel3D bone in legs[i].FullShape.Children)
                    sample.Include((MeshGeometry3D)bone.Geometry,bone.Transform.Value);
            }
            return true;
        }
        // Stage both articulated legs in world coordinates. Use exactly
        // the matrices tested against the obstacles for both visible and
        // full geometry. The bird root already supplies the translation.
        internal bool FitBark(BirdMotion pose,Vector3D shift,LegProjection projection,bool install=true){
            if(projection==null||LegsFlexed)return false;
            var reach=BarkReach.Estimate(pose,shift);
            if(!reach.HasValue||reach.Value.Opposed!=2)return false;
            int count=0;bool outside=true;
            Action<MeshGeometry3D,Matrix3D> stage=(mesh,world)=>{
                // Both sections of each nail must clear the actual finite
                // branch. Soft pads have their own compression model.
                if(LegRig.IsClaw(count%LegRig.Bones))foreach(var vertex in mesh.Positions){
                    var p=world.Transform(vertex);
                    if(!(Math.Abs(p.X)<=PerchSurface.HalfLength&&PerchSurface.RadialError(p)>=0)){
                        outside=false;break;
                    }
                }
                projection.Include(mesh,world);
                world.Translate(-shift);
                fittedBones[count++]=world;
            };
            for(int i=0;i<2;i++){
                var f=BarkReach.OnBark(pose.Feet[i],shift.X);
                if(f==null||Math.Abs(f.X)+FootPose.DigitSpan+FootPose.DigitRadius>PerchSurface.HalfLength)return false;
                var hip=torsoTransform.Matrix.Transform(FootPose.Hip(i))+shift;
                if(!BarkReach.Fits(hip,f.Palm,pose.Yaw))return false;
                projection.Side=i;
                legs[i].Update(f,hip,pose.Yaw,new Vector3D(),stage);
            }
            if(!outside||count!=fittedBones.Length||!projection.Clear)return false;
            if(install)for(int i=0;i<2;i++)legs[i].ApplyHome(fittedBones,i*LegRig.Bones);
            return true;
        }
        internal double? HockAngle(int side){return legs[side].Angle;}
        internal Point3D HomePalm(int side){return Root.Transform.Transform(legs[side].Palm);}
        internal void HomePads(double[] readings){
            var world=Root.Transform.Value;
            for(int i=0;i<2;i++)legs[i].HomePads(world,readings,i*GripMemory.Pads);
        }
        internal void FitLegs(Bird s,BirdMotion m,GeneralTransform3DTo2D camera,Func<Rect[],int,bool> fits){
            double free=m.Crossing?s.Room.FreeLegRange(s):0;
            if(free<=0||camera==null||m.Feet[0].Load>0||m.Feet[1].Load>0){
                legSpring.Reset();return;
            }
            // Project the uncompressed bones without installing an intermediate
            // pose. The final rig, not this estimate, goes to the contact solver.
            var trunk=FeedingPose.BodyTransform(m);
            var a=trunk.Transform(FootPose.Hip(0));var b=trunk.Transform(FootPose.Hip(1));
            double rise=camera.Transform(new Point3D()).Y-camera.Transform(new Point3D(0,1,0)).Y;
            Rect left=Rect.Empty,right=Rect.Empty;
            if(fits!=null&&rise>0){
                var test=new BodyProjection(camera);
                Action<MeshGeometry3D,Matrix3D> project=(mesh,matrix)=>test.Add(mesh,matrix,BodyProjection.Feet);
                legs[0].Update(m.Feet[0],a,m.Yaw,new Vector3D(),project);
                left=test.Parts[BodyProjection.Feet];test.Parts[BodyProjection.Feet]=Rect.Empty;
                legs[1].Update(m.Feet[1],b,m.Yaw,new Vector3D(),project);
                right=test.Parts[BodyProjection.Feet];
            }
            legSpring.Fit(s.ObservationTime,free,rise,a.Y-m.Feet[0].Palm.Y,b.Y-m.Feet[1].Palm.Y,left,right,fits);
            m.Feet[0].ReleaseShift.Y+=legSpring.Left;
            m.Feet[1].ReleaseShift.Y+=legSpring.Right;
        }
        internal void FitWings(Bird s,BirdMotion m,GeneralTransform3DTo2D camera,Func<Rect[],int,bool> fits,
            BodyProjection withdrawn=null){
            double t=s.ObservationTime,dt=0;
            if(SensoryTrace.Finite(t)&&t>lastFlightFrame){
                // A stale pose cannot supply extra extension time when the
                // render clock catches up. Limit the first displayed step
                // after a stall without locking a persistently slow display.
                if(!double.IsNegativeInfinity(lastFlightFrame))dt=Math.Min(.1,t-lastFlightFrame);
                lastFlightFrame=t;
            }
            for(int i=0;i<2;i++){
                int first=i==0?BodyProjection.LeftWing:BodyProjection.RightWing;
                var wing=wings[i];
                double available=Math.Min(s.Room.WingExtension(i),extension[i]+dt*3.5);
                if(fits==null){
                    if(available<1)wing.FitOpening(m.Spread*available);
                    extension[i]=available;if(available<1)FreeWings&=~(1<<i);
                    continue;
                }
                if(withdrawn!=null){
                    // Evaluate this pose's fully withdrawn hand without
                    // touching the mesh. If it cannot clear every obstacle,
                    // keep the entire original interval of candidate poses.
                    withdrawn.Wing(wing,torsoTransform.Matrix,first,0);
                    if(!fits(withdrawn.Parts,first))
                        for(int j=first;j<first+3;j++)withdrawn.Parts[j]=Rect.Empty;
                }
                Func<double,bool> test=value=>{
                    var projection=new BodyProjection(camera);
                    projection.Wing(wing,torsoTransform.Matrix,first,m.Spread*value);
                    return fits(projection.Parts,first);
                };
                if(!test(available)&&available>0){
                    double high=available,low=0;
                    // The folded hand lies behind the shoulder. It may hit
                    // one edge of a gap while the open hand hits the other.
                    // Check the previous reach again in today's geometry,
                    // then look inside the interval if neither limit fits.
                    bool found=extension[i]>0&&extension[i]<available&&test(extension[i]);
                    if(found)low=extension[i];
                    else if(test(0))found=true;
                    else for(int step=3;step>=1;step--){
                        double probe=available*step*.25;
                        if(test(probe)){low=probe;found=true;break;}
                        high=probe;
                    }
                    // Refine from a verified fit. If there is none, leave
                    // the folded geometry to the swept body solver.
                    if(found)for(int k=0;k<5;k++){
                        double mid=(high+low)*.5;
                        if(test(mid))low=mid;else high=mid;
                    }
                    else if(m.Spread>0){
                        // Failure at both ends does not rule out a free interval
                        // between them. Check the widest candidates first, within
                        // the same time and wrist limits as the original pose.
                        if(wingSweep==null)wingSweep=new BodyProjection.WingSweep();
                        wingSweep.Measure(camera,wing,torsoTransform.Matrix,m.Spread*available);
                        var bands=new BodyProjection(camera).Parts;
                        const int steps=BodyProjection.WingSweep.Steps;
                        for(int k=steps-1;k>0;k--){
                            if(k%(steps/4)==0)continue; // already checked at full precision
                            wingSweep.Bands(bands,first,k);
                            if(!fits(bands,first))continue;
                            double probe=available*k/steps;
                            // Only the full vertex projection may approve a pose.
                            if(!test(probe))continue;
                            low=probe;break;
                        }
                    }
                    available=low;
                }
                wing.FitOpening(m.Spread*available);
                extension[i]=available;
                if(available<1)FreeWings&=~(1<<i);
            }
        }
        public void Pose(Bird s,BirdMotion m,Vector3D eyeDirection,bool supportedTail=false){
            FreeWings=3;
            if(s.Action!=Act.Ucuyor){extension[0]=extension[1]=1;lastFlightFrame=double.NegativeInfinity;}
            var tilt=FeedingPose.HeadTransform(m);
            neckTransform.Matrix=tilt;
            foreach(var eye in eyes)eye.Pose(m.EyeX,m.EyeY,m.Blink,m.Pupil);
            var tailRotation=Matrix3D.Identity;tailRotation.RotateAt(new Quaternion(V(1,0,0),m.Tail),P(0,.15,-.38));
            tailPose=tailRotation;
            rectrices.Pose(m,tailRotation,supportedTail);
            // A supported tail uses this same time step for contact and
            // relaxation together, once the new torso pose is available.
            if(!supportedTail&&!m.Crossing&&rectrices.Flexed)rectrices.Fit(s.ObservationTime,null,tailRotation,null);
            neckBend.Load(m.FeatherLift,s.ObservationTime);
            neckBend.Update(tilt);skin.Pose(neckBend,tailRotation,m.Spread,neckBend.Mantle);
            nape.Pose(m.HeadTurn);
            if(m.Spread>0||wingsInMotion)foldedWings.Pose(neckBend,tailRotation,m.Spread,0);
            wingsInMotion=m.Spread>0;
            double time=s.ObservationTime;
            double size=m.Carry>0&&s.Action==Act.Yiyor&&(s.Bowl[(int)s.Meal]>0||s.Crop[(int)s.Meal]>.001)?.020*m.Carry:0;
            if(morsel.ScaleX!=size){morsel.ScaleX=size;morsel.ScaleY=size*.76;morsel.ScaleZ=size*.83;}
            PoseJaw(m.Gape);
            for(int i=0;i<wings.Length;i++){
                wings[i].Update(m,s.Mind.Feathers);
                if(wings[i].Released!=null){
                    if(loose[i]!=null)Root.Children.Remove(loose[i]);
                    loose[i]=wings[i].Released;releasePose[i]=torsoTransform.Matrix;releaseTime[i]=time;
                    Root.Children.Add(loose[i]);
                }
                if(loose[i]==null)continue;
                double age=time-releaseTime[i];
                if(age<0||age>5){Root.Children.Remove(loose[i]);loose[i]=null;continue;}
                var fall=releasePose[i];var box=loose[i].Geometry.Bounds;
                var centre=fall.Transform(P(box.X+.5*box.SizeX,box.Y+.5*box.SizeY,box.Z+.5*box.SizeZ));
                fall.RotateAt(new Quaternion(V(.32,.18,1),66*Math.Sin(age*5.2)),centre);
                fall.Translate(V((i==0?-1:1)*.12*Math.Sin(age*3.1),-.82*(age-(1-Math.Exp(-3*age))/3),.08*Math.Sin(age*2.7)));
                loose[i].Transform=new MatrixTransform3D(fall);
            }
            var tr=FeedingPose.BodyTransform(m);torsoTransform.Matrix=tr;
            for(int i=0;i<2;i++)legs[i].Update(m.Feet[i],tr.Transform(FootPose.Hip(i)),m.Yaw,eyeDirection);
        }
    }

    // Passive compression of the unloaded legs. Work back from the lowest
    // clear sole line, so a higher palm need not move with the lower one.
    // A leg cannot push the bird, carry weight or acquire a grip here.
    sealed class LegCompliance
    {
        internal double Left{get;private set;}
        internal double Right{get;private set;}
        const double Speed=FootPose.LegLink/.11,Relaxation=.08;
        double last=double.NegativeInfinity;
        readonly Rect[] bounds=new Rect[BodyProjection.PartCount];
        bool compressingLeft,compressingRight;
        internal void Reset(){compressingLeft=compressingRight=false;last=double.NegativeInfinity;Left=Right=0;}
        static double Limit(double gap,double range){
            return Math.Max(0,Math.Min(FootPose.LegLink*range,gap-FootPose.DigitRadius));
        }
        static double Relax(double value,double dt){
            if(dt<=0)return value;
            double next=Math.Max(value-Speed*dt,value*Math.Exp(-dt/Relaxation));
            return next<1e-5&&value<=Speed*dt?0:next;
        }
        internal void Fit(double now,double range,double rise,double gapA,double gapB,
            Rect a,Rect b,Func<Rect[],int,bool> fits){
            if(!SensoryTrace.Finite(now)||now<=last)return;
            double dt=SensoryTrace.Finite(last)?Math.Min(.05,now-last):0;
            bool recent=now-last<=Relaxation;
            bool priorA=recent&&compressingLeft,priorB=recent&&compressingRight;
            compressingLeft=compressingRight=false;last=now;
            double maxA=Math.Min(Left+Speed*dt,Limit(gapA,range));
            double maxB=Math.Min(Right+Speed*dt,Limit(gapB,range));
            Left=Math.Min(maxA,Relax(Left,dt));Right=Math.Min(maxB,Relax(Right,dt));
            if(dt==0||fits==null||a.IsEmpty||b.IsEmpty||!(rise>0))return;
            var both=Rect.Union(a,b);
            double low=Math.Max(a.Bottom-rise*maxA,b.Bottom-rise*maxB);
            double high=Math.Max(a.Bottom-rise*Left,b.Bottom-rise*Right);
            if(low>=high||low<=both.Top)return;
            const int feet=BodyProjection.Feet;
            bounds[feet]=new Rect(both.Left,both.Top,both.Width,high-both.Top);
            if(fits(bounds,feet))return;
            bounds[feet].Height=low-both.Top;
            bool saturated=!fits(bounds,feet);
            if(saturated){
                // If the moving surface outruns a joint already yielding to it,
                // keep as much flexion as that joint can physically supply.
                // A missing sample or a new leg cannot borrow this evidence.
                if(!priorA&&!priorB)return;
                // Check the proximal band for a side/upper obstruction. This
                // probe never becomes a pose. The full rig is still swept
                // against the surface and transmits any residual displacement.
                bounds[feet].Height=Math.Min(low-both.Top,rise*FootPose.DigitRadius);
                if(!fits(bounds,feet))return;
            }else for(int i=0;i<10;i++){
                double mid=(low+high)*.5;
                bounds[feet].Height=mid-both.Top;
                if(fits(bounds,feet))low=mid;else high=mid;
            }
            double nextA=Math.Min(maxA,(a.Bottom-low)/rise),nextB=Math.Min(maxB,(b.Bottom-low)/rise);
            if(nextA>Left&&(!saturated||priorA)){Left=nextA;compressingLeft=true;}
            if(nextB>Right&&(!saturated||priorB)){Right=nextB;compressingRight=true;}
        }
    }

    sealed class LegRig:AviaryGeometry
    {
        static readonly Material scales=Texture("Foot",.08),horn=ColorMaterial("#383634",.32),joints=Texture("Foot",.06);
        static readonly MeshGeometry3D shaft=Lathe(new double[,]{{.58,0},{.91,.08},{.84,.22},{.90,.26},{.77,.44},{.84,.48},{.72,.72},{.78,.76},{.59,.98},{.44,1}},12);
        // A single horn profile across two links. Radii are relative to
        // the last soft segment. The root starts at its final ring size.
        const double BendRadius=.28;
        static readonly MeshGeometry3D nailBase=Lathe(new double[,]{{.44,0},{.435,.15},{.405,.47},{.35,.80},{BendRadius,1}},10);
        static readonly MeshGeometry3D nailTip=Lathe(new double[,]{{BendRadius,0},{.25,.15},{.17,.47},{.07,.80},{.012,1}},10);
        public readonly Model3DGroup Root=new Model3DGroup();
        internal readonly Model3DGroup FullShape=new Model3DGroup();
        internal const int Bones=2+4*5;
        readonly MatrixTransform3D[] bones=new MatrixTransform3D[Bones];
        readonly MeshGeometry3D[] clipped=new MeshGeometry3D[Bones];
        readonly int[] lastCut=new int[Bones];
        internal static bool IsClaw(int i){return i>=2&&(i-2)%5>=3;}
        internal double? Angle {get{return HockAfferents.Angle(bones[0].Matrix,bones[1].Matrix);}}
        internal Point3D Palm {get{return bones[1].Transform(new Point3D(0,1,0));}}
        internal void HomePads(Matrix3D world,double[] readings,int offset){
            for(int d=0;d<4;d++)for(int k=0;k<3;k++){
                var middle=bones[2+5*d+k].Matrix.Transform(new Point3D(0,.5,0));
                readings[offset+3*d+k]=PadOnset.Depth(world.Transform(middle),k);
            }
        }
        public LegRig(){
            for(int i=0;i<bones.Length;i++){
                bool nail=IsClaw(i);bones[i]=new MatrixTransform3D();var mat=nail?horn:i<2?scales:joints;
                var mesh=!nail?shaft:(i-2)%5==3?nailBase:nailTip;
                var whole=new GeometryModel3D(mesh,mat){BackMaterial=mat,Transform=bones[i]};
                FullShape.Children.Add(whole);
                Root.Children.Add(new GeometryModel3D(whole.Geometry,mat){BackMaterial=mat,Transform=bones[i]});
            }
        }
        internal void ApplyHome(Matrix3D[] matrices,int first){
            // Both copies share their transforms. The local branch already
            // participates in the depth buffer, so it needs no clipping.
            for(int i=0;i<Bones;i++){
                bones[i].Matrix=matrices[first+i];
                var visible=(GeometryModel3D)Root.Children[i];
                var whole=((GeometryModel3D)FullShape.Children[i]).Geometry;
                if(visible.Geometry!=whole)visible.Geometry=whole;
            }
        }
        static Matrix3D BoneMatrix(Matrix3D prior,Point3D from,Point3D to,double radius){
            var cross=V(prior.M11,prior.M12,prior.M13);cross.Normalize();
            var oldAxis=Vector3D.CrossProduct(V(prior.M31,prior.M32,prior.M33),cross);oldAxis.Normalize();
            var along=to-from;
            var axis=along.LengthSquared>1e-20?along/along.Length:oldAxis;
            // Transport the transverse scale direction as the joint bends.
            // Choosing a new world axis at a fixed angle made the skin twist in one frame.
            double turn=1+Vector3D.DotProduct(oldAxis,axis);
            if(turn>1e-8)cross-=(oldAxis+axis)*(Vector3D.DotProduct(cross,axis)/turn);
            cross-=axis*Vector3D.DotProduct(cross,axis);cross.Normalize();
            var other=Vector3D.CrossProduct(cross,axis);cross*=radius;other*=radius;
            return new Matrix3D(cross.X,cross.Y,cross.Z,0,along.X,along.Y,along.Z,0,other.X,other.Y,other.Z,0,from.X,from.Y,from.Z,1);
        }
        // Keep the surviving rings in full-bone coordinates. Compressing a
        // complete nail into the visible span changes its taper at the wood.
        internal static MeshGeometry3D CutDigit(MeshGeometry3D whole,int sides,double cut,bool keepTip){
            int stride=sides+1,last=whole.Positions.Count/stride-1;
            int upper=1;
            while(upper<last&&whole.Positions[upper*stride].Y<cut)upper++;
            int lower=upper-1;
            double y0=whole.Positions[lower*stride].Y,y1=whole.Positions[upper*stride].Y;
            double mix=(cut-y0)/(y1-y0);
            int first=keepTip?(mix==1?upper+1:upper):0;
            int end=keepTip?last:(mix==0?lower-1:lower);
            int rows=end-first+1;
            return Grid(rows,sides,(r,c)=>{
                if(r==(keepTip?0:rows)){
                    var a=whole.Positions[lower*stride+c];var b=whole.Positions[upper*stride+c];
                    return a+(b-a)*mix;
                }
                return whole.Positions[(first+r-(keepTip?1:0))*stride+c];
            },(r,c)=>{
                if(r==(keepTip?0:rows)){
                    var a=whole.TextureCoordinates[lower*stride+c];var b=whole.TextureCoordinates[upper*stride+c];
                    return a+(b-a)*mix;
                }
                return whole.TextureCoordinates[(first+r-(keepTip?1:0))*stride+c];
            });
        }
        const int Divisions=512;
        static int VisibleEdge(Point3D start,Vector3D span,BranchView branch,int hidden,int visible){
            while(Math.Abs(hidden-visible)>1){
                int middle=(hidden+visible)/2;
                if(branch.Hides(start+span*((double)middle/Divisions)))hidden=middle;else visible=middle;
            }
            return visible;
        }
        static MeshGeometry3D CutEnds(MeshGeometry3D whole,int prefix,int suffix){
            int sides=whole==shaft?12:10;
            var start=prefix==0?null:CutDigit(whole,sides,(double)prefix/Divisions,false);
            var end=suffix==Divisions?null:CutDigit(whole,sides,(double)suffix/Divisions,true);
            if(start==null)return end;
            if(end==null)return start;
            var mesh=start.Clone();int offset=mesh.Positions.Count;
            foreach(var p in end.Positions)mesh.Positions.Add(p);
            foreach(var uv in end.TextureCoordinates)mesh.TextureCoordinates.Add(uv);
            foreach(int index in end.TriangleIndices)mesh.TriangleIndices.Add(index+offset);
            mesh.Freeze();return mesh;
        }
        void SetSegment(int i,Point3D a,Point3D b,double radius,BranchView branch,Action<MeshGeometry3D,Matrix3D> test){
            PlaceSegment(i,a,b,BoneMatrix(bones[i].Matrix,a,b,radius),branch,test);
        }
        void SetClaw(int i,Point3D root,Point3D bend,Point3D tip,BranchView branch,Action<MeshGeometry3D,Matrix3D> test){
            // The common ring lies in the plane bisecting the bend. Carry
            // one transverse frame so its vertices coincide even during a
            // turn. Only the longitudinal columns follow the two axes.
            var a=bend-root;var b=tip-bend;
            var normal=a+b;
            if(a.LengthSquared>1e-20&&b.LengthSquared>1e-20){
                var sum=a/a.Length+b/b.Length;
                if(sum.LengthSquared>1e-16)normal=sum;
            }
            var frame=BoneMatrix(bones[i].Matrix,root,root+normal,FootPose.EndRadius);
            frame.M21=a.X;frame.M22=a.Y;frame.M23=a.Z;
            PlaceSegment(i,root,bend,frame,branch,test);
            frame.OffsetX=bend.X;frame.OffsetY=bend.Y;frame.OffsetZ=bend.Z;
            frame.M21=b.X;frame.M22=b.Y;frame.M23=b.Z;
            PlaceSegment(i+1,bend,tip,frame,branch,test);
        }
        void PlaceSegment(int i,Point3D a,Point3D b,Matrix3D matrix,BranchView branch,Action<MeshGeometry3D,Matrix3D> test){
            // The desktop and the other perch render in separate windows.
            // Clip only the desktop copy. Each eye resolves its own depth
            // against the full leg, which also supplies physical contact.
            if(test!=null){
                test((MeshGeometry3D)((GeometryModel3D)FullShape.Children[i]).Geometry,matrix);
                return;
            }
            bones[i].Matrix=matrix;
            bool hiddenA=branch.Hides(a),hiddenB=branch.Hides(b);
            var model=(GeometryModel3D)Root.Children[i];
            if(hiddenA&&hiddenB){model.Geometry=null;return;}
            var whole=(MeshGeometry3D)((GeometryModel3D)FullShape.Children[i]).Geometry;
            var span=b-a;
            int hidden=hiddenA?0:hiddenB?Divisions:branch.HiddenInterior(a,span,Divisions);
            if(hidden<0){
                if(model.Geometry!=whole)model.Geometry=whole;
                return;
            }
            int prefix=hiddenA?0:VisibleEdge(a,span,branch,hidden,0);
            int suffix=hiddenB?Divisions:VisibleEdge(a,span,branch,hidden,Divisions);
            int cut=1+prefix*(Divisions+1)+suffix;
            if(lastCut[i]!=cut){
                clipped[i]=CutEnds(whole,prefix,suffix);
                lastCut[i]=cut;
            }
            if(model.Geometry!=clipped[i])model.Geometry=clipped[i];
        }
        internal static Point3D Hock(Point3D hip,Point3D palm,double yaw){
            const double link=FootPose.LegLink;
            var span=palm-hip;double distance=span.Length;
            var middle=hip+.5*span;
            if(distance>=2*link)return middle;
            double rad=yaw*Math.PI/180;var fold=V(-Math.Sin(rad),0,-Math.Cos(rad));
            if(distance>0){
                var axis=span/distance;
                var horizontal=V(axis.X,0,axis.Z);double run=horizontal.Length;
                if(run>1e-12){
                    // Rotate the resting fold with the hip-to-foot line. A
                    // projection onto that line would flip at a horizontal leg.
                    horizontal/=run;
                    double along=Vector3D.DotProduct(fold,horizontal);
                    fold+=along*(V(0,run,0)-(1+axis.Y)*horizontal);
                }else if(axis.Y>0)fold=-fold;
            }
            return middle+fold*Math.Sqrt((link-distance*.5)*(link+distance*.5));
        }
        public void Update(FootPose f,Point3D hip,double yaw,Vector3D eye,Action<MeshGeometry3D,Matrix3D> test=null){
            var palm=f.Palm;
            var hock=Hock(hip,palm,yaw);
            var branch=f.ProjectBranch(eye);
            SetSegment(0,hip,hock,.047,branch,test);SetSegment(1,hock,palm,.035,branch,test);
            for(int digit=0;digit<4;digit++){
                int j=2+digit*5;
                Point3D a=palm,b=f.Toe(digit,FootPose.FirstJoint),c=f.Toe(digit,FootPose.SecondJoint),
                    d=f.Toe(digit,FootPose.LastJoint),e=f.Toe(digit,.94),tip=f.Toe(digit,1);
                SetSegment(j,a,b,FootPose.DigitRadius,branch,test);SetSegment(j+1,b,c,FootPose.MiddleRadius,branch,test);
                SetSegment(j+2,c,d,FootPose.EndRadius,branch,test);
                SetClaw(j+3,d,e,tip,branch,test);
            }
        }
    }
}
