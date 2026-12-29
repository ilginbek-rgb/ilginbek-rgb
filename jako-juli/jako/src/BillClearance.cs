using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // At fixed X and Z, how far would a rigid patch have to move up
    // to clear every food sheet from above? This is a geometric bound.
    // It does not choose a route, move the bird or infer pressure.
    internal static class BillClearance
    {
        const double Tie=2e-13;
        static double Det(Vector3D a,Vector3D b){return a.X*b.Z-a.Z*b.X;}
        static bool Unit(double x){return x>=-Tie&&x<=1+Tie;}
        // One projected vertex inside the opposite triangle. The sign
        // selects food over bill for both possible directions of the test.
        static void Corner(Point3D p,Point3D a,Vector3D u,Vector3D v,double area,double sign,ref double best){
            var w=p-a;
            double x=Det(w,v)/area,y=Det(u,w)/area;
            if(x>=-Tie&&y>=-Tie&&x+y<=1+Tie)
                best=Math.Max(best,sign*(x*u.Y+y*v.Y-w.Y));
        }
        static void Corners(BillFace p,BillFace f,double sign,ref double best){
            var u=f.B-f.A;var v=f.C-f.A;
            double area=Det(u,v);
            if(area==0)return;
            Corner(p.A,f.A,u,v,area,sign,ref best);
            Corner(p.B,f.A,u,v,area,sign,ref best);
            Corner(p.C,f.A,u,v,area,sign,ref best);
        }
        // Collinear projected edges can occur on vertical faces. Check
        // the ends of the common interval, including a vertical edge.
        static void Endpoint(Point3D p,Point3D a,Vector3D u,double sign,ref double best){
            var v=p-a;
            double span=u.X*u.X+u.Z*u.Z;
            double t=span==0?0:(v.X*u.X+v.Z*u.Z)/span;
            if(Unit(t)&&Math.Abs(v.X-t*u.X)<=Tie&&Math.Abs(v.Z-t*u.Z)<=Tie)
                best=Math.Max(best,sign*(t*u.Y-v.Y));
        }
        static void Pair(Point3D a,Point3D b,Point3D c,Point3D d,ref double best){
            var u=b-a;var v=d-c;var w=c-a;
            double cross=Det(u,v);
            if(cross==0){
                Endpoint(a,c,v,1,ref best);Endpoint(b,c,v,1,ref best);
                Endpoint(c,a,u,-1,ref best);Endpoint(d,a,u,-1,ref best);
                return;
            }
            double s=Det(w,v)/cross,t=Det(w,u)/cross;
            if(Unit(s)&&Unit(t))best=Math.Max(best,w.Y+t*v.Y-s*u.Y);
        }
        static void Edges(Point3D a,Point3D b,BillFace food,ref double best){
            Pair(a,b,food.A,food.B,ref best);
            Pair(a,b,food.B,food.C,ref best);
            Pair(a,b,food.C,food.A,ref best);
        }
        internal static bool Candidate(Rect3D bill,Rect3D food,double best){
            return !food.IsEmpty&&!bill.IsEmpty&&bill.Y+best<food.Y+food.SizeY&&
                bill.X<=food.X+food.SizeX+Tie&&food.X<=bill.X+bill.SizeX+Tie&&
                bill.Z<=food.Z+food.SizeZ+Tie&&food.Z<=bill.Z+bill.SizeZ+Tie;
        }
        // The height difference is affine over the common projection.
        // Its maximum occurs at a corner or a crossing of edges.
        internal static double Raise(BillFace bill,BillFace food,double best){
            if(!Candidate(bill.Bounds,food.Bounds,best))return best;
            if(!(Vector3D.CrossProduct(bill.B-bill.A,bill.C-bill.A).LengthSquared>1e-28&&
                Vector3D.CrossProduct(food.B-food.A,food.C-food.A).LengthSquared>1e-28))return best;
            Corners(bill,food,1,ref best);Corners(food,bill,-1,ref best);
            Edges(bill.A,bill.B,food,ref best);Edges(bill.B,bill.C,food,ref best);
            Edges(bill.C,bill.A,food,ref best);
            return best;
        }
    }

    // Scratch storage belongs to one scene. No per-triangle scene objects
    // and no copies of the meal retained when the amount changes.
    internal sealed class BillColumns
    {
        Point3D[] projected=new Point3D[0];
        double[] bottom=new double[0],left,right,front,back;
        int[] order=new int[0];
        internal Point3D[] Buffer(int size){
            if(projected.Length<size)projected=new Point3D[size];
            return projected;
        }
        internal void Order(BillPatch patch){
            if(order.Length!=patch.Count){
                int n=patch.Count;
                order=new int[n];bottom=new double[n];
                left=new double[n];right=new double[n];front=new double[n];back=new double[n];
            }
            for(int i=0;i<order.Length;i++){
                var b=patch.Face(i).Bounds;
                order[i]=i;bottom[i]=b.Y;
                left[i]=b.X-1e-12;right[i]=b.X+b.SizeX+1e-12;
                front[i]=b.Z-1e-12;back[i]=b.Z+b.SizeZ+1e-12;
            }
            Array.Sort(bottom,order);
        }
        internal double Test(BillPatch patch,BillFace food,double best){
            double top=food.Bounds.Y+food.Bounds.SizeY;
            double x=food.Bounds.X,z=food.Bounds.Z,x1=x+food.Bounds.SizeX,z1=z+food.Bounds.SizeZ;
            for(int j=0;j<order.Length&&bottom[j]+best<top;j++){
                int k=order[j];
                if(left[k]>x1||right[k]<x||front[k]>z1||back[k]<z)continue;
                best=BillClearance.Raise(patch.Face(k),food,best);
            }
            return best;
        }
    }

    internal sealed partial class BillSurface
    {
        internal double Clearance(BillPatch patch,Matrix3D pose,BillColumns columns,double best){
            var moved=columns.Buffer(points.Length);
            for(int i=0;i<points.Length;i++)moved[i]=pose.Transform(points[i]);
            for(int j=0;j<indices.Length;j+=3){
                var food=new BillFace(moved[indices[j]],moved[indices[j+1]],moved[indices[j+2]]);
                if(BillClearance.Candidate(patch.Bounds,food.Bounds,best))best=columns.Test(patch,food,best);
            }
            return best;
        }
    }

    sealed partial class PerchFurniture
    {
        readonly BillColumns columns=new BillColumns();
        internal double VerticalClearance(BillPatch patch,Matrix3D pose){
            // A patch completely below a sheet can have a positive
            // clearance even if there is no triangle intersection.
            if(food.Children.Count==0||!BillClearance.Candidate(patch.Envelope(pose),food.Bounds,0))return 0;
            var level=foodLevel.Value;level.Invert();pose.Append(level);
            patch.Place(pose);
            return PlacedClearance(patch);
        }
        // The intersection query already placed the patch into the food
        // group's local space. Reuse it before any other pose is sampled.
        internal bool SampleBill(BillPatch patch,Matrix3D pose,out double? distance){
            BillContact unused;
            return SampleBill(patch,pose,out distance,out unused);
        }
        internal bool SampleBill(BillPatch patch,Matrix3D pose,out double? distance,out BillContact contacts){
            bool overlap=BillOverlap(patch,pose,true,out contacts);
            distance=overlap?(double?)PlacedClearance(patch):null;
            return overlap;
        }
        double PlacedClearance(BillPatch patch){
            bool ready=false;
            double best=0;
            foreach(var part in food.Children){
                if(!BillClearance.Candidate(patch.Bounds,part.Bounds,best))continue;
                if(!ready){columns.Order(patch);ready=true;}
                var piece=part==bed?(GeometryModel3D)bed.Children[0]:(GeometryModel3D)part;
                var m=piece.Transform.Value;
                if(part==bed)m.Append(bedSize.Value);
                best=SurfaceOf(piece).Clearance(patch,m,columns,best);
            }
            return best;
        }
    }
}
