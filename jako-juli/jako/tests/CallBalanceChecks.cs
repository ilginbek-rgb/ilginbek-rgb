using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void CallBalanceChecks(){
            CallMixStudy();
            CallMixHistory();
            CallMixRivals();
            CallMixPersistence();
            var rows=CallBalanceSweep();
            Check(rows.Length==1000&&rows.All(r=>r[4]==r[5]&&r[4]>=0&&r[4]<=1&&Math.Abs(r[4]-r[3])<1e-14),
                "1.000 bant çiftinde uzaklık simetrik, sınırlı ve ortak payla uyumlu");
            var choices=CallChoiceSweep();
            var ties=choices.Where(r=>r[6]==0).ToArray();
            Check(ties.Length==1080&&ties.All(r=>Math.Abs(r[7]-r[8])<1e-14&&r[9]==0&&r[10]==0),
                "1.080 eşit uzaklıkta yuvarlama ne ziyaret ne de ortam izini güçlendiriyor");
            var distinct=choices.Where(r=>r[6]!=0).ToArray();
            Check(distinct.Length==6480&&distinct.All(r=>r[6]<0?r[7]<r[8]&&r[9]==1&&r[10]==0:
                r[7]>r[8]&&r[9]==0&&r[10]==1),
                "Tek bölümde bir kodluk fark 6.480 karşılaştırmada yalnız yakın izi bir kez güçlendiriyor");

            var widths=new[]{3,3,3};
            var two=BalanceShape(widths,0,-1);
            var three=BalanceShape(widths,0);
            foreach(bool ambient in new[]{false,true}){
                var calls=new List<PeerCall>();
                if(ambient){
                    PeerCall.RecordAmbient(calls,two,45);
                    PeerCall.RecordAmbient(calls,three,90);
                }else{
                    PeerCall.Record(calls,two,45);
                    PeerCall.Record(calls,three,90);
                }
                // The third band gained a quarter of its one-third share,
                // even though the original two bands totalled 256.
                var call=calls.Single();double moved=.25/3;
                Check(Near(call.Distance(two),moved)&&Near(call.Distance(three),1.0/3-moved)&&
                    Near(PeerCall.Evidence(calls,two),2.0/3*(1-moved/.42))&&PeerCall.Valid(calls,ambient),
                    (ambient?"Ortam":"Ziyaret")+" ortalamasındaki kesirler eşleşme hesabına yuvarlanmadan giriyor");
            }

            // Exactly 90 out of 250 units move between disjoint groups.
            // Averaging three copies of 0.36 can put the result one ULP above it.
            var x=new byte[]{16,16,16,16,16,10,40,40,40,40,0,0};
            var y=new byte[]{0,0,0,0,0,0,40,40,40,40,44,46};
            Func<byte[],byte[]> repeat=v=>v.Concat(v).Concat(v).ToArray();
            var edge=repeat(y);var beyond=(byte[])edge.Clone();
            beyond[6]--;beyond[10]++;
            var start=repeat(x);
            Check(FloorFamilies(start,edge)==1&&FloorFamilies(start,beyond)==2,
                "Sınırdaki uzaklık aynı izde kalıyor, bir birim fazlası ayrı iz oluşturuyor");
            var blank=(byte[])three.Clone();
            Array.Clear(blank,PeerCall.Bands,PeerCall.Bands);
            var empty=new PeerCall{Shape=blank};
            Check(empty.Distance(blank)==0&&Near(empty.Distance(three),1.0/3)&&
                Near(new PeerCall{Shape=three}.Distance(blank),1.0/3),
                "Boş bir bölümün etkisi kendi zaman aralığıyla sınırlı kalıyor");
        }
    }
}
