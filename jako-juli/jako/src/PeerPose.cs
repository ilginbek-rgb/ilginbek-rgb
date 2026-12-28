using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Match a drawing to the part measurements, without turning a coarse
    // collision strip into visual evidence. The two reports may update at
    // different rates. Only cache this geometric check, never freshness.
    internal sealed class PeerPose
    {
        readonly PeerSilhouette outline;
        readonly Rect[] parts;
        readonly uint required;
        readonly bool covered;
        readonly Rect bounds;

        bool SameParts(Rect[] current,uint mask){
            if(required!=mask||parts.Length!=current.Length)return false;
            for(int i=0;i<parts.Length;i++)if(parts[i]!=current[i])return false;
            return true;
        }

        internal static bool Matches(WireScene mesh,NeighbourHabitat sample,Rect[] regions,uint mask){
            var pose=mesh.Pose;
            if(pose==null||pose.outline!=mesh.Outline||!pose.SameParts(regions,mask)){
                pose=new PeerPose(mesh,regions,mask);
                mesh.Pose=pose;
            }
            return pose.covered&&sample.ContainsOutline(pose.bounds);
        }

        // P3D1 has screen Y. The peer measures the body before the shear.
        // Transform each corner before computing the triangle's extent.
        static Point InRoom(Point3D p){
            return new Point(p.X,p.Y-EyePose.JuliSlant*p.Z);
        }

        PeerPose(WireScene mesh,Rect[] regions,uint mask){
            outline=mesh.Outline;parts=regions;required=mask;
            var extent=Rect.Empty;
            var indices=mesh.Indices;
            for(int i=0;i<indices.Length;i+=3){
                int j=indices[i];if(mesh.Group[j]!=1)continue;
                var a=InRoom(mesh.Vertices[j]);
                var b=InRoom(mesh.Vertices[indices[i+1]]);
                var c=InRoom(mesh.Vertices[indices[i+2]]);
                double area=Vector.CrossProduct(b-a,c-a);
                if(area==0)continue;
                var box=new Rect(a,b);box.Union(c);extent.Union(box);
                if(mask==0)continue;
                if(area<0){var swap=b;b=c;c=swap;}
                for(int k=0;k<parts.Length;k++){
                    uint bit=1u<<k;if((mask&bit)==0)continue;
                    var r=parts[k];
                    if(NeighbourHabitat.Penetrates(box,r)&&Interior(a,b,r)&&Interior(b,c,r)&&Interior(c,a,r))
                        mask&=~bit;
                }
            }
            bounds=extent;covered=mask==0;
        }

        // After the two rectangle axes, test each triangle edge normal.
        // The furthest corner must lie strictly inside the half-plane.
        // A shared edge or a corner alone has no visible area.
        static bool Interior(Point a,Point b,Rect r){
            double dx=b.X-a.X,dy=b.Y-a.Y;
            double x=dy>0?r.Left:r.Right;
            double y=dx>0?r.Bottom:r.Top;
            return dx*(y-a.Y)>dy*(x-a.X);
        }
    }
}
