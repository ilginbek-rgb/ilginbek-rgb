using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static SpatialFrame CoverFrame(double when,double radius,int yaw=0,double closure=0){
            var stamp=CameraEpoch.AddSeconds(when);
            var cam=new RetinalField(144,96,RetinalAim.Centre,stamp);
            return new SpatialRetina(EyeSample(yaw,0,closure),stamp).Observe(cam,radius==0?null:EyeBlock(stamp,radius,3),null,null);
        }
        static RoomItem CoverItem(int kind,int hue,int shape,int x=50){
            var item=Cutout(kind,hue,shape);item.Bounds=new Rectangle(x,30,44,38);return item;
        }
        static void CoverMemoryChecks(string dir){
            ReappearanceChecks(Path.Combine(dir,"donus-olasiligi"));
            RevealTimingChecks(Path.Combine(dir,"ortulme-suresi"));
            RevealColourChecks(Path.Combine(dir,"ortulme-rengi"));
            RevealPlaceChecks();
            DelayedRoomEvidence();
            ChangedRoomGrid();
            CoverFootprintChecks();
            BlinkCoverMemoryChecks();
            IndependentReturnChannels();
            PartialReturnClocks();
            ReturnSightContinuity();
            InterruptedReturnDetails();
            SharedPartialReturns();
            DeferredReturnAppearance();
            AmbiguousCoverLocations();
            ReturnMatchAgreement();
            ReturnSequenceAgreement();
            ReturnHueAcrossExposure();
            IndependentCoverOnset();
            CoverLocationEvidence();
            GroupedReturnChecks();
            GroupedCoverOnset();
            MergedReturnChecks();
            UnequalCoverReturns();
            NewNeighbourChecks();
            LateMergedReturns();
            SeparateCoverLocations();
            OverlappingCoverOrigins();
            SharedAreaEncounter();
            ReturnExtentAgreement();
            ReturnAreaResolution();
            ReturnSizeClocks();
            ProjectedReturnSize();
            SharedReturnSize();
            SharedAppearanceEncounter();
            ApparentAreaReturn(Path.Combine(dir,"gorunur-alan"));
            AreaScaleChecks(Path.Combine(dir,"alan-olcegi"));
            AreaForecastReading();
            AreaDirectionChecks(Path.Combine(dir,"alan-yonu"));
            ColourReturnChecks(Path.Combine(dir,"renk"));
            SupportRecallChecks(Path.Combine(dir,"dal-bellegi"));
            OutlineReturnChecks(Path.Combine(dir,"dis-hat"));
            var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Vision.Continuity;
            var original=CoverItem(41,0,1);var changed=CoverItem(41,1,1);
            var other=CoverItem(55,0,1,99);var ambiguous=CoverItem(67,1,2);
            var act=b.Action;var intention=b.Mind.Intention;var motif=b.VocalMotif;
            double start=100;
            Action<double,double,int> look=(at,radius,yaw)=>{
                At(b,start+at);var seed=b.Seed;
                scene.RestrictSight(CoverFrame(start+at,radius,yaw),b);
                if(seed!=b.Seed)throw new Exception("Örtülme gözlemi karar üretecini ilerletti");
            };
            foreach(string mode in new[]{"match","substitution","decoy","two targets","empty","eyes away","gap","reset","brief cover","unreadable","slow camera","new outline","same appearance","paused","stale view"}){
                scene.NewCameraSeries(b.ObservationTime);
                var previous=memory.Classes.SingleOrDefault();
                double count=previous==null?0:previous.Evidence;
                double hits=previous==null?0:previous.Matches;
                double error=previous==null?0:previous.Loss;
                double forecast=memory.Predict(41);
                look(0,0,0);CameraView(b,new[]{original});look(.6,0,0);CameraView(b,new[]{original});
                if(!scene.VisibleKinds(b.ObservationTime).Contains(41))throw new Exception("İlk nesne görüşte bulunamadı");
                look(.8,.035,0);
                if(mode!="brief cover")look(1,.14,0);
                if(scene.VisibleKinds(b.ObservationTime).Length!=0||
                    scene.Covered.Hidden(CameraEpoch.AddSeconds(start+1)).Length!=(mode=="brief cover"?0:1))
                    throw new Exception("Örtülen görüntü ile bellek karıştı · "+mode);
                // Render frames alone and the sight of an unrelated region cannot score the hidden item.
                for(int i=1;i<=6;i++)look(1+i*.08,mode=="brief cover"?.035:.14,0);
                CameraView(b,new[]{other});
                if(mode=="eyes away")look(1.6,0,140);
                if(mode=="reset")scene.NewCameraSeries(b.ObservationTime);
                if(mode=="paused"){b.Paused=true;look(1.7,.14,0);b.Paused=false;}
                double reveal=mode=="gap"?6:2;
                look(reveal,0,0);
                RoomItem[] shown=mode=="substitution"?new[]{changed}:mode=="decoy"?new[]{other}:
                    mode=="two targets"?new[]{original,ambiguous}:mode=="empty"?new RoomItem[0]:new[]{original};
                if(mode=="unreadable"){var blur=CoverItem(41,0,1);blur.Contour=null;shown=new[]{blur};}
                if(mode=="new outline")shown=new[]{CoverItem(41,0,3)};
                if(mode=="same appearance")shown=new[]{CoverItem(55,0,1)};
                if(mode=="slow camera"){
                    At(b,start+reveal+.10);CameraView(b,new[]{changed},.45);
                    At(b,start+reveal+.20);CameraView(b,new[]{changed},.45);
                }
                for(int i=1;i<=3;i++){
                    if(mode=="stale view")At(b,start+reveal+.85+i*.35);
                    else look(reveal+i*.35,0,0);
                    CameraView(b,shown);CameraView(b,shown);
                }
                bool scored=mode=="match"||mode=="substitution"||mode=="slow camera"||mode=="same appearance"||mode=="new outline";
                bool match=scored&&mode!="substitution"&&mode!="new outline";
                var record=memory.Classes.Single();
                double loss=(match?1:0)-forecast;
                if(!Near(record.Evidence,scored?.95*count+1:count)||
                    !Near(record.Matches,scored?.95*hits+(match?1:0):hits)||
                    !Near(record.Loss,scored?.95*error+loss*loss:error))
                    throw new Exception("Beklenti önceki görüntüden sınanmadı · "+mode);
                start+=40;
            }
            Check(act==b.Action&&intention==b.Mind.Intention&&b.VocalMotif==motif&&
                memory.Classes.Count==1&&memory.Classes[0].Evidence>4.5,
                "Örtülü nesne 15 koşulda sınandı, üç görsel eşleşme ve iki ikame alıcı belleğe işlendi");
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            var xml=XDocument.Load(store.FileName);var node=xml.Descendants("Continuity").Single();
            Check(Near(copy.Mind.Vision.Continuity.Predict(41),memory.Predict(41))&&
                !node.Descendants().Attributes().Any(a=>new[]{"Bounds","Contour","Attributes","Before","After"}.Contains(a.Name.LocalName))&&
                copy.Attention.Language.Covered.Hidden(CameraEpoch.AddSeconds(start)).Length==0,
                "Kayda yalnız gerçekleşen sonuç ve tahmin hatası gider, etkin örtülme izi oturuma aittir");
            node.Remove();xml.Save(store.FileName);
            Check(Store.Read(store.FileName).Mind.Vision.Continuity.Classes.Count==0,"Önceki kayda geçmişte yaşanmamış örtülme sınaması eklenmez");
            memory.Classes[0].Loss=Double.NaN;
            Check(!memory.Valid(),"Geçersiz yeniden görünme istatistiği reddedilir");
        }
        static void CoverFootprintChecks(){
            int paths=0;
            var item=CoverItem(41,0,1);item.Bounds=new Rectangle(56,32,32,32);
            foreach(int yaw in new[]{-10,0,10})
            foreach(string mode in new[]{"sparse","holes","just below","exact","unknown","missing depth"}){
                var frame=CoverFrame(200,0,yaw);var eyes=frame.Eyes;
                Func<double,double,int> project=(x,y)=>{
                    var ray=new System.Windows.Media.Media3D.Vector3D((72-x)*1.82/144,(48-y)*1.82/144,1);
                    double z=System.Windows.Media.Media3D.Vector3D.DotProduct(ray,eyes.Forward);
                    int u=(int)(SpatialFrame.W*.5+SpatialRetina.Focal*System.Windows.Media.Media3D.Vector3D.DotProduct(ray,eyes.Right)/z);
                    int v=(int)(SpatialFrame.H*.5-SpatialRetina.Focal*System.Windows.Media.Media3D.Vector3D.DotProduct(ray,eyes.Up)/z);
                    return v*SpatialFrame.W+u;
                };
                var cells=Enumerable.Range(0,1024).Select(k=>project(56+k%32+.5,32+k/32+.5)).ToArray();
                if(cells.Distinct().Count()!=1024)throw new Exception("Test kutusu bağımsız piksel sayımına uygun değil");
                var lattice=(from i in Enumerable.Range(1,7) from j in Enumerable.Range(1,7)
                             select project(56+i*4,32+j*4)).ToArray();
                var blocked=mode=="sparse"?lattice:mode=="holes"?cells.Except(lattice).ToArray():
                    cells.Take(mode=="just below"?767:768).ToArray();
                foreach(int pixel in blocked){frame.Source[pixel]=3;frame.Distance[pixel]=.5f;}
                frame.Pixels[7]-=blocked.Length;frame.Pixels[3]+=blocked.Length;
                if(mode=="unknown")frame.Source[blocked[0]]=0;
                if(mode=="missing depth")frame.Distance[blocked[0]]=float.NaN;
                var coverage=EyeRoom.Region(frame,item.Bounds,true);
                var expected=mode=="holes"||mode=="exact"?EyeRoom.Coverage.Covered:
                    mode=="unknown"||mode=="missing depth"?EyeRoom.Coverage.Unknown:EyeRoom.Coverage.Partial;
                var traces=new CoveredObjects();var memory=new ObjectContinuity();traces.View(frame);
                traces.Start(item,item,frame,coverage,memory);
                foreach(double t in new[]{201.0,201.4}){
                    var reveal=CoverFrame(t,0,yaw);traces.View(reveal);traces.Sample(new[]{item},reveal.At,memory);
                }
                if(coverage!=expected||memory.Classes.Count!=(expected==EyeRoom.Coverage.Covered?1:0))
                    throw new Exception("Örtülen alanın oranı dönüş belleğiyle uyuşmuyor · "+yaw+" / "+mode);
                paths++;
            }
            Check(paths==18,"18 sahnede seyrek benekler, delikli örtü, ölçüm sınırı ve eksik derinlik nesnenin gerçek görüş alanından ayrılıyor");
        }
        static void ChangedRoomGrid(){
            foreach(string mode in new[]{"width","height","unchanged"}){
                var bird=Fresh();var scene=bird.Attention.Language;bird.Attention.Recall.Enabled=true;
                var items=new[]{CoverItem(41,0,1)};
                Action<double,int,int> view=(seconds,w,h)=>{
                    At(bird,seconds);var time=CameraEpoch.AddSeconds(seconds);
                    var frame=new SpatialRetina(EyeSample(0),time).Observe(new RetinalField(w,h,RetinalAim.Centre,time),null,null,null);
                    scene.RestrictSight(frame,bird);
                };
                view(100,144,96);CameraView(bird,items,0,TimeSpan.FromSeconds(11));
                view(101.25,144,96);CameraView(bird,items,0,TimeSpan.FromSeconds(12));
                var onset=scene.Begin(bird,"örnek");
                if(onset.Camera==null||!onset.RecallEligible||scene.VisibleKinds(101.25).Length!=1)
                    throw new Exception("Testin ilk kamera gözlemi kurulamadı");
                int series=scene.CameraSeries;var old=scene.LastObjectFrame;
                int width=mode=="width"?192:144,height=mode=="height"?128:96;
                view(102,width,height);bool change=mode!="unchanged";
                bool boundary=scene.VisibleKinds(102).Length==(change?0:1)&&scene.CameraSeries==series+(change?1:0)&&
                    onset.Camera.Frozen==change&&(onset.Camera.Scene==null)==change&&onset.RecallEligible;
                At(bird,102.2);CameraView(bird,items,.5,TimeSpan.FromSeconds(13));
                bool oldFrameAccepted=scene.LastObjectFrame>old;
                view(102.5,width,height);CameraView(bird,items,0,TimeSpan.FromSeconds(12));
                bool duplicateRejected=change?scene.LastObjectFrame==old:scene.LastObjectFrame==CameraEpoch.AddSeconds(101.7);
                view(103,width,height);CameraView(bird,items,0,TimeSpan.FromSeconds(14));
                bool confirmed=scene.VisibleKinds(103).Length==1;
                view(104,width,height);CameraView(bird,items,0,TimeSpan.FromSeconds(15));
                Check(boundary&&oldFrameAccepted!=change&&duplicateRejected&&confirmed!=change&&
                    scene.VisibleKinds(104).SequenceEqual(new[]{41})&&bird.Mind.Vision.Encounters[41]==1,
                    "Kamera ölçüleri değişince eski konum ve yarım görsel karşılaştırma bırakılıyor, ses ve tekrar belleği korunuyor · "+mode);
            }
        }
        static RoomItem AreaPatch(int size){
            using(var image=new Bitmap(144,96)){
                var box=new Rectangle(72-size/2,48-size/2,size,size);
                using(var draw=Graphics.FromImage(image)){
                    draw.Clear(Color.WhiteSmoke);draw.FillRectangle(Brushes.ForestGreen,box);
                }
                return RoomItem.MeasureBox(image,box,41,true);
            }
        }
        static void ApparentAreaReturn(string directory){
            var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
            var small=AreaPatch(32);var large=AreaPatch(40);
            using(var image=new Bitmap(144,96)){
                var edge=RoomItem.MeasureBox(image,new Rectangle(0,32,32,32),41,true);
                Check(!edge.AgreedArea(small).HasValue&&!small.AgreedArea(edge).HasValue,
                    "Kırpılmış kutudan tam görünür alan ölçüsü üretilmiyor");
            }
            double change=(1600.0-1024)/(1600+1024),mass=0,sum=0,loss=0;
            if(memory.PredictAreaChange(41).HasValue)throw new Exception("Görünür alan için geçmiş uyduruldu");
            foreach(string mode in new[]{"larger","smaller","same","unstable before","unstable return"}){
                double start=bird.ObservationTime+8;
                var before=mode=="smaller"?large:small;var after=mode=="larger"?large:small;
                Action<double,double> look=(at,r)=>{At(bird,start+at);scene.RestrictSight(CoverFrame(start+at,r),bird);};
                scene.NewCameraSeries(bird.ObservationTime);
                look(0,0);CameraView(bird,new[]{mode=="unstable before"?large:before});
                look(1.25,0);CameraView(bird,new[]{before});look(1.5,.14);look(2.2,.14);
                look(2.6,0);look(3,0);CameraView(bird,new[]{after});look(4.25,0);
                CameraView(bird,new[]{mode=="unstable return"?large:after});CameraView(bird,new[]{after});
                if(mode=="larger"||mode=="smaller"||mode=="same"){
                    double target=mode=="larger"?change:mode=="smaller"?-change:0;
                    double error=target-sum/(1+mass);
                    mass=.95*mass+1;sum=.95*sum+target;loss=.95*loss+error*error;
                }
                var entry=memory.Areas.Single();
                Check(Math.Abs(entry.Change-sum)<1e-6&&Near(entry.Evidence,mass)&&Math.Abs(entry.Loss-loss)<1e-6,
                    "Örtüden sonraki görünür alan farkı önceki tahminle karşılaştırılıyor · "+mode);
            }
            var store=new Store(directory);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Vision.Continuity;
            var xml=XDocument.Load(store.FileName);xml.Descendants("Areas").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Vision.Continuity;
            Check(copy.Valid()&&copy.PredictAreaChange(41)==memory.PredictAreaChange(41)&&
                !legacy.PredictAreaChange(41).HasValue&&legacy.Classes.Count==1,
                "Alan beklentisi yeniden açılışta korunuyor, eski kayda ek deneyim yazılmıyor");
            copy.Areas[0].Change=double.NaN;
            Check(!copy.Valid(),"Geçersiz alan tahmini kayıttan kabul edilmiyor");
        }
        static void AreaForecastReading(){
            var before=AreaPatch(32);
            foreach(string mode in new[]{"larger","smaller","alternating","unchanged"}){
                var memory=new ObjectContinuity();var trace=new CoveredObjects();
                for(int i=0;i<24;i++){
                    double target=mode=="unchanged"?0:mode=="smaller"||mode=="alternating"&&i%2==1?-.22:.22;
                    memory.ScoreArea(41,target,memory.PredictAreaChange(41));
                }
                var frame=CoverFrame(500,.14);trace.View(frame);
                trace.Start(before,before,frame,EyeRoom.Region(frame,before.Bounds,true),memory);
                var estimate=trace.HiddenAreaForecast(41,frame.At);
                bool consistent=mode=="larger"||mode=="smaller";
                Check(memory.Valid()&&estimate.HasValue==consistent&&(!consistent||Math.Sign(estimate.Value)==(mode=="larger"?1:-1)),
                    "Örtülü alana ilişkin yön beklentisi önceki bağımsız tahminlerden geliyor · "+mode);
                for(int i=0;i<24;i++)memory.ScoreArea(41,-.22,memory.PredictAreaChange(41));
                if(trace.HiddenAreaForecast(41,frame.At)!=estimate||trace.HiddenAreaForecast(41,frame.At.AddSeconds(2)).HasValue)
                    throw new Exception("Sabitlenmiş görünür alan beklentisi değişti");
                var revealed=CoverFrame(500.3,0);trace.View(revealed);
                if(trace.HiddenAreaForecast(41,revealed.At).HasValue)throw new Exception("Örtü kalktıktan sonra eski öngörü gösterildi");
            }
        }
        static void AreaDirectionChecks(string directory){
            var bird=Fresh();var memory=bird.Mind.Vision.Continuity;
            for(int i=0;i<36;i++)memory.ScoreArea(41,.22,memory.PredictAreaChange(41));
            var record=memory.Areas.Single();
            var store=new Store(directory);store.Save(bird);
            Check(record.Supported&&record.Smaller==null&&Store.Read(store.FileName).Mind.Vision.Continuity.Areas.Single().Supported,
                "Büyüme beklentisinin bağımsız doğrulamaları kayıtla açılıyor");
            var legacy=XDocument.Load(store.FileName);legacy.Descendants("Larger").Remove();legacy.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Vision.Continuity.Areas.Single();
            Check(old.Useful&&!old.Supported&&old.Forecast==record.Forecast&&old.Checks==record.Checks,
                "Eski toplu tahmin başarısı geriye dönük büyüme veya küçülme başarısına dönüştürülmüyor");
            int steps=0;
            while(record.Forecast>0&&steps++<64)memory.ScoreArea(41,-.22,memory.PredictAreaChange(41));
            Check(record.Forecast<0&&record.Smaller==null&&!record.Supported,
                "Beklenti tersine döndüğü anda yeni yön henüz doğrulanmış sayılmıyor");
            for(int i=0;i<64;i++)memory.ScoreArea(41,-.22,memory.PredictAreaChange(41));
            Check(record.Forecast<0&&record.Supported&&record.Smaller.Checks>record.Larger.Checks&&memory.Valid(),
                "Sonraki bağımsız ölçümler küçülme beklentisini doğrularken önceki yönün kanıtı azalıyor");
            double up=record.Larger.Checks,down=record.Smaller.Checks;
            memory.ScoreArea(41,-.22,.16);
            Check(Near(record.Larger.Checks,.95*up+1)&&Near(record.Smaller.Checks,.95*down),
                "Geç ulaşan sonuç, örtü gelirken yapılmış tahminin yönüne yazılıyor");
            record.Smaller.Checks=record.Checks+1;
            Check(!memory.Valid(),"Toplam sınama sayısını aşan yön kanıtı reddediliyor");
        }
        static void GroupedReturnChecks(){
            using(var image=new Bitmap(144,96)){
                var place=new Rectangle(50,30,44,38);var elsewhere=new Rectangle(102,30,30,38);
                using(var draw=Graphics.FromImage(image)){
                    draw.Clear(Color.WhiteSmoke);draw.FillRectangle(Brushes.ForestGreen,place);
                    draw.FillRectangle(Brushes.RoyalBlue,elsewhere);
                }
                var before=RoomItem.MeasureBox(image,place,41,true);
                var third=RoomItem.MeasureBox(image,new Rectangle(61,30,44,38),22,true);
                foreach(string mode in new[]{"first","partner","third first","third last","both in place"}){
                    var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
                    Action<double,double> look=(at,r)=>{At(bird,at);scene.RestrictSight(CoverFrame(at,r),bird);};
                    look(100,0);CameraView(bird,new[]{before});look(101.25,0);CameraView(bird,new[]{before});
                    look(101.5,.14);look(102.2,.14);look(102.6,0);
                    for(int i=0;i<2;i++){
                        var a=new BirdDetector.Proposal{Class=41,Bounds=mode=="both in place"?new Rectangle(50,30,21,38):place};
                        var b=new BirdDetector.Proposal{Class=41,Bounds=mode=="both in place"?new Rectangle(73,30,21,38):elsewhere};
                        bool nearFirst=(mode=="first")==(i==0);
                        var group=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(nearFirst?new[]{a,b}:new[]{b,a}));
                        if(group.Twins==null)throw new Exception("Test çifti algılayıcıdan ayrı gelmedi");
                        var visible=mode=="third first"?new[]{third,group}:mode=="third last"?new[]{group,third}:new[]{group};
                        look(103+i*1.25,0);CameraView(bird,visible);
                    }
                    bool one=mode=="first"||mode=="partner";
                    Check(memory.Colours.Count==(one?1:0)&&memory.Colours.All(e=>e.Matches==1&&e.Evidence==1)&&
                        memory.Classes.Count==(one?1:0)&&memory.Classes.All(e=>e.Matches==1)&&memory.Areas.Count==(one?1:0),
                        "Örtüden çıkan görünüm için çiftin her üyesinin kendi konumu ve rengi değerlendiriliyor · "+mode);
                }
            }
        }
        static void GroupedCoverOnset(){
            using(var image=new Bitmap(144,96)){
                var middle=new Rectangle(50,30,44,38);var far=new Rectangle(102,30,30,38);
                var a=new BirdDetector.Proposal{Class=41,Bounds=middle};var b=new BirdDetector.Proposal{Class=41,Bounds=far};
                using(var draw=Graphics.FromImage(image)){
                    draw.Clear(Color.WhiteSmoke);draw.FillRectangle(Brushes.ForestGreen,middle);draw.FillRectangle(Brushes.RoyalBlue,far);
                }
                var first=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(new[]{a,b}));
                var second=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(new[]{b,a}));
                var central=RoomItem.MeasureBox(image,middle,41,true);
                foreach(var group in new[]{first,second}){
                    var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision;
                    foreach(double at in new[]{100.0,101.25}){
                        At(bird,at);scene.RestrictSight(CoverFrame(at,0),bird);CameraView(bird,new[]{group});
                    }
                    var stamp=scene.LastObjectFrame;double encounters=memory.Encounters[41];
                    var codeMass=bird.Mind.Language.VisualCodes.Colours.Sum(c=>c.Visits);
                    var exposed=group.Twins.Single(t=>t.Bounds==far);
                    bool held=true;
                    foreach(double at in new[]{101.5,102.0,103.75}){
                        var frame=CoverFrame(at,.14);At(bird,at);scene.RestrictSight(frame,bird);
                        var word=scene.Begin(bird,"örnek");
                        held&=EyeRoom.VisiblePart(frame,group)==exposed&&scene.VisibleKinds(at).SequenceEqual(new[]{41})&&
                            scene.Covered.Hidden(frame.At).Contains(41)&&word.Comparison==null&&word.Example==null&&word.Field==null;
                    }
                    At(bird,104.26);scene.RestrictSight(CoverFrame(104.26,.14),bird);
                    Check(held&&scene.VisibleKinds(104.26).Length==0&&scene.LastObjectFrame==stamp&&
                        memory.Encounters[41]==encounters&&bird.Mind.Language.VisualCodes.Colours.Sum(c=>c.Visits)==codeMass,
                        "Eşi örtülen nesne kendi konumunda görünür kalıyor, yeni kamera örneği gelmedikçe bellek veya görüş süresi artmıyor");
                }
                foreach(string mode in new[]{"near first","near second","offsite earlier","look away","only partial"}){
                    var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
                    Action<double,double,int> look=(at,r,yaw)=>{At(bird,at);scene.RestrictSight(CoverFrame(at,r,yaw),bird);};
                    look(100,0,0);
                    CameraView(bird,new[]{mode=="offsite earlier"?RoomItem.MeasureBox(image,far,41,true):mode=="near second"?second:first});
                    look(101.25,0,0);CameraView(bird,new[]{mode=="near second"?first:second});
                    look(101.5,mode=="only partial"?.035:.14,mode=="look away"?140:0);
                    bool hidden=scene.Covered.Hidden(CameraEpoch.AddSeconds(101.5)).Contains(41);
                    look(102,0,0);CameraView(bird,new[]{central});look(103.25,0,0);CameraView(bird,new[]{central});
                    bool expected=mode=="near first"||mode=="near second";
                    Check(hidden==expected&&memory.Colours.Count==(expected?1:0)&&memory.Colours.All(e=>e.Matches==1&&e.Evidence==1)&&
                        memory.Classes.Count==(expected?1:0),"Çiftin yalnız örtü arkasına giren doğrulanmış üyesi hatırlanıyor · "+mode);
                }
                a.Bounds=new Rectangle(44,34,26,28);b.Bounds=new Rectangle(78,34,26,28);
                using(var draw=Graphics.FromImage(image)){
                    draw.Clear(Color.WhiteSmoke);draw.FillRectangle(Brushes.ForestGreen,a.Bounds);draw.FillRectangle(Brushes.RoyalBlue,b.Bounds);
                }
                var pair=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(new[]{a,b}));
                var covered=new CoveredObjects();var learned=new ObjectContinuity();
                for(int i=0;i<24;i++)learned.ScoreArea(41,.22,learned.PredictAreaChange(41));
                var cover=CoverFrame(200,.26);covered.View(cover);covered.ObserveCover(pair,pair,cover,learned);
                bool ambiguous=learned.Areas.Single().Supported&&!covered.HiddenAreaForecast(41,cover.At).HasValue;
                using(var draw=Graphics.FromImage(image))draw.FillRectangle(Brushes.DarkOrange,b.Bounds);
                var returned=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(new[]{b,a}));
                foreach(double t in new[]{201.0,201.4,201.8}){
                    var frame=CoverFrame(t,0);covered.View(frame);covered.Sample(new[]{returned},frame.At,learned);
                }
                var colour=learned.Colours.Single();
                Check(ambiguous&&Near(colour.Evidence,1)&&Near(colour.Matches,.5)&&Near(colour.Loss,.25),
                    "Aynı sınıftaki iki ayrı örtülme kendi yerinde karşılaştırılıyor, panel sınıfa tek bir gizli değişim atamıyor");
            }
        }
        static void MergedReturnChecks(){
            var left=CoverItem(40,0,1);var right=CoverItem(41,1,1);var near=CoverItem(42,2,1);
            left.Bounds=new Rectangle(50,40,22,22);right.Bounds=new Rectangle(74,40,22,22);
            near.Bounds=new Rectangle(61,14,22,22);
            var merged=CoverItem(40,0,1);merged.Bounds=Rectangle.Union(left.Bounds,right.Bounds);
            int paths=0;
            foreach(bool reverse in new[]{false,true})foreach(int mergeAt in new[]{-1,0,1,2}){
                var traces=new CoveredObjects();var memory=new ObjectContinuity();
                var cover=CoverFrame(200,.26);traces.View(cover);
                var origins=reverse?new[]{right,near,left}:new[]{left,near,right};
                foreach(var item in origins)traces.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),memory);
                if(traces.Hidden(cover.At).Length!=3)throw new Exception("Test örtüsü üç nesneyi kaplamadı");
                int sample=0;
                foreach(double t in new[]{201.0,201.1,201.4}){
                    var frame=CoverFrame(t,0);traces.View(frame);
                    var visible=mergeAt==sample++?new[]{merged,near}:origins;
                    traces.Sample(visible,frame.At,memory);
                }
                var expected=mergeAt<0?new[]{40,41,42}:new[]{42};
                foreach(var channel in new[]{memory.Classes,memory.Colours,memory.Outlines}){
                    if(!channel.Select(e=>e.Kind).OrderBy(k=>k).SequenceEqual(expected)||channel.Any(e=>!Near(e.Evidence,1)||!Near(e.Matches,1)))
                        throw new Exception("Tek görünüm iki örtülü nesnenin dönüşüne bağlandı · "+mergeAt);
                }
                if(!memory.Areas.Select(e=>e.Kind).OrderBy(k=>k).SequenceEqual(expected))throw new Exception("Birleşik alan nesneye aktarıldı");
                paths++;
            }
            Check(paths==8,"Sekiz örtülme dizisinde iki nesneyi birden kaplayan tek görünüm ayrı dönüşler sayılmıyor, üçüncü nesne doğrulanıyor");
        }
        static void UnequalCoverReturns(){
            var cover=CoverFrame(200,.34);var full=CoverFrame(200.3,.34);
            var frames=new[]{CoverFrame(200.55,0),CoverFrame(200.83,0),CoverFrame(201.11,0)};
            int cases=0,pairs=0;
            using(var image=new Bitmap(144,96))
            foreach(bool vertical in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(int side in new[]{16,18,22})foreach(int gap in new[]{-3,-1,0,3}){
                int start=-(28+gap+side)/2;
                Func<int,int,Rectangle> box=(at,width)=>vertical?
                    new Rectangle(60,48+at,24,width):new Rectangle(72+at,36,width,24);
                var a=box(start,28);var b=box(start+28+gap,side);
                var union=Rectangle.Union(a,b);var edge=box(start,28+Math.Max(0,gap)+6);
                using(var draw=Graphics.FromImage(image)){
                    draw.Clear(Color.WhiteSmoke);draw.FillRectangle(Brushes.ForestGreen,a);
                    draw.FillRectangle(Brushes.RoyalBlue,b);
                }
                var large=RoomItem.MeasureBox(image,a,40,true);var small=RoomItem.MeasureBox(image,b,41,true);
                var whole=RoomItem.MeasureBox(image,union,40,true);var touch=RoomItem.MeasureBox(image,edge,40,true);
                RoomItem group=null;
                // The detector only forms same-class pairs from disjoint boxes.
                if(gap>=0){
                    var first=new BirdDetector.Proposal{Class=40,Bounds=a};
                    var second=new BirdDetector.Proposal{Class=40,Bounds=b};
                    group=RoomItem.MeasureGroup(image,BirdDetector.RoomGroup(reverse?new[]{second,first}:new[]{first,second}));
                    var member=group.Twins.Single(t=>t.Bounds==a);
                    if(CoveredObjects.PriorMember(group,whole,whole)!=null||CoveredObjects.PriorMember(whole,group,member)!=null||
                        CoveredObjects.PriorMember(group,touch,touch)!=member||CoveredObjects.PriorMember(touch,group,member)!=touch)
                        throw new Exception("Farklı genişlikteki iki üyenin önceki konumu");
                    pairs++;
                }
                var separate=reverse?new[]{small,large}:new[]{large,small};
                var deferred=RoomItem.MeasureBox(image,a,40,false);deferred.AppearanceDeferred=true;
                foreach(string mode in new[]{"merge","late","missing","split","twins","separate","solo","edge"}){
                    if(mode=="twins"&&group==null)continue;
                    var trace=new CoveredObjects();var memory=new ObjectContinuity();
                    var before=mode=="split"||mode=="twins"?new[]{whole}:mode=="solo"?new[]{large}:separate;
                    trace.View(cover);
                    foreach(var item in before)trace.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),memory);
                    trace.View(full);
                    if(trace.Hidden(full.At).Length!=before.Length)throw new Exception("Eksik örtü");
                    foreach(var frame in frames){
                        var after=mode=="twins"?new[]{group}:mode=="edge"?new[]{touch}:
                            mode=="missing"&&frame==frames[0]?new[]{deferred}:
                            mode=="split"||mode=="separate"||mode=="late"&&frame==frames[0]?separate:new[]{whole};
                        trace.View(frame);
                        trace.Sample(after,frame.At,memory);trace.Sample(after,frame.At,memory);
                    }
                    int expected=mode=="separate"?2:mode=="solo"||mode=="edge"?1:0;
                    if(!memory.Valid()||memory.Colours.Count!=expected||memory.Areas.Count!=expected||
                        memory.Colours.Any(p=>p.Evidence!=1)||memory.Areas.Any(p=>p.Evidence!=1)||
                        expected==0&&(memory.Classes.Count+memory.Outlines.Count+memory.RevealTimings.Count>0))
                        throw new Exception("Dönüşte eşit olmayan üyeler · "+mode+" / "+side+" / "+gap);
                    cases++;
                }
            }
            Check(pairs==24,"24 çiftte iki üyeyi kaplayan tek kutu örtülme öncesinde büyük üyeye bağlanmıyor, kenar geçişi korunuyor");
            Check(cases==360,"360 dönüşte birleşme ve bölünme kanıt sayılmıyor, ayrı üyeler ve tek başına genişleyen nesne öğreniliyor");
        }
        // Only the large patch had a pre-cover trace. The smaller patch
        // first appears during the confirmation interval after the reveal.
        static void NewNeighbourChecks(){
            var cover=CoverFrame(200,.32);var full=CoverFrame(200.3,.32);
            var frames=new[]{200.6,200.7,201.0,201.25}.Select(t=>CoverFrame(t,0)).ToArray();
            int uncertain=0,clear=0;
            foreach(bool vertical in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool deferred in new[]{false,true})foreach(bool twins in new[]{false,true})
            foreach(int gap in new[]{-2,0,2})foreach(bool between in new[]{false,true}){
                if(twins&&gap<0)continue;
                int start=-(32+gap+16)/2;
                Func<int,int,Rectangle> box=(pos,length)=>vertical?
                    new Rectangle(60,48+pos,24,length):new Rectangle(72+pos,36,length,24);
                var a=box(start,32);var b=box(start+32+gap,16);var ab=Rectangle.Union(a,b);
                Func<int,Rectangle,bool,RoomItem> build=(id,rect,hidden)=>{
                    var t=CoverItem(id,id==41?1:0,1);t.Bounds=rect;
                    t.VisibleExtent=new SizeF(rect.Width/144f,rect.Height/96f);
                    if(hidden){t.AppearanceDeferred=true;t.Contour=null;t.Attributes=null;}
                    return t;
                };
                var single=build(40,a,false);var entry=build(40,a,deferred);
                var initial=build(40,ab,deferred);var whole=build(40,ab,false);
                foreach(string mode in new[]{"merge","split","edge","separate","solo","remote"}){
                    var other=build(twins?40:41,mode=="remote"?box(start+32+gap+19,16):b,deferred);
                    var after=mode=="edge"?build(40,box(start,32+gap+7),false):whole;
                    var trace=new CoveredObjects();var memory=new ObjectContinuity();trace.View(cover);
                    trace.Start(single,single,cover,EyeRoom.Region(cover,a,true),memory);trace.View(full);
                    if(trace.Hidden(full.At).Length!=1)throw new Exception("Test örtüsü tek izi saklamadı");
                    for(int i=0;i<frames.Length;i++){
                        var frame=frames[i];bool first=i==0;
                        bool pair=mode=="split"?!first:mode!="solo"&&(first||mode=="separate");
                        var main=first?entry:single;
                        var items=reverse?new[]{other,main}:new[]{main,other};
                        if(!pair)items=new[]{mode=="split"?initial:first?entry:after};
                        else if(twins)items=new[]{new RoomItem{Class=40,Twins=items}};
                        if(between&&i==1)items=new[]{single};
                        trace.View(frame);trace.Sample(items,frame.At,memory);
                        trace.Sample(new[]{single,other},frame.At,memory);
                    }
                    bool ambiguous=mode=="merge"||mode=="split";
                    int expected=ambiguous?0:1;
                    if(!memory.Valid()||memory.RevealTimings.Count!=expected||
                        memory.Areas.Count!=(mode=="separate"?1:0)||
                        new[]{memory.Classes,memory.Colours,memory.Outlines}.Any(list=>list.Count!=expected||
                            list.Any(e=>e.Kind!=40||e.Evidence!=1||e.Matches!=1)))
                        throw new Exception("Örtüden sonra ilk kez görülen komşu · "+mode);
                    if(ambiguous)uncertain++;else clear++;
                }
            }
            Check(uncertain==160,"160 dizide dönüş sırasında birleşen veya ayrılan iki kutu tek nesnenin görünüşünü doğrulamıyor");
            Check(clear==320,"320 dizide ayrı kalan nesneler, kenar taşması, uzak komşu ve tek nesnenin büyümesi korunuyor");

            foreach(bool colour in new[]{false,true}){
                var item=CoverItem(40,0,1);item.Bounds=new Rectangle(50,34,32,28);
                var part=CoverItem(40,0,1);part.Bounds=item.Bounds;
                if(colour)part.Contour=null;else part.Attributes=null;
                var neighbour=CoverItem(41,1,1);neighbour.Bounds=new Rectangle(82,34,16,28);
                var combined=CoverItem(40,0,1);combined.Bounds=Rectangle.Union(item.Bounds,neighbour.Bounds);
                var trace=new CoveredObjects();var memory=new ObjectContinuity();trace.View(cover);
                trace.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),memory);trace.View(full);
                foreach(double t in new[]{200.6,200.9,201.2,201.5}){
                    var frame=CoverFrame(t,0);trace.View(frame);
                    trace.Sample(t<201?new[]{part,neighbour}:new[]{combined},frame.At,memory);
                }
                if(!memory.Valid()||memory.Classes.Count!=0||memory.Outlines.Count!=(colour?0:1)||
                    memory.Colours.Count!=(colour?1:0)||memory.Areas.Single().Evidence!=1)
                    throw new Exception("Geç birleşme önceden kesinleşmiş özelliği etkiledi");
            }
            Check(true,"Birleşmeden önce doğrulanan renk, dış hat ve alan kaybolmuyor, eksik özellikler tamamlanmıyor");

            // The same locations occur in both sequences. Only one
            // sequence contains the pair that the later box could cover.
            foreach(bool concurrent in new[]{false,true}){
                var prior=CoverItem(40,0,1);prior.Bounds=new Rectangle(50,34,32,28);
                var shifted=CoverItem(40,0,1);shifted.Bounds=new Rectangle(61,34,32,28);
                var neighbour=CoverItem(41,1,1);neighbour.Bounds=new Rectangle(87,34,16,28);
                var wider=CoverItem(40,0,1);wider.Bounds=new Rectangle(50,34,50,28);
                var trace=new CoveredObjects();var memory=new ObjectContinuity();trace.View(cover);
                trace.Start(prior,prior,cover,EyeRoom.Region(cover,prior.Bounds,true),memory);
                for(int i=0;i<frames.Length;i++){
                    var frame=frames[i];trace.View(frame);
                    var primary=i==0?prior:i==1?shifted:wider;
                    var items=i==(concurrent?0:1)?new[]{primary,neighbour}:new[]{primary};
                    trace.Sample(items,frame.At,memory);
                }
                if(!memory.Valid()||memory.Classes.Count!=(concurrent?0:1))
                    throw new Exception("Ayrı anlardan nesne çifti türetildi");
            }
            Check(true,"Aynı konumlar farklı anlarda görülünce birleşme kanıtı oluşmuyor");
        }
        static void LateMergedReturns(){
            var left=CoverItem(40,0,1);var right=CoverItem(41,1,1);var near=CoverItem(42,2,1);
            left.Bounds=new Rectangle(50,40,22,22);right.Bounds=new Rectangle(74,40,22,22);
            near.Bounds=new Rectangle(61,14,22,22);
            var moved=CoverItem(40,0,1);moved.Bounds=new Rectangle(57,40,22,22);
            var close=CoverItem(40,0,1);close.Bounds=new Rectangle(58,40,22,22);
            var cover=CoverFrame(200.6,.29);var full=CoverFrame(201,.29);
            var prior=new[]{CoverFrame(200,0),CoverFrame(200.3,0)};
            var clear=Enumerable.Range(0,5).Select(i=>CoverFrame(201.25+.28*i,0)).ToArray();
            int cases=0;
            foreach(string mode in new[]{"absent","resolved","shift","drop","overlap"})
            foreach(bool changed in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool merged in new[]{false,true})foreach(string first in new[]{"outline","hue","deferred"}){
                bool shifted=mode=="shift"||mode=="drop"||mode=="overlap";
                var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
                var action=bird.Action;var goal=bird.Target;var intention=bird.Mind.Intention;
                var origins=reverse?new[]{right,near,left}:new[]{left,near,right};
                foreach(var frame in prior){
                    At(bird,(frame.At-CameraEpoch).TotalSeconds);scene.RestrictSight(frame,bird);CameraView(bird,origins);
                }
                At(bird,200.6);scene.RestrictSight(cover,bird);At(bird,201);scene.RestrictSight(full,bird);
                if(scene.Covered.Hidden(full.At).Length!=3)throw new Exception("Test örtüsü yetersiz");
                // The first two readings supply at most one appearance channel.
                var partial=CoverItem(41,changed?2:1,1);
                partial.Bounds=mode=="overlap"?new Rectangle(66,40,22,22):right.Bounds;
                if(first!="outline")partial.Contour=null;
                if(first!="hue")partial.Attributes=null;
                partial.AppearanceDeferred=first=="deferred";
                var after=CoverItem(41,changed?2:1,1);
                after.Bounds=!merged?partial.Bounds:shifted&&mode!="overlap"?new Rectangle(60,40,32,22):
                    Rectangle.Union(left.Bounds,right.Bounds);
                for(int i=0;i<clear.Length;i++){
                    var frame=clear[i];double at=(frame.At-CameraEpoch).TotalSeconds;
                    At(bird,at);scene.RestrictSight(frame,bird);
                    var items=new System.Collections.Generic.List<RoomItem>{near,i<2?partial:after};
                    if(i<(mode=="absent"?0:mode=="drop"?1:2))items.Add(mode=="overlap"?close:shifted?moved:left);
                    if(reverse)items.Reverse();
                    At(bird,at+.08);var seen=items.ToArray();
                    for(int j=0;j<(reverse?7:1);j++)CameraView(bird,seen,.08);
                }
                bool neighbour=mode!="absent"&&mode!="drop";
                var result=memory.Classes.SingleOrDefault(p=>p.Kind==41);
                if(!memory.Valid()||(result==null)!=merged||
                    result!=null&&(result.Matches!=(changed?0:1)||result.Evidence!=1)||
                    memory.RevealTimings.Any(p=>p.Kind==41)==merged||
                    memory.Colours.Any(p=>p.Kind==41)!=(!merged||first=="hue")||
                    memory.Outlines.Any(p=>p.Kind==41)!=(!merged||first=="outline")||
                    memory.Areas.Any(p=>p.Kind==41)!=(!merged||first!="deferred")||
                    memory.Classes.Any(p=>p.Kind==40)!=neighbour||
                    !memory.Classes.Any(p=>p.Kind==42&&p.Matches==1)||
                    bird.Action!=action||bird.Target!=goal||bird.Mind.Intention!=intention)
                    throw new Exception("Geç birleşen nesneler · "+mode+" / "+first+" / "+merged+" / "+changed+" / "+reverse);
                cases++;
            }
            Check(cases==120,"120 dönüşte birleşik görüntü eksik özelliği doğrulamıyor, ayrı görüntüler ve önceki kanıt korunuyor");
        }
        static void SeparateCoverLocations(){
            var left=CoverItem(40,0,1);var right=CoverItem(41,1,1);
            left.Bounds=new Rectangle(50,40,22,22);right.Bounds=new Rectangle(74,40,22,22);
            var located=CoverItem(41,1,1);located.Bounds=right.Bounds;
            located.AppearanceDeferred=true;located.Attributes=located.Contour=null;
            var wider=CoverItem(41,1,1);var different=CoverItem(41,2,1);
            wider.Bounds=different.Bounds=Rectangle.Union(left.Bounds,right.Bounds);
            var trace=new CoveredObjects();var memory=new ObjectContinuity();var clean=new ObjectContinuity();
            for(int i=0;i<36;i++){
                // Identical final boxes. Only two competing origins make
                // one ambiguous. Reverse the reliable relation halfway.
                bool competing=i%3!=1,match=i<18;
                var cover=CoverFrame(200+i,.29);trace.View(cover);
                if(competing)trace.Start(left,left,cover,EyeRoom.Region(cover,left.Bounds,true),memory);
                trace.Start(right,right,cover,EyeRoom.Region(cover,right.Bounds,true),memory);
                foreach(double t in new[]{.25,.5,.75}){
                    var frame=CoverFrame(200+i+t,0);trace.View(frame);
                    var item=t<.5?located:match!=competing?wider:different;
                    trace.Sample(new[]{item},frame.At,memory);
                }
                if(!competing)clean.Score(41,match,clean.Predict(41));
                if(!Near(memory.Predict(41),clean.Predict(41))||memory.Classes.Count!=clean.Classes.Count)
                    throw new Exception("İki ayrı örtülmenin konumları karıştı · "+i);
            }
            var observed=memory.Classes.Single();var expected=clean.Classes.Single();
            Check(memory.Valid()&&observed.Evidence==expected.Evidence&&observed.Loss==expected.Loss&&
                observed.History.Weight.SequenceEqual(expected.History.Weight)&&observed.History.Hits.SequenceEqual(expected.History.Hits),
                "36 örtülmede yalnız 12 ayrı dönüş öğreniliyor, önceki belirsizlik yeni görünümü engellemiyor");
        }
        static void OverlappingCoverOrigins(){
            int cases=0;
            foreach(bool vertical in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(string visible in new[]{"one shared","two distinct","one distinct"}){
                Func<int,int,RoomItem> item=(kind,shift)=>{
                    var result=CoverItem(kind,kind%3,1);
                    result.Bounds=new Rectangle(50+(vertical?0:shift),30+(vertical?shift:0),32,32);
                    return result;
                };
                var first=item(40,0);var second=item(41,8);
                var third=item(42,0);third.Bounds=new Rectangle(86,24,16,16);
                var origins=reverse?new[]{second,third,first}:new[]{first,third,second};
                var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
                for(int i=0;i<24;i++)foreach(var origin in origins)
                    memory.ScoreArea(origin.Class,.22,memory.PredictAreaChange(origin.Class));
                double areaEvidence=memory.Areas.First().Evidence;
                foreach(double t in new[]{100.0,101.25}){
                    At(bird,t);scene.RestrictSight(CoverFrame(t,0),bird);CameraView(bird,origins);
                }
                var cover=CoverFrame(101.5,.29);At(bird,101.5);scene.RestrictSight(cover,bird);
                if(!scene.Covered.Hidden(cover.At).SequenceEqual(new[]{42})||
                    scene.Covered.HiddenAreaForecast(40,cover.At).HasValue||scene.Covered.HiddenAreaForecast(41,cover.At).HasValue||
                    !scene.Covered.HiddenAreaForecast(42,cover.At).HasValue)
                    throw new Exception("Örtülen belirsiz konum ilk işlenen sınıfa bağlandı");
                var shown=visible=="one shared"?new[]{item(40,4),third}:
                    visible=="two distinct"?new[]{item(40,-8),item(41,16),third}:new[]{item(41,16),third};
                if(reverse)Array.Reverse(shown);
                foreach(double t in new[]{102.0,102.4}){
                    At(bird,t);scene.RestrictSight(CoverFrame(t,0),bird);CameraView(bird,shown);
                }
                var expected=visible=="one shared"?new[]{42}:visible=="two distinct"?new[]{40,41,42}:new[]{41,42};
                foreach(var channel in new[]{memory.Classes,memory.Colours,memory.Outlines})
                    if(!channel.Select(e=>e.Kind).OrderBy(i=>i).SequenceEqual(expected)||channel.Any(e=>!Near(e.Evidence,1)||!Near(e.Matches,1)))
                        throw new Exception("Örtülme öncesi iki aday sonraki görünüme yanlış bağlandı · "+visible);
                if(memory.Areas.Any(e=>!Near(e.Evidence,expected.Contains(e.Kind)?.95*areaEvidence+1:areaEvidence)))
                    throw new Exception("Belirsiz konumdaki dönüş alan beklentisini değiştirdi");
                cases++;
            }
            Check(cases==12,"12 örtülmede çakışan iki sınıfın ortak dönüşü belirsiz kaldı, ayrı konumda doğrulanan dönüşler öğrenildi");
        }
        static void ReturnAreaResolution(){
            int cases=0;
            using(var image=new Bitmap(144,96)){
                Func<int,int,RoomItem> patch=(w,h)=>{
                    var box=new Rectangle(72-w/2,48-h/2,w,h);
                    using(var g=Graphics.FromImage(image)){g.Clear(Color.WhiteSmoke);g.FillRectangle(Brushes.ForestGreen,box);}
                    return RoomItem.MeasureBox(image,box,41,true);
                };
                var baseSize=new Size(32,32);
                foreach(var size in new[]{baseSize,new Size(33,32),new Size(34,32),new Size(27,38),new Size(24,42),new Size(40,32),new Size(28,27)})
                foreach(bool reversed in new[]{false,true})foreach(bool repeat in new[]{false,true})foreach(bool prior in new[]{false,true}){
                    var first=reversed?size:baseSize;var last=reversed?baseSize:size;
                    var before=patch(first.Width,first.Height);var after=patch(last.Width,last.Height);
                    var memory=new ObjectContinuity();var trace=new CoveredObjects();
                    if(prior)memory.ScoreArea(41,.3,null);
                    var cover=CoverFrame(200,.26);trace.View(cover);
                    trace.Start(before,before,cover,EyeRoom.Region(cover,before.Bounds,true),memory);
                    foreach(double t in repeat?new[]{201.0,201.1,201.2,201.5}:new[]{201.0,201.5}){
                        var frame=CoverFrame(t,0);trace.View(frame);trace.Sample(new[]{after},frame.At,memory);
                    }
                    bool resolved=size==baseSize||size.Width==40||size.Height==27;
                    double initial=first.Width*first.Height,final=last.Width*last.Height;
                    double initialEvidence=prior?1:0,expectedChange=prior?.3:0;
                    if(resolved)expectedChange=.95*expectedChange+(final-initial)/(initial+final);
                    if(memory.Areas.Count!=(prior||resolved?1:0)||memory.Areas.Any(entry=>
                        !Near(entry.Change,expectedChange)||!Near(entry.Evidence,resolved?.95*initialEvidence+1:initialEvidence))||
                        !Near(memory.Colours.Single().Matches,1))throw new Exception("Piksel belirsizliği alan yönü sayıldı: "+first+" / "+last);
                    cases++;
                }
                var narrow=patch(30,40);var wide=patch(40,30);
                var equal=RoomItem.MeasuredAreaChange(narrow.ExtentRange,wide.ExtentRange);
                if(!equal.HasValue||equal.Value!=0)throw new Exception("Aynı görünen alanın farklı kenar oranı yön değişimi sayıldı");
            }
            Check(cases==56,"56 örtülmede ölçülebilir alan değişimi iki yönde ayrılıyor, belirsizlik eski tahmini zayıflatmıyor ve renk belleğini kesmiyor");
        }
        static void ReturnMatchAgreement(){
            int paths=0;
            foreach(bool varyHue in new[]{false,true})foreach(bool reverseCover in new[]{false,true})
            foreach(bool reverseReturn in new[]{false,true})
            foreach(var levels in new[]{new[]{0,1,1,1,2},new[]{0,0,1,1,2},new[]{0,1,2,2,2},
                new[]{0,0,2,1,2},new[]{0,1,0,1,1},new[]{0,1,3,4,4}}){
                Func<int,RoomItem> patch=level=>{
                    var item=CoverItem(41,0,1);
                    if(varyHue){
                        Array.Clear(item.Attributes,0,Appearance.Hues);item.Attributes[0]=.10+.19*level;
                        item.Attributes[1]=1-item.Attributes[0];
                    }else{item.Contour=(double[])item.Contour.Clone();item.Contour[0]=.30+.02*level;}
                    return item;
                };
                var traces=new CoveredObjects();var memory=new ObjectContinuity();var cover=CoverFrame(200,.26);traces.View(cover);
                var first=patch(levels[reverseCover?1:0]);var second=patch(levels[reverseCover?0:1]);
                traces.Start(first,second,cover,EyeRoom.Region(cover,second.Bounds,true),memory);
                foreach(int i in new[]{0,1,2}){
                    var reveal=CoverFrame(201+.15*i,0);traces.View(reveal);
                    traces.Sample(new[]{patch(levels[reverseReturn?4-i:2+i])},reveal.At,memory);
                }
                var votes=from prior in levels.Take(2) from returned in levels.Skip(2) select Math.Abs(prior-returned)<=1;
                bool same=votes.All(v=>v),different=votes.All(v=>!v);
                var channel=varyHue?memory.Colours:memory.Outlines;var steady=varyHue?memory.Outlines:memory.Colours;
                if(!memory.Valid()||steady.Count!=1||steady[0].Matches!=1||channel.Count!=(same||different?1:0)||
                    memory.Classes.Count!=channel.Count||channel.Count==1&&(channel[0].Matches!=(same?1:0)||memory.Classes[0].Matches!=channel[0].Matches))
                    throw new Exception("Örtülme öncesi ve sonrası özellik oyları: "+String.Join(",",levels)+" / "+varyHue);
                paths++;
            }
            Check(paths==48,"48 örtülmede aynı veya değişmiş görünüm için başlangıç ve geri dönüş ölçümleri birlikte uyuşuyor, bağımsız özellik öğreniliyor");
        }
        static void ReturnSequenceAgreement(){
            int paths=0;
            foreach(string trait in new[]{"hue","contour","place"})foreach(bool reverse in new[]{false,true})
            foreach(bool match in new[]{false,true})foreach(bool split in new[]{false,true})foreach(bool late in new[]{false,true}){
                Func<int,RoomItem> patch=level=>{
                    var item=CoverItem(41,0,1);
                    if(trait=="hue"){
                        Array.Clear(item.Attributes,0,Appearance.Hues);item.Attributes[0]=.5+.11*level;
                        item.Attributes[1]=1-item.Attributes[0];
                    }else if(trait=="contour"){
                        item.Contour=(double[])item.Contour.Clone();item.Contour[0]=.45+.012*level;
                    }else item.Bounds.Offset(6*level,0);
                    return item;
                };
                var traces=new CoveredObjects();var memory=new ObjectContinuity();var cover=CoverFrame(200,.26);
                var before=patch(0);traces.View(cover);
                if(!match&&trait=="hue"){Array.Clear(before.Attributes,0,Appearance.Hues);before.Attributes[3]=1;}
                if(!match&&trait=="contour")before.Contour[0]=.8;
                traces.Start(before,before,cover,EyeRoom.Region(cover,before.Bounds,true),memory);
                Action<double,int> see=(t,v)=>{
                    var frame=CoverFrame(201+t,0);traces.View(frame);traces.Sample(new[]{patch(v)},frame.At,memory);
                };
                int shift=(reverse?-1:1)*(split?2:1);
                see(0,0);see(.06,shift);see(.14,-shift);
                if(late)see(.10,4);
                see(.30,0);
                bool independent=trait!="place"||!split;
                bool shape=independent&&(trait!="contour"||!split);
                bool hue=independent&&(trait!="hue"||!split);
                foreach(var channel in new[]{memory.Classes,memory.Colours,memory.Outlines}){
                    bool expected=channel==memory.Classes?hue&&shape:channel==memory.Colours?hue:shape;
                    bool same=match||trait=="place"||channel==memory.Colours&&trait=="contour"||channel==memory.Outlines&&trait=="hue";
                    if(channel.Count!=(expected?1:0)||expected&&(!Near(channel[0].Evidence,1)||channel[0].Matches!=(same?1:0)))
                        throw new Exception("Dönüş dizisindeki uç ölçümler: "+trait+" / "+split+" / "+match+" / "+reverse+" / "+late);
                }
                if(!memory.Valid()||memory.Areas.Count!=(independent?1:0))throw new Exception("Görünür konumun alan belleğiyle uyumu");
                paths++;
            }
            Check(paths==48,"48 örtülmede uç konum, renk ve biçim ölçümleri birbiriyle uyuştuğunda dönüş öğreniliyor, geç kalan ara kare kararı değiştirmiyor");
        }
        static void ReturnExtentAgreement(){
            var before=AreaPatch(32);
            int paths=0;
            using(var image=new Bitmap(144,96)){
                foreach(bool height in new[]{false,true})foreach(bool reverse in new[]{false,true})
                foreach(int spread in new[]{1,2})foreach(bool extraFrames in new[]{false,true})foreach(int net in new[]{-4,0,4}){
                    var trace=new CoveredObjects();var memory=new ObjectContinuity();
                    var cover=CoverFrame(200,.26);trace.View(cover);
                    trace.Start(before,before,cover,EyeRoom.Region(cover,before.Bounds,true),memory);
                    int direction=reverse?-1:1;
                    double[] times=extraFrames?new[]{201,201.03,201.08,201.12,201.17,201.4}:new[]{201,201.08,201.4};
                    foreach(double t in times){
                        int shift=net+(t==201.08?-direction*spread:t>201.3?direction*spread:0);
                        var box=new Rectangle(56,32,height?32:32+shift,height?32+shift:32);
                        using(var g=Graphics.FromImage(image)){g.Clear(Color.WhiteSmoke);g.FillRectangle(Brushes.ForestGreen,box);}
                        var patch=RoomItem.MeasureBox(image,box,41,true);
                        var frame=CoverFrame(t,0);trace.View(frame);trace.Sample(new[]{patch},frame.At,memory);
                    }
                    bool consistent=spread==1;
                    if(memory.Areas.Count!=(consistent?1:0)||consistent&&(!Near(memory.Areas[0].Evidence,1)||
                        !Near(memory.Areas[0].Change,net/(64.0+net)))||
                        !Near(memory.Colours.Single().Matches,1))
                        throw new Exception("Dönüş boyunca tek boyutla uyuşmayan alan belleğe yazıldı · "+height+" / "+spread);
                    paths++;
                }
            }
            Check(paths==48,"48 dizide ara genişlik ve yükseklik ölçümlerinin tümü uyuştuğunda görünür alan öğreniliyor, renk korunuyor");
        }
        static void SharedAreaEncounter(){
            using(var image=new Bitmap(144,96)){
                using(var draw=Graphics.FromImage(image))draw.Clear(Color.ForestGreen);
                Func<int,int,RoomItem> box=(x,width)=>RoomItem.MeasureBox(image,new Rectangle(x-width/2,36,width,24),41,true);
                var left=box(56,24);var right=box(88,30);
                var grown=box(56,30);var shrunk=box(88,24);
                foreach(bool shared in new[]{true,false})foreach(bool reverse in new[]{false,true}){
                    var trace=new CoveredObjects();var memory=new ObjectContinuity();
                    memory.ScoreArea(41,.3,null);
                    var cover=CoverFrame(200,.26);trace.View(cover);
                    var order=reverse?new[]{right,left}:new[]{left,right};
                    foreach(var item in order){
                        trace.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),memory);
                        if(!shared){cover=CoverFrame(200.25,.26);trace.View(cover);}
                    }
                    var returned=reverse?new[]{grown,shrunk}:new[]{shrunk,grown};
                    foreach(double t in new[]{201.0,201.4,201.8}){
                        var frame=CoverFrame(t,0);trace.View(frame);trace.Sample(returned,frame.At,memory);
                    }
                    var entry=memory.Areas.Single();
                    double first=(reverse?-1:1)*6.0/54,forecast=.15;
                    double firstError=Math.Pow(first-forecast,2),secondError=Math.Pow(-first-forecast,2);
                    double loss=shared?.95*.09+(firstError+secondError)/2:.95*(.95*.09+firstError)+secondError;
                    double change=shared?.95*.3:.95*(.95*.3+first)-first;
                    Check(memory.Valid()&&Near(entry.Evidence,shared?1.95:2.8525)&&Near(entry.Checks,shared?1:1.95)&&
                        Math.Abs(entry.Change-change)<1e-7&&Math.Abs(entry.Loss-loss)<1e-7&&
                        (!shared||Near(entry.Advantage,-forecast*forecast)),
                        "Aynı alandaki iki zıt değişimin hatası korunuyor, bağımsız örtülme zamanları ayrı sayılıyor · "+shared+" / "+reverse);
                }
            }
        }
        static void ReturnHueAcrossExposure(){
            var box=new Rectangle(50,30,44,38);
            Func<int,int,RoomItem> measure=(level,pattern)=>{
                using(var image=new Bitmap(144,96)){
                    using(var g=Graphics.FromImage(image))g.Clear(Color.WhiteSmoke);
                    for(int x=box.Left;x<box.Right;x++){
                        int band=x<68?0:x<76?1:2;
                        int hue=pattern<2?2*pattern:(2*band+pattern-2)%6;
                        int low=level/4;
                        var colour=Color.FromArgb(hue==0||hue==1||hue==5?level:low,
                            hue>=1&&hue<=3?level:low,hue>=3?level:low);
                        for(int y=box.Top;y<box.Bottom;y++)image.SetPixel(x,y,colour);
                    }
                    return RoomItem.MeasureBox(image,box,41,true);
                }
            };
            foreach(string mode in new[]{"dim","bright","changed","stripes","new stripes","unknown","unstable"}){
                bool stripes=mode.EndsWith("stripes");
                var before=measure(mode=="bright"||stripes?64:160,stripes?2:0);
                var colour=mode=="changed"?1:mode=="new stripes"?3:stripes?2:0;
                var after=measure(mode=="unknown"?32:mode=="bright"?160:64,colour);
                var confirm=mode=="unstable"?measure(64,1):after;
                var memory=new ObjectContinuity();var trace=new CoveredObjects();
                var cover=CoverFrame(200,.26);trace.View(cover);
                trace.Start(before,before,cover,EyeRoom.Region(cover,box,true),memory);
                foreach(double t in new[]{201.0,201.4,201.8}){
                    var frame=CoverFrame(t,0);trace.View(frame);
                    trace.Sample(new[]{t<201.4?after:confirm},frame.At,memory);
                }
                bool known=mode!="unknown"&&mode!="unstable";
                bool same=mode!="changed"&&mode!="new stripes";
                Check(memory.Valid()&&memory.Colours.Count==(known?1:0)&&
                    (!known||Near(memory.Colours[0].Evidence,1)&&Near(memory.Colours[0].Matches,same?1:0)),
                    "Örtü sonrası rengin dağılımı, ışık şiddeti ve eksik renk bilgisi ayrı değerlendirildi · "+mode);
            }
        }
        static void SharedAppearanceEncounter(){
            foreach(bool shared in new[]{true,false})foreach(bool reverse in new[]{false,true})foreach(bool missing in new[]{false,true}){
                var traces=new CoveredObjects();var memory=new ObjectContinuity();
                memory.Score(41,true,.5);
                var first=CoverItem(41,0,1);var second=CoverItem(41,0,1);var changed=CoverItem(41,1,1);
                first.Bounds=new Rectangle(44,34,26,28);second.Bounds=changed.Bounds=new Rectangle(78,34,26,28);
                if(missing)changed.Contour=null;
                var cover=CoverFrame(200,.26);traces.View(cover);
                foreach(var item in reverse?new[]{second,first}:new[]{first,second}){
                    traces.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),memory);
                    if(!shared){cover=CoverFrame(200.25,.26);traces.View(cover);}
                }
                foreach(double sec in new[]{201.0,201.4,201.8}){
                    var frame=CoverFrame(sec,0);traces.View(frame);
                    traces.Sample(reverse?new[]{first,changed}:new[]{changed,first},frame.At,memory);
                }
                var colour=memory.Colours.Single();var outline=memory.Outlines.Single();var joint=memory.Classes.Single();
                double count=shared?1:1.95,hits=shared?.5:reverse?1:.95;
                double p=2.0/3,hitError=(1-p)*(1-p),missError=p*p;
                double jointLoss=missing?.95*.25+hitError:shared?.95*.25+(hitError+missError)/2:
                    .95*(.95*.25+(reverse?missError:hitError))+(reverse?hitError:missError);
                Check(memory.Valid()&&Near(colour.Evidence,count)&&Near(colour.Matches,hits)&&Near(colour.Loss,count*.25)&&
                    Near(outline.Evidence,missing?1:count)&&Near(outline.Matches,outline.Evidence)&&
                    Near(joint.Evidence,missing||shared?1.95:2.8525)&&Near(joint.Loss,jointLoss),
                    "Ortak görüntüde renk ve şekil ölçümleri kendi payıyla öğreniliyor · aynı kare "+shared+
                    " / ters sıra "+reverse+" / eksik dış hat "+missing);
            }
        }
        static void CoverLocationEvidence(){
            int cases=0;
            using(var image=new Bitmap(144,96)){
                Func<Rectangle,RoomItem> measure=box=>{
                    using(var g=Graphics.FromImage(image)){g.Clear(Color.WhiteSmoke);g.FillEllipse(Brushes.ForestGreen,box);}
                    return RoomItem.MeasureBox(image,box,41,true);
                };
                var location=new Rectangle(57,33,29,29);var current=measure(location);
                foreach(bool vertical in new[]{false,true})foreach(int sign in new[]{-1,1})
                foreach(int shift in new[]{0,10,11,12,28,29})foreach(bool confirm in new[]{false,true}){
                    var old=location;old.Offset(vertical?0:sign*shift,vertical?sign*shift:0);
                    var earlier=measure(old);var bird=Fresh();var scene=bird.Attention.Language;
                    Action<double,double> look=(at,r)=>{At(bird,at);scene.RestrictSight(CoverFrame(at,r),bird);};
                    look(100,0);CameraView(bird,new[]{earlier});
                    look(101,0);CameraView(bird,new[]{current});
                    if(confirm){look(101.4,0);CameraView(bird,new[]{current});}
                    look(101.7,.20);
                    bool expected=shift<=11||confirm;
                    if(scene.Covered.Hidden(CameraEpoch.AddSeconds(101.7)).Contains(41)!=expected)
                        throw new Exception("Örtülen yer önceki iki ölçümle doğrulanmadı · "+shift+" / "+confirm);
                    look(102,0);CameraView(bird,new[]{current});look(102.5,0);CameraView(bird,new[]{current});
                    var memory=bird.Mind.Vision.Continuity;
                    if(memory.Classes.Count!=(expected?1:0)||memory.Colours.Count!=memory.Classes.Count||
                        memory.Outlines.Count!=memory.Classes.Count||memory.Areas.Count!=memory.Classes.Count||
                        memory.Classes.Any(e=>!Near(e.Evidence,1)||!Near(e.Matches,1)))
                        throw new Exception("Yeri doğrulanmadan örtülen nesne dönüş belleğini değiştirdi");
                    cases++;
                }
            }
            Check(cases==48,"48 dizide örtülme öncesi ortak konum ölçülüyor, alana tek kareli giriş ikinci gözlemle doğrulanabiliyor");
            int correspondences=0;
            foreach(bool vertical in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool spansBoth in new[]{false,true}){
                Func<int,int,RoomItem> patch=(start,length)=>{
                    var item=CoverItem(41,0,1);
                    item.Bounds=vertical?new Rectangle(56,start,26,length):new Rectangle(start,33,length,26);
                    return item;
                };
                var a=patch(22,29);var b=patch(52,29);
                var group=new RoomItem{Class=41,Twins=reverse?new[]{b,a}:new[]{a,b}};
                var single=spansBoth?patch(22,59):patch(29,29);
                if(CoveredObjects.PriorMember(group,single,single)!=(spansBoth?null:a)||
                    CoveredObjects.PriorMember(single,group,a)!=(spansBoth?null:single)||
                    CoveredObjects.PriorMember(single,group,b)!=null)
                    throw new Exception("Bir çiftin kenarına değen kutu ile iki üyeyi birden örten kutu karıştı");
                correspondences++;
            }
            Check(correspondences==8,"Sekiz çiftte kenara taşan ölçümün karşılığı iki yönde de aynı, iki üyeye uyan görünüm belirsiz");
        }
        static void IndependentCoverOnset(){
            foreach(bool steadyColour in new[]{false,true})foreach(bool steadyOutline in new[]{false,true}){
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Vision.Continuity;
                var earlier=CoverItem(41,steadyColour?0:1,steadyOutline?1:2);
                var latest=CoverItem(41,0,1);var revealed=CoverItem(41,1,2);
                Action<double,double> look=(at,radius)=>{At(b,at);scene.RestrictSight(CoverFrame(at,radius),b);};
                look(100,0);CameraView(b,new[]{earlier});look(101.25,0);CameraView(b,new[]{latest});
                look(101.5,.14);
                bool remembered=scene.Covered.Hidden(CameraEpoch.AddSeconds(101.5)).Contains(41);
                look(102,0);CameraView(b,new[]{revealed});look(103.25,0);CameraView(b,new[]{revealed});
                Check(remembered==(steadyColour||steadyOutline)&&memory.Colours.Count==(steadyColour?1:0)&&
                    memory.Outlines.Count==(steadyOutline?1:0)&&memory.Classes.Count==(steadyColour&&steadyOutline?1:0)&&
                    memory.Colours.Concat(memory.Outlines).Concat(memory.Classes).All(e=>e.Evidence==1&&e.Matches==0),
                    "Örtü gelmeden önce iki kez doğrulanan görsel özellik hatırlanıyor · renk "+steadyColour+" / dış hat "+steadyOutline);
            }
        }
        static void AmbiguousCoverLocations(){
            int cases=0;
            using(var image=new Bitmap(144,96)){
                var location=new Rectangle(50,30,44,38);
                using(var draw=Graphics.FromImage(image)){draw.Clear(Color.WhiteSmoke);draw.FillRectangle(Brushes.ForestGreen,location);}
                var clear=RoomItem.MeasureBox(image,location,41,true);
                foreach(bool nearby in new[]{false,true})foreach(bool deferred in new[]{false,true})
                foreach(string when in new[]{"before","reveal","last"})foreach(bool reverse in new[]{false,true})
                foreach(bool merged in new[]{false,true}){
                    var trace=new CoveredObjects();var memory=new ObjectContinuity();
                    var candidates=new System.Collections.Generic.List<BirdDetector.Proposal>();
                    if(deferred)for(int i=0;i<8;i++)candidates.Add(new BirdDetector.Proposal{
                        Class=10+i,Confidence=.99f,Bounds=new Rectangle(22+12*i,18,8,7)});
                    candidates.Add(new BirdDetector.Proposal{Class=41,Confidence=.8f,Bounds=location});
                    var disputed=new Rectangle(nearby?84:103,36,13,16);
                    if(merged){
                        var remote=new Rectangle(28,36,13,16);
                        candidates.Add(new BirdDetector.Proposal{Class=50,Bounds=remote,Multiple=true,
                            UnresolvedBounds=new[]{remote,disputed,new Rectangle(27,52,10,12)}});
                    }else foreach(int kind in new[]{50,51})candidates.Add(new BirdDetector.Proposal{Class=kind,Bounds=disputed});
                    if(reverse)candidates.Reverse();
                    var frame=CoverFrame(199,0);var room=EyeRoom.From(frame);
                    var found=EyeRoom.AtDelivery(frame,RoomItem.MeasureProposals(candidates.ToArray(),image,room)).Single(o=>o.Class==41);
                    if(!found.FieldHasUnresolvedObjects||found.AppearanceDeferred!=(deferred||nearby))throw new Exception("Belirsiz konum testinin kamera alanı kurulamadı");
                    var cover=CoverFrame(200,.14);trace.View(cover);
                    trace.Start(when=="before"?found:clear,clear,cover,EyeRoom.Region(cover,location,true),memory);
                    foreach(double t in new[]{201.0,201.15,201.4,201.7}){
                        frame=CoverFrame(t,0);trace.View(frame);
                        var sample=t==201&&when=="reveal"||t==201.4&&when=="last"?found:clear;
                        trace.Sample(new[]{sample},frame.At,memory);
                    }
                    bool expected=!nearby&&(when!="before"||!deferred);
                    if(memory.Colours.Count!=(expected?1:0)||expected&&memory.Colours[0].Matches!=1)
                        throw new Exception("Başka bir konumdaki belirsizlik örtülme belleğine karıştı · "+nearby+" / "+deferred+" / "+when);
                    cases++;
                }
            }
            Check(cases==48,"48 örtülmede belirsiz etiketin konumu dikkate alınıyor, uzaktaki aday bağımsız dönüş belleğini kesmiyor");
        }
        static void DeferredReturnAppearance(){
            int paths=0;
            using(var image=new Bitmap(144,96))
            foreach(string mode in new[]{"before","between","repeat","no detail","one detail","late","shift","class","rival","clipped","unresolved"})
            foreach(bool different in new[]{false,true}){
                var traces=new CoveredObjects();var memory=new ObjectContinuity();var origin=CoverItem(41,0,1);
                var cover=CoverFrame(200,.14);traces.View(cover);
                traces.Start(origin,origin,cover,EyeRoom.Region(cover,origin.Bounds,true),memory);
                var item=CoverItem(41,different?1:0,different?2:1,mode=="shift"?63:50);
                var location=new Rectangle(mode=="shift"?37:50,30,44,38);
                var unknown=RoomItem.MeasureGroup(image,new BirdDetector.Proposal{Class=mode=="class"?42:41,Bounds=location},null,false);
                if(mode=="clipped")unknown=unknown.WithoutFullExtent();
                if(mode=="unresolved")unknown=unknown.WithUnresolvedField();
                foreach(double t in new[]{201.0,201.1,201.25,201.5,203.8,204.1}){
                    var frame=CoverFrame(t,0);traces.View(frame);
                    bool detailed=mode=="between"?t!=201.1:mode=="no detail"?false:
                        mode=="one detail"?t==201.5:mode=="late"?t>=203.8:t>=201.1;
                    var reading=detailed?new[]{item}:mode=="rival"?new[]{unknown,origin}:new[]{unknown};
                    traces.Sample(reading,frame.At,memory);
                    if(mode=="repeat")for(int n=0;n<8;n++)traces.Sample(reading,frame.At,memory);
                    if((mode!="between"&&t<=201.25||mode=="between"&&t<=201.1)&&memory.Classes.Count!=0)
                        throw new Exception("Sınıf gözlemi iki ayrı görünüş ölçümünün yerine geçti");
                }
                bool kept=mode=="before"||mode=="between"||mode=="repeat";
                foreach(var channel in new[]{memory.Classes,memory.Colours,memory.Outlines})
                    if(channel.Count!=(kept?1:0)||kept&&(channel[0].Evidence!=1||channel[0].Matches!=(different?0:1)))
                        throw new Exception("Örtü açılırken ayrıntısı ertelenen nesne yanlış öğrenildi · "+mode+" / "+different);
                paths++;
            }
            Check(paths==22,"22 örtülmede sınıfı görülen nesnenin görünüşü iki ayrı ölçüme dayanıyor, belirsiz veya gecikmiş dönüş belleğe geçmiyor");
        }
        static void IndependentReturnChannels(){
            var before=CoverItem(41,0,1);
            foreach(bool changeColour in new[]{false,true})foreach(bool changeOutline in new[]{false,true}){
                var traces=new CoveredObjects();var memory=new ObjectContinuity();
                var cover=CoverFrame(200,.14);traces.View(cover);
                traces.Start(before,before,cover,EyeRoom.Region(cover,before.Bounds,true),memory);
                // Both return features differ from the pre-cover appearance.
                // One intervening early measurement may contradict either one.
                var after=CoverItem(41,1,2);
                var flicker=CoverItem(41,changeColour?0:1,changeOutline?1:2);
                foreach(double sec in new[]{201.0,201.1,201.4,201.8}){
                    var frame=CoverFrame(sec,0);traces.View(frame);
                    traces.Sample(new[]{sec==201.1?flicker:after},frame.At,memory);
                }
                Check(memory.Colours.Count==(changeColour?0:1)&&memory.Outlines.Count==(changeOutline?0:1)&&
                    memory.Classes.Count==(changeColour||changeOutline?0:1)&&
                    memory.Colours.Concat(memory.Outlines).Concat(memory.Classes).All(e=>e.Evidence==1&&e.Matches==0),
                    "Kısa dönüş dalgalanması yalnız çelişen özelliği belirsiz kılıyor · renk "+
                    changeColour+" / dış hat "+changeOutline);
            }
        }
        static void PartialReturnClocks(){
            var before=CoverItem(41,0,1);var cover=CoverFrame(200,.26);
            var coverage=EyeRoom.Region(cover,before.Bounds,true);
            var frames=new[]{201.0,201.1,201.25,201.4,201.55,201.7}.Select(t=>CoverFrame(t,0)).ToArray();
            int paths=0;
            foreach(bool changeHue in new[]{false,true})foreach(bool changeShape in new[]{false,true}){
                var views=Enumerable.Range(0,3).Select(i=>CoverItem(41,changeHue?1:0,changeShape?2:1)).ToArray();
                views[0].Contour=null;views[1].Attributes=null;
                // One bit for colour and one for outline. Check every prefix
                // against all independent pairs of original capture times.
                for(int sequence=0;sequence<729;sequence++){
                    var trace=new CoveredObjects();var memory=new ObjectContinuity();trace.View(cover);
                    trace.Start(before,before,cover,coverage,memory);
                    var bits=new int[frames.Length];int digits=sequence;
                    bool hue=false,shape=false,joint=false;
                    for(int i=0;i<frames.Length;i++){
                        var frame=frames[i];bits[i]=digits%3+1;digits/=3;
                        var item=views[bits[i]-1];trace.View(frame);
                        trace.Sample(new[]{item},frame.At,memory);
                        trace.Sample(new[]{before},frame.At,memory);
                        if(i>0)trace.Sample(new[]{before},frames[i-1].At,memory);
                        for(int j=0;j<i;j++){
                            if((frame.At-frames[j].At).TotalMilliseconds<200)continue;
                            int both=bits[i]&bits[j];
                            hue|=(both&1)!=0;shape|=(both&2)!=0;joint|=both==3;
                        }
                        if(memory.Colours.Count!=(hue?1:0)||memory.Outlines.Count!=(shape?1:0)||
                            memory.Classes.Count!=(joint?1:0)||memory.Areas.Count!=(hue||shape?1:0)||
                            hue&&memory.Colours[0].Matches!=(changeHue?0:1)||
                            shape&&memory.Outlines[0].Matches!=(changeShape?0:1)||
                            joint&&memory.Classes[0].Matches!=(changeHue||changeShape?0:1))
                            throw new Exception("Parçalı dönüşte özellik zamanı karıştı · "+sequence+" / "+i);
                    }
                    if(!memory.Valid()||memory.Colours.Concat(memory.Outlines).Concat(memory.Classes)
                        .Any(e=>e.Evidence!=1||e.Loss!=.25)||memory.Areas.Any(e=>e.Evidence!=1))
                        throw new Exception("Bir dönüşten fazladan kanıt alındı · "+sequence);
                    paths++;
                }
            }
            Check(paths==2916,"2.916 kısmi dönüşte renk, hat ve birlikte görülme ayrı doğrulanıyor, tek örtülmede alan bir kez ölçülüyor");
        }
        static void ReturnSightContinuity(){
            var before=CoverItem(41,0,1);var cover=CoverFrame(200,.26);var full=CoverFrame(200.35,.26);
            int paths=0,partial=0;
            foreach(string source in new[]{"view","camera","both"}){
                var first=CoverFrame(201,0);
                var redraw=CoverFrame(201.95,0);redraw.CameraAt=first.CameraAt;
                foreach(int offset in new[]{-1,0,1,80,900}){
                    var second=CoverFrame(202.3+offset*.001,0);
                    if(source=="view")second.CameraAt=first.At.AddSeconds(1.1);
                    var next=CoverFrame(202.4+offset*.001,0);
                    foreach(bool delayed in new[]{false,true})foreach(bool changed in new[]{false,true}){
                        var memory=new ObjectContinuity();var trace=new CoveredObjects();
                        trace.View(cover);trace.ObserveCover(before,before,cover,memory);trace.View(full);
                        var seen=new[]{changed?CoverItem(41,1,2):before};
                        trace.View(first);trace.Sample(seen,first.At,memory);
                        if(source=="camera")trace.View(redraw);
                        trace.View(second);
                        if(delayed)trace.View(next);
                        trace.Sample(seen,second.CameraAt,memory);
                        var expected=offset<=0?1:0;
                        if(!memory.Valid()||memory.Areas.Count!=expected||memory.RevealTimings.Count!=expected||
                            new[]{memory.Classes,memory.Colours,memory.Outlines}.Any(list=>
                                list.Count!=expected||list.Any(e=>e.Evidence!=1||e.Matches!=(changed?0:1))))
                            throw new Exception("Kesintili dönüşte veri sırası · "+source+" / "+offset+" / "+delayed);
                        paths++;
                    }
                }
            }
            Check(paths==60,"60 dönüşte bakış ve kamera sürekliliği ayrı ölçülüyor, tekrar çizim kesintiyi gizlemiyor");
            var revealed=CoverFrame(201,0);var detail=CoverFrame(201.25,0);
            var bridge=CoverFrame(201.9,0);var later=CoverFrame(203.22,0);var last=CoverFrame(203.48,0);
            foreach(bool hue in new[]{false,true})foreach(string mode in new[]{"gap","bridge","late","replay"}){
                var memory=new ObjectContinuity();var trace=new CoveredObjects();
                trace.View(cover);trace.ObserveCover(before,before,cover,memory);trace.View(full);
                var patch=CoverItem(41,0,1);
                if(hue)patch.Contour=null;else patch.Attributes=null;
                trace.View(revealed);trace.Sample(new[]{patch},revealed.At,memory);
                trace.View(detail);trace.Sample(new[]{before},detail.At,memory);
                if(mode=="bridge"||mode=="late")trace.View(bridge);
                if(mode=="bridge")trace.View(CoverFrame(202.5,0));
                if(mode=="replay")for(int i=0;i<10;i++)trace.View(detail);
                trace.View(later);
                // A late report can still refer to the first uninterrupted interval.
                var stamp=mode=="late"?bridge.At:later.At;
                trace.Sample(new[]{before},stamp,memory);
                trace.View(last);trace.Sample(new[]{before},last.At,memory);
                int joint=mode=="bridge"||mode=="late"?1:0;
                if(!memory.Valid()||memory.Areas.Single().Evidence!=1||memory.Classes.Count!=joint||
                    (hue?memory.Colours:memory.Outlines).Single().Evidence!=1||
                    (hue?memory.Outlines:memory.Colours).Count!=joint)
                    throw new Exception("Kesintiden önceki ölçüm veya geç gelen ayrıntı · "+mode);
                partial++;
            }
            Check(partial==8,"Örtü kalktıktan sonra kesinti yalnız bekleyen özellikleri durduruyor, zamanında alınan geç kanıt korunuyor");
        }
        static void InterruptedReturnDetails(){
            var before=CoverItem(41,0,1);var cover=CoverFrame(200,.26);
            int count=0;
            foreach(bool hueFirst in new[]{false,true})
            foreach(string mode in new[]{"clear","blink","cancel","ambiguous","recovered","late","changed","location","repeat"}){
                var trace=new CoveredObjects();var memory=new ObjectContinuity();trace.View(cover);
                trace.Start(before,before,cover,EyeRoom.Region(cover,before.Bounds,true),memory);
                var partial=CoverItem(41,0,1);
                if(hueFirst)partial.Contour=null;else partial.Attributes=null;
                var opposed=CoverItem(41,hueFirst?0:1,hueFirst?2:1);
                Action<double,RoomItem[]> see=(at,items)=>{
                    var frame=CoverFrame(at,0);trace.View(frame);trace.Sample(items,frame.At,memory);
                };
                see(201,new[]{partial});see(201.25,new[]{partial});
                see(201.45,new[]{before});
                if(memory.Classes.Count!=0||memory.Outlines.Count+memory.Colours.Count!=1)
                    throw new Exception("Tek tam görüntü eksik özelliği doğruladı");
                if(mode=="blink")trace.View(CoverFrame(201.52,0,0,.8));
                if(mode=="cancel")trace.View(CoverFrame(201.52,.26));
                if(mode=="ambiguous")see(201.52,new[]{before,opposed});
                if(mode=="changed")see(201.52,new[]{opposed});
                if(mode=="location")see(201.52,new[]{CoverItem(41,0,1,100)});
                if(mode=="repeat")for(int j=0;j<20;j++)see(201.45,new[]{before});
                if(mode=="recovered")see(201.52,new[]{partial});
                see(mode=="late"?204.01:201.65,new[]{before});
                bool full=mode=="clear"||mode=="recovered"||mode=="repeat";
                if(!memory.Valid()||memory.Classes.Count!=(full?1:0)||memory.Colours.Count!=(hueFirst||full?1:0)||
                    memory.Outlines.Count!=(!hueFirst||full?1:0)||memory.Areas.Single().Evidence!=1||
                    memory.Colours.Concat(memory.Outlines).Concat(memory.Classes).Any(e=>e.Evidence!=1||e.Matches!=1))
                    throw new Exception("Geç gelen ayrıntı önceki kesin kanıtı değiştirdi · "+mode);
                count++;
            }
            Check(count==18,"18 dönüşte kesinti, çelişki ve süre aşımı yalnız bekleyen ölçümü durduruyor");
        }
        static void SharedPartialReturns(){
            var left=CoverItem(41,0,1);var right=CoverItem(41,0,1);
            left.Bounds=new Rectangle(44,34,26,28);right.Bounds=new Rectangle(78,34,26,28);
            var hueOnly=CoverItem(41,0,1);hueOnly.Bounds=left.Bounds;hueOnly.Contour=null;
            var shapeOnly=CoverItem(41,1,2);shapeOnly.Bounds=right.Bounds;shapeOnly.Attributes=null;
            var changed=CoverItem(41,1,2);changed.Bounds=right.Bounds;
            var cover=CoverFrame(200,.26);int count=0;
            foreach(bool reverseStart in new[]{false,true})foreach(bool reverseReturn in new[]{false,true}){
                var traces=new CoveredObjects();var memory=new ObjectContinuity();traces.View(cover);
                foreach(var item in reverseStart?new[]{right,left}:new[]{left,right})
                    traces.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),memory);
                foreach(double t in new[]{201.0,201.3,201.6,201.9,202.2}){
                    var frame=CoverFrame(t,0);traces.View(frame);
                    var pair=t<201.5?new[]{hueOnly,shapeOnly}:new[]{left,changed};
                    if(reverseReturn)Array.Reverse(pair);
                    traces.Sample(pair,frame.At,memory);
                    if(t<201.9&&memory.Classes.Count!=0)throw new Exception("İki ayrı nesne tek görünümde birleştirildi");
                }
                if(!memory.Valid()||memory.Colours.Single().Matches!=1||memory.Outlines.Single().Matches!=0||
                    memory.Classes.Single().Matches!=.5||memory.Areas.Single().Evidence!=1||
                    memory.Colours.Concat(memory.Outlines).Concat(memory.Classes).Any(e=>e.Evidence!=1))
                    throw new Exception("Birlikte örtülen nesneler gecikmeyle ayrı olaylara dönüştü");
                count++;
            }
            Check(count==4,"Birlikte örtülen iki nesne ayrı zamanlarda netleşince her özellik aynı olaydan bir kez öğreniliyor");
        }
        static void BlinkCoverMemoryChecks(){
            var item=CoverItem(41,0,1);
            foreach(var mode in new[]{"still covered","uncovered during blink","partial cover","long closure","camera interrupted","reveal interrupted"}){
                var traces=new CoveredObjects();var memory=new ObjectContinuity();
                var cover=CoverFrame(200,mode=="partial cover"?.035:.14);
                traces.View(cover);
                traces.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),memory);
                if(mode=="reveal interrupted"){
                    var early=CoverFrame(200.05,0);
                    traces.View(early);traces.Sample(new[]{item},early.At,memory);
                }
                var blink=CoverFrame(200.10,0,0,1);
                traces.View(blink);
                if(mode=="camera interrupted")traces.View(null);
                traces.Sample(new[]{item},blink.At,memory);
                if(traces.Hidden(blink.At).Length>0||memory.Outlines.Count>0)throw new Exception("Kapalı göz yeni görsel kanıt verdi");
                double openAt=mode=="long closure"?202:200.27;
                if(mode=="still covered"){
                    var reopened=CoverFrame(openAt,.14);traces.View(reopened);
                    if(!traces.Hidden(reopened.At).Contains(41))throw new Exception("Göz açılırken örtülü nesnenin izi kayboldu");
                }
                var reveal=CoverFrame(openAt+.1,0);traces.View(reveal);traces.Sample(new[]{item},reveal.At,memory);
                if(memory.Outlines.Count>0)throw new Exception("Tek görünüm karşılaştırmaya yetti");
                var second=CoverFrame(openAt+.4,0);traces.View(second);traces.Sample(new[]{item},second.At,memory);
                bool comparable=mode=="still covered"||mode=="uncovered during blink";
                Check(memory.Outlines.Count==(comparable?1:0)&&memory.Classes.Count==(comparable?1:0),
                    "Kırpma sırasında görsel kanıt yalnız açık göz ölçümlerinden geliyor · "+mode);
            }
        }
        static void ColourReturnChecks(string dir){
            var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
            var store=new Store(dir);
            foreach(var mode in new[]{"match","changed","unstable","low chroma","two candidates","shape changed"}){
                double start=bird.ObservationTime+5;
                var before=CoverItem(41,0,1);
                var after=CoverItem(41,mode=="changed"?1:mode=="low chroma"?4:0,2);
                if(mode!="shape changed"){before.Contour=null;after.Contour=null;}
                var confirms=mode=="unstable"?CoverItem(41,1,2):after;
                if(mode=="unstable")confirms.Contour=null;
                var previous=memory.Colours.SingleOrDefault();
                double n=previous==null?0:previous.Evidence,hits=previous==null?0:previous.Matches;
                double loss=previous==null?0:previous.Loss,forecast=memory.PredictColour(41);
                Action<double,double> look=(at,radius)=>{At(bird,start+at);scene.RestrictSight(CoverFrame(start+at,radius),bird);};
                scene.NewCameraSeries(bird.ObservationTime);
                look(0,0);CameraView(bird,new[]{before});look(1.25,0);CameraView(bird,new[]{before});
                look(1.5,.14);look(2.2,.14);look(2.6,0);
                look(3,0);CameraView(bird,mode=="two candidates"?new[]{after,CoverItem(55,0,1)}:new[]{after});
                look(4.25,0);CameraView(bird,new[]{confirms});
                if(mode=="match"||mode=="changed"||mode=="shape changed"){
                    double hit=mode=="changed"?0:1;
                    n=.95*n+1;hits=.95*hits+hit;loss=.95*loss+Math.Pow(hit-forecast,2);
                }
                var score=memory.Colours.Single();
                Check(Near(score.Evidence,n)&&Near(score.Matches,hits)&&Near(score.Loss,loss)&&
                    (mode=="shape changed"?memory.Classes.Single().Matches==0&&memory.Outlines.Single().Matches==0:
                    memory.Classes.Count==0&&memory.Outlines.Count==0),"Yeniden görülen renk ayrı değerlendirildi · "+mode);
                if(mode=="match"){
                    store.Save(bird);var saved=Store.Read(store.FileName).Mind.Vision.Continuity;
                    Check(saved.Classes.Count==0&&Near(saved.PredictColour(41),memory.PredictColour(41)),
                        "Tek başına renk kanıtı sonraki oturuma aktarılıyor");
                }
            }
            // Only the return history is absent in this older format. The
            // separate visual vocabulary also has a bank named Colours.
            store.Save(bird);var xml=XDocument.Load(store.FileName);
            xml.Descendants("Continuity").Single().Elements("Colours").Remove();xml.Save(store.FileName);
            var prior=Store.Read(store.FileName);var old=prior.Mind.Vision.Continuity;
            Check(prior.Mind.Language.VisualCodes.Colours.Count==bird.Mind.Language.VisualCodes.Colours.Count&&
                old.Classes.Count==1&&old.Outlines.Count==1&&old.Colours.Count==0&&Near(old.PredictColour(41),.5),
                "Eski kayıttan ayrı renk karşılaşması türetilmiyor");
        }
        static void OutlineReturnChecks(string dir){
            var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Vision.Continuity;
            var grey=CoverItem(41,4,1);var greyTriangle=CoverItem(41,4,2);var blue=CoverItem(41,1,1);
            var store=new Store(dir);
            double count=0,hits=0,loss=0;
            for(int trial=0;trial<5;trial++){
                double start=100+20*trial;
                var before=trial==3?blue:grey;var after=trial==1?greyTriangle:trial==2?blue:grey;
                Action<double,double> look=(at,radius)=>{At(b,start+at);scene.RestrictSight(CoverFrame(start+at,radius),b);};
                scene.NewCameraSeries(b.ObservationTime);
                look(0,0);CameraView(b,new[]{before});look(1.25,0);CameraView(b,new[]{before});
                double expectation=memory.PredictOutline(41);
                look(1.5,.14);look(2.2,.14);look(2.6,0);
                look(3.0,0);CameraView(b,new[]{after});CameraView(b,new[]{after});
                look(4.25,0);CameraView(b,new[]{trial==4?greyTriangle:after});
                if(trial<4){
                    double hit=trial==1?0:1;
                    count=.95*count+1;hits=.95*hits+hit;loss=.95*loss+Math.Pow(hit-expectation,2);
                }
                var record=memory.Outlines.Single();
                if(memory.Classes.Count!=0||!Near(record.Evidence,count)||!Near(record.Matches,hits)||!Near(record.Loss,loss))
                    throw new Exception("Dış hat ve renk kanıtları karıştı · "+trial);
            }
            Check(memory.Valid()&&memory.Outlines.Count==1,"Gri nesnenin görünümü, renk kanıtı türetilmeden ve kararsız dönüş bir daha sayılmadan dış hattıyla sınanıyor");
            store.Save(b);var restored=Store.Read(store.FileName).Mind.Vision.Continuity;
            Check(restored.Classes.Count==0&&Near(restored.PredictOutline(41),memory.PredictOutline(41)),
                "Tek başına ölçülen dış hat belleği sonraki oturuma geçiyor");
            memory.Score(41,true,.5);store.Save(b);
            var doc=XDocument.Load(store.FileName);doc.Descendants("Outlines").Remove();doc.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Vision.Continuity;
            Check(legacy.Classes.Count==1&&legacy.Outlines.Count==0&&Near(legacy.PredictOutline(41),.5),
                "Eski kaydın renk ve biçim deneyimi korunuyor, ayrı dış hat denemeleri geriye dönük üretilmiyor");
        }
    }
}
