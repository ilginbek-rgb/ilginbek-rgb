using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tunek
{
    // The camera and gaze engine use opposite horizontal axes. This is a
    // passive sample of the last available fixation, never a motor command.
    internal sealed class RetinalAim
    {
        internal readonly double X,Y;
        internal readonly string Label;
        internal readonly DateTime At;
        internal static readonly RetinalAim Centre=new RetinalAim(0,0,"Kamera merkezi",DateTime.MinValue);
        internal RetinalAim(double x,double y,string label,DateTime at){
            X=Life.Unit(.5-.5*x);Y=Life.Unit(.5-.5*y);Label=label;At=at;
        }
        internal static RetinalAim Observe(Bird b,DateTime at,bool face,double x,double y){
            if(b==null||b.Action==Act.Uyuyor||b.Action==Act.Ucuyor||
                (b.Action==Act.Izliyor&&b.Attention.SocialFocus.Peer(b)))return Centre;
            bool quiet=b.Action==Act.Bakiniyor||b.Action==Act.Dinleniyor;
            if(!quiet&&b.Action!=Act.Izliyor||quiet&&b.Attention.ExpectedPlace(b.ObservationTime).HasValue)return Centre;
            var scene=b.Attention.Language;
            var item=scene.AttendedObject(b,b.ObservationTime);
            if(item!=null&&(quiet||!b.ScreenBird&&b.VisiblePerson==null)&&CareReading.Recent(at,scene.LastObjectFrame,3))
                return new RetinalAim(item.X,item.Y,CareReading.ClassName(item.Class),at);
            return face?new RetinalAim(x,y,"Yüz",at):Centre;
        }
    }

    internal struct FlowSample
    {
        internal int X,Y,Dx,Dy;
        internal double Seconds;
        internal FlowSample(int x,int y,int dx,int dy,double dt){X=x;Y=y;Dx=dx;Dy=dy;Seconds=dt;}
    }

    // One current field. No raw camera frame, timestamp or pixel array is
    // attached to Bird, Person, the word store or the shared desktop JSON.
    internal sealed class RetinalField
    {
        internal readonly int Width,Height;
        internal readonly byte[] Colour,Edges;
        internal readonly DateTime At;
        internal readonly RetinalAim Aim;
        internal double Acquired;
        internal TimeSpan? CameraTime;
        internal readonly List<FlowSample> Flow=new List<FlowSample>();
        internal readonly List<Point> StationaryTexture=new List<Point>();
        internal bool HasPair;
        struct UniformShift{
            internal int Count;
            internal Point Shift;
            internal bool Varies;
            internal void Add(FlowSample v){
                if(Count==0)Shift=new Point(v.Dx,v.Dy);
                else if(v.Dx!=Shift.X||v.Dy!=Shift.Y)Varies=true;
                Count++;
            }
        }
        enum FixedSupport { None, Present, OppositeSides }
        static bool SharedPatch(Rectangle span,List<Rectangle> competing){
            if(competing!=null)foreach(var other in competing)if(other.IntersectsWith(span))return true;
            return false;
        }
        static Rectangle MovingPatch(FlowSample v){
            int r=Retina.PatchRadius;
            return Rectangle.FromLTRB(Math.Min(v.X,v.X-v.Dx)-r,Math.Min(v.Y,v.Y-v.Dy)-r,
                Math.Max(v.X,v.X-v.Dx)+r+1,Math.Max(v.Y,v.Y-v.Dy)+r+1);
        }
        FixedSupport FixedBackground(Rectangle region,List<Rectangle> competing,out int fixedInside){
            int r=Retina.PatchRadius;
            fixedInside=0;
            bool present=false,left=false,right=false,above=false,below=false;
            foreach(var p in StationaryTexture){
                var span=new Rectangle(p.X-r,p.Y-r,2*r+1,2*r+1);
                if(SharedPatch(span,competing))continue;
                if(region.Contains(span)){fixedInside++;continue;}
                if(region.IntersectsWith(span))continue;
                if(competing==null||competing.Count==0)return FixedSupport.Present;
                present=true;
                if(span.Top<region.Bottom&&span.Bottom>region.Top){
                    left|=span.Right<=region.Left;right|=span.Left>=region.Right;
                }
                if(span.Left<region.Right&&span.Right>region.Left){
                    above|=span.Bottom<=region.Top;below|=span.Top>=region.Bottom;
                }
                if(left&&right||above&&below)return FixedSupport.OppositeSides;
            }
            return present?FixedSupport.Present:FixedSupport.None;
        }
        double? RelativeDirection(Rectangle region,List<Rectangle> competing,Point pan,int fixedInside,int count){
            // A unique texture at rest on the sensor moves against a measured
            // translation. A blank patch or an occluded match supplies no vote.
            int total=count+fixedInside;
            if(total<3)return null;
            double weight=fixedInside/Math.Sqrt(pan.X*pan.X+pan.Y*pan.Y);
            double x=-pan.X*weight,y=-pan.Y*weight;
            foreach(var v in Flow){
                if(v.Dx==0&&v.Dy==0)continue;
                var span=MovingPatch(v);
                if(!region.Contains(span)||SharedPatch(span,competing))continue;
                int dx=v.Dx-pan.X,dy=v.Dy-pan.Y;
                // A patch moving with the backdrop still counts in the
                // denominator. A few residuals cannot speak for the object.
                if(dx==0&&dy==0)continue;
                double length=Math.Sqrt(dx*dx+dy*dy);
                x+=dx/length;y+=dy/length;
            }
            if(x*x+y*y<.64*total*total)return null;
            return Math.Atan2(-y,-x);
        }
        internal RetinalField(int width,int height,RetinalAim aim,DateTime at){
            Width=width;Height=height;Aim=aim;At=at;
            Colour=new byte[4*width*height];Edges=new byte[width*height];
        }
        // Only coherent local movement is evidence about an object. A pan
        // or a camera bump can move the entire background in the same way.
        internal double? LocalDirection(Rectangle region,List<Rectangle> competing=null){
            if(!HasPair||Flow.Count<3)return null;
            double x=0,y=0,outerX=0,outerY=0;int count=0,outside=0;
            var backdrop=new UniformShift();
            bool left=false,right=false,above=false,below=false;
            int fixedInside;
            var stationary=FixedBackground(region,competing,out fixedInside);
            foreach(var v in Flow){
                double length=Math.Sqrt(v.Dx*v.Dx+v.Dy*v.Dy);
                if(length<1)continue;
                // Every direction estimate uses two gradient patches. Their
                // centres can be inside an object while the texture that
                // supplied the match lies on the background just outside it.
                var span=MovingPatch(v);
                bool shared=SharedPatch(span,competing);
                if(region.Contains(span)){
                    if(shared)continue;
                    count++;x+=v.Dx/length;y+=v.Dy/length;
                }else if(!region.IntersectsWith(span)){
                    // With stationary texture on opposite sides, a second
                    // measured object can move with the first. Its flow is
                    // then neither a background reference nor a camera pan.
                    if(shared&&stationary==FixedSupport.OppositeSides)continue;
                    outside++;outerX+=v.Dx/length;outerY+=v.Dy/length;
                    if(shared)continue;
                    backdrop.Add(v);
                    left|=span.Right<=region.Left;right|=span.Left>=region.Right;
                    above|=span.Bottom<=region.Top;below|=span.Top>=region.Bottom;
                }
            }
            // Subtract a corroborated pan before normalizing each local
            // vector. Different speeds need not imply different directions.
            if(!backdrop.Varies&&backdrop.Count>=Math.Max(5,(count+fixedInside)/2)&&
                (left&&right||above&&below)&&stationary==FixedSupport.None)
                return RelativeDirection(region,competing,backdrop.Shift,fixedInside,count);
            if(count<3||x*x+y*y<.64*count*count)return null;
            if(outside>=Math.Max(5,count/2)&&(outerX*x+outerY*y)>.65*count*outside)return null;
            return Math.Atan2(-y,-x); // same mirrored axis as FaceDirection
        }
        internal Bitmap ForObjects(){
            var image=new Bitmap(Width,Height,PixelFormat.Format32bppRgb);
            try{
                var data=image.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);
                try{for(int y=0;y<Height;y++)Marshal.Copy(Colour,y*Width*4,IntPtr.Add(data.Scan0,y*data.Stride),Width*4);}
                finally{image.UnlockBits(data);}
                return image;
            }catch{image.Dispose();throw;}
        }
    }

    // Sample in sensor coordinates. Surrounds grow with angular distance
    // from fixation. Motion compares fixed sensor locations, not successive
    // differently blurred outputs, so a gaze shift cannot move a still room.
    internal sealed class Retina
    {
        // The outermost gradient is centred at six pixels and reads its two neighbours.
        internal const int PatchRadius=7;
        struct MotionSample {
            internal byte[] Light;
            internal DateTime At;
            internal double Acquired;
        }
        MotionSample anchor,prior;
        int lastWidth,lastHeight;
        DateTime lastAt;
        double lastTime;
        internal void Reset(){anchor=prior=default(MotionSample);lastAt=DateTime.MinValue;}
        internal RetinalField Read(Bitmap image,RetinalAim aim,DateTime at,double acquired){
            int w=image.Width,h=image.Height;
            var rgb=new byte[w*h*4];
            var data=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            try{for(int y=0;y<h;y++)Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),rgb,y*w*4,w*4);}
            finally{image.UnlockBits(data);}
            return Read(rgb,w,h,aim,at,acquired);
        }
        internal RetinalField Read(byte[] rgb,int w,int h,RetinalAim aim,DateTime at,double acquired){
            if(w<=0||h<=0||w>512||h>512||rgb==null||rgb.Length!=4*w*h||
                Double.IsNaN(acquired)||Double.IsInfinity(acquired))throw new ArgumentException("Retina girdisi");
            if(lastAt!=DateTime.MinValue&&(acquired<=lastTime||at<=lastAt))return null;
            if(aim==null||!CareReading.Recent(at,aim.At,CameraTimeline.SightTimeout))aim=RetinalAim.Centre;
            var result=new RetinalField(w,h,aim,at){Acquired=acquired};
            var light=new byte[w*h];
            int pitch=(w+1)*3;
            var sum=new int[(h+1)*pitch];
            for(int y=0;y<h;y++){
                int red=0,green=0,blue=0;
                for(int x=0;x<w;x++){
                    int i=y*w+x,k=4*i,d=(y+1)*pitch+(x+1)*3;
                    int r=rgb[k+2],g=rgb[k+1],b=rgb[k];
                    light[i]=(byte)((77*r+150*g+29*b+128)>>8);
                    sum[d]=sum[d-pitch]+(blue+=b);
                    sum[d+1]=sum[d+1-pitch]+(green+=g);
                    sum[d+2]=sum[d+2-pitch]+(red+=r);
                }
            }
            double cx=aim.X*w-.5,cy=aim.Y*h-.5,unit=Math.Max(1,Math.Min(w,h));
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=4*(y*w+x);
                double dx=x-cx,dy=y-cy;
                // Full detail near the current fixation, then a continuous
                // blend of adjacent area averages, including image borders.
                double radius=Math.Min(7,Math.Max(0,(Math.Sqrt(dx*dx+dy*dy)/unit-.105)*7));
                if(radius==0){
                    result.Colour[i]=rgb[i];result.Colour[i+1]=rgb[i+1];result.Colour[i+2]=rgb[i+2];
                }else{
                    int n=(int)radius;
                    Average(result.Colour,i,sum,pitch,x,y,n,w,h,1);
                    if(radius>n)Average(result.Colour,i,sum,pitch,x,y,n+1,w,h,radius-n);
                }
                result.Colour[i+3]=255;
            }
            var c=result.Colour;
            for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){
                int i=y*w+x,k=4*i;
                int a=Boundary(c,k-4,k+4),b=Boundary(c,k-w*4,k+w*4);
                result.Edges[i]=(byte)Math.Min(255,Math.Max(0,(a+b-9)*3));
            }
            if(lastWidth!=w||lastHeight!=h||acquired-lastTime>.8||(at-lastAt).TotalSeconds>.9)
                anchor=prior=default(MotionSample);
            // A 30 or 60 Hz camera delivers every frame before the shortest
            // motion interval expires. Keep two acquisition anchors so even
            // those intermediate frames can be compared at their capture time.
            bool advance=anchor.Light==null||VisualClock.By(anchor.Acquired+.04,acquired);
            var reference=advance?anchor:prior;
            if(reference.Light!=null&&VisualClock.By(acquired,reference.Acquired+.8)&&(at-reference.At).TotalSeconds<=.9){
                result.HasPair=true;
                Flow(result,reference.Light,light,acquired-reference.Acquired);
            }
            if(advance){prior=anchor;anchor=new MotionSample{Light=light,At=at,Acquired=acquired};}
            lastWidth=w;lastHeight=h;lastTime=acquired;lastAt=at;
            return result;
        }
        static void Average(byte[] dst,int i,int[] sum,int stride,int x,int y,int r,int width,int height,double mix){
            int x0=Math.Max(0,x-r),x1=Math.Min(width,x+r+1),y0=Math.Max(0,y-r),y1=Math.Min(height,y+r+1);
            int tl=y0*stride+3*x0,tr=y0*stride+3*x1,bl=y1*stride+3*x0,br=y1*stride+3*x1;
            double factor=mix/((x1-x0)*(y1-y0));
            for(int k=0;k<3;k++)dst[i+k]=(byte)(.5+dst[i+k]*(1-mix)+(sum[br+k]-sum[tr+k]-sum[bl+k]+sum[tl+k])*factor);
        }
        static int Boundary(byte[] c,int a,int b){
            int r=c[a+2]-c[b+2],g=c[a+1]-c[b+1],blue=c[a]-c[b];
            return Math.Max(Math.Abs((77*r+150*g+29*blue)>>8),
                Math.Max(Math.Abs(r-g)/2,Math.Abs(2*blue-r-g)/4));
        }
        static int Cost(byte[] first,byte[] second,int i,int j,int width,int cutoff){
            int diff=0;
            // A spatial difference rejects a common exposure step.
            for(int row=-6;row<=6;row+=3){
                int a=i+row*width,b=j+row*width;
                for(int x=-6;x<=6;x+=3){
                    diff+=Math.Abs((first[a+x+1]-first[a+x-1])-(second[b+x+1]-second[b+x-1]));
                    diff+=Math.Abs((first[a+x+width]-first[a+x-width])-(second[b+x+width]-second[b+x-width]));
                }
                if(diff>=cutoff)break;
            }
            return diff;
        }
        static bool ExposureFits(byte[] before,byte[] now,int centre,int width){
            int lowA=255,highA=0,lowB=255,highB=0;
            for(int y=-PatchRadius;y<=PatchRadius;y++){
                int row=centre+y*width;
                for(int x=-PatchRadius;x<=PatchRadius;x++){
                    int a=before[row+x],b=now[row+x];
                    lowA=Math.Min(lowA,a);highA=Math.Max(highA,a);
                    lowB=Math.Min(lowB,b);highB=Math.Max(highB,b);
                }
            }
            int rangeA=highA-lowA,rangeB=highB-lowB;
            if(rangeA==0||rangeB==0||lowA==0||lowB==0||highA==255||highB==255)return false;
            // A positive gain and offset map one range onto the other.
            // Compare every pixel, allowing one quantization step in each
            // image. Clipped intensities do not establish this relationship.
            for(int y=-PatchRadius;y<=PatchRadius;y++){
                int row=centre+y*width;
                for(int x=-PatchRadius;x<=PatchRadius;x++){
                    int error=(now[row+x]-lowB)*rangeA-(before[row+x]-lowA)*rangeB;
                    if(Math.Abs(error)>rangeA+rangeB)return false;
                }
            }
            return true;
        }
        static bool Textured(byte[] image,int i,int width){
            int structure=0;
            for(int y=-6;y<=6;y+=3){
                int row=i+y*width;
                for(int x=-6;x<=6;x+=3){
                    int p=row+x;
                    structure+=Math.Abs(image[p+1]-image[p-1])+Math.Abs(image[p+width]-image[p-width]);
                }
                if(structure>=840)return true;
            }
            return false;
        }
        // A rival cost higher than this cannot change an accepted direction.
        // Every partial sum is a lower bound on the full gradient-patch cost.
        static int RivalCutoff(int still,int best,int second){
            return Math.Min(second,1+(int)((Math.Min(best,still*.57)+60)/.87));
        }
        sealed class MotionGradients {
            readonly short[] horizontal,vertical;
            readonly short[] patchX=new short[25],patchY=new short[25];
            readonly int[] offsets=new int[25];
            internal MotionGradients(byte[] before,int w){
                horizontal=new short[before.Length];vertical=new short[before.Length];
                for(int p=w;p<before.Length-w;p++){
                    horizontal[p]=(short)(before[p+1]-before[p-1]);
                    vertical[p]=(short)(before[p+w]-before[p-w]);
                }
                int k=0;
                for(int y=-6;y<=6;y+=3)for(int x=-6;x<=6;x+=3)offsets[k++]=y*w+x;
            }
            internal void Sample(byte[] now,int centre,int w){
                for(int k=0;k<offsets.Length;k++){
                    int p=centre+offsets[k];
                    patchX[k]=(short)(now[p+1]-now[p-1]);patchY[k]=(short)(now[p+w]-now[p-w]);
                }
            }
            internal int CentreError(int p){
                return Magnitude(horizontal[p]-patchX[12])+Magnitude(vertical[p]-patchY[12]);
            }
            // Gradient differences fit in [-510,510]. Branchless absolute
            // values keep irregular, moving textures inexpensive to compare.
            static int Magnitude(int delta){
                int sign=delta>>31;
                return (delta^sign)-sign;
            }
            internal int Difference(int p,int cutoff){
                int diff=0;
                for(int k=0;k<offsets.Length;k++){
                    int q=p+offsets[k];
                    diff+=Magnitude(horizontal[q]-patchX[k])+Magnitude(vertical[q]-patchY[k]);
                    if(diff>=cutoff)break;
                }
                return diff;
            }
            internal bool UniqueAtRest(int x,int y,int width,int radius,int still,Func<int,int,bool> visible){
                // Use the same margin as a moving match. A stationary seam
                // or repeating tile can look identical after a camera shift.
                int cutoff=1+(int)((still+60)/.87);
                for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++){
                    if(dx==0&&dy==0)continue;
                    int p=(y-dy)*width+x-dx;
                    if(CentreError(p)>=cutoff||visible!=null&&!visible(x-dx,y-dy))continue;
                    if(Difference(p,cutoff)<cutoff)return false;
                }
                return true;
            }
        }
        internal static void Flow(RetinalField field,byte[] before,byte[] now,double dt,
            Func<int,int,bool> earlierPatch=null,Func<int,int,bool> currentPatch=null){
            int w=field.Width,h=field.Height;
            const int radius=12,side=2*radius+1;
            short[] lower=null;
            MotionGradients gradients=null;
            for(int y=20;y<h-20;y+=14)for(int x=20;x<w-20;x+=14){
                // Both the still reference and any displaced candidate must
                // have been visible. Padding at an occluder is not texture.
                if(currentPatch!=null&&!currentPatch(x,y)||earlierPatch!=null&&!earlierPatch(x,y))continue;
                int i=y*w+x,still=Cost(before,now,i,i,w,Int32.MaxValue);
                if(still<420){
                    if(!Textured(now,i,w))continue;
                    if(gradients==null)gradients=new MotionGradients(before,w);
                    gradients.Sample(now,i,w);
                    if(gradients.UniqueAtRest(x,y,w,radius,still,earlierPatch))
                        field.StationaryTexture.Add(new Point(x,y));
                    continue;
                }
                if(gradients==null)gradients=new MotionGradients(before,w);
                if(lower==null)lower=new short[side*side];
                gradients.Sample(now,i,w);
                // Try the closest centre gradient first to tighten the bound.
                // Every other visible displacement still competes on the full patch.
                int seed=-1,smallest=Int32.MaxValue,k=0;
                for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++,k++){
                    if(dx==0&&dy==0||earlierPatch!=null&&!earlierPatch(x-dx,y-dy)){lower[k]=short.MaxValue;continue;}
                    int p=i-dy*w-dx;
                    int bound=gradients.CentreError(p);
                    lower[k]=(short)bound;
                    if(bound<smallest){smallest=bound;seed=k;}
                }
                if(seed<0)continue;
                int bx=seed%side-radius,by=seed/side-radius;
                int best=gradients.Difference(i-by*w-bx,Int32.MaxValue),second=still;
                if(best>still){second=best;best=still;bx=by=0;}
                int cutoff=RivalCutoff(still,best,second);
                for(k=0;k<lower.Length;k++){
                    if(k==seed||lower[k]==short.MaxValue||lower[k]>=cutoff)continue;
                    int dx=k%side-radius,dy=k/side-radius;
                    int loss=gradients.Difference(i-dy*w-dx,cutoff);
                    if(loss>=cutoff)continue;
                    if(loss<best){second=best;best=loss;bx=dx;by=dy;}
                    else second=loss;
                    if(second*.87<=60)break;
                    cutoff=RivalCutoff(still,best,second);
                }
                if(best<still*.57&&best+60<second*.87&&!ExposureFits(before,now,i,w))
                    field.Flow.Add(new FlowSample(x,y,bx,by,dt));
            }
        }
    }
}
