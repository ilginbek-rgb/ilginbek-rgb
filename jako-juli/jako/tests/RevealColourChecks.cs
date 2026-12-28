using System;
using System.Linq;
using System.Xml.Linq;
using System.IO;

namespace Tunek
{
    public static partial class Checks
    {
        static void RevealColourChecks(string dir){
            RevealOverlapChecks(Path.Combine(dir,"ortak-sure"));
            var bird=Fresh();var learned=bird.Mind.Vision.Continuity;
            var seed=bird.Seed;var decision=bird.Action;var intention=bird.Mind.Intention;
            var items=new[]{CoverItem(41,0,1),CoverItem(41,2,1)};
            var changed=new[]{CoverItem(41,0,0),CoverItem(41,2,0)};
            int[] accurate=new int[5];bool guarded=true,discounted=false;
            // Same class, same location, independent cover episodes.
            for(int mode=0;mode<5;mode++){
                var memory=mode==0?learned:new ObjectContinuity();
                for(int i=0;i<(mode==4?120:64);i++){
                    bool late=i%4>=2,green=mode==3?late:i%2==1;
                    int k=green?1:0;
                    bool hit=mode==1?green:mode==2||mode==3?late:(green==late)^(i>=64);
                    var seen=new[]{hit?items[k]:changed[k]};
                    int start=100+5*i;double length=late?2:.5;
                    var first=CoverFrame(start,.26);var last=CoverFrame(start+length,.26);
                    var clear=CoverFrame(start+length+.1,0);var scene=new CoveredObjects();
                    scene.View(first);scene.ObserveCover(items[k],items[k],first,memory);
                    if(late)scene.View(CoverFrame(start+1,.26));
                    scene.View(last);
                    var expected=scene.HiddenAppearanceForecast(41,last.At);
                    var local=memory.ColourAtCover(41,items[k],items[k]);
                    var conditional=local.Estimate(RevealPrediction.Clock(length));
                    if(i>=56&&i<64||i>=112){
                        bool correct=hit?expected>.8:expected<.2;
                        if(correct&&(mode==2||mode==3?!conditional.HasValue:conditional==expected))accurate[mode]++;
                    }
                    for(int j=0;j<3;j++){
                        scene.View(last);
                        if(expected!=scene.HiddenAppearanceForecast(41,last.At.AddMilliseconds(450)))
                            throw new Exception("Aynı kare tahmini değiştirdi");
                    }
                    scene.View(clear);
                    scene.Sample(seen,clear.At,memory);scene.Sample(seen,clear.At,memory);
                    scene.Sample(seen,clear.At.AddMilliseconds(240),memory);
                    scene.Sample(seen,clear.At.AddMilliseconds(240),memory);
                    var record=memory.RevealTimings.Single();
                    if(!memory.Valid()||!Near(record.Mass,20*(1-Math.Pow(.95,i+1))))
                        throw new Exception("Örtülme sayımı veya renk belleği geçersiz");
                    if(mode==4&&i>=64&&i<80){
                        var group=record.Contexts.Single(c=>c.Channel==local.Channel);
                        if(i==64)guarded=group.Mass>16&&group.Surprise>0;
                        if(i>=68&&group.Mass<6&&!expected.HasValue)discounted=true;
                    }
                }
            }
            var timing=learned.RevealTimings.Single();
            Check(accurate[0]==8&&!timing.Snapshot().Supported&&timing.Contexts.Count==2&&
                timing.Contexts.All(c=>Near(c.Mass,20*(1-Math.Pow(.95,32))))&&
                Near(timing.Contexts.Sum(c=>c.Recent),timing.Mass),
                "Aynı sınıfta iki renge göre ters süre ilişkileri öğreniliyor, bir örtü bir gözlem sayılıyor");
            Check(accurate[1]==8&&accurate[2]==8&&accurate[3]==8,
                "Rengin ve sürenin ayrı etkileri ayrışıyor, renkler yalnız farklı sürelerde görüldüğünde ortak tahmin korunuyor");
            Check(guarded&&discounted&&accurate[4]==16,
                "Tek aykırı sonuç geçmişi silmiyor, süren değişimden sonra iki renk için de yeni yön öğrenilebiliyor");
            var store=new Store(dir);store.Save(bird);var copy=Store.Read(store.FileName).Mind.Vision.Continuity;
            var xml=XDocument.Load(store.FileName);var node=xml.Descendants("Contexts").Single(n=>n.Elements("RevealColour").Any());
            Check(copy.Valid()&&copy.ColourAtCover(41,items[0],items[0]).Estimate(RevealPrediction.Clock(.5))>.8&&
                !node.DescendantsAndSelf().Attributes().Any(v=>new[]{"Bounds","Contour","Attributes","Before","After"}.Contains(v.Name.LocalName)),
                "Örtü öncesi renk ve süre ilişkisi sayısal özetlerle geri geliyor");
            node.Remove();string path=Path.Combine(dir,"onceki.xml");xml.Save(path);
            var legacy=Store.Read(path).Mind.Vision.Continuity;
            Check(legacy.Valid()&&Near(legacy.Predict(41),learned.Predict(41))&&
                !legacy.ColourAtCover(41,items[0],items[0]).Estimate(RevealPrediction.Clock(.5)).HasValue,
                "Eski süre toplamlarına geçmişte ölçülmemiş renk farkı atanmıyor");
            var groups=copy.RevealTimings.Single().Contexts;
            int original=groups[0].Channel;groups[0].Channel=groups[1].Channel;
            bool bad=!copy.Valid();groups[0].Channel=original;
            double recent=groups[0].Recent;groups[0].Recent=groups[0].Mass+1;
            bad&=!copy.Valid();groups[0].Recent=recent;groups[0].Level.Advantage=double.NaN;
            Check(bad&&!copy.Valid(),"Yinelenen renk, kanıtı aşan ağırlık ve geçersiz tahmin puanı reddediliyor");

            var cam=bird.Attention.Language;var key=items[0];
            var before=timing.Contexts.Single(c=>c.Channel==ColourPrediction.Region(key.Attributes));
            double priorMass=before.Mass;
            Action<double,double> view=(seconds,radius)=>{
                At(bird,seconds);cam.RestrictSight(CoverFrame(seconds,radius),bird);
            };
            view(800,0);CameraView(bird,new[]{key});view(800.6,0);CameraView(bird,new[]{key});
            view(800.8,.035);view(801,.26);view(801.5,.26);
            bool shortMatch=cam.Covered.HiddenAppearanceForecast(41,CameraEpoch.AddSeconds(801.5))>.8;
            view(802,.26);view(803,.26);
            Check(shortMatch&&cam.Covered.HiddenAppearanceForecast(41,CameraEpoch.AddSeconds(803))<.2&&
                cam.VisibleKinds(bird.ObservationTime).Length==0&&before.Mass==priorMass&&
                seed==bird.Seed&&decision==bird.Action&&intention==bird.Mind.Intention,
                "Kamera yolunda koşullu bellek değişiyor, görünür nesne, yeni karşılaşma veya eylem oluşmuyor");
            view(803.1,0);CameraView(bird,new[]{changed[0]});CameraView(bird,new[]{changed[0]});
            bool pending=before.Mass==priorMass;
            view(803.4,0);CameraView(bird,new[]{changed[0]});CameraView(bird,new[]{changed[0]});
            Check(pending&&Near(before.Mass,.95*priorMass+1)&&learned.Valid(),
                "İki bağımsız dönüş ölçümü tek bir renk ve süre karşılaştırmasını tamamlıyor");
            var frozen=new CoveredObjects();var firstFrame=CoverFrame(900,.26);var lastFrame=CoverFrame(900.5,.26);
            frozen.View(firstFrame);frozen.ObserveCover(key,key,firstFrame,learned);
            timing.Contexts.Clear();frozen.View(lastFrame);
            Check(frozen.HiddenAppearanceForecast(41,lastFrame.At)>.8&&
                !frozen.HiddenAppearanceForecast(41,lastFrame.At.AddSeconds(2)).HasValue,
                "Örtüden sonraki bellek değişikliği tahmini yenilemiyor, bayat görüntü gösterilmiyor");
            var low=CoverItem(41,4,1);var different=CoverItem(41,3,1);
            Check(learned.ColourAtCover(41,key,different).Channel==0&&learned.ColourAtCover(41,low,low).Channel==0,
                "Örtü öncesi tutarsız veya renksiz iki görünüm özel bir renk bağını başlatmıyor");
        }
    }
}
