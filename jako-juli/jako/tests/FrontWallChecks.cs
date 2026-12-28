using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void FrontWallChecks(string dir){
            var h=new NestHollow();var stamp=DateTime.UtcNow;
            var json=new JavaScriptSerializer();var file=Path.Combine(dir,"wall-depth.json");
            var origin=new Point(-1157,119);int samples=0;
            foreach(int width in new[]{NestHollow.WidthDip,306}){
                int height=width*NestHollow.HeightDip/NestHollow.WidthDip;
                ArrangeView(h.View,width,height);
                double baseline=0;
                foreach(double dpi in new[]{1.0,1.25,1.75,2.0}){
                    double depth=-320*dpi;
                    Func<Point,object> pixel=p=>new{x=origin.X+p.X*dpi,y=origin.Y+p.Y*dpi};
                    var wall=h.FrontWall(dpi,depth,pixel);
                    var data=json.Deserialize<Dictionary<string,object>>(json.Serialize(wall));
                    var hole=json.ConvertToType<Dictionary<string,double>[]>(data["hole"]);
                    var rim=json.ConvertToType<double[]>(data["holeDepthPx"]);
                    var near=Convert.ToDouble(data["depthPx"]);
                    var mesh=h.DesktopSurfaces(origin,dpi,stamp,depth);
                    var bark=mesh.Parts.First().Points;
                    if(hole.Length!=32||rim.Length!=hole.Length||bark.Length!=23*97||
                        !(Math.Abs(near-bark.Max(v=>v.Z))<1e-7&&near>depth&&rim.Min()<depth&&rim.Max()<=near))
                        throw new Exception("Kabuğun en yakın derinliği eşleşmedi");
                    for(int i=0;i<rim.Length;i++){
                        var p=bark[3*i];
                        if(!(Math.Abs(hole[i]["x"]-p.X)<1e-6&&Math.Abs(hole[i]["y"]-p.Y)<1e-6&&
                            Math.Abs(rim[i]-p.Z)<1e-7))throw new Exception("Giriş noktasının derinliği başka sırada");
                        samples++;
                    }
                    if(dpi==1)baseline=near-depth;
                    if(Math.Abs(near-depth-baseline*dpi)>1e-7)throw new Exception("Ekran ölçeği iki kez uygulandı");
                    var a=h.Grip(false);var b=h.Grip(true);
                    var opening=h.Opening();
                    var packet=new{version=1,id="shared-hollow-v1",session="wall",utcMs=NeighbourHabitat.Milliseconds(stamp),
                        depthPx=depth,scaleFactor=dpi,frontWall=wall,
                        projection=new{x=origin.X,y=origin.Y,width=width*dpi,height=height*dpi},
                        body=new{x=origin.X,y=origin.Y,width=width*dpi,height=height*dpi},
                        entranceShape=new{cx=origin.X+(opening.X+opening.Width*.5)*dpi,cy=origin.Y+(opening.Y+opening.Height*.5)*dpi,
                            rx=opening.Width*dpi*.5,ry=opening.Height*dpi*.5},
                        perch=new{x0=origin.X+a.X*dpi,y0=origin.Y+a.Y*dpi,
                            x1=origin.X+b.X*dpi,y1=origin.Y+b.Y*dpi,radius=h.GripRadius()*dpi}};
                    File.WriteAllText(file,json.Serialize(packet));
                    var read=NeighbourHabitat.Read(file,"",stamp);
                    if(read==null||!read.Hollow||read.DepthPx!=depth||NeighbourHabitat.Read(file,"",stamp.AddSeconds(4))!=null)
                        throw new Exception("Duvar bilgisi dal derinliğini veya yayın süresini değiştirdi");
                    Console.WriteLine("    Kabuk · {0} · {1:F2} · dal {2:F4} · ön {3:F4} · ağız {4:F4} … {5:F4}",
                        width,dpi,depth,near,rim.Min(),rim.Max());
                }
            }
            Check(samples==256,"Kovuk ön duvarı ve 256 giriş noktası üç boyutlu ağla aynı derinlikte");
        }
    }
}
