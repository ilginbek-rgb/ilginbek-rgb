using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Tunek
{
    sealed partial class PerchFurniture:AviaryGeometry
    {
        public readonly Model3DGroup Root=new Model3DGroup();
        static readonly Material bark=Texture("Bark"),steel=Texture("Steel",.36,88),wall=Texture("DishSteel",.26,90),lip=ColorMaterial("#CBCBC5",.65,98),
            blackMetal=Texture("Steel",.42,72),endGrain=ColorMaterial("#A98459"),
            water=Texture("WaterSurface",.13,65),waterEdge=ColorMaterial("#A1AAA4",.40);
        readonly Model3DGroup surface=new Model3DGroup(),food=new Model3DGroup();
        readonly HashSet<Model3D> contents=new HashSet<Model3D>();
        internal bool IsContents(Model3D part){return contents.Contains(part);}
        readonly Dictionary<Model3D,Place> bowlParts=new Dictionary<Model3D,Place>();
        public Place? BowlFor(Model3D hit){Place value;return bowlParts.TryGetValue(hit,out value)?(Place?)value:null;}
        readonly PerchContact[] contacts={new PerchContact(),new PerchContact()};
        internal bool IsContactShadow(Model3D part){return part==contacts[0].Model||part==contacts[1].Model;}
        readonly MeshGeometry3D liquid=new MeshGeometry3D();
        readonly List<Point3D> calm=new List<Point3D>();
        const int LiquidRings=14,LiquidSides=56;
        const double LiquidRadius=.213,LiquidAngle=2*Math.PI/LiquidSides;
        static readonly double chordFactor=Math.Cos(.5*LiquidAngle);
        bool lastDip,still=true,hadBed;
        double rippleStart=-10,rippleX,rippleZ;
        Point3D priorTip;
        double priorTipAt=double.NegativeInfinity,priorLevel=double.NaN;
        readonly TranslateTransform3D waterLevel=new TranslateTransform3D(),foodLevel=new TranslateTransform3D();
        readonly List<GeometryModel3D>[] pieces={new List<GeometryModel3D>(),new List<GeometryModel3D>(),new List<GeometryModel3D>(),new List<GeometryModel3D>()};
        readonly int[] last={-1,-1,-1,-1};
        internal const double FoodX=-2.24,WaterX=2.19,DishZ=.52,Bottom=-.088,Width=1.16,Depth=.80;
        internal const double RimRadius=.263*Width;
        readonly Model3DGroup bed=new Model3DGroup();
        readonly ScaleTransform3D bedSize=new ScaleTransform3D(1,1,1,FoodX,0,DishZ);
        static Point WaterUV(Point3D p){
            return new Point(.495+.926*(p.X-WaterX)/.426,.501-.926*(p.Z-DishZ)/.426);
        }
        static MeshGeometry3D DishWall(double[,] rings,int sides){
            for(int i=0;i<rings.GetLength(0);i++){rings[i,0]*=Width;rings[i,1]*=Depth;}
            return Lathe(rings,sides);
        }
        readonly ScaleTransform3D waterWidth=new ScaleTransform3D(1,1,1,WaterX,0,DishZ);
        public static Point3D Contents(Bird s,bool drink){
            double mass=s.Bowl[0]+s.Bowl[1]+s.Bowl[2]+s.Nuts;
            double y=drink?.036+.160*Clamp(s.WaterBowl/40):.041+.156*Math.Sqrt(Clamp(mass/40))+.012;
            return P(drink?WaterX:FoodX,Bottom+Depth*y,DishZ);
        }
        public PerchFurniture(){
            const int length=112,sides=48;
            var log=Grid(length,sides,(j,i)=>PerchSurface.Surface(Mix(-PerchSurface.HalfLength,PerchSurface.HalfLength,j/(double)length),2*Math.PI*i/sides),
                (j,i)=>new Point(i/(double)sides,8.0*j/length),true);
            Root.Children.Add(Part(log,bark));
            foreach(double x in new[]{-PerchSurface.HalfLength,PerchSurface.HalfLength}){
                Root.Children.Add(Part(Grid(4,48,(j,i)=>{
                    double a=i*Math.PI/24;var rim=PerchSurface.Surface(x,a);
                    return P(x, Mix(PerchSurface.CentreY(x),rim.Y,j/4.0),Mix(PerchSurface.CentreZ(x),rim.Z,j/4.0));
                },(j,i)=>new Point(i/48.0,j/4.0),x<0),endGrain));
            }
            Twig(new[]{P(.90,-.005,-.015),P(1.05,.14,-.07),P(1.19,.25,-.11),P(1.28,.37,-.10)},new[]{.073,.060,.041,.018});
            Twig(new[]{P(-1.28,-.02,0),P(-1.43,-.11,.07),P(-1.58,-.16,.11)},new[]{.051,.039,.017});
            // A small wooden enrichment ring hangs from the natural fork.
            var ring=new Point3D[49];var rr=new double[49];
            for(int i=0;i<49;i++){double a=i*Math.PI/24;ring[i]=P(1.30+.122*Math.Cos(a),.22+.147*Math.Sin(a),-.11);rr[i]=.018;}
            Root.Children.Add(Part(Tube(ring,rr,10),endGrain));
            Bowl(FoodX);Bowl(WaterX);
            food.Transform=foodLevel;Root.Children.Add(food);
            bed.Transform=bedSize;
            var liquidPose=new Transform3DGroup();liquidPose.Children.Add(waterWidth);liquidPose.Children.Add(waterLevel);
            surface.Transform=liquidPose;Root.Children.Add(surface);
            const int rings=LiquidRings,segments=LiquidSides;
            for(int j=0;j<=rings;j++)for(int i=0;i<=segments;i++){
                double r=LiquidRadius*j/rings,a=2*Math.PI*i/segments;
                var point=P(WaterX+r*Math.Cos(a),.007*Smooth(.184,.213,r),DishZ+r*Math.Sin(a));
                liquid.Positions.Add(point);calm.Add(point);
                liquid.TextureCoordinates.Add(WaterUV(point));
                if(j==rings||i==segments)continue;
                int k=j*(segments+1)+i;Triangle(liquid,k,k+1,k+segments+1);Triangle(liquid,k+1,k+segments+2,k+segments+1);
            }
            liquid.TriangleIndices.Freeze();
            surface.Children.Add(new GeometryModel3D(liquid,water){BackMaterial=water});
            surface.Children.Add(Located(Lathe(new double[,]{{.207,.002},{.212,.006},{.211,.008}},64),waterEdge,WaterX,0,DishZ));
            foreach(var p in surface.Children){bowlParts[p]=Place.Suluk;contents.Add(p);}
            SeedFood();foreach(var contact in contacts)Root.Children.Add(contact.Model);
        }
        void Twig(Point3D[] p,double[] r){Root.Children.Add(Part(Tube(p,r,20,1.3),bark));}
        void Bowl(double x){
            int first=Root.Children.Count;
            // Continuous spun steel wall: base, outside, rolled lip, inside, inner bottom.
            double[,] profile={{.003,.002},{.139,.002},{.172,.012},{.193,.047},{.221,.133},{.245,.194},{.258,.201},
                {.263,.209},{.260,.217},{.252,.221},{.245,.218},{.237,.209},{.228,.187},{.210,.131},{.184,.061},{.157,.034},{.124,.027},{.001,.027}};
            Root.Children.Add(Located(DishWall(profile,128),wall,x,Bottom,DishZ));
            Root.Children.Add(Located(DishWall(new double[,]{{.249,.217},{.255,.221},{.258,.218}},80),lip,x,Bottom,DishZ));
            Root.Children.Add(Located(DishWall(new double[,]{{.205,.082},{.211,.083},{.214,.087},{.209,.09}},64),blackMetal,x,Bottom,DishZ));
            // The steel bracket meets the outside of the retaining band; the interior stays unobstructed.
            double collarZ=DishZ-.212*Width;
            Root.Children.Add(Part(Tube(new[]{P(x,PerchSurface.CentreY(x)-.02,PerchSurface.CentreZ(x)),
                P(x,Bottom-.040,.16),P(x,Bottom+.084*Depth,collarZ-.014)},new[]{.021,.023,.016},12),steel));
            for(int i=first;i<Root.Children.Count;i++)bowlParts[Root.Children[i]]=x==FoodX?Place.Yemlik:Place.Suluk;
        }
        void SeedFood(){
            var rng=new Random(5117);
            var mats=new[]{ColorMaterial("#AA8151"),ColorMaterial("#C99A62"),ColorMaterial("#8C693F"),ColorMaterial("#667843"),ColorMaterial("#BB743E"),ColorMaterial("#CE9953")};
            BitmapSource grainMap;using(var file=Resource("Pellets"))grainMap=Decode(file);
            var low=new FormatConvertedBitmap(new TransformedBitmap(grainMap,new ScaleTransform(.13,.13)),PixelFormats.Gray8,null,0);
            int sw=low.PixelWidth,sh=low.PixelHeight;var heights=new byte[sw*sh];low.CopyPixels(heights,sw,0);
            const int rings=44,sides=144;
            Func<int,int,Point> feedUV=(j,i)=>new Point(.5+.88*j/rings*Math.Cos(i*2*Math.PI/sides),.5+.88*j/rings*Math.Sin(i*2*Math.PI/sides));
            var bedMesh=Grid(rings,sides,(j,i)=>{
                double r=.201*j/rings,a=i*2*Math.PI/sides;var uv=feedUV(j,i);
                int ix=(int)((uv.X-Math.Floor(uv.X))*(sw-1)),iy=(int)((uv.Y-Math.Floor(uv.Y))*(sh-1));
                double relief=.027*(heights[iy*sw+ix]/255.0-.49);
                return P(FoodX+r*Math.Cos(a),.001+.014*(1-j/(double)rings)+relief,DishZ+r*Math.Sin(a));
            },feedUV);
            var bulk=Part(bedMesh,Texture(grainMap));bed.Children.Add(bulk);bowlParts[bulk]=Place.Yemlik;contents.Add(bulk);
            double[] sx={.21,.565,.64},sy={.108,.152,.584};
            for(int i=0;i<3;i++){
                var grainSurface=new CroppedBitmap(grainMap,new Int32Rect((int)(grainMap.PixelWidth*sx[i]),(int)(grainMap.PixelHeight*sy[i]),51,36));
                mats[i]=Texture(grainSurface);
            }
            var grain=Lathe(new double[,]{{.001,-.84},{.65,-.84},{.82,-.67},{.87,-.27},{.84,.49},{.69,.75},{.001,.79}},13);
            var nut=Lathe(new double[,]{{.04,-.9},{.7,-.66},{.78,-.32},{.53,-.10},{.84,.22},{.72,.63},{.12,.85}},7);
            var walnut=ColorMaterial("#B48952");
            for(int type=0;type<4;type++)for(int i=0;i<168;i++){
                double a=i*2.399963+(type*.85),r=.227*Math.Sqrt((i+.5)/168);
                var transforms=new Transform3DGroup();
                double sz=type==0?.0165:.021;
                transforms.Children.Add(new ScaleTransform3D(sz*1.28,sz*(1+rng.NextDouble()),sz));
                transforms.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(V(.4,0,1),20+100*rng.NextDouble())));
                transforms.Children.Add(new TranslateTransform3D(FoodX+r*Math.Cos(a),(.013*(1-r/.23))+.010*rng.NextDouble(),DishZ+r*Math.Sin(a)));
                var m=new GeometryModel3D(type==3?nut:grain,type==3?walnut:mats[type==0?rng.Next(3):type==1?3+rng.Next(2):5]){Transform=transforms};
                m.Freeze();pieces[type].Add(m);bowlParts[m]=Place.Yemlik;contents.Add(m);
            }
        }
        static double LiquidRingAt(Point3D local){
            // Inside a sector the two edges along each ring are parallel
            // chords. Distance along their common normal gives the exact
            // interpolation coordinate on both rendered triangles.
            double angle=Math.Atan2(local.Z,local.X);
            double centre=(Math.Floor(angle/LiquidAngle)+.5)*LiquidAngle;
            double projected=local.X*Math.Cos(centre)+local.Z*Math.Sin(centre);
            return projected*(LiquidRings/LiquidRadius)/chordFactor;
        }
        double SurfaceHeight(double ring){
            ring=Math.Max(0,Math.Min(LiquidRings,ring));
            int inner=Math.Min(LiquidRings-1,(int)ring);
            return Mix(calm[inner*(LiquidSides+1)].Y,calm[(inner+1)*(LiquidSides+1)].Y,ring-inner);
        }
        double WaterEntry(Point3D start,Point3D finish){
            var travel=finish-start;
            double latest=-1,scale=LiquidRings/(LiquidRadius*chordFactor);
            // Each pair of adjacent rings in one sector is a planar strip.
            // Intersect the actual path with the strips, including when its
            // first observed point lay beyond the rim.
            for(int sector=0;sector<LiquidSides;sector++){
                double centre=(sector+.5)*LiquidAngle;
                double x=Math.Cos(centre)*scale,z=Math.Sin(centre)*scale;
                double from=start.X*x+start.Z*z,span=travel.X*x+travel.Z*z;
                for(int ring=0;ring<LiquidRings;ring++){
                    double y=calm[ring*(LiquidSides+1)].Y;
                    double slope=calm[(ring+1)*(LiquidSides+1)].Y-y;
                    double closing=span*slope-travel.Y;
                    if(closing<=0)continue;
                    double t=(start.Y-y-(from-ring)*slope)/closing;
                    if(t<0||t>1||t<=latest)continue;
                    double at=from+t*span;
                    if(at<ring-1e-10||at>ring+1+1e-10)continue;
                    if(Math.Abs(at-LiquidRingAt(start+travel*t))<=1e-10)latest=t;
                }
            }
            // If no surface crossing was seen, the immersed sample is the
            // first place where water contact was actually measured.
            return latest<0?1:latest;
        }
        void Ripple(double now,Point3D tip,bool hasWater)
        {
            double dxLocal=(tip.X-WaterX)/waterWidth.ScaleX,dzLocal=(tip.Z-DishZ)/waterWidth.ScaleZ;
            double radius=Math.Sqrt(dxLocal*dxLocal+dzLocal*dzLocal);
            var local=new Point3D(dxLocal,tip.Y-waterLevel.OffsetY,dzLocal);
            // From the inner steel profile, the liquid below its free surface
            // narrows toward the bottom. A hook inside the wall displaces no water.
            double height=(tip.Y-Bottom)/Depth;
            double ring=hasWater&&radius<=LiquidRadius+1e-10?LiquidRingAt(local):double.PositiveInfinity;
            bool dipped=height>=.027&&ring<=LiquidRings+1e-10&&local.Y<=SurfaceHeight(ring)+1e-10&&
                radius*waterWidth.ScaleX<=Width*InnerRadius(height);
            if(!hasWater)rippleStart=double.NegativeInfinity;
            if(dipped&&!lastDip){
                var contact=local;rippleStart=now;
                if(priorLevel==waterLevel.OffsetY&&now>priorTipAt&&CameraTimeline.WithinGap(now,priorTipAt,.1)){
                    double t=WaterEntry(priorTip,local);
                    contact=priorTip+(local-priorTip)*t;rippleStart=priorTipAt+t*(now-priorTipAt);
                }
                rippleX=WaterX+contact.X;rippleZ=DishZ+contact.Z;
            }
            lastDip=dipped;priorTip=local;priorTipAt=now;priorLevel=hasWater?waterLevel.OffsetY:double.NaN;
            double age=now-rippleStart;
            if(age<0||age>1.1){if(!still){liquid.Positions=new Point3DCollection(calm);liquid.TextureCoordinates=new PointCollection(calm.ConvertAll(WaterUV));still=true;}return;}
            var ps=new Point3DCollection(calm.Count);var uvs=new PointCollection(calm.Count);
            foreach(var p in calm){
                double dx=p.X-rippleX,dz=p.Z-rippleZ,distance=Math.Sqrt(dx*dx+dz*dz);
                double delta=distance-.40*age;
                double wave=.005*Math.Exp(-3*age-480*delta*delta)*Math.Cos(79*delta);
                ps.Add(P(p.X,p.Y+wave,p.Z));var uv=WaterUV(p);
                double gradient=-.082*Math.Sin(79*delta)*Math.Exp(-3*age-480*delta*delta)/Math.Max(.012,distance);
                uvs.Add(new Point(uv.X+gradient*dx,uv.Y-gradient*dz));
            }
            liquid.Positions=ps;liquid.TextureCoordinates=uvs;still=false;
        }
        static double InnerRadius(double height){
            if(height<.034)return Mix(.124,.157,(height-.027)/.007);
            if(height<.061)return Mix(.157,.184,(height-.034)/.027);
            if(height<.131)return Mix(.184,.210,(height-.061)/.070);
            if(height<.187)return Mix(.210,.228,(height-.131)/.056);
            return Mix(.228,.237,(height-.187)/.022);
        }
        public void Update(Bird s,BirdMotion m,TranslateTransform3D offset=null){
            var tip=FeedingPose.Tip(m);
            UpdatePlaced(s,m,offset==null?tip:offset.Transform(tip),offset==null?0:offset.OffsetX);
        }
        internal void UpdatePlaced(Bird s,BirdMotion m,Point3D tip,double shiftX,bool fitted=false){
            for(int i=0;i<2;i++)contacts[i].Update(m.Feet[i],s.Room.CanReachHome||fitted,shiftX);
            double fill=Math.Min(1,s.WaterBowl/40);
            waterLevel.OffsetY=Contents(s,true).Y;
            double level=(waterLevel.OffsetY-Bottom)/Depth;
            // Interpolate the inner wall profile so low water stays inside the steel.
            double radius=InnerRadius(level);
            waterWidth.ScaleX=waterWidth.ScaleZ=Width*(radius-.003)/.213;
            Ripple(s.ObservationTime,tip,fill>=.0001);
            // An empty bowl exposes its metal interior, including from underneath.
            if(fill<.0001)Root.Children.Remove(surface);else if(!Root.Children.Contains(surface))Root.Children.Add(surface);
            double mass=s.Bowl[0]+s.Bowl[1]+s.Bowl[2]+s.Nuts;
            double oldHeight=foodLevel.OffsetY,oldScale=bedSize.ScaleX;
            foodLevel.OffsetY=Contents(s,false).Y-.012;
            double foodRadius=Width*(.158+.067*Math.Sqrt(Clamp(mass/40)));
            bedSize.ScaleX=bedSize.ScaleZ=foodRadius/.201;
            bool grainBed=s.Bowl[0]>=4&&s.Bowl[0]>=mass*.55;
            bool changed=grainBed!=hadBed;hadBed=grainBed;var counts=new int[4];
            for(int i=0;i<s.Bowl.Length;i++){counts[i]=mass<=.001?0:Math.Min(168,(int)Math.Ceiling((i==0&&grainBed?0:168)*Math.Min(1,Math.Sqrt(mass/10))*s.Bowl[i]/mass));if(counts[i]!=last[i])changed=true;}
            // Never sweep a bill between two different sets of food surfaces.
            if(changed||oldHeight!=foodLevel.OffsetY||oldScale!=bedSize.ScaleX)FoodEpoch=new object();
            if(changed){
                food.Children.Clear();if(grainBed)food.Children.Add(bed);
                for(int k=0;k<counts.Length;k++){for(int i=0;i<counts[k];i++)food.Children.Add(pieces[k][i*168/counts[k]]);last[k]=counts[k];}
            }
        }
    }
}
