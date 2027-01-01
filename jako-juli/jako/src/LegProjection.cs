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
            // Side bits for a rectangle cleared at BOTH endpoints, but
            // crossed by this leg under straight translation of the pose.
            internal int Between;
            // Fraction of the displacement left after the last projected
            // overlap. Undefined if there was none or a leg still overlaps.
            internal double? ClearTail;
        }
        readonly Rect[] obstacles;
        readonly Vector3D right,down;
        readonly Point3D origin;
        readonly Point anchor;
        Point[] vertices=new Point[0];
        Point at;
        bool invalid;
        int hits;
        int[] byObstacle,swept;
        Vector travel;
        double lastExit;
        internal int Side;
        internal Rect Bounds {get;private set;}

        internal LegProjection(Rect[] obstacles,Point anchor,Point3D origin,Vector3D right,Vector3D up){
            this.obstacles=obstacles;this.anchor=at=anchor;this.origin=origin;
            this.right=right/right.LengthSquared;down=-up/up.LengthSquared;
            Bounds=Rect.Empty;
        }
        // Keep the part of the displacement for which the rectangle
        // extends strictly inside this moving edge. The inward normal
        // stays fixed because the entire triangle translates together.
        static bool Inside(Point a,Point b,Point other,Rect r,Vector v,ref double enter,ref double exit){
            var edge=b-a;
            double side=Vector.CrossProduct(edge,other-a);
            if(side==0)return false;
            if(side<0)edge=-edge;
            var corner=new Point(edge.Y>0?r.Left:r.Right,edge.X>0?r.Bottom:r.Top);
            double gap=Vector.CrossProduct(edge,corner-a);
            return NeighbourHabitat.OverTime(gap,gap-Vector.CrossProduct(edge,v),ref enter,ref exit);
        }
        internal static bool Sweep(Point a,Point b,Point c,Rect r,Vector v,out double enter,out double exit){
            enter=0;exit=1;
            if(!(r.Width>0&&r.Height>0)||!SensoryTrace.Finite(v.X+v.Y))return false;
            var box=new Rect(a,b);box.Union(c);
            return NeighbourHabitat.ClipContact(box,Rect.Offset(box,v),r,ref enter,ref exit)&&
                Inside(a,b,c,r,v,ref enter,ref exit)&&Inside(b,c,a,r,v,ref enter,ref exit)&&
                Inside(c,a,b,r,v,ref enter,ref exit);
        }
        internal static bool Covers(Point a,Point b,Point c,Rect r){
            double enter,exit;
            return Sweep(a,b,c,r,new Vector(),out enter,out exit);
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
            int bit=1<<Side;
            if(box.IsEmpty||byObstacle==null&&(hits&bit)!=0)return;
            var destination=swept==null?box:Rect.Offset(box,travel);
            for(int i=0;i<obstacles.Length;i++){
                var r=obstacles[i];
                bool endpoint=NeighbourHabitat.Penetrates(box,r)&&(byObstacle==null||(byObstacle[i]&bit)==0);
                double first=0,last=1;
                bool path=swept!=null&&NeighbourHabitat.ClipContact(box,destination,r,ref first,ref last)&&
                    ((swept[i]&bit)==0||last>lastExit);
                if(!endpoint&&!path)continue;
                var t=mesh.TriangleIndices;
                for(int j=0;(endpoint||path)&&j<t.Count;j+=3){
                    Point a=vertices[t[j]],b=vertices[t[j+1]],c=vertices[t[j+2]];
                    double enter,exit;
                    if(endpoint&&Covers(a,b,c,r)){
                        hits|=bit;
                        if(byObstacle==null)return;
                        byObstacle[i]|=bit;
                        endpoint=false;
                    }
                    if(path&&Sweep(a,b,c,r,travel,out enter,out exit)){
                        swept[i]|=bit;lastExit=Math.Max(lastExit,exit);
                        if(lastExit>=last)path=false;
                    }
                }
            }
        }
        internal View Read(Plumage rig,BirdMotion pose,Vector offset,Vector3D? fit){
            return Read(rig,pose,offset,fit,null,null,new Vector());
        }
        View Read(Plumage rig,BirdMotion pose,Vector offset,Vector3D? fit,
            int[] perBox,int[] along,Vector displacement){
            byObstacle=perBox;swept=along;travel=displacement;
            lastExit=0;
            Bounds=Rect.Empty;hits=0;at=anchor+offset;
            if(!rig.ReadLegs(this,pose,fit)||Bounds.IsEmpty)invalid=true;
            foreach(var r in obstacles)
                if(NeighbourHabitat.Penetrates(Bounds,r))return new View{Box=true,Legs=hits};
            return new View();
        }
        internal bool Clear {get{return !invalid&&!Bounds.IsEmpty&&hits==0;}}
        internal static LegProjection Create(BirdMotion pose,Rect[] obstacles,Point anchor,Vector3D right,Vector3D up){
            if(!(right.LengthSquared>0&&up.LengthSquared>0&&
                Math.Abs(Vector3D.DotProduct(right,up))<=1e-10*right.Length*up.Length))return null;
            foreach(var r in obstacles)
                if(!r.IsEmpty&&!SensoryTrace.Finite(r.Left+r.Right+r.Top+r.Bottom))return null;
            return new LegProjection(obstacles,anchor,PerchSurface.Surface(pose.X,0),right,up);
        }
        internal static Comparison? Compare(Plumage rig,BirdMotion pose,Rect[] obstacles,Point anchor,
            Vector3D right,Vector3D up,Vector held,Vector shown,Vector3D fit){
            var sample=Create(pose,obstacles,anchor,right,up);
            if(sample==null)return null;
            // The alternative is already in world space. A second screen
            // offset here would move its hips twice.
            var start=new int[obstacles.Length];var end=new int[obstacles.Length];var path=new int[obstacles.Length];
            var result=new Comparison{Held=sample.Read(rig,pose,held,null,start,path,shown-held)};
            double exit=sample.lastExit;
            result.Shown=sample.Read(rig,pose,shown,null,end,null,new Vector());
            result.OnWood=sample.Read(rig,pose,new Vector(),fit);
            // An endpoint hit against a different rectangle must not
            // suppress the crossing. No intermediate pose was observed.
            for(int i=0;i<path.Length;i++)result.Between|=path[i]&~(start[i]|end[i]);
            if(exit>0&&result.Shown.Legs==0)result.ClearTail=1-exit;
            return sample.invalid?(Comparison?)null:result;
        }
    }
}
