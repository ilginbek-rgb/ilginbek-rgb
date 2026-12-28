using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;

namespace Tunek
{
    public static partial class Checks
    {
        static short[] Whistle(double pitch,double level){
            var pcm=new short[11000];double phase=0;
            for(int i=0;i<pcm.Length;i++){
                double t=i/(double)Acoustics.Rate;
                phase+=2*Math.PI*pitch*(1+.10*t+.018*Math.Sin(22*t))/Acoustics.Rate;
                double env=Math.Sin(Math.PI*Math.Min(1,Math.Max(0,(t-.06)/.52)));
                pcm[i]=(short)(level*env*(Math.Sin(phase)+.17*Math.Sin(2*phase)));
            }
            return pcm;
        }
        static byte[] MicrophoneCall(short[] pcm,WordListener listener){
            byte[] shape=null;var block=new short[640];var segments=new List<short[]>();
            using(var ear=new Hearing()){
                Action<short[]> segment=segments.Add;
                for(int i=0;i<pcm.Length;i+=640){int n=Math.Min(640,pcm.Length-i);Array.Copy(pcm,i,block,0,n);ear.Segment(block,n,segment);}
                Array.Clear(block,0,block.Length);for(int i=0;i<9;i++)ear.Segment(block,640,segment);
            }
            foreach(var clip in segments){
                var result=new System.Threading.Tasks.TaskCompletionSource<byte[]>();
                if(!listener.Submit(clip,"test",true,(words,code,call)=>result.TrySetResult(call)))throw new Exception("Ses sırası dolu");
                if(!result.Task.Wait(12000))throw new Exception("Ses çözümlemesi bitmedi");
                if(result.Task.Result!=null)shape=result.Task.Result;
            }
            return shape;
        }
        static ParrotSight Grey(int x,int y){
            return new ParrotSight{Bounds=new Rectangle(x,y,82,102),Colors=new[]{0.0,1.0,0,0,0,0,0,0,0,0}};
        }
        static PeerTrack Encounter(Bird bird,bool sideways,byte[] sound,int x){
            var attention=bird.Attention.Flock;var tracker=new FlockTracker();
            bird.Time+=50;attention.Attend(bird,new PeerTrack[0]);PeerTrack target=null;
            for(int i=0;i<10;i++){
                bird.Time++;int delta=i%2==0?0:30;
                tracker.Update(new[]{Grey(x+(sideways?delta:0),50+(sideways?0:delta))},bird.Time);
                target=attention.Attend(bird,tracker.Visible,1,new PointF(10,80));
                if(i==6||i==8)attention.Heard(bird,attention.Listening(bird,new WordClock(bird.ObservationTime,0,.28,.65)),sound);
            }
            return target;
        }
        static void IdentityAndVoice(string dir,string[] args){
            byte[] low,high,soft;
            using(var listener=new WordListener(message=>Console.WriteLine(message))){
                low=MicrophoneCall(Whistle(1180,8000),listener);
                high=MicrophoneCall(Whistle(2750,8000),listener);
                soft=MicrophoneCall(Whistle(1200,2400),listener);
                Check(low!=null&&high!=null&&soft!=null&&new PeerCall{Shape=low}.Distance(soft)<.25
                    &&new PeerCall{Shape=low}.Distance(high)>.55,"Mikrofon yolunda iki çağrı ayrılıyor, aynı ıslığın sessiz çeşidi yakın kalıyor");
                string speech=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"konusma","11680815142281915887.wav");
                Check(MicrophoneCall(Pcm(speech),listener)==null,"Doğal Türkçe konuşma papağan çağrısı olarak kaydedilmiyor");
                int arg=Array.IndexOf(args,"--peer-calls");
                if(arg>=0){
                    var files=Directory.GetFiles(args[arg+1],"call-*.wav").OrderBy(p=>p,StringComparer.Ordinal).ToArray();
                    var voices=files.Select(p=>MicrophoneCall(Pcm(p),listener)).ToArray();
                    Check(voices.Length>=6&&voices.All(v=>v!=null),"Diğer masaüstü papağanının farklı tohumlarla ürettiği temas çağrıları ses yolundan geçiyor");
                    var external=Fresh();
                    foreach(var sample in voices.Take(4))Encounter(external,true,sample,580);
                    var peer=external.Mind.Peers.Known.Single();
                    int recognized=voices.Skip(4).Count(v=>external.Mind.Peers.VoiceEvidence(peer,v)>.35);
                    Console.WriteLine("    Ayrı temas çağrıları, ilk dört karşılaşmadan sonra: "+recognized+" / "+(voices.Length-4));
                    Check(recognized>=3,"Daha önce dinlemediği temas çağrısı örnekleri tanıdık sesle eşleşiyor");
                }
            }
            var b=Fresh();var memory=b.Mind.Peers;var flock=b.Attention.Flock;
            var first=Encounter(b,true,low,150);var one=memory.Known.Single();
            Check(one.Calls.Count==1&&one.Calls[0].Votes==1&&flock.Familiarity==0,"Bir oturumda tekrarlayan sesler tek karşılaşma olarak kalıyor");
            var second=Encounter(b,false,high,480);
            for(int i=0;i<3;i++){first=Encounter(b,true,low,420);second=Encounter(b,false,high,135);}
            var free=new PlumageMemory[0];var two=memory.Known.Single(p=>p!=one);
            Check(memory.Known.Count==2&&memory.Identify(first,null,free,false)==one&&memory.Identify(second,null,free,false)==two,
                "Aynı tüy rengindeki iki birey yer değiştirince hareket geçmişlerinden ayrılıyor");
            var still=new PeerTrack{Id=30,Sight=Grey(180,50)};
            Check(memory.Identify(still,null,free,false)==null&&memory.Identify(still,soft,free,false)==one&&memory.Identify(still,high,free,false)==two,
                "Görünüşü belirsiz birey sessizken açık bırakılıyor, öğrendiği çağrı kimliği ayırıyor");
            b.PersonSeen=true;
            var untouched=two.Calls.Sum(v=>v.Votes);flock.Heard(b,flock.Listening(b,new WordClock(b.ObservationTime,0,.28,.5)),low);
            Check(two.Calls.Sum(v=>v.Votes)==untouched&&one.Calls.Count==1,"Kadrajda insan varken duyulan ıslık öteki kuşa yeni ses olarak yazılmıyor");
            b.PersonSeen=false;
            var hold=flock.Listening(b,new WordClock(b.ObservationTime,0,.28,.5));var oldVotes=two.Calls.Sum(v=>v.Votes);
            flock.Attend(b,new[]{second},2);flock.Heard(b,hold,low);
            Check(flock.Listening(b,new WordClock(b.ObservationTime,0,.28,.5))==null&&two.Calls.Sum(v=>v.Votes)==oldVotes,"İkinci kuş henüz doğrulanırken bile gecikmiş ses bir bireye yazılmıyor");
            for(int i=0;i<4;i++){b.Time+=60;flock.Attend(b,new PeerTrack[0]);b.Time+=2;flock.Attend(b,new PeerTrack[0]);flock.Heard(b,flock.Listening(b,new WordClock(b.ObservationTime,0,.28,.5)),high);}
            Check(memory.VoiceEvidence(two,high)<.10&&memory.VoiceEvidence(one,soft)>.5,"Kuş yokken de yinelenen ses kimlik ipucu olma gücünü kaybediyor");
            var save=new Store(Path.Combine(dir,"sosyal"));save.Save(b);var restored=Store.Read(save.FileName);
            Check(restored.Mind.Peers.Known.Count==2&&restored.Mind.Peers.Identify(still,soft,free,false)==restored.Mind.Peers.Known[0]
                &&restored.Attention.Flock.Focus<0,"Sosyal ses ve hareket belleği yeniden açılıyor, görülen kuş geri yüklenmiyor");
            var listenerBird=SocialSubject();PeerTrack quiet=null;
            for(int i=0;i<4;i++)quiet=Encounter(listenerBird,true,low,150);
            var listening=listenerBird.Attention.Flock;quiet.Motion=0;var only=new[]{quiet};double withAnswer=0;
            for(int i=0;i<36;i++){
                listenerBird.Time+=3;listening.Attend(listenerBird,only);listening.BeginAction(listenerBird,SocialCircuit.Call);
                listenerBird.Time+=2;listening.Attend(listenerBird,only);
                listenerBird.Time++;if(i<16)listening.Heard(listenerBird,listening.Listening(listenerBird,new WordClock(listenerBird.ObservationTime,0,.28,.45)),soft);
                listenerBird.Time+=2;listening.Attend(listenerBird,only);
                if(i==15)withAnswer=listening.CallValue;
            }
            Check(withAnswer>.35&&listening.CallValue<withAnswer-.38,"Karşıdaki kuş yerinde dururken de tanınan sesli karşılık bağlantıları güçlendiriyor, sessizlikte beklenti azalıyor");
        }
        static void StationaryGestures(){
            using(var first=new Bitmap(90,100))using(var second=new Bitmap(90,100)){
                foreach(var bmp in new[]{first,second})using(var g=Graphics.FromImage(bmp)){
                    g.Clear(Color.Gray);g.FillRectangle(Brushes.DimGray,15,38,53,48);
                    g.FillRectangle(Brushes.WhiteSmoke,bmp==first?18:47,8,19,23);
                    g.FillRectangle(Brushes.Black,bmp==first?45:22,13,12,16);
                }
                var tracker=new FlockTracker();var box=new Rectangle(0,0,90,100);
                for(int i=0;i<10;i++){
                    var sight=Grey(0,0);sight.Bounds=box;sight.Pose=ParrotSight.Posture(i%2==0?first:second,box);
                    tracker.Update(new[]{sight},2*i);
                }
                var t=tracker.Visible.Single();
                Check(t.Movement[0]<.001&&t.Movement[4]>t.Movement[5]+.15&&t.Motion>.05,
                    "Kuş aynı konumdayken görüntünün baş bölgesindeki değişim yer değiştirmeden ayırt ediliyor");
            }
        }
        static void PersonAndPeer(){
            var b=SocialSubject();b.PersonSeen=true;b.PersonTrust=.65;b.OwnerVisible=true;b.FaceArea=.09;
            b.VisiblePerson=new Person{Owner=true,Trust=.65};b.Action=Act.Izliyor;b.FaceX=-.78;
            var peer=TrainingPartner();var visible=new[]{peer};var gaze=new GazeMotion();var motor=new BirdMotion();
            int face=0,other=0;double faceTurn=0,birdTurn=0;
            for(int i=0;i<120;i++){
                b.Time=1000+i;b.FaceX=-.78+.1*Math.Sin(i*.53);b.Attention.LocateScreen(.87,.1);
                if(i%3==0)b.Attention.Flock.Attend(b,visible);
                b.Attention.SocialFocus.Sample(b);motor.Sample(b,b.Time,false);gaze.Update(b,motor,b.Time);
                double head=0;
                for(int frame=1;frame<24;frame++){
                    double now=b.Time+frame/25.0;motor.Sample(b,now,false);gaze.Update(b,motor,now);head=motor.HeadTurn;
                }
                if(b.Attention.SocialFocus.Peer(b)){other++;birdTurn+=head;}
                else{face++;faceTurn+=head;}
            }
            Console.WriteLine("    İkisi görünürken 120 saniye · insana / kuşa dikkat: "+face+" / "+other);
            Check(face>15&&other>15&&Math.Abs(faceTurn/face-birdTurn/other)>20,
                "İnsan ve papağan aynı anda görünürken dikkat ikisine de gidiyor ve çizilen baş yönü ayrışıyor");
            var before=new BirdMotion();before.Sample(b,b.Time+.95,false);gaze.Update(b,before,b.Time+.95);
            b.Attention.Hear(b,new Motif{First=b.Time,Last=b.Time});
            var after=new BirdMotion();after.Sample(b,b.Time+.95,false);gaze.Update(b,after,b.Time+.95);
            Check(after.HeadReach>before.HeadReach+.008&&b.Action==Act.Izliyor,"Bir sesi zaten duymuşken izleme sırasında da kısa bir duruş değişimi görülebiliyor");
        }
        static PeerTrack TrainingPartner(){
            var peer=new PeerTrack{Id=1,Hits=8,Samples=7,Sight=Grey(150,60)};
            peer.Movement[0]=.6;peer.Movement[1]=.15;return peer;
        }
        static void OutcomeTraining(Bird bird,bool callsWork,int rounds){
            var flock=bird.Attention.Flock;var peer=TrainingPartner();var only=new[]{peer};
            var origin=new PointF(0,110);
            for(int i=0;i<rounds;i++)for(int action=0;action<2;action++){
                bird.Time+=3;peer.Motion=.02;peer.Sight=Grey(150,60);flock.Attend(bird,only,1,origin);
                bird.Action=action==SocialCircuit.Approach?Act.Ucuyor:Act.Sesleniyor;
                flock.BeginAction(bird,action);
                var position=origin;
                if(action==SocialCircuit.Approach){
                    position.X+=40;bird.Time++;flock.Attend(bird,only,1,position);
                }
                bird.Time+=5;peer.Motion=action==SocialCircuit.Call&&callsWork?.95:.02;
                if(action==SocialCircuit.Approach)peer.Sight=Grey(callsWork?225:75,60);
                flock.Attend(bird,only,1,position);bird.Action=Act.Bakiniyor;
            }
            flock.NearestPerch=Place.Suluk;
        }
        static Bird SocialSubject(){
            var b=Fresh();b.Energy=135;b.Water=26;b.Social=.75;b.Stress=.13;b.Fatigue=.12;
            b.ScreenBird=true;b.Action=Act.Bakiniyor;b.Station=Place.Yemlik;return b;
        }
        static int[] Choices(Bird b){
            var count=new int[10];var seeds=new Random(7314);
            for(int i=0;i<96;i++){
                b.Seed=seeds.Next();b.Mind.Intention=Intent.Look;Array.Clear(b.Mind.Recurrent,0,b.Mind.Recurrent.Length);
                count[(int)b.Mind.Decide(b)]++;
            }
            b.Mind.Acting=false;return count;
        }
        static void LearnedSocialDecisions(string dir){
            StationaryGestures();PersonAndPeer();ApproachEvidence();
            var a=SocialSubject();var b=SocialSubject();
            OutcomeTraining(a,false,16);OutcomeTraining(b,true,16);
            var ca=a.Mind.Peers.Circuit;var cb=b.Mind.Peers.Circuit;var va=Choices(a);var vb=Choices(b);
            Console.WriteLine("    96 eşleştirilmiş karar · yaklaşma / çağrı: "+va[(int)Intent.Meet]+" / "+va[(int)Intent.Call]+" ve "+vb[(int)Intent.Meet]+" / "+vb[(int)Intent.Call]);
            Check(ca.Experience.All(n=>n==16)&&cb.Experience.All(n=>n==16)&&va[(int)Intent.Meet]>vb[(int)Intent.Meet]+32
                &&vb[(int)Intent.Call]>va[(int)Intent.Call]+32,"Aynı beden ve aynı kuşta, yaşanan sonuçlar yaklaşma ve çağrı kararlarını ayrıştırıyor");
            var previous=(double[])ca.Recurrent.Clone();OutcomeTraining(a,true,38);
            var reversed=Choices(a);
            Check(reversed[(int)Intent.Call]>va[(int)Intent.Call]+32&&!previous.SequenceEqual(ca.Recurrent),
                "Karşılıklar tersine dönünce aynı bireyin seçimi değişiyor, tekrarlayan sinir bağlantıları güncelleniyor");
            var peer=TrainingPartner();var context=new[]{peer};var attention=b.Attention.Flock;var experience=(int[])cb.Experience.Clone();
            attention.BeginAction(b,SocialCircuit.Call);b.Time+=3;attention.Attend(b,context,2);b.Time+=5;attention.Attend(b,context);
            Check(experience.SequenceEqual(cb.Experience),"Karışan sosyal karşılık bekleyen sinaptik güncellemeyi iptal ediyor");
            var saved=new Store(Path.Combine(dir,"sinaps"));saved.Save(a);var copy=Store.Read(saved.FileName);
            var freshCircuit=copy.Mind.Peers.Circuit;var weights=(double[])freshCircuit.Outcomes.Clone();
            Life.AdvanceAway(copy,900);
            Check(ca.Outcomes.SequenceEqual(weights)&&ca.Recurrent.SequenceEqual(freshCircuit.Recurrent)&&weights.SequenceEqual(freshCircuit.Outcomes)
                &&Math.Abs(freshCircuit.Mood(copy.Time))<=Math.Abs(ca.Mood(a.Time)),"Öğrenilen bağlantılar korunuyor, yoklukta sosyal sonuç uydurulmuyor ve uyarılma yatışıyor");
            b.Water=.1;var thirsty=Choices(b);
            Check(thirsty[(int)Intent.Drink]>80,"Güçlü susuzlukta tanıdık kuşa seslenme yerine içmeyi seçebiliyor");
            var approach=SocialSubject();OutcomeTraining(approach,false,12);
            approach.ScreenBird=false;Life.ObserveBird(approach,true);
            Life.Advance(approach,approach.Duration-approach.Elapsed);
            Check(approach.Moving&&approach.Target==Place.Suluk&&approach.Mind.Intention==Intent.Meet,"Yaklaşmayı seçtiğinde hareket motoru görünen kuş tarafındaki tünek konumuna gidiyor");
        }
        static void SelfMotionSamples(){
            var clock=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            int cases=0;
            foreach(int sign in new[]{-1,1})foreach(int repeats in new[]{1,256,512}){
                var history=new SelfMotionHistory();
                var a=new PointF(sign*750,80);var b=new PointF(sign*700,90);
                var rail=new PointF(sign*800,140);var water=new PointF(sign*500,140);
                history.Record(clock,a,rail,water);
                DateTime t=clock.AddMilliseconds(200);history.Record(t,b,rail,water);
                for(int i=0;i<repeats;i++)if(!history.Record(t,b,rail,water))throw new Exception("Aynı duruşun çizimi sürekliliği bozdu");
                if(history.At(t.AddTicks(-1))!=a||history.At(t)!=b)
                    throw new Exception("Aynı anın tekrarları önceki gövde konumunu sildi");
                if(history.Record(t,a,rail,water)||history.Record(t,b,rail,water)||
                    history.At(t).HasValue||history.At(t.AddMilliseconds(20)).HasValue||history.At(t.AddTicks(-1))!=a)
                    throw new Exception("Tek çizim anına iki ayrı konum atandı");
                if(history.Record(t.AddMilliseconds(40),b,rail,water)||history.At(t.AddMilliseconds(40))!=b||
                    !history.Record(t.AddMilliseconds(80),a,rail,water))throw new Exception("Yeni öz hareket izi kurulamadı");
                cases++;
            }
            foreach(float value in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity})
            for(int coordinate=0;coordinate<6;coordinate++){
                var history=new SelfMotionHistory();
                var good=new[]{new PointF(10,20),new PointF(40,100),new PointF(140,90)};
                var broken=(PointF[])good.Clone();
                if(coordinate%2==0)broken[coordinate/2].X=value;else broken[coordinate/2].Y=value;
                history.Record(clock,good[0],good[1],good[2]);
                DateTime t=clock.AddMilliseconds(50);
                if(history.Record(t,broken[0],broken[1],broken[2])||history.At(t).HasValue||
                    history.Record(t,good[0],good[1],good[2])||history.At(t).HasValue)
                    throw new Exception("Ölçülemeyen ekran koordinatından hareket kanıtı alındı");
                cases++;
            }
            Check(cases==24,"24 dizide aynı çizimin tekrarı konum geçmişini koruyor, çelişkili veya ölçülemez konum yaklaşma kanıtı oluşturmuyor");
        }
        static void ApproachEvidence(){
            SelfMotionSamples();
            SelfMotionDeliveryWindow();
            var history=new SelfMotionHistory();var at=DateTime.UtcNow;var start=new PointF(-800,100);
            var next=new PointF(-650,100);var reference=new PointF(-1000,150);
            history.Record(at,start,reference,next);history.Record(at.AddSeconds(.20),next,reference,next);
            Check(history.At(at.AddSeconds(.15))==start&&history.At(at.AddSeconds(.22))==next
                &&!history.At(at.AddSeconds(-1)).HasValue&&!history.At(at.AddSeconds(1)).HasValue,
                "Gecikmeli görüntü çekildiği andaki öz hareket ile eşleniyor");
            Check(!history.Record(at.AddSeconds(.25),next,start,next)&&!history.At(at.AddSeconds(.20)).HasValue,
                "Tüneğin ekranı taşınınca eski koordinatlar yaklaşma kanıtından çıkıyor");
            foreach(int sign in new[]{-1,1}){
                foreach(string caseName in new[]{"sabit","ters","erken","kesinti","belirsiz gövde","hareketsiz eş","karşılık"}){
                    var b=SocialSubject();var flock=b.Attention.Flock;var track=TrainingPartner();var visible=new[]{track};
                    var origin=new PointF(-750,110);int x=(int)origin.X+sign*200;
                    track.Sight=Grey(x,60);flock.Attend(b,visible,1,origin);
                    if(caseName=="belirsiz gövde"){
                        var stamp=DateTime.UtcNow;
                        flock.SelfMotion.Record(stamp,origin,reference,next);
                        flock.SelfMotion.Record(stamp,new PointF(origin.X+sign*50,origin.Y),reference,next);
                    }
                    b.Action=Act.Ucuyor;flock.BeginAction(b,SocialCircuit.Approach);
                    var body=origin;b.Time++;
                    if(caseName!="sabit")body.X+=sign*(caseName=="ters"?-42:42);
                    if(caseName=="erken")track.Sight=Grey(x-sign*60,60);
                    flock.Attend(b,visible,1,body);
                    if(caseName=="kesinti")flock.InterruptApproach();
                    if(caseName!="erken"&&caseName!="hareketsiz eş")track.Sight=Grey(x-sign*60,60);
                    b.Time+=5;flock.Attend(b,visible,1,body);
                    var circuit=b.Mind.Peers.Circuit;
                    bool executed=caseName=="karşılık"||caseName=="hareketsiz eş";
                    Check(circuit.Experience[SocialCircuit.Approach]==(executed?1:0)
                        &&(executed?(caseName=="hareketsiz eş"?circuit.Valence<=0:circuit.Valence>0):circuit.Outcomes.All(w=>w==0)),
                        "Öz hareket ile diğerinin tepkisi ayrılıyor · "+caseName+" · "+sign);
                }
            }
        }
        static void SelfMotionDeliveryWindow(){
            int paths=0;
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            foreach(int rate in new[]{30,60,144,240})foreach(int sign in new[]{-1,1})foreach(bool moving in new[]{false,true}){
                var history=new SelfMotionHistory();
                var rail=new PointF(sign*800,160);var bowl=new PointF(sign*524,140);
                Func<int,PointF> position=i=>new PointF(sign*(moving?400+i:400),moving?110+i%170:110);
                Func<int,DateTime> stamp=i=>origin.AddTicks((long)i*TimeSpan.TicksPerSecond/rate);
                for(int i=0;i<=rate*14;i++)history.Record(stamp(i),position(i),rail,bowl);
                var latest=stamp(rate*14);
                foreach(int i in new[]{rate*6,rate*6+1,rate*9+1,rate*12+5,rate*14-1}){
                    if(history.At(stamp(i))!=position(i)||history.At(stamp(i+1).AddTicks(-1))!=position(i))
                        throw new Exception("Gecikmeli göz girdisinin gövde konumu çizim hızına bağlı · "+rate+"/"+i);
                }
                if(history.At(latest.AddSeconds(-8).AddTicks(-1)).HasValue||
                    history.At(latest.AddMilliseconds(400))!=position(rate*14)||history.At(latest.AddMilliseconds(400).AddTicks(1)).HasValue)
                    throw new Exception("Gövde izinin teslim veya hareketsiz kalma sınırı aşıldı");
                for(int i=14*rate+1;i<=24*rate;i++)history.Record(stamp(i),position(i),rail,bowl);
                latest=stamp(24*rate).AddTicks(3);
                history.Record(latest,position(24*rate+1),rail,bowl);
                var oldest=latest.AddSeconds(-8);
                if(history.At(oldest)!=position(16*rate)||history.At(oldest.AddTicks(-1)).HasValue||
                    history.At(latest)!=position(24*rate+1))
                    throw new Exception("İki çizim arasındaki en eski geçerli alım önceki duruşu yitirdi");
                paths++;
            }
            Check(paths==16,"30–240 Hz arası 16 dizide göz girdisi aynı sekiz saniyelik aralıkta kendi çizim anındaki gövde konumuyla eşleşiyor");
        }
    }
}
