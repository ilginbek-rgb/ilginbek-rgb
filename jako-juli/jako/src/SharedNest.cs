using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;

namespace Tunek
{
    internal sealed class SharedNest:IDisposable
    {
        internal const string MutexName=@"Local\Tunek.SharedHollow.v1";
        readonly Mutex owner;
        readonly NestHollow hollow;
        readonly RoomWindow window;
        readonly string file,session=Guid.NewGuid().ToString("N");
        readonly JavaScriptSerializer json=new JavaScriptSerializer();
        Drawing.Rectangle placement;
        string topology;
        object silhouette;
        Rect wallView;
        double wallScale;
        internal RoomWindow Window {get{return window;}}
        internal bool Placed {get{return !placement.IsEmpty;}}
        bool covered;
        SharedNest(Mutex mutex,string folder){
            owner=mutex;file=Path.Combine(folder,"nest.json");
            hollow=new NestHollow();window=new RoomWindow("Ortak yuva",hollow.View){Opacity=.22,IsHitTestVisible=false};
        }
        internal static SharedNest Open(string folder){
            var mutex=new Mutex(false,MutexName);
            try{if(!mutex.WaitOne(0)){mutex.Dispose();return null;}}
            catch(AbandonedMutexException){/* Acquired after an interrupted publisher. */}
            try{return new SharedNest(mutex,folder);}catch{mutex.ReleaseMutex();mutex.Dispose();throw;}
        }
        object Coordinates(Point p){var s=hollow.View.PointToScreen(p);return new{x=s.X,y=s.Y};}
        object Bounds(Rect r){
            var a=hollow.View.PointToScreen(r.TopLeft);var b=hollow.View.PointToScreen(r.BottomRight);
            return new{x=a.X,y=a.Y,width=b.X-a.X,height=b.Y-a.Y};
        }
        internal void SetCovered(bool hide){
            if(covered==hide)return;
            covered=hide;DesktopCover.Layer(window,hide,.22);
            if(!hide&&window.IsVisible)window.BehindOverlays();
        }
        internal void Update(NeighbourHabitat jako,NeighbourHabitat juli,DateTime utc){
            string displays=String.Join("|",Forms.Screen.AllScreens.Select(s=>s.DeviceName+s.WorkingArea.ToString()));
            if(displays!=topology&&(jako!=null||juli!=null)){
                placement=QuietCorner.Behind(jako,juli,Path.Combine(Path.GetDirectoryName(file),"nest-site-v2.txt"));
                window.Place(placement);topology=displays;
                if(!window.IsVisible)window.Show();
                window.UpdateLayout();silhouette=null;
                if(!covered)window.BehindOverlays();
            }
            if(hollow.View.ActualWidth<2)return;
            var a=hollow.View.PointToScreen(hollow.Grip(false));var b=hollow.View.PointToScreen(hollow.Grip(true));
            var floor0=hollow.View.PointToScreen(hollow.FloorEnd(false));var floor1=hollow.View.PointToScreen(hollow.FloorEnd(true));
            var rim0=hollow.View.PointToScreen(hollow.EntranceRim(false));var rim1=hollow.View.PointToScreen(hollow.EntranceRim(true));
            var aperture=hollow.Opening();var tl=hollow.View.PointToScreen(aperture.TopLeft);var br=hollow.View.PointToScreen(aperture.BottomRight);
            var dpi=PresentationSource.FromVisual(window).CompositionTarget.TransformToDevice.M11;
            var origin=hollow.View.PointToScreen(new Point());
            double boughDepth=-320*dpi;
            var view=new Rect(origin,new Size(hollow.View.ActualWidth*dpi,hollow.View.ActualHeight*dpi));
            if(silhouette==null||wallView!=view||wallScale!=dpi){
                silhouette=hollow.FrontWall(dpi,boughDepth,Coordinates);
                wallView=view;wallScale=dpi;
            }
            var data=new{version=1,id="shared-hollow-v1",session=session,utcMs=NeighbourHabitat.Milliseconds(utc),
                depthPx=boughDepth,projection=new{x=view.X,y=view.Y,width=view.Width,height=view.Height},
                body=Bounds(hollow.Outline()),entrance=Bounds(aperture),floor=Coordinates(hollow.Floor()),frontWall=silhouette,
                entranceRim=new{x0=rim0.X,y0=rim0.Y,x1=rim1.X,y1=rim1.Y},
                entranceShape=new{cx=(tl.X+br.X)*.5,cy=(tl.Y+br.Y)*.5,rx=(br.X-tl.X)*.5,ry=(br.Y-tl.Y)*.5},
                interior=new{floor=new{x0=floor0.X,y0=floor0.Y,x1=floor1.X,y1=floor1.Y},clearHeight=(hollow.Floor().Y-hollow.Ceiling().Y)*dpi,
                    bough=new{x0=a.X,y0=a.Y,x1=b.X,y1=b.Y,radius=hollow.GripRadius()*dpi}},
                perch=new{x0=a.X,y0=a.Y,x1=b.X,y1=b.Y,radius=hollow.GripRadius()*dpi},screen=Forms.Screen.FromRectangle(placement).DeviceName,opacity=window.Opacity,scaleFactor=dpi};
            string temp=file+"."+session+".tmp";
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(temp,json.Serialize(data),new UTF8Encoding(false));
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            }catch(IOException){}catch(UnauthorizedAccessException){}
            finally{try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        public void Dispose(){
            // The final snapshot ages out. Never unlink another publisher's file.
            try{window.Close();}
            finally{owner.ReleaseMutex();owner.Dispose();}
        }
    }
}
