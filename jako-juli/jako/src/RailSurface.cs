using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class NeighbourHabitat
    {
        // A local contact estimate only. A changed head is never an exact
        // match for vision, toe placement, flight planning or a water surface.
        Rect[] railParts,confirmedRail;
        long confirmedAt;
        internal IEnumerable<Rect> RailBody {
            get{return Outline==null&&railParts!=null?railParts:OccupiedBody;}
        }

        int BackSide(){
            if(Hollow||bodyParts==null||bodyParts.Length!=6||plantedMask==0||
                wingMask!=0||trunkIndex<0||cranialMask==0)return 0;
            var trunk=bodyParts[trunkIndex];
            double middle=trunk.Left+.5*trunk.Width;
            int side=0;
            for(int i=0;i<bodyParts.Length;i++){
                if(i==trunkIndex)continue;
                var p=bodyParts[i];
                // Feet and tail have their own current boxes and must be
                // entirely below the region in which the back can recede.
                if((cranialMask&(1u<<i))==0&&p.Top<trunk.Top+.5*trunk.Height)return 0;
                if((plantedMask&(1u<<i))!=0)continue;
                // Both neck and head must be wholly in front of the midline,
                // with the tail on the other side. Ambiguous turns stay solid.
                int s=(cranialMask&(1u<<i))!=0?(p.Left>=middle?-1:p.Right<=middle?1:0):
                    Math.Sign(p.Left+.5*p.Width-middle);
                if(s==0||side!=0&&s!=side)return 0;
                side=s;
            }
            return side;
        }

        bool SameSupport(NeighbourHabitat sample,int side){
            if(sample.Session!=Session||sample.Body!=Body||sample.Scale!=Scale||sample.DepthPx!=DepthPx||
                sample.Left!=Left||sample.Right!=Right||sample.plantedMask!=plantedMask||
                sample.cranialMask!=cranialMask||sample.trunkIndex!=trunkIndex||sample.BackSide()!=side)return false;
            for(int i=0;i<bodyParts.Length;i++)
                if((plantedMask&(1u<<i))!=0&&!Penetrates(bodyParts[i],sample.bodyParts[i]))return false;
            return true;
        }

        internal void ClearRailSurface(){railParts=confirmedRail=null;}

        // When the next mesh arrives before its posture, it cannot create
        // new space. It may close space in the last confirmed corner of
        // this very same packet, only during the original mesh lifetime.
        internal bool AwaitRailPose(PeerSilhouette pending,long now){
            if(confirmedRail==null||now<confirmedAt||now-confirmedAt>3000)return false;
            var bands=new List<Rect>(confirmedRail);
            int side=BackSide();
            if(side==0||!AddBack(bands,pending,side,0,0))return false;
            railParts=bands.ToArray();
            return true;
        }

        bool AddBack(List<Rect> bands,PeerSilhouette outline,int side,double dx,double dy){
            var trunk=bodyParts[trunkIndex];
            double x=trunk.Left+.5*trunk.Width,y=trunk.Top+.5*trunk.Height;
            var rear=new Rect(side<0?trunk.Left:x,trunk.Top,.5*trunk.Width,.5*trunk.Height);
            int first=bands.Count;
            bool core=false;
            foreach(var strip in outline.Strips){
                if(strip.Contains(new Point(x,y)))core=true;
                // Include every possible edge translation within the
                // observed uncertainty before freeing any part of the box.
                var guard=strip;guard.Inflate(dx,dy);
                var edge=Rect.Intersect(rear,guard);
                if(edge.IsEmpty||edge.Width<=0||edge.Height<=0)continue;
                // Fill from each outer edge to the spine and down to the
                // middle. A hole between triangles cannot create a passage.
                bands.Add(new Rect(side<0?edge.Left:x,edge.Top,
                    side<0?x-edge.Left:edge.Right-x,y-edge.Top));
            }
            return core&&bands.Count>first;
        }

        // Called only for a current mesh with a pose on either side of its
        // timestamp. Compare the entire interval, not just its end positions.
        internal void MatchBack(PeerSilhouette outline,long stamp,List<NeighbourHabitat> history,NeighbourHabitat before){
            int side=BackSide();
            if(side==0||history.Count<2||history[history.Count-1]!=this)return;
            int start=history.IndexOf(before);
            if(start<0||start==history.Count-1)return;
            double dx=0,dy=0;
            for(int i=start;i<history.Count;i++){
                if(!SameSupport(history[i],side))return;
                if(i>start){
                    long gap=history[i].PublishedMs-history[i-1].PublishedMs;
                    if(gap<=0||gap>1200)return;
                }
                // Bound drift over the whole sequence. Small successive
                // shifts cannot accumulate into a different stance.
                var a=history[i].bodyParts[trunkIndex];
                for(int j=start;j<i;j++){
                    var b=history[j].bodyParts[trunkIndex];
                    dx=Math.Max(dx,Math.Max(Math.Abs(a.Left-b.Left),Math.Abs(a.Right-b.Right)));
                    dy=Math.Max(dy,Math.Max(Math.Abs(a.Top-b.Top),Math.Abs(a.Bottom-b.Bottom)));
                }
            }
            if(dx>=outline.CellWidth||dy>=outline.CellHeight)return;
            var trunk=bodyParts[trunkIndex];
            double x=trunk.Left+.5*trunk.Width,y=trunk.Top+.5*trunk.Height;
            var bands=new List<Rect>();
            if(!AddBack(bands,outline,side,dx,dy))return;
            bands.Add(new Rect(side<0?x:trunk.Left,trunk.Top,.5*trunk.Width,.5*trunk.Height));
            bands.Add(new Rect(trunk.Left,y,trunk.Width,.5*trunk.Height));
            for(int i=0;i<bodyParts.Length;i++){
                if(i==trunkIndex)continue;
                var part=bodyParts[i];bands.Add(part);
                if((cranialMask&(1u<<i))==0)continue;
                // A desktop coordinate can round the leading edge inward by
                // half a pixel. Keep only the actual strips at that edge,
                // never a displaced head from the other observation.
                double gap=side<0?outline.Bounds.Right-part.Right:part.Left-outline.Bounds.Left;
                if(!(gap>0&&gap<=.5))continue;
                var rim=new Rect(side<0?part.Right:outline.Bounds.Left,part.Top,gap,part.Height);
                foreach(var strip in outline.Strips){
                    var lip=Rect.Intersect(strip,rim);
                    if(!lip.IsEmpty&&lip.Width>0&&lip.Height>0)bands.Add(lip);
                }
            }
            confirmedAt=stamp;
            railParts=confirmedRail=bands.ToArray();
        }
    }
}
