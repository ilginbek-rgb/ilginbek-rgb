using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Conservative screen-space coverage of the neighbour's posed bird mesh.
    // Keep disconnected intervals within each strip (e.g. between tail and toes).
    internal sealed class PeerSilhouette
    {
        internal readonly Rect Bounds;
        internal readonly Rect[] Strips;
        internal readonly HashSet<Rect> Surfaces;
        const int Columns=48;
        static int Rows(Rect bounds){return Math.Min(24,Math.Max(1,(int)Math.Ceiling(bounds.Height/5)));}
        internal double CellWidth {get{return Bounds.Width/Columns;}}
        internal double CellHeight {get{return Bounds.Height/Rows(Bounds);}}

        PeerSilhouette(Rect bounds,List<Rect> strips){
            Bounds=bounds;Strips=strips.ToArray();Surfaces=new HashSet<Rect>(Strips);
        }

        // A newly measured silhouette can already cover the previous pose.
        // Each candidate normal has to separate every loaded part. The
        // shortest of those distances proposes a normal, not a displacement.
        // The flight solver still checks the moving shapes and pixel sweep.
        const double RowSlack=1e-8;
        internal Vector EscapeAxis(Rect[] prior,Rect[] tail){
            double left=0,right=0,up=0,down=0;
            int n=prior.Length;
            for(int i=0;i<n+(tail==null?0:tail.Length);i++){
                if(i==BodyProjection.Tail&&tail!=null)continue;
                var start=i<n?prior[i]:tail[i-n];
                if(start.IsEmpty||!NeighbourHabitat.Penetrates(start,Bounds))continue;
                RequiredTravel(start,ref left,ref right,ref up,ref down);
            }
            if(left==0)return new Vector();
            if(Math.Min(left,right)<Math.Min(up,down))return new Vector(left<right?-1:1,0);
            return new Vector(0,up<down?-1:1);
        }

        void RequiredTravel(Rect start,ref double toLeft,ref double toRight,ref double up,ref double down){
            var covered=Rect.Empty;
            double left=double.PositiveInfinity,right=left;
            foreach(var strip in Strips){
                if(strip.Top>=start.Bottom||strip.Bottom<=start.Top)continue;
                if(strip.Right<=start.Left)left=Math.Min(left,start.Left-strip.Right);
                else if(strip.Left>=start.Right)right=Math.Min(right,strip.Left-start.Right);
                else covered.Union(strip);
            }
            if(covered.IsEmpty)return;
            // The rows are ordered from top to bottom. Extend to the
            // exposed vertical faces only while the occupied span continues.
            double low=covered.Top,high=covered.Bottom;
            foreach(var s in Strips){
                if(s.Left<start.Right&&s.Right>start.Left&&s.Top<=high+RowSlack)high=Math.Max(high,s.Bottom);
            }
            for(int i=Strips.Length-1;i>=0;i--){
                var s=Strips[i];
                if(s.Left<start.Right&&s.Right>start.Left&&s.Bottom>=low-RowSlack)low=Math.Min(low,s.Top);
            }
            double neg=start.Right-covered.Left,pos=covered.Right-start.Left;
            toLeft=neg>left?double.PositiveInfinity:Math.Max(toLeft,neg);
            toRight=pos>right?double.PositiveInfinity:Math.Max(toRight,pos);
            up=Math.Max(up,start.Bottom-low);down=Math.Max(down,high-start.Top);
        }

        // A strip that did not touch the previous pose can be an
        // internal seam only on the way out. Trace the leading edge
        // back across every seam to the patch covering the old pose.
        internal bool LoadedFace(Rect start,Rect end,Rect hit,Vector axis,bool articulated=false){
            if(NeighbourHabitat.Penetrates(start,hit))return true;
            bool lateral=axis.X!=0;
            if(lateral&&!articulated)return false;
            bool leftward=axis.X<0;
            // A withdrawing part can also move vertically across a seam.
            // Only admit that seam from the already loaded flank, while
            // the trailing edge is retreating and the new face recedes.
            if(lateral&&(leftward?end.Right>=start.Right||start.Right>hit.Right:
                end.Left<=start.Left||start.Left<hit.Left))return false;
            bool up=lateral?start.Top>=hit.Bottom:axis.Y<0;
            if(lateral&&!up&&start.Bottom>hit.Top)return false;
            double initial=up?start.Top:start.Bottom;
            double travel=(up?end.Top:end.Bottom)-initial;
            if(lateral?(up?travel>=0:travel<=0):travel*axis.Y<=0)return false;
            var row=hit;
            for(int i=0;i<Strips.Length;i++){
                var next=Strips[up?i:Strips.Length-1-i];
                double edge=up?row.Bottom:row.Top;
                if(Math.Abs((up?next.Top:next.Bottom)-edge)>RowSlack)continue;
                double t=(edge-initial)/travel;
                if(!(t>=0&&t<=1))return false;
                double left=Math.Max(row.Left,Math.Max(next.Left,start.Left+t*(end.Left-start.Left)));
                double right=Math.Min(row.Right,Math.Min(next.Right,start.Right+t*(end.Right-start.Right)));
                if(right<=left)continue;
                if(lateral&&(row.Left<next.Left||row.Right>next.Right))continue;
                if(up?next.Bottom>initial:next.Top<initial){
                    if(lateral&&(leftward?start.Left>next.Left:start.Right<next.Right))return false;
                    return NeighbourHabitat.Penetrates(start,next);
                }
                row=next;
            }
            return false;
        }

        // A folding wing can slide down through adjoining rows while
        // the loaded body's shortest exit points up. Only follow the
        // wing's vertical sweep if both edges retreat on the same flank
        // and the patch leaves the row completely on that side.
        internal bool WithdrawingWing(Rect start,Rect end,Rect row,double side){
            if(side==0)return false;
            if((start.Left+start.Right-row.Left-row.Right)*side<=0)return false;
            if(side>0?end.Left<row.Right||end.Left<=start.Left||end.Right<=start.Right:
                      end.Right>row.Left||end.Right>=start.Right||end.Left>=start.Left)return false;
            double vertical=start.Bottom<=row.Top?1:start.Top>=row.Bottom?-1:0;
            return vertical!=0&&LoadedFace(start,end,row,new Vector(0,vertical),true);
        }

        static void ClipEdge(Point3D a,Point3D b,double top,double bottom,ref double low,ref double high){
            if(a.Y>b.Y){var swap=a;a=b;b=swap;}
            if(a.Y>bottom||b.Y<top)return;
            double x0=a.X,x1=b.X;
            if(b.Y>a.Y){
                double slope=(b.X-a.X)/(b.Y-a.Y);
                if(a.Y<top)x0+=slope*(top-a.Y);
                if(b.Y>bottom)x1-=slope*(b.Y-bottom);
            }
            low=Math.Min(low,Math.Min(x0,x1));high=Math.Max(high,Math.Max(x0,x1));
        }

        internal static PeerSilhouette Project(WireScene mesh){
            var bounds=Rect.Empty;
            var vertices=mesh.Vertices;
            var indices=mesh.Indices;
            for(int i=0;i<indices.Length;i++){
                int j=indices[i];if(mesh.Group[j]==1)bounds.Union(new Point(vertices[j].X,vertices[j].Y));
            }
            if(bounds.IsEmpty||bounds.Width<2||bounds.Height<2)return null;
            const int columns=Columns;
            int rows=Rows(bounds);
            double width=bounds.Width/columns,height=bounds.Height/rows;
            var occupied=new ulong[rows];
            for(int i=0;i<indices.Length;i+=3){
                int j=indices[i];if(mesh.Group[j]!=1)continue;
                var a=vertices[j];var b=vertices[indices[i+1]];var c=vertices[indices[i+2]];
                int first=Math.Min(rows-1,(int)((Math.Min(a.Y,Math.Min(b.Y,c.Y))-bounds.Top)/height));
                int last=Math.Min(rows-1,(int)((Math.Max(a.Y,Math.Max(b.Y,c.Y))-bounds.Top)/height));
                for(int row=first;row<=last;row++){
                    double top=bounds.Top+row*height,bottom=row+1==rows?bounds.Bottom:top+height;
                    double low=double.PositiveInfinity,high=double.NegativeInfinity;
                    ClipEdge(a,b,top,bottom,ref low,ref high);
                    ClipEdge(b,c,top,bottom,ref low,ref high);
                    ClipEdge(c,a,top,bottom,ref low,ref high);
                    if(high<low)continue;
                    int left=Math.Max(0,Math.Min(columns-1,(int)((low-bounds.Left)/width)));
                    int right=Math.Max(left,Math.Min(columns-1,(int)((high-bounds.Left)/width)));
                    occupied[row]|=((1UL<<(right-left+1))-1)<<left;
                }
            }
            var strips=new List<Rect>();
            for(int row=0;row<rows;row++){
                for(int x=0;x<columns;){
                    if((occupied[row]&(1UL<<x))==0){x++;continue;}
                    int start=x;
                    do{x++;}while(x<columns&&(occupied[row]&(1UL<<x))!=0);
                    strips.Add(new Rect(bounds.Left+start*width,bounds.Top+row*height,(x-start)*width,height));
                }
            }
            return strips.Count==0?null:new PeerSilhouette(bounds,strips);
        }
    }
}
