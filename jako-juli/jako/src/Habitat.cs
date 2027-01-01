using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Forms=System.Windows.Forms;

namespace Tunek
{
    public static class Ink
    {
        public static Brush Brush(string hex){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex);b.Freeze();return b;}
    }

    public sealed class Habitat : Window
    {
        // Apply once to each desktop surface, after the bird, perch and
        // bowls have occluded one another in the same depth buffer.
        internal const double DesktopOpacity=.60;
        public readonly Canvas Stage=new Canvas {Width=490,Height=268};
        public readonly AviaryScene Scene=new AviaryScene{Width=490,Height=268};
        readonly Action<Bird> place;
        readonly Canvas marks=new Canvas();
        readonly Path falling=DroppingDrawing.Falling();
        string traceKey="";double fallingAt=-1;Point release;
        RoomWindow mobile;
        Rect lastHouse=Rect.Empty,flightView=Rect.Empty;
        Point[] rail;
        Rect[] fixtures;
        bool covered;
        internal void SetCovered(bool value){
            covered=value;DesktopCover.Layer(this,value,DesktopOpacity);
            if(mobile!=null)DesktopCover.Layer(mobile,value,DesktopOpacity);
        }
        internal static RoomWindow FlightLayer(UIElement view,bool hidden){
            var window=new RoomWindow("Jako · Hareket",view);
            DesktopCover.Layer(window,hidden,DesktopOpacity);
            return window;
        }
        internal Vector BirdOffset {get;private set;}
        public string Device="";
        internal int ScreenSlot;
        internal static T[] OrderScreens<T>(T[] screens,Func<T,System.Drawing.Rectangle> bounds){
            return screens.OrderBy(s=>bounds(s).Left).ThenBy(s=>bounds(s).Top).ToArray();
        }
        internal static Forms.Screen[] Screens(){
            return OrderScreens(Forms.Screen.AllScreens,s=>s.Bounds);
        }
        internal static int AvailableSlot(int preference,int count){
            return preference>=0&&preference<count?preference:0;
        }
        public Habitat()
        {
            place=PlaceBird;
            Title="Tünek · Masaüstü";AllowsTransparency=true;WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.NoResize;Background=Brushes.Transparent;ShowInTaskbar=false;
            Topmost=true;ShowActivated=false;Opacity=DesktopOpacity;Width=490;Height=268;
            Content=new Viewbox {Child=Stage,Stretch=Stretch.Uniform};
            Stage.Children.Add(Scene);Stage.Children.Add(marks);Stage.Children.Add(falling);
            SourceInitialized+=delegate{
                var handle=new WindowInteropHelper(this).Handle;
                const int extendedStyle=-20, transparent=0x20, noActivate=0x08000000;
                // AllowsTransparency makes this a layered window. Windows then routes pointer
                // input through the entire surface, including the opaque bird and its bowls.
                int style=GetWindowLong(handle,extendedStyle);
                if(SetWindowLong(handle,extendedStyle,style|transparent|noActivate)==0)
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                LayoutOnScreen();
            };
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=DisplayChanged;
            Closed+=delegate{Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=DisplayChanged;if(mobile!=null)mobile.Close();};
        }
        void DisplayChanged(object sender,EventArgs e){Dispatcher.BeginInvoke(new Action(LayoutOnScreen));}
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetWindowLong(IntPtr h,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW",SetLastError=true)]static extern int SetWindowLong(IntPtr h,int index,int value);
        [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
        [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(System.Drawing.Point point,uint flags);
        [DllImport("shcore.dll")]static extern int GetDpiForMonitor(IntPtr h,int type,out uint x,out uint y);
        public static System.Drawing.Rectangle Fit(System.Drawing.Rectangle work,double scale)
        {
            scale=Math.Min(scale,Math.Min(work.Width/630.0,work.Height/345.0));
            int w=Math.Max(1,(int)Math.Round(630*scale)),h=Math.Max(1,(int)Math.Round(345*scale));
            int inset=Math.Min((int)(16*scale),Math.Min(work.Width-w,work.Height-h));
            return new System.Drawing.Rectangle(work.Right-w-inset,work.Bottom-h-inset,w,h);
        }
        public void LayoutOnScreen()
        {
            var h=new WindowInteropHelper(this).Handle;if(h==IntPtr.Zero)return;
            var screens=Screens();if(screens.Length==0)return;
            var scr=screens[AvailableSlot(ScreenSlot,screens.Length)];
            Device=scr.DeviceName;
            var area=scr.WorkingArea;uint dx=96,dy=96;
            GetDpiForMonitor(MonitorFromPoint(new System.Drawing.Point(area.Left+1,area.Top+1),2),0,out dx,out dy);
            var r=Fit(area,dx>=72?dx/96.0:1);
            if(!RoomWindow.Occupies(h,r))SetWindowPos(h,IntPtr.Zero,r.X,r.Y,r.Width,r.Height,0x14);
        }
        public void Render(Bird s)
        {
            double t=s.Time+s.Fraction;Scene.Pose(s,IsVisible?place:null);
            double age=t-s.LastDrop;
            bool fallingNow=s.Traces.Count>0&&age>=0&&age<DroppingDrawing.Fall;
            if(fallingNow&&BirdOffset.LengthSquared<1){
                if(fallingAt!=s.LastDrop){release=Scene.VentOnScreen();fallingAt=s.LastDrop;}
                var at=DroppingDrawing.Landing(s.Traces.Last());double u=age/DroppingDrawing.Fall;
                falling.Visibility=Visibility.Visible;Canvas.SetLeft(falling,release.X+(at.X-release.X)*u);
                Canvas.SetTop(falling,release.Y+(at.Y-release.Y)*u*u);
            }else falling.Visibility=Visibility.Hidden;
            string key=s.DropCount+"/"+s.Dirt+"/"+s.SimpleTraces+"/"+(int)(t/60)+"/"+fallingNow;
            if(key!=traceKey){traceKey=key;marks.Children.Clear();
                foreach(var m in s.Traces)if(t-m.At>=DroppingDrawing.Fall)
                    marks.Children.Add(DroppingDrawing.Mark(m,t-m.At,s.SimpleTraces));
            }
        }
        public void InvalidateTraces(){traceKey="";}
        [StructLayout(LayoutKind.Sequential)]
        struct CursorInfo {
            public int Size,Flags;
            public IntPtr Handle;
            public System.Drawing.Point Position;
        }
        [DllImport("user32.dll")]static extern bool GetCursorInfo(ref CursorInfo info);
        internal bool SamplePointer(Bird bird){
            var cursor=new CursorInfo{Size=Marshal.SizeOf(typeof(CursorInfo))};
            if(covered||!IsVisible||bird.Paused||bird.Action==Act.Uyuyor||!GetCursorInfo(ref cursor)||cursor.Flags!=1){
                bird.Attention.Touch.Clear();return false;
            }
            Scene.SensePointer(bird,new Point(cursor.Position.X,cursor.Position.Y),BirdOffset);
            return true;
        }
        internal Rect ScreenBody(){
            var box=Scene.BirdBounds();if(box.IsEmpty)return box;
            var result=new Rect(Scene.PointToScreen(box.TopLeft),Scene.PointToScreen(box.BottomRight));result.Offset(BirdOffset);return result;
        }
        void PlaceBird(Bird s){
            // Jako's own wing and grip measurements also exist on an empty desktop.
            if(Stage.ActualWidth<1||Stage.ActualHeight<1||Scene.ActualWidth<1)return;
            foreach(Place p in Enum.GetValues(typeof(Place)))s.Room.SetAnchor(p,Scene.PointToScreen(Scene.Support(p)));
            var origin=Stage.PointToScreen(new Point());var edge=Stage.PointToScreen(new Point(Stage.ActualWidth,Stage.ActualHeight));
            var house=new Rect(origin,edge);
            if(house.Width<1||house.Height<1)return;
            double scale=house.Width/Stage.ActualWidth;
            if(house!=lastHouse){
                lastHouse=house;flightView=Rect.Empty;
                rail=Scene.BranchProfile().Select(p=>Scene.PointToScreen(p)).ToArray();
                fixtures=new Rect[2];
                for(int i=0;i<2;i++){
                    double depth;var rim=Scene.BowlRim(i==1,out depth);
                    fixtures[i]=new Rect(rim.X,rim.Y,rim.Width,rim.Height+depth);
                }
            }
            s.Room.SetRail(rail,fixtures,true);
            var feet=Scene.PointToScreen(Scene.GroundBelowFeet());
            var head=Scene.FitHead(s,Scene.PointToScreen(new Point()),scale,feet);
            var mesh=Scene.BirdBounds();if(mesh.IsEmpty)return;
            var home=new Rect(Scene.PointToScreen(mesh.TopLeft),Scene.PointToScreen(mesh.BottomRight));
            var pieces=Scene.ContactParts().Select(p=>p.IsEmpty?Rect.Empty:new Rect(Scene.PointToScreen(p.TopLeft),Scene.PointToScreen(p.BottomRight))).ToArray();
            Scene.MeasureFlightLayout(s.Room,home,feet,pieces,scale);
            var delta=s.Room.Position(s,home,head);
            BirdOffset=new Vector(Math.Round(delta.X),Math.Round(delta.Y));
            var moved=home;moved.Offset(BirdOffset);moved.Inflate(2,2);
            flightView=FlightBounds(house,moved,flightView);
            if(flightView.IsEmpty){
                Scene.ComposeLocal(BirdOffset/scale);
                if(mobile!=null&&mobile.IsVisible)mobile.Hide();
                return;
            }
            if(mobile==null)mobile=FlightLayer(new Viewbox{Child=Scene.MobileView(),Stretch=Stretch.Fill},covered);
            var view=flightView;
            var local=new Rect((view.X-origin.X)/scale,(view.Y-origin.Y)/scale,view.Width/scale,view.Height/scale);
            Scene.ComposeMobile(BirdOffset/scale,local);
            mobile.Place(new System.Drawing.Rectangle((int)Math.Round(view.X),(int)Math.Round(view.Y),
                Math.Max(1,(int)Math.Round(view.Width)),Math.Max(1,(int)Math.Round(view.Height))));
            if(!mobile.IsVisible)mobile.Show();
        }
        internal static Rect FlightBounds(Rect house,Rect moved,Rect previous){
            var interior=house;
            if(!previous.IsEmpty)interior.Inflate(-house.Width*.04,-house.Height*.04);
            if(interior.Contains(moved))return Rect.Empty;
            if(!previous.IsEmpty&&previous.Contains(moved))return previous;
            // Room for the next strokes, in desktop pixels. The viewport can
            // follow a flight any distance without following every wing tip.
            var view=moved;
            view.Inflate(house.Width*.35,house.Height*.35);
            return new Rect(new Point(Math.Floor(view.Left),Math.Floor(view.Top)),
                new Point(Math.Ceiling(view.Right),Math.Ceiling(view.Bottom)));
        }
        internal void ReturnBird(){
            BirdOffset=new Vector();flightView=Rect.Empty;
            Scene.ComposeLocal(new Vector());if(mobile!=null&&mobile.IsVisible)mobile.Hide();
        }
    }
}
