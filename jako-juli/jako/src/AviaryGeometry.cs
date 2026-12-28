using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Tunek
{
    abstract class AviaryGeometry
    {
        public static Point3D P(double x,double y,double z){return new Point3D(x,y,z);}
        public static Vector3D V(double x,double y,double z){return new Vector3D(x,y,z);}
        public static double Clamp(double x){return Math.Max(0,Math.Min(1,x));}
        public static double Smooth(double a,double b,double x){double t=Clamp((x-a)/(b-a));return t*t*(3-2*t);}
        public static double Mix(double a,double b,double t){return a+(b-a)*t;}
        public static double WorldX(double fraction){return (31+441*fraction-245)*6.32/490;}
        public static BitmapSource Decode(Stream stream){
            var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;b.EndInit();b.Freeze();return b;
        }
        public static Stream Resource(string name){return typeof(AviaryGeometry).Assembly.GetManifestResourceStream("Tunek."+name);}
        public static Material Texture(string name,double gloss=0,int sharpness=45){
            using(var f=Resource(name)){return Texture(Decode(f),gloss,sharpness);}
        }
        public static Material Texture(BitmapSource image,double gloss=0,int sharpness=45){
            var brush=new ImageBrush(image){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,1,1)};
            RenderOptions.SetBitmapScalingMode(brush,BitmapScalingMode.HighQuality);
            return Finish(brush,gloss,sharpness);
        }
        public static Material ColorMaterial(string color,double gloss=0,int sharpness=45){return Finish(Ink.Brush(color),gloss,sharpness);}
        static Material Finish(Brush brush,double gloss,int sharpness){
            var group=new MaterialGroup();group.Children.Add(new DiffuseMaterial(brush));
            if(gloss>0){byte c=(byte)(255*Clamp(gloss));group.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromRgb(c,c,c)),sharpness));}
            group.Freeze();return group;
        }
        public static GeometryModel3D Part(MeshGeometry3D mesh,Material mat){
            var part=new GeometryModel3D(mesh,mat){BackMaterial=mat};part.Freeze();return part;
        }
        public static MeshGeometry3D Grid(int rows,int cols,Func<int,int,Point3D> pos,Func<int,int,Point> uv,bool flip=false){
            var m=new MeshGeometry3D();
            for(int r=0;r<=rows;r++)for(int c=0;c<=cols;c++){m.Positions.Add(pos(r,c));m.TextureCoordinates.Add(uv(r,c));}
            for(int r=0;r<rows;r++)for(int c=0;c<cols;c++){
                int a=r*(cols+1)+c,b=a+1,d=b+cols+1,e=d-1;
                if(flip){Triangle(m,a,b,e);Triangle(m,b,d,e);}else{Triangle(m,a,e,b);Triangle(m,b,e,d);}
            }
            m.Freeze();return m;
        }
        protected static void Triangle(MeshGeometry3D m,int a,int b,int c){m.TriangleIndices.Add(a);m.TriangleIndices.Add(b);m.TriangleIndices.Add(c);}
        public static MeshGeometry3D Lathe(double[,] profile,int sides){
            return Grid(profile.GetLength(0)-1,sides,(r,c)=>{
                double a=c*2*Math.PI/sides;
                return P(profile[r,0]*Math.Cos(a),profile[r,1],profile[r,0]*Math.Sin(a));
            },(r,c)=>new Point((double)c/sides,(double)r/(profile.GetLength(0)-1)));
        }
        public static MeshGeometry3D Tube(Point3D[] spine,double[] radius,int sides,double repeats=1){
            var right=new Vector3D[spine.Length];var up=new Vector3D[spine.Length];var distance=new double[spine.Length];
            for(int j=0;j<spine.Length;j++){
                Vector3D tangent=spine[Math.Min(j+1,spine.Length-1)]-spine[Math.Max(0,j-1)];tangent.Normalize();
                var refUp=j==0?(Math.Abs(tangent.Y)>.9?V(0,0,1):V(0,1,0)):up[j-1];
                right[j]=Vector3D.CrossProduct(tangent,refUp);right[j].Normalize();up[j]=Vector3D.CrossProduct(right[j],tangent);
                if(j>0)distance[j]=distance[j-1]+(spine[j]-spine[j-1]).Length;
            }
            return Grid(spine.Length-1,sides,(j,i)=>{
                double a=i*2*Math.PI/sides;return spine[j]+radius[j]*(up[j]*Math.Cos(a)+right[j]*Math.Sin(a));
            },(j,i)=>new Point((double)i/sides,repeats*distance[j]/distance[spine.Length-1]),true);
        }
        public static GeometryModel3D Located(MeshGeometry3D mesh,Material mat,double x,double y,double z){
            var m=new GeometryModel3D(mesh,mat){BackMaterial=mat,Transform=new TranslateTransform3D(x,y,z)};m.Freeze();return m;
        }
        public static void Light(Model3DGroup scene){
            scene.Children.Add(new AmbientLight(Color.FromRgb(115,120,128)));
            scene.Children.Add(new DirectionalLight(Color.FromRgb(218,210,195),V(.42,-.8,-1.0)));
            scene.Children.Add(new DirectionalLight(Color.FromRgb(103,117,131),V(-1,-.28,.45)));
        }
    }

    // The branch geometry and all contact queries evaluate this same swept cross section.
    static class PerchSurface
    {
        public const double HalfLength=2.95;
        public static double CentreY(double x){return -.016+.043*Math.Sin(x*1.52)+.021*Math.Sin(x*3.1+.8);}
        public static double CentreZ(double x){return .050*Math.Sin(x*1.6-.4)+.021*Math.Cos(x*2.7);}
        public static double Radius(double x,double a){
            return (.084+.010*Math.Sin(x*1.8)+.004*Math.Sin(x*4.2))*
                (1+.025*Math.Sin(5*a+x*.52)+.018*Math.Cos(9*a-x));
        }
        public static Point3D Surface(double x,double angle,double offset=0){
            double r=Radius(x,angle)+offset;
            return new Point3D(x,CentreY(x)+r*Math.Cos(angle),CentreZ(x)+r*Math.Sin(angle));
        }
        public static double RadialError(Point3D p){
            double z=p.Z-CentreZ(p.X),y=p.Y-CentreY(p.X);
            return Math.Sqrt(z*z+y*y)-Radius(p.X,Math.Atan2(z,y));
        }
    }
}
