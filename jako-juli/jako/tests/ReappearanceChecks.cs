using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ReappearanceChecks(string dir){
            var bird=Fresh();var memory=bird.Mind.Vision.Continuity;
            var seed=bird.Seed;var action=bird.Action;var intent=bird.Mind.Intention;
            var original=CoverItem(41,0,1);var changed=CoverItem(41,2,1);
            var trace=new CoveredObjects();
            var once=new ObjectContinuity();
            for(int i=0;i<80;i++){
                memory.Score(41,true,memory.Predict(41));
                ObjectContinuity.Update(memory.Colours,41,1,memory.PredictColour(41));
                ObjectContinuity.Update(memory.Outlines,41,1,memory.PredictOutline(41));
                once.Score(41,true,once.Predict(41));
            }
            for(int i=0;i<8;i++){
                // Replay each frame at its original capture time inside an
                // otherwise strictly chronological sequence of covers.
                double start=200+3*i;
                var covered=CoverFrame(start,.26);
                var first=CoverFrame(start+1,0);var second=CoverFrame(start+1.25,0);
                double prior=memory.Predict(41),loss=memory.Classes.Single().Loss;
                trace.View(covered);
                trace.Start(original,original,covered,EyeRoom.Region(covered,original.Bounds,true),memory);
                trace.View(first);
                for(int r=0;r<6;r++)trace.Sample(new[]{changed},first.At,memory);
                if(!Near(memory.Predict(41),prior))throw new Exception("İlk kare erken puanlandı");
                trace.View(second);
                for(int r=0;r<6;r++)trace.Sample(new[]{changed},second.At,memory);
                once.Score(41,false,once.Predict(41));
                if(!Near(memory.Predict(41),once.Predict(41))||
                    !Near(memory.Classes.Single().Loss,.95*loss+prior*prior))
                    throw new Exception("Yinelenen dönüş veya sonradan güncellenen tahmin");
                if(i==0)Check(memory.Predict(41)>.85&&memory.Predict(41)<prior,
                    "Tek renk değişimi beklenmedik sayılıyor, yerleşmiş görünüm beklentisi korunuyor");
            }
            Check(memory.Valid()&&memory.Predict(41)<.2&&memory.PredictColour(41)<.2&&
                memory.PredictOutline(41)>.9&&memory.Predict(42)==.5,
                "Sekiz ayrı örtülmede değişen renk öğreniliyor, sabit biçim ve denenmeyen sınıf ayrılıyor");
            Check(memory.Classes.Single().History.Weight.SequenceEqual(once.Classes.Single().History.Weight)&&
                seed==bird.Seed&&action==bird.Action&&intent==bird.Mind.Intention&&bird.VocalMotif==0,
                "Aynı kareyi altı kez işlemek değişim ağırlıklarını, niyeti veya davranışı değiştirmiyor");
            var store=new Store(dir);store.Save(bird);
            var restored=Store.Read(store.FileName).Mind.Vision.Continuity;
            for(int k=0;k<14;k++){
                restored.Score(41,true,restored.Predict(41));
                once.Score(41,true,once.Predict(41));
                if(!Near(restored.Predict(41),once.Predict(41)))throw new Exception("Yeniden açılışta dönüş tahmini değişti");
            }
            Check(restored.Predict(41)>.85&&restored.Valid(),
                "Kayıttan dönen bellek yeni kanıtla önceki ilişkiyi yeniden öğrenebiliyor");
            var doc=XDocument.Load(store.FileName);
            doc.Descendants("Continuity").Descendants("History").Remove();doc.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Vision.Continuity;
            var known=old.Classes.Single();double priorMean=(1+known.Matches)/(2+known.Evidence);
            Check(known.History==null&&Near(old.Predict(41),priorMean),
                "Eski kayıttaki beklenti yeni bir örtülme yaşanana kadar olduğu gibi okunuyor");
            old.Score(41,true,priorMean);
            Check(old.Valid()&&known.History.Weight.Count(w=>w>0)==2&&old.Predict(41)>priorMean,
                "Eski özetten geçmişin sırası uydurulmadan yeni olasılıklar ayrılıyor");
            var split=new ObjectContinuity();
            for(int i=0;i<300;i++)ObjectContinuity.Update(split.Colours,41,.5,split.PredictColour(41));
            Check(split.Valid()&&Near(split.PredictColour(41),.5)&&Near(split.Colours.Single().Evidence,(1-Math.Pow(.95,300))/.05),
                "Aynı örtülmede iki farklı renk sonucu tek karşılaşma ağırlığı taşıyor");
            var h=known.History;double saved=h.Weight[0];h.Weight[0]*=.5;
            Check(!old.Valid(),"Toplamı eksik değişim ağırlıkları reddediliyor");
            h.Weight[0]=saved;h.Hits[0]=double.NaN;
            Check(!old.Valid(),"Geçersiz yeniden görünme oranı reddediliyor");
            h.Hits=new double[0];
            Check(!old.Valid(),"Eksik yeniden görünme geçmişi reddediliyor");
        }
    }
}
