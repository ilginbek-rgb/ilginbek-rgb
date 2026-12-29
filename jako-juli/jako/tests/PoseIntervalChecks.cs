using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PoseIntervalChecks(){
            var rows=PoseIntervalSweep();
            const long limit=3*TimeSpan.TicksPerSecond;
            var near=rows.Where(r=>r[1]<=limit).ToArray();
            var far=rows.Where(r=>r[1]>limit).ToArray();
            Check(near.Length==162&&near.All(r=>r[5]==1&&r[6]>.05&&r[7]==1&&r[10]==6),
                "162 güncel duruş çiftinde tam üç saniye dahil hareket aralığı korunuyor");
            Check(far.Length==216&&far.All(r=>r[5]==0&&r[6]==0&&r[7]==0&&r[10]==1),
                "216 uzun aralıkta eski duruş yeni baş veya kuyruk hareketine kanıt olmuyor");
            Check(rows.Count(r=>r[3]==2&&r[8]==1)==126,
                "126 karma sahnede ikinci kaynağın kesintisiz ölçümleri kaybolmuyor");
            Check(rows.All(r=>r[9]==1),
                "378 dizide sonraki iki güncel duruş kendi hareket aralığını ölçüyor");
        }
    }
}
