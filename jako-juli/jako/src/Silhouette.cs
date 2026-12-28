using System;
using System.Drawing;

namespace Tunek
{
    // A short-lived contrast mask around a detector proposal. No shape names,
    // templates or pixels are sent to long-term memory.
    internal static class Silhouette
    {
        const int Grid=36, Rays=48,Stride=Grid+2,MinimumArea=Grid*Grid/4;
        static readonly int[] neighbours={-Stride-1,-Stride,-Stride+1,-1,1,Stride-1,Stride,Stride+1};
        internal const int Width=6,BackgroundMinimum=22;
        static int MaskPixel(int cell,int extent){
            int inward=Math.Min(cell,Grid-1-cell);
            int offset=(2*inward+1)*extent/(2*Grid);
            return cell<Grid/2?offset:extent-1-offset;
        }
        // A ray on a shared grid line touches both cells. The one-cell
        // padding also handles a ray exactly on an outer edge.
        const double EdgeTolerance=1e-10;
        static bool SurfaceAt(int[] mask,int surface,double x,double y){
            int left=1+(int)Math.Floor(x-EdgeTolerance),right=1+(int)Math.Floor(x+EdgeTolerance);
            int top=Stride*(1+(int)Math.Floor(y-EdgeTolerance)),bottom=Stride*(1+(int)Math.Floor(y+EdgeTolerance));
            return mask[top+left]==surface||mask[top+right]==surface||mask[bottom+left]==surface||mask[bottom+right]==surface;
        }
        internal static int Margin(Rectangle box){return Math.Max(2,Math.Min(box.Width,box.Height)/16);}
        internal static Point RingPoint(Rectangle box,int margin,int i){
            bool horizontal=(i&2)==0;
            int slot=i/4,length=horizontal?box.Width:box.Height;
            int along=length*(2*Math.Min(slot,7-slot)+1)/16;
            if(slot>=4)along=length-1-along;
            if(horizontal)return new Point(box.Left+along,(i&1)==0?box.Top-margin:box.Bottom-1+margin);
            return new Point((i&1)==0?box.Left-margin:box.Right-1+margin,box.Top+along);
        }
        internal static uint BackgroundMask(Rectangle box,Rectangle[] unresolved){
            if(unresolved==null)return uint.MaxValue;
            if(unresolved.Length==0)return 0;
            int margin=Margin(box);uint mask=uint.MaxValue;
            for(int i=0;i<32;i++){
                var p=RingPoint(box,margin,i);
                foreach(var other in unresolved)if(other.Contains(p)){mask&=~(1u<<i);break;}
            }
            return mask;
        }
        internal const double Tolerance=.026;
        internal static double DistanceSquared(double[] a,double[] b){
            double distance=0;
            for(int i=0;i<Width;i++){double d=a[i]-b[i];distance+=d*d;}
            return distance;
        }
        internal static bool Agree(double[] a,double[] b){
            if(a==null||b==null)return a==b;
            return DistanceSquared(a,b)<=Tolerance*Tolerance;
        }
        static int Distance(Color a,Color b){
            int r=a.R-b.R,g=a.G-b.G,d=a.B-b.B;
            return r*r+g*g+d*d;
        }
        static Color Background(Color[] ring,out uint support){
            int best=0,bestScatter=int.MaxValue;uint group=0;bool tied=false;
            support=0;
            foreach(var sample in ring){
                if(sample.IsEmpty)continue;
                int count=0,scatter=0;uint members=0;
                for(int i=0;i<ring.Length;i++){
                    if(ring[i].IsEmpty)continue;
                    int distance=Distance(sample,ring[i]);
                    if(distance>=40*40)continue;
                    count++;scatter+=distance;members|=1u<<i;
                }
                if(count>best||count==best&&scatter<bestScatter){
                    best=count;bestScatter=scatter;group=members;tied=false;
                }else if(count==best&&scatter==bestScatter&&members!=group)tied=true;
            }
            if(best<BackgroundMinimum||tied)return Color.Empty;
            // Estimate colour from the agreeing samples. Choosing the first
            // sample made the same surface disappear when the ring was reordered.
            // Only pixels named in the final support mask may determine
            // the colour. Removing an outlier can expose another one.
            int countKept=best;
            while(countKept>=BackgroundMinimum){
                int r=0,g=0,b=0;
                for(int i=0;i<ring.Length;i++)if((group&(1u<<i))!=0){
                    r+=ring[i].R;g+=ring[i].G;b+=ring[i].B;
                }
                var mean=Color.FromArgb((r+countKept/2)/countKept,(g+countKept/2)/countKept,(b+countKept/2)/countKept);
                uint prior=group;
                for(int i=0;i<ring.Length;i++){
                    uint bit=1u<<i;
                    if((group&bit)!=0&&Distance(ring[i],mean)>=40*40){group&=~bit;countKept--;}
                }
                if(group==prior){support=group;return mean;}
            }
            return Color.Empty;
        }
        // A ray's outermost hit belongs to the object only if the
        // foreground connects to it. Keep a single component large enough
        // for the original shape measurement; two such regions are ambiguous.
        static int SingleSurface(int[] mask,int remaining,out double cx,out double cy){
            cx=cy=Grid*.5;
            if(remaining==Grid*Grid)return -1;
            var queue=new int[remaining];int selected=0;
            for(int seed=Stride+1;seed<mask.Length&&remaining>=MinimumArea;seed++){
                if(mask[seed]!=-1)continue;
                mask[seed]=seed;queue[0]=seed;
                int count=1,sumX=0,sumY=0;
                for(int visit=0;visit<count;visit++){
                    int at=queue[visit];
                    sumX+=at%Stride-1;sumY+=at/Stride-1;
                    foreach(int step in neighbours){
                        int next=at+step;
                        if(mask[next]!=-1)continue;
                        mask[next]=seed;queue[count++]=next;
                    }
                }
                remaining-=count;
                if(count<MinimumArea)continue;
                if(selected!=0)return 0;
                selected=seed;cx=.5+sumX/(double)count;cy=.5+sumY/(double)count;
            }
            return selected;
        }
        internal static double[] Measure(Bitmap image,Rectangle box){
            uint support;
            return Measure(image,box,null,out support);
        }
        internal static double[] Measure(Bitmap image,Rectangle box,EyeRoom room,out uint support,Rectangle[] unresolved=null){
            support=0;
            int margin=Margin(box);
            if(box.Width<24||box.Height<24||box.Left<=0||box.Top<=0||
               box.Right>=image.Width||box.Bottom>=image.Height)return null;
            // Estimate background only when a substantial part of the outside
            // ring agrees. A textured surround is missing evidence.
            var ring=new Color[32];
            uint available=BackgroundMask(box,unresolved);
            for(int i=0;i<ring.Length;i++){
                if((available&(1u<<i))==0)continue;
                var p=RingPoint(box,margin,i);
                if(p.X<0||p.X>=image.Width||p.Y<0||p.Y>=image.Height)continue;
                if(room==null||room.FullyVisible(new Rectangle(p.X,p.Y,1,1)))ring[i]=image.GetPixel(p.X,p.Y);
            }
            uint visibleRing;
            var background=Background(ring,out visibleRing);
            if(background.IsEmpty)return null;
            var mask=new int[Stride*Stride];int area=0;
            for(int y=0;y<Grid;y++)for(int x=0;x<Grid;x++){
                var p=image.GetPixel(box.Left+MaskPixel(x,box.Width),box.Top+MaskPixel(y,box.Height));
                if(Distance(p,background)<58*58)continue;
                mask[(y+1)*Stride+x+1]=-1;area++;
            }
            if(area<MinimumArea)return null;
            double cx,cy;int surface=SingleSurface(mask,area,out cx,out cy);
            if(surface==0||!SurfaceAt(mask,surface,cx,cy)||
                Math.Abs(cx-Grid*.5)>Grid*.23||Math.Abs(cy-Grid*.5)>Grid*.23)return null;
            var radii=new double[Rays];double sum=0;
            int breaks=0;
            for(int j=0;j<Rays;j++){
                double angle=j*2*Math.PI/Rays,dx=Math.Cos(angle),dy=Math.Sin(angle);
                double step=.45*Math.Min(box.Width,box.Height);
                double sx=dx*step/box.Width,sy=dy*step/box.Height;
                int last=0;bool gap=false;
                for(int n=1;;n++){
                    double x=cx+sx*n,y=cy+sy*n;
                    if(x< -EdgeTolerance||x>Grid+EdgeTolerance||y< -EdgeTolerance||y>Grid+EdgeTolerance)break;
                    if(!SurfaceAt(mask,surface,x,y))continue;
                    if(n-last>3)gap=true;
                    last=n;
                }
                if(last<4)return null;
                if(gap)breaks++;
                radii[j]=last+.5;sum+=radii[j];
            }
            if(breaks>Rays/8)return null;
            // Normalised amplitudes cancel scale and angular phase. No
            // harmonic is interpreted as a geometric category.
            var code=new double[Width];
            for(int i=0;i<Width;i++){
                double re=0,im=0;
                for(int j=0;j<Rays;j++){
                    double phase=(i+2)*j*2*Math.PI/Rays;
                    re+=radii[j]*Math.Cos(phase);im+=radii[j]*Math.Sin(phase);
                }
                code[i]=Math.Sqrt(re*re+im*im)/sum;
            }
            support=visibleRing;
            return code;
        }
    }
}
