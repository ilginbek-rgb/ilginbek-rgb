using System;
using System.Linq;
using System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static void RevealPlaceChecks(){
            var bird=Fresh();var cam=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
            var control=Fresh();var parallel=control.Attention.Language;
            int comparisons=0;
            var original=CoverItem(41,0,1);var other=CoverItem(41,0,0);
            Action<double,bool> look=(at,covered)=>{
                At(bird,at);At(control,at);
                var frame=CoverFrame(at,covered?.37:0);
                cam.RestrictSight(frame,bird);parallel.RestrictSight(frame,control);
            };
            Action<RoomItem[]> see=items=>{
                CameraView(bird,items);CameraView(control,items);
                if(bird.Seed!=control.Seed||bird.Action!=control.Action||bird.Mind.Intention!=control.Mind.Intention||
                    cam.AttendedObject(bird,bird.ObservationTime)!=parallel.AttendedObject(control,control.ObservationTime))
                    throw new Exception("Yer belleği aynı görüntülerde karar akışını değiştirdi");
                comparisons++;
            };
            Func<int,bool,bool,double?> visit=(index,right,match)=>{
                // The ordinary visible-object pathway can consume randomness.
                // Keep both streams intact except for prior position evidence.
                parallel.Covered.Clear();
                double start=100+index*4;
                int x=(right?90:26)+(index<32?0:4);
                original.Bounds=other.Bounds=new Rectangle(x,34,28,24);
                var before=new[]{original};
                look(start,false);see(before);see(before);
                look(start+.6,false);see(before);
                look(start+.8,true);look(start+1.4,true);
                var stamp=CameraEpoch.AddSeconds(start+1.4);
                var estimate=cam.Covered.HiddenAppearanceForecast(41,stamp);
                if(cam.VisibleKinds(bird.ObservationTime).Length!=0||!cam.Covered.Hidden(stamp).Contains(41))
                    throw new Exception("Örtülen nesne görünür kümeye karıştı");
                for(int j=0;j<4;j++){
                    look(start+1.4,true);
                    if(estimate!=cam.Covered.HiddenAppearanceForecast(41,stamp.AddMilliseconds(200)))
                        throw new Exception("Tekrar okuma konum kestirimini değiştirdi");
                }
                var after=new[]{match?original:other};
                look(start+1.6,false);see(after);see(after);
                if(cam.Covered.HiddenAppearanceForecast(41,CameraEpoch.AddSeconds(start+1.6)).HasValue||
                    (index==0?memory.RevealTimings.Count!=0:!Near(memory.RevealTimings.Single().Mass,20*(1-Math.Pow(.95,index)))))
                    throw new Exception("İlk ölçümden tamamlanmış bir dönüş oluşturuldu");
                look(start+1.9,false);see(after);see(after);
                if(!memory.Valid()||!Near(memory.RevealTimings.Single().Mass,20*(1-Math.Pow(.95,index+1))))
                    throw new Exception("Örtülme tek karşılaştırma olarak sayılmadı");
                return estimate;
            };
            int correct=0;
            for(int i=0;i<40;i++){
                bool right=i%2==0;
                var p=visit(i,right,right);
                if(i<8&&p.HasValue)throw new Exception("Yer bilgisi yeterli karşı örnek olmadan tahmin sağladı");
                if(i>=32&&(right?p>.85:p<.15))correct++;
            }
            Check(correct==8&&!memory.TimingAtCover(41).Supported&&memory.RevealTimings.Single().Contexts.Count==1,
                "Aynı süre ve renkte, yeni komşu konumlarda farklı geri dönüşler kamera yolunda ayrışıyor");
            Check(comparisons==280,
                "Örtülü nesneye ilişkin yer beklentisi eylem, niyet veya karar üretecini değiştirmiyor");
            var surprise=visit(40,true,false);
            var next=visit(41,true,true);
            Check(surprise>.85&&next>.75&&next<surprise,
                "Tek beklenmedik dönüş yer bağını silmeden güveni azaltıyor");
            int reversed=0;bool paused=false;
            for(int i=42;i<86;i++){
                bool right=i%2==0;
                var p=visit(i,right,!right);
                if(!p.HasValue)paused=true;
                if(i>=78&&(right?p<.15:p>.85))reversed++;
            }
            Check(paused&&reversed==8,"Kalıcı tersine dönüşte eski yer beklentisi geri çekiliyor ve yeni yön bağımsız kanıt topluyor");
            cam.NewCameraSeries(bird.ObservationTime);
            parallel.NewCameraSeries(control.ObservationTime);
            Check(!visit(86,true,false).HasValue&&memory.RevealTimings.Count==1,
                "Kamera dizisi değişince konum belleği ayrılıyor, genel örtülme geçmişi kalıyor");
            GeometryClockChecks();
            PlaceEvidenceChecks();
            SizePlaceEvidence();
            TransferAcrossSizes();
            TransferAcrossSites();
            SizePlaceCameraPath();
            OutlineReturnContrast();
            OutlineReturnCamera();
        }

        static void OutlineReturnContrast(){
            var a=CoverItem(41,0,0);var b=CoverItem(41,0,1);var c=CoverItem(41,0,2);
            int channel=ColourPrediction.Region(a.Attributes);
            double clock=RevealPrediction.Clock(.65);
            int[] order={0,1,1,0,1,0,0,1,0,1,1,0};
            int correct=0,withheld=0;
            foreach(string cue in new[]{"shape","levels","reverse","cycle","block","common","rival",
                "site","size","time","middle","third","channel"}){
                var map=new RevealPlace();map.Grid(144,96,CameraEpoch);
                bool interrupted=false;
                for(int i=0;i<96;i++){
                    bool first=cue=="cycle"?i%2==0:cue=="block"?(i/12)%2==0:order[i%order.Length]==0;
                    var item=cue=="third"&&i%8==0?c:first?a:b;
                    SetCoverSize(item,first&&cue=="site"?70:60,first&&cue=="size"?34:28,24);
                    double t=clock;
                    if(cue=="levels")t+=i%6<3?.025:-.025;
                    if(cue=="time"&&first)t+=.025;
                    if(cue=="middle"&&(first^(i%10==0)))t+=i%4<2?.03:-.03;
                    bool hit=cue=="common"||first;
                    if(cue=="middle")hit=t!=clock;
                    if(cue=="reverse"&&i>=32)hit=!hit;
                    var trial=map.Start(item,item,channel+(first&&cue=="channel"?1:0),CameraEpoch.AddSeconds(3*i));
                    var p=trial.Estimate(t);
                    if(i<8&&p.HasValue)throw new Exception("Dış hat kendi sonucundan kanıt aldı");
                    if(cue=="reverse"&&i>=34&&i<56&&!p.HasValue)interrupted=true;
                    if(i>=80){
                        if(cue=="shape"||cue=="levels"||cue=="reverse"){
                            if(hit?p>.85:p<.15)correct++;
                            else throw new Exception("Dış hat yönü öğrenilemedi "+cue);
                        }else if(!p.HasValue)withheld++;
                        else throw new Exception("Karışık dış hat kanıtı "+cue);
                    }
                    trial.Finish(t,hit,.5,cue=="rival"?(double?)(hit?.99:.01):null);
                    trial.Finish(t,!hit,.5,null);
                    if(trial.Estimate(t)!=p)throw new Exception("Sonuç önceki dış hat tahminini değiştirdi");
                }
                if(cue=="reverse")Check(interrupted,"Dönüş ilişkisi tersine döndüğünde önceki dış hat desteği geri çekiliyor");
                if(cue!="shape")continue;
                var at=CameraEpoch.AddSeconds(300);
                var frozen=map.Start(a,a,channel,at);
                var uncertain=CoverItem(41,0,0);SetCoverSize(uncertain,60,28,24);
                for(int j=0;j<Silhouette.Width;j++)uncertain.Contour[j]+=.34*(b.Contour[j]-a.Contour[j]);
                var trialWithSpread=map.Start(uncertain,a,channel,at);
                Check(frozen.Estimate(clock)>.9&&trialWithSpread!=null&&!trialWithSpread.Estimate(clock).HasValue&&
                    !frozen.Estimate(clock+.005).HasValue,
                    "İki ölçümün belirsizliği biçim ayrımını kapatınca veya süre görülmemişse tahmin verilmiyor");
                SetCoverSize(c,60,28,24);
                map.Start(c,c,channel,at).Finish(clock+.2,true,.5,null);
                bool separate=map.Start(a,a,channel,at.AddSeconds(3)).Estimate(clock)>.9;
                map.Start(c,c,channel,at.AddSeconds(3)).Finish(clock,true,.5,null);
                Check(separate&&!map.Start(a,a,channel,at.AddSeconds(6)).Estimate(clock).HasValue,
                    "Üçüncü dış hat yalnız karşılaştırılabilir sürede iki biçim arasındaki ayrımı kesiyor");
                map.Grid(160,96,at);
                Check(!map.Start(a,a,channel,at).Estimate(clock).HasValue&&frozen.Estimate(clock)>.9,
                    "Izgara değişince geçici dış hat karşılaştırması ayrılıyor, önceki tahmin sabit kalıyor");
            }
            Check(correct==48,"Aynı yerde iki farklı dış hat için sabit ve değişken sürelerde görünüm beklentisi ayrılıyor");
            Check(withheld==160,"Sıra, yer, boyut, renk, süre, üçüncü biçim ve güçlü rakipler dış hat kanıtı üretmiyor");
        }

        static void OutlineReturnCamera(){
            var b=Fresh();var cam=b.Attention.Language;var memory=b.Mind.Vision.Continuity;
            var control=Fresh();var parallel=control.Attention.Language;
            var originals=new[]{CoverItem(41,0,0),CoverItem(41,0,1)};
            var novel=new[]{Cutout(41,0,0,68),Cutout(41,0,1,68)};
            var third=CoverItem(41,0,2);
            Action<double,bool> look=(at,covered)=>{
                At(b,at);At(control,at);
                var frame=CoverFrame(at,covered?.37:0);
                cam.RestrictSight(frame,b);parallel.RestrictSight(frame,control);
            };
            int checks=0,correct=0;
            Action<RoomItem[]> see=items=>{
                CameraView(b,items);CameraView(control,items);
                if(b.Seed!=control.Seed||b.Action!=control.Action||b.Target!=control.Target||
                    b.Mind.Intention!=control.Mind.Intention||cam.AttendedObject(b,b.ObservationTime)!=
                    parallel.AttendedObject(control,control.ObservationTime))
                    throw new Exception("Dış hat beklentisi karar akışına karıştı");
                checks++;
            };
            int[] order={0,1,1,0,1,0,0,1,0,1,1,0};
            for(int n=0;n<64;n++){
                parallel.Covered.Clear();
                int index=order[n%order.Length],x=n>=48?71:70;
                var item=(n<48?originals:novel)[index];
                SetCoverSize(item,x,28,24);SetCoverSize(third,x,28,24);
                var before=new[]{item};var after=new[]{index==0?item:third};
                double at=100+n*4;
                look(at,false);see(before);look(at+.6,false);see(before);
                look(at+.8,true);look(at+1.4,true);
                var stamp=CameraEpoch.AddSeconds(at+1.4);
                var p=cam.Covered.HiddenAppearanceForecast(41,stamp);
                if(!cam.Covered.Hidden(stamp).Contains(41)||cam.VisibleKinds(b.ObservationTime).Length!=0||
                    cam.Covered.HiddenAppearanceForecast(41,stamp)!=p)
                    throw new Exception("Beklenti görünürlüğü veya tekrar okuma tahmini değiştirdi");
                if(n>=48&&(index==0?p>.85:p<.15))correct++;
                look(at+1.6,false);see(after);
                look(at+1.9,false);see(after);
            }
            Check(correct==16&&memory.Valid()&&Near(memory.RevealTimings.Single().Mass,20*(1-Math.Pow(.95,64))),
                "Kamera yolunda 16 yeni kesitte biçim beklentisi korunuyor ve her örtü bir kez sayılıyor");
            Check(checks==256,"Dış hat beklentisi 256 görüntüde dikkat, hedef, niyet, eylem ve rastgele sayı durumunu değiştirmiyor");
        }

        static void SetCoverSize(RoomItem item,int x,int w,int h){
            item.Bounds=new Rectangle(x-w/2,46-h/2,w,h);
            item.VisibleExtent=new SizeF(w/144f,h/96f);
        }

        static void SizePlaceEvidence(){
            var item=CoverItem(41,0,1);var earlier=CoverItem(41,0,1);
            int hue=ColourPrediction.Region(item.Attributes);
            double clock=RevealPrediction.Clock(.65);
            var map=new RevealPlace();map.Grid(144,96,CameraEpoch);
            SetCoverSize(item,50,24,20);
            SetCoverSize(earlier,50,26,22);
            bool touch=map.Start(earlier,item,hue,CameraEpoch)!=null;
            SetCoverSize(earlier,50,27,22);
            Check(touch&&map.Start(earlier,item,hue,CameraEpoch)==null,
                "Örtü öncesinde iki ölçümün piksel aralıkları kesişmeli");
            int abstained=0;
            foreach(string cue in new[]{"size","coupled","width","ratio","uncertain","shift","time","rival"}){
                map.Clear();
                for(int i=0;i<64;i++){
                    bool large=i%2==0;
                    int x=!large?40:cue=="coupled"?104:cue=="shift"?56:40;
                    int w=!large?24:cue=="uncertain"?26:cue=="ratio"?36:cue=="size"?42:30;
                    int h=!large||cue=="width"?20:cue=="uncertain"?22:cue=="ratio"?23:cue=="size"?35:25;
                    SetCoverSize(item,x,w,h);
                    var trial=map.Start(item,item,hue,CameraEpoch.AddSeconds(3*i));
                    double time=clock+(cue=="time"&&large ? .035 : 0);
                    var predicted=trial.Estimate(time);
                    if(i>=56&&cue!="size"&&cue!="coupled"&&!predicted.HasValue)abstained++;
                    if(predicted.HasValue&&(i<8||cue!="size"))
                        throw new Exception("Yetersiz kanıttan konum veya boyut beklentisi üretildi · "+cue);
                    trial.Finish(time,large,.5,cue=="rival"?(double?)(large?.99:.01):null);
                    trial.Finish(time,!large,.5,null);
                    if(trial.Estimate(time)!=predicted)throw new Exception("Sonuç ilk beklentiyi değiştirdi");
                }
                var end=CameraEpoch.AddSeconds(200);
                SetCoverSize(item,43,25,21);
                var small=map.Start(item,item,hue,end);
                SetCoverSize(item,43,cue=="size"?41:30,cue=="size"?34:25);
                var big=map.Start(item,item,hue,end);
                if(cue=="size"){
                    Check(small.Estimate(clock)<.1&&big.Estimate(clock)>.9&&
                        !big.Estimate(clock+.01).HasValue,
                        "Aynı yerdeki iki görünür büyüklük yeni piksel ölçülerine aktarılıyor, yeni süreye taşmıyor");
                    map.Grid(160,96,end);
                    Check(!map.Start(item,item,hue,end).Estimate(clock).HasValue&&big.Estimate(clock)>.9,
                        "Izgara değişince boyut kanıtı temizleniyor, önceki tahmin kendi geçmişini koruyor");
                }else if(cue=="coupled"){
                    SetCoverSize(item,104,24,20);
                    Check(!small.Estimate(clock).HasValue&&!big.Estimate(clock).HasValue&&
                        !map.Start(item,item,hue,end).Estimate(clock).HasValue,
                        "Yer ve boyut hep birlikte değiştiğinde ikisi ayrıştırılmış sayılmıyor");
                }
            }
            Check(abstained==48,
                "Tek kenar, en boy oranı değişimi, ölçüm belirsizliği, kaymış merkez, farklı süre ve güçlü rakip ayrılıyor");
        }

        static void TransferAcrossSizes(){
            var item=CoverItem(41,0,1);
            int hue=ColourPrediction.Region(item.Attributes);
            double clock=RevealPrediction.Clock(.65);
            int confirmed=0,withheld=0;
            foreach(string cue in new[]{"consistent","reversed","rival","oneSite"}){
                var map=new RevealPlace();map.Grid(144,96,CameraEpoch);
                for(int n=0;n<46;n++){
                    bool big=n>=32,right=n%2==1||big&&cue=="oneSite";
                    bool same=big&&cue=="reversed"?!right:right;
                    SetCoverSize(item,right?101:41,big?30:24,big?25:20);
                    var trial=map.Start(item,item,hue,CameraEpoch.AddSeconds(3*n));
                    var p=trial.Estimate(clock);
                    if(big){
                        // The first four examples on each side permit
                        // comparison. Both sides must then predict a return.
                        if(n<42||cue!="consistent"){
                            if(!p.HasValue)withheld++;
                        }else if(right?p>.8:p<.2)confirmed++;
                    }
                    trial.Finish(clock,same,.5,big&&cue=="rival"?(double?)(same?.99:.01):null);
                }
            }
            Check(confirmed==4&&withheld==52,
                "Başka boyuttaki yer kanıtı ancak yeni boyutta iki bölge de bağımsız tahmin kazancı sağlarsa kullanılabiliyor");
        }

        static void TransferAcrossSites(){
            var item=CoverItem(41,0,1);
            int hue=ColourPrediction.Region(item.Attributes);
            double clock=RevealPrediction.Clock(.65);
            int transferred=0,withheld=0,restored=0;
            foreach(bool invert in new[]{false,true})
            foreach(string cue in new[]{"match","wide","opposite","newRival","oldRival","oneSize","unpaired",
                "changedPair","differentTime","timeBySize","third","drift","noSource","reverse"}){
                var map=new RevealPlace();map.Grid(144,96,CameraEpoch);
                RevealPlace.Trial first=null;
                double? frozen=null;
                for(int n=-32;n<18;n++){
                    bool source=n<0,big=n%2!=0;
                    if(source&&cue=="noSource")continue;
                    if(source&&cue=="oneSize")big=false;
                    int x=source?31:112;
                    if(source&&big&&cue=="unpaired")x=71;
                    if(source&&cue=="drift")x+=8*((n+32)%3);
                    bool smaller=cue=="match"||cue=="changedPair"&&source;
                    int w=!big?24:smaller?30:42,h=!big?20:smaller?25:35;
                    if(n==-12&&cue=="third"){w=31;h=26;}
                    SetCoverSize(item,x,w,h);
                    double time=clock+(source&&(cue=="differentTime"||big&&cue=="timeBySize")?.045:0);
                    var trial=map.Start(item,item,hue,CameraEpoch.AddSeconds(3*(32+n)));
                    var p=trial.Estimate(time);
                    bool initial=big^invert;
                    bool hit=initial^(source&&cue=="opposite"||cue=="reverse"&&n>=14);
                    if(n>=0){
                        // Local gains begin only after four returns of both
                        // sizes. Each side must then pass three fresh tests.
                        bool use=n>=14&&(cue=="match"||cue=="wide"||cue=="reverse"&&n==14);
                        if(p.HasValue!=use)throw new Exception("Bölgeler arası boyut kanıtı · "+cue+" "+n);
                        if(use){
                            double rate=(1+(initial?n/2:0))/(double)(2+n/2);
                            if(!Near(p.Value,rate)||trial.Estimate(time+.01).HasValue)
                                throw new Exception("Diğer bölgenin oranı veya süresi aktarıldı");
                            if(cue=="reverse")restored++;
                            else transferred++;
                        }else if(n>=14)withheld++;
                        if(n==14){first=trial;frozen=p;}
                    }
                    bool rival=source?cue=="oldRival":cue=="newRival";
                    trial.Finish(time,hit,.5,rival?(double?)(hit?.99:.01):null);
                }
                if(first.Estimate(clock)!=frozen)throw new Exception("Sonraki görünüm eski tahmini değiştirdi");
            }
            Check(transferred==16,"İki ayrı yerde doğrulanan boyut ayrımı yalnız güncel yerdeki başarı oranıyla aktarılır");
            Check(withheld==94,"Uyumsuz boyut, konum, süre, yön veya daha güçlü rakip varken erken tahmin yapılmaz");
            Check(restored==2,"Yeni bölgede ilk ters sonuçtan sonra erken boyut desteği geri çekilir, önceki tahmin korunur");
        }

        // The same size predicts opposite outcomes at two sites. Each site
        // on its own and each size on its own are uninformative.
        static void SizePlaceCameraPath(){
            var b=Fresh();var cam=b.Attention.Language;var memory=b.Mind.Vision.Continuity;
            var control=Fresh();var parallel=control.Attention.Language;
            var original=CoverItem(41,0,1);var other=CoverItem(41,0,0);
            Action<double,bool> look=(at,covered)=>{
                At(b,at);At(control,at);
                var frame=CoverFrame(at,covered?.37:0);
                cam.RestrictSight(frame,b);parallel.RestrictSight(frame,control);
            };
            Action<RoomItem[]> see=items=>{
                CameraView(b,items);CameraView(control,items);
                if(b.Seed!=control.Seed||b.Action!=control.Action||b.Target!=control.Target||
                    b.Mind.Intention!=control.Mind.Intention||cam.AttendedObject(b,b.ObservationTime)!=
                    parallel.AttendedObject(control,control.ObservationTime))
                    throw new Exception("Boyut beklentisi karar akışına karıştı");
            };
            int correct=0;
            for(int n=0;n<80;n++){
                parallel.Covered.Clear();
                bool right=n%2==0,large=n%4<2;
                bool same=large^right;
                int w=large?30:24,h=large?25:20,x=(right?104:40)+(n>=64?3:0);
                SetCoverSize(original,x,w,h);SetCoverSize(other,x,w,h);
                var before=new[]{original};var after=new[]{same?original:other};
                double at=100+n*4;
                look(at,false);see(before);look(at+.6,false);see(before);
                look(at+.8,true);look(at+1.4,true);
                var stamp=CameraEpoch.AddSeconds(at+1.4);
                var p=cam.Covered.HiddenAppearanceForecast(41,stamp);
                if(!cam.Covered.Hidden(stamp).Contains(41)||cam.VisibleKinds(b.ObservationTime).Length!=0||
                    cam.Covered.HiddenAppearanceForecast(41,stamp)!=p)
                    throw new Exception("Örtülü nesne görünür sayıldı veya okuma yeni kanıt üretti");
                if(n>=64&&(same?p>.85:p<.15))correct++;
                look(at+1.6,false);see(after);
                look(at+1.9,false);see(after);
            }
            Check(correct==16&&memory.Valid()&&Near(memory.RevealTimings.Single().Mass,20*(1-Math.Pow(.95,80))),
                "Renk ve dış hat beklentisi iki bölgede boyuta göre tersine dönebiliyor, her dönüş bir kez sayılıyor");
        }

        static void PlaceEvidenceChecks(){
            var a=CoverItem(41,0,1,25);var b=CoverItem(41,0,1,76);
            var clock=RevealPrediction.Clock(.65);
            var map=new RevealPlace();map.Grid(144,96,CameraEpoch);
            int colour=ColourPrediction.Region(a.Attributes);
            var other=CoverItem(41,0,1,34);
            bool consistent=map.Start(a,other,colour,CameraEpoch)==null&&map.Start(a,a,0,CameraEpoch)==null;
            a.Clipped=true;consistent&=map.Start(a,a,colour,CameraEpoch)==null;a.Clipped=false;
            Check(consistent,"Kararsız başlangıç yeri, eksik renk ve kesik nesne yer bağı oluşturmuyor");
            for(int i=0;i<40;i++){
                var item=i%2==0?a:b;
                var trial=map.Start(item,item,colour,CameraEpoch.AddSeconds(i*3));
                trial.Finish(clock,item==a,.5,null);
                trial.Finish(clock,item!=a,.5,null);
            }
            var end=CameraEpoch.AddSeconds(150);
            var old=map.Start(a,a,colour,end);
            var fresh=old.Estimate(clock);
            var unknown=CoverItem(42,0,1,25);
            Check(fresh>.9&&!old.Estimate(clock+.005).HasValue&&
                !map.Start(unknown,unknown,colour,end).Estimate(clock).HasValue&&
                !map.Start(a,a,colour+1,end).Estimate(clock).HasValue,
                "Aynı dönüş ikinci kez öğrenilmiyor, yeni süre, sınıf ve renge yer tahmini taşmıyor");
            var later=end.AddMinutes(31);
            Check(!map.Start(a,a,colour,later).Estimate(clock).HasValue&&old.Estimate(clock)==fresh,
                "Eski konum kanıtı zaman aşımına uğruyor, örtü başlangıcındaki tahmin sabit kalıyor");
            int guarded=0;
            foreach(string cue in new[]{"grid","time","pooled","common","single","overlap"}){
                map.Clear();
                for(int i=0;i<64;i++){
                    var item=i%2==0||cue=="single"?a:b;
                    double t=cue=="time"?clock+(item==a?.025:0):clock;
                    if(cue=="overlap")t=clock+((item==a)^(i%16<2)?.025:0);
                    bool hit=cue=="common"||item==a;
                    if(cue=="overlap")hit=t>clock;
                    var trial=map.Start(item,item,colour,CameraEpoch.AddSeconds(i*3));
                    trial.Finish(t,hit,.5,cue=="pooled"?(double?)(hit?.99:.01):null);
                }
                end=CameraEpoch.AddSeconds(200);
                if(cue=="grid"){
                    if(!(map.Start(a,a,colour,end).Estimate(clock)>.9))throw new Exception("Yer bağı kurulmadı");
                    map.Grid(160,96,end);
                }
                if(!map.Start(a,a,colour,end).Estimate(clock).HasValue)guarded++;
            }
            Check(guarded==6,"Izgara değişimi, tek konum, ortak sonuç, daha iyi genel tahmin ve süre karışması özel yer kanıtı vermiyor");
            map.Clear();
            var triangle=CoverItem(41,0,2,76);
            for(int i=0;i<48;i++){
                var item=i%2==0?a:triangle;
                var trial=map.Start(item,item,colour,CameraEpoch.AddSeconds(i*3));
                trial.Finish(clock,item==a,.5,null);
            }
            Check(map.Start(a,CoverItem(41,0,2,25),colour,end)==null&&
                !map.Start(a,a,colour,end).Estimate(clock).HasValue&&
                !map.Start(b,b,colour,end).Estimate(clock).HasValue,
                "İki bölge hep farklı biçimler içerdiğinde dış hat farkı konum kanıtı sayılmıyor");
        }
    }
}
