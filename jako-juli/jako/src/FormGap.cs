using System;
using System.Collections.Generic;

namespace Tunek
{
    // Alternative geometries for a tentative comparison. Only depth
    // winners are available. No pixels from behind the nearer surface.
    internal static partial class FormGap {
        // A numerical guard on the rendered depth, not a measured
        // discrimination threshold. Take the closer of the two ends.
        const double MaxRelativeDepth=.99;

        static bool CanCover(int front,int group){
            return front!=group&&front>=1&&front<=15&&front!=7&&front!=14;
        }

        static bool Support(SpatialFrame f,int group,int k){
            return SpatialRetina.SurfaceGroup(f.Source[k])==group&&
                f.Distance[k]>0&&f.Distance[k]<=float.MaxValue;
        }

        // Test both downward diagonals once. Demand a second visible
        // sample along the same line at each end, so two isolated corners
        // cannot suggest an entire sloping edge. No row wrap at the box.
        internal static void Diagonals(SpatialFrame f,int group,int start,int x,int y,int w,int h,
            ref HashSet<int> gaps){
            int remaining=h-1-y;
            if(y==0||remaining<3)return;
            int stride=SpatialFrame.W+1;
            if(x>0&&w-x>3&&SpatialRetina.SurfaceGroup(f.Source[start+stride])!=group)
                Span(f,group,start,stride,Math.Min(remaining,w-1-x),ref gaps,true);
            stride=SpatialFrame.W-1;
            if(x>=3&&x<w-1&&SpatialRetina.SurfaceGroup(f.Source[start+stride])!=group)
                Span(f,group,start,stride,Math.Min(remaining,x),ref gaps,true);
        }

        // Start on a visible point and walk to the right or down. A
        // supported interval has two visible ends of the same surface.
        // Every interior sample must belong to one nearer 3D surface.
        internal static void Span(SpatialFrame f,int group,int start,int stride,int extent,
            ref HashSet<int> gaps,bool anchored=false){
            if(extent<2)return;
            double near=f.Distance[start];
            if(!(near>0&&near<=float.MaxValue))return;
            int first=start+stride,front=SpatialRetina.SurfaceGroup(f.Source[first]);
            if(!CanCover(front,group))return;
            if(anchored){
                if(!Support(f,group,start-stride))return;
                near=Math.Min(near,f.Distance[start-stride]);
            }
            double far=0;
            for(int i=1;i<=extent;i++){
                int k=start+i*stride,tag=SpatialRetina.SurfaceGroup(f.Source[k]);
                double z=f.Distance[k];
                if(!(z>0&&z<=float.MaxValue))return;
                if(tag==group){
                    if(anchored){
                        if(i==extent||!Support(f,group,k+stride))return;
                        z=Math.Min(z,f.Distance[k+stride]);
                    }
                    if(far>=MaxRelativeDepth*Math.Min(near,z))return;
                    if(gaps==null)gaps=new HashSet<int>();
                    for(int j=first;j<k;j+=stride)gaps.Add(j);
                    return;
                }
                if(tag!=front||z>=MaxRelativeDepth*near)return;
                far=Math.Max(far,z);
            }
        }

        // Recompute only the silhouette. Pigment and contrast have to
        // agree as observed. Do not extrapolate beyond the visible box
        // or propose a view in which most of the shape would be hidden.
        internal static FormSignal? Estimate(HashSet<int> gaps,int left,int top,int width,int height,
            int count,FormSignal seen,FormContrast local){
            if(gaps==null||gaps.Count>count)return null;
            var raw=(double[])seen.Raw.Clone();
            var extra=new int[16];var axis=local.Axis;
            double x=0,y=0,vertical=0;
            foreach(int k in gaps){
                int i=k%SpatialFrame.W-left,j=k/SpatialFrame.W-top;
                double u=(i+.5)/width,v=(j+.5)/height;
                x+=Math.Abs(2*u-1);y+=Math.Abs(2*v-1);vertical+=v;
                local.AddArea(extra,i,j);axis.Add(i,j);
            }
            int total=count+gaps.Count;
            raw[13]=(count*raw[13]+x)/total;
            raw[14]=(count*raw[14]+y)/total;
            raw[15]=(count*raw[15]+vertical)/total;
            raw[16]=(double)total/(width*height);
            double[] cross,detail;
            var outline=local.OutlineWith(extra,out cross,out detail);
            return new FormSignal(raw,seen.Graded,seen.Spread,seen.Contrast,outline,cross,detail,axis.Read());
        }
    }
}
