using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using Forms=System.Windows.Forms;
using Windows.AI.MachineLearning;

namespace Tunek
{
    public sealed class BirdRecognizer : IDisposable
    {
        readonly Inference model;
        public BirdRecognizer(string file){
            model=new Inference(file);
        }
        public double Probability(Bitmap photo)
        {
            const int size=224,plane=size*size;
            var input=new float[3*plane];
            using(var bmp=new Bitmap(size,size,PixelFormat.Format24bppRgb)){
                using(var g=Graphics.FromImage(bmp)){
                    g.Clear(Color.FromArgb(172,174,166));g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    int side=Math.Max(1,Math.Min(photo.Width,photo.Height)*7/8);
                    g.DrawImage(photo,new Rectangle(0,0,size,size),new Rectangle((photo.Width-side)/2,(photo.Height-side)/2,side,side),GraphicsUnit.Pixel);
                }
                var data=bmp.LockBits(new Rectangle(0,0,size,size),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                try{var bytes=new byte[data.Stride*size];Marshal.Copy(data.Scan0,bytes,0,bytes.Length);
                    for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                        int j=y*size+x,p=y*data.Stride+x*3;
                        input[j]=(bytes[p+2]/255f-.485f)/.229f;
                        input[plane+j]=(bytes[p+1]/255f-.456f)/.224f;
                        input[2*plane+j]=(bytes[p]/255f-.406f)/.225f;
                    }
                }finally{bmp.UnlockBits(data);}
            }
            var values=model.Evaluate(input,size)[0];float max=values.Max();
            double sum=0,parrots=0;
            for(int i=0;i<values.Length;i++){
                double p=Math.Exp(values[i]-max);sum+=p;if(i>=87&&i<=90)parrots+=p;
            }
            return parrots/sum;
        }
        public void Dispose(){model.Dispose();}
    }

