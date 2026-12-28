using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void RevealTimingChecks(string dir){
            var bird=Fresh();var memory=bird.Mind.Vision.Continuity;
            var seed=bird.Seed;var action=bird.Action;var intention=bird.Mind.Intention;
            var reversed=new ObjectContinuity();var plain=new ObjectContinuity();
            var item=CoverItem(41,0,1);var other=CoverItem(41,2,1);
            var sequence=new CoveredObjects();
            for(int i=0;i<36;i++){
                double start=100+5*i;
                bool late=i%2==1;
                var leading=CoverFrame(start-.25,.035);
                var first=CoverFrame(start,.26);
                var middle=CoverFrame(start+1,.26);
                var last=CoverFrame(start+(late?2:.5),.26);
                var clear=CoverFrame(start+(late?2:.5)+.05,0);
                foreach(var history in new[]{memory,reversed}){
                    var scene=history==memory?sequence:new CoveredObjects();
                    scene.View(leading);scene.ObserveCover(item,item,leading,history);
                    scene.View(first);
                    if(late)scene.View(middle);
                    scene.View(last);
                    var expected=scene.HiddenAppearanceForecast(41,last.At);
                    bool hit=(history==memory)==late;
                    if(i>=30&&!(hit?expected>.8:expected<.2))throw new Exception("Süre yönü ayrışmadı");
                    if(i<5&&expected.HasValue)throw new Exception("Yeterli karşılaştırma olmadan süre seçildi");
                    for(int r=0;r<4;r++){
                        scene.View(last);
                        if(scene.HiddenAppearanceForecast(41,last.At.AddMilliseconds(700))!=expected||
                            scene.HiddenAppearanceForecast(41,last.At.AddSeconds(2)).HasValue||
                            scene.HiddenAppearanceForecast(42,last.At).HasValue)throw new Exception("Okuyucu saati süreyi değiştirdi");
                    }
                    scene.View(clear);
                    if(scene.HiddenAppearanceForecast(41,clear.At).HasValue)throw new Exception("Açılan nesne hâlâ örtülü");
                    var seen=new[]{hit?item:other};
                    for(int r=0;r<4;r++)scene.Sample(seen,clear.At.AddMilliseconds(100),history);
                    if(i==0&&history.RevealTimings.Count>0)throw new Exception("Aynı görüntü doğrulama sayıldı");
                    for(int r=0;r<4;r++)scene.Sample(seen,clear.At.AddMilliseconds(500),history);
                    if(!history.Valid())throw new Exception("Süre belleği geçersiz");
                }
                plain.Score(41,late,plain.Predict(41));
            }
            var record=memory.RevealTimings.Single();
            Check(Near(record.Min,RevealPrediction.Clock(.5))&&Near(record.Max,RevealPrediction.Clock(2))&&
                Near(record.Mass,plain.Classes.Single().Evidence)&&Near(plain.Classes.Single().Loss,memory.Classes.Single().Loss)&&
                Near(plain.Predict(41),memory.Predict(41)),
                "Süre yalnız örtülü görüntülerden geliyor, bekleyen tanıma ve yinelenen kareler ayrı deneyim oluşturmuyor");
            Check(record.Snapshot().Supported&&record.Covariance>0&&reversed.RevealTimings.Single().Covariance<0&&
                !record.Snapshot().Estimate(RevealPrediction.Clock(5)).HasValue&&seed==bird.Seed&&
                action==bird.Action&&intention==bird.Mind.Intention,
                "Kısa ve uzun örtülmeler iki yönde de öğreniliyor, denenmeyen süreye ve davranışa taşınmıyor");

            CoverCaptureContinuity(memory,item);
            var store=new Store(dir);store.Save(bird);
            var restored=Store.Read(store.FileName).Mind.Vision.Continuity;
            var learned=restored.RevealTimings.Single();
            var doc=XDocument.Load(store.FileName);
            var node=doc.Descendants("RevealTimings").Single();
            Check(restored.Valid()&&learned.Snapshot().Supported&&Near(learned.Covariance,record.Covariance)&&
                !node.Descendants().Attributes().Any(a=>new[]{"Bounds","FirstFull","LastFull","Attributes","Contour"}.Contains(a.Name.LocalName)),
                "Süre ile benzerlik bağı görüntü ve olay zamanları olmadan saklanıyor");
            node.Remove();doc.Save(store.FileName);
            var older=Store.Read(store.FileName).Mind.Vision.Continuity;
            Check(older.RevealTimings.Count==0&&Near(older.Predict(41),memory.Predict(41)),
                "Eski toplamlar korunuyor, geçmiş örtülmelere süre uydurulmuyor");
            var snapshot=learned.Snapshot();
            var startFrame=CoverFrame(500,.26);var endFrame=CoverFrame(500.5,.26);
            var frozen=new CoveredObjects();frozen.View(startFrame);frozen.ObserveCover(item,item,startFrame,restored);
            learned.Earlier.Advantage=0;learned.Covariance=0;
            frozen.View(endFrame);
            Check(frozen.HiddenAppearanceForecast(41,endFrame.At)==snapshot.Estimate(RevealPrediction.Clock(.5)),
                "Örtü kapandıktan sonra değişen bellek önceki tahmini yenilemiyor");
            learned.Covariance=1;
            Check(!restored.Valid(),"Olası aralığın dışındaki süre ve eşleşme ortak değişimi reddediliyor");
            learned.Covariance=record.Covariance;learned.Later.GapSecond=double.NaN;
            Check(!restored.Valid(),"Sayısal olmayan süre karşılaştırması reddediliyor");
            // End-to-end through the same observation path as the camera.
            // The changing estimate while covered is never a fresh sighting.
            var camera=bird.Attention.Language;double mass=record.Mass;
            Action<double,double> view=(seconds,radius)=>{
                At(bird,seconds);camera.RestrictSight(CoverFrame(seconds,radius),bird);
            };
            view(600,0);CameraView(bird,new[]{item});view(600.6,0);CameraView(bird,new[]{item});
            view(600.8,.035);view(601,.26);view(601.5,.26);
            var early=camera.Covered.HiddenAppearanceForecast(41,CameraEpoch.AddSeconds(601.5));
            view(602,.26);view(603,.26);
            var later=camera.Covered.HiddenAppearanceForecast(41,CameraEpoch.AddSeconds(603));
            Check(early<.2&&later>.8&&camera.VisibleKinds(bird.ObservationTime).Length==0&&record.Mass==mass,
                "Kamera yolunda önceki iz süreyle güncellenirken görünür nesne ve yeni karşılaşma üretilmiyor");
            view(603.1,0);CameraView(bird,new[]{item});CameraView(bird,new[]{item});
            bool pending=record.Mass==mass;
            view(603.5,0);CameraView(bird,new[]{item});CameraView(bird,new[]{item});
            Check(pending&&Near(record.Mass,.95*mass+1)&&memory.Valid(),
                "Örtü açılınca iki bağımsız kamera ölçümü tek zaman karşılaştırmasını tamamlıyor");
            bool withdrew=false;
            for(int i=0;i<80;i++){
                bool late=i%2==0;
                var forecast=record.Snapshot();double prior=memory.Predict(41);
                memory.Score(41,!late,prior);memory.LearnTiming(41,forecast,late?2:.5,prior,!late);
                if(!record.Snapshot().Supported)withdrew=true;
            }
            Check(withdrew&&record.Snapshot().Supported&&record.Covariance<0&&memory.Valid(),
                "İlişki tersine dönünce önceki tahmin bırakılıyor, yeni yön kendi sonuçlarıyla destekleniyor");
            UncertainRevealTiming();
        }

        static void CoverCaptureContinuity(ObjectContinuity learned,RoomItem item){
            var start=CoverFrame(200,.26);
            var last=CoverFrame(202,.26);
            int forecasts=0,comparisons=0,timed=0;
            foreach(bool repeat in new[]{false,true}){
                var scene=new CoveredObjects();
                scene.View(start);scene.ObserveCover(item,item,start,learned);
                var middle=CoverFrame(201,.26);
                if(repeat)middle.CameraAt=start.CameraAt;
                scene.View(middle);scene.View(last);
                var p=scene.HiddenAppearanceForecast(41,last.At);
                if(scene.Hidden(last.At).Contains(41)&&(repeat ? !p.HasValue : p>.8))forecasts++;
            }
            Check(forecasts==2,"Aynı kamera görüntüsünü yeniden çizmek kesik bir örtülmeyi zaman tahminine katmıyor, konum izi korunuyor");

            var changed=CoverItem(41,2,1);
            foreach(bool repeat in new[]{false,true})foreach(bool reveal in new[]{false,true})
            foreach(int delay in new[]{1299,1300,1301,1800}){
                var middle=CoverFrame(200.9,.26);
                if(repeat)middle.CameraAt=start.CameraAt;
                var next=CoverFrame(200+delay*.001,reveal?0:.26);
                var clear=reveal?next:CoverFrame(200.1+delay*.001,0);
                var detail=CoverFrame(200.4+delay*.001,0);
                foreach(bool same in new[]{true,false}){
                    var scene=new CoveredObjects();var memory=new ObjectContinuity();
                    scene.View(start);scene.ObserveCover(item,item,start,memory);
                    scene.View(middle);scene.View(next);
                    if(!reveal)scene.View(clear);
                    var seen=new[]{same?item:changed};
                    scene.Sample(seen,clear.At,memory);
                    scene.View(detail);scene.Sample(seen,detail.At,memory);
                    int expected=repeat&&delay>1300?0:1;
                    if(!memory.Valid()||memory.RevealTimings.Count!=expected||
                       memory.Classes.Single().Matches!=(same?1:0)||memory.Outlines.Single().Matches!=1||
                       memory.Colours.Single().Matches!=(same?1:0)||memory.Areas.Single().Evidence!=1)
                        throw new Exception("Örtülme süresi ve yeniden görülen özellikler · "+repeat+" / "+reveal+" / "+delay);
                    comparisons++;timed+=expected;
                }
            }
            Check(timed==24,"Örtü kapalıyken ve açılırken zaman karşılaştırması yalnız kesintisiz 24 görüntü dizisinde yapılıyor");
            Check(comparisons==32,"32 dönüşte süre ölçülemese de iki yeni görüntüyle renk, biçim ve alan ayrı değerlendiriliyor");
        }

        static void UncertainRevealTiming(){
            var item=CoverItem(41,0,1);var left=CoverItem(41,0,1,29);var right=CoverItem(41,0,1,71);
            var blurred=CoverItem(41,0,1);blurred.Contour=null;
            int timed=0;
            foreach(string mode in new[]{"blink","gap","partial","twins","offset","single","blur","good"}){
                var history=new ObjectContinuity();var scene=new CoveredObjects();
                var entry=CoverFrame(100,.26);scene.View(entry);
                bool pair=mode=="twins"||mode=="offset";
                scene.ObserveCover(pair?left:item,pair?left:item,entry,history);
                if(pair){
                    if(mode=="offset"){entry=CoverFrame(100.1,.26);scene.View(entry);}
                    scene.ObserveCover(right,right,entry,history);
                }
                if(mode=="blink")scene.View(CoverFrame(100.2,.26,0,1));
                if(mode=="partial")scene.View(CoverFrame(100.2,.035));
                double end=mode=="gap"?101.8:100.6;
                if(mode!="single")scene.View(CoverFrame(end,.26));
                var clear=CoverFrame(end+.05,0);scene.View(clear);
                var seen=pair?new[]{left,right}:new[]{mode=="blur"?blurred:item};
                scene.Sample(seen,clear.At,history);
                scene.Sample(seen,clear.At.AddMilliseconds(250),history);
                timed+=history.RevealTimings.Count;
                if(!history.Valid()||history.RevealTimings.Count!=(mode=="good"?1:0)||
                    history.Classes.Count!=(mode=="blur"?0:1)||history.Colours.Count!=1)
                    throw new Exception("Süre ve genel sonuç karıştı · "+mode);
            }
            Check(timed==1,"Göz kırpma, gözlem kaybı, kesintili örtü, eş nesneler ve eksik dış hat süre bağlantısını değiştirmiyor");
        }
    }
}
