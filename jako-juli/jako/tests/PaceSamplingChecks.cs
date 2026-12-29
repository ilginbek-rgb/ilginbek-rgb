using System;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void PaceSamplingChecks(){
            var rows=PaceSamples();
            Check(rows.Length==324&&rows.All(r=>r[9]<1e-8),
                "324 üç boyutlu ölçümde dönüş saati bağımsız sayısal integralle uyuşuyor");
            var groups=rows.GroupBy(r=>new{Shape=r[0],Height=r[1]}).ToArray();
            Check(groups.Length==18&&groups.All(g=>g.Count()==18&&g.Max(r=>r[7])/g.Min(r=>r[7])-1<1e-8),
                "18 yol ve beden oranında yön, ölçek ve ara noktaların sıklığı toplamı değiştirmiyor");
            var splits=rows.GroupBy(r=>new{Shape=r[0],Height=r[1],Direction=r[2],Scale=r[3]}).ToArray();
            Check(splits.Length==108&&splits.All(g=>g.Count()==3&&
                g.Max(r=>r[6])-g.Min(r=>r[6])<1e-9*g.First()[8]),
                "108 karşılaştırmada ilk köşeye kadar geçen süre düz kenardaki yeni noktalardan bağımsız");
            var dense=rows.Where(r=>r[0]==5&&r[4]==0).ToArray();
            Check(dense.Length==18&&dense.All(r=>r[5]==512&&r[9]<1e-8),
                "Odanın 512 aralıklı örnek düzeninde yükseliş ve inişin ortak noktaları korunuyor");

            // The depth turn has zero grade on both sides. A larger body
            // sees the same corner from farther away along this fixed route.
            var totals=rows.Where(r=>r[0]==1&&r[2]==0&&r[3]==113&&r[4]==0).OrderBy(r=>r[1]).ToArray();
            Check(totals.Length==3&&totals[0][7]<totals[1][7]&&totals[1][7]<totals[2][7],
                "Aynı yatay dönüşte gerçek beden boyu ile ekran ölçeği ayrılıyor");

            // Look for a spurious turn from clamped end samples, including
            // a window wider than the whole path and an almost straight bend.
            var p=new[]{new Point3D(-5,7,9),new Point3D(-4.75,7,9),new Point3D(-4,7,9.00000001)};
            var length=KnotLengths(p);
            var vertices=p.ToArray();var ends=length.ToArray();
            var wide=FlightPace.Measure(p,length,8);
            Check(wide!=null&&Math.Abs(wide[2]-1)<1e-12&&p.SequenceEqual(vertices)&&length.SequenceEqual(ends),
                "Gövde penceresi iki ucu aşsa bile yol ve iniş konumu sabit, düz kesimde ek dönüş yok");
            p[0]=new Point3D(0,double.PositiveInfinity,0);
            Check(FlightPace.Measure(p,length,1)==null&&FlightPace.Measure(vertices,length,double.Epsilon)==null,
                "Sonsuz konum veya hesaplanamayan gövde aralığı zaman ölçümü oluşturmuyor");
        }
    }
}