    public sealed class ScreenSense
    {
        public bool Active {get;private set;}
        public bool Seen {get;private set;}
        public bool HasFrame {get;private set;}
        public string Status="Ekran algısı kapalı";
        public Rectangle Location {get;private set;}
        readonly FlockTracker tracker=new FlockTracker();
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
        internal int Detections {get;private set;}
        internal DateTime ScanStartedUtc {get;private set;}
        internal PerchSight[] Supports=new PerchSight[0];
        internal Func<NeighbourHabitat[]> SupportGeometry;
        internal PeerTrack[] Visible {get{return tracker.Visible;}}
        internal object PreviewOwner;
        internal Dictionary<ParrotSight,PeerCrop> Previews;
        CancellationTokenSource running;
        public void Stop(){
            if(running!=null)running.Cancel();running=null;Active=false;ForgetFrame();Status="Ekran algısı kapalı";
        }
        void ForgetFrame(){
            Previews=null;
            HasFrame=false;Seen=false;Detections=0;Supports=new PerchSight[0];tracker.Clear();Location=Rectangle.Empty;
        }
        public void Observe(Rectangle? found){
            ObserveAll(found.HasValue?new[]{new ParrotSight{Bounds=found.Value}}:new ParrotSight[0]);
        }
        internal void ObserveAll(IList<ParrotSight> items){
            HasFrame=true;Detections=items.Count;tracker.Update(items,clock.Elapsed.TotalSeconds);var visible=Visible;Seen=visible.Length>0;
            Location=Seen?visible[0].Sight.Bounds:Rectangle.Empty;
            Status=Seen?"Ekranda papağan görüyor":"Ekranı izliyor";
        }
        public static void Mask(Bitmap bmp,Rectangle monitor,IEnumerable<Rectangle> exclusions){
            using(var g=Graphics.FromImage(bmp))foreach(var bounds in exclusions){
                var cut=Rectangle.Intersect(bounds,monitor);if(cut.IsEmpty)continue;
                cut.Offset(-monitor.X,-monitor.Y);g.FillRectangle(Brushes.DimGray,cut);
            }
        }
        [DllImport("user32.dll",SetLastError=true)]static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr window,IntPtr dc);
        [DllImport("gdi32.dll",SetLastError=true)]static extern bool BitBlt(IntPtr target,int x,int y,int w,int h,IntPtr source,int sx,int sy,uint operation);
        static void Capture(Graphics target,Rectangle bounds){
            var source=GetDC(IntPtr.Zero);
            if(source==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
            try{
                var dc=target.GetHdc();
                try{if(!BitBlt(dc,0,0,bounds.Width,bounds.Height,source,bounds.X,bounds.Y,0x40CC0020))
                    throw new System.ComponentModel.Win32Exception();}
                finally{target.ReleaseHdc(dc);}
            }finally{ReleaseDC(IntPtr.Zero,source);}
        }
        internal static ParrotSight[] Scan(BirdDetector detector,Rectangle[] screens,Rectangle[] exclude,CancellationToken cancel,
            NeighbourHabitat[] supports=null,List<PerchSight> edges=null,Dictionary<ParrotSight,PeerCrop> previews=null){
            return ScanFrames(screens,exclude,cancel,supports,edges,Capture,detector.FindOnMonitor,previews);
        }
        sealed class MonitorFrame {
            internal Bitmap Pixels;internal Rectangle Bounds;internal DateTime At;internal double Scale;
        }
        internal static ParrotSight[] ScanFrames(Rectangle[] screens,Rectangle[] exclude,CancellationToken cancel,
            NeighbourHabitat[] supports,List<PerchSight> edges,Action<Graphics,Rectangle> capture,
            Func<Bitmap,Rectangle,CancellationToken,ParrotSight[]> detect,Dictionary<ParrotSight,PeerCrop> previews=null){
            var frames=new List<MonitorFrame>();var results=new List<ParrotSight>();
            try{
                // Sample every monitor before inference can delay the capture of a neighbouring monitor.
                foreach(var r in screens){
                    cancel.ThrowIfCancellationRequested();
                    using(var desktop=new Bitmap(r.Width,r.Height,PixelFormat.Format24bppRgb)){
                        using(var g=Graphics.FromImage(desktop))capture(g,r);
                        var at=DateTime.UtcNow;Mask(desktop,r,exclude);
                        if(supports!=null&&edges!=null)foreach(var support in supports)
                            edges.AddRange(PerchSight.VisibleRuns(desktop,r,support,at));
                        double k=Math.Min(1,2160.0/Math.Max(r.Width,r.Height));
                        frames.Add(new MonitorFrame{Bounds=r,Scale=k,At=at,
                            Pixels=new Bitmap(desktop,Math.Max(1,(int)(r.Width*k)),Math.Max(1,(int)(r.Height*k)))});
                    }
                }
                foreach(var frame in frames){
                    cancel.ThrowIfCancellationRequested();
                    foreach(var hit in detect(frame.Pixels,frame.Bounds,cancel)){
                        var p=hit.Bounds;var r=frame.Bounds;double k=frame.Scale;
                        hit.Bounds=new Rectangle(r.Left+(int)(p.X/k),r.Top+(int)(p.Y/k),(int)Math.Ceiling(p.Width/k),(int)Math.Ceiling(p.Height/k));
                        if(previews!=null){
                            var crop=PeerCrop.Read(frame.Pixels,p,frame.At);
                            if(crop!=null){crop.Bounds=hit.Bounds;previews[hit]=crop;}
                        }
                        hit.CapturedUtc=frame.At;results.Add(hit);
                    }
                }
                return results.ToArray();
            }finally{foreach(var frame in frames)frame.Pixels.Dispose();}
        }
        static bool DesktopUnavailable(Exception error){
            var win=error as System.ComponentModel.Win32Exception;
            if(win!=null)return win.NativeErrorCode==5||win.NativeErrorCode==6||win.NativeErrorCode==170||win.NativeErrorCode==1400;
            return error is UnauthorizedAccessException||error.HResult==unchecked((int)0x80070005);
        }
        // Keep the consented session alive across temporary desktop access failures.
        // No capture result means neither an absent bird nor evidence about a sound.
        internal async Task WatchFrames(Func<CancellationToken,Task<ParrotSight[]>> capture,Action<bool> publish,
            Func<int,CancellationToken,Task> wait,CancellationToken token){
            int retryMs=0;
            while(!token.IsCancellationRequested){
                var started=DateTime.UtcNow;
                ParrotSight[] found=null;
                try{found=await capture(token);}
                catch(Exception e){
                    if(token.IsCancellationRequested)return;
                    if(!DesktopUnavailable(e))throw;
                    if(retryMs==0){
                        ForgetFrame();Status="Ekran erişimi bekleniyor · "+e.Message;publish(false);
                    }
                    retryMs=retryMs==0?1800:Math.Min(12000,retryMs*2);
                }
                if(token.IsCancellationRequested)return;
                if(found!=null){
                    retryMs=0;ScanStartedUtc=started;ObserveAll(found);publish(Seen);
                }
                await wait(retryMs>0?retryMs:1800,token);
            }
        }
        public async Task Watch(Func<Rectangle[]> exclude,Action<bool> publish){
            Stop();var tokenSource=new CancellationTokenSource();running=tokenSource;var token=tokenSource.Token;
            Active=true;Status="Ekran algısı hazırlanıyor";
            try{
                using(var detector=await Task.Run(()=>new BirdDetector(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets")))){
                    await WatchFrames(async ct=>{
                        var mask=exclude();var bounds=Forms.Screen.AllScreens.Select(s=>s.Bounds).OrderByDescending(r=>mask.Any(m=>m.IntersectsWith(r))).ToArray();
                        if(bounds.Length==0)throw new System.ComponentModel.Win32Exception(6);
                        var supports=SupportGeometry==null?null:SupportGeometry();
                        var edges=new List<PerchSight>();
                        var owner=PreviewOwner;
                        var previews=owner==null?null:new Dictionary<ParrotSight,PeerCrop>();
                        var hits=await Task.Run(()=>Scan(detector,bounds,mask,ct,supports,edges,previews),ct);
                        if(!ct.IsCancellationRequested){
                            Supports=edges.ToArray();Previews=owner==PreviewOwner?previews:null;
                        }
                        return hits;
                    },publish,Task.Delay,token);
                }
            }catch(OperationCanceledException){}
            catch(Exception e){if(!token.IsCancellationRequested){Stop();Status="Ekran algısı durdu · "+e.Message;publish(false);}}
            finally{if(running==tokenSource)running=null;tokenSource.Dispose();}
        }
    }
}
