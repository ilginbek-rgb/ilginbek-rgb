using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // One opaque, cambered mesh per wing. Each pennant has its own shaft, vanes, tip and overlap.
    sealed class FeatherWing:AviaryGeometry
    {
        struct Vertex {
            public double Span,Depth,Lift,Flex,Splay;
            public Point3D Rest,Socket;
            public int Follicle;
            public double RootSpan,RootDepth,Alula;
        }
        struct Section { public Point3D Lead;public Vector3D Chord,Normal; }
        readonly Section[] sections=new Section[73];
        const double SpanMin=-.19;
        internal const double SpanMax=1.94;
        static readonly double[] At={0,.12,.30,.51,.70,.85,.94,.985,1};
        static readonly Material dorsal=VaneMaterial("FeatherTop",.045),ventral=VaneMaterial("FeatherUnder",.025);
        readonly MeshGeometry3D mesh=new MeshGeometry3D();
        readonly List<Vertex> vertices=new List<Vertex>();
        readonly int side;
        readonly SideProfile profile;
        public readonly GeometryModel3D Model;
        double previousOpen=-1;
        readonly double[] previousLength=new double[FeatherSense.Primaries];
        readonly int[] primaryStart=new int[FeatherSense.Primaries];
        internal readonly byte[] ContactBands;
        public GeometryModel3D Released {get;private set;}
        static Material VaneMaterial(string name,double gloss)
        {
            using(var f=Resource(name)){
                var src=new FormatConvertedBitmap(Decode(f),PixelFormats.Bgra32,null,0);
                int w=src.PixelWidth,h=src.PixelHeight;var pixels=new byte[w*h*4];
                src.CopyPixels(pixels,w*4,0);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    double t=y/(double)(h-1),across=(x*4.0/w)%1;
                    double spine=.50+.017*Math.Sin(3*t),distance=Math.Abs(across-spine);
                    // Modulate the photographed vane with the shadow of its overlap and the raised shaft.
                    double overlap=Smooth(.67,.97,across)*(.11+.13*Math.Sin(Math.PI*t));
                    double shaft=(1-Smooth(.006,.036,distance))*(1-.82*t);
                    double lip=Smooth(.88,.97,t)*.06+(.065*(1-Smooth(.02,.13,across)));
                    int k=4*(y*w+x);
                    for(int c=0;c<3;c++)pixels[k+c]=(byte)Math.Min(255,pixels[k+c]*(1-overlap+lip)+shaft*24);
                }
                var img=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);img.Freeze();
                return Texture(img,gloss,35);
            }
        }
        public FeatherWing(int side){
            this.side=side;profile=GreyMesh.Data.Profile;
            LeadingEdge();
            // Shoulder tertials run back along the flank. Secondaries ride the ulna; primaries ride the hand.
            for(int i=0;i<12;i++){
                double f=i/11.0;
                Feather(1,.04+.72*f,.02,.08+.95*f,.49+.22*Math.Sin(Math.PI*.73*f),.142+.022*f,.009+.011*f,i);
            }
            for(int i=0;i<10;i++){
                double f=i/9.0;
                double tip=1.02+.72*Math.Sin(f*1.78)-.052*Smooth(.80,1,f);
                Feather(0,.71+.34*f,.025,tip,.86-.62*f+.075*Math.Sin(f*Math.PI),.149-.040*f,.023+.021*f,i);
            }
            // Stagger the greater, median and lesser coverts. Their overlap closes the wing ahead of the remiges.
            for(int row=0;row<3;row++){
                int count=14+row*2;
                for(int i=0;i<count;i++){
                    double f=(i+.35*(row%2))/(count-.4),s=.015+(1.08-.07*row)*f;
                    double d=.010+.055*(2-row);
                    Feather(2,s,d,s+.07+(.35-.055*row)*f,d+.42-.105*row+.026*Math.Sin(1.7*i),.093-.012*row,.045+.022*row+.009*f,i+row*3);
                }
            }
            for(int row=0;row<2;row++)for(int i=0;i<15;i++){
                double f=(i+.35*row)/14.5,s=-.055+1.09*f;
                Feather(2,s,.025+.04*row,s+.09+.18*f,.25+.13*row+.035*Math.Sin(Math.PI*f),.102,
                    -.061+.019*row+.010*f,i+row*2);
            }
            // Small mantle coverts round the leading edge and bridge the wing to the scapular tract.
            for(int i=0;i<16;i++){
                double f=i/15.0;
                Feather(2,-.075+.98*f,-.055+.055*f,.03+1.00*f,.15+.04*f,.091-.018*f,.108-.055*f,i+7);
            }
            // Three thumb feathers sit at the wrist and peel away slightly during braking.
            for(int i=0;i<3;i++)
                Feather(2,.68+.030*i,-.040+.020*i,.89+.055*i,.14+.024*i,.048,.083+.006*i,i,true);
            mesh.TextureCoordinates.Freeze();mesh.TriangleIndices.Freeze();
            ContactBands=vertices.ConvertAll(v=>(byte)(v.Span<.55?0:v.Span<1.08?1:2)).ToArray();
            Model=new GeometryModel3D(mesh,dorsal){BackMaterial=ventral};
        }
        void Feather(int type,double s0,double d0,double s1,double d1,double halfWidth,double layer,int index,bool alula=false){
            int start=vertices.Count;
            if(type==0)primaryStart[index]=start;
            double ds=s1-s0,dd=d1-d0,len=Math.Sqrt(ds*ds+dd*dd);
            double bend=(type==0?.054:type==1?.032:.015)+.009*Math.Sin(index*2.39+type);
            var socket=Folded(s0,d0,-.015);
            for(int r=0;r<At.Length;r++){
                double t=At[r],envelope=Math.Pow(Math.Max(0,Math.Sin(t*Math.PI)),type==0?.58:.43)+.28*(1-t)*(1-t);
                envelope=Math.Max(.012,envelope);
                for(int c=0;c<5;c++){
                    double across=c*.5-1,rad=halfWidth*envelope*across*(across<0?1.12:type==0?.68:.92);
                    double span=s0+ds*t+rad*dd/len+bend*Math.Sin(t*Math.PI);
                    double depth=d0+dd*t-rad*ds/len;
                    double camber=layer<0?-.014:.021;
                    double lift=layer+(camber*(1-across*across)+.028*across)*envelope-.025*t*t+.010*Math.Sin(index*2.2)*t;
                    var v=new Vertex{Span=span,Depth=depth,Lift=lift,Flex=t*t*(type==0?1:type==1?.66:.23),
                        Splay=type==0?(index/9.0-.44)*t*t:0};
                    v.Rest=Folded(span,depth,layer<0?-.024:(type==2?-.013:-.006)+.016*t+lift*.13);
                    v.Socket=socket;v.RootSpan=s0;v.RootDepth=d0;v.Follicle=type==0?index+1:0;
                    v.Alula=alula?t*t:0;
                    vertices.Add(v);
                    double baseV=.012+.067*(1+Math.Sin(index*2.39))*.5;
                    mesh.TextureCoordinates.Add(new Point((type+.025+.95*c/4.0)/4,baseV+(.988-baseV)*t));
                }
            }
            for(int r=0;r<At.Length-1;r++)for(int c=0;c<4;c++){
                int a=start+r*5+c,b=a+1,e=a+5,d=e+1;
                if(side>0){Append(a,b,e);Append(b,d,e);}else{Append(a,e,b);Append(b,e,d);}
            }
        }
        Point3D Folded(double span,double depth,double offset){
            double y=.754-.398*span-.52*depth,z=.070-.47*span-.20*depth;
            return P(side*Math.Max(.018,profile.At(side,y,z)+offset),y,z);
        }
        void LeadingEdge(){
            const int strips=24,ring=12;
            for(int j=0;j<=strips;j++)for(int k=0;k<=ring;k++){
                double f=j/(double)strips,a=2*Math.PI*k/ring,s=-.105+1.15*f;
                double chord=.012+.40*(1-Math.Pow(f,1.45));
                double depth=-.056+chord*(1-Math.Cos(a))*.5;
                double thick=(.011+.061*(1-f))*Math.Sin(a);
                vertices.Add(new Vertex{Span=s,Depth=depth,Lift=.029+thick,Rest=Folded(s,depth,-.05)});
                mesh.TextureCoordinates.Add(new Point((2.12+.72*f)/4,.25+.38*(1-Math.Cos(a))*.5));
            }
            for(int j=0;j<strips;j++)for(int k=0;k<ring;k++){
                int a=j*(ring+1)+k,b=a+1,c=a+ring+1,d=c+1;
                if(side>0){Append(a,c,b);Append(b,c,d);}else{Append(a,b,c);Append(b,d,c);}
            }
        }
        void Append(int a,int b,int c){mesh.TriangleIndices.Add(a);mesh.TriangleIndices.Add(b);mesh.TriangleIndices.Add(c);}
        static Vector3D Direction(double elevation,double sweep){
            double e=elevation*Math.PI/180,s=sweep*Math.PI/180;
            return V(Math.Cos(e)*Math.Cos(s),Math.Sin(e),Math.Cos(e)*Math.Sin(s));
        }
        GeometryModel3D Detach(int feather)
        {
            var loose=new MeshGeometry3D();
            int start=primaryStart[feather];
            for(int i=0;i<5*At.Length;i++){
                loose.Positions.Add(mesh.Positions[start+i]);
                loose.TextureCoordinates.Add(mesh.TextureCoordinates[start+i]);
            }
            for(int j=0;j<At.Length-1;j++)for(int k=0;k<4;k++){
                int a=j*5+k,b=a+1,c=a+5,d=c+1;
                loose.TriangleIndices.Add(a);loose.TriangleIndices.Add(side>0?b:c);loose.TriangleIndices.Add(side>0?c:b);
                loose.TriangleIndices.Add(b);loose.TriangleIndices.Add(side>0?d:c);loose.TriangleIndices.Add(side>0?c:d);
            }
            loose.Freeze();
            return new GeometryModel3D(loose,dorsal){BackMaterial=ventral};
        }
        internal static double SweepAngle(double yaw,double tucked){
            // In a narrow space the stroke plane lines up with room depth.
            // Switching directly between -90 and +90 at the front swaps
            // leading and trailing edges even for an infinitesimal turn.
            // Integrate a unit slope that eases to zero over the outer
            // half of the turn. Its integral at full yaw is 3/4. Both
            // velocity and acceleration match the aligned plane there.
            double turn=Clamp(Math.Abs(yaw)/BirdMotion.FlightYaw);
            double u=Math.Max(0,2*turn-1);
            double bearing=90*(turn-.25*u*u*u*(2-u))/.75;
            return (Math.Sign(yaw)*bearing-yaw)*tucked;
        }
        // For one stroke only the degree of folding varies during contact
        // fitting. Keep the current shaft direction and its delayed opening.
        struct Fold {
            internal Point3D Rest;
            internal Vector3D Travel;
            internal double Delay;
            internal Point3D At(double open){return Rest+(open-Delay*open*(1-open))*Travel;}
        }
        Fold[] stroke;
        internal Point3D AtOpening(int index,double open){
            if(open>0)return stroke[index].At(open);
            var v=vertices[index];
            return v.Follicle==0?v.Rest:v.Socket+previousLength[v.Follicle-1]*(v.Rest-v.Socket);
        }
        internal void FitOpening(double open){
            if(previousOpen==open)return;
            var ps=new Point3DCollection(vertices.Count);
            for(int i=0;i<vertices.Count;i++)ps.Add(AtOpening(i,open));
            mesh.Positions=ps;previousOpen=open;
        }
        public void Update(BirdMotion m,FeatherSense feathers=null,double extension=1){
            double open=m.Spread*extension;
            Released=null;
            bool changed=false;
            for(int i=0;i<previousLength.Length;i++){
                double length=feathers==null?1:feathers.Length[(side<0?0:FeatherSense.Primaries)+i];
                if(previousLength[i]>=.99&&length==0)Released=Detach(i);
                changed|=length!=previousLength[i];previousLength[i]=length;
            }
            if(open==0&&previousOpen==0&&!changed)return;
            var ps=new Point3DCollection(vertices.Count);
            if(open==0){for(int i=0;i<vertices.Count;i++)ps.Add(AtOpening(i,0));}
            else{
                var root=P(.207,.729,.025);
                // Rotate the stroke plane about the shoulder, keeping the
                // articulated elbow and wrist moving through a narrow gap.
                var sweep=Matrix3D.Identity;
                if(m.ShoulderSweep>0){
                    var inverse=FeedingPose.BodyTransform(m);inverse.Invert();
                    var vertical=inverse.Transform(V(0,1,0));
                    double angle=SweepAngle(m.Yaw,m.ShoulderSweep);
                    sweep.RotateAt(new Quaternion(vertical,angle),P(side*root.X,root.Y,root.Z));
                }
                var upper=Direction(m.Beat,-18-11*m.Recovery);
                var fore=Direction(Mix(m.Beat,m.HandBeat,.55)-7,12-20*m.Recovery+7*m.Brake);
                var hand=Direction(m.HandBeat-7,-11-34*m.Recovery+10*m.Brake);
                var elbow=root+.37*upper;var wrist=elbow+.40*fore;
                for(int j=0;j<sections.Length;j++){
                    double s=Mix(SpanMin,SpanMax,j/(double)(sections.Length-1));
                    var leading=s<.37?root+s*upper:s<.77?elbow+(s-.37)*fore:wrist+(s-.77)*hand;
                    var axis=upper+Smooth(.27,.47,s)*(fore-upper)+Smooth(.67,.87,s)*(hand-fore);axis.Normalize();
                    var lateralForward=Vector3D.CrossProduct(axis,V(0,1,0));lateralForward.Normalize();
                    var forward=V(0,0,.79)+.21*lateralForward;forward.Normalize();
                    var normal=Vector3D.CrossProduct(forward,axis);
                    normal.Normalize();
                    double incidence=m.Twist*Math.PI/180*(.38+.62*Smooth(.37,1.62,s));
                    double cs=Math.Cos(incidence),sn=Math.Sin(incidence);
                    sections[j]=new Section{Lead=leading,Chord=-forward*cs-normal*sn,Normal=normal*cs-forward*sn};
                }
                if(stroke==null)stroke=new Fold[vertices.Count];
                int index=0;
                foreach(var v in vertices){
                    double growth=v.Follicle==0?1:previousLength[v.Follicle-1];
                    double s=Mix(v.RootSpan,v.Span,growth)+.16*growth*v.Splay*(m.Fan-.60);
                    double station=Clamp((s-SpanMin)/(SpanMax-SpanMin))*(sections.Length-1);
                    int j=Math.Min((int)station,sections.Length-2);double q=station-j;
                    var a=sections[j];var b=sections[j+1];
                    double depth=Mix(v.RootDepth,v.Depth,growth)+.095*growth*v.Splay*(1-m.Fan);
                    double lift=v.Lift+.052*Math.Sin(Math.PI*Clamp(depth/.73))-.055*depth*depth+.075*v.Alula*m.Brake;
                    // Passive camber and wrist lag increase toward unsupported feather tips.
                    lift+=growth*v.Flex*(m.Beat-m.HandBeat)*.0026*(.35+.65*Clamp((s-.42)/1.16));
                    if(v.Follicle>0)lift=Mix(.025,lift,growth);
                    var leading=a.Lead+q*(b.Lead-a.Lead)+depth*(a.Chord+q*(b.Chord-a.Chord))+lift*(a.Normal+q*(b.Normal-a.Normal));
                    leading.X*=side;
                    if(m.ShoulderSweep>0)leading=sweep.Transform(leading);
                    var rest=growth==1?v.Rest:v.Socket+growth*(v.Rest-v.Socket);
                    // The hand remains swept along the flank until the forearm opens.
                    stroke[index]=new Fold{Rest=rest,Travel=leading-rest,Delay=.32*Clamp((s-.45)/1.25)};
                    ps.Add(stroke[index++].At(open));
                }
            }
            mesh.Positions=ps;previousOpen=open;
        }
    }
}
