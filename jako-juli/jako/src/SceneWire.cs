using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // P3D1 is deliberately independent of the perception buffer. Its input
    // is only the other program's own model and synthetic material colours.
    internal sealed class WireScene
    {
        internal DateTime At;
        internal string Session;
        internal double? PerchY;
        internal Point3D[] Vertices;
        internal int[] Colours,Indices;
        internal byte[] Group;
        internal PeerSilhouette Outline;
        internal PeerPose Pose;
        internal bool Current(NeighbourHabitat peer,DateTime now){
            return peer!=null&&Session==peer.Session&&peer.AcceptsMeshTime(At)&&CareReading.Recent(now,At,3)&&
                NeighbourHabitat.Milliseconds(now)-peer.PublishedMs>=0&&NeighbourHabitat.Milliseconds(now)-peer.PublishedMs<=3000;
        }
    }
    internal static class SceneWire
    {
        internal const int Header=52,Limit=Header+200000*16+300000*12;
        static bool ValidSession(string id){return id!=null&&id.Length==32&&id.All(Uri.IsHexDigit);}
        internal static bool Valid(Point3D p){return Math.Abs(p.X)<=150000&&Math.Abs(p.Y)<=150000&&Math.Abs(p.Z)<=16384;}
        internal static byte[] Encode(MeshFrame frame,EyePose pose,string session){
            int v=frame.Parts.Sum(p=>p.Points.Length),n=frame.Parts.Sum(p=>p.Indices.Length);
            if(v<3||n<3||v>200000||n>900000||n%3!=0||!ValidSession(session)||!(pose.PixelsPerUnit>0))return null;
            var buffer=new byte[Header+16*v+4*n];
            using(var output=new BinaryWriter(new MemoryStream(buffer))){
                output.Write(Encoding.ASCII.GetBytes("P3D1"));
                output.Write((double)NeighbourHabitat.Milliseconds(frame.At));
                output.Write(Encoding.ASCII.GetBytes(session));output.Write(v);output.Write(n/3);
                foreach(var part in frame.Parts){
                    if(part.Kind<1||part.Kind>6||part.Colours.Length!=part.Points.Length||part.Indices.Length%3!=0)return null;
                    for(int i=0;i<part.Points.Length;i++){
                        var p=pose.ToDesktop(part.Points[i]);if(!Valid(p))return null;
                        output.Write((float)p.X);output.Write((float)p.Y);output.Write((float)p.Z);
                        int c=part.Colours[i];output.Write((byte)(c>>16));output.Write((byte)(c>>8));output.Write((byte)c);output.Write((byte)part.Kind);
                    }
                }
                int start=0;
                foreach(var part in frame.Parts){
                    foreach(int i in part.Indices){
                        if(i<0||i>=part.Points.Length)return null;
                        output.Write(start+i);
                    }
                    start+=part.Points.Length;
                }
            }
            return buffer;
        }
        internal static WireScene Decode(byte[] bytes,string session,DateTime now){
            if(bytes==null||bytes.Length<Header||bytes.Length>Limit||!ValidSession(session)||
                Encoding.ASCII.GetString(bytes,0,4)!="P3D1"||Encoding.ASCII.GetString(bytes,12,32)!=session)return null;
            double ms=BitConverter.ToDouble(bytes,4);double age=NeighbourHabitat.Milliseconds(now)-ms;
            if(!(age>=0&&age<=3000&&ms>=0&&ms==Math.Floor(ms)))return null;
            int v=BitConverter.ToInt32(bytes,44),t=BitConverter.ToInt32(bytes,48);
            if(v<3||v>200000||t<1||t>300000||bytes.Length!=Header+v*16+t*12)return null;
            var result=new WireScene{Session=session,At=new DateTime(621355968000000000L+(long)ms*10000,DateTimeKind.Utc),
                Vertices=new Point3D[v],Group=new byte[v],Colours=new int[v],Indices=new int[3*t]};
            for(int i=0,k=Header;i<v;i++,k+=16){
                var p=new Point3D(BitConverter.ToSingle(bytes,k),BitConverter.ToSingle(bytes,k+4),BitConverter.ToSingle(bytes,k+8));
                byte g=bytes[k+15];if(!Valid(p)||g<1||g>6)return null;
                result.Vertices[i]=p;result.Group[i]=g;
                result.Colours[i]=bytes[k+12]<<16|bytes[k+13]<<8|bytes[k+14];
            }
            Buffer.BlockCopy(bytes,Header+16*v,result.Indices,0,12*t);
            for(int i=0;i<result.Indices.Length;i+=3){
                int a=result.Indices[i],b=result.Indices[i+1],c=result.Indices[i+2];
                if((uint)a>=v||(uint)b>=v||(uint)c>=v||result.Group[a]!=result.Group[b]||result.Group[a]!=result.Group[c])return null;
            }
            return result;
        }
        internal static WireScene Read(string path,string session,DateTime now){
            try{
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                    if(stream.Length<Header||stream.Length>Limit)return null;
                    using(var input=new BinaryReader(stream))return Decode(input.ReadBytes((int)stream.Length),session,now);
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return null;
        }
    }

    internal sealed class SceneExchange
    {
        readonly string own,peer,session;
        readonly object gate=new object();
        long revision;
        internal SceneExchange(string folder,string id,string other){
            own=Path.Combine(folder,"jako.p3d");peer=other;session=id;
        }
        internal long Revision {get{lock(gate)return revision;}}
        internal WireScene Read(NeighbourHabitat neighbour,DateTime now){
            if(neighbour==null)return null;
            var mesh=SceneWire.Read(peer,neighbour.Session,now);
            if(mesh!=null)mesh.PerchY=(neighbour.Left.Y+neighbour.Right.Y)*.5;
            return mesh;
        }
        internal void Send(MeshFrame mesh,EyePose pose,long token){
            var bytes=SceneWire.Encode(mesh,pose,session);if(bytes==null)return;
            string tmp=own+"."+session+".tmp";
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(own));File.WriteAllBytes(tmp,bytes);
                lock(gate){
                    if(token!=revision)return;
                    if(File.Exists(own))File.Replace(tmp,own,null);else File.Move(tmp,own);
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            finally{try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        internal void Withdraw(){
            lock(gate){
                revision++;
                try{File.Delete(own);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
