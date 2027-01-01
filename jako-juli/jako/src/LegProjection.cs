using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // One observer, one set of screen obstacles. An overlap is evidence
    // about a projection only. Neither depth nor pressure follows from it.
    internal sealed class LegProjection
    {
        internal struct View
        {
            internal bool Box;
            internal int Legs;
        }
        internal struct Comparison
        {
            internal View Held,Shown,OnWood;
        }
        readonly Rect[] obstacles;
        readonly Vector3D right,down;
        readonly Point3D origin;
        readonly Point anchor;
        Point[] vertices=new Point[0];
        Point at;
        bool invalid;
        int hits;
        internal int Side;
        internal Rect Bounds {get;private set;}

        internal LegProjection(Rect[] obstacles,Point anchor,Point3D origin,Vector3D right,Vector3D up){
            this.obstacles=obstacles;this.anchor=at=anchor;this.origin=origin;
            this.right=right/right.LengthSquared;down=-up/up.LengthSquared;
            Bounds=Rect.Empty;
        }
        // The rectangle axes and the normals of the three triangle edges
        // are sufficient. Require positive area, including at a cut corner.
        static bool Separated(Point a,Point b,Point other,Rect r){
            var edge=b-a;
            double side=Vector.CrossProduct(edge,other-a);
            if(side==0)return true;
            if(side<0)edge=-edge;
            var corner=new Point(edge.Y>0?r.Left:r.Right,edge.X>0?r.Bottom:r.Top);
            return Vector.CrossProduct(edge,corner-a)<=0;
        }
        internal static bool Covers(Point a,Point b,Point c,Rect r){
            return r.Width>0&&r.Height>0&&
                Math.Min(a.X,Math.Min(b.X,c.X))<r.Right&&Math.Max(a.X,Math.Max(b.X,c.X))>r.Left&&
                Math.Min(a.Y,Math.Min(b.Y,c.Y))<r.Bottom&&Math.Max(a.Y,Math.Max(b.Y,c.Y))>r.Top&&
                !Separated(a,b,c,r)&&!Separated(b,c,a,r)&&!Separated(c,a,b,r);
        }
        internal void Include(MeshGeometry3D mesh,Matrix3D matrix){
            if(invalid)return;
            if(vertices.Length<mesh.Positions.Count)vertices=new Point[mesh.Positions.Count];
            var box=Rect.Empty;int n=0;
            foreach(var p in mesh.Positions){
                var v=matrix.Transform(p)-origin;
                var pixel=at+new Vector(Vector3D.DotProduct(v,right),Vector3D.DotProduct(v,down));
                if(!SensoryTrace.Finite(pixel.X+pixel.Y)){invalid=true;return;}
                box.Union(pixel);vertices[n++]=pixel;
            }
            Bounds=Rect.Union(Bounds,box);
            if((hits&(1<<Side))!=0)return;
            foreach(var r in obstacles){
                if(!NeighbourHabitat.Penetrates(box,r))continue;
                var t=mesh.TriangleIndices;
                for(int j=0;j<t.Count;j+=3)
                    if(Covers(vertices[t[j]],vertices[t[j+1]],vertices[t[j+2]],r)){
                        hits|=1<<Side;return;
                    }
            }
        }
        internal View Read(Plumage rig,BirdMotion pose,Vector offset,Vector3D? fit){
            Bounds=Rect.Empty;hits=0;at=anchor+offset;
            if(!rig.ReadLegs(this,pose,fit)||Bounds.IsEmpty)invalid=true;
            foreach(var r in obstacles)
                if(NeighbourHabitat.Penetrates(Bounds,r))return new View{Box=true,Legs=hits};
            return new View();
        }
        internal static Comparison? Compare(Plumage rig,BirdMotion pose,Rect[] obstacles,Point anchor,
            Vector3D right,Vector3D up,Vector held,Vector shown,Vector3D fit){
            if(!(right.LengthSquared>0&&up.LengthSquared>0&&
                Math.Abs(Vector3D.DotProduct(right,up))<=1e-10*right.Length*up.Length))return null;
            foreach(var r in obstacles)
                if(!r.IsEmpty&&!SensoryTrace.Finite(r.Left+r.Right+r.Top+r.Bottom))return null;
            var sample=new LegProjection(obstacles,anchor,PerchSurface.Surface(pose.X,0),right,up);
            // The alternative is already in world space. A second screen
            // offset here would move its hips twice.
            var result=new Comparison{Held=sample.Read(rig,pose,held,null),
                Shown=sample.Read(rig,pose,shown,null),OnWood=sample.Read(rig,pose,new Vector(),fit)};
            return sample.invalid?(Comparison?)null:result;
        }
    }
}
