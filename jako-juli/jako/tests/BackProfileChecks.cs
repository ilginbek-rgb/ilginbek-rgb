using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Orthographic projection of the torso and folded wings. Sample
        // their dorsal outline along normals to the projected body axis.
        // The bill, plate, legs, head and separate tail do not enter the fit.
        sealed class BackProfile
        {
            const int Steps=20;
            readonly double[] top=new double[Steps+1];
            readonly Vector3D along,up;
            readonly double angle;
            readonly Point3D origin;
            internal BackProfile(Matrix3D body,double heading){
                origin=body.Transform(FeedingPose.Pelvis);
                var axis=body.Transform(FeedingPose.Neck)-origin;
                var screen=new Vector3D(Math.Sin(heading),0,Math.Cos(heading));
                var vertical=new Vector3D(0,1,0);
                double x=Vector3D.DotProduct(axis,screen),y=axis.Y;
                if(x<=0)throw new ArgumentException("Projected body axis must point right");
                angle=Math.Atan2(y,x);
                double k=Steps/(x*x+y*y);
                along=k*(x*screen+y*vertical);
                up=k*(x*vertical-y*screen);
                for(int i=0;i<top.Length;i++)top[i]=double.NegativeInfinity;
            }
            void Edge(double a,double h,double b,double v){
                if(a>b){double t=a;a=b;b=t;t=h;h=v;v=t;}
                int first=Math.Max(3,(int)Math.Ceiling(a)),last=Math.Min(17,(int)Math.Floor(b));
                for(int i=first;i<=last;i++){
                    double y=a==b?Math.Max(h,v):h+(v-h)*((i-a)/(b-a));
                    if(y>top[i])top[i]=y;
                }
            }
            internal void Add(Point3D[] points,int[] triangles){
                var x=new double[points.Length];var y=new double[points.Length];
                for(int i=0;i<points.Length;i++){
                    var delta=points[i]-origin;
                    x[i]=Vector3D.DotProduct(along,delta);y[i]=Vector3D.DotProduct(up,delta);
                }
                for(int i=0;i<triangles.Length;i+=3){
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    if(x[a]<3&&x[b]<3&&x[c]<3||x[a]>17&&x[b]>17&&x[c]>17)continue;
                    Edge(x[a],y[a],x[b],y[b]);Edge(x[b],y[b],x[c],y[c]);Edge(x[c],y[c],x[a],y[a]);
                }
            }
            internal double Degrees(int trim){
                double xy=0,xx=0;
                for(int i=trim;i<=Steps-trim;i++){
                    if(!SensoryTrace.Finite(top[i]))throw new Exception("Incomplete back profile");
                    double x=i-Steps/2;
                    xy+=x*top[i];xx+=x*x;
                }
                return (angle+Math.Atan2(xy,xx))*180/Math.PI;
            }
        }

        static double[][] BackProfileRows(){
            var rows=new List<double[]>();
            foreach(double amount in new[]{1.0,20,39})
            foreach(int onset in new[]{37,200,1193}){
                var b=Fresh();b.Action=Act.Yiyor;b.Station=b.Target=Place.Yemlik;b.Duration=26;
                b.Bowl=new double[]{amount,0,0,0};b.Meal=Food.Pelet;
                var m=new BirdMotion();var motor=new CervicalMotor();var gaze=new GazeMotion();
                var bird=new Plumage();
                var trunk=(Model3DGroup)bird.Root.Children[0];
                var patches=new List<MeshGeometry3D>();
                var faces=new List<int[]>();
                foreach(var child in trunk.Children){
                    var part=child as GeometryModel3D;
                    // The tail has its own moving transform. The three
                    // trunk meshes are already posed in torso coordinates.
                    if(part==null||bird.InsideHead(part)||part.Transform!=Transform3D.Identity)continue;
                    var patch=(MeshGeometry3D)part.Geometry;
                    patches.Add(patch);
                    var tri=new int[patch.TriangleIndices.Count];patch.TriangleIndices.CopyTo(tri,0);
                    faces.Add(tri);
                }
                if(patches.Count!=3)throw new Exception("Review torso layers");
                var eye=new Vector3D(0,0,1);
                int visits=0;bool last=false;
                double heading=0;
                for(int i=0;i<1600;i++){
                    var body=MealBody(b,m,motor,gaze,onset,i,100);
                    if(i==0)heading=Math.Atan2(PerchFurniture.FoodX-m.X,
                        PerchFurniture.DishZ-PerchSurface.CentreZ(m.X));
                    if(i%20!=0)continue;
                    bird.Pose(b,m,eye);
                    var tip=bird.SceneHook;
                    double x=tip.X-PerchFurniture.FoodX,z=tip.Z-PerchFurniture.DishZ;
                    const double opening=.245*PerchFurniture.Width;
                    bool inside=tip.Y<PerchFurniture.Bottom+.221*PerchFurniture.Depth&&x*x+z*z<opening*opening;
                    if(inside&&!last)visits++;
                    last=inside;
                    if(visits==0)continue;
                    if(!inside&&visits==4)break;
                    var axis=body.Transform(FeedingPose.Neck-FeedingPose.Pelvis);
                    var angle=180/Math.PI*Math.Atan2(axis.Y,Math.Sqrt(axis.X*axis.X+axis.Z*axis.Z));
                    var views=new BackProfile[3];
                    for(int j=0;j<3;j++)views[j]=new BackProfile(body,heading+(j-1)*Math.PI/6);
                    for(int part=0;part<patches.Count;part++){
                        var ps=patches[part].Positions;
                        var points=new Point3D[ps.Count];ps.CopyTo(points,0);
                        body.Transform(points);
                        foreach(var view in views)view.Add(points,faces[part]);
                    }
                    for(int j=0;j<3;j++)rows.Add(new[]{amount,onset,i*10,(j-1)*30,visits,inside?1:0,
                        angle,views[j].Degrees(3),views[j].Degrees(5)});
                }
                if(visits!=4||last)throw new Exception("Missing full visit");
            }
            return rows.ToArray();
        }
        static void BackProfileChecks(){
            // The dorsal edge is a straight line in the axis frame.
            // Vary pitch, translation and heading while retaining its slope.
            int tests=0;
            foreach(double pitch in new[]{-10.0,0,20,45})
            foreach(double yaw in new[]{-125.0,0,38})
            foreach(double slope in new[]{-.2,0,.2}){
                var motion=new BirdMotion{Yaw=yaw,Pitch=pitch,Height=.25,X=-1};
                var body=FeedingPose.BodyTransform(motion);
                var axis=FeedingPose.Neck-FeedingPose.Pelvis;
                var normal=new Vector3D(0,axis.Z,-axis.Y);
                var surface=new[]{FeedingPose.Pelvis-.5*normal,FeedingPose.Neck-.5*normal,
                    FeedingPose.Neck+(.5+slope)*normal,FeedingPose.Pelvis+.5*normal};
                body.Transform(surface);
                var line=new BackProfile(body,yaw*Math.PI/180);
                line.Add(surface,new[]{1,0,2,2,0,3});
                double known=(Math.Atan2(axis.Y,axis.Z)+Math.Atan(slope))*180/Math.PI-pitch;
                if(!Near(line.Degrees(3),known)||!Near(line.Degrees(5),known))
                    throw new Exception("Analytic outline");
                tests++;
            }
            Check(tests==36,"36 eğimli yüzeyde sırt çizgisinin iki farklı uzunluğu bilinen açıyı veriyor");
            var rows=BackProfileRows();var reference=BillInclinationRows();
            int sets=0;
            foreach(var r in reference){
                if(r[2]!=0)continue;
                for(int view=-30;view<=30;view+=30){
                    var inside=new List<double>();var between=new List<double>();
                    var low=new List<double>();var high=new List<double>();
                    double time=-1;int transitions=0;bool previous=false;
                    foreach(var sample in rows){
                        if(sample[0]!=r[0]||sample[1]!=r[1]||sample[3]!=view)continue;
                        bool on=sample[5]==1;
                        if(on!=previous)transitions++;
                        previous=on;
                        if(time>=0&&sample[2]-time!=200||!SensoryTrace.Finite(sample[7])||!SensoryTrace.Finite(sample[8]))
                            throw new Exception("Sampling interval");
                        time=sample[2];
                        (on?inside:between).Add(sample[6]);(on?low:high).Add(sample[7]);
                    }
                    if(transitions!=7||inside.Count!=r[3]||between.Count!=r[4]||
                        !Near(PostureMedian(inside),r[5])||!Near(PostureMedian(between),r[6]))
                        throw new Exception("Mismatched visits");
                    if(Near(PostureMedian(high)-PostureMedian(low),r[7]))
                        throw new Exception("Profile substituted by internal axis");
                    sets++;
                }
            }
            Check(sets==27,"Dokuz dizide üç bakış açısından gövde yüzeyi ve iç eksen aynı ziyaret ve aralarda ölçülüyor");
        }
    }
}
