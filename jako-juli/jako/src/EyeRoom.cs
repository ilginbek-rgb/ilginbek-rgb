using System;
using System.Linq;
using System.Drawing;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Tunek
{
    // Inverse projection rectifies the visible room for upright detectors. Its
    // only pixel source is the depth-tested frame already accepted by cortex.
    internal sealed class EyeRoom
    {
        const int W=SpatialFrame.W,H=SpatialFrame.H;
        internal readonly RetinalField Field;
        readonly int[] visibilitySum;
        readonly byte[] light;
        internal readonly SpatialFrame Input;
        const double FaceCoverage=.94,ObjectCoverage=.82;
        struct ProjectedRow
        {
            readonly SpatialFrame frame;
            readonly double step,fx,fy,fz;
            internal ProjectedRow(SpatialFrame frame,int y){
                this.frame=frame;step=1.82/frame.RoomWidth;
                var eyes=frame.Eyes;
                double dy=(.5*frame.RoomHeight-y-.5)*step;
                fx=eyes.Right.Y*dy+eyes.Right.Z;fy=eyes.Up.Y*dy+eyes.Up.Z;fz=eyes.Forward.Y*dy+eyes.Forward.Z;
            }
            internal int Pixel(int x,out double u,out double v){
                var eyes=frame.Eyes;
                double dx=(.5*frame.RoomWidth-x-.5)*step,z=fz+dx*eyes.Forward.X;
                u=v=0;
                if(z<=.03)return -1;
                double scale=SpatialRetina.Focal/z;
                u=W*.5+scale*(fx+dx*eyes.Right.X);v=H*.5-scale*(fy+dx*eyes.Up.X);
                return u>=0&&u<W&&v>=0&&v<H?(int)v*W+(int)u:-1;
            }
            internal bool Visible(int x,out double u,out double v){
                int pixel=Pixel(x,out u,out v);
                return pixel>=0&&frame.Source[pixel]==7;
            }
        }
        EyeRoom(SpatialFrame frame){
            Input=frame;
            int w=frame.RoomWidth,h=frame.RoomHeight;
            Field=new RetinalField(w,h,RetinalAim.Centre,frame.CameraAt){Acquired=frame.Acquired,CameraTime=frame.CameraTime};
            visibilitySum=new int[(w+1)*(h+1)];light=new byte[w*h];
            var data=Field.Colour;
            for(int y=0;y<h;y++){
                int visibleInRow=0;
                var row=new ProjectedRow(frame,y);
                for(int x=0;x<w;x++){
                    double u,v;
                    int i=y*w+x,j=i*4,s=(y+1)*(w+1)+x+1;
                    data[j+3]=255;
                    visibilitySum[s]=visibilitySum[s-w-1]+visibleInRow;
                    if(row.Visible(x,out u,out v)){
                        int k=(int)v*W+(int)u;
                        visibleInRow++;visibilitySum[s]++;
                        int x0=(int)Math.Floor(u-.5),y0=(int)Math.Floor(v-.5),a=y0*W+x0;
                        if(x0>=0&&x0+1<W&&y0>=0&&y0+1<H&&frame.Source[a]==7&&frame.Source[a+1]==7&&
                            frame.Source[a+W]==7&&frame.Source[a+W+1]==7){
                            double fx0=u-.5-x0,fy0=v-.5-y0;
                            var rgb=frame.Bgr;
                            for(int c=0;c<3;c++){
                                int p=a*4+c,q=p+4*W;
                                data[j+c]=(byte)(.5+(1-fy0)*((1-fx0)*rgb[p]+fx0*rgb[p+4])+
                                    fy0*((1-fx0)*rgb[q]+fx0*rgb[q+4]));
                            }
                        }else for(int c=0;c<3;c++)data[j+c]=frame.Bgr[4*k+c];
                        light[i]=(byte)((77*data[j+2]+150*data[j+1]+29*data[j]+128)>>8);
                        continue;
                    }
                    // Padding is excluded from all votes and flow estimates.
                    data[j]=data[j+1]=data[j+2]=light[i]=96;
                }
            }
        }
        internal static EyeRoom From(SpatialFrame input){
            if(input==null||input.Eyes.Closure>.55||input.Pixels[7]<64||
                input.RoomWidth<=0||input.RoomHeight<=0||input.RoomWidth>512||input.RoomHeight>512)return null;
            return new EyeRoom(input);
        }
        // Recheck an older proposal against the latest gaze, including while
        // a detector is running. This test can only revoke evidence.
        internal enum Coverage { Unknown, Clear, Partial, Covered }
        internal static Coverage Region(SpatialFrame f,Rectangle r,bool measureCover){
            if(f==null||f.Eyes.Closure>.55||f.Pixels[7]<64||f.RoomWidth<=0||r.IsEmpty)return Coverage.Unknown;
            if(measureCover){
                if(r.Width<=0||r.Height<=0||f.RoomWidth>512||f.RoomHeight>512||
                    !new Rectangle(0,0,f.RoomWidth,f.RoomHeight).Contains(r))return Coverage.Unknown;
                if(ClearProjection(f,r))return Coverage.Clear;
                int covered=0;
                for(int y=r.Top;y<r.Bottom;y++){
                    var row=new ProjectedRow(f,y);
                    for(int x=r.Left;x<r.Right;x++){
                        double u,v;int pixel=row.Pixel(x,out u,out v);
                        if(pixel<0)return Coverage.Unknown;
                        if(f.Source[pixel]==7)continue;
                        if(f.Source[pixel]==0||!(f.Distance[pixel]>0)||float.IsInfinity(f.Distance[pixel]))return Coverage.Unknown;
                        covered++;
                    }
                }
                if(covered==0)return Coverage.Clear;
                return 4*covered>=3*r.Width*r.Height?Coverage.Covered:Coverage.Partial;
            }
            // Only a missing pixel in the mandatory core can veto a proposal
            // before counting its visible area. Use the same pixel centres
            // as the acquisition pass, including for even-sized boxes.
            int cx=r.Left+r.Width/2,cy=r.Top+r.Height/2;
            double centreU,centreV;
            return new ProjectedRow(f,cy).Visible(cx,out centreU,out centreV)?Coverage.Clear:Coverage.Unknown;
        }
        internal static bool Within(SpatialFrame f,Rectangle r){return Region(f,r,false)==Coverage.Clear;}
        static Rectangle Core(Rectangle box){
            box.Inflate(-(box.Width/5),-(box.Height/6));
            return box;
        }
        internal static bool FaceWithin(SpatialFrame frame,Rectangle box){
            bool whole;
            return SupportedNow(frame,box,FaceCoverage,out whole);
        }
        internal static bool IdentityWithin(SpatialFrame frame,Rectangle box){
            if(frame==null||frame.Eyes.Closure>.55||frame.Pixels[7]<64||box.Width<1||box.Height<1||
                !new Rectangle(0,0,frame.RoomWidth,frame.RoomHeight).Contains(box))return false;
            var crop=new FaceCrop(box.X,box.Y,box.Width,box.Height,frame.RoomWidth,frame.RoomHeight);
            int last=FaceCrop.Size-1;
            var bounds=Rectangle.FromLTRB(crop.X(0),crop.Y(0),crop.X(last)+1,crop.Y(last)+1);
            if(ClearProjection(frame,bounds))return true;
            // A detector box and its padded square model crop have different footprints.
            int[] columns=new int[FaceCrop.Size];int count=0,lastY=-1;
            for(int i=0;i<FaceCrop.Size;i++){
                int x=crop.X(i);
                if(count==0||x!=columns[count-1])columns[count++]=x;
            }
            for(int i=0;i<FaceCrop.Size;i++){
                int y=crop.Y(i);if(y==lastY)continue;
                lastY=y;var row=new ProjectedRow(frame,y);
                for(int j=0;j<count;j++){
                    double u,v;if(!row.Visible(columns[j],out u,out v))return false;
                }
            }
            return true;
        }
        static bool ClearProjection(SpatialFrame frame,Rectangle box){
            // With all corners in front, extrema of the perspective image
            // of a rectangle occur at its corners. Mixed tiles prove nothing.
            int left=W,top=H,right=-1,bottom=-1;
            for(int j=0;j<2;j++){
                var row=new ProjectedRow(frame,j==0?box.Top:box.Bottom-1);
                for(int i=0;i<2;i++){
                    double u,v;
                    if(!row.Visible(i==0?box.Left:box.Right-1,out u,out v))return false;
                    left=Math.Min(left,(int)u);top=Math.Min(top,(int)v);
                    right=Math.Max(right,(int)u);bottom=Math.Max(bottom,(int)v);
                }
            }
            return frame.AllRoomTiles(left,top,right,bottom);
        }
        static bool SupportedNow(SpatialFrame frame,Rectangle box,double minimum,out bool whole){
            whole=false;
            if(frame==null||box.Width<2||box.Height<2||frame.RoomWidth>512||frame.RoomHeight>512||
                !new Rectangle(0,0,frame.RoomWidth,frame.RoomHeight).Contains(box)||!Within(frame,box))return false;
            if(ClearProjection(frame,box)){whole=true;return true;}
            int total=box.Width*box.Height,seen=total;
            var core=Core(box);
            for(int y=box.Top;y<box.Bottom;y++){
                var row=new ProjectedRow(frame,y);
                for(int x=box.Left;x<box.Right;x++){
                    double u,v;
                    if(!row.Visible(x,out u,out v)&&(--seen<minimum*total||core.Contains(x,y)))return false;
                }
            }
            whole=seen==total;
            return true;
        }
        internal static bool SpeechWithin(SpatialFrame frame,Rectangle box){
            if(frame==null||!SpeakerBinding.IndependentSpeechGrid(box.Width,box.Height)||
                box.X<0||box.Y<0||box.X>frame.RoomWidth-box.Width||box.Y>frame.RoomHeight-box.Height)return false;
            // The voice reference and mouth samples extend to 57% and
            // 87% of the face height. The last rows can be outside Core.
            for(int patch=0;patch<2;patch++)for(int y=0;y<10;y++){
                int sy=SpeakerBinding.ContrastRow(box.Y,box.Height,patch==0?30:60,y);
                var row=new ProjectedRow(frame,sy);
                for(int x=0;x<10;x++){
                    double u,v;
                    if(!row.Visible(SpeakerBinding.ContrastColumn(box.X,box.Width,x),out u,out v))return false;
                }
            }
            return true;
        }
        internal static RoomItem VisiblePart(SpatialFrame f,RoomItem item,bool requireUnseenSibling=false){
            if(item.Twins==null)return VisibleMember(f,item);
            var first=VisibleMember(f,item.Twins[0]);var second=VisibleMember(f,item.Twins[1]);
            if(first!=null&&second!=null)return item.VisibleTwins(first,second);
            // A tracked pair can retain its recognisable member. An incoming
            // observation can supply a singleton only under the acquisition
            // rule: no visible camera pixels from its unresolved sibling.
            if(requireUnseenSibling&&(first!=null||second!=null)&&
                !EntirelyUnseen(f,item.Twins[first==null?0:1].Bounds))return null;
            return first??second;
        }
        internal static RoomItem[] AtDelivery(SpatialFrame frame,RoomItem[] measured){
            return AtDelivery(frame,new RoomObservation(measured)).Items;
        }
        internal static RoomObservation AtDelivery(SpatialFrame frame,RoomObservation observation){
            var measured=observation.Items;
            bool lostMember=observation.LostMember;
            var visible=new System.Collections.Generic.List<RoomItem>();
            var acquired=measured.Select(i=>i.UnresolvedBounds).Where(bounds=>bounds!=null).Distinct().ToArray();
            var lost=new System.Collections.Generic.List<Rectangle>();
            foreach(var item in measured){
                var part=VisiblePart(frame,item,requireUnseenSibling:true);
                if(part!=null){
                    // Two objects of one class can become a single visible
                    // member without losing the class itself.
                    if(item.Twins!=null&&part.Twins==null)lostMember=true;
                    visible.Add(part);
                }
                else if(item.Twins==null){
                    if(!EntirelyUnseen(frame,item.Bounds))lost.Add(item.Bounds);
                }else{
                    foreach(var member in item.Twins)if(!EntirelyUnseen(frame,member.Bounds))lost.Add(member.Bounds);
                }
            }
            if(acquired.Length>0||lost.Count>0){
                var bounds=acquired.FirstOrDefault(b=>b.Length==0);
                if(bounds==null)bounds=acquired.Length==1&&lost.Count==0?acquired[0]:
                    acquired.SelectMany(b=>b).Concat(lost).Distinct().ToArray();
                for(int i=0;i<visible.Count;i++)visible[i]=visible[i].WithUnresolvedField(bounds);
            }
            // A whole candidate can disappear after capture. Do not mark
            // an invisible patch as a local competitor, but do not use
            // this delivery to prove absence in the original image either.
            return new RoomObservation(visible.ToArray(),observation.Unresolved||acquired.Length>0||lost.Count>0,
                observation.LostAtDelivery||visible.Count<measured.Length,lostMember);
        }
        static bool EntirelyUnseen(SpatialFrame frame,Rectangle box){
            if(frame==null)return true;
            if(box.Width<2||box.Height<2||!new Rectangle(0,0,frame.RoomWidth,frame.RoomHeight).Contains(box))return false;
            for(int y=box.Top;y<box.Bottom;y++){
                var row=new ProjectedRow(frame,y);
                for(int x=box.Left;x<box.Right;x++){
                    double u,v;
                    if(row.Visible(x,out u,out v))return false;
                }
            }
            return true;
        }
        static RoomItem VisibleMember(SpatialFrame frame,RoomItem item){
            bool whole;
            if(!SupportedNow(frame,item.Bounds,ObjectCoverage,out whole))return null;
            if(!whole)return item.WithoutFullExtent();
            if(item.Contour==null||item.ContourSupport==0)return item;
            int seen=0,margin=Silhouette.Margin(item.Bounds);
            for(int i=0;i<32;i++){
                if((item.ContourSupport&(1u<<i))==0)continue;
                var point=Silhouette.RingPoint(item.Bounds,margin,i);
                double u,v;
                if(new ProjectedRow(frame,point.Y).Visible(point.X,out u,out v)&&++seen>=Silhouette.BackgroundMinimum)return item;
            }
            return item.WithoutContour();
        }
        internal bool Supports(Rectangle box,bool face=false){
            bool unseen;
            return Supports(box,face,out unseen);
        }
        bool Supports(Rectangle box,bool face,out bool unseen){
            unseen=false;
            int w=Field.Width,h=Field.Height;
            if(box.Width<2||box.Height<2||!new Rectangle(0,0,w,h).Contains(box))return false;
            int seen=VisiblePixels(box.Left,box.Top,box.Right,box.Bottom);
            unseen=seen==0;
            if(seen<(face?FaceCoverage:ObjectCoverage)*(box.Width*box.Height))return false;
            // In particular, an occluder through the eyes or mouth cannot be
            // used as motion of a speaker or as an identity feature.
            return FullyVisible(Core(box));
        }
        internal bool Supports(BitmapBounds box){
            return Supports(new Rectangle((int)box.X,(int)box.Y,(int)box.Width,(int)box.Height),true);
        }
        internal BirdDetector.Proposal VisibleGroup(BirdDetector.Proposal box){
            bool ignored;
            return VisibleGroup(box,out ignored);
        }
        internal bool HasVisiblePixels(Rectangle box){
            box.Intersect(new Rectangle(0,0,Field.Width,Field.Height));
            return box.Width>0&&box.Height>0&&VisiblePixels(box.Left,box.Top,box.Right,box.Bottom)>0;
        }
        internal BirdDetector.Proposal VisibleGroup(BirdDetector.Proposal box,out bool unresolved){
            unresolved=false;
            bool firstUnseen,secondUnseen;
            bool first=Supports(box.Bounds,false,out firstUnseen);
            if(!box.Multiple){
                if(!first)unresolved=HasVisiblePixels(box.Bounds);
                return first?box:null;
            }
            if(box.Partner.IsEmpty){
                unresolved=box.UnresolvedBounds==null?HasVisiblePixels(box.Bounds):box.UnresolvedBounds.Any(HasVisiblePixels);
                return null;
            }
            bool second=Supports(box.Partner,false,out secondUnseen);
            if(first&&second)return box;
            if(first&&secondUnseen)return new BirdDetector.Proposal{Class=box.Class,Bounds=box.Bounds,Confidence=box.Confidence};
            if(second&&firstUnseen)return new BirdDetector.Proposal{Class=box.Class,Bounds=box.Partner,Confidence=box.PartnerConfidence};
            unresolved=HasVisiblePixels(box.Bounds)||HasVisiblePixels(box.Partner);
            return null;
        }
        internal void MotionAfter(EyeRoom earlier){
            Field.HasPair=false;Field.Flow.Clear();Field.StationaryTexture.Clear();
            if(earlier==null||earlier.Field.Width!=Field.Width||earlier.Field.Height!=Field.Height)return;
            var before=earlier.Input;
            if(!(Input.Acquired>before.Acquired)||!CameraTimeline.WithinGap(Input.Acquired,before.Acquired,.8)||
                Input.CameraAt<=before.CameraAt||(Input.CameraAt-before.CameraAt).TotalSeconds>.9)return;
            // A closely delivered pair can still span a real device interval.
            // Never subtract a device timestamp from a host timestamp.
            if(Input.CameraTime.HasValue!=before.CameraTime.HasValue)return;
            double dt=Input.Acquired-before.Acquired;
            if(Input.CameraTime.HasValue){
                if(before.CameraTime.Value<TimeSpan.Zero||Input.CameraTime.Value<=before.CameraTime.Value)return;
                dt=(Input.CameraTime.Value-before.CameraTime.Value).TotalSeconds;
                if(dt<.04||dt>.8)return;
            }else if(!VisualClock.By(before.Acquired+.04,Input.Acquired))return;
            Field.HasPair=true;
            Retina.Flow(Field,earlier.light,light,dt,earlier.Patch,Patch);
        }
        int VisiblePixels(int left,int top,int right,int bottom){
            int stride=Field.Width+1;
            return visibilitySum[bottom*stride+right]-visibilitySum[top*stride+right]
                -visibilitySum[bottom*stride+left]+visibilitySum[top*stride+left];
        }
        internal bool FullyVisible(Rectangle box){
            return box.Width>0&&box.Height>0&&box.Left>=0&&box.Top>=0&&box.Right<=Field.Width&&box.Bottom<=Field.Height&&
                VisiblePixels(box.Left,box.Top,box.Right,box.Bottom)==box.Width*box.Height;
        }
        bool Patch(int x,int y){
            const int r=Retina.PatchRadius,diameter=2*r+1;
            return VisiblePixels(x-r,y-r,x+r+1,y+r+1)==diameter*diameter;
        }
        internal SoftwareBitmap Image(){
            var image=new SoftwareBitmap(BitmapPixelFormat.Bgra8,Field.Width,Field.Height,BitmapAlphaMode.Ignore);
            try{
                using(var writer=new DataWriter()){writer.WriteBytes(Field.Colour);image.CopyFromBuffer(writer.DetachBuffer());}
                return image;
            }catch{image.Dispose();throw;}
        }
    }
}
