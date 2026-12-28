using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent, dimensioned patches in a 200 x 100 frame. The two
        // wings and feet span the same width and bottom in every trial.
        // P3D1 was written first. The JSON can then change without a new mesh.
        static int[] PoseAgreement(double scale,int origin,int side,int tilt){
            return PoseCase(scale,origin,side,tilt,null);
        }

        static int[] PoseCase(double scale,int origin,int side,int tilt,
            Action<WireScene,NeighbourHabitat,NeighbourHabitat,NeighbourHabitat,DateTime> inspect){
            var now=new DateTime(2026,12,23,12,0,0,DateTimeKind.Utc);
            long start=NeighbourHabitat.Milliseconds(now);
            var file=Path.GetTempFileName();
            var json=new JavaScriptSerializer();
            Func<object,NeighbourHabitat> read=value=>{
                File.WriteAllText(file,json.Serialize(value));
                return NeighbourHabitat.Read(file,"reader",now);
            };
            try{
                double x=origin*scale,y=240*scale,z=-320*scale;
                var nest=read(new{version=1,id="shared-hollow-v1",session="hollow",utcMs=start,scaleFactor=scale,
                    projection=new{x=x-229*scale,y=y-120*scale,width=458*scale,height=308*scale},
                    body=new{x=x-220*scale,y=y-100*scale,width=440*scale,height=280*scale},
                    depthPx=z,entranceShape=new{cx=x,cy=y+48*scale},frontWall=new{depthPx=z+36*scale},
                    perch=new{x0=x-120*scale,y0=y+100*scale,x1=x+120*scale,y1=y+100*scale}});
                var points=new List<Point3D>();var groups=new List<byte>();var indices=new List<int>();
                var labels=new List<object>();bool draw=true;
                Action<string,int,int,int,int,int> patch=(name,left,top,w,h,sign)=>{
                    int lo=sign<0?-left-w:left;
                    double a=Math.Floor(x+lo*scale),b=Math.Floor(y+top*scale);
                    labels.Add(new{part=name,x=a,y=b,width=Math.Ceiling(x+(lo+w)*scale)-a,
                        height=Math.Ceiling(y+(top+h)*scale)-b});
                    if(!draw)return;
                    int first=points.Count;
                    foreach(var u in new[]{0,1,1,0}){
                        int v=points.Count-first<2?top:top+h;
                        double depth=tilt*(1-.02*v)*scale;
                        points.Add(new Point3D((float)(x+(lo+w*u)*scale),(float)(y+v*scale+.30*depth),(float)depth));
                        groups.Add(1);
                    }
                    foreach(int k in new[]{0,1,2,0,2,3})indices.Add(first+k);
                };
                Func<int,NeighbourHabitat> report=change=>{
                    labels.Clear();
                    patch("head",45,0,40,28,change==1?-side:side);
                    patch("neck",24,35,31,15,change==2?-side:side);
                    patch("body",-36,57,72,29,1);
                    patch("tail",-9,89,18,3,1);
                    foreach(int sign in new[]{-1,1}){
                        patch("wing",46,65,54,23,sign);
                        patch("foot",8,95,14,5,sign);
                    }
                    return read(new{version=1,id="visitor",session="bird",utcMs=start,scaleFactor=scale,
                        body=new{x=x-100*scale,y=y,width=200*scale,height=100*scale},
                        perch=new{x0=x-150*scale,y0=680*scale,x1=x+150*scale,y1=680*scale},
                        bodyParts=labels.ToArray(),inNest=true,pose="perched",
                        drawnMesh=new{utcMs=start-500,support=new{y=y+100*scale,depthPx=z}},
                        support=new{y=y+100*scale,depthPx=z},bodyDepth=new{nearPx=z+80*scale,farPx=z-80*scale}});
                };
                var same=report(0);draw=false;
                var head=report(1);var neck=report(2);
                var mesh=new WireScene{Session="bird",At=now.AddMilliseconds(-500),PerchY=680*scale,
                    Vertices=points.ToArray(),Indices=indices.ToArray(),Group=groups.ToArray(),
                    Colours=Enumerable.Repeat(0x125599,points.Count).ToArray()};
                mesh.Outline=PeerSilhouette.Project(mesh);
                var original=mesh.Outline;var strips=original.Strips.ToArray();
                var result=new int[6];
                int column=0;
                foreach(var sample in new[]{same,head,neck,same}){
                    if(sample.VerifiedSupport(nest,start)==null)throw new InvalidOperationException("Bad fixture");
                    result[column++]=sample.VerifiedSupport(nest,start,mesh)!=null?1:0;
                }
                result[4]=original==mesh.Outline&&strips.SequenceEqual(mesh.Outline.Strips)&&
                    points.SequenceEqual(mesh.Vertices)&&same.OccupiedBody.Count()==8?1:0;
                // Keep all the torso triangles in view, but label them as
                // furniture. They cannot vouch for a missing body surface.
                for(int i=8;i<12;i++)mesh.Group[i]=2;
                mesh.Outline=PeerSilhouette.Project(mesh);
                result[5]=same.VerifiedSupport(nest,start,mesh)!=null?1:0;
                if(inspect!=null){
                    for(int i=8;i<12;i++)mesh.Group[i]=1;
                    mesh.Outline=PeerSilhouette.Project(mesh);
                    inspect(mesh,same,head,nest,now);
                }
                return result;
            }finally{File.Delete(file);}
        }
    }
}
