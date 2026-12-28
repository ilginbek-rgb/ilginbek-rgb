using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Furthest skin point on each side in the model's YZ plane. Used for feather roots and eyelids.
    sealed class SideProfile:AviaryGeometry
    {
        const int W=321,H=281;
        const double Z0=-1.24,Z1=1.02,Y0=-.54,Y1=1.42;
        readonly float[,,] depth=new float[2,H,W];
        public SideProfile(GreyMesh bird){
            for(int i=0;i<bird.Faces.Length;i+=3){
                var a=bird.Position[bird.Faces[i]];var b=bird.Position[bird.Faces[i+1]];var c=bird.Position[bird.Faces[i+2]];
                double det=(b.Z-a.Z)*(c.Y-a.Y)-(c.Z-a.Z)*(b.Y-a.Y);if(Math.Abs(det)<.00000005)continue;
                int x0=Math.Max(0,(int)Math.Ceiling(X(Math.Min(a.Z,Math.Min(b.Z,c.Z))))),x1=Math.Min(W-1,(int)X(Math.Max(a.Z,Math.Max(b.Z,c.Z))));
                int y0=Math.Max(0,(int)Math.Ceiling(Y(Math.Min(a.Y,Math.Min(b.Y,c.Y))))),y1=Math.Min(H-1,(int)Y(Math.Max(a.Y,Math.Max(b.Y,c.Y))));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    double dz=Mix(Z0,Z1,x/(double)(W-1))-a.Z,dy=Mix(Y0,Y1,y/(double)(H-1))-a.Y;
                    double u=(dz*(c.Y-a.Y)-dy*(c.Z-a.Z))/det,v=(dy*(b.Z-a.Z)-dz*(b.Y-a.Y))/det;
                    if(u<0||v<0||u+v>1)continue;
                    float value=(float)(a.X+u*(b.X-a.X)+v*(c.X-a.X));
                    int side=value<0?0:1;depth[side,y,x]=Math.Max(depth[side,y,x],Math.Abs(value));
                }
            }
        }
        static double X(double z){return (z-Z0)/(Z1-Z0)*(W-1);}
        static double Y(double y){return (y-Y0)/(Y1-Y0)*(H-1);}
        static double NextGridLine(double origin,double delta,double from){
            if(delta==0)return 1;
            double coordinate=origin+from*delta;
            double line=delta>0?Math.Floor(coordinate+1e-10)+1:Math.Ceiling(coordinate-1e-10)-1;
            return (line-origin)/delta;
        }
        internal static double NextCell(Point3D start,Vector3D path,double from){
            return Math.Min(NextGridLine(Y(start.Y),path.Y*(H-1)/(Y1-Y0),from),
                            NextGridLine(X(start.Z),path.Z*(W-1)/(Z1-Z0),from));
        }
        public double At(int side,double y,double z){
            int k=side<0?0:1;double u=Math.Max(0,Math.Min(W-1.001,X(z))),v=Math.Max(0,Math.Min(H-1.001,Y(y)));
            int i=(int)u,j=(int)v;u-=i;v-=j;
            return Mix(Mix(depth[k,j,i],depth[k,j,i+1],u),Mix(depth[k,j+1,i],depth[k,j+1,i+1],u),v);
        }
    }
}
