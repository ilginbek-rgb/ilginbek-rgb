using System;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Check the actual WPF triangles independently of the analytic
        // radius. Count transverse intersections, not coplanar contact.
        struct BarkFace {
            readonly Point3D a,b,c;
            readonly Rect3D box;
            internal BarkFace(Point3D[] points,int[] indices,int first){
                a=points[indices[first]];b=points[indices[first+1]];c=points[indices[first+2]];
                var bounds=new Rect3D(a,new Size3D());bounds.Union(b);bounds.Union(c);box=bounds;
            }
            internal double Start {get{return box.X;}}
            internal double End {get{return box.X+box.SizeX;}}
            bool Pierced(Point3D p,Point3D q){
                var u=b-a;var v=c-a;var d=q-p;
                var h=Vector3D.CrossProduct(d,v);
                double det=Vector3D.DotProduct(u,h);
                if(Math.Abs(det)<1e-16)return false;
                var offset=p-a;
                double x=Vector3D.DotProduct(offset,h)/det;
                if(x<0||x>1)return false;
                var w=Vector3D.CrossProduct(offset,u);
                double y=Vector3D.DotProduct(d,w)/det;
                if(y<0||x+y>1)return false;
                double t=Vector3D.DotProduct(v,w)/det;
                return t>0&&t<1;
            }
            internal bool Crosses(ref BarkFace other){
                if(!box.IntersectsWith(other.box))return false;
                return Pierced(other.a,other.b)||Pierced(other.b,other.c)||Pierced(other.c,other.a)||
                    other.Pierced(a,b)||other.Pierced(b,c)||other.Pierced(c,a);
            }
        }
        static BarkFace[] WoodFaces(){
            var log=(GeometryModel3D)new PerchFurniture().Root.Children[0];
            var mesh=(MeshGeometry3D)log.Geometry;
            var points=mesh.Positions.Select(p=>log.Transform.Transform(p)).ToArray();
            var indices=mesh.TriangleIndices.ToArray();
            var faces=new BarkFace[indices.Length/3];
            for(int i=0;i<faces.Length;i++){
                faces[i]=new BarkFace(points,indices,3*i);
                if(i>0&&(faces[i].Start<faces[i-1].Start||faces[i].End<faces[i-1].End))
                    throw new Exception("Unsorted branch mesh");
            }
            return faces;
        }
        static bool CrossesWood(BarkFace[] wood,Point3D[] points,int[] indices){
            for(int k=0;k<indices.Length;k+=3){
                var nail=new BarkFace(points,indices,k);
                int lo=0,hi=wood.Length;
                while(lo<hi){
                    int mid=lo+(hi-lo)/2;
                    if(wood[mid].End<nail.Start)lo=mid+1;else hi=mid;
                }
                for(int j=lo;j<wood.Length&&wood[j].Start<=nail.End;j++)
                    if(nail.Crosses(ref wood[j]))return true;
            }
            return false;
        }
        static void ClawFlexChecks(){
            var leg=new LegRig();
            var foot=new FootPose{X=.07,RemoteX=.07,RemoteRadius=.08,RemoteWeight=1,
                RemoteLeft=-2,RemoteRight=2};
            double separation=0,drift=0;
            int samples=0;
            foreach(bool right in new[]{false,true}){
                foot.RightSide=right;
                foot.RemoteSlope=right?.17:-.17;
                // Lift and release, then return. Views alternate while the
                // complete geometry stays registered to the toe centreline.
                for(int tick=-32;tick<=32;tick++){
                    foot.Grip=Math.Abs(tick)/32.0;
                    foot.Suspension=1-foot.Grip;foot.Lift=.13*foot.Suspension;
                    leg.Update(foot,foot.Palm+new Vector3D(.02,.21,.03),0,new Vector3D(0,.35,tick%2==0?.94:-.94));
                    for(int d=0;d<4;d++){
                        var a=(GeometryModel3D)leg.FullShape.Children[5+5*d];
                        var b=(GeometryModel3D)leg.FullShape.Children[6+5*d];
                        var baseRing=((MeshGeometry3D)a.Geometry).Positions;
                        var tipRing=((MeshGeometry3D)b.Geometry).Positions;
                        for(int j=0;j<=10;j++){
                            var p=a.Transform.Transform(baseRing[baseRing.Count-11+j]);
                            var q=b.Transform.Transform(tipRing[j]);
                            separation=Math.Max(separation,(p-q).Length);
                        }
                        var start=new Point3D();var end=new Point3D(0,1,0);
                        drift=Math.Max(drift,(a.Transform.Transform(start)-foot.Toe(d,FootPose.LastJoint)).Length);
                        drift=Math.Max(drift,(a.Transform.Transform(end)-foot.Toe(d,.94)).Length);
                        drift=Math.Max(drift,(b.Transform.Transform(start)-foot.Toe(d,.94)).Length);
                        drift=Math.Max(drift,(b.Transform.Transform(end)-foot.Toe(d,1)).Length);
                    }
                    samples++;
                }
            }
            Check(samples==130&&separation<1e-12&&drift<1e-12,
                "Eğimli dalda açılıp kapanan iki ayakta tırnak birleşimi ve eklem merkezleri korunuyor");
        }
        static void ClawProfileChecks(){
            var wood=WoodFaces();
            var mid=PerchSurface.Surface(0,0);
            var control=new[]{mid+new Vector3D(.003,.03,.004),mid+new Vector3D(.003,-.03,.004),
                mid+new Vector3D(.02,.03,.005)};
            if(!CrossesWood(wood,control,new[]{0,1,2}))throw new Exception("Missed control intersection");
            var leg=new LegRig();
            var f=new FootPose{Load=.5};
            int poses=0,crossed=0,inside=0;
            double seam=0;
            foreach(bool right in new[]{false,true})foreach(double grip in new[]{.86,.94,1.0})
            for(int tick=-59;tick<=59;tick++){
                f.RightSide=right;f.Grip=grip;f.X=tick*.0495;
                leg.Update(f,f.Palm+new Vector3D(0,.21,.03),0,new Vector3D());
                bool hit=false,inBark=false;
                for(int d=0;d<4;d++){
                    Point3D[] previous=null;
                    for(int k=3;k<=4;k++){
                        var part=(GeometryModel3D)leg.FullShape.Children[2+5*d+k];
                        var mesh=(MeshGeometry3D)part.Geometry;
                        var points=mesh.Positions.Select(p=>part.Transform.Transform(p)).ToArray();
                        if(previous!=null)for(int j=0;j<=10;j++)
                            seam=Math.Max(seam,(previous[previous.Length-11+j]-points[j]).Length);
                        previous=points;
                        if(points.Any(p=>!(Math.Abs(p.X)<=PerchSurface.HalfLength&&SensoryTrace.Finite(p.Y+p.Z))))
                            throw new Exception("Unsupported vertex");
                        if(points.Any(p=>PerchSurface.RadialError(p)<0))inBark=true;
                        if(CrossesWood(wood,points,mesh.TriangleIndices.ToArray()))hit=true;
                    }
                }
                if(hit)crossed++;
                if(inBark)inside++;
                poses++;
            }
            Console.WriteLine("    Claws {0} · seam {1:R} · pierced {2} · inside {3}",poses,seam,crossed,inside);
            Check(poses==714&&seam<1e-12,"Tırnak tabanı ve ucunun birleşiminde bütün köşeler aynı noktaya geliyor");
            Check(crossed==0&&inside==0,"714 sabit ayakta hem çizilen dal hem eğri yüzey ayrı ayrı denetleniyor");
            ClawFlexChecks();
        }
    }
}
