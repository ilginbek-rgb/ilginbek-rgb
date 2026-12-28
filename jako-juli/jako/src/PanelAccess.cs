using System;
using System.IO;
using System.Threading;
using System.Windows;
using Forms=System.Windows.Forms;

namespace Tunek
{
    internal static class JakoIcon
    {
        // Load the exact resource. Explorer can cache an old generic icon
        // after an in-place update of an executable with the same path.
        internal static System.Drawing.Icon Load(int size){
            using(var data=typeof(JakoIcon).Assembly.GetManifestResourceStream("Tunek.JakoIcon")){
                if(data==null)throw new InvalidDataException("Jako simgesi bulunamadı.");
                using(var icon=new System.Drawing.Icon(data,size,size))
                    return (System.Drawing.Icon)icon.Clone();
            }
        }
    }

    // Secondary launches signal only a window request. They never construct
    // another host, attach to sensors, or load/save a second copy of the bird.
    internal sealed class PanelRequest : IDisposable
    {
        readonly EventWaitHandle signal;
        internal PanelRequest(string name){
            signal=new EventWaitHandle(false,EventResetMode.AutoReset,name);
        }
        internal void Request(){signal.Set();}
        internal bool Take(){return signal.WaitOne(0);}
        public void Dispose(){signal.Dispose();}
    }

    internal sealed class PanelAccess
    {
        readonly Func<CareWindow> create;
        readonly Func<double> now;
        internal readonly CareSignals Signals=new CareSignals();
        internal CareWindow Current {get;private set;}
        internal PanelAccess(Func<CareWindow> create,Func<double> now){
            this.create=create;this.now=now;
        }
        internal static bool Opens(Forms.MouseButtons button){
            return button==Forms.MouseButtons.Left;
        }
        internal static void Reveal(Window window){
            if(!window.IsVisible)window.Show();
            if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;
            // A detached monitor can leave a perfectly valid window outside
            // the desktop. Test the title bar in physical screen coordinates.
            if(window.IsLoaded&&window.WindowState==WindowState.Normal){
                var p=window.PointToScreen(new Point(0,0));
                var q=window.PointToScreen(new Point(window.ActualWidth,0));
                var edge=new System.Drawing.Rectangle((int)p.X,(int)p.Y,Math.Max(1,(int)(q.X-p.X)),1);
                bool reachable=false;
                foreach(var s in Forms.Screen.AllScreens)
                    if(System.Drawing.Rectangle.Intersect(s.WorkingArea,edge).Width>=72){reachable=true;break;}
                if(!reachable){
                    var area=SystemParameters.WorkArea;
                    window.Left=area.Left+Math.Max(0,(area.Width-window.ActualWidth)/2);
                    window.Top=area.Top+Math.Max(0,(area.Height-window.ActualHeight)/2);
                }
            }
            if(window.ShowActivated)window.Activate();
        }
        internal void Open(){
            if(Current==null){
                Signals.Begin(now());
                var window=create();
                Current=window;
                window.StateChanged+=delegate{
                    if(Current!=window)return;
                    if(window.WindowState==WindowState.Minimized)Signals.Clear();
                    else if(Double.IsInfinity(Signals.Opened))Signals.Begin(now());
                };
                window.Closed+=delegate{
                    if(Current==window){Signals.Clear();Current=null;}
                };
            }
            Reveal(Current);
        }
        internal void Close(){
            if(Current!=null)Current.Close();
            Signals.Clear();
        }
    }
}
