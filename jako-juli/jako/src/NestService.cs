using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Tunek
{
    // One room object, not a second bird. Only fresh publications keep the
    // window alive. An ordinary restart does not move it or change its session.
    internal sealed class NestLifetime
    {
        internal const double GraceSeconds=90;
        double last;
        internal bool Active(double seconds,bool jako,bool juli){
            if(jako||juli)last=seconds;
            return seconds-last<GraceSeconds;
        }
    }

    internal sealed class NestClient
    {
        string session;
        Rect view;
        double depth,scale;
        Point left,right;
        MeshFrame frame;
        DateTime retry;
        internal void Ensure(DateTime now,NeighbourHabitat nest){
            if(nest!=null||now<retry)return;
            retry=now.AddSeconds(10);
            System.Threading.Mutex running;
            if(System.Threading.Mutex.TryOpenExisting(SharedNest.MutexName,out running)){
                running.Dispose();return;
            }
            string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Tunek","OrtakYuva","OrtakYuva.exe");
            if(!File.Exists(exe))exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
            try{
                using(var child=Process.Start(new ProcessStartInfo(exe,"--ortak-yuva"){
                    UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe)})){}
            }catch(System.ComponentModel.Win32Exception e){System.Diagnostics.Trace.WriteLine(e.Message);}
        }
        // Recreate the same immutable wood, without creating another window.
        // Never synthesize a surface just from its declared grip line.
        internal MeshFrame Read(NeighbourHabitat nest,DateTime now){
            if(nest==null||!nest.Hollow||nest.Opacity<=0||nest.Projection.IsEmpty){
                session=null;frame=null;return null;
            }
            if(session==nest.Session&&view==nest.Projection&&depth==nest.DepthPx&&scale==nest.Scale&&
                left==nest.Left&&right==nest.Right)return frame;
            frame=null;session=nest.Session;view=nest.Projection;depth=nest.DepthPx;scale=nest.Scale;
            left=nest.Left;right=nest.Right;
            var model=new NestHollow();
            var size=new Size(view.Width/scale,view.Height/scale);
            model.View.Measure(size);model.View.Arrange(new Rect(size));model.View.UpdateLayout();
            for(int i=0;i<2;i++){
                var p=model.Grip(i==1);
                var projected=new Point(view.X+p.X*scale,view.Y+p.Y*scale);
                if((projected-(i==0?left:right)).Length>2*scale)return null;
            }
            frame=model.DesktopSurfaces(view.TopLeft,scale,now,depth);
            return frame;
        }
    }

    internal static class NestService
    {
        internal static void Run(string folder){
            string own=Path.Combine(folder,"jako.json"),other=NeighbourHabitat.FileName;
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var nest=SharedNest.Open(folder);
            if(nest==null)return;
            using(nest)using(var cover=new DesktopCover(nest.Window)){
                var life=new NestLifetime();
                var clock=Stopwatch.StartNew();
                var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(650)};
                Action refresh=delegate{
                    var now=DateTime.UtcNow;
                    var a=NeighbourHabitat.Read(own,"",now);
                    var b=NeighbourHabitat.Read(other,"",now);
                    if(!life.Active(clock.Elapsed.TotalSeconds,a!=null,b!=null)){
                        timer.Stop();app.Shutdown();return;
                    }
                    nest.SetCovered(cover.Obscured());
                    if(a!=null||b!=null||nest.Placed)nest.Update(a,b,now);
                };
                timer.Tick+=delegate{refresh();};
                app.Dispatcher.BeginInvoke(refresh);
                timer.Start();app.Run();timer.Stop();
            }
        }
    }
}
