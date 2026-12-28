using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void RevealOverlapChecks(string dir){
            var grid=Enumerable.Range(8,75).Select(k=>k/20.0).ToArray();
            int staggered=0,controls=0;
            bool untouched=true;
            foreach(bool invert in new[]{false,true})for(int r=0;r<4;r++){
                var mixed=OverlapHistory(false,r,invert).RevealTimings.Single();
                untouched&=mixed.Contexts.All(c=>c.Earlier.Checks==0&&c.Later.Checks==0&&c.Level.Checks==0);
                foreach(int channel in new[]{1,3}){
                    staggered+=OverlapScan(false,r,invert,channel,grid).Count(p=>p.HasValue);
                    var scan=OverlapScan(true,r,invert,channel,grid);
                    foreach(int i in new[]{0,40})if((channel==3)^invert?scan[i]>.8:scan[i]<.2)controls++;
                    if(scan[22].HasValue)throw new Exception("İki uçtaki renk kanıtı boş aralığa taşındı");
                }
            }
            Check(staggered==0&&untouched,"Renklerin süre aralıkları kesişse de ortak süre yoksa 1200 sorguda renge bağlı tahmin veya karşılaştırma puanı yok");
            Check(controls==32,"İki renkte de gözlenen sürelerde 32 tahmin doğru yönde, aradaki ölçülmeyen süre boş");

            // The common short delay should not authorize an unmatched long
            // delay, even after both colours earn useful comparison scores.
            var partial=new ObjectContinuity();
            for(int i=0;i<96;i++){
                bool second=(i&1)!=0;
                OverlapReturn(partial,second?3:1,i%4<2?.4:second?4.1:2.4,second);
            }
            var part=partial.RevealTimings.Single();
            var left=part.ForColour(1);var right=part.ForColour(3);
            Check(partial.Valid()&&left.Estimate(RevealPrediction.Clock(.4))<.2&&
                right.Estimate(RevealPrediction.Clock(.4))>.8&&
                !left.Estimate(RevealPrediction.Clock(2.4)).HasValue&&
                !right.Estimate(RevealPrediction.Clock(2.4)).HasValue,
                "Yalnız kısa süre ortaksa renge bağlı karşılaştırma uzun süreye taşınmıyor");

            // Moving across an interpolation boundary must not split one
            // duration into two unrelated observations, or count it twice.
            bool smooth=true;
            for(int i=1;i<32;i++){
                double x=i/32.0;
                var c=new RevealColour();
                c.Returned(x-1e-6);
                smooth&=!RevealColour.Nearby(c.Durations,x);
                c.Discount(.95);c.Returned(x+1e-6);
                smooth&=Near(c.Durations.Sum(),1.95)&&RevealColour.Nearby(c.Durations,x)&&
                    !RevealColour.Nearby(c.Durations,x+(x>.5?-1:1)*.12);
            }
            var end=new RevealColour();
            end.Returned(RevealPrediction.Clock(12));end.Discount(.95);end.Returned(1);
            Check(smooth&&Near(end.Durations.Last(),1.95)&&RevealColour.Nearby(end.Durations,1),
                "31 zaman sınırında küçük kaymalar tek gözlem ağırlığını koruyor, 12 saniyelik üst uç taşmıyor");

            var m=OverlapHistory(true,0,false);
            var timing=m.RevealTimings.Single();
            double shortTime=RevealPrediction.Clock(.4);
            var frozen=timing.ForColour(1);
            var original=frozen.Estimate(shortTime);
            // Keep each colour recent, but stop seeing either at short delays.
            for(int i=0;i<60;i++)OverlapReturn(m,i%2==0?1:3,2.4,i%2==1);
            Check(m.Valid()&&original<.2&&frozen.Estimate(shortTime)==original&&
                !timing.ForColour(1).Comparable(shortTime)&&timing.ForColour(1).Comparable(RevealPrediction.Clock(2.4)),
                "Sürenin yerel desteği sönüyor, örtü başındaki tahmin ve güncel uzun süre korunuyor");

            var bird=Fresh();var sceneMemory=OverlapHistory(true,0,false);
            bird.Mind.Vision.Continuity=sceneMemory;
            var curve=sceneMemory.RevealTimings.Single();
            var a=CoverItem(41,0,1);var b=CoverItem(41,2,1);
            int first=curve.Contexts[0].Channel=ColourPrediction.Region(a.Attributes);
            curve.Contexts[1].Channel=ColourPrediction.Region(b.Attributes);
            var scene=new CoveredObjects();
            var frame=CoverFrame(100,.26);scene.View(frame);scene.ObserveCover(a,a,frame,sceneMemory);
            frame=CoverFrame(100.4,.26);scene.View(frame);
            double count=curve.Mass;
            var early=scene.HiddenAppearanceForecast(41,frame.At);
            scene.View(CoverFrame(101,.26));frame=CoverFrame(101.5,.26);scene.View(frame);
            var middle=scene.HiddenAppearanceForecast(41,frame.At);
            var pooled=curve.Snapshot();
            double? fallback=pooled.Supported?pooled.Estimate(RevealPrediction.Clock(1.5)):null;
            Check(early<.2&&middle==fallback&&count==curve.Mass&&sceneMemory.Valid(),
                "Göz yolunda ortak süre renkten yararlanıyor, boş aralık genel tahmine dönüyor ve okuma yeni kanıt sayılmıyor");

            var store=new Store(dir);store.Save(bird);
            var doc=XDocument.Load(store.FileName);
            var entry=doc.Descendants("RevealColour").First();
            var resumed=Store.Read(store.FileName).Mind.Vision.Continuity;
            Check(resumed.Valid()&&resumed.RevealTimings.Single().ForColour(first).Estimate(shortTime)==early&&
                !resumed.RevealTimings.Single().ForColour(first).Estimate(RevealPrediction.Clock(1.5)).HasValue,
                "Süre desteği kaydedilip geri yüklenince boş aralık korunuyor");
            // Restore an older archive without local duration measurements.
            entry.Attribute("Durations").Remove();
            string legacy=Path.Combine(dir,"araliksiz.xml");doc.Save(legacy);
            var older=Store.Read(legacy).Mind.Vision.Continuity;
            var record=older.RevealTimings.Single();
            bool lost=!record.ForColour(first).Estimate(shortTime).HasValue&&
                !record.ForColour(record.Contexts[1].Channel).Estimate(shortTime).HasValue;
            OverlapReturn(older,first,.4,false);
            lost&=!record.ForColour(first).Comparable(shortTime);
            OverlapReturn(older,first,.4,false);
            Check(lost&&older.Valid()&&record.ForColour(first).Comparable(shortTime)&&
                !record.ForColour(first).Comparable(RevealPrediction.Clock(2.4)),
                "Eski kayıtta eksik süre desteği uydurulmuyor, yeni dönüşler yalnız ölçülen süre aralığını destekliyor");

            var local=curve.Contexts[0];var bins=local.Durations;
            bool rejects=true;
            foreach(var bad in new[]{new double[32],new double[34]}){
                local.Durations=bad;rejects&=!sceneMemory.Valid();
            }
            foreach(double bad in new[]{-1,double.NaN,double.PositiveInfinity,local.Recent+1}){
                local.Durations=(double[])bins.Clone();local.Durations[6]=bad;
                rejects&=!sceneMemory.Valid();
            }
            local.Durations=new double[bins.Length];local.Durations[0]=1;
            rejects&=!sceneMemory.Valid();local.Durations=bins;
            Check(rejects&&sceneMemory.Valid(),"Bozuk uzunluk, geçersiz ağırlık, aşırı toplam veya ölçüm aralığı dışındaki destek reddediliyor");
        }
    }
}
