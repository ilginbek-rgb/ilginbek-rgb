using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void PeerPoseChecks(){
            var totals=new int[6];int count=0;
            foreach(double scale in new[]{1.0,1.25,1.5,2.0})
                foreach(int origin in new[]{-900,300})
                    foreach(int side in new[]{-1,1})
                        for(int tilt=-80;tilt<=80;tilt+=20){
                            var row=PoseAgreement(scale,origin,side,tilt);
                            for(int i=0;i<row.Length;i++)totals[i]+=row[i];
                            count++;
                        }
            Check(count==144&&totals[0]==count,"Dört ölçekte derinlik eğimi giderilince 144 uyumlu çizim korunuyor");
            Check(totals[1]==0&&totals[2]==0,"Kanat uçları aynı yerde kalsa da boş baş veya boyun bölgesi çizimi eliyor");
            Check(totals[3]==count&&totals[4]==count,"Ölçü değiştiğinde aynı çizim yeniden değerlendiriliyor, engeller değişmiyor");
            Check(totals[5]==0,"Gövde yerindeki dal üçgenleri kuşun yüzeyi sayılmıyor");

            PoseCase(1,-900,1,0,(mesh,same,across,nest,now)=>{
                long stamp=NeighbourHabitat.Milliseconds(now);
                var lens=EyeSample(180);lens.Desktop=new Point(-900,310);
                var light=new RetinalField(10,10,RetinalAim.Centre,now);
                Func<NeighbourHabitat,SpatialFrame> see=sample=>
                    new SpatialRetina(lens,now).Observe(light,null,mesh,null,null,sample,nest);
                var first=see(same);var other=see(across);var again=see(same);
                Check(first.Pixels[8]>0&&other.Pixels[8]==0&&again.Pixels[8]==first.Pixels[8]&&
                    across.VerifiedSupport(nest,stamp)!=null&&across.OccupiedBody.Any(),
                    "Aykırı çizim göze geçmiyor, ayrı konum ölçümü ve engel kaybolmuyor");
                var original=mesh.At;mesh.At=now.AddMilliseconds(-3001);
                Check(same.VerifiedSupport(nest,stamp,mesh)==null,"Önceki eşleşme yüzeyin süresini uzatmıyor");
                mesh.At=original;

                // Relative to (-900,240), the corner (45,28) of the head
                // touches the diagonal x-y=17. Both bounding boxes overlap.
                Func<double,bool> diagonal=offset=>{
                    double x=-900+17+offset;
                    mesh.Vertices[0]=new Point3D(x,240,0);
                    mesh.Vertices[1]=new Point3D(x+48,288,0);
                    mesh.Vertices[2]=new Point3D(x,288,0);
                    mesh.Vertices[3]=mesh.Vertices[0];
                    mesh.Outline=PeerSilhouette.Project(mesh);
                    return same.VerifiedSupport(nest,stamp,mesh)!=null;
                };
                for(int winding=0;winding<2;winding++){
                    Check(!diagonal(-.25)&&!diagonal(0)&&diagonal(.25),
                        "Köşede yalnız ortak alan kanıt sayılıyor, üçgen yönü "+winding);
                    Array.Reverse(mesh.Indices,0,3);
                }
            });
        }
    }
}
