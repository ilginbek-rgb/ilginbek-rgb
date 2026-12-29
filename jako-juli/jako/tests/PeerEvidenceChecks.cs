using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PeerEvidenceChecks(){
            var rows=PeerEvidenceSweep();
            var clear=rows.Where(r=>r[6]!=0).ToArray();
            var close=rows.Where(r=>r[6]==0).ToArray();
            Check(clear.Length==972&&clear.All(r=>r[7]==r[6]),
                "972 karşılaştırmada üçüncü izde eksik bölge diğer iki izin ortak hareketini silmiyor");
            Check(close.Length==324&&close.All(r=>r[7]==0),
                "Üçüncü iz de yakınsa 324 belirsiz gözlem hiçbir bireye bağlanmıyor");
            Check(rows.All(r=>r[8]==r[4]),
                "Başka görüntüyle eşleşmiş üçüncü iz 1.296 karşılaştırmanın hiçbirinde sonucu değiştirmiyor");

            var missing=MissingHistorySweep();
            Check(missing.Count(r=>r[4]==0&&r[5]==0)==108,
                "Hareket geçmişi karşılaştırılamayan 108 çiftte eksik bilgiden üstünlük çıkmıyor");
            Check(missing.Count(r=>r[4]!=0&&r[5]==r[4]&&r[6]==0)==216,
                "216 çiftte ayırt edici çağrı korunuyor, ortamda da öğrenilmiş çağrı eşitliği bozmuyor");

            int cycles=0,gross=0;
            foreach(var order in PeerOrders)
            for(int count=0;count<3;count++)
            foreach(double difference in new[]{.12,.20,.30}){
                // A beats B on head, B beats C on colour change, C beats
                // A on body. No single profile is supported over both others.
                var profiles=new[]{PeerProfile(0,0,count),PeerProfile(0,2,count),PeerProfile(0,1,count)};
                profiles[0].Movement[5]=RegionDelta(2,difference);
                profiles[1].Movement[4]=RegionDelta(1,difference);
                profiles[2].Movement[3]=RegionDelta(0,difference);
                var track=PeerObservation();
                if(PeerResult(track,profiles,order)==0)cycles++;
                // No common regional measurements. The whole body
                // displacement still distinguishes the second profile.
                foreach(var p in profiles){
                    p.RegionSamples=new[]{count,count,count};
                    p.Movement[0]=2*difference;
                }
                profiles[1].Movement[0]=0;
                if(PeerResult(track,profiles,order)==2)gross++;
            }
            Check(cycles==54,"54 döngüsel karşılaştırmada kayıt sırası kimliği belirlemiyor");
            Check(gross==54,"Yerel ölçüm yokken 54 karşılaştırmada ortak yer değiştirme bilgisi korunuyor");
        }
    }
}
