using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void SurfaceClockChecks(){
            var rows=SurfaceClockSweep();
            var aligned=rows.Where(r=>r[4]==0).ToArray();
            var skew=rows.Where(r=>r[4]!=0).ToArray();
            Check(aligned.Length==48&&aligned.All(r=>r[5]==1&&r[6]==1&&r[7]>0&&r[8]>0&&r[9]==1),
                "48 eşzamanlı yüzeyde dal ve su görünüyor, su seviyesi ölçülebiliyor");
            Check(skew.Length==192&&skew.All(r=>r[5]==0&&r[6]==0&&r[7]==0&&r[8]==0&&r[9]==0),
                "192 farklı damga çiftinde eski veya erken gelen yüzey dal ve su kanıtı üretmiyor");
            Check(rows.All(r=>r[10]==1&&r[11]==1),
                "240 görüntüde bağımsız gövde engeli ve oda görüntüsünün zamanı korunuyor");

            var now=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            var file=Path.GetTempFileName();
            try{
                var eye=ApertureEye(0);
                var light=new RetinalField(32,18,RetinalAim.Centre,now);
                var a=AperturePacket(now.AddMilliseconds(-500),now,0,eye);
                var b=AperturePacket(now.AddMilliseconds(-499),now,0,eye);
                long header=NeighbourHabitat.Milliseconds(a.At);
                Func<long,NeighbourHabitat> report=t=>ApertureReport(file,now,0,0,new{utcMs=t,support=(object)null});
                var first=report(header);var next=report(header+1);
                var viewA=new SpatialRetina(eye,now).Observe(light,null,a,null,null,first);
                var viewB=new SpatialRetina(eye,now).Observe(light,null,b,null,null,next);
                Check(a.Current(first,now)&&!b.Current(first,now)&&!a.Current(next,now)&&b.Current(next,now)&&
                    WaterSurface.Measure(next,a,viewA)==null&&WaterSurface.Measure(first,b,viewB)==null&&
                    WaterSurface.Measure(next,b,viewB)!=null&&viewA.Pixels[13]==viewB.Pixels[13],
                    "Okuma sırasında rapor değişirse önceki kare su ölçemez, eşleşen yeni çift hemen okunur");

                object[] malformed={null,new object(),new{utcMs=header},new{utcMs=header+.25,support=(object)null},
                    new{utcMs=header+501,support=(object)null},new{utcMs=header,support="invalid"}};
                foreach(var value in malformed){
                    var invalid=ApertureReport(file,now,0,0,value);
                    if(invalid==null||!invalid.OccupiedBody.Any()||a.Current(invalid,now)||
                        new SpatialRetina(eye,now).Observe(light,null,a,null,null,invalid).HasMesh)
                        throw new Exception("Invalid marker fell back to unstamped geometry");
                }
                var legacy=ApertureReport(file,now,0,0,null,true);
                Check(a.Current(legacy,now)&&WaterSurface.Measure(legacy,a,viewA)!=null&&!a.Current(first,now.AddSeconds(3)),
                    "Altı bozuk kayıt reddediliyor, işaretsiz eski yayın ve süre denetimi korunuyor");
                a.Session=new string('b',32);
                Check(!a.Current(first,now)&&WaterSurface.Measure(first,a,viewA)==null,
                    "Dosya zamanı aynı olsa bile farklı oturumdan yüzey alınmıyor");
            }finally{File.Delete(file);}
        }
    }
}
