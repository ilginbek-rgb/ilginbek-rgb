using System;
using System.Collections.Generic;

namespace Tunek
{
    internal static partial class FormGap
    {
        struct Edge {
            internal int First,Last;
        }

        // Accept a single unbroken run at a flank. Sample the full
        // depth range, including the outer ends of the band.
        static bool Flank(SpatialFrame f,int group,int start,int stride,int length,
            ref double nearest,out Edge edge){
            edge=new Edge{First=-1,Last=-1};
            for(int t=0;t<length;t++){
                int k=start+t*stride;
                if(SpatialRetina.SurfaceGroup(f.Source[k])!=group)continue;
                if(!Support(f,group,k))return false;
                nearest=Math.Min(nearest,f.Distance[k]);
                if(edge.First<0)edge.First=t;
                else if(t>edge.Last+1)return false;
                edge.Last=t;
            }
            return edge.Last>edge.First;
        }

        // Interpolate the two boundaries independently, never beyond
        // the nearest observed slices. Half-pixel ties go inwards so
        // a reflection gives the same set of proposed positions.
        internal static HashSet<int> Between(SpatialFrame f,int group,int start,int step,int stride,
            int width,int height,int visible){
            if(width<7||visible>(width-1)*height)return null;
            int left=-1,right=-1;
            for(int x=1;x<width;x++){
                int k=start+x*step,j=0;
                while(j<height&&SpatialRetina.SurfaceGroup(f.Source[k+j*stride])!=group)j++;
                if(j==height){
                    if(right>=0)return null;
                    if(left<0)left=x-1;
                }else if(left>=0&&right<0)right=x;
            }
            if(left<2||right<0||right>=width-2)return null;
            double near=double.PositiveInfinity;
            // Use the outermost observations to check the whole visible
            // band. Each edge must agree with a line to within one pixel
            // (rounding at the two ends and at the observed sample).
            Edge head,tail;
            int length=width-1;
            if(!Flank(f,group,start,stride,height,ref near,out head)||
                !Flank(f,group,start+length*step,stride,height,ref near,out tail))return null;
            Edge prior=head,a=head,b=tail;
            for(int x=1;x<length;x++){
                if(x>left&&x<right)continue;
                Edge part;
                if(!Flank(f,group,start+x*step,stride,height,ref near,out part)||
                    (x!=right&&!Connected(prior,part))||
                    Math.Abs((part.First-head.First)*length-x*(tail.First-head.First))>length||
                    Math.Abs((part.Last-head.Last)*length-x*(tail.Last-head.Last))>length)return null;
                if(x==left)a=part;
                if(x==right)b=part;
                prior=part;
            }
            if(!Connected(prior,tail))return null;

            int span=right-left,lo=b.First-a.First,hi=b.Last-a.Last;
            HashSet<int> proposed=null;
            prior=a;
            int front=-1,remaining=visible;
            for(int x=1;x<span;x++){
                int first=(2*(a.First*span+x*lo)+span)/(2*span);
                int last=(2*(a.Last*span+x*hi)+span-1)/(2*span);
                var next=new Edge{First=first,Last=last};
                remaining-=last-first+1;
                if(last<first||!Connected(prior,next)||remaining<0)return null;
                prior=next;
                for(int y=first;y<=last;y++){
                    int k=start+(left+x)*step+y*stride;
                    int surface=SpatialRetina.SurfaceGroup(f.Source[k]);
                    if(front<0)front=surface;
                    if(surface!=front||!CanCover(surface,group)||
                        !(f.Distance[k]>0&&f.Distance[k]<MaxRelativeDepth*near))return null;
                    if(proposed==null)proposed=new HashSet<int>();
                    proposed.Add(k);
                }
            }
            return Connected(prior,b)?proposed:null;
        }

        static bool Connected(Edge a,Edge b){
            return a.First<=b.Last+1&&b.First<=a.Last+1;
        }
    }
}
