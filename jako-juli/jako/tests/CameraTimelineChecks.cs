using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void CameraTimelineChecks(){
            var clock=new CameraTimeline();
            Func<double,double?,CameraSample> read=(at,hw)=>clock.Read(at,hw.HasValue?
                (TimeSpan?)TimeSpan.FromSeconds(hw.Value):null);
            const CameraSample fresh=CameraSample.Fresh,skip=CameraSample.Duplicate,rebase=CameraSample.NewSeries;
            Check(read(0,0)==fresh&&read(.25,0)==skip&&read(.5,.5)==fresh&&read(.75,.25)==skip&&
                read(1,900000)==skip&&read(1.25,1.25)==fresh&&read(1.25,2)==skip&&read(.75,2)==skip&&
                read(1.5,1.5)==fresh&&read(1.75,null)==skip&&read(2,1.5)==skip&&read(2.25,2.25)==fresh,
                "Tekrar, ters sıra, tek kayıp ve aşırı ileri damga sağlam kamera akışını bozmuyor");
            foreach(string mode in new[]{"same","reversed","cycle","crawl","alternate","clean","untagged","coarse","restart","jump","missing"}){
                clock=new CameraTimeline();int count=0,epochs=0;
                for(int i=0;i<41;i++){
                    double at=i*.25;double? hardware=100+at;
                    if(mode=="untagged")hardware=null;
                    if(mode=="coarse")hardware=100+Math.Floor(at);
                    if(i>0)switch(mode){
                        case "same":hardware=100;break;
                        case "reversed":hardware=100-at;break;
                        case "cycle":hardware=i%3*.25;break;
                        case "crawl":hardware=i*.001;break;
                        case "alternate":hardware=i%2==1?(double?)null:100;break;
                        case "restart":hardware=at;break;
                        case "jump":hardware=500+at;break;
                        case "missing":hardware=null;break;
                    }
                    var result=read(at,hardware);
                    if(result!=skip)count++;
                    if(result==rebase)epochs++;
                }
                int expected=mode=="clean"||mode=="untagged"?41:mode=="coarse"?11:
                    mode=="restart"||mode=="jump"?35:mode=="missing"?36:1;
                Check(count==expected&&epochs==(expected==35||expected==36?1:0),
                    "Kamera alım dizisi · "+mode+" · 41 teslimde "+count+" yeni örnek, "+epochs+" yeniden eşleme");
            }
            var first=new CameraTimeline();var second=new CameraTimeline();
            Check(first.Read(10,TimeSpan.FromHours(3))==fresh&&second.Read(10.1,TimeSpan.Zero)==fresh&&
                first.Read(10.2,TimeSpan.Zero)==skip&&second.Read(10.3,TimeSpan.FromSeconds(.2))==fresh,
                "Yeni kamera oturumu önceki oturumun son damgasını devralmıyor");
            RestoredCameraClock();CameraReplay();CameraDriftChecks();FrameCaptureChecks();FrameVoiceClockChecks();FrameEvidence();FrameContinuity();FrameExpiry();AmbientLightExpiry();
        }
        static void FrameVoiceClockChecks(){
            int paths=0;
            foreach(double delay in new[]{.22,.25,.28,.32})foreach(int shift in new[]{-1,0,1}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                int seed=b.Seed;var decision=b.Action;
                var values=new[]{0,1,1,0,0,1,0,0,0,1,1,1,0};
                var clip=new short[3*Acoustics.Rate];
                for(int i=0;i<clip.Length;i++){
                    int frame=(int)Math.Round(4*(i/(double)Acoustics.Rate-.055));
                    clip[i]=(short)((i%2==0?1:-1)*(values[frame]==1?12000:300));
                }
                b.Time=100;b.PersonSeen=true;b.VisiblePerson=p;
                var clock=new CameraTimeline();
                for(int j=-4;j<=12;j++){
                    double actual=97+j*.25,at=actual+(j<0?0:delay);
                    // Never admit a view that had not arrived by the audio deadline.
                    if(at>100)break;
                    var utc=CameraEpoch.AddSeconds(at);
                    if(clock.ReadFrame(ref utc,ref at,TimeSpan.FromSeconds(actual+100))!=CameraSample.Fresh)
                        throw new Exception("Kesintisiz ağız ölçümü kayboldu");
                    if(j>=0)s.ViewAt(at,true,p,.1+.2*values[(j+shift+values.Length)%values.Length],.2);
                }
                var w=s.Capture(b,100,3,true,clip);
                if((w!=null)!=(shift==0)||w!=null&&(!w.Distinct||w.TimingConflict||w.Synchrony<.99)||
                    b.Seed!=seed||b.Action!=decision||p.Speaker.Encounters!=0)
                    throw new Exception("Kamera gecikmesi yanlış sesle örtüştü veya gözlem tek başına öğrenildi");
                paths++;
            }
            Check(paths==12,"Dört teslim gecikmesinde yalnız eşzamanlı dizi destekleniyor, bir kare erken veya geç ağız değişimi ayrı kalıyor");
        }

        static void FrameCaptureChecks(){
            const CameraSample fresh=CameraSample.Fresh,skip=CameraSample.Duplicate,rebase=CameraSample.NewSeries;
            int samples=0;
            foreach(double origin in new[]{10.0,7200.0,3000000.0,30000000.0})
            foreach(long lag in new[]{1L,200100,2600000,7500000,10000000}){
                var clock=new CameraTimeline();
                for(int i=0;i<6;i++){
                    long source=i*2500000L,arrival=source+(i<2?0:lag);
                    var tag=TimeSpan.FromTicks(90000000+source);
                    var utc=CameraEpoch.AddTicks(arrival);var delivered=utc;
                    double at=origin+arrival*1e-7;
                    if(!clock.BeginFrame(utc,arrival+1))throw new Exception("Düzenli kamera tamponu işlenmedi");
                    var result=clock.ReadFrame(ref utc,ref at,tag);clock.EndFrame();
                    if(result!=fresh||clock.LastReceipt!=arrival+1||clock.LastDelivery!=delivered||
                        utc!=CameraEpoch.AddTicks(source)||Math.Abs(at-(origin+source*1e-7))>1e-8||
                        !CameraTimeline.Current(at,origin+source*1e-7+1.3)||CameraTimeline.Current(at,origin+source*1e-7+1.300001))
                        throw new Exception("Görüntü yaşı, ses saati veya tampon teslimi ayrıştı");
                    var repeated=delivered.AddMilliseconds(10);double later=origin+arrival*1e-7+.01;
                    if(clock.ReadFrame(ref repeated,ref later,tag)!=skip||repeated!=delivered.AddMilliseconds(10)||
                        later!=origin+arrival*1e-7+.01)throw new Exception("Yinelenen görüntü yeniden tarihlendi");
                    samples++;
                }
            }
            Check(samples==120,"120 karede görüntü ve yüz aynı gecikmeyle tarihleniyor, bağlantı son gerçek teslimi koruyor");

            var series=new CameraTimeline();
            Func<double,double?,CameraSample,double> read=(arrival,device,expected)=>{
                var utc=CameraEpoch.AddSeconds(arrival);
                double at=arrival;
                var outcome=series.ReadFrame(ref utc,ref at,device.HasValue?(TimeSpan?)TimeSpan.FromSeconds(device.Value):null);
                if(outcome!=expected||at>arrival||Math.Abs((utc-CameraEpoch).TotalSeconds-at)>1e-7)
                    throw new Exception("Görüntü saatinde sıra veya dizi sınırı bozuldu · "+arrival);
                return at;
            };
            read(0,0,fresh);read(.25,.9,fresh);
            bool isolated=read(1.25,1.25,fresh)==1.25&&read(1.5,1.5,fresh)==1.5;
            series=new CameraTimeline();read(0,20,fresh);read(.25,20.25,fresh);
            bool gap=read(1.25,20.50,fresh)==.5&&read(2,22,rebase)==2;
            read(2.25,null,skip);read(2.5,null,skip);
            bool untagged=read(3.5,null,rebase)==3.5&&read(3.75,null,fresh)==3.75;
            read(4,23.5,skip);
            Check(isolated&&gap&&untagged&&read(4.25,23.75,rebase)==4.25&&read(4.5,24,fresh)==4.5,
                "Tek sıçrama saati kaydırmıyor, gerçek görüntü boşluğu ayrılıyor, damga dönüşü eski gecikmeyi taşımıyor");

            series=new CameraTimeline();read(0,0,fresh);read(1.5,.25,rebase);
            for(int i=2;i<=16;i++)read(i*1.5,i*.25,skip);
            Check(read(24.25,24.25,rebase)==24.25,"Seyrek teslimler aynı yavaş aygıt saatinin birikmiş gecikmesini silmiyor");
            series=new CameraTimeline();read(0,0,fresh);read(.25,.25,fresh);
            double prior=.25,largest=0;
            for(int i=2;i<100;i++){
                double next=read(.25*i+.4,.25*i,fresh);
                if(next<=prior)throw new Exception("Görsel saat geriye gitti");
                largest=Math.Max(largest,next-prior);prior=next;
            }
            Check(largest<.258&&Near(prior,25.15),"Eski zaman örneği pencereden çıkınca ağız hareketi saati bir karede sıçramıyor");
        }

        static void CameraDriftChecks(){
            const CameraSample fresh=CameraSample.Fresh,skip=CameraSample.Duplicate,rebase=CameraSample.NewSeries;
            int blocked=0,healthy=0,boundaries=0,resumed=0,stale=0;
            foreach(double origin in new[]{0.0,7200.0,3000000.0,30000000.0}){
                foreach(int step in new[]{1,25,100,150,175,200,210}){
                    var clock=new CameraTimeline();
                    for(int i=0;i<=104;i++){
                        var result=clock.Read(origin+.25*i,TimeSpan.FromMilliseconds(100000+i*step));
                        bool late=i*(250-step)>1300;
                        if(result!=(late?skip:fresh))throw new Exception("Yavaş ilerleyen kare saati görüşü tazeledi");
                        if(late)blocked++;
                    }
                    // A real-time clock that resumes with a different offset
                    // needs independent progress on both timelines.
                    if(clock.Read(origin+26.25,null)!=skip)throw new Exception("Tek kayıp damga geçerli sayıldı");
                    for(int j=1;j<=16;j++){
                        var result=clock.Read(origin+26.25+.25*j,TimeSpan.FromMilliseconds(100000+104*step+250*j));
                        if(result!=(j<7?skip:j==7?rebase:fresh))throw new Exception("Saat yeniden eşlenemedi");
                    }
                    resumed++;
                }
                // The device loses only 0.8 seconds per eight seconds.
                // No single comparison window reveals the full delay.
                var slow=new CameraTimeline();
                for(int i=0;i<320;i++){
                    var outcome=slow.Read(origin+i*.25,TimeSpan.FromMilliseconds(10000+i*225));
                    if(i>=80&&outcome==skip)stale++;
                    if(i<=52&&outcome!=fresh||i>=80&&outcome!=skip)
                        throw new Exception("Görüş pencereleri arasındaki gecikme kayboldu veya aynı yavaş saat yeniden kabul edildi");
                }
                foreach(int step in new[]{245,250,265}){
                    var clock=new CameraTimeline();
                    for(int i=0;i<800;i++){
                        if(clock.Read(origin+i*.25,TimeSpan.FromMilliseconds(5000+i*step))!=fresh)
                            throw new Exception("Küçük saat farkı oturum boyunca birikti");
                        healthy++;
                    }
                }
                foreach(int offset in new[]{-1,0,1}){
                    var clock=new CameraTimeline();clock.Read(origin,TimeSpan.FromSeconds(10));
                    var sample=clock.Read(origin+1.25,TimeSpan.FromSeconds(10.1));
                    var next=clock.Read(origin+1.5+offset*.000001,TimeSpan.FromSeconds(10.2));
                    if(sample!=fresh||next!=(offset>0?skip:fresh))throw new Exception("Birikmiş kamera gecikmesi sınırı kaydı");
                    clock=new CameraTimeline();clock.Read(origin,TimeSpan.FromSeconds(10));
                    clock.Read(origin+.25,null);clock.Read(origin+.50,null);
                    if(clock.Read(origin+1.3+offset*.000001,null)!=(offset>0?rebase:skip))
                        throw new Exception("Damgasız geçişin sınırı değişti");
                    boundaries++;
                }
                foreach(bool coarse in new[]{false,true}){
                    var clock=new CameraTimeline();clock.Read(origin,TimeSpan.FromSeconds(200));
                    for(int i=0;i<17;i++){
                        double t=coarse?.25*i:.65*i;
                        var result=clock.Read(origin+.25+t,TimeSpan.FromSeconds(5+(coarse?Math.Floor(t):t)));
                        var expected=coarse?(i<8||i%4!=0?skip:i==8?rebase:fresh):(i<3?skip:i==3?rebase:fresh);
                        if(result!=expected)throw new Exception("Yinelenen damga yeniden başlangıç için sayıldı veya yeni damgayı kesti");
                    }
                }
            }
            Check(blocked==2488&&resumed==28,"28 yavaş kamera dizisinde birikmiş gecikme eleniyor, uyumlu ilerleme ayrı bir görsel dizi açıyor");
            Check(stale==960,"Kısa pencerede görünmeyen gecikme biriktiğinde aynı yavaş saat tekrar tekrar yeni dizi açmıyor");
            Check(healthy==9600,"9.600 ilerleyen karede küçük saat farkları oturum boyunca birikmiyor");
            Check(boundaries==12,"Dört başlangıçta görüş süresi sınırı, damgasız geçiş ve seyrek aygıt saatinin dönüşü aynı kalıyor");
        }

        static void RestoredCameraClock(){
            int paths=0;
            foreach(bool beganTagged in new[]{false,true})foreach(bool coarse in new[]{false,true})
            foreach(string stray in new[]{"negative","repeated","forward","isolated"})
            foreach(double origin in new[]{0.0,12*3600.0}){
                var clock=new CameraTimeline();double at=origin;
                Func<double?,CameraSample> read=stamp=>clock.Read(at,stamp.HasValue?(TimeSpan?)TimeSpan.FromSeconds(stamp.Value):null);
                if(read(beganTagged?(double?)100:null)!=CameraSample.Fresh)throw new Exception("İlk kamera örneği kayboldu");
                for(int i=1;i<=9;i++){at+=.25;read(null);}
                for(int i=0;i<5;i++){
                    at+=.25;double tag=stray=="negative"?-1:stray=="repeated"?100:stray=="forward"?90000:100+(at-origin);
                    if(read(tag)!=CameraSample.Duplicate)throw new Exception("Tek başına dönen aygıt damgası görsel seriyi değiştirdi · "+stray);
                    at+=.25;
                    if(read(null)!=CameraSample.Fresh)throw new Exception("Araya giren aygıt damgası zamansız kameranın yeni karesini bastırdı · "+stray);
                }
                at+=.25;double first=100+at-origin;
                if(read(first)!=CameraSample.Duplicate)throw new Exception("Aygıt saati tek ölçümle geri geldi");
                if(coarse)for(int i=0;i<2;i++){
                    at+=.25;if(read(first)!=CameraSample.Duplicate)throw new Exception("Aynı aygıt damgası yeniden sayıldı");
                }
                at+=.25;
                if(read(100+at-origin)!=CameraSample.NewSeries)throw new Exception("Aygıt saati döndüğünde eski görüntü ile yeni kare bağlandı");
                at+=.25;
                if(read(100+at-origin)!=CameraSample.Fresh)throw new Exception("Yeni aygıt zaman dizisi sürmedi");
                paths++;
            }
            Check(paths==32,"32 kamera dizisinde aralıklı damgalar görsel süreyi kesmiyor, dönen aygıt saati ayrı bir gözlem dizisi başlatıyor");
        }
        static void CameraReplay(){
            var random=new Random(891307);
            int real=0,wrong=0,late=0,loops=0,reused=0;
            for(int n=0;n<192;n++){
                var clock=new CameraTimeline();double origin=5000+800*n,at=origin,previous=-1;
                for(int k=0;k<160;k++){
                    at+=.22+.16*random.NextDouble();
                    double stamp=100+at-origin+.05*(random.NextDouble()-.5);
                    if(k%5==1||k%5==2){
                        var old=TimeSpan.FromSeconds(k%5==1?previous:previous-.12);
                        if(clock.Read(at,old)!=CameraSample.Duplicate)wrong++;
                        late++;continue;
                    }
                    if(clock.Read(at,TimeSpan.FromSeconds(stamp))!=CameraSample.Fresh)wrong++;
                    real++;previous=stamp;
                }
                // A reset at t=0 is followed by a short recorded sequence
                // played on a loop. Only the first pass can supply evidence.
                var loop=new CameraTimeline();loop.Read(0,TimeSpan.FromSeconds(100));
                int period=3+n%12;
                for(int i=1;i<=75;i++){
                    var sample=loop.Read(i*.25,TimeSpan.FromSeconds(i%period*.25));
                    if(i<period)continue;
                    loops++;if(sample!=CameraSample.Duplicate)reused++;
                }
            }
            Check(real==18432&&late==12288&&wrong==0,
                "192 değişken hızlı dizide 18.432 yeni kare geçti, 12.288 tekrar ve ters kare elendi");
            Check(loops==12960&&reused==0,
                "3–14 karelik döngülerde ilk turdan sonraki 12.960 teslim yeni kanıt üretmedi");
        }
        static void FrameEvidence(){
            foreach(string mode in new[]{"frozen","backward","normal","unstamped"}){
                var b=Fresh();var p=SpeakerOwner(b);var id=new PeopleMemory();var s=b.Attention.Speaker;
                var clock=new CameraTimeline();int old=p.Engram.Encounters,seed=b.Seed;var action=b.Action;
                for(int i=0;i<=16;i++){
                    double t=100+i*.25;At(b,t);
                    TimeSpan? hw=mode=="unstamped"?null:(TimeSpan?)TimeSpan.FromSeconds(
                        mode=="frozen"?10:mode=="backward"?10-i*.25:10+i*.25);
                    if(clock.Read(t,hw)==CameraSample.Duplicate)continue;
                    if(i%3==0)id.Frame(b,p.Vector,i==0?0:.75,BandTest(1),t);
                    s.ViewAt(t,true,id.Current,.15,.2);
                }
                b.VisiblePerson=id.Current;b.PersonSeen=id.Current!=null;
                s.Receive(b,s.Capture(b,104,2,false),SpeechAxis(0),true);
                bool tracked=mode=="normal"||mode=="unstamped";
                Check((id.Current==p)==tracked&&p.Engram.Encounters-old==(tracked?1:0)&&
                    Near(p.Seconds,tracked?3:0)&&p.Speaker.Encounters==0&&b.Seed==seed&&b.Action==action,
                    "Sabit yüzde kimlik, görsel iz ve konuşma kanıtı ayrı kalıyor · "+mode);
            }
        }
        static void FrameContinuity(){
            for(int mode=0;mode<4;mode++){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var clock=new CameraTimeline();clock.Read(200,TimeSpan.FromSeconds(200));
                for(int j=1;j<12;j++){
                    double t=200+j*.25;At(b,t);
                    double hw=mode==3?200+j*.001:mode==1&&j<6?200:mode==2&&j>6?201.5:t;
                    if(clock.Read(t,TimeSpan.FromSeconds(hw))==CameraSample.Duplicate)continue;
                    if(j==6)b.Attention.Recall.See(b,p,p.Vector,BandTest(1),t);
                    s.ViewAt(t,j>=6,j>=6?p:null,j>=6?.2:0,.2);
                }
                var next=TimedVoice(b,p,206);s.Receive(b,next,SpeechAxis(1),true);
                Check(p.Engram.Tests==(mode==1||mode==3?0:1)&&p.Speaker.Checks==(mode==0?1:0)&&
                    Near(p.Speaker.Error,mode==0?.8:0)&&p.Speaker.Encounters==3&&
                    s.Flow[mode==0?VoiceResult.Reviewed:VoiceResult.Inconclusive]==1,
                    "Yüz görülmeden önce ya da sonra yinelenen ve geciken kareler sesler arasındaki boşluğu kapatmıyor · "+mode);
            }
        }
        static void AmbientLightExpiry(){
            using(var camera=new CameraSense()){
                const double at=40;
                Check(camera.BrightnessAt(at)==.5,"İlk ışık ölçümü gelmeden kamera karanlık bildirmiyor");
                camera.NoteLight(at,0);
                camera.NoteDelivery(CameraEpoch,CameraSample.Duplicate);
                camera.NoteLight(at,1);
                Check(camera.BrightnessAt(at+CameraTimeline.SightTimeout)==0&&
                    camera.BrightnessAt(at+CameraTimeline.SightTimeout+.001)==.5,
                    "Ölçülmüş karanlık geçerli süre boyunca korunuyor, yinelenen kare süreyi uzatmıyor");
                camera.NoteLight(at+2,1);camera.NoteLight(at+1,0);camera.NoteLight(at+2.5,double.NaN);
                Check(camera.BrightnessAt(at+1.9)==.5&&camera.BrightnessAt(at+2.6)==1&&camera.BrightnessAt(at+3.4)==.5,
                    "Işık sinyali kare çekim saatini izliyor, sırasız ve ölçülemeyen kareler kanıt eklemiyor");
                camera.NoteLight(at+4,.12);camera.NoteDelivery(CameraEpoch.AddSeconds(4),CameraSample.NewSeries);
                Check(camera.BrightnessAt(at+4)==.5,"Kamera saati değişince eski serinin ışığı kesiliyor");
                camera.NoteLight(at+4.1,.8);camera.Stop();
                Check(camera.BrightnessAt(at+4.2)==.5,"Kamera kapanınca son ışık ölçümü yeni oturuma taşınmıyor");
            }
        }
        static void FrameExpiry(){
            var b=Fresh();var p=SpeakerOwner(b);
            using(var camera=new CameraSense{State=()=>b}){
                var start=CameraEpoch.AddMinutes(1);
                for(int i=0;i<3;i++)camera.Identity.Frame(b,p.Vector,.75);
                camera.NoteDelivery(start,CameraSample.Fresh,14.25,1);
                camera.NoteDelivery(start.AddMilliseconds(250),CameraSample.Duplicate,14.5);
                Check(camera.Observation.Value.At==14.25&&camera.LastObservation==start,
                    "Aynı kamera karesinin ikinci teslimi yüz hareketi saatini ilerletmiyor");
                var next=start.AddMilliseconds(1500);
                camera.NoteDelivery(next,CameraSample.Duplicate);camera.ExpireView(next);
                Check(camera.LastFrame==next&&camera.LastObservation==DateTime.MinValue&&!camera.Observation.HasValue&&camera.Identity.Current==null&&
                    Presence.Ready(true,true,true,camera.LastFrame,next,next)&&
                    !Presence.Ready(true,true,true,camera.LastFrame,next.AddSeconds(4),next.AddSeconds(4)),
                    "Tekrarlanan tampon eski yüzü tazelemiyor, gerçekten duran kamera yine süre aşımına uğruyor");
                var cup=new[]{new RoomItem{Class=41,X=.1,Y=.2}};
                At(b,100);CameraView(b,cup,0,TimeSpan.FromSeconds(900));
                camera.NoteDelivery(next.AddSeconds(2),CameraSample.NewSeries);
                At(b,102);CameraView(b,cup,0,TimeSpan.Zero);
                bool waiting=b.Mind.Vision.Encounters[41]==0;
                At(b,103.25);CameraView(b,cup,0,TimeSpan.FromSeconds(1.25));
                Check(waiting&&b.Mind.Vision.Encounters[41]==1&&camera.Identity.Current==null,
                    "Yeni kamera zamanında önceki nesne kanıtı kesiliyor, iki yeni görüntü nesneyi doğruluyor");
            }
        }
    }
}
