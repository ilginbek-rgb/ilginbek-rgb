using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Web.Script.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void PeerSupportChecks(){
            PeerPoseChecks();
            PeerStampChecks();
            var now=new DateTime(2026,12,23,12,0,0,DateTimeKind.Utc);
            long start=NeighbourHabitat.Milliseconds(now);
            var file=Path.GetTempFileName();var json=new JavaScriptSerializer();
            Func<object,NeighbourHabitat> read=value=>{
                File.WriteAllText(file,json.Serialize(value));
                return NeighbourHabitat.Read(file,"reader",now);
            };
            try{
                var nest=read(new{version=1,id="shared-hollow-v1",session="hollow",utcMs=start,scaleFactor=1,
                    projection=new{x=-1157,y=119,width=458,height=308},body=new{x=-1149,y=135,width=440,height=292},
                    depthPx=-320,entranceShape=new{cx=-923,cy=293},frontWall=new{depthPx=-283.64},
                    perch=new{x0=-1050,y0=351,x1=-801,y1=354}});
                var box=new{x=-1000,y=200,width=140,height=160};
                Func<object,object,bool,NeighbourHabitat> report=(support,extent,inside)=>read(new{
                    version=1,id="visitor",session="bird",utcMs=start,body=box,bodyParts=new[]{box},inNest=inside,
                    vent=new{x=-930,y=280,z=8},perch=new{x0=-600,y0=680,x1=-340,y1=680},
                    drawnMesh=new{utcMs=start,support=support},support=support,bodyDepth=extent});
                var plane=new{y=351,depthPx=-320};var volume=new{nearPx=-269,farPx=-379};
                var sample=report(plane,volume,true);
                var sut=sample.VerifiedSupport(nest,start);
                Check(sut!=null&&sut.Depth==-320&&sut.Near==-269&&sut.Far==-379&&sut.Y==351&&
                    sample.Left.Y==680&&sample.Vent.Value.Z==8,
                    "Kovuk derinliği bir kez okunuyor, görüntü noktası ve ev dalı olduğu yerde kalıyor");

                var eyes=EyeSample(0);double worst=0,miss=0;int tests=0;
                foreach(double dpi in new[]{1.0,1.25,1.5,2.0}){
                    foreach(double angle in new[]{-27.0,-11,0,13,21}){
                        var t=angle*Math.PI/180;
                        var n=new Vector3D(0,Math.Sin(t),Math.Cos(t));var right=new Vector3D(1,0,0);
                        var up=Vector3D.CrossProduct(n,right);
                        eyes.PixelsPerUnit=100*dpi;eyes.SetProjection(right,n,new Point3D());
                        for(int i=0;i<20;i++){
                            double x=(-950+2*i)*dpi,y=(250+i)*dpi,z=(i-10)*dpi;
                            var p=new Point3D(x,y,z);
                            var local=new Vector3D(0,351*dpi-y+.30*z,z);
                            // Independent forward transform from the supporting surface.
                            var observed=new Point3D(x,351*dpi-Vector3D.DotProduct(local,up),-320*dpi+Vector3D.DotProduct(local,n));
                            var world=eyes.FromDesktop(observed);
                            var d=eyes.FromJuli(p,351*dpi,-320*dpi);
                            worst=Math.Max(worst,(world-d).Length*eyes.PixelsPerUnit);
                            miss=Math.Max(miss,(world-eyes.FromJuli(p,680*dpi)).Length*eyes.PixelsPerUnit);
                            tests++;
                        }
                    }
                }
                Check(tests==400&&worst<1e-8&&miss>300,
                    "Dört ölçekte beş farklı bakış açısındaki 400 yapay nokta ortak düzlemde buluşuyor");
                Console.WriteLine("    Ortak düzlem · {0} · en büyük fark {1:E3} px · ev dalıyla {2:F2} px",tests,worst,miss);

                var contact=new VentContact();var point=sample.Vent.Value;
                var position=eyes.ToDesktop(eyes.Origin+eyes.FromJuli(point,351,-320));
                Action<int,Point3D> capture=(dt,where)=>{
                    sample.PublishedMs=start+dt;
                    contact.Observe("local",sample,start+dt,where,eyes,nest);
                };
                capture(0,position);capture(500,position);
                Check(contact.Local!=null&&contact.Local.From==start&&contact.Local.To==start+500&&contact.MutualOverlapMs==0,
                    "Kovukta iki ölçüm yerel aralığı açar, karşı ölçüm olmadan ortak süre çıkmaz");
                var originalSession=nest.Session;nest.Session="replacement";capture(700,position);
                bool broken=contact.Local==null;nest.Session=originalSession;
                capture(800,position);capture(900,position);
                var forward=position;forward.Z+=320;capture(1000,forward);
                Check(broken&&contact.Local==null,"Yuva değişimi aralığı kesiyor, aynı ekranda önden geçen gövde temas üretmiyor");
                sample.PublishedMs=start;
                var bad=new[]{
                    report(plane,null,true),report(null,volume,true),report(plane,volume,false),
                    report(new{y=351,depthPx=-310},volume,true),report(new{y=680,depthPx=-320},volume,true),
                    report(plane,new{nearPx=-379,farPx=-269},true),report(plane,new{nearPx=51,farPx=-59},true),
                    report(plane,new{nearPx=-240,farPx=-260},true),report(new{y="?",depthPx=-320},volume,true)
                };
                Check(bad.All(b=>b!=null&&b.HasSupportReport&&b.OccupiedBody.Any()&&b.VerifiedSupport(nest,start)==null)&&
                    sample.VerifiedSupport(nest,start+3001)==null&&sample.VerifiedSupport(null,start)==null,
                    "Eksik ve tutarsız destek ölçüm sayılmıyor, çarpışma geometrisi silinmiyor");

                // One mesh carries the bird and five independent furniture groups.
                var wire=new WireScene{Session="bird",At=now,PerchY=680,Vertices=new Point3D[18],Group=new byte[18],
                    Indices=Enumerable.Range(0,18).ToArray(),Colours=Enumerable.Repeat(0x125599,18).ToArray()};
                for(int g=0;g<6;g++){
                    int k=3*g;wire.Group[k]=wire.Group[k+1]=wire.Group[k+2]=(byte)(g+1);
                    double x=-1100+(g-1)*80;
                    wire.Vertices[k]=new Point3D(x,204,-150);
                    wire.Vertices[k+1]=new Point3D(x+34,204,-150);
                    wire.Vertices[k+2]=new Point3D(x+17,238,-150);
                }
                wire.Vertices[0]=new Point3D(-1000,360,0);
                wire.Vertices[1]=new Point3D(-860,360,0);
                wire.Vertices[2]=new Point3D(-930,200,0);
                wire.Outline=PeerSilhouette.Project(wire);
                var lens=EyeSample(180);lens.Desktop=new Point(-930,280);
                var photo=new RetinalField(10,10,RetinalAim.Centre,now);
                Func<SpatialFrame> inspect=()=>new SpatialRetina(lens,now).Observe(photo,null,wire,null,null,sample,nest);
                var seen=inspect();
                int mid=SpatialFrame.W*(SpatialFrame.H/2)+SpatialFrame.W/2;
                Check(seen.Source[mid]==8&&Math.Abs(seen.Distance[mid]-3.2)<1e-5&&
                    seen.MeshPerchY==351&&seen.MeshBodyDepth==-320,
                    "Gözde kuşun yüzeyi ve hareket ölçümünün merkezi aynı kovuk düzlemine geliyor");
                var occluder=new MeshFrame(now);
                Func<double,SpatialFrame> withWall=depth=>{
                    occluder.Parts.Clear();
                    occluder.Parts.Add(new MeshPart{Kind=15,Indices=new[]{0,1,2},Colours=new[]{0,0,0},
                        Points=new[]{new Point3D(-1000,360,depth),new Point3D(-860,360,depth),new Point3D(-930,200,depth)}});
                    return new SpatialRetina(lens,now).Observe(photo,null,wire,null,occluder,sample,nest);
                };
                Check(withWall(-283.64).Source[mid]==15&&withWall(-380).Source[mid]==8,
                    "Öndeki kabuk gövdeyi örter, gerideki yüzey aynı görüş ışınını kapatmaz");
                wire.Session="different";var rejected=inspect();
                bool stable=rejected.Pixels[8]==0;
                for(int g=9;g<=13;g++){
                    stable&=rejected.Pixels[g]>0&&seen.Pixels[g]==rejected.Pixels[g];
                    for(int k=0;k<seen.Source.Length;k++)
                        if(seen.Source[k]==g)stable&=rejected.Source[k]==g&&rejected.Distance[k]==seen.Distance[k];
                }
                Check(stable,"Yalnız gövde derinliği değişir, dal, kaplar, yem ve su eski düzlemlerinde kalır");
                wire.Session="bird";
                for(int i=0;i<3;i++)wire.Vertices[i]+=new Vector3D(85,0,0);
                wire.Outline=PeerSilhouette.Project(wire);
                Check(inspect().Pixels[8]==0&&sample.OccupiedBody.Any(),
                    "Aynı saatte farklı yerdeki üçgenlere yeni gövde derinliği verilmiyor");
            }finally{File.Delete(file);}
        }
    }
}
