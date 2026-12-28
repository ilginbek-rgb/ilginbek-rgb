using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Read-only sample after body, neck, iris, contact and travel transforms.
    // The single display uses the bisector of the eyes, not an anatomical
    // model of two independently projecting retinas.
    internal sealed class EyePose
    {
        internal Point3D Origin {get;private set;}
        internal readonly Vector3D Forward,Up,Right;
        internal readonly double Closure;
        // Local contact at exposure time, before the async depth pass.
        internal Point3D? LeftPalm,RightPalm;
        internal Point Desktop;
        internal double PixelsPerUnit;
        internal Vector3D ScreenRight=new Vector3D(1,0,0),ScreenUp=new Vector3D(0,1,0),Toward=new Vector3D(0,0,1);
        internal double EyeDepth;
        internal void SetProjection(Vector3D horizontal,Vector3D normal,Point3D anchor){
            ScreenRight=horizontal;Toward=normal;ScreenUp=Vector3D.CrossProduct(normal,horizontal);
            EyeDepth=Vector3D.DotProduct(Origin-anchor,normal);
        }
        // Move only the observer and body along the camera normal. The home
        // apparatus remains fixed, and orthographic desktop X/Y are unchanged.
        double plane;
        internal void AtDepth(double pixels){
            if(!(PixelsPerUnit>0)||pixels==plane||!SensoryTrace.Finite(pixels))return;
            double change=(pixels-plane)/PixelsPerUnit;
            plane=pixels;Origin+=change*Toward;Shift+=change*Toward;EyeDepth+=change;
        }
        internal Point3D ToDesktop(Point3D world){
            var v=world-Origin;
            return new Point3D(Desktop.X+PixelsPerUnit*Vector3D.DotProduct(v,ScreenRight),
                Desktop.Y-PixelsPerUnit*Vector3D.DotProduct(v,ScreenUp),PixelsPerUnit*(EyeDepth+Vector3D.DotProduct(v,Toward)));
        }
        internal Vector3D FromDesktop(Point3D p){
            return ((p.X-Desktop.X)*ScreenRight+(Desktop.Y-p.Y)*ScreenUp+p.Z*Toward)/PixelsPerUnit-EyeDepth*Toward;
        }
        // Juli uses an oblique projection y_screen = y_room + .30*z.
        // Align the perch origins, then undo that shear in her local space.
        internal const double JuliSlant=.30;
        internal Vector3D FromJuli(Point3D p,double perchY,double depthPx=0){
            var origin=FromDesktop(new Point3D(p.X,perchY,depthPx));
            return origin+new Vector3D(0,perchY-p.Y+JuliSlant*p.Z,p.Z)/PixelsPerUnit;
        }
        internal Vector3D Shift;
        internal EyePose(Point3D a,Point3D b,Vector3D top,double elevation,double closure){
            Origin=a+(b-a)*.5;
            var axis=b-a;axis.Normalize();
            var front=Vector3D.CrossProduct(axis,top);front.Normalize();
            var up=Vector3D.CrossProduct(front,axis);up.Normalize();
            // Estimate pitch from the pupil's displacement on the eye patch.
            front+=up*(elevation/.045);front.Normalize();
            Right=-axis;Forward=front;Up=Vector3D.CrossProduct(Right,front);
            Closure=closure;
        }
        internal double Bearing {get{return Math.Atan2(Forward.X,Forward.Z)*180/Math.PI;}}
        internal double Pitch {get{return Math.Asin(Math.Max(-1,Math.Min(1,Forward.Y)))*180/Math.PI;}}
        internal string Direction {
            get{
                int x=(int)Math.Round(Bearing),y=(int)Math.Round(Pitch);
                string h=Math.Abs(x)<3?"Öne":Math.Abs(x)>169?"Arkaya":Math.Abs(x)+"° "+(x>0?"ekran sağına":"ekran soluna");
                return h+"   ·   "+(Math.Abs(y)<3?"Göz hizası":Math.Abs(y)+"° "+(y>0?"yukarı":"aşağı"));
            }
        }
    }
}
