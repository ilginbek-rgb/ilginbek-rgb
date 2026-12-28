using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double? ScaleTrial(ObjectContinuity m,CoveredObjects trace,double at,RoomItem before,RoomItem after,int repeats){
            var cover=CoverFrame(at,.36);
            trace.View(cover);
            for(int j=0;j<repeats;j++)
                trace.Start(before,before,cover,EyeRoom.Region(cover,before.Bounds,true),m);
            double? prediction=trace.HiddenAreaForecast(before.Class,cover.At);
            if(after==null)return prediction;
            foreach(double delay in new[]{1,1.3}){
                var frame=CoverFrame(at+delay,0);trace.View(frame);
                for(int j=0;j<repeats;j++)trace.Sample(new[]{after},frame.At,m);
                if(trace.HiddenAreaForecast(before.Class,frame.At).HasValue)
                    throw new Exception("Görünür hale gelen nesnede örtü tahmini kaldı");
            }
            return prediction;
        }
        static void AreaScaleChecks(string dir){
            AreaTimingChecks();
            var small=AreaPatch(28);var large=AreaPatch(40);var middle=AreaPatch(34);
            var b=Fresh();var m=b.Mind.Vision.Continuity;var trace=new CoveredObjects();
            var reverse=new ObjectContinuity();var other=new CoveredObjects();
            var down=AreaPatch(22);var up=AreaPatch(48);
            double mass=0;int tested=0;
            for(int i=0;i<36;i++){
                bool low=i%2==0;var before=low?small:large;
                var first=ScaleTrial(m,trace,120+4*i,before,middle,7);
                var opposite=ScaleTrial(reverse,other,120+4*i,before,low?down:up,1);
                mass=.95*mass+1;
                if(!m.Valid()||!reverse.Valid()||!Near(m.Areas.Single().Scale.Mass,mass)||
                    !Near(reverse.Areas.Single().Scale.Mass,mass))
                    throw new Exception("Alan ilişkisi aynı örtüyü iki kez saydı");
                if(i>=16&&first.HasValue&&opposite.HasValue&&Math.Sign(first.Value)==(low?1:-1)&&
                    Math.Sign(opposite.Value)==-Math.Sign(first.Value))tested++;
            }
            Check(tested==20,"Aynı başlangıç boyutlarında zıt geçmişler zıt alan değişimi öngörüyor, yedi tekrar öğrenmeyi çoğaltmıyor");
            var area=m.Areas.Single();var scale=area.Scale;bool active;
            var a=scale.Estimate(AreaPatch(30).ExtentRange,out active);
            var c=ScaleTrial(m,trace,300,AreaPatch(38),null,1);
            Check(active&&a>0&&c<0&&scale.Estimate(middle.ExtentRange,out active)==null&&
                scale.Estimate(AreaPatch(48).ExtentRange,out active)==null&&
                scale.Estimate(small.WithoutFullExtent().ExtentRange,out active)==null,
                "İki yeni ara ölçüye aktarım var, yönü belirsiz, kırpılmış ve aralık dışı boyutlar ek tahmin vermiyor");
            var store=new Store(dir);store.Save(b);
            var restored=Store.Read(store.FileName).Mind.Vision.Continuity;
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Areas").Descendants("Scale").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Vision.Continuity.Areas.Single();
            Check(restored.Valid()&&ScaleTrial(restored,new CoveredObjects(),300,AreaPatch(38),null,1)==c&&
                old.Scale==null&&old.Forecast==area.Forecast&&old.Evidence==area.Evidence,
                "Koşullu alan bağı kayıttan dönüyor, eski sınıf ortalamasından boyut ilişkisi üretilmiyor");
            // Change the memory after onset. The actual reveal must score
            // the old candidate against both of its original comparisons.
            double mean=scale.Delta,baseValue=area.Forecast;
            for(int i=0;i<36;i++)ScaleTrial(m,new CoveredObjects(),420+4*i,i%2==0?small:large,i%2==0?down:up,1);
            double prior=scale.Advantage;
            var open=CoverFrame(300.4,.36);trace.View(open);
            if(trace.HiddenAreaForecast(41,open.At)!=c)throw new Exception("Beklenti örtülüyken değişti");
            foreach(double time in new[]{301,301.3}){
                var frame=CoverFrame(time,0);trace.View(frame);trace.Sample(new[]{middle},frame.At,m);
            }
            double y=RoomItem.MeasuredAreaChange(AreaPatch(38).ExtentRange,middle.ExtentRange).Value;
            double reference=Math.Min(y*y,Math.Min(Math.Pow(y-mean,2),Math.Pow(y-baseValue,2)));
            Check(m.Valid()&&Near(scale.Advantage,.95*prior+(reference-Math.Pow(y-c.Value,2))/4),
                "Örtü anına ait tahmin ve iki karşılaştırma sonraki deneyimden etkilenmeden puanlanıyor");
            scale.Covariance=1;
            Check(!m.Valid(),"Ölçülen değişkenlikten daha güçlü bir boyut bağı kayıttan kabul edilmiyor");
            SharedScaleChecks();
        }
        static void SharedScaleChecks(){
            var left=AreaPatch(26);var right=AreaPatch(36);var grown=AreaPatch(32);var shrunk=AreaPatch(30);
            left.Bounds.Offset(-18,0);grown.Bounds.Offset(-18,0);
            right.Bounds.Offset(18,0);shrunk.Bounds.Offset(18,0);
            int paths=0;
            foreach(bool swapped in new[]{false,true})foreach(bool clipped in new[]{false,true}){
                var m=new ObjectContinuity();var trace=new CoveredObjects();var cover=CoverFrame(200,.36);
                trace.View(cover);
                foreach(var item in swapped?new[]{right,left}:new[]{left,right})
                    trace.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),m);
                var a=clipped?grown.WithoutFullExtent():grown;
                foreach(double t in new[]{201,201.3}){
                    var frame=CoverFrame(t,0);trace.View(frame);
                    trace.Sample(swapped?new[]{a,shrunk}:new[]{shrunk,a},frame.At,m);
                }
                var entry=m.Areas.Single();
                if(entry.Evidence==1&&m.Valid()&&(clipped?entry.Scale!=null&&entry.Scale.Mass==1&&
                    Near(entry.Scale.Size,Math.Sqrt(right.AgreedArea(right).Value)):entry.Scale==null))paths++;
            }
            Check(paths==4,"İki dönüşün ortalaması tek nesneye yüklenmiyor, yalnız biri ölçüldüğünde kendi başlangıç alanıyla eşleşiyor");
        }
    }
}
