using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;

namespace Tunek
{
    // A field can be unresolved even after every candidate has been
    // removed. Keep that fact outside the array of identifiable objects.
    internal struct RoomObservation
    {
        internal readonly RoomItem[] Items;
        internal readonly bool Unresolved,LostAtDelivery,LostMember;
        internal RoomObservation(RoomItem[] items,bool unresolved=false,bool lostAtDelivery=false,bool lostMember=false){
            Items=items;LostAtDelivery=lostAtDelivery;LostMember=lostMember;
            Unresolved=unresolved||items.Length>0&&items[0].FieldHasUnresolvedObjects;
        }
    }

    internal sealed class RoomItem
    {
        public int Class;public double X,Y;
        internal double[] Attributes,Contour;
        internal uint ContourSupport;
        internal Rectangle Bounds;
        Size sourceSize;
        // Half-extents on the same -1..1 camera axes as X and Y.
        // Even a clipped silhouette locates its visible patch, while its
        // full extent remains unknown to the stationary-background test.
        internal SizeF? VisibleExtent;
        internal bool Clipped;
        // A rectangle in width/height space, independent of screen position.
        // Keep one pixel of uncertainty per dimension and the allowance for
        // storing a normalized extent at single precision.
        internal System.Windows.Rect ExtentRange {get{
            if(Clipped||!VisibleExtent.HasValue||Bounds.Width<=0||Bounds.Height<=0)return System.Windows.Rect.Empty;
            var size=VisibleExtent.Value;
            if(!(size.Width>0&&size.Width<=1&&size.Height>0&&size.Height<=1))return System.Windows.Rect.Empty;
            double dx=(double)size.Width/Bounds.Width+5e-8,dy=(double)size.Height/Bounds.Height+5e-8;
            return new System.Windows.Rect(size.Width-dx,size.Height-dy,2*dx,2*dy);
        }}
        internal static double? AreaIn(System.Windows.Rect range){
            if(range.IsEmpty)return null;
            return (range.X+.5*range.Width)*(range.Y+.5*range.Height);
        }
        internal System.Windows.Rect AgreedExtents(RoomItem other){
            return System.Windows.Rect.Intersect(ExtentRange,other.ExtentRange);
        }
        internal double? AgreedArea(RoomItem other){
            return AreaIn(AgreedExtents(other));
        }
        internal static double? MeasuredAreaChange(System.Windows.Rect prior,System.Windows.Rect current){
            var before=AreaIn(prior);var after=AreaIn(current);
            if(!before.HasValue||!after.HasValue)return null;
            double a=before.Value,b=after.Value;
            // Both widths and heights are stored as floats. Equal apparent
            // areas can round differently when their aspect ratios differ.
            if(Math.Abs(a-b)<=2e-7*Math.Max(a,b))return 0;
            var smaller=a<b?prior:current;
            var larger=a<b?current:prior;
            double upper=smaller.Right*smaller.Bottom;
            double lower=Math.Max(0,larger.Left)*Math.Max(0,larger.Top);
            if(upper>=lower)return null;
            return (b-a)/(a+b);
        }
        internal RoomItem[] Twins;
        internal bool AppearanceDeferred;
        // All members share the camera coordinates of the unresolved patches.
        // Null means the field was clear. An empty array records uncertainty
        // whose location is unknown, so it cannot clear a local observation.
        static readonly Rectangle[] unknownLocations=new Rectangle[0];
        internal Rectangle[] UnresolvedBounds {get;private set;}
        internal bool FieldHasUnresolvedObjects {get{return UnresolvedBounds!=null;}}
        internal bool UnresolvedAt(Rectangle place){
            return UnresolvedBounds!=null&&(UnresolvedBounds.Length==0||UnresolvedBounds.Any(box=>box.IntersectsWith(place)));
        }
        internal RoomItem WithUnresolvedField(Rectangle[] bounds=null){
            bounds=bounds??unknownLocations;
            if(UnresolvedBounds==bounds)return this;
            var item=(RoomItem)MemberwiseClone();item.UnresolvedBounds=bounds;
            if(Twins!=null)item.Twins=Twins.Select(t=>t.WithUnresolvedField(bounds)).ToArray();
            else if(item.UnresolvedAt(Bounds)){
                // The detector locates this candidate, but pooled colour and
                // outline cannot identify which overlapping surface supplied
                // the pixels. Keep the location until a clear measurement.
                item.AppearanceDeferred=true;item.Attributes=null;
                item.Contour=null;item.ContourSupport=0;
            }else if(item.ContourSupport!=0&&(item.ContourSupport&~Silhouette.BackgroundMask(Bounds,bounds))!=0){
                // At delivery only the contour and its measured support
                // survive. A newly disputed reference colour cannot be refit.
                item.Contour=null;item.ContourSupport=0;
            }
            return item;
        }
        internal double? MotionDirection;
        internal RoomItem WithoutContour(){
            var visible=(RoomItem)MemberwiseClone();
            visible.Contour=null;visible.ContourSupport=0;
            return visible;
        }
        internal RoomItem WithoutFullExtent(){
            if(Clipped&&Contour==null&&!MotionDirection.HasValue)return this;
            var visible=(RoomItem)MemberwiseClone();
            visible.Clipped=true;visible.Contour=null;visible.ContourSupport=0;visible.MotionDirection=null;
            if(Attributes!=null){
                visible.Attributes=new double[Appearance.Width];
                Array.Copy(Attributes,visible.Attributes,Appearance.Hues);
            }
            return visible;
        }
        internal RoomItem VisibleTwins(RoomItem first,RoomItem second){
            if(first==Twins[0]&&second==Twins[1])return this;
            var visible=(RoomItem)MemberwiseClone();
            visible.Twins=new[]{first,second};
            return visible;
        }
        internal bool SpatiallySeparate(RoomItem other){
            if(!VisibleExtent.HasValue||!other.VisibleExtent.HasValue)return false;
            if(!sourceSize.IsEmpty&&!other.sourceSize.IsEmpty){
                // Detector boxes have exclusive right and bottom edges. A
                // shared boundary has no pixel area, even across resolutions.
                return Apart(Bounds.Left,Bounds.Right,sourceSize.Width,other.Bounds.Left,other.Bounds.Right,other.sourceSize.Width)||
                    Apart(Bounds.Top,Bounds.Bottom,sourceSize.Height,other.Bounds.Top,other.Bounds.Bottom,other.sourceSize.Height);
            }
            var here=VisibleExtent.Value;var there=other.VisibleExtent.Value;
            // Sizes are single precision. Only a positive gap beyond rounding
            // rules out shared image area between the two observations.
            const double tolerance=1e-6;
            return Math.Abs(X-other.X)>(double)here.Width+there.Width+tolerance||
                Math.Abs(Y-other.Y)>(double)here.Height+there.Height+tolerance;
        }
        static bool Apart(int start,int end,int span,int otherStart,int otherEnd,int otherSpan){
            return (long)end*otherSpan<=(long)otherStart*span||(long)otherEnd*span<=(long)start*otherSpan;
        }
        internal static RoomItem MeasureBox(Bitmap image,Rectangle r,int kind,bool measure,EyeRoom room=null,Rectangle[] unresolved=null){
            r=Rectangle.Intersect(r,new Rectangle(0,0,image.Width,image.Height));
            var item=new RoomItem{Class=kind,Bounds=r,sourceSize=image.Size,X=1-2*(r.Left+r.Width*.5)/image.Width,Y=1-2*(r.Top+r.Height*.5)/image.Height};
            if(r.Width>0&&r.Height>0){
                item.VisibleExtent=new SizeF((float)r.Width/image.Width,(float)r.Height/image.Height);
                item.Clipped=r.Left==0||r.Top==0||r.Right==image.Width||r.Bottom==image.Height||room!=null&&!room.FullyVisible(r);
            }
            if(measure){
                item.Attributes=Appearance.Measure(image,r,!item.Clipped);
                if(!item.Clipped)item.Contour=Silhouette.Measure(image,r,room,out item.ContourSupport,unresolved);
            }
            return item;
        }
        internal static RoomItem MeasureGroup(Bitmap image,BirdDetector.Proposal box,EyeRoom room=null,bool appearance=true,Rectangle[] unresolved=null){
            var item=MeasureBox(image,box.Bounds,box.Class,appearance&&!box.Multiple,room,unresolved);
            item.AppearanceDeferred=!appearance&&(!box.Multiple||!box.Partner.IsEmpty);
            if(box.Multiple&&!box.Partner.IsEmpty){
                var a=MeasureBox(image,box.Bounds,box.Class,appearance,room,unresolved);
                var b=MeasureBox(image,box.Partner,box.Class,appearance,room,unresolved);
                a.AppearanceDeferred=b.AppearanceDeferred=!appearance;
                // Align sightings independently of detector confidence order.
                item.Twins=a.Bounds.Left<b.Bounds.Left||a.Bounds.Left==b.Bounds.Left&&a.Bounds.Top<b.Bounds.Top?
                    new[]{a,b}:new[]{b,a};
            }
            return item;
        }
        static bool SamePatch(Rectangle a,Rectangle b){
            var common=Rectangle.Intersect(a,b);
            double shared=common.Width*common.Height;
            return shared>.68*(a.Width*a.Height+b.Width*b.Height-shared);
        }
        static bool ConflictingClasses(BirdDetector.Proposal a,BirdDetector.Proposal b){
            if(a.Class==b.Class)return false;
            if(SamePatch(a.Bounds,b.Bounds))return true;
            if(a.Multiple&&SamePatch(a.Partner,b.Bounds))return true;
            return b.Multiple&&(SamePatch(a.Bounds,b.Partner)||a.Multiple&&SamePatch(a.Partner,b.Partner));
        }
        internal static BirdDetector.Proposal[] EyeProposals(BirdDetector.Proposal[] boxes,EyeRoom room){
            Rectangle[] ignored;
            return EyeProposals(boxes,room,out ignored);
        }
        static BirdDetector.Proposal[] EyeProposals(BirdDetector.Proposal[] boxes,EyeRoom room,out Rectangle[] unresolved){
            unresolved=null;
            if(room==null)return boxes;
            var seen=new List<BirdDetector.Proposal>();
            var uncertain=new HashSet<Rectangle>();
            foreach(var box in boxes){
                bool partial;
                var view=room.VisibleGroup(box,out partial);
                if(partial)uncertain.UnionWith(box.Footprints().Where(room.HasVisiblePixels));
                if(view!=null)seen.Add(view);
            }
            // Resolve competing labels across the entire visible field before
            // allocating the per-frame appearance measurements.
            var clear=new List<BirdDetector.Proposal>();
            foreach(var a in seen.OrderByDescending(box=>box.Confidence)){
                if(seen.Any(b=>ConflictingClasses(a,b)))uncertain.UnionWith(a.Footprints());
                else clear.Add(a);
            }
            if(uncertain.Count>0)unresolved=uncertain.ToArray();
            return clear.ToArray();
        }
        // Array-only geometry checks can inspect the surviving members.
        // The asynchronous path below always retains the field metadata.
        public static RoomItem[] Locate(BirdDetector detector,Bitmap image,EyeRoom room=null)
        {
            return MeasureProposals(detector.Room(image),image,room);
        }
        internal static RoomItem[] MeasureProposals(BirdDetector.Proposal[] candidates,Bitmap image,EyeRoom room){
            return MeasureField(candidates,image,room).Items;
        }
        internal static RoomObservation MeasureField(BirdDetector.Proposal[] candidates,Bitmap image,EyeRoom room){
            const int appearanceBudget=8;
            Rectangle[] unresolved;
            var boxes=EyeProposals(candidates,room,out unresolved);
            var items=new RoomItem[boxes.Length];
            for(int i=0;i<items.Length;i++){
                var box=boxes[i];
                bool appearance=i<appearanceBudget;
                items[i]=MeasureGroup(image,box,room,appearance,unresolved);
                if(unresolved!=null)items[i]=items[i].WithUnresolvedField(unresolved);
                if(!appearance||room==null||box.Multiple||!room.Field.HasPair)continue;
                // A moving patch covered by two proposed labels cannot identify
                // which object moved, even if only one receives an appearance measurement.
                var competing=new List<Rectangle>();
                foreach(var other in candidates){
                    if(other.Class==box.Class)continue;
                    competing.AddRange(other.Footprints());
                }
                items[i].MotionDirection=room.Field.LocalDirection(box.Bounds,competing);
            }
            return new RoomObservation(items,unresolved!=null);
        }
    }

