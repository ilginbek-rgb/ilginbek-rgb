using System;
using System.IO;

namespace Tunek
{
    public static partial class Checks
    {
        static void InterruptionChecks(string dir){
            TransportAgeChecks();
            BufferAdmissionChecks();
            CameraDeliveryChecks();
            ObservationGapChecks();
            ClockBoundaryEvidence();
            var now=new DateTime(2026,12,11,1,2,3,DateTimeKind.Utc);
            var stamps=new[]{DateTime.MinValue,now.AddTicks(1),now,now.AddTicks(-15999999),now.AddTicks(-16000000),
                now.AddTicks(-16000001),now.AddTicks(-29999999),now.AddTicks(-30000000),now.AddTicks(-30000001)};
            int n=0,changed=0;
            foreach(bool permitted in new[]{false,true})foreach(bool camera in new[]{false,true})
            foreach(bool microphone in new[]{false,true})foreach(var frame in stamps)foreach(var buffer in stamps){
                // Independent reference: the original freshness condition.
                bool previous=permitted&&camera&&microphone&&now>=frame&&now>=buffer&&
                    (now-frame).TotalSeconds<3&&(now-buffer).TotalSeconds<1.6;
                var issue=Presence.Inspect(permitted,camera,microphone,frame,buffer,now);
                if(previous!=(issue==StreamIssue.None)||previous!=Presence.Ready(permitted,camera,microphone,frame,buffer,now))changed++;
                n++;
            }
            Check(n==648&&changed==0,"648 yapay akışta kesinti tanısı izin ve güncellik koşullarını değiştirmiyor");
            var old=now.AddSeconds(-4);var ahead=now.AddTicks(1);var none=DateTime.MinValue;
            Func<DateTime,DateTime,StreamIssue> inspect=(a,b)=>Presence.Inspect(true,true,true,a,b,now);
            Check(inspect(old,now)==StreamIssue.CameraStale&&inspect(now,old)==StreamIssue.MicrophoneStale&&
                inspect(old,old)==(StreamIssue.CameraStale|StreamIssue.MicrophoneStale)&&
                inspect(none,ahead)==(StreamIssue.CameraMissing|StreamIssue.MicrophoneClockAhead)&&
                inspect(ahead,none)==(StreamIssue.CameraClockAhead|StreamIssue.MicrophoneMissing)&&
                Presence.Inspect(true,false,false,none,none,now)==(StreamIssue.CameraInactive|StreamIssue.MicrophoneInactive)&&
                Presence.Inspect(false,false,false,none,none,now)==StreamIssue.NoPermission,
                "Geç kalan, hiç gelmeyen, kapanan ve ileri saatli akışlar aynı anda ayrı tanınıyor");
            string folder=Path.Combine(dir,"akis-sinamasi-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,"last-interruption.txt");
            try{
                Presence.RecordInterruption(folder,StreamIssue.NoPermission);
                Presence.RecordInterruption(folder,StreamIssue.None);
                bool clean=!File.Exists(file);
                Presence.RecordInterruption(folder,inspect(old,old));
                bool retained=File.ReadAllText(file)=="CameraStale, MicrophoneStale";
                using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){
                    Presence.RecordInterruption(folder,StreamIssue.CameraStartup);
                }
                retained&=File.ReadAllText(file)=="CameraStale, MicrophoneStale";
                Presence.RecordInterruption(folder,StreamIssue.AudioProcessing);
                Presence.RecordInterruption(folder,StreamIssue.None);
                Check(clean&&retained&&File.ReadAllText(file)=="AudioProcessing"&&Directory.GetFiles(folder).Length==1,
                    "Tek kesinti kodu güncelleniyor, dosya kilidi kapanışı engellemiyor, normal durumda kayıt oluşmuyor");
            }finally{
                if(File.Exists(file))File.Delete(file);
                Directory.Delete(folder);
            }
        }
        static void TransportAgeChecks(){
            const long ms=TimeSpan.TicksPerMillisecond;
            var old=CameraEpoch.AddHours(3);
            int paths=0;
            foreach(long baseTick in new[]{1L,100000000000000L})
            foreach(int shift in new[]{-60000,-1052,-1,0,1,1052,60000})
            foreach(bool heardAfter in new[]{false,true}){
                var clock=new CameraTimeline();
                using(var ear=new Hearing()){
                    if(!clock.TrySample(baseTick)||clock.LastReceipt!=0||ear.LastReceipt!=0||
                        Presence.InspectTransport(true,true,true,0,0,baseTick)!=(StreamIssue.CameraMissing|StreamIssue.MicrophoneMissing))
                        throw new Exception("Aygıtın açılması veri gelişi sayıldı");
                    clock.Received(old,baseTick);
                    ear.NoteBuffer(640,old,baseTick,100,true);
                    var changed=old.AddMilliseconds(100+shift);
                    if(heardAfter)ear.NoteBuffer(320,changed,baseTick+100*ms,100.1,true);
                    if(shift==-1052&&heardAfter&&Presence.Inspect(true,true,true,clock.LastDelivery,ear.LastBuffer,changed)!=StreamIssue.CameraClockAhead)
                        throw new Exception("Eski saat karşılaştırması yeniden kurulamadı");
                    if(Presence.InspectTransport(true,true,true,clock.LastReceipt,ear.LastReceipt,baseTick+100*ms)!=StreamIssue.None)
                        throw new Exception("Duvar saati güncel akışı kesti");
                    long next=baseTick+220*ms;
                    if(clock.TrySample(next-1)||!clock.TrySample(next)||clock.TrySample(next))
                        throw new Exception("Kare aralığı duvar saatine kaydı");
                    var current=changed.AddMilliseconds(120);
                    clock.Received(current,next);
                    clock.Received(old,baseTick);
                    ear.NoteBuffer(640,current,next,100.22,true);
                    ear.NoteBuffer(0,current.AddSeconds(5),next+5000*ms,105.22,true);
                    if(clock.LastReceipt!=next||clock.LastDelivery!=current||ear.LastBuffer!=current||ear.LastReceipt!=next)
                        throw new Exception("Geç teslim veya boş tampon aygıt saatini ilerletti");
                    foreach(long delta in new[]{-1L,0,1600*ms-1,1600*ms,1600*ms+1,3000*ms-1,3000*ms,3000*ms+1}){
                        long now=next+delta;
                        var status=Presence.InspectTransport(true,true,true,clock.LastReceipt,ear.LastReceipt,now);
                        var expected=Presence.Inspect(true,true,true,current,current,current.AddTicks(delta));
                        if(status!=expected||Presence.InspectTransport(false,true,true,next,next,now)!=StreamIssue.NoPermission)
                            throw new Exception("Aygıt zaman aşımı veya izin kontrolü değişti");
                        paths++;
                    }
                    var later=next+3000*ms;
                    ear.NoteBuffer(640,current.AddSeconds(3),later,103.22,false);
                    if(Presence.InspectTransport(true,true,true,clock.LastReceipt,ear.LastReceipt,later)!=StreamIssue.CameraStale||
                        Presence.InspectTransport(true,true,true,later,next,later)!=StreamIssue.MicrophoneStale||
                        Presence.Continuous(new FaceObservation(103.2,1),ear.LastTimedAt,103.23))
                        throw new Exception("Bir aygıtın akışı diğerindeki boşluğu örttü");
                }
            }
            Check(paths==224,"224 zaman sınırında saat düzeltmesi taze akışı sonlandırmıyor, kesilen kamera veya mikrofon yine ayrı saptanıyor");
        }
        static void BufferAdmissionChecks(){
            const long ms=TimeSpan.TicksPerMillisecond;
            var start=CameraEpoch.AddHours(1);
            int paths=0;
            foreach(long origin in new[]{1L,100000000000000L})
            foreach(int offset in new[]{1,17,74,119,181,219}){
                // One additional buffer just before a long pause. The old
                // gate dropped it before even checking for a pixel buffer.
                var clock=new CameraTimeline();
                if(!clock.BeginFrame(start,origin))throw new Exception("İlk tampon kayıp");
                clock.EndFrame();
                long latest=origin+offset*ms;
                var utc=start.AddMilliseconds(offset);
                if(clock.BeginFrame(utc,latest)||clock.LastReceipt!=latest||clock.LastDelivery!=utc)
                    throw new Exception("Seyrek işleme gerçek ara teslimi yuttu veya ikinci gözlem üretti");
                long now=origin+3000*ms;
                if(Presence.InspectTransport(true,true,true,clock.LastReceipt,now,now)!=StreamIssue.None||
                    Presence.InspectTransport(true,true,true,clock.LastReceipt,now,latest+3000*ms)!=StreamIssue.CameraStale)
                    throw new Exception("Üç saniye son gerçek tampondan ölçülmedi");
                if(clock.BeginFrame(utc.AddHours(1),latest-1)||clock.LastReceipt!=latest||clock.LastDelivery!=utc)
                    throw new Exception("Geç teslim güncel kamera saatini değiştirdi");
                paths++;
            }
            Check(paths==12,"12 sınır örneğinde işlenmeyen gerçek tampon da teslim sayılıyor, kesinti eşiği üç saniye kalıyor");
            var processing=new CameraTimeline();
            if(!processing.BeginFrame(start,ms))throw new Exception("İlk işleme yuvası açılamadı");
            for(int i=1;i<=200;i++){
                long tick=ms+i*20*ms;
                if(processing.BeginFrame(start.AddMilliseconds(i*20),tick)||processing.LastReceipt!=tick||
                    Presence.InspectTransport(true,true,true,processing.LastReceipt,tick,tick)!=StreamIssue.None)
                    throw new Exception("Meşgul göz eşzamanlı çalıştı veya gerçek akışı kaçırdı");
            }
            processing.EndFrame();
            Check(!processing.BeginFrame(start,4001*ms)&&processing.BeginFrame(start.AddMilliseconds(4020),4021*ms),
                "İşleme sırasında 200 teslim yeniden işlenmiyor, sıradaki güncel karenin hakkını tüketmiyor");
            processing.EndFrame();
            var other=new CameraTimeline();
            Check(other.LastReceipt==0&&other.BeginFrame(start,1)&&other.LastReceipt==1&&processing.LastReceipt==4021*ms,
                "İşleme ve teslim durumu iki kamera oturumu arasında paylaşılmıyor");
            other.EndFrame();
            int streams=0;
            foreach(int interval in new[]{5,13,16,22,33,55,73,109,219,220,221,450}){
                var clock=new CameraTimeline();int last=-1000,seen=0;
                for(int i=0;i<12000;i+=interval){
                    long tick=(i+1)*ms;
                    bool read=clock.BeginFrame(start.AddMilliseconds(i),tick);
                    if(read!=(i-last>=220)||clock.LastReceipt!=tick)
                        throw new Exception("Tampon sıklığı gözlem eşiğini değiştirdi");
                    if(read){last=i;seen++;clock.EndFrame();}
                }
                if(seen>55)throw new Exception("Yüksek kare hızı fazladan öğrenme örneği üretti");
                streams++;
            }
            Check(streams==12,"12 farklı iletim hızında 220 milisaniyelik işlem aralığı ve son gerçek teslim ayrı korunuyor");
        }
        static void CameraDeliveryChecks(){
            var clock=new CameraTimeline();var utc=CameraEpoch;
            const long ms=TimeSpan.TicksPerMillisecond;
            clock.Notified(ms);
            if(!clock.BeginFrame(utc,ms))throw new Exception("İlk teslim alınamadı");
            clock.EndFrame();
            var quiet=clock.Delivery;
            clock.Notified(240*ms);clock.Empty(240*ms);
            var empty=clock.Delivery;
            clock.Notified(241*ms);clock.Notified(222*ms);clock.Empty(222*ms);
            var pending=clock.Delivery;
            if(!clock.BeginFrame(utc.AddMilliseconds(240),241*ms))throw new Exception("Boş bildirim gözlem sırasını tüketti");
            clock.EndFrame();
            var recovered=clock.Delivery;
            Func<CameraDelivery,StreamIssue> stale=d=>d.Describe(Presence.InspectTransport(true,true,true,d.Tick,3001*ms,3001*ms));
            Check(stale(quiet)==(StreamIssue.CameraStale|StreamIssue.NoLaterCameraCallback)&&
                stale(empty)==(StreamIssue.CameraStale|StreamIssue.CameraBufferEmpty)&&
                stale(pending)==(StreamIssue.CameraStale|StreamIssue.CameraBufferPending)&&
                stale(recovered)==StreamIssue.None&&recovered.Tick==241*ms&&
                quiet.Tick==ms&&empty.Tick==ms&&pending.Tick==ms,
                "Kamera teslimi, boş bildirim ve bekleyen okuma aynı kesinti anından ayrı tanılanıyor");
            int paths=0;
            foreach(var d in new[]{quiet,empty,pending,recovered})foreach(bool allowed in new[]{false,true})
            foreach(bool camera in new[]{false,true})foreach(bool mic in new[]{false,true})
            foreach(long age in new[]{-1L,0,1599*ms,1600*ms,2999*ms,3000*ms,8000*ms}){
                var issue=Presence.InspectTransport(allowed,camera,mic,d.Tick,d.Tick,d.Tick+age);
                var described=d.Describe(issue);
                var extra=StreamIssue.NoLaterCameraCallback|StreamIssue.CameraBufferEmpty|StreamIssue.CameraBufferPending;
                if((described&~extra)!=issue||((issue&StreamIssue.CameraStale)!=0)!=((described&extra)!=0))
                    throw new Exception("Tanı izin veya teslim kararını değiştirdi");
                paths++;
            }
            Check(paths==224,"224 akışta ek tanı yalnız gerçek kamera zaman aşımına ekleniyor, mikrofon ve izin koşulları korunuyor");
        }
        static void ObservationGapChecks(){
            int cases=0;
            foreach(double first in new[]{0.0,72000.0,10000000.0})
            foreach(bool stamped in new[]{true,false})
            foreach(double gap in new[]{1.299999,1.3,1.300001,1.51,2.994}){
                var clock=new CameraTimeline();
                TimeSpan? tag=stamped?(TimeSpan?)TimeSpan.FromSeconds(10):null;
                if(clock.Read(first,tag)!=CameraSample.Fresh)throw new Exception("İlk gözlem yanlış sınıflandı");
                if(stamped)for(int i=1;i*.25<gap;i++)
                    if(clock.Read(first+i*.25,tag)!=CameraSample.Duplicate)
                        throw new Exception("Tekrarlanan kamera damgası boşluğu kapattı");
                var expected=gap>CameraTimeline.SightTimeout?CameraSample.NewSeries:CameraSample.Fresh;
                var result=clock.Read(first+gap,stamped?(TimeSpan?)TimeSpan.FromSeconds(10+gap):null);
                if(result!=expected||CameraTimeline.Current(first,first+gap)!=(expected==CameraSample.Fresh)||
                    CameraTimeline.Current(first+.01,first)||
                    clock.Read(first+gap+.25,stamped?(TimeSpan?)TimeSpan.FromSeconds(10.25+gap):null)!=CameraSample.Fresh)
                    throw new Exception("Görüş sınırında eski ve yeni seri karıştı · "+first+" / "+gap);
                cases++;
            }
            Check(cases==30,"Damgalı ve damgasız 30 akışta kesinti sonrası ilk geçerli kare yeni bir gözlem dizisi başlatıyor");
            var b=Fresh();var scene=b.Attention.Language;var seed=b.Seed;var decision=b.Action;var intent=b.Mind.Intention;
            var cup=new[]{new RoomItem{Class=41,X=.1,Y=.2}};
            var start=CameraEpoch.AddSeconds(100);
            using(var camera=new CameraSense{State=()=>b}){
                var clock=new CameraTimeline();At(b,100);CameraView(b,cup);
                int series=scene.CameraSeries;
                camera.NoteDelivery(start,clock.Read(100,TimeSpan.Zero),100,1);
                for(int i=1;i<=6;i++)
                    camera.NoteDelivery(start.AddMilliseconds(250*i),clock.Read(100+i*.25,TimeSpan.Zero),100+i*.25,1);
                if(camera.Observation.Value.At!=100||series!=scene.CameraSeries)
                    throw new Exception("Donuk yüz yeni gözlem gibi kaydedildi");
                At(b,101.75);
                camera.NoteDelivery(start.AddMilliseconds(1750),clock.Read(101.75,TimeSpan.FromSeconds(1.75)),101.75,1);
                if(camera.Observation.HasValue||scene.CameraSeries!=series+1||
                    Presence.Continuous(camera.Observation,101.75,101.76))
                    throw new Exception("Önceki yüz yeni sese bağlanabildi");
                CameraView(b,cup);
                if(b.Mind.Vision.Encounters[41]!=0)throw new Exception("Görüş aralığı iki nesne ölçümünü bağladı");
                At(b,102.2);CameraView(b,cup);
                Check(b.Mind.Vision.Encounters[41]==1&&seed==b.Seed&&decision==b.Action&&intent==b.Mind.Intention,
                    "Donma öncesi yüz ve nesne kanıtı taşınmıyor, iki yeni gözlem kendi içinde doğrulanıyor");
            }
        }
        static void ClockBoundaryEvidence(){
            var bird=Fresh();var scene=bird.Attention.Language;
            var cup=new[]{new RoomItem{Class=41,X=.1,Y=.2}};
            using(var camera=new CameraSense{State=()=>bird}){
                At(bird,100);CameraView(bird,cup);
                var stamp=CameraEpoch.AddSeconds(100);
                camera.NoteDelivery(stamp,CameraSample.Fresh,100,1);
                int series=scene.CameraSeries;long receipt=camera.LastReceipt;
                camera.ExpireView(stamp.AddMilliseconds(-1052));
                if(receipt<=0||camera.LastReceipt!=receipt||camera.Observation.HasValue||scene.CameraSeries!=series+1)
                    throw new Exception("Gelecekte görünen yüz korundu veya eski teslim yenilendi");
                At(bird,101);CameraView(bird,cup);
                if(bird.Mind.Vision.Encounters[41]!=0)throw new Exception("İki saat dizisi tek nesne kanıtı oluşturdu");
                At(bird,102);CameraView(bird,cup);
                camera.Stop();
                Check(camera.LastReceipt==0&&camera.LastFrame==DateTime.MinValue&&bird.Mind.Vision.Encounters[41]==1,
                    "Saat geri alındığında eski yüz ve yarım nesne kanıtı ayrılıyor, iki yeni gözlem kendi içinde doğrulanıyor");
            }
            var face=new FaceObservation(100,1);
            Check(Presence.Continuous(face,100.4,100.74999)&&!Presence.Continuous(face,100.4,100.75)&&
                !Presence.Continuous(face,100,100.4)&&!Presence.Continuous(face,100.1,100)&&
                !Presence.Continuous(face,99.9,99.99)&&!Presence.Continuous(null,100,100),
                "Ses ve yüz birlikte ölçülürken iki alım saati de güncel olmalı, gelecek zaman ve eksik görüş eşleşmiyor");
        }
    }
}
