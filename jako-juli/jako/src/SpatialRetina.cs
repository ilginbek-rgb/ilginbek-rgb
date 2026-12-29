using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // This is a sensory sample, never a screenshot of the panel. Source tags
    // bound visible regions. Cell responses have no access to object names.
    internal sealed class SpatialFrame
    {
        internal const int W=320,H=180;
        internal readonly byte[] Bgr=new byte[W*H*4],Source=new byte[W*H];
        // Two fractional bits per attenuated channel for visible 3D surfaces.
        // This frame-local precision resolves neighbouring 8-bit shades that
        // otherwise collapse to a single display value during a partial blink.
        internal byte[] LidFractions;
        internal readonly float[] Distance=new float[W*H];
        internal readonly int[] Pixels=new int[16];
        internal readonly DateTime At;
        internal readonly EyePose Eyes;
        internal DateTime CameraAt,PeerAt,MeshAt,HollowRevision;
        internal int RoomWidth,RoomHeight;
        internal double Acquired;
        internal TimeSpan? CameraTime;
        internal EyeEvidence Evidence;
        internal bool HasMesh;
        internal string MeshSession,PendingMeshSession;
        internal double? MeshPerchY;
        internal double MeshBodyDepth;
        internal PerchSight[] Supports=new PerchSight[0];
        internal double[] ResidentGrip;
        internal int ResidentPatch=-1;
        internal System.Drawing.Rectangle Body;
        internal byte[] CropIndex;
        // Published frames keep their own depth tags. This small, lazy index
        // certifies all-room tiles without retaining a second camera image.
        const int TileSide=8,TileColumns=(W+TileSide-1)/TileSide;
        byte[] roomTiles;
        internal bool AllRoomTiles(int left,int top,int right,int bottom){
            if(roomTiles==null)roomTiles=new byte[TileColumns*((H+TileSide-1)/TileSide)];
            for(int y=top/TileSide;y<=bottom/TileSide;y++)for(int x=left/TileSide;x<=right/TileSide;x++){
                int slot=y*TileColumns+x;
                if(roomTiles[slot]==0){
                    bool clear=true;
                    int endX=Math.Min(W,(x+1)*TileSide),endY=Math.Min(H,(y+1)*TileSide);
                    for(int row=y*TileSide;row<endY&&clear;row++)
                        for(int col=x*TileSide;col<endX;col++)if(Source[row*W+col]!=7){clear=false;break;}
                    roomTiles[slot]=clear?(byte)1:(byte)2;
                }
                if(roomTiles[slot]!=1)return false;
            }
            return true;
        }
        internal readonly System.Collections.Generic.List<ParrotSight> Regions=new System.Collections.Generic.List<ParrotSight>();
        internal SpatialFrame(EyePose pose,DateTime now){Eyes=pose;At=now;}
        // Use only after checking the lid aperture. 2D crops have no sublevels.
        internal int SurfaceChannel(int k,int channel,double open){
            // Only undo the known eyelid gain. Do not normalize the scene
            // lighting or change the retinal signal used for contrast.
            double light=Bgr[4*k+channel];
            if(open==1)return (int)light;
            if(HasSublevels(k)){
                int sub=(LidFractions[k]>>(2*channel))&3;
                // The midpoint error is at most 1/8 before gain correction.
                light+=(sub-1.5)*.25;
            }
            return Math.Min(255,(int)(light/open+.5));
        }
        // All six fractional bits can legitimately be zero. Mark each
        // measured pixel separately, including in mixed 2D and 3D frames.
        internal const byte SublevelFlag=1<<6;
        internal bool HasSublevels(int k){
            return LidFractions!=null&&(LidFractions[k]&SublevelFlag)!=0;
        }
        internal bool SameRoomGrid(SpatialFrame other){
            return other!=null&&RoomWidth>0&&RoomHeight>0&&RoomWidth==other.RoomWidth&&RoomHeight==other.RoomHeight;
        }
        internal bool Current(DateTime now){
            return CareReading.Recent(now,At,.75)&&CareReading.Recent(now,CameraAt,CameraTimeline.SightTimeout)
                &&(PeerAt==DateTime.MinValue||CareReading.Recent(now,PeerAt,3));
        }
    }

    // Perspective rasterizer running off the UI thread. A common depth buffer
    // resolves contact, vessel rims and contents before the colour signal is read.
    internal sealed class SpatialRetina
    {
        const int W=SpatialFrame.W,H=SpatialFrame.H;
        const double Near=.03;
        internal const byte NestBough=16;
        internal static byte SurfaceGroup(byte tag){return tag==NestBough?(byte)15:tag;}
        internal static readonly double Focal=W*.5/Math.Tan(56*Math.PI/180);
        struct Vertex
        {
            internal double X,Y,Z,R,G,B;
            internal void Project(){
                Z=1/Z;X=W*.5+X*Focal*Z;Y=H*.5-Y*Focal*Z;
                R*=Z;G*=Z;B*=Z;
            }
        }
        readonly SpatialFrame result;
        readonly EyePose eyes;
        Vertex[] points=new Vertex[0];
        readonly Vertex[] cut=new Vertex[5];
        readonly Vertex[] start=new Vertex[3];
        long work;
        internal SpatialRetina(EyePose pose,DateTime now){eyes=pose;result=new SpatialFrame(pose,now);}
        Vertex Local(Vector3D d,int c){
            return new Vertex{X=Vector3D.DotProduct(d,eyes.Right),Y=Vector3D.DotProduct(d,eyes.Up),Z=Vector3D.DotProduct(d,eyes.Forward),
                R=(c>>16)&255,G=(c>>8)&255,B=c&255};
        }
        static Vertex Crossing(Vertex a,Vertex b){
            double t=(Near-a.Z)/(b.Z-a.Z);
            return new Vertex{X=a.X+t*(b.X-a.X),Y=a.Y+t*(b.Y-a.Y),Z=Near,
                R=a.R+t*(b.R-a.R),G=a.G+t*(b.G-a.G),B=a.B+t*(b.B-a.B)};
        }
        void Clip(Vertex a,Vertex b,Vertex c,byte tag){
            if(a.Z<Near&&b.Z<Near&&c.Z<Near)return;
            if(a.Z>=Near&&b.Z>=Near&&c.Z>=Near){
                a.Project();b.Project();c.Project();Triangle(a,b,c,tag);return;
            }
            start[0]=a;start[1]=b;start[2]=c;
            int n=0;var last=c;
            foreach(var v in start){
                if((last.Z>=Near)!=(v.Z>=Near))cut[n++]=Crossing(last,v);
                if(v.Z>=Near)cut[n++]=v;
                last=v;
            }
            for(int i=0;i<n;i++)cut[i].Project();
            for(int i=2;i<n;i++)Triangle(cut[0],cut[i-1],cut[i],tag);
        }
        static byte Channel(double value){return (byte)Math.Max(0,Math.Min(255,value+.5));}
        void Triangle(Vertex a,Vertex b,Vertex c,byte tag){
            double x0=Math.Min(a.X,Math.Min(b.X,c.X)),x1=Math.Max(a.X,Math.Max(b.X,c.X));
            double y0=Math.Min(a.Y,Math.Min(b.Y,c.Y)),y1=Math.Max(a.Y,Math.Max(b.Y,c.Y));
            if(x1<.5||x0>W-.5||y1<.5||y0>H-.5)return;
            double area=(b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X);
            if(Math.Abs(area)<1e-8)return;
            int left=(int)Math.Max(0,Math.Ceiling(x0-.5)),right=(int)Math.Min(W-1,Math.Floor(x1-.5));
            int top=(int)Math.Max(0,Math.Ceiling(y0-.5)),bottom=(int)Math.Min(H-1,Math.Floor(y1-.5));
            if(left>right||top>bottom)return;
            work+=(long)(right-left+1)*(bottom-top+1);
            if(work>24000000)throw new System.IO.InvalidDataException("Aşırı örtüşen sahne");
            double ux=(c.Y-a.Y)/area,uy=(a.X-c.X)/area,vx=(a.Y-b.Y)/area,vy=(b.X-a.X)/area;
            for(int y=top;y<=bottom;y++){
                double u=(left+.5-a.X)*ux+(y+.5-a.Y)*uy,v=(left+.5-a.X)*vx+(y+.5-a.Y)*vy;
                for(int x=left;x<=right;x++,u+=ux,v+=vx){
                    double t=1-u-v;if(t< -1e-8||u< -1e-8||v< -1e-8)continue;
                    double z=1/(a.Z*t+b.Z*u+c.Z*v);int i=y*W+x;
                    if(result.Distance[i]>0&&result.Distance[i]<=z)continue;
                    result.Distance[i]=(float)z;result.Source[i]=tag;
                    int p=i*4;var rgb=result.Bgr;
                    rgb[p]=Channel(z*(a.B*t+b.B*u+c.B*v));rgb[p+1]=Channel(z*(a.G*t+b.G*u+c.G*v));
                    rgb[p+2]=Channel(z*(a.R*t+b.R*u+c.R*v));rgb[p+3]=255;
                }
            }
        }
        void Surfaces(Point3D[] vertices,int[] colours,int[] tri,int own,byte[] groups,double? perchY=null,bool desktop=false,
                      PeerPlane support=null,bool omitBody=false){
            if(points.Length<vertices.Length)points=new Vertex[vertices.Length];
            bool outside=groups!=null||desktop;
            for(int i=0;i<vertices.Length;i++){
                var d=support!=null&&groups!=null&&groups[i]==1?
                    eyes.FromJuli(vertices[i],support.Y,support.Depth):!outside?vertices[i]-eyes.Origin:perchY.HasValue?
                    eyes.FromJuli(vertices[i],perchY.Value):eyes.FromDesktop(vertices[i]);
                points[i]=Local(d,colours[i]);
            }
            for(int j=0;j<tri.Length;j+=3){
                int i=tri[j];
                if(omitBody&&groups[i]==1)continue;
                var a=points[i];var b=points[tri[j+1]];var c=points[tri[j+2]];
                Clip(a,b,c,(byte)(groups!=null?7+groups[i]:own));
            }
        }
        void Patch(byte[] data,int width,int height,Vector3D centre,Vector3D across,Vector3D up,byte tag){
            // Plane-ray intersection, no guessed pixels beyond the measured patch.
            var normal=Vector3D.CrossProduct(across,up);
            double plane=Vector3D.DotProduct(normal,centre);
            across/=across.LengthSquared;up/=up.LengthSquared;
            var dx=eyes.Right/Focal;
            for(int y=0;y<H;y++){
                var ray=eyes.Forward+eyes.Up*((H*.5-y-.5)/Focal)+dx*(.5-W*.5);
                for(int x=0;x<W;x++,ray+=dx){
                    double dot=Vector3D.DotProduct(normal,ray);
                    if(Math.Abs(dot)<1e-10)continue;
                    double distance=plane/dot;if(distance<Near)continue;
                    int k=y*W+x;
                    if(result.Distance[k]>0&&result.Distance[k]<=distance)continue;
                    var d=ray*distance-centre;
                    double u=.5+.5*Vector3D.DotProduct(d,across),v=.5-.5*Vector3D.DotProduct(d,up);
                    if(!(u>=0&&v>=0&&u<1&&v<1))continue;
                    int p=4*((int)(v*height)*width+(int)(u*width)),q=4*k;
                    result.Bgr[q]=data[p];result.Bgr[q+1]=data[p+1];result.Bgr[q+2]=data[p+2];result.Bgr[q+3]=255;
                    if(tag==14)result.CropIndex[k]=(byte)result.Regions.Count;
                    result.Source[k]=tag;if(tag!=7)result.Distance[k]=(float)distance;
                }
            }
        }
        internal SpatialFrame Observe(RetinalField camera,MeshFrame local,WireScene peer,PeerCrop[] alternatives,MeshFrame hollow=null,
            NeighbourHabitat neighbour=null,NeighbourHabitat nest=null){
            result.CameraAt=camera.At;result.RoomWidth=camera.Width;result.RoomHeight=camera.Height;
            result.Acquired=camera.Acquired;result.CameraTime=camera.CameraTime;
            if(eyes.Closure>=.97)return result;
            Patch(camera.Colour,camera.Width,camera.Height,new Vector3D(0,0,1),new Vector3D(-.91,0,0),
                new Vector3D(0,.91*camera.Height/camera.Width,0),7);
            if(local!=null)foreach(var part in local.Parts)if(!part.Inside)Surfaces(part.Points,part.Colours,part.Indices,part.Kind,null);
            if(eyes.PixelsPerUnit>0&&hollow!=null&&hollow.Parts.Count>0){
                result.HollowRevision=hollow.At;
                foreach(var part in hollow.Parts)
                    Surfaces(part.Points,part.Colours,part.Indices,part.Kind==NestBough?NestBough:15,null,null,true);
            }
            if(eyes.PixelsPerUnit>0&&peer!=null&&CareReading.Recent(result.At,peer.At,3)&&
                (neighbour==null||neighbour.AcceptsMeshTime(peer.At))){
                var support=neighbour==null?null:neighbour.VerifiedSupport(nest,NeighbourHabitat.Milliseconds(result.At),peer);
                bool omitBody=neighbour!=null&&neighbour.NeedsMeshStamp&&support==null;
                result.MeshPerchY=support==null?peer.PerchY:support.Y;
                result.MeshBodyDepth=support==null?0:support.Depth;
                Surfaces(peer.Vertices,peer.Colours,peer.Indices,0,peer.Group,peer.PerchY,false,support,omitBody);
                result.MeshAt=result.PeerAt=peer.At;result.HasMesh=true;result.MeshSession=peer.Session;
            }
            if(eyes.PixelsPerUnit>0&&alternatives!=null)foreach(var item in alternatives){
                if(!CareReading.Recent(result.At,item.At,3))continue;
                var r=item.Bounds;
                if(r.Width<=0||r.Height<=0||result.Regions.Count>=255)continue;
                if(result.CropIndex==null)result.CropIndex=new byte[W*H];
                result.Regions.Add(new ParrotSight{Bounds=r,CapturedUtc=item.At});
                double unit=1/eyes.PixelsPerUnit;
                var d=new Vector3D((r.Left+.5*r.Width-eyes.Desktop.X)*unit,(eyes.Desktop.Y-r.Top-.5*r.Height)*unit,.80);
                var axis=new Vector3D(-d.Z,0,d.X);axis.Normalize();
                Patch(item.Bytes,item.Width,item.Height,d,axis*(r.Width*.5*unit),new Vector3D(0,.5*r.Height*unit,0),14);
                if(result.PeerAt==DateTime.MinValue||result.PeerAt>item.At)result.PeerAt=item.At;
            }
            var supports=new System.Collections.Generic.List<PerchSight>();
            if(peer!=null&&result.HasMesh&&neighbour!=null&&neighbour.Session==peer.Session)
                supports.AddRange(PerchSight.FromRetina(result,neighbour,9,peer.PerchY,peer.At));
            if(hollow!=null&&nest!=null)
                supports.AddRange(PerchSight.FromRetina(result,nest,NestBough,null,result.At));
            result.Supports=supports.ToArray();
            if(local!=null&&eyes.PixelsPerUnit>0)result.ResidentGrip=PerchSight.Resident(result);
            double open=Math.Max(0,1-eyes.Closure);
            for(int i=0;i<result.Source.Length;i++){
                int tag=SurfaceGroup(result.Source[i]);
                result.Pixels[tag]++;
                if(open>=1)continue;
                // Only visible 3D forms and plumage qualify. Camera light,
                // screen crops and occluded pixels get no extra precision.
                bool precise=eyes.Closure<=.55&&(tag==8||EyeSurface.IsForm(tag));
                int fractions=0;
                for(int j=0;j<3;j++){
                    int p=i*4+j;
                    double intensity=result.Bgr[p]*open;
                    byte rounded=Channel(intensity);
                    result.Bgr[p]=rounded;
                    if(precise){
                        // Divide the rounding interval [-.5,.5) into quarters.
                        int sub=Math.Min(3,(int)((intensity-rounded+.5)*4));
                        fractions|=sub<<(2*j);
                    }
                }
                if(precise){
                    if(result.LidFractions==null)result.LidFractions=new byte[W*H];
                    result.LidFractions[i]=(byte)(fractions|SpatialFrame.SublevelFlag);
                }
            }
            return result;
        }
    }
}
