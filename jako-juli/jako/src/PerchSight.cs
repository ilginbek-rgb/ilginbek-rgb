using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Media3D;
using WPoint=System.Windows.Point;

namespace Tunek
{
    // The habitat supplies a possible grip line. Only a continuous visible edge near
    // that line is evidence of a support. Bird recognition is a separate sensory input.
    internal sealed class PerchSight
    {
        internal NeighbourHabitat Surface;
        internal DateTime Captured;
        internal double Start,End;
        internal double GazeDistance=double.PositiveInfinity;
        internal WPoint GazePoint;
        internal int ColourPatch=-1;
        internal bool Matches(NeighbourHabitat s,DateTime now){
            return s!=null&&Surface.Session==s.Session&&(!s.Hollow||Math.Abs(s.DepthPx-Surface.DepthPx)<3)&&(s.Left-Surface.Left).Length<3
                &&(s.Right-Surface.Right).Length<3&&now>=Captured&&(now-Captured).TotalSeconds<=8;
        }
        static int Contrast(Color a,Color b){return Math.Max(Math.Abs(a.R-b.R),Math.Max(Math.Abs(a.G-b.G),Math.Abs(a.B-b.B)));}
        // A declared rail locates the search. Only wood visible in the final
        // eye depth buffer can provide a run. A nearer bird or bowl breaks it.
        internal static IEnumerable<PerchSight> FromRetina(SpatialFrame frame,NeighbourHabitat surface,byte tag,double? perchY,DateTime captured){
            var eyes=frame.Eyes;
            var line=surface.Right-surface.Left;
            if(!(eyes.PixelsPerUnit>0)||surface.Opacity<=0||line.Length<4)yield break;
            int samples=Math.Max(8,Math.Min(256,(int)Math.Ceiling(line.Length/2))),first=-1;
            double best=double.PositiveInfinity;var gaze=new WPoint();
            int patch=-1;double patchScore=double.PositiveInfinity;
            for(int i=0;i<=samples;i++){
                var p=surface.Left+line*(i/(double)samples);
                bool visible=false;
                for(int level=0;level<=2;level++){
                    var point=new Point3D(p.X,p.Y+.5*level*surface.Radius,surface.Hollow?surface.DepthPx:0);
                    var d=perchY.HasValue?eyes.FromJuli(point,perchY.Value):eyes.FromDesktop(point);
                    int hit;
                    double offset=VisibleOffset(frame,d,tag,2*surface.Radius+1,out hit);
                    if(hit<0)continue;
                    // A crown at the wood/air boundary locates the grip
                    // but may lack neighbours. Sample the flank for colour
                    // without changing the first sightline used for landing.
                    GripTone.Consider(frame,hit,tag,ref patch,ref patchScore);
                    if(visible)continue;
                    visible=true;
                    if(offset<best){best=offset;gaze=p;}
                }
                if(visible&&first<0)first=i;
                if(first<0||visible&&i<samples)continue;
                int last=visible?i:i-1;
                if(last>first)yield return new PerchSight{Surface=surface,Start=first/(double)samples,End=last/(double)samples,Captured=captured,GazeDistance=best,GazePoint=gaze,ColourPatch=patch};
                first=patch=-1;best=patchScore=double.PositiveInfinity;
            }
        }
        static double VisibleOffset(SpatialFrame frame,Vector3D d,byte tag,double depthTolerance,out int hit){
            hit=-1;
            var eyes=frame.Eyes;double z=Vector3D.DotProduct(d,eyes.Forward);
            if(z<=.03)return double.PositiveInfinity;
            double dx=Vector3D.DotProduct(d,eyes.Right)*SpatialRetina.Focal/z;
            double dy=Vector3D.DotProduct(d,eyes.Up)*SpatialRetina.Focal/z;
            double u=SpatialFrame.W*.5+dx,v=SpatialFrame.H*.5-dy;
            if(!(u>=0&&u<SpatialFrame.W&&v>=0&&v<SpatialFrame.H))return double.PositiveInfinity;
            int k=(int)v*SpatialFrame.W+(int)u;
            if(frame.Source[k]!=tag||!(frame.Distance[k]>0&&Math.Abs(frame.Distance[k]-z)*eyes.PixelsPerUnit<=depthTolerance))
                return double.PositiveInfinity;
            hit=k;return dx*dx+dy*dy;
        }
        internal static double[] Resident(SpatialFrame frame){
            // Same physical branch and world coordinates as the renderer and toes.
            var field=new double[129];
            frame.ResidentPatch=-1;
            double best=double.PositiveInfinity;
            for(int i=0;i<field.Length;i++){
                double x=PerchSurface.HalfLength*(2.0*i/(field.Length-1)-1);
                int a,b;
                double centre=VisibleOffset(frame,PerchSurface.Surface(x,0)-frame.Eyes.Origin,2,2,out a);
                double flank=VisibleOffset(frame,PerchSurface.Surface(x,.65)-frame.Eyes.Origin,2,2,out b);
                GripTone.Consider(frame,a,2,ref frame.ResidentPatch,ref best);
                GripTone.Consider(frame,b,2,ref frame.ResidentPatch,ref best);
                field[i]=Math.Min(centre,flank);
            }
            return field;
        }
        internal static IEnumerable<PerchSight> VisibleRuns(Bitmap desktop,Rectangle monitor,NeighbourHabitat surface,DateTime at){
            if(surface==null||surface.Opacity<=0)yield break;
            var line=surface.Right-surface.Left;
            if(line.Length<4)yield break;
            int n=Math.Max(8,Math.Min(120,(int)(line.Length/3))),run=0;
            int r=Math.Max(2,(int)Math.Round(surface.Radius));
            var occupied=surface.OccupiedBody.ToArray();
            for(int i=0;i<=n;i++){
                WPoint p=surface.Left+line*(i/(double)n);
                int x=(int)Math.Round(p.X)-monitor.Left,y=(int)Math.Round(p.Y)-monitor.Top;
                bool edge=false;
                if((surface.Hollow||!occupied.Any(box=>box.Contains(p)))&&x>=0&&x<desktop.Width&&y-r-2>=0&&y+2*r+2<desktop.Height){
                    var above=desktop.GetPixel(x,y-r-2);var below=desktop.GetPixel(x,y+2*r+2);
                    for(int offset=0;offset<=r&&!edge;offset+=Math.Max(1,r/3)){
                        var wood=desktop.GetPixel(x,y+offset);
                        int upper=Contrast(wood,above),lower=Contrast(wood,below);
                        edge=Math.Max(upper,lower)>=Math.Max(3,12*surface.Opacity)&&Math.Min(upper,lower)>=Math.Max(1,5*surface.Opacity);
                    }
                }
                if(edge)run++;
                if(edge&&i<n)continue;
                int end=edge?i:i-1;
                if(run>=4)yield return new PerchSight{Surface=surface,Captured=at,Start=(end-run+1)/(double)n,End=end/(double)n};
                run=0;
            }
        }
    }
}
