using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Tunek
{
    sealed class EyeRig:AviaryGeometry
    {
        const int W=26,H=22,LidRows=8;
        const double LidWidth=.280,LidHeight=.280,LidDome=.0052;
        static readonly Material iris=Texture("Eyes",.10,65),skin=Texture("Eyes",.018,35);
        readonly int side,column;
        readonly SideProfile surface;
        readonly MeshGeometry3D globe=new MeshGeometry3D();
        readonly MeshGeometry3D[] lids={new MeshGeometry3D(),new MeshGeometry3D()};
        readonly Model3DGroup eyelids=new Model3DGroup();
        public readonly Model3DGroup Root=new Model3DGroup();
        double lastX=double.NaN,lastY=double.NaN,lastBlink=-1,lastPupil=-1;
        public EyeRig(int side){
            this.side=side;column=side<0?0:1;surface=GreyMesh.Data.Profile;
            for(int j=0;j<=H;j++)for(int i=0;i<=W;i++){
                double u=i/(double)W,v=j/(double)H;
                globe.Positions.Add(OnHead(u,v,.0019));globe.Normals.Add(Normal(u,v));
            }
            Indices(globe,H);Root.Children.Add(new GeometryModel3D(globe,iris){BackMaterial=iris});
            for(int k=0;k<2;k++){
                // The lower lid is built upwards. Keep its outward face lit
                // on the same side as the globe and the upper lid.
                Indices(lids[k],LidRows,k==1);
                eyelids.Children.Add(new GeometryModel3D(lids[k],skin){BackMaterial=skin});
            }
            Pose(0,0,0,1);
        }
        void Indices(MeshGeometry3D m,int rows,bool reverse=false){
            bool outward=(side>0)!=reverse;
            for(int j=0;j<rows;j++)for(int i=0;i<W;i++){
                int a=j*(W+1)+i,b=a+1,c=a+W+1,d=c+1;
                foreach(int n in outward?new[]{a,b,c,b,d,c}:new[]{a,c,b,b,c,d})m.TriangleIndices.Add(n);
            }
            m.TriangleIndices.Freeze();
        }
        // Invert the iris UV displacement at the pupil, where weight is one.
        internal Point3D PupilCentre {get{return OnHead(.486-side*.086*lastX,.488-.078*lastY,.0019);}}
        internal double Elevation {get{return PupilCentre.Y-OnHead(.486,.488,.0019).Y;}}
        internal double Closure {get{return lastBlink;}}
        internal bool Contains(MeshGeometry3D mesh){return mesh==globe||mesh==lids[0]||mesh==lids[1];}
        internal void Touch(BodyProjection projection,Matrix3D skull){
            projection.Add(globe,skull,-1,patch:(int)ContactSite.Head);
            if(Root.Children.Contains(eyelids))foreach(var lid in lids)
                projection.Add(lid,skull,-1,patch:(int)ContactSite.Head);
        }
        Point3D OnHead(double u,double v,double offset){
            double z=.6232+(u-.5)*.134,y=1.1727+(.5-v)*.148;
            return P(side*(surface.At(side,y,z)+offset),y,z);
        }
        Vector3D Normal(double u,double v){
            var n=Vector3D.CrossProduct(OnHead(u+.009,v,0)-OnHead(u-.009,v,0),OnHead(u,v+.009,0)-OnHead(u,v-.009,0));
            n*=side;n.Normalize();return n;
        }
        Point UV(double u,double v,int row){
            return new Point((column+.002+.996*u)*.5,(row+.002+.996*v)*.5);
        }
        public void Pose(double x,double y,double blink,double pupil){
            x=Math.Round(x,3);y=Math.Round(y,3);pupil=Math.Round(pupil,3);
            if(x!=lastX||y!=lastY||pupil!=lastPupil){
                var uv=new PointCollection((W+1)*(H+1));
                for(int j=0;j<=H;j++)for(int i=0;i<=W;i++){
                    double u=i/(double)W,v=j/(double)H;
                    double radius=Math.Sqrt(Math.Pow((u-.5)/.29,2)+Math.Pow((v-.5)/.31,2));
                    double weight=1-Smooth(.32,1.08,radius);
                    double eyeU=u+side*.086*x*weight,eyeV=v+.078*y*weight;
                    double dx=eyeU-.486,dy=eyeV-.488;
                    double scale=(1/pupil-1)*(1-Smooth(.109,.235,Math.Sqrt(dx*dx+dy*dy)));
                    uv.Add(UV(eyeU+dx*scale,eyeV+dy*scale,0));
                }
                globe.TextureCoordinates=uv;lastX=x;lastY=y;lastPupil=pupil;
            }
            if(blink==lastBlink)return;lastBlink=blink;
            if(blink<=.0001){Root.Children.Remove(eyelids);return;}
            if(!Root.Children.Contains(eyelids))Root.Children.Add(eyelids);
            for(int k=0;k<2;k++){
                const int count=(LidRows+1)*(W+1);
                var ps=new Point3DCollection(count);var ns=new Vector3DCollection(count);var uv=new PointCollection(count);
                for(int j=0;j<=LidRows;j++){
                    // Resolve the thin margin without stretching the dark
                    // fold in the atlas over the whole lower lid.
                    double t=1-Math.Pow(1-j/(double)LidRows,1.6);
                    double fold=Smooth(.846,1,t),roll=(k==0?-1:1)*.38*Smooth(.78,.97,t);
                    for(int i=0;i<=W;i++){
                        double a=Math.Sin(Math.PI*(i/(double)W-.5)),u=.486+LidWidth*a;
                        double arch=Math.Sqrt(Math.Max(0,1-a*a));
                        double axis=.490+.018*a;
                        double lip=axis+(k==0?-.277:.283)*arch;
                        // The lower lid covers more of the cornea. Both
                        // margins share the same curve at full closure.
                        double seam=axis-(.095+.029*a)*arch*arch;
                        double v=blink*t==1?seam:Mix(lip,seam,blink*t);
                        double b=(v-axis)/LidHeight;
                        double dome=blink*LidDome*Math.Max(0,1-a*a-b*b);
                        var n=Normal(u,v);
                        n.Y+=blink*(roll*arch-2*LidDome*b/(LidHeight*.148));
                        n.Z+=blink*2*LidDome*a/(LidWidth*.134);
                        n.Normalize();
                        ps.Add(OnHead(u,v,.00235+dome));ns.Add(n);
                        uv.Add(UV(.18+.64*v+.055*arch,Mix(.045+.26*u,.51,fold),1));
                    }
                }
                lids[k].Positions=ps;lids[k].Normals=ns;lids[k].TextureCoordinates=uv;
            }
        }
    }
}
