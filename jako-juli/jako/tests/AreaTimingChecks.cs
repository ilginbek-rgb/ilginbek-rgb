using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void AreaTimingChecks(){
            var bird=Fresh();var cam=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
            var control=Fresh();var parallel=control.Attention.Language;
            var original=AreaPatch(32);var smaller=AreaPatch(26);var larger=AreaPatch(40);
            int comparisons=0;
            Action<double,double,RoomItem> view=(when,radius,item)=>{
                At(bird,when);At(control,when);
                var frame=CoverFrame(when,radius);
                cam.RestrictSight(frame,bird);parallel.RestrictSight(frame,control);
                if(item!=null)for(int j=0;j<3;j++){
                    CameraView(bird,new[]{item});CameraView(control,new[]{item});
                }
                if(bird.Seed!=control.Seed||bird.Action!=control.Action||bird.Mind.Intention!=control.Mind.Intention||
                    cam.AttendedObject(bird,bird.ObservationTime)!=parallel.AttendedObject(control,control.ObservationTime))
                    throw new Exception("Örtülü nesnenin alan beklentisi karar akışını değiştirdi");
                comparisons++;
            };
            Func<int,bool,bool,double?> visit=(i,late,grow)=>{
                parallel.Covered.Clear();
                double start=100+5*i,end=start+(late?2.8:1.2);
                view(start,0,original);view(start+.6,0,original);
                view(start+.8,.36,null);view(start+1.2,.36,null);
                if(late){
                    view(start+2,.36,null);view(end,.36,null);
                }
                var stamp=CameraEpoch.AddSeconds(end);
                var expected=cam.Covered.HiddenAreaForecast(41,stamp);
                if(cam.VisibleKinds(bird.ObservationTime).Length!=0||!cam.Covered.Hidden(stamp).Contains(41)||
                    cam.Covered.HiddenAreaForecast(41,stamp.AddSeconds(2)).HasValue||
                    cam.Covered.HiddenAreaForecast(42,stamp).HasValue||
                    cam.Covered.HiddenAreaForecast(41,stamp.AddMilliseconds(500))!=expected)
                    throw new Exception("Görünürlük, sınıf veya okuyucunun saati alan tahminine karıştı");
                var after=grow?larger:smaller;
                view(end+.1,0,after);
                if(cam.Covered.HiddenAreaForecast(41,stamp.AddMilliseconds(100)).HasValue||
                    (i==0?memory.Areas.Count!=0:!Near(memory.Areas.Single().Evidence,20*(1-Math.Pow(.95,i)))))
                    throw new Exception("Tek görünümden alan öğrenildi");
                view(end+.4,0,after);
                if(!memory.Valid()||!Near(memory.Areas.Single().Evidence,20*(1-Math.Pow(.95,i+1))))
                    throw new Exception("Alan kanıtı örtülme sayısıyla uyuşmuyor");
                return expected;
            };
            int correct=0;
            for(int i=0;i<36;i++){
                bool late=i%2==1;
                var p=visit(i,late,late);
                if(i<6&&p.HasValue)throw new Exception("İlk ölçümler tek başına yeterli sayıldı");
                if(i>=28&&(late?p>.18:p<-.18))correct++;
            }
            Check(correct==8&&!memory.Areas.Single().Supported&&comparisons==252,
                "Kamera yolunda aynı boyuttan iki süreye göre farklı alan bekleniyor, tahmin görünürlük veya karar üretmiyor");
            var anomaly=visit(36,false,true);
            var next=visit(37,true,true);
            Check(anomaly<-.18&&next>.16,"Tek aykırı dönüş süre ve görünür alan bağını tersine çevirmiyor");
            int changed=0;bool withdrew=false;
            for(int i=38;i<80;i++){
                bool late=i%2==1;
                var p=visit(i,late,!late);
                if(!p.HasValue)withdrew=true;
                if(i>=72&&(late?p<-.18:p>.18))changed++;
            }
            Check(withdrew&&changed==8,"Kalıcı tersine dönüşten sonra yeni alan ilişkisi iki süre için de yeniden doğrulanıyor");
            cam.NewCameraSeries(bird.ObservationTime);parallel.NewCameraSeries(control.ObservationTime);
            Check(!visit(80,false,true).HasValue&&memory.Areas.Single().Evidence>19,
                "Kamera dizisi değişince süreye bağlı alan beklentisi çekiliyor, sınıf geçmişi korunuyor");
            InterruptedAreaTiming();
            AreaTimingEvidence();
        }

        static void InterruptedAreaTiming(){
            var before=AreaPatch(32);var small=AreaPatch(26);var large=AreaPatch(40);
            var neighbour=AreaPatch(24);neighbour.Bounds.Offset(32,0);
            int blocked=0;
            foreach(var mode in new[]{"good","closed","partial","gap","single","cropped","unknown","early","missing","pair"}){
                var mem=new ObjectContinuity();var trace=new CoveredObjects();
                for(int i=0;i<26;i++){
                    double start=400+6*i;
                    var first=CoverFrame(start,.36);
                    trace.View(first);trace.ObserveCover(before,before,first,mem);
                    if(mode=="pair")trace.ObserveCover(neighbour,neighbour,first,mem);
                    bool late=i%2==1;
                    double stop=start+(mode=="gap"?(late?2.2:1.55):late?2:.4);
                    if(mode=="partial")trace.View(CoverFrame(start+.1,.035));
                    if(mode=="closed")trace.View(CoverFrame(start+.1,.36,0,1));
                    if(late&&mode!="gap"&&mode!="single")trace.View(CoverFrame(start+1,.36));
                    if(mode!="single")trace.View(CoverFrame(stop,.36));
                    var after=late?large:small;
                    if(mode=="cropped")after=after.WithoutFullExtent();
                    var a=CoverFrame(stop+.1,0);trace.View(a);
                    var seen=mode=="pair"?new[]{after,neighbour.WithoutFullExtent()}:new[]{after};
                    for(int j=0;j<6;j++)trace.Sample(seen,a.At,mem);
                    var b=CoverFrame(stop+(mode=="early"?.299:.4),0);trace.View(b);
                    if(mode=="unknown")trace.Sample(new RoomItem[0],b.At,mem);
                    else if(mode!="missing")trace.Sample(seen,b.At,mem);
                }
                var cover=CoverFrame(600,.36);trace.View(cover);trace.ObserveCover(before,before,cover,mem);
                if(mode=="gap")trace.View(CoverFrame(600.8,.36));
                var end=CoverFrame(mode=="gap"?601.55:600.4,.36);trace.View(end);
                var p=trace.HiddenAreaForecast(41,end.At);
                if(!mem.Valid()||(mode=="good"?!(p<-.18):p.HasValue))throw new Exception("Eksik alan dönüşü · "+mode);
                if((mode=="pair"||mode=="gap"||mode=="closed"||mode=="partial")&&
                    (mem.Areas.Count!=1||mem.Areas[0].Evidence<14))
                    throw new Exception("Süre kullanılamayınca genel alan kanıtı kayboldu · "+mode);
                if(!p.HasValue)blocked++;
            }
            Check(blocked==9,"Göz kırpma, ara, tek veya kesik örtü, eş nesneler, kırpılma ve eksik doğrulamalar süreye alan sonucu bağlamıyor");
        }

        static void AreaTimingEvidence(){
            var bank=new AreaTiming();var bounds=AreaPatch(32).ExtentRange;
            bank.Grid(144,96,CameraEpoch);
            Func<int,AreaTiming.Trial> start=i=>bank.Start(41,bounds,CameraEpoch.AddSeconds(4*i));
            for(int i=0;i<48;i++){
                var t=start(i);bool late=i%2==1;
                for(int j=0;j<8;j++)t.Finish(late?2:.4,late?.22:-.2,0,null);
            }
            var frozen=start(48);
            Check(Near(frozen.Prior.Mass,20*(1-Math.Pow(.95,48)))&&frozen.Estimate(.4)<-.18&&frozen.Estimate(2)>.18&&
                !frozen.Estimate(1).HasValue&&!frozen.Estimate(.3).HasValue&&!frozen.Estimate(2.1).HasValue&&
                !bank.Start(41,AreaPatch(36).ExtentRange,frozen.At).Estimate(2).HasValue,
                "Aynı karşılaşma bir kez sayılıyor, boş zaman aralığına veya başka ölçüye genelleme yapılmıyor");
            for(int i=49;i<97;i++)start(i).Finish(i%2==1?2:.4,i%2==1?-.22:.2,0,null);
            Check(frozen.Estimate(2)>.18&&start(97).Estimate(2)<-.18,
                "Alan tahmini örtülme öncesine ait deneyimde sabit, sonraki değişim eski tahmine sızmıyor");
            bank.Grid(288,192,CameraEpoch.AddSeconds(390));
            bank.Grid(144,96,CameraEpoch.AddSeconds(391));
            Check(!start(99).Estimate(2).HasValue,"Görüntü boyutu değişip geri gelse de eski süre ve alan ilişkisi kullanılmıyor");
            for(int i=100;i<160;i++){
                bool late=i%2==1;double change=late?.22:-.2;
                start(i).Finish(late?2:.4,change,0,change);
            }
            Check(!start(160).Prior.Supported,
                "Başlangıç boyutu değişimi zaten açıklıyorsa süreye ikinci kez kanıt verilmiyor");
            bank.Clear();
            for(int i=161;i<209;i++)start(i).Finish(i%2==1?2:.4,i%2==1?.22:-.2,0,null);
            Check(start(209).Estimate(2)>.18&&start(659).Prior.Mass==0,
                "Yarım saat kullanılmayan ölçüdeki zaman ilişkisi yeni karşılaşmaya taşınmıyor");
        }
    }
}
