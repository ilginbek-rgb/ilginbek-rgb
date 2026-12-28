using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Windows.AI.MachineLearning;

namespace Tunek
{
    // NanoDet proposes visible bird locations. MobileNet validates the parrot family on the crop.
    public sealed class BirdDetector:IDisposable
    {
        readonly Inference model;
        readonly BirdRecognizer verifier;
        const int Size=416,Plane=Size*Size;
        internal sealed class Proposal {
            public Rectangle Bounds,Partner;
            public float Confidence,PartnerConfidence;
            public int Class;public bool Multiple;
            internal Rectangle[] UnresolvedBounds;
            internal IEnumerable<Rectangle> Footprints(){
                if(UnresolvedBounds!=null){
                    foreach(var box in UnresolvedBounds)yield return box;
                }else{
                    yield return Bounds;
                    if(Multiple&&!Partner.IsEmpty)yield return Partner;
                }
            }
        }
        public BirdDetector(string folder):this(folder,true){}
        internal BirdDetector(string folder,bool verifyParrots){
            model=new Inference(Path.Combine(folder,"nanodet.onnx"));
            try{if(verifyParrots)verifier=new BirdRecognizer(Path.Combine(folder,"mobilenetv2-12.onnx"));}
            catch{model.Dispose();throw;}
        }
        static double Distance(float[] boxes,int offset){
            float peak=boxes[offset];for(int i=1;i<8;i++)peak=Math.Max(peak,boxes[offset+i]);
            double sum=0,moment=0;for(int i=0;i<8;i++){double p=Math.Exp(boxes[offset+i]-peak);sum+=p;moment+=p*i;}return moment/sum;
        }
        List<Proposal> Locate(Bitmap image,Rectangle tile,bool room=false){
            double scale=Math.Min(Size/(double)tile.Width,Size/(double)tile.Height);
            int w=(int)Math.Round(tile.Width*scale),h=(int)Math.Round(tile.Height*scale),ox=(Size-w)/2,oy=(Size-h)/2;
            var input=new float[Plane*3];
            using(var target=new Bitmap(Size,Size,PixelFormat.Format24bppRgb)){
                using(var g=Graphics.FromImage(target)){g.Clear(Color.Black);g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(image,new Rectangle(ox,oy,w,h),tile,GraphicsUnit.Pixel);}
                var b=target.LockBits(new Rectangle(0,0,Size,Size),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                try{var rgb=new byte[b.Stride*Size];Marshal.Copy(b.Scan0,rgb,0,rgb.Length);
                    for(int i=0;i<Plane;i++){input[i]=(rgb[3*i+2]-103.53f)/57.375f;input[i+Plane]=(rgb[3*i+1]-116.28f)/57.12f;input[i+2*Plane]=(rgb[3*i]-123.675f)/58.395f;}
                }finally{target.UnlockBits(b);}
            }
            var classes=new Dictionary<int,float[]>();var boxes=new Dictionary<int,float[]>();
            var outputs=model.Evaluate(input,Size);
            for(int i=0;i<outputs.Length;i++){
                int channels=model.Channels(i);var v=outputs[i];
                if(channels==80)classes[v.Length/channels]=v;else if(channels==32)boxes[v.Length/channels]=v;
            }
            var candidates=new List<Proposal>();
            foreach(var pair in classes){
                int count=pair.Key,grid=(int)Math.Round(Math.Sqrt(count)),stride=(int)Math.Round(Size/(double)grid);
                float[] reg;if(!boxes.TryGetValue(count,out reg))continue;
                for(int i=0;i<count;i++){
                    int kind=14,offset=i*80;
                    if(room){
                        // Person identity has its own consent and sensor. Consider visible objects here.
                        kind=1;for(int k=2;k<80;k++)if(pair.Value[offset+k]>pair.Value[offset+kind])kind=k;
                    }
                    float score=pair.Value[offset+kind];if(score<(room?.40:.25))continue;
                    double cx=(i%grid)*stride+(stride-1)*.5,cy=(i/grid)*stride+(stride-1)*.5;
                    var rect=Rectangle.FromLTRB(tile.Left+(int)((cx-Distance(reg,32*i)*stride-ox)/scale),
                        tile.Top+(int)((cy-Distance(reg,32*i+8)*stride-oy)/scale),
                        tile.Left+(int)((cx+Distance(reg,32*i+16)*stride-ox)/scale),
                        tile.Top+(int)((cy+Distance(reg,32*i+24)*stride-oy)/scale));
                    rect.Intersect(tile);if(rect.Width>=16&&rect.Height>=16)candidates.Add(new Proposal{Bounds=rect,Confidence=score,Class=kind});
                }
            }
            return candidates.OrderByDescending(c=>c.Confidence).ToList();
        }
        internal Proposal[] Room(Bitmap image){
            var bounds=new Rectangle(0,0,image.Width,image.Height);
            return Locate(image,bounds,true).GroupBy(p=>p.Class).Select(RoomGroup).ToArray();
        }
        internal static Proposal RoomGroup(IEnumerable<Proposal> ordered){
            // Overlap alone cannot distinguish detector jitter from two
            // partly occluding objects. Only measure an unambiguous cluster.
            var first=ordered.First();
            var group=new Proposal{Class=first.Class,Bounds=first.Bounds,Confidence=first.Confidence,Multiple=true};
            var primary=new HashSet<Rectangle>{first.Bounds};var secondary=new HashSet<Rectangle>();
            Proposal second=null;
            foreach(var p in ordered){
                if(primary.Contains(p.Bounds)||secondary.Contains(p.Bounds))continue;
                bool same=SameObjectPatch(first.Bounds,p.Bounds);
                var cluster=same?primary:secondary;var other=same?secondary:primary;
                // Agreement with the highest-ranked box is not transitive.
                // Every member must agree within its cluster, and neither
                // cluster may borrow any of the other one's visible pixels.
                if(other.Any(r=>r.IntersectsWith(p.Bounds))||cluster.Any(r=>!SameObjectPatch(r,p.Bounds))){
                    // Even a lower-ranked member can remain visible when the
                    // first candidate is completely behind the occluder.
                    group.UnresolvedBounds=ordered.Select(view=>view.Bounds).Distinct().ToArray();
                    return group;
                }
                cluster.Add(p.Bounds);
                if(!same&&second==null)second=p;
            }
            group.Multiple=second!=null;
            if(second!=null){
                group.Partner=second.Bounds;
                group.PartnerConfidence=second.Confidence;
            }
            return group;
        }
        static bool SameObjectPatch(Rectangle a,Rectangle b){
            var common=Rectangle.Intersect(a,b);
            // Containment alone does not corroborate the extent of the
            // larger object. Require coverage of both boxes on each axis.
            return common.Width>.60*Math.Max(a.Width,b.Width)&&common.Height>.60*Math.Max(a.Height,b.Height);
        }
        static bool SameBird(Rectangle a,Rectangle b){
            var common=Rectangle.Intersect(a,b);
            return common.Width>.60*Math.Min(a.Width,b.Width)&&common.Height>.60*Math.Min(a.Height,b.Height)
                &&Math.Abs((a.Left+a.Width*.5)-(b.Left+b.Width*.5))<.43*Math.Max(a.Width,b.Width);
        }
        // Small grey parrots on a busy desktop can disappear during the full-screen resize.
        // A compact red patch next to grey plumage proposes a closer view; both models still verify the bird.
        static IEnumerable<Rectangle> PlumageTiles(Bitmap image){
            if(image.Width<590&&image.Height<590)return new Rectangle[0];
            var regions=new List<Tuple<double,Rectangle>>();
            int w=Math.Max(1,image.Width/4),h=Math.Max(1,image.Height/4);
            using(var reduced=new Bitmap(image,w,h)){
                var bits=reduced.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                var rgb=new byte[bits.Stride*h];try{Marshal.Copy(bits.Scan0,rgb,0,rgb.Length);}finally{reduced.UnlockBits(bits);}
                int stride=rgb.Length/h;var red=new bool[w*h];var queue=new Queue<int>();
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int k=y*stride+3*x,r=rgb[k+2],g=rgb[k+1],b=rgb[k];
                    red[y*w+x]=r>=46&&r>1.55*g+5&&r>1.4*b+4;
                }
                for(int i=0;i<red.Length;i++)if(red[i]){
                    int count=0,x0=w,y0=h,x1=0,y1=0;queue.Enqueue(i);red[i]=false;
                    while(queue.Count>0){
                        int p=queue.Dequeue(),x=p%w,y=p/w;count++;
                        x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);
                        for(int yy=Math.Max(0,y-1);yy<=Math.Min(h-1,y+1);yy++)for(int xx=Math.Max(0,x-1);xx<=Math.Min(w-1,x+1);xx++){
                            int j=yy*w+xx;if(red[j]){red[j]=false;queue.Enqueue(j);}
                        }
                    }
                    int extent=Math.Max(x1-x0+1,y1-y0+1);
                    if(count<2||extent<2||extent>30||count>370)continue;
                    int cx=(x0+x1)/2,cy=(y0+y1)/2,grey=0,total=0;
                    for(int yy=Math.Max(0,cy-4*extent);yy<=Math.Min(h-1,cy+extent);yy+=2)
                        for(int xx=Math.Max(0,cx-3*extent);xx<=Math.Min(w-1,cx+3*extent);xx+=2){
                            int k=yy*stride+3*xx,r=rgb[k+2],g=rgb[k+1],b=rgb[k];
                            if(g>39&&g<192&&Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))<28)grey++;total++;
                        }
                    double fraction=grey/(double)Math.Max(1,total);if(fraction<.085)continue;
                    int side=Math.Min(Math.Min(image.Width,image.Height),Math.Min(490,Math.Max(154,extent*34)));
                    var tile=new Rectangle(Math.Max(0,Math.Min(image.Width-side,cx*4-side/2)),
                        Math.Max(0,Math.Min(image.Height-side,cy*4-(int)(side*.64))),side,side);
                    regions.Add(Tuple.Create(fraction*Math.Sqrt(count),tile));
                }
            }
            var output=new List<Rectangle>();
            foreach(var region in regions.OrderByDescending(r=>r.Item1)){
                if(output.Any(existing=>SameBird(existing,region.Item2)))continue;
                output.Add(region.Item2);if(output.Count==10)break;
            }
            return output;
        }
        public Rectangle? Find(Bitmap image,CancellationToken cancel){
            var first=FindAll(image,cancel).FirstOrDefault();return first==null?(Rectangle?)null:first.Bounds;
        }
        sealed class MonitorSearch{
            public int Next;public bool Started;
            public readonly Dictionary<Rectangle,int> Misses=new Dictionary<Rectangle,int>();
            public readonly MotionAttention Motion=new MotionAttention();
            public void Remember(ParrotSight[] hits){
                foreach(var old in Misses.Keys.ToArray()){
                    if(hits.Any(hit=>SameBird(old,hit.Bounds))||++Misses[old]>3)Misses.Remove(old);
                }
                foreach(var hit in hits.Take(6))Misses[hit.Bounds]=0;
                foreach(var stale in Misses.OrderBy(p=>p.Value).Skip(6).ToArray())Misses.Remove(stale.Key);
            }
        }
        readonly Dictionary<Rectangle,MonitorSearch> searches=new Dictionary<Rectangle,MonitorSearch>();
        internal ParrotSight[] FindOnMonitor(Bitmap image,Rectangle monitor,CancellationToken cancel){
            MonitorSearch search;
            if(!searches.TryGetValue(monitor,out search)){search=new MonitorSearch();if(searches.Count>=16)searches.Clear();searches.Add(monitor,search);}
            var details=search.Motion.Changed(image);
            int side=Math.Min(308,Math.Min(image.Width,image.Height));
            foreach(var last in search.Misses.Keys){
                foreach(double margin in new[]{1.9,2.65}){
                    int zoom=Math.Min(Math.Min(image.Width,image.Height),Math.Max(128,(int)(Math.Max(last.Width,last.Height)*margin)));
                    details.Add(new Rectangle(Math.Max(0,Math.Min(image.Width-zoom,last.Left+(last.Width-zoom)/2)),
                        Math.Max(0,Math.Min(image.Height-zoom,last.Top+(last.Height-zoom)/2)),zoom,zoom));
                }
            }
            int nx=Math.Max(1,(int)Math.Ceiling((image.Width-side)/(side*.73))+1);
            int ny=Math.Max(1,(int)Math.Ceiling((image.Height-side)/(side*.73))+1);
            int total=nx*ny,budget=search.Started?7:total;search.Started=true;
            for(int i=0;i<Math.Min(budget,total);i++){
                int cell=search.Next++%total;
                details.Add(new Rectangle(cell%nx*(image.Width-side)/Math.Max(1,nx-1),cell/nx*(image.Height-side)/Math.Max(1,ny-1),side,side));
            }
            search.Next%=total;
            var hits=FindAll(image,cancel,details);
            search.Remember(hits);return hits;
        }
        internal ParrotSight[] FindAll(Bitmap image,CancellationToken cancel){return FindAll(image,cancel,new Rectangle[0]);}
        ParrotSight[] FindAll(Bitmap image,CancellationToken cancel,IEnumerable<Rectangle> details){
            var found=new List<ParrotSight>();
            var full=new Rectangle(0,0,image.Width,image.Height);var tiles=new List<Rectangle>{full};
            int side=Math.Min(850,Math.Min(full.Width,full.Height));
            if(Math.Max(full.Width,full.Height)>side*1.35){
                int nx=Math.Max(1,(int)Math.Ceiling((full.Width-side)/(side*.80))+1),ny=Math.Max(1,(int)Math.Ceiling((full.Height-side)/(side*.80))+1);
                for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)tiles.Add(new Rectangle(i*(full.Width-side)/Math.Max(1,nx-1),j*(full.Height-side)/Math.Max(1,ny-1),side,side));
            }
            tiles.AddRange(PlumageTiles(image));tiles.AddRange(details);
            foreach(var tile in tiles){
                cancel.ThrowIfCancellationRequested();var tried=new List<Rectangle>();
                foreach(var p in Locate(image,tile)){
                    if(tried.Any(r=>SameBird(r,p.Bounds))||found.Any(r=>SameBird(r.Bounds,p.Bounds)))continue;
                    var rect=p.Bounds;int size=(int)(1.18*Math.Max(rect.Width,rect.Height));
                    var crop=new Rectangle(rect.Left+(rect.Width-size)/2,rect.Top+(rect.Height-size)/2,size,size);crop.Intersect(full);
                    using(var sample=image.Clone(crop,PixelFormat.Format24bppRgb))if(verifier.Probability(sample)>=.55||p.Confidence>=.49&&ParrotSight.GreyPlumage(image,rect))
                        found.Add(new ParrotSight{Bounds=rect,Colors=ParrotSight.Pigment(image,rect),Pose=ParrotSight.Posture(image,rect)});
                    tried.Add(rect);if(tried.Count==8)break;
                }
            }
            return found.ToArray();
        }
        public void Dispose(){if(verifier!=null)verifier.Dispose();model.Dispose();}
    }
}
