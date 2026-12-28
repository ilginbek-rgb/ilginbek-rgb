using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // The entrance is an opening in the front mesh. The back wall and floor are inside the cavity.
    sealed class NestHollow:AviaryGeometry
    {
        internal const int WidthDip=458,HeightDip=308;
        const double Height=2.57,Centre=1.30,HalfWidth=1.84,HalfHeight=1.045,Radius=2.025;
        const double WallDepth=.175,FloorLevel=.118;
        const int Edges=96;
        readonly Model3DGroup wood=new Model3DGroup();
        readonly MeshGeometry3D outerBark;
        readonly Model3D boughModel;
        readonly ModelVisual3D model;
        internal readonly Viewport3D View=new Viewport3D();
        // The middle of this bough arches toward the entrance. The ends
        // remain rooted in the walls. From below, the rim clears the toes.
        static readonly Point3D[] limb={P(-1.86,.485,.295),P(-1.23,.575,.87),P(-.71,.561,.90),
            P(-.23,.574,.86),P(.33,.568,.87),P(.77,.559,.89),P(1.23,.564,.90),P(1.87,.515,.31)};
        static readonly double[] radii={.098,.080,.084,.077,.081,.084,.076,.093};
        static Point Ring(int i,bool boundary)
        {
            double a=2*Math.PI*i/Edges,c=Math.Cos(a),s=Math.Sin(a);
            if(boundary){
                double f=1/Math.Max(Math.Abs(c),Math.Abs(s));
                return new Point(c*f*Math.PI,(1+s*f)*Height*.5);
            }
            // Soft shoulders keep headroom on both sides of the hollow.
            double irregular=1+.017*Math.Sin(5*a+.6)+.011*Math.Cos(9*a)+.007*Math.Sin(17*a);
            double f0=irregular/Math.Pow(Math.Pow(c,4)+Math.Pow(s,4),.25);
            double sill=.105*Math.Pow(Math.Max(0,-s*f0),6);
            return new Point(Math.Asin(c*HalfWidth*f0/Radius),Centre+s*HalfHeight*f0-sill);
        }
        static Point3D Wall(Point uv,double depth){
            double a=uv.X,y=uv.Y;
            double t=y/Height,side=Math.Sin(a);
            double r=Radius+.047*Math.Sin(3*a+.82*y)+.036*Math.Cos(5*a-y*.8)+.018*Math.Cos(15*a+y*.15);
            r+=.06*Math.Pow(1-t,4)-.207*Math.Pow(t,4)+.026*Math.Sin(2.1*y+4*a);
            double chipped=.052*Math.Sin(4*a)+.033*Math.Cos(7*a+.8)+.020*Math.Cos(14*a);
            double crown=chipped-.146*Math.Pow(side,4)-.065*side-.028;
            double root=.037*Math.Cos(5*a)+.033*Math.Sin(9*a)+.045*Math.Pow(side,4);
            return P((r+depth)*side+.046*(y-Centre)+.024*Math.Sin(y*3.1),
                y+crown*Math.Pow(t,6)+root*Math.Pow(1-t,5),(r+depth)*Math.Cos(a)*.59);
        }
        static Material CutWood(bool inner){
            const int size=256;var pixels=new byte[size*size*4];var random=new Random(281);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                double u=(x-121)/116.0,v=(y-127)/126.0;
                double angle=Math.Atan2(v,u),radius=Math.Sqrt(u*u+v*v);
                double ring=radius*(25+.8*Math.Sin(angle*3)+.33*Math.Cos(angle*8))+.18*Math.Sin(u*14+v*9);
                double pores=Math.Pow(.5+.5*Math.Cos(2*Math.PI*ring),5);
                double split=Math.Max(0,1-Math.Abs(Math.Sin(angle*3.5+.09*Math.Sin(radius*6)))*54)*Math.Max(0,radius-.38);
                double grain=1-.28*pores-.68*split+.15*(random.NextDouble()-.5)+.07*Math.Sin(3*radius+angle);
                int k=4*(y*size+x);
                pixels[k]=(byte)((inner?46:88)*grain);pixels[k+1]=(byte)((inner?64:121)*grain);
                pixels[k+2]=(byte)((inner?81:155)*grain);pixels[k+3]=255;
            }
            return Texture(BitmapSource.Create(size,size,96,96,PixelFormats.Bgra32,null,pixels,size*4));
        }
        static Point Front(int row,int i){
            var hole=Ring(i,false);return hole+(Ring(i,true)-hole)*(row/22.0);
        }
        static Material InnerBark(){
            // The back of the cavity is in shade. Keep the grain visible at
            // the bottom rather than putting a black disc behind the entrance.
            using(var stream=Resource("Bark")){
                var image=new FormatConvertedBitmap(Decode(stream),PixelFormats.Bgra32,null,0);
                int w=image.PixelWidth,h=image.PixelHeight;var pixels=new byte[w*h*4];
                image.CopyPixels(pixels,w*4,0);
                for(int y=0;y<h;y++){
                    double light=.082+.255*Smooth(.05,1.0,y/(double)h);
                    for(int x=0;x<w;x++){
                        int k=(y*w+x)*4;
                        pixels[k]=(byte)(pixels[k]*light*.69);
                        pixels[k+1]=(byte)(pixels[k+1]*light*.82);
                        pixels[k+2]=(byte)(pixels[k+2]*light);
                    }
                }
                return Texture(BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4));
            }
        }
        static double LitterHeight(double f,double a){
            return FloorLevel+.07*Math.Pow(f,5)+.135*Math.Pow(f,2)*Math.Max(0,-Math.Sin(a))+
                .017*f*Math.Sin(a*13+f*12)+.014*f*Math.Cos(7*a);
        }
        static Point3D FloorPoint(double a,double f){
            var end=Wall(new Point(a,FloorLevel),-WallDepth);
            return P(end.X*f,LitterHeight(f,Math.PI*.5-a),end.Z*f);
        }
        // A low, bevelled sill at the front of the bedding. Its straight
        // crown is a separate contact surface, well below the interior bough.
        static readonly Point3D[] sill={
            P(0,.328,.865),P(0,.313,.923),P(0,.282,.967),P(0,.103,.997),
            P(0,.082,.812),P(0,.279,.807),P(0,.328,.865)};
        static Point3D SillPoint(int i,double t){
            var p=sill[i];p.X=1.295*(2*t-1);
            if(i>0&&i<sill.Length-1){
                p.Y+=.006*Math.Sin(20*t+i)+.004*Math.Cos(34*t);
                p.Z+=.008*Math.Sin(15*t+i);
            }
            return p;
        }
        static void Bedding(Model3DGroup wood,Material material){
            // Recessed floor with a lip at the wall and short, irregular wood flakes.
            wood.Children.Add(Part(Grid(12,Edges,(r,i)=>FloorPoint(2*Math.PI*i/Edges,r/12.0),
                (r,i)=>new Point(.5+.48*r/12*Math.Cos(2*i*Math.PI/Edges),.5+.48*r/12*Math.Sin(2*i*Math.PI/Edges))),material));
            var random=new Random(436);
            var flakes=new MeshGeometry3D();
            for(int n=0;n<580;n++){
                double a=2*Math.PI*random.NextDouble(),f=.95*Math.Sqrt(random.NextDouble());
                double x=f*1.78*Math.Cos(a),z=f*1.03*Math.Sin(a);
                double y=LitterHeight(f,a)+.008+.035*random.NextDouble();
                double t=2*Math.PI*random.NextDouble(),size=.018+.055*random.NextDouble();
                var u=V(Math.Cos(t),.09,Math.Sin(t))*size;var v=V(-Math.Sin(t),.31,Math.Cos(t))*size*.39;
                int start=flakes.Positions.Count;
                var c=P(x,y,z);
                flakes.Positions.Add(c-u);flakes.Positions.Add(c+v);flakes.Positions.Add(c+u);flakes.Positions.Add(c-v);
                double uv=random.NextDouble();
                for(int k=0;k<4;k++)flakes.TextureCoordinates.Add(new Point(uv+.012*k,.17+.022*k));
                Triangle(flakes,start,start+1,start+2);Triangle(flakes,start,start+2,start+3);
            }
            flakes.Freeze();wood.Children.Add(Part(flakes,CutWood(false)));
        }
        internal NestHollow()
        {
            Light(wood);
            Material bark=Texture("Bark"),rim=CutWood(true),endGrain=CutWood(false),inside=InnerBark();
            outerBark=Grid(22,Edges,(r,i)=>Wall(Front(r,i),0),(r,i)=>{
                var p=Front(r,i);return new Point(2*p.X/Math.PI,1-p.Y/Height);
            });
            wood.Children.Add(Part(outerBark,bark));
            wood.Children.Add(Part(Grid(3,Edges,(r,i)=>Wall(Ring(i,false),-WallDepth*r/3),
                (r,i)=>{double a=2*Math.PI*i/Edges;return new Point(.5+(.46-.035*r)*Math.Cos(a),.5+(.46-.035*r)*Math.Sin(a));}),rim));
            // Peel the same hole out of the inner shell, including its rear half.
            wood.Children.Add(Part(Grid(22,Edges,(r,i)=>Wall(Front(r,i),-WallDepth),
                (r,i)=>{var p=Front(r,i);return new Point(2*p.X/Math.PI,1-p.Y/Height);},true),inside));
            foreach(double y in new[]{.0,Height}){
                double level=y;
                wood.Children.Add(Part(Grid(8,Edges,(r,i)=>{
                    var end=Wall(new Point(2*Math.PI*i/Edges,level),0);
                    double f=r/8.0;
                    return P(end.X*f,level+(end.Y-level)*f,end.Z*f);
                },(r,i)=>{double a=2*Math.PI*i/Edges;return new Point(.5+.48*r/8*Math.Sin(a),.5+.48*r/8*Math.Cos(a));}),level<1?inside:endGrain));
            }
            Bedding(wood,rim);
            wood.Children.Add(Part(Grid(32,sill.Length-1,(r,i)=>SillPoint(i,r/32.0),
                (r,i)=>new Point(r/16.0,i*.12)),bark));
            boughModel=Part(Tube(limb,radii,24,3.3),bark);
            wood.Children.Add(boughModel);
            var twig=new[]{limb[6],P(1.43,.59,.79),P(1.52,.68,.75)};
            wood.Children.Add(Part(Tube(twig,new[]{.055,.037,.029},15),bark));
            wood.Freeze();model=new ModelVisual3D{Content=wood};View.Children.Add(model);
            var aim=P(-.063,1.38,.04);var offset=V(.65,.93,15);
            View.Camera=new OrthographicCamera(aim+offset,-offset,V(0,1,0),4.52){NearPlaneDistance=.30,FarPlaneDistance=24};
        }
        Point Project(Point3D p){return model.TransformToAncestor(View).Transform(p);}
        // Project exactly the same frozen meshes as the window. Physical desktop
        // coordinates in pixels, depth positive towards the viewer, based at the bough.
        Matrix3D DesktopProjection(Point origin,double dpi,double depthPx){
            var camera=(OrthographicCamera)View.Camera;
            var normal=-camera.LookDirection;normal.Normalize();
            var p=Project(P(0,0,0));
            var x=(Project(P(1,0,0))-p)*dpi;var y=(Project(P(0,1,0))-p)*dpi;var z=(Project(P(0,0,1))-p)*dpi;
            double s=View.ActualWidth*dpi/camera.Width;
            var bough=((Vector3D)limb[1]+(Vector3D)limb[limb.Length-2])*.5;
            return new Matrix3D(x.X,x.Y,normal.X*s,0,y.X,y.Y,normal.Y*s,0,z.X,z.Y,normal.Z*s,0,
                origin.X+dpi*p.X,origin.Y+dpi*p.Y,depthPx-s*Vector3D.DotProduct(normal,bough),1);
        }
        // The front of a curved hollow is a bound, not a flat wall.
        // Row zero is the rim. Use the same vertices as the 2D aperture.
        internal object FrontWall(double dpi,double depthPx,Func<Point,object> coordinates){
            var screen=DesktopProjection(new Point(),dpi,depthPx);
            var vertices=outerBark.Positions;
            return new{
                outer=OuterContour().Select(coordinates).ToArray(),
                hole=HoleContour().Select(coordinates).ToArray(),
                depthPx=vertices.Max(p=>screen.Transform(p).Z),
                holeDepthPx=Enumerable.Range(0,Edges/3).Select(i=>screen.Transform(vertices[i*3]).Z).ToArray()
            };
        }
        internal MeshFrame DesktopSurfaces(Point origin,double dpi,DateTime at,double depthPx=0){
            var screen=DesktopProjection(origin,dpi,depthPx);
            var scene=new MeshFrame(at);
            var reader=new SurfaceReader();
            foreach(var part in wood.Children)
                reader.Add(scene,part,screen,part==boughModel?SpatialRetina.NestBough:15,false,null,null);
            return scene;
        }
        internal Point Grip(bool right){
            int i=right?limb.Length-2:1;return Project(limb[i]+V(0,radii[i],0));
        }
        internal Rect Opening(){
            var rect=Rect.Empty;
            for(int i=0;i<Edges;i++)rect.Union(Project(Wall(Ring(i,false),0)));
            return rect;
        }
        internal Rect Outline(){return model.TransformToAncestor(View).TransformBounds(wood.Bounds);}
        internal Point Floor(){return Project(P(0,FloorLevel,0));}
        internal Point EntranceRim(bool right){return Project(SillPoint(0,right?1:0));}
        internal Point FloorEnd(bool right){return Project(FloorPoint((right?.5:-.5)*Math.PI,.95));}
        internal Point Ceiling(){return Project(P(0,Height-.07,0));}
        internal double GripRadius(){return (Grip(false)-Project(limb[1])).Length;}
        internal Point[] HoleContour(){return Enumerable.Range(0,Edges/3).Select(i=>Project(outerBark.Positions[i*3])).ToArray();}
        internal Point[] OuterContour(){
            // Scan the projected trunk skin, excluding the projecting limb. Each slice of this
            // solid has a left and a right edge; the aperture is supplied as a separate contour.
            const int levels=8,sides=48,slices=28;
            var grid=new Point[levels+1,sides+1];var bounds=Rect.Empty;
            for(int j=0;j<=levels;j++)for(int i=0;i<=sides;i++){
                var p=Project(Wall(new Point(2*Math.PI*i/sides,Height*j/levels),0));grid[j,i]=p;bounds.Union(p);
            }
            var left=new List<Point>();var right=new List<Point>();
            for(int k=0;k<=slices;k++){
                double y=bounds.Top+bounds.Height*(.0001+.9998*k/slices),lo=Double.MaxValue,hi=Double.MinValue;
                for(int j=0;j<=levels;j++)for(int i=0;i<sides;i++){
                    Cut(grid[j,i],grid[j,i+1],y,ref lo,ref hi);
                    if(j<levels)Cut(grid[j,i],grid[j+1,i],y,ref lo,ref hi);
                }
                if(lo<=hi){left.Add(new Point(lo,y));right.Add(new Point(hi,y));}
            }
            right.Reverse();left.AddRange(right);return left.ToArray();
        }
        static void Cut(Point a,Point b,double y,ref double lo,ref double hi){
            if((a.Y>y)==(b.Y>y))return;
            double x=a.X+(b.X-a.X)*(y-a.Y)/(b.Y-a.Y);lo=Math.Min(lo,x);hi=Math.Max(hi,x);
        }
    }
}
