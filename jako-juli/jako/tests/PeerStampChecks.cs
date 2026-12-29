using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Web.Script.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void PeerStampChecks(){
            SurfaceClockChecks();
            PoseCase(1,-900,1,0,(mesh,current,other,nest,now)=>{
                long stamp=NeighbourHabitat.Milliseconds(now),written=stamp-500;
                var file=Path.GetTempFileName();var json=new JavaScriptSerializer();
                try{
                    // The fixture uses exactly this broad frame. Keep the
                    // surface still and vary the two reports independently.
                    var box=new{x=-1000,y=240,width=200,height=100};
                    var inner=new{y=340,depthPx=-320};
                    var outer=new{y=330,depthPx=-320};
                    var exact=new{utcMs=written,support=inner};
                    var branch=new{utcMs=written,support=(object)null};
                    Func<object,bool,bool,NeighbourHabitat> read=(marker,inside,includeOuter)=>{
                        var data=new Dictionary<string,object>{
                            {"version",1},{"id","visitor"},{"session","bird"},{"utcMs",stamp},
                            {"body",box},{"bodyParts",new[]{box}},{"inNest",inside},
                            {"perch",new{x0=-1050,y0=680,x1=-750,y1=680}}
                        };
                        if(marker!=null)data["drawnMesh"]=marker;
                        if(includeOuter){
                            data["support"]=outer;
                            data["bodyDepth"]=new{nearPx=-240,farPx=-400};
                        }
                        File.WriteAllText(file,json.Serialize(data));
                        return NeighbourHabitat.Read(file,"reader",now);
                    };
                    var lens=EyeSample(180);lens.Desktop=new Point(-900,310);lens.AtDepth(140);
                    var light=new RetinalField(10,10,RetinalAim.Centre,now);
                    Func<NeighbourHabitat,SpatialFrame> see=sample=>
                        new SpatialRetina(lens,now).Observe(light,null,mesh,null,null,sample,nest);
                    var matched=read(exact,true,true);
                    var view=see(matched);
                    Check(view.Pixels[8]>0&&view.MeshPerchY==340&&view.MeshBodyDepth==-320&&
                        matched.VerifiedSupport(nest,stamp).Y==330,
                        "Aynı dosyanın iç desteği görüşe, dış destek ayrı konum ölçümüne gidiyor");
                    var leaving=read(exact,false,true);
                    Check(see(leaving).MeshBodyDepth==-320&&leaving.VerifiedSupport(nest,stamp)==null&&
                        see(read(exact,false,false)).MeshBodyDepth==-320,
                        "Çıkışta kalan yüzey kendi derinliğini koruyor, eski destek temas sayılmıyor");
                    var entering=read(branch,true,true);
                    var before=see(entering);
                    Check(before.Pixels[8]>0&&before.MeshPerchY==680&&before.MeshBodyDepth==0&&
                        entering.VerifiedSupport(nest,stamp).Depth==-320,
                        "Girişte önceki yüzey açıkça dal düzlemindeyse yeni derinlik o yüzeye taşınmıyor");
                    var incomplete=new object[]{
                        null,new object(),new{utcMs=written},new{support=inner},new{utcMs=written,support=1},
                        new{utcMs=written+1,support=inner},new{utcMs=written-1,support=inner},
                        new{utcMs=written+.25,support=inner},new{utcMs=stamp+1,support=inner},
                        new{utcMs=written,support=new{y=340}},new{utcMs=written,support=new{y=340,depthPx=-310}},
                        new{utcMs=written,support=new{y=680,depthPx=-320}},new{utcMs=written,support=new{y=340,depthPx=0}},
                        new{utcMs=written-1,support=(object)null}
                    };
                    int refused=0;
                    foreach(var marker in incomplete){
                        var sample=read(marker,true,true);
                        if(see(sample).Pixels[8]==0&&sample.VerifiedSupport(nest,stamp)!=null&&
                            sample.OccupiedBody.Any())refused++;
                    }
                    Check(refused==incomplete.Length,"Eksik veya aykırı 14 yüzey kaydında görüşe gövde eklenmiyor");
                    Check(see(read(new{utcMs=written-1,support=inner},false,false)).Pixels[8]==0&&
                        see(read(null,true,false)).Pixels[8]==0&&
                        see(read(null,false,false)).Pixels[8]==before.Pixels[8],
                        "Yuva bildirimiyle saat bekleniyor, eski dal iletisi çalışmaya devam ediyor");
                    mesh.Session="another";
                    Check(entering.VerifiedSupport(nest,stamp,mesh)==null,"Aynı saat farklı oturumlara ait yüzeyleri birleştirmiyor");
                }finally{File.Delete(file);}
            });
        }
    }
}
