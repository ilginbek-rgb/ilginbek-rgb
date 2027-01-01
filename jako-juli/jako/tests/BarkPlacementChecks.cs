using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void BarkPlacementChecks(){
            var b=Fresh();b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
            At(b,100);
            var motion=new BirdMotion();motion.Sample(b,b.ObservationTime,false);
            var rig=new Plumage();
            var eye=new Vector3D(0,Math.Sin(.36),Math.Cos(.36));
            var right=new Vector3D(.01,0,0);var up=Vector3D.CrossProduct(eye,right);
            var anchor=new Point(-1214,300);var offset=38*right+4*up;
            rig.Pose(b,motion,eye);
            var legA=(Model3DGroup)rig.Root.Children[1];var legB=(Model3DGroup)rig.Root.Children[2];
            Func<Matrix3D[]> read=()=>legA.Children.Concat(legB.Children).Select(part=>part.Transform.Value).ToArray();
            var original=read();
            var p=motion.Feet[0].Palm;var q=motion.Feet[1].Palm;
            var obstacle=new Rect(anchor+new Vector(47,-60),new Size(15,120));
            var blocked=new[]{obstacle};var open=new Rect[0];
            Func<Rect[],LegProjection> sample=boxes=>LegProjection.Create(motion,boxes,anchor,right,up);
            Check(rig.FitBark(motion,offset,sample(open),false)&&
                !rig.FitBark(motion,offset,sample(blocked),false)&&read().SequenceEqual(original),
                "İki bacağın erişim kontrolü tek başına eklemleri değiştirmiyor");
            if(sample(blocked).Read(rig,motion,new Vector(),offset).Legs!=2||
                rig.FitBark(motion,offset,sample(blocked))||!read().SequenceEqual(original))
                throw new Exception("One blocked foot must reject both changes");
            if(rig.FitBark(motion,new Vector3D(3,0,0),sample(open))||
                rig.FitBark(motion,new Vector3D(0,1,0),sample(open))||
                rig.FitBark(motion,offset,LegProjection.Create(motion,open,anchor,up,up))||
                !read().SequenceEqual(original))throw new Exception("Invalid grip altered the rig");
            var f=motion.Feet[1];
            f.Lift=.02;
            if(rig.FitBark(motion,offset,sample(open)))throw new Exception("Raised foot");
            f.Lift=0;f.RemoteWeight=1;
            if(rig.FitBark(motion,offset,sample(open)))throw new Exception("Foreign wood");
            f.RemoteWeight=0;
            var plan=sample(open);
            plan.Read(rig,motion,new Vector(),offset);
            if(!read().SequenceEqual(original)||!rig.FitBark(motion,offset,sample(open))||
                read().SequenceEqual(original)||motion.Feet[0].Palm!=p||motion.Feet[1].Palm!=q)
                throw new Exception("Skeleton fitting changed a motor sample");
            foreach(var leg in new[]{legA,legB}){
                var full=(Model3DGroup)rig.PhysicalPart(leg);
                for(int i=0;i<LegRig.Bones;i++){
                    var visible=(GeometryModel3D)leg.Children[i];var solid=(GeometryModel3D)full.Children[i];
                    if(visible.Geometry==null||visible.Geometry!=solid.Geometry||visible.Transform!=solid.Transform)
                        throw new Exception("Display and shared leg geometry diverged");
                }
            }
            var projected=sample(open);
            projected.Read(rig,motion,new Vector(38,-4),null);
            if(!plan.Clear||!projected.Clear||
                (plan.Bounds.TopLeft-projected.Bounds.TopLeft).Length>1e-8||
                (plan.Bounds.BottomRight-projected.Bounds.BottomRight).Length>1e-8)
                throw new Exception("Lost fitted leg projection");
            rig.Pose(b,motion,eye);
            var restored=read();
            for(int i=0;i<restored.Length;i++){
                foreach(var local in new[]{new Point3D(),new Point3D(0,1,0)})
                    if((restored[i].Transform(local)-original[i].Transform(local)).Length>1e-10)
                        throw new Exception("A subsequent unshifted pose retained the old joint position");
            }
            Check(true,"Sağ ayak engelliyken iki bacak da korunuyor. Ekran ve ortak sahne aynı eklemleri kullanıyor");
        }
        static Model3DGroup StandingRig(AviaryScene scene){
            var world=(Model3DGroup)((ModelVisual3D)scene.Children[0]).Content;
            return world.Children.OfType<Model3DGroup>().Single(group=>
                group.Children.OfType<Model3DGroup>().Count(p=>p.Children.Count==LegRig.Bones)==2);
        }
        static double StandingClawDepth(Model3DGroup rig){
            double depth=0;
            for(int i=0;i<2;i++){
                var leg=(Model3DGroup)rig.Children[i+1];
                for(int d=0;d<4;d++)for(int k=3;k<=4;k++){
                    var claw=(GeometryModel3D)leg.Children[2+5*d+k];
                    foreach(var vertex in ((MeshGeometry3D)claw.Geometry).Positions){
                        var p=rig.Transform.Transform(claw.Transform.Transform(vertex));
                        if(!(Math.Abs(p.X)<=PerchSurface.HalfLength))throw new Exception("Claw beyond wood");
                        depth=Math.Max(depth,-PerchSurface.RadialError(p));
                    }
                }
            }
            return depth;
        }
        static void VerifyBarkPose(AviaryScene scene,Model3DGroup rig){
            var shadows=FootShadows(scene);
            if(VisibleFootShadows(scene)!=2)throw new Exception("Missing shifted shadows");
            for(int i=0;i<2;i++){
                var leg=(Model3DGroup)rig.Children[i+1];
                var hip=rig.Children[0].Transform.Transform(FootPose.Hip(i));
                for(int k=0;k<2;k++){
                    var tr=leg.Children[k].Transform;
                    var start=tr.Transform(new Point3D());var end=tr.Transform(new Point3D(0,1,0));
                    if(!((start-hip).Length<1e-10&&Math.Abs((start-end).Length-FootPose.LegLink)<1e-10))
                        throw new Exception("Stretched leg or displaced joint");
                    hip=end;
                }
                var palm=rig.Transform.Transform(hip);
                var surface=PerchSurface.Surface(palm.X,0,.020);
                double centre=((MeshGeometry3D)shadows[i].Geometry).Positions.Average(p=>p.X);
                if(!((surface-palm).Length<1e-10&&Math.Abs(palm.X-centre)<.00101))
                    throw new Exception("Palm or shadow away from the corrected grip");
                for(int d=0;d<4;d++){
                    var p=leg.Children[2+d*5].Transform.Transform(new Point3D());
                    if(!((p-hip).Length<1e-10))throw new Exception("Toe disconnected");
                }
            }
        }
    }
}
