using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ProjectionChecks(){
            var rows=ProjectionSweep();
            Check(rows.Length==144&&rows.All(r=>r[10]==0),
                "144 geometrik örnekte kalkış ve temas noktaları tam zamanlarına dönüyor");
            Check(rows.All(r=>r[9]==0&&r[6]<1e-8),
                "80, 512 ve 4096 aralıkta farklı konumlar aynı ana yuvarlanmıyor ve çizim aynı noktaya dönüyor");
            Check(rows.All(r=>r[8]<1e-10),
                "Çok yavaş uçlarda ve yeniden açılan kanatta süre, bağımsız ikiye bölme hesabıyla uyuşuyor");
            Check(rows.All(r=>r[11]<1e-8&&r[12]<1e-8),
                "İlk tarama ile dar aralık hesabında gövde üst sınırı aynı uçuş anını kullanıyor");
            Check(rows.GroupBy(r=>new{Path=r[0],Clock=r[1]}).All(g=>g.Count()==6&&
                g.Max(r=>r[13])-g.Min(r=>r[13])<1e-10),
                "İki yön ve üç ölçek arasında aynı yol ve hız eğrisinde yüzde 37 konumundan geçiş anı korunuyor");
        }
    }
}
