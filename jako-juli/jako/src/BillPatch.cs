using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // One static sample, independent of the path taken by the hook.
    // These are open sheets. There is deliberately no "inside" test.
    internal struct BillFace
    {
        internal readonly Point3D A,B,C;
        internal readonly Rect3D Bounds;
        internal BillFace(Point3D a,Point3D b,Point3D c){
            A=a;B=b;C=c;
            var box=Rect3D.Empty;box.Union(a);box.Union(b);box.Union(c);Bounds=box;
        }
        internal static bool Near(Rect3D a,Rect3D b){
            const double e=1e-12;
            return !a.IsEmpty&&!b.IsEmpty&&a.X<=b.X+b.SizeX+e&&b.X<=a.X+a.SizeX+e&&
                a.Y<=b.Y+b.SizeY+e&&b.Y<=a.Y+a.SizeY+e&&
                a.Z<=b.Z+b.SizeZ+e&&b.Z<=a.Z+a.SizeZ+e;
        }
        // Project both triples from the same origin. A zero axis cannot
        // separate them. The small allowance only resolves rounding ties.
        bool Apart(Vector3D axis,ref BillFace other){
            double x=Vector3D.DotProduct(axis,B-A),y=Vector3D.DotProduct(axis,C-A);
            double p=Vector3D.DotProduct(axis,other.A-A),q=Vector3D.DotProduct(axis,other.B-A),
                r=Vector3D.DotProduct(axis,other.C-A);
            double gap=Math.Max(Math.Min(0,Math.Min(x,y))-Math.Max(p,Math.Max(q,r)),
                Math.Min(p,Math.Min(q,r))-Math.Max(0,Math.Max(x,y)));
            return gap>0&&gap>2e-14*axis.Length;
        }
        bool Edges(Vector3D edge,ref BillFace other){
            return Apart(Vector3D.CrossProduct(edge,other.B-other.A),ref other)||
                Apart(Vector3D.CrossProduct(edge,other.C-other.B),ref other)||
                Apart(Vector3D.CrossProduct(edge,other.A-other.C),ref other);
        }
        bool Flat(Vector3D normal,ref BillFace other){
            return Apart(Vector3D.CrossProduct(normal,B-A),ref other)||
                Apart(Vector3D.CrossProduct(normal,C-B),ref other)||
                Apart(Vector3D.CrossProduct(normal,A-C),ref other);
        }
        internal bool Meets(BillFace other){
            if(!Near(Bounds,other.Bounds))return false;
            var n=Vector3D.CrossProduct(B-A,C-A);
            var m=Vector3D.CrossProduct(other.B-other.A,other.C-other.A);
            if(!(n.LengthSquared>1e-28&&m.LengthSquared>1e-28))return false;
            if(Apart(n,ref other)||Apart(m,ref other)||Edges(B-A,ref other)||
                Edges(C-B,ref other)||Edges(A-C,ref other))return false;
            // Edge pairs alone cannot separate disjoint coplanar faces.
            var self=this;
            return !Flat(n,ref other)&&!other.Flat(m,ref self);
        }
    }

    // Render groups, not anatomical labels. A bulk bed is one surface,
    // never a single identifiable morsel. Piece slots are one-based and
    // have meaning only within the same furniture and fill generation.
    [Flags]
    internal enum BillParts { None=0, Fixed=1, Flexible=2, Both=3 }

    // The bowl draws at most 168 weighted slots plus one rounding
    // increment per food group. If that layout ever outgrows this set,
    // withhold the continuity estimate rather than alias two pieces.
    internal struct BillPieces
    {
        ulong first,second,third;
        bool incomplete;
        internal void Include(int index){
            if(index<1||index>192){incomplete=true;return;}
            ulong bit=1UL<<((index-1)%64);
            if(index<=64)first|=bit;
            else if(index<=128)second|=bit;
            else third|=bit;
        }
        internal void Retain(BillPieces next){
            first&=next.first;second&=next.second;third&=next.third;
            incomplete|=next.incomplete;
        }
        static int Bits(ulong word){
            int n=0;
            while(word!=0){word&=word-1;n++;}
            return n;
        }
        internal int? Count {
            get{return incomplete?(int?)null:Bits(first)+Bits(second)+Bits(third);}
        }
    }

    internal struct BillContact
    {
        internal BillParts Bed;
        internal int FixedPieces,FlexiblePieces,SharedPieces;
        internal BillPieces Pieces;
        internal bool Any {get{return Bed!=BillParts.None||FixedPieces>0||FlexiblePieces>0;}}
        internal void Include(int index,BillParts parts){
            if(parts==BillParts.None)return;
            if(index==0){Bed=parts;return;}
            Pieces.Include(index);
            if((parts&BillParts.Fixed)!=0)FixedPieces++;
            if((parts&BillParts.Flexible)!=0)FlexiblePieces++;
            if(parts==BillParts.Both)SharedPieces++;
        }
    }

    // Retain triangles entirely inside the bill mask at rest. The mask
    // stays attached to the same material as the jaw changes shape.
    internal sealed class BillPatch
    {
        readonly MeshGeometry3D skull,jaw;
        readonly int[] source,indices;
        readonly Point3D[] moved;
        readonly BillFace[] faces;
        internal readonly int RigidCount;
        internal int Count {get{return faces.Length;}}
        internal Rect3D Bounds {get;private set;}
        internal BillPatch(MeshGeometry3D skull,MeshGeometry3D jaw){
            this.skull=skull;this.jaw=jaw;
            var vertices=new List<int>();var tri=new List<int>();
            Collect(skull,false,vertices,tri);RigidCount=tri.Count/3;
            Collect(jaw,true,vertices,tri);
            source=vertices.ToArray();indices=tri.ToArray();
            moved=new Point3D[source.Length];faces=new BillFace[indices.Length/3];
        }
        static void Collect(MeshGeometry3D mesh,bool flex,List<int> vertices,List<int> tri){
            var t=mesh.TriangleIndices;var p=mesh.Positions;
            var index=new Dictionary<int,int>();
            for(int i=0;i<t.Count;i+=3){
                if(!HeadContour.Bill(p[t[i]])||!HeadContour.Bill(p[t[i+1]])||!HeadContour.Bill(p[t[i+2]]))continue;
                for(int k=i;k<i+3;k++){
                    int j;
                    if(!index.TryGetValue(t[k],out j)){
                        j=vertices.Count;index.Add(t[k],j);vertices.Add(flex?~t[k]:t[k]);
                    }
                    tri.Add(j);
                }
            }
        }
        // Read the current flexible positions, not the original collection.
        // SkinPatch.Flex replaces that collection on changes of gape.
        internal Rect3D Envelope(Matrix3D transform){
            Rect3D box=skull.Bounds;box.Union(jaw.Bounds);
            var result=Rect3D.Empty;
            for(int k=0;k<8;k++)result.Union(transform.Transform(new Point3D(
                box.X+((k&1)==0?0:box.SizeX),box.Y+((k&2)==0?0:box.SizeY),box.Z+((k&4)==0?0:box.SizeZ))));
            return result;
        }
        internal void Place(Matrix3D transform){
            var a=skull.Positions;var b=jaw.Positions;
            var bounds=Rect3D.Empty;
            for(int i=0;i<source.Length;i++){
                int k=source[i];
                moved[i]=transform.Transform(k<0?b[~k]:a[k]);
                bounds.Union(moved[i]);
            }
            Bounds=bounds;
            for(int i=0;i<faces.Length;i++){
                int j=3*i;
                faces[i]=new BillFace(moved[indices[j]],moved[indices[j+1]],moved[indices[j+2]]);
            }
        }
        internal BillFace Face(int i){return faces[i];}
        bool Meets(Rect3D piece,Matrix3D inverse,BillSurface surface,int from,int end){
            for(int i=from;i<end;i++){
                if(!BillFace.Near(faces[i].Bounds,piece))continue;
                var f=faces[i];
                if(surface.Meets(new BillFace(inverse.Transform(f.A),inverse.Transform(f.B),inverse.Transform(f.C))))return true;
            }
            return false;
        }
        internal BillParts Groups(Rect3D piece,Matrix3D inverse,BillSurface surface,bool detail){
            var parts=BillParts.None;
            if(Meets(piece,inverse,surface,0,RigidCount)){
                parts=BillParts.Fixed;
                if(!detail)return parts;
            }
            if(Meets(piece,inverse,surface,RigidCount,faces.Length))parts|=BillParts.Flexible;
            return parts;
        }
    }

    internal sealed partial class BillSurface
    {
        internal bool Meets(BillFace face){
            for(int i=0;i<boxes.Length;i++){
                if(!BillFace.Near(boxes[i],face.Bounds))continue;
                int end=Math.Min(indices.Length,(i+1)*Block);
                for(int j=i*Block;j<end;j+=3)
                    if(face.Meets(new BillFace(points[indices[j]],points[indices[j+1]],points[indices[j+2]])))return true;
            }
            return false;
        }
    }

    sealed partial class PerchFurniture
    {
        // Test a conservative box around both head meshes before visiting
        // any bill vertex. This also covers a bent jaw and a displaced neck.
        internal bool BillOverlap(BillPatch patch,Matrix3D pose){
            BillContact unused;
            return BillOverlap(patch,pose,false,out unused);
        }
        internal bool BillOverlap(BillPatch patch,Matrix3D pose,bool detail,out BillContact contacts){
            contacts=new BillContact();
            if(food.Children.Count==0)return false;
            if(!BillFace.Near(patch.Envelope(pose),food.Bounds))return false;
            var level=foodLevel.Value;level.Invert();pose.Append(level);
            patch.Place(pose);
            int slot=0;
            foreach(var part in food.Children){
                if(part!=bed)slot++;
                Rect3D box=part.Bounds;
                if(!BillFace.Near(patch.Bounds,box))continue;
                var piece=part==bed?(GeometryModel3D)bed.Children[0]:(GeometryModel3D)part;
                var inverse=piece.Transform.Value;
                if(part==bed)inverse.Append(bedSize.Value);
                inverse.Invert();
                var groups=patch.Groups(box,inverse,SurfaceOf(piece),detail);
                if(groups==BillParts.None)continue;
                if(!detail)return true;
                contacts.Include(part==bed?0:slot,groups);
            }
            return contacts.Any;
        }
    }
}
