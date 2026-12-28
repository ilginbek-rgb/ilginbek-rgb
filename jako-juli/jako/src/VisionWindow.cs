using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Gdi=System.Drawing;
using GdiPixels=System.Drawing.Imaging.PixelFormat;

namespace Tunek
{
    // A screen observation is a bounded copy of a detector proposal, never a desktop
    // screenshot. Only current, confirmed tracks reach the spatial input.
    // Visibility is separate from interest. No separate screen capture is requested.
    internal sealed class PeerCrop
    {
        internal byte[] Bytes;
        internal int Width,Height;
        internal Gdi.Rectangle Bounds;
        internal DateTime At;
        internal static PeerCrop Read(Gdi.Bitmap frame,Gdi.Rectangle rect,DateTime at){
            if(rect.Width<8||rect.Height<8||rect.Width>frame.Width/2||rect.Height>frame.Height/2||
                !new Gdi.Rectangle(0,0,frame.Width,frame.Height).Contains(rect))return null;
            try{
                double shrink=Math.Min(1,192.0/Math.Max(rect.Width,rect.Height));
                int w=Math.Max(1,(int)(rect.Width*shrink)),h=Math.Max(1,(int)(rect.Height*shrink));
                using(var crop=new Gdi.Bitmap(w,h,GdiPixels.Format32bppRgb)){
                    using(var g=Gdi.Graphics.FromImage(crop))g.DrawImage(frame,new Gdi.Rectangle(0,0,w,h),rect,Gdi.GraphicsUnit.Pixel);
                    var bytes=new byte[w*h*4];
                    var data=crop.LockBits(new Gdi.Rectangle(0,0,w,h),Gdi.Imaging.ImageLockMode.ReadOnly,GdiPixels.Format32bppRgb);
                    try{for(int y=0;y<h;y++)Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),bytes,y*w*4,w*4);}
                    finally{crop.UnlockBits(data);}
                    return new PeerCrop{At=at,Bytes=bytes,Width=w,Height=h};
                }
            }catch(Exception){return null;}
        }
    }

    // The panel has no scene, inference, camera or capture subscription.
    // It only copies a frame that has already driven the visual cells.
    internal sealed class VisionWindow:Window
    {
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly Func<CareReading> reading;
        readonly Func<string> unavailable;
        readonly SpatialVision input;
        readonly Image view=new Image{Stretch=Stretch.Uniform,IsHitTestVisible=false};
        readonly TextBlock live,direction,detail,wait,activity,recognition,nest;
        readonly RoomTravel room;
        SpatialFrame painted;
        DateTime opened,lastRead;
        internal bool Displaying {get{return IsVisible&&WindowState!=WindowState.Minimized;}}
        internal Gdi.Rectangle DisplayBounds(){
            var a=PointToScreen(new Point(0,0));var b=PointToScreen(new Point(ActualWidth,ActualHeight));
            return Gdi.Rectangle.FromLTRB((int)Math.Floor(a.X),(int)Math.Floor(a.Y),(int)Math.Ceiling(b.X),(int)Math.Ceiling(b.Y));
        }
        static TextBlock Text(string value,double size=13,string colour="#D5E7DF",bool strong=false){
            return new TextBlock {Text=value,FontSize=size,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,
                Foreground=Ink.Brush(colour),TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
        }
        internal VisionWindow(Func<CareReading> read,Func<string> unavailable,SpatialVision input,RoomTravel room=null){
            this.room=room;
            this.reading=read;this.unavailable=unavailable;this.input=input;
            RenderOptions.SetBitmapScalingMode(view,BitmapScalingMode.NearestNeighbor);
            Title="Jako’nun gözünden · Canlı görüş";FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;
            Background=Ink.Brush("#102824");WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Width=Math.Min(1024,SystemParameters.WorkArea.Width);Height=Math.Min(714,SystemParameters.WorkArea.Height);
            MinWidth=Math.Min(720,Width);MinHeight=Math.Min(496,Height);
            using(var icon=JakoIcon.Load(48)){
                Icon=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                Icon.Freeze();
            }
            var root=new DockPanel {Margin=new Thickness(14,13,14,10)};
            var title=new DockPanel {Margin=new Thickness(7,0,7,8)};
            live=Text("Kare bekleniyor",14,"#88E9BF",true);DockPanel.SetDock(live,Dock.Right);title.Children.Add(live);
            title.Children.Add(Text("Görsel ağa giren kare",23,"#FFFFFF",true));DockPanel.SetDock(title,Dock.Top);root.Children.Add(title);
            var summary=new StackPanel {Margin=new Thickness(7,12,7,3)};
            activity=Text("",15,"#FFFFFF",true);detail=Text("");detail.Margin=new Thickness(0,4,0,5);
            recognition=Text("",13,"#9FE7CD",true);recognition.Margin=new Thickness(0,0,0,5);
            recognition.TextWrapping=TextWrapping.Wrap;
            summary.Children.Add(activity);summary.Children.Add(detail);summary.Children.Add(recognition);
            nest=Text("",13,"#EDD4A8");nest.TextWrapping=TextWrapping.Wrap;
            nest.Margin=new Thickness(0,0,0,5);
            nest.ToolTip="Görüntü ve dal, Jako’nun görsel ağından gelir. Ekran taraması ayrı bir ölçümdür. Hedef, giriş dalına rota seçilmesidir. Çizgi, bu oturumda henüz kayıt olmadığı anlamına gelir.";
            if(room!=null)summary.Children.Add(nest);
            var note=Text("Uzamsal görme girdisi  ·  320 × 180. Siyah bölgelerde ölçüm olmayabilir. Yüz ve nesne analizi ile kuş belleği bu girdiyi kullanır.",12,"#AEC7BD");
            note.TextWrapping=TextWrapping.Wrap;summary.Children.Add(note);DockPanel.SetDock(summary,Dock.Bottom);root.Children.Add(summary);
            var frame=new DockPanel();
            direction=Text("Bakış yönü bekleniyor",14,"#EFF8F4",true);
            direction.Margin=new Thickness(14,9,14,9);DockPanel.SetDock(direction,Dock.Top);frame.Children.Add(direction);
            var surface=new Grid{Background=Ink.Brush("#091716"),ClipToBounds=true};
            surface.Children.Add(view);
            wait=Text("Göz konumu bekleniyor",15);wait.HorizontalAlignment=HorizontalAlignment.Center;
            surface.Children.Add(wait);frame.Children.Add(surface);
            root.Children.Add(new Border{Background=Ink.Brush("#1B3933"),CornerRadius=new CornerRadius(10),
                Margin=new Thickness(5,0,5,0),Padding=new Thickness(1,0,1,7),Child=frame});Content=root;
            timer.Interval=TimeSpan.FromMilliseconds(33);timer.Tick+=Tick;
            IsVisibleChanged+=delegate{VisibilityChanged();};StateChanged+=delegate{VisibilityChanged();};
            Closed+=delegate{timer.Stop();timer.Tick-=Tick;ClearAll();};
        }
        void VisibilityChanged(){
            timer.Stop();ClearAll();
            if(Displaying){opened=DateTime.UtcNow;lastRead=DateTime.MinValue;timer.Start();}
        }
        void ClearAll(){
            painted=null;view.Source=null;live.Text="Girdi bekleniyor";direction.Text=activity.Text=detail.Text=recognition.Text=nest.Text="";
        }
        internal BitmapSource ImageData {get{return view.Source as BitmapSource;}}
        internal bool HasImage {get{return view.Source!=null;}}
        internal SpatialFrame Displayed {get{return painted;}}
        void Tick(object sender,EventArgs e){UpdateView(DateTime.UtcNow);}
        static string Sources(SpatialFrame f){
            var names=new[]{"kuş","dal","yem kabı","su kabı","yem","su"};
            var own=new List<string>();var other=new List<string>();
            for(int i=0;i<6;i++){
                if(f.Pixels[i+1]>0)own.Add(i==0?"gövde":names[i]);
                if(f.Pixels[i+8]>0)other.Add(names[i]);
            }
            var visible=new List<string>();
            if(f.Pixels[7]>0)visible.Add("Oda");
            if(own.Count>0)visible.Add("Jako · "+String.Join(", ",own));
            if(other.Count>0)visible.Add("Komşu 3B · "+String.Join(", ",other));
            if(f.Pixels[15]>0)visible.Add("Ortak yuva");
            if(f.Pixels[14]>0)visible.Add("Kuş · 2B kesit");
            return visible.Count==0?"Bu yönde ölçülen yüzey yok":String.Join("     |     ",visible);
        }
        internal void UpdateView(DateTime now){
            if(!Displaying)return;
            string why=unavailable();var f=input.Last;
            if(why!=null||f==null||f.At<opened||!f.Current(now)){
                ClearAll();wait.Text=why??"Görsel ağ yeni kare bekliyor";return;
            }
            if(f!=painted){
                var image=BitmapSource.Create(SpatialFrame.W,SpatialFrame.H,96,96,PixelFormats.Bgr32,null,f.Bgr,4*SpatialFrame.W);
                image.Freeze();view.Source=image;painted=f;wait.Text="";
                direction.Text=f.Eyes.Direction+"    ·    "+input.Active+" / "+SpatialVision.Count+" alanda veri"+
                    (f.HasMesh?"    ·    Komşu 3B bağlı":"    ·    Komşu 3B yok");
                detail.Text=f.Eyes.Closure>=.97?"Gözleri kapalı":Sources(f);
                detail.ToolTip=detail.Text;
                live.Text="●  Canlı    "+f.At.ToLocalTime().ToString("HH:mm:ss.fff");
            }
            if((now-lastRead).TotalSeconds>=.25){
                if(room!=null)nest.Text=room.NestReport.Read(f,room,now);
                var r=reading();lastRead=now;activity.Text=r.Action+"     ·     Dikkati   "+r.Attention;
                recognition.Text="Son değerlendirme   ·   "+r.Camera+"   ·   "+r.Objects+"   ·   "+r.Screen+
                    (String.IsNullOrEmpty(r.Forms)?"":"   ·   "+r.Forms);
            }
        }
    }

    public sealed partial class Host
    {
        VisionWindow visionWindow;
        bool visionWhenReady;
        string ViewUnavailable(){
            if(Quitting||!permitted||!shown||!Fresh())return "Güncel duyu verisi yok";
            if(cover.Covered)return "Masaüstü örtülü";
            if(Bird.Action==Act.Uyuyor)return "Jako uyuyor";
            return null;
        }
        void ShowVision(){
            if(Quitting)return;
            if(!shown||!permitted){visionWhenReady=true;ShowCare();return;}
            if(visionWindow==null){
                var view=new VisionWindow(ReadCare,ViewUnavailable,Bird.Mind.Vision.Spatial,Bird.Room);
                visionWindow=view;view.Closed+=delegate{if(visionWindow==view)visionWindow=null;};
            }
            PanelAccess.Reveal(visionWindow);
        }
        void PublishPeerInput(PeerTrack[] visible){
            var frames=ScreenSense.Previews;ScreenSense.Previews=null;
            var current=new List<PeerCrop>();
            if(frames!=null)foreach(var track in visible){
                PeerCrop image;
                if(track.Hits>=2&&track.Misses==0&&frames.TryGetValue(track.Sight,out image))current.Add(image);
            }
            spatial.Desktop(current.ToArray());
        }
    }
}
