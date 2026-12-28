using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Windows;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;

namespace Tunek
{
    internal static class QuietCorner
    {
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Drawing.Point point,uint flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr handle,int type,out uint dx,out uint dy);
        internal static Drawing.Rectangle Site(Drawing.Rectangle work,double scale,bool right,bool bottom){
            // Keep the same left/bottom inset and preserve the hollow's proportions on small screens.
            double s=Math.Min(scale,Math.Min(work.Width/(NestHollow.WidthDip+16.0),work.Height/(NestHollow.HeightDip+16.0)));
            int w=Math.Max(1,(int)Math.Round(NestHollow.WidthDip*s)),h=Math.Max(1,(int)Math.Round(NestHollow.HeightDip*s)),inset=(int)Math.Round(7*s);
            return new Drawing.Rectangle(right?work.Right-w-inset:work.Left+inset,bottom?work.Bottom-h-inset:work.Top+inset,w,h);
        }
        internal static bool OverlapsHabitat(Rect box,Rect home,NeighbourHabitat peer){
            return FixedObstacle(box,home,peer)||peer!=null&&peer.Body.IntersectsWith(box);
        }
        internal static bool FixedObstacle(Rect box,Rect home,NeighbourHabitat peer){
            if(home.IntersectsWith(box))return true;
            if(peer==null)return false;
            if(new Rect(peer.Left,peer.Right).IntersectsWith(box))return true;
            foreach(var fixture in peer.Fixtures)if(fixture.IntersectsWith(box))return true;
            return false;
        }
        static Point Centre(NeighbourHabitat s){
            return s.Left+.5*(s.Right-s.Left);
        }
        // Only fixed supports define the site. Head movement, occupancy and
        // changes to the foreground application cannot move a settled nest.
        internal static Drawing.Rectangle RearSite(Drawing.Rectangle work,double scale,Point first,Point? second){
            // Put the hollow behind the birds at the bottom of the usable
            // screen. Its depth is independent of the height of the rails.
            var fit=Site(work,scale,false,true);
            var anchor=second.HasValue?first+.5*(second.Value-first):first;
            int x=(int)Math.Round(anchor.X-.5*fit.Width);
            fit.X=Math.Max(fit.Left,Math.Min(work.Right-(fit.Left-work.Left)-fit.Width,x));
            return fit;
        }
        internal static Drawing.Rectangle Behind(NeighbourHabitat jako,NeighbourHabitat juli,string saved){
            var first=Centre(jako??juli);
            var work=Forms.Screen.FromPoint(new Drawing.Point((int)first.X,(int)first.Y)).WorkingArea;
            uint dx,dy;
            if(GetDpiForMonitor(MonitorFromPoint(new Drawing.Point(work.Left+1,work.Top+1),2),0,out dx,out dy)!=0)dx=96;
            Point? second=null;
            if(jako!=null&&juli!=null){
                var p=Centre(juli);if(work.Contains((int)p.X,(int)p.Y))second=p;
            }
            var site=RearSite(work,dx/96.0,first,second);
            // If only one bird starts after a cold shutdown, restore the last
            // joint site on this monitor. Store no pose, identity or image.
            try{
                if(!second.HasValue&&File.Exists(saved)&&new FileInfo(saved).Length<256){
                    var parts=File.ReadAllText(saved).Split(' ');
                    int x,y,w,h;
                    if(parts.Length==4&&int.TryParse(parts[0],out x)&&int.TryParse(parts[1],out y)&&
                       int.TryParse(parts[2],out w)&&int.TryParse(parts[3],out h)&&w==site.Width&&h==site.Height&&
                       x>=work.Left&&x<=work.Right-w&&y>=work.Top&&y<=work.Bottom-h)
                        // Keep the shared horizontal centre even when a solo
                        // start reads an older site high above the perches.
                        return new Drawing.Rectangle(x,site.Y,w,h);
                }
                if(second.HasValue)File.WriteAllText(saved,String.Format("{0} {1} {2} {3}",site.X,site.Y,site.Width,site.Height));
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return site;
        }
    }
}
