using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Web.Script.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        const string SurfaceSession="0a1b2c3d4e5f67890a1b2c3d4e5f6789";

        // A shared perch and a water surface in the publisher's projection.
        // Encode and decode the binary header, not just its in-memory time.
        static WireScene AperturePacket(DateTime at,DateTime now,int dx,EyePose eye){
            var frame=new MeshFrame(at);
            Action<int,Point3D[]> quad=(group,vertices)=>{
                frame.Parts.Add(new MeshPart{Kind=group,Indices=new[]{0,1,2,0,2,3},
                    Colours=Enumerable.Repeat(0x7094a8,4).ToArray(),
                    Points=vertices.Select(p=>eye.Origin+eye.FromDesktop(p+new Vector3D(dx,0,0))).ToArray()});
            };
            quad(6,new[]{new Point3D(1223,936,0),new Point3D(1252,927.3,-29),
                new Point3D(1281,936,0),new Point3D(1252,944.7,29)});
            quad(2,new[]{new Point3D(807,942,0),new Point3D(1217,942,0),
                new Point3D(1217,952,0),new Point3D(807,952,0)});
            var mesh=SceneWire.Decode(SceneWire.Encode(frame,eye,SurfaceSession),SurfaceSession,now);
            mesh.PerchY=942;
            return mesh;
        }

        static NeighbourHabitat ApertureReport(string file,DateTime now,int lag,int dx,object marker,bool legacy=false){
            var packet=new Dictionary<string,object>{
                {"version",1},{"id","visitor"},{"session",SurfaceSession},
                {"utcMs",NeighbourHabitat.Milliseconds(now)-lag},
                {"body",new{x=1534+dx,y=818,width=183,height=184}},
                {"perch",new{x0=807+dx,y0=942,x1=1217+dx,y1=942}},
                {"bowls",new[]{new{kind="water",x=1252+dx,y=933,radius=30,depth=25,amount=250,unit="mL"}}},
                {"tookApplied",new object[0]}
            };
            if(!legacy)packet["drawnMesh"]=marker;
            File.WriteAllText(file,new JavaScriptSerializer().Serialize(packet));
            return NeighbourHabitat.Read(file,"reader",now);
        }

        static EyePose ApertureEye(int dx){
            return new EyePose(new Point3D(0,0,-.05),new Point3D(0,0,.05),new Vector3D(-.45,1,0),0,0){
                Desktop=new Point(1400+dx,842),PixelsPerUnit=100,EyeDepth=.8};
        }

        static double[][] SurfaceClockSweep(){
            var now=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            var light=new RetinalField(32,18,RetinalAim.Centre,now);
            var rows=new List<double[]>();
            var file=Path.GetTempFileName();
            try{
                foreach(int dx in new[]{-2300,0,3100})
                foreach(int age in new[]{250,800,1950,2600}){
                    var eye=ApertureEye(dx);
                    var mesh=AperturePacket(now.AddMilliseconds(-age),now,dx,eye);
                    long stamp=NeighbourHabitat.Milliseconds(mesh.At);
                    foreach(int lag in new[]{0,100})
                    foreach(bool recessed in new[]{false,true})
                    foreach(int offset in new[]{-100,-1,0,1,100}){
                        // Offset is the binary time minus the advertised time.
                        var marker=new{utcMs=stamp-offset,support=recessed?new{y=920,depthPx=-320}:null};
                        var report=ApertureReport(file,now,lag,dx,marker);
                        var view=new SpatialRetina(eye,now).Observe(light,null,mesh,null,null,report);
                        var level=WaterSurface.Measure(report,mesh,view);
                        rows.Add(new double[]{dx,age,lag,recessed?1:0,offset,
                            mesh.Current(report,now)?1:0,view.HasMesh?1:0,view.Pixels[9],view.Pixels[13],
                            level!=null?1:0,report.OccupiedBody.Any()?1:0,view.CameraAt==now?1:0});
                    }
                }
            }finally{File.Delete(file);}
            return rows.ToArray();
        }
    }
}
