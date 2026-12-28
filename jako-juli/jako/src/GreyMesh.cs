using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Load the bundled CC0 glTF mesh. Its original perch and static feet are replaced by the contact rig.
    sealed class GreyMesh:AviaryGeometry
    {
        public readonly Point3D[] Position;
        public readonly Vector3D[] Normal;
        public readonly Vector3D[] FlightOffset,FlightNormal;
        public readonly double[] TailMask;
        public readonly Point[] UV;
        public readonly int[] Faces;
        // The resting rig places its local y=0 on the support. Tail feathers
        // below that plane do not change the standing height of the body.
        internal readonly double StandingHeight;
        public readonly Material Feather;
        public readonly SideProfile Profile;
        public class Access {public int bufferView{get;set;} public int componentType{get;set;} public int count{get;set;} public int byteOffset{get;set;}}
        public class View {public int byteOffset{get;set;} public int byteLength{get;set;}}
        public class ImageRef {public int bufferView{get;set;}}
        public class Header {public Access[] accessors{get;set;}public View[] bufferViews{get;set;}public ImageRef[] images{get;set;}}
        public static readonly GreyMesh Data=new GreyMesh();
        GreyMesh(){
            using(var r=new BinaryReader(Resource("GreyMesh"))){
                if(r.ReadUInt32()!=0x46546c67||r.ReadInt32()!=2)throw new IOException("Jako 3B dosyası okunamadı.");
                r.ReadInt32();int length=r.ReadInt32();r.ReadInt32();
                var json=new JavaScriptSerializer().Deserialize<Header>(Encoding.UTF8.GetString(r.ReadBytes(length)));
                r.ReadInt32();r.ReadInt32();long start=r.BaseStream.Position;
                Func<int,long> offset=i=>start+json.bufferViews[json.accessors[i].bufferView].byteOffset+json.accessors[i].byteOffset;
                int n=json.accessors[0].count;Position=new Point3D[n];Normal=new Vector3D[n];UV=new Point[n];
                FlightOffset=new Vector3D[n];FlightNormal=new Vector3D[n];TailMask=new double[n];
                using(var rig=new BinaryReader(Resource("FlightBody"))){
                    if(rig.ReadInt32()!=n)throw new IOException("Uçuş gövdesi modelle eşleşmiyor.");
                    for(int i=0;i<n;i++){
                        Position[i]=P(rig.ReadSingle(),rig.ReadSingle(),rig.ReadSingle());Normal[i]=V(rig.ReadSingle(),rig.ReadSingle(),rig.ReadSingle());
                        FlightOffset[i]=V(rig.ReadSingle(),rig.ReadSingle(),rig.ReadSingle());FlightNormal[i]=V(rig.ReadSingle(),rig.ReadSingle(),rig.ReadSingle());
                        TailMask[i]=rig.ReadSingle();
                    }
                }
                r.BaseStream.Position=offset(2);
                for(int i=0;i<n;i++)UV[i]=new Point(r.ReadSingle(),r.ReadSingle());
                r.BaseStream.Position=offset(3);
                var keep=new List<int>();int[] f=new int[3];double crown=0;
                for(int i=0;i<json.accessors[3].count;i+=3){
                    for(int k=0;k<3;k++)f[k]=json.accessors[3].componentType==5123?r.ReadUInt16():r.ReadInt32();
                    var a=Position[f[0]];var b=Position[f[1]];var c=Position[f[2]];
                    if((a.Y+b.Y+c.Y)/3<.023&&(a.Z+b.Z+c.Z)/3>-.174)continue;
                    crown=Math.Max(crown,Math.Max(a.Y,Math.Max(b.Y,c.Y)));
                    keep.AddRange(f);
                }
                Faces=keep.ToArray();StandingHeight=crown;
                Feather=Texture("Plumage",.03,38);
                Profile=new SideProfile(this);
            }
        }
    }

    sealed class SkinPatch:AviaryGeometry
    {
        readonly Dictionary<int,int> indices=new Dictionary<int,int>();
        readonly List<int> original=new List<int>();
        Vector3D[] weights;
        double[] contour;
        public readonly MeshGeometry3D Mesh=new MeshGeometry3D();
        public void Add(int source){
            int index;
            if(!indices.TryGetValue(source,out index)){
                index=original.Count;indices.Add(source,index);original.Add(source);
                var data=GreyMesh.Data;Mesh.Positions.Add(data.Position[source]);Mesh.Normals.Add(data.Normal[source]);Mesh.TextureCoordinates.Add(data.UV[source]);
            }
            Mesh.TriangleIndices.Add(index);
        }
        // Only used on the folded patch, which has no neck, contour or
        // tail deformation. Its lateral position is affine in wing spread.
        internal int WingSides(int vertex){
            var data=GreyMesh.Data;int i=original[vertex];
            double x=data.Position[i].X,end=x+data.FlightOffset[i].X;
            return (x<0||end<0?1:0)|(x>=0||end>=0?2:0);
        }
        internal int TouchRegion(int vertex){
            var p=GreyMesh.Data.Position[original[vertex]];
            return HeadWeight(p)>0?1:TailWeight(p)>0?2:4;
        }
        public static double HeadWeight(Point3D p){
            double rear=1-Smooth(.22,.54,p.Z);
            return Smooth(.735-.11*rear,.945+.035*rear,p.Y+.20*(p.Z-.25));
        }
        public static double ContourWeight(Point3D p){
            return Smooth(.56,.76,p.Y)*(1-Smooth(.89,1.04,p.Y))*(1-Smooth(.17,.48,p.Z))*(1-HeadWeight(p));
        }
        public static double JawWeight(Point3D p){
            return Smooth(.57,.68,p.Z)*(1-Smooth(.73,.82,p.Z))*(1-Smooth(.94,1.055,p.Y))*Smooth(.79,.88,p.Y);
        }
        public static double TailWeight(Point3D p){
            return Smooth(.39,.68,-p.Z)*(1-Smooth(-.04,.17,p.Y))*(1-Smooth(.12,.22,Math.Abs(p.X)));
        }
        public void Flex(Matrix3D m,Func<Point3D,double> influence){
            var ps=new Point3DCollection(original.Count);var normals=new Vector3DCollection(original.Count);var data=GreyMesh.Data;
            foreach(int i in original){
                var p=data.Position[i];var n=data.Normal[i];double weight=influence(p);
                ps.Add(p+weight*(m.Transform(p)-p));normals.Add(n+weight*(m.Transform(n)-n));
            }
            Mesh.Positions=ps;Mesh.Normals=normals;
        }
        public void Pose(NeckBend neck,Matrix3D tail,double spread,double lift){
            var ps=new Point3DCollection(original.Count);var ns=new Vector3DCollection(original.Count);var data=GreyMesh.Data;
            if(weights==null)weights=original.ConvertAll(i=>{
                var p=data.Position[i];double h=HeadWeight(p),t=TailWeight(p)*(1-h)*data.TailMask[i];
                return V(h,t,1-h);
            }).ToArray();
            if(contour==null)contour=original.ConvertAll(i=>ContourWeight(data.Position[i])).ToArray();
            for(int j=0;j<original.Count;j++){
                int i=original[j];var p=data.Position[i];var n=data.Normal[i];var moved=p;var normal=n;var weight=weights[j];
                if(weight.X>0){neck.Deform(p,n,weight.X,out moved,out normal);}
                if(weight.Y>0){moved+=weight.Y*(tail.Transform(p)-p);normal+=weight.Y*(tail.Transform(n)-n);}
                moved+=weight.Z*spread*data.FlightOffset[i];
                moved+=contour[j]*lift*normal;
                normal+=weight.Z*spread*(data.FlightNormal[i]-n);
                ps.Add(moved);ns.Add(normal);
            }
            Mesh.Positions=ps;Mesh.Normals=ns;
        }
    }
}
