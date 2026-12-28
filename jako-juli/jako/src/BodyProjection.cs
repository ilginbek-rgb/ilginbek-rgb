using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // The camera is orthographic. Four projected basis points give the same affine
    // transform for every vertex, including when the visible bird has its own window.
    internal sealed class BodyProjection
    {
        readonly GeneralTransform3DTo2D camera;
        internal const int Head=1,Tail=2,LeftWing=3,RightWing=6,Feet=9,PartCount=10;
        internal static bool? FacingLeft(Rect[] parts,double minSeparation=0){
            if(parts==null||parts.Length!=PartCount)return null;
            var head=parts[Head];var tail=parts[Tail];
            if(head.IsEmpty||tail.IsEmpty)return null;
            double separation=.5*((head.Left-tail.Left)+(head.Right-tail.Right));
            // An end-on projection carries no left/right information.
            if(!SensoryTrace.Finite(separation)||separation==0||!SensoryTrace.Finite(minSeparation)||
                minSeparation<0||Math.Abs(separation)<minSeparation)return null;
            return separation<0;
        }
        internal static string PartName(int index){
            switch(index){
                case 0:return "body";
                case Head:return "head";
                case Tail:return "tail";
                case Feet:return "foot";
                default:
                    if(index>=LeftWing&&index<Feet)return "wing";
                    throw new ArgumentOutOfRangeException("index");
            }
        }
        internal readonly Rect[] Parts=new Rect[PartCount];
        // Track the eight support planes with comparisons in the vertex
        // loop. Materialise two rectangles per patch only once per pose.
        struct Envelope {
            bool set;
            double left,right,top,bottom,lowSum,highSum,lowDiff,highDiff;
            internal void Include(Point p){
                double x=p.X,y=p.Y,sum=x+y,diff=y-x;
                if(!set){
                    left=right=x;top=bottom=y;lowSum=highSum=sum;lowDiff=highDiff=diff;set=true;
                    return;
                }
                if(x<left)left=x;if(x>right)right=x;
                if(y<top)top=y;if(y>bottom)bottom=y;
                if(sum<lowSum)lowSum=sum;if(sum>highSum)highSum=sum;
                if(diff<lowDiff)lowDiff=diff;if(diff>highDiff)highDiff=diff;
            }
            internal void Copy(Rect[] result,int index){
                result[index]=set?new Rect(left,top,right-left,bottom-top):Rect.Empty;
                result[index+ContactSweep.Diagonal]=set?new Rect(lowSum,lowDiff,highSum-lowSum,highDiff-lowDiff):Rect.Empty;
            }
        }
        readonly Envelope[] touch;
        readonly double[] dishReach;
        internal WaterRim Rim;
        internal BodyProjection(GeneralTransform3DTo2D projection,bool tactile=false,double[] reach=null){
            camera=projection;for(int i=0;i<Parts.Length;i++)Parts[i]=Rect.Empty;
            if(tactile)touch=new Envelope[ContactSweep.Diagonal];
            dishReach=reach;
            if(reach!=null)for(int i=0;i<reach.Length;i++)reach[i]=double.NegativeInfinity;
        }
        internal void TouchBounds(Rect[] output){
            for(int i=0;i<touch.Length;i++)touch[i].Copy(output,i);
        }

        // Every triangle contributes all three of its vertices to its
        // patch, including triangles straddling a seam. The topology is
        // fixed, so the bit masks need only be computed once.
        internal static byte[] Patches(MeshGeometry3D mesh,int count,Func<int,int,int,int> classify){
            var mask=new byte[count];var indices=mesh.TriangleIndices;
            for(int i=0;i<indices.Count;i+=3){
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                byte patch=(byte)classify(a,b,c);
                mask[a]|=patch;mask[b]|=patch;mask[c]|=patch;
            }
            return mask;
        }
        internal struct Plane {
            readonly Point origin;
            readonly Vector x,y,z;
            internal Plane(GeneralTransform3DTo2D camera,Matrix3D matrix){
                origin=camera.Transform(matrix.Transform(new Point3D()));
                x=camera.Transform(matrix.Transform(new Point3D(1,0,0)))-origin;
                y=camera.Transform(matrix.Transform(new Point3D(0,1,0)))-origin;
                z=camera.Transform(matrix.Transform(new Point3D(0,0,1)))-origin;
            }
            internal Point Project(Point3D p){
                return new Point(origin.X+p.X*x.X+p.Y*y.X+p.Z*z.X,origin.Y+p.X*x.Y+p.Y*y.Y+p.Z*z.Y);
            }
        }
        // Check a possible opening without installing an intermediate
        // silhouette in the viewport or advancing the feather state.
        internal void Wing(FeatherWing wing,Matrix3D matrix,int first,double open){
            var plane=new Plane(camera,matrix);
            for(int i=0;i<wing.ContactBands.Length;i++)
                Parts[first+wing.ContactBands[i]].Union(plane.Project(wing.AtOpening(i,open)));
        }
        // A retracted hand and an extended tip can hit opposite sides of a
        // gap. Only build this finer sweep when none of the usual poses fit.
        internal sealed class WingSweep
        {
            internal const int Steps=256;
            sealed class Edge
            {
                // Fold.At is quadratic in opening and this camera is affine.
                // Three Bezier controls bound each vertex along a screen axis.
                // Keep the vertex winning at the centre of each interval and
                // pass contenders down only where they can still overtake it.
                struct Curve {
                    internal double A,C,B;
                    internal Curve(double a,double c,double b){A=a;C=c;B=b;}
                    internal double Middle {get{return .25*(A+2*C+B);}}
                    internal bool Covers(Curve other){return A>=other.A&&C>=other.C&&B>=other.B;}
                }
                readonly Curve[] winner=new Curve[Steps];
                readonly bool[] measured=new bool[Steps];
                internal void Reset(){Array.Clear(measured,0,Steps);}
                internal void Include(double a,double mid,double b){
                    Add(1,new Curve(a,2*mid-.5*(a+b),b));
                }
                void Add(int n,Curve p){
                    if(!measured[n]){winner[n]=p;measured[n]=true;return;}
                    var q=winner[n];
                    if(q.Covers(p))return;
                    if(p.Covers(q)){winner[n]=p;return;}
                    if(p.Middle>q.Middle){winner[n]=p;p=q;q=winner[n];}
                    if(n>=Steps/2)return;
                    // De Casteljau subdivision. The losing vertex can only
                    // matter if an outer control still exceeds the winner.
                    if(p.A>q.A||p.A+p.C>q.A+q.C)Add(n*2,new Curve(p.A,.5*(p.A+p.C),p.Middle));
                    if(p.B>q.B||p.B+p.C>q.B+q.C)Add(n*2+1,new Curve(p.Middle,.5*(p.B+p.C),p.B));
                }
                internal double At(int step){
                    // Steps is a power of two. A grid point ends at the
                    // midpoint of one node, with all ancestors still eligible.
                    double x=double.NegativeInfinity,t=(double)step/Steps;
                    for(int n=1;n<Steps&&measured[n];){
                        var p=winner[n];double u=1-t;
                        x=Math.Max(x,u*u*p.A+2*u*t*p.C+t*t*p.B);
                        if(t==.5)break;
                        if(t<.5){n*=2;t*=2;}
                        else{n=2*n+1;t=2*t-1;}
                    }
                    return x;
                }
            }
            readonly Edge[] edges=new Edge[12];
            internal WingSweep(){
                for(int i=0;i<edges.Length;i++)edges[i]=new Edge();
            }
            internal void Measure(GeneralTransform3DTo2D camera,FeatherWing wing,Matrix3D matrix,double opening){
                var plane=new Plane(camera,matrix);
                foreach(var edge in edges)edge.Reset();
                for(int i=0;i<wing.ContactBands.Length;i++){
                    var a=plane.Project(wing.AtOpening(i,0));
                    var mid=plane.Project(wing.AtOpening(i,.5*opening));
                    var b=plane.Project(wing.AtOpening(i,opening));
                    int k=4*wing.ContactBands[i];
                    edges[k].Include(-a.X,-mid.X,-b.X);
                    edges[k+1].Include(a.X,mid.X,b.X);
                    edges[k+2].Include(-a.Y,-mid.Y,-b.Y);
                    edges[k+3].Include(a.Y,mid.Y,b.Y);
                }
            }
            internal void Bands(Rect[] parts,int first,int step){
                for(int j=0;j<3;j++){
                    int k=4*j;
                    parts[first+j]=new Rect(new Point(-edges[k].At(step),-edges[k+2].At(step)),
                        new Point(edges[k+1].At(step),edges[k+3].At(step)));
                }
            }
        }
        internal void Add(MeshGeometry3D mesh,Matrix3D matrix,int part,byte[] bands=null,HeadContour contour=null,byte[] groups=null,
            int patch=0,byte[] patches=null){
            if(mesh==null||mesh.Positions.Count==0)return;
            var plane=new Plane(camera,matrix);
            // Orthographic overlap alone cannot put a feather inside a bowl.
            // Z-Y is linear, so its vertex maximum bounds every triangle.
            double dx=matrix.M13-matrix.M12,dy=matrix.M23-matrix.M22,dz=matrix.M33-matrix.M32;
            double offset=matrix.OffsetZ-matrix.OffsetY;
            int i=0;
            foreach(var p in mesh.Positions){
                int j=part+(bands==null?0:bands[i]);i++;
                var point=plane.Project(p);
                if(j>=0)Parts[j].Union(point);
                if(Rim!=null&&j>=0&&!Rim.Hit)Rim.Include(matrix.Transform(p));
                if(dishReach!=null&&j>=0){
                    double extent=p.X*dx+p.Y*dy+p.Z*dz+offset;
                    if(extent>dishReach[j])dishReach[j]=extent;
                    double lateral=p.X*matrix.M11+p.Y*matrix.M21+p.Z*matrix.M31+matrix.OffsetX;
                    if(extent-lateral>dishReach[PartCount+j])dishReach[PartCount+j]=extent-lateral;
                    if(extent+lateral>dishReach[2*PartCount+j])dishReach[2*PartCount+j]=extent+lateral;
                }
                if(touch!=null&&patch>0){
                    int mask=patches==null?1:patches[i-1];
                    if((mask&1)!=0)touch[patch].Include(point);
                    if((mask&2)!=0)touch[patch+1].Include(point);
                    if((mask&4)!=0)touch[patch+2].Include(point);
                }
                if(contour!=null)contour.Add(point,groups==null?(byte)2:groups[i-1]);
            }
        }
    }
}