    // One small detached frame at a time. Object inference does not hold up face observations.
    internal sealed class RoomVision:IDisposable
    {
        internal const double SamplePeriod=1.25;
        readonly object gate=new object();
        BirdDetector detector;
        bool busy,stopped;
        DateTime next;
        internal static Bitmap Copy(SoftwareBitmap source)
        {
            using(var rgb=SoftwareBitmap.Convert(source,BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore))
            using(var buffer=rgb.LockBuffer(BitmapBufferAccessMode.Read))
            using(var reference=buffer.CreateReference()){
                var plane=buffer.GetPlaneDescription(0);IntPtr address;uint length;
                ((CameraBufferAccess)(object)reference).GetBuffer(out address,out length);
                if(plane.StartIndex<0||plane.Stride<4*rgb.PixelWidth||
                    (long)plane.StartIndex+(long)(rgb.PixelHeight-1)*plane.Stride+rgb.PixelWidth*4>length)
                    throw new IOException("Kamera kare boyutu uyuşmuyor.");
                using(var view=new Bitmap(rgb.PixelWidth,rgb.PixelHeight,plane.Stride,PixelFormat.Format32bppRgb,IntPtr.Add(address,plane.StartIndex))){
                    double scale=Math.Min(1,512.0/Math.Max(view.Width,view.Height));
                    return new Bitmap(view,Math.Max(1,(int)(view.Width*scale)),Math.Max(1,(int)(view.Height*scale)));
                }
            }
        }
        internal void Offer(EyeRoom room,Action<RoomObservation> publish)
        {
            var at=room.Input.CameraAt;
            lock(gate){if(stopped||busy||at<next)return;busy=true;next=at.AddSeconds(SamplePeriod);}
            Task.Run(delegate{
                try{
                    if(detector==null)detector=new BirdDetector(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets"),false);
                    RoomObservation field;
                    using(var image=room.Field.ForObjects())field=RoomItem.MeasureField(detector.Room(image),image,room);
                    if((DateTime.UtcNow-at).TotalSeconds<2.5)publish(field);
                }catch(Exception){lock(gate)next=DateTime.UtcNow.AddSeconds(20);}
                finally{Finish();}
            });
        }
        void Finish(){lock(gate){busy=false;if(stopped&&detector!=null){detector.Dispose();detector=null;}}}
        public void Dispose(){lock(gate){stopped=true;if(!busy&&detector!=null){detector.Dispose();detector=null;}}}
    }
}
