using System;
using System.Linq;
using System.Threading.Tasks;

namespace Tunek
{
    public static partial class Checks
    {
        static long Ended(SpeakerFlow f){
            return Enum.GetValues(typeof(VoiceResult)).Cast<VoiceResult>().Sum(result=>f[result]);
        }
        static void SpeakerFlowChecks(){
            var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var f=s.Flow;
            var voice=SpeechAxis(0);var before=b.Action;int seed=b.Seed;
            s.Capture(b,30,.4,false);s.Capture(b,31,2,false);
            SpeechWindow(b,p,40,2);SpeechWindow(b,p,50,1);SpeechWindow(b,null,60);
            TimedVoice(b,p,70,true);TimedVoice(b,p,80,false,true,true);
            var expected=new[]{VoiceResult.Duration,VoiceResult.MissingFrames,VoiceResult.UncertainFace,
                VoiceResult.StillFace,VoiceResult.NoHistory,VoiceResult.CommonMotion,VoiceResult.WeakTiming};
            Check(f.Started==7&&f.Waiting==0&&Ended(f)==7&&expected.All(x=>f[x]==1),
                "Yedi giriş engeli tek tek ayrılıyor, her kesit yalnız bir sonuca yazılıyor");
            for(int i=0;i<6;i++){
                var clip=VariedUtterance(b,p,100+i*10,i+1,i==5);
                if(clip==null||f.Started!=8+i||f.Waiting!=1||Ended(f)!=7+i)
                    throw new Exception("Ses çözümlemesi bekleyen tek kesit olmalı");
                switch(i){
                    case 0:s.Receive(b,clip,null,true);break;
                    case 1:s.Receive(b,clip,SpeechAxis(0,0,60),true);break;
                    case 2:s.Discard(clip,true);break;
                    case 3:s.Discard(clip);break;
                    case 4:b.Time+=4;s.Expire(b);break;
                    case 5:s.Receive(b,clip,voice,false);break;
                }
                s.Receive(b,clip,voice,true);s.Discard(clip);
            }
            expected=new[]{VoiceResult.NoVector,VoiceResult.ShortVector,VoiceResult.QueueFull,
                VoiceResult.Abandoned,VoiceResult.Expired,VoiceResult.NoSpeech};
            Check(f.Started==13&&f.Waiting==0&&Ended(f)==13&&expected.All(x=>f[x]==1)&&
                p.Speaker.Encounters==0&&b.Action==before&&b.Seed==seed,
                "Kuyruk reddi, iptal, eksik ve geç sonuçlar ikinci kez sayılmıyor, yeni ses öğretmiyor");
            var valid=VariedUtterance(b,p,180,1,false);
            b.Time+=3;s.Expire(b);s.Receive(b,valid,voice,true);s.Receive(b,valid,voice,true);s.Discard(valid,true);
            Check(f[VoiceResult.Provisional]==1&&p.Speaker.Encounters==0&&Ended(f)==14&&f.Waiting==0,
                "Tam üç saniye sınırındaki sonuç yalnız bir geçici aday oluşturuyor, sonradan iptal edilemiyor");
            var old=VariedUtterance(b,p,220,2,false);
            s.Enabled=false;
            Check(f.Started==0&&Ended(f)==0&&f.Waiting==0,"Ses izni kapanınca bütün oturum sayaçları ve bekleyen kesitler siliniyor");
            s.Enabled=true;var fresh=VariedUtterance(b,p,225,3,false);
            s.Receive(b,old,voice,true);s.Discard(old);s.Discard(fresh,true);
            Check(f.Started==1&&f[VoiceResult.QueueFull]==1&&f.Waiting==0&&p.Speaker.Encounters==0,
                "Eski oturumun sonucu yeni oturumun kuyruk ve öğrenme sayılarına karışmıyor");
            var late=VariedUtterance(b,p,260,4,false);
            b.Attention.Recall.Enabled=false;s.Expire(b);b.Attention.Recall.Enabled=true;
            s.Receive(b,late,voice,true);
            Check(f.Started==0&&Ended(f)==0&&f.Waiting==0&&p.Speaker.Encounters==0,
                "Yüz izninin kesilmesi de bekleyen ses sonucunu geçersiz kılıyor");

            // Independent randomized interleavings on the dispatcher thread.
            var random=new Random(218049);
            for(int i=0;i<512;i++){
                var clip=SpeechWindow(b,p,300+6*i);
                switch(random.Next(5)){
                    case 0:s.Discard(clip,true);break;
                    case 1:s.Discard(clip);break;
                    case 2:s.Receive(b,clip,null);break;
                    case 3:b.Time+=4;s.Expire(b);break;
                    case 4:s.Receive(b,clip,SpeechAxis(0,0,55));break;
                }
                s.Receive(b,clip,voice,true);s.Discard(clip);
                if(f.Started!=i+1||f.Waiting!=0||Ended(f)!=f.Started)throw new Exception("Ses sayımı dengesiz");
            }
            Check(p.Speaker.Encounters==0&&f[VoiceResult.Learned]==0&&b.Seed==seed&&b.Action==before,
                "512 farklı hata ve geç yanıt sıralamasında sayım dengesi, karar ve ses belleği korunuyor");
            var copy=Fresh();var owner=SpeakerOwner(copy);var binding=copy.Attention.Speaker;
            var same=VariedUtterance(copy,owner,100,1);owner.Speaker.Learn(SpeechAxis(1),100,1);
            binding.Receive(copy,same,voice,true);
            Check(binding.Flow[VoiceResult.Spacing]==1&&binding.Flow[VoiceResult.Learned]==0&&owner.Speaker.Encounters==1,
                "Kayıttaki son sesle aynı zamana denk gelen bir kesit yeni öğrenme sayılmıyor");
            var sample=Fresh();var known=SpeakerOwner(sample);var sense=sample.Attention.Speaker;
            for(int i=0;i<6;i++)sense.Receive(sample,VariedUtterance(sample,known,90+i*35,i+1),
                SpeechAxis(i<3?i:3),true);
            var losses=new SpeakerLosses();
            losses.Record(sense.Flow,known.Speaker.Encounters,6,6,VoiceResult.Restarted);
            Check(known.Speaker.Encounters==2&&sense.Flow[VoiceResult.Restarted]==3&&
                losses.FinalPair==1&&losses.Restart==0&&losses.Restarts==3&&losses.Columns(1).Split(',').Length==13,
                "Son fırsatta kurulan çift önceki üç aday değişiminden ayrı ve yalnız bir eksik oturum sayılıyor");
        }
        static void DecoderFlowCheck(short[] audio){
            var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
            var window=SpeechWindow(b,p,100);var done=new TaskCompletionSource<SpeechPrint>();
            using(var worker=new WordListener(message=>Console.WriteLine(message))){
                if(!worker.Submit(audio,"test",false,true,(words,features,call,decoded)=>done.TrySetResult(decoded))||
                    !done.Task.Wait(15000))throw new Exception("Ses işçisi geri dönmedi");
                var print=done.Task.Result;
                s.Receive(b,window,print,true);s.Receive(b,window,print,true);
                Check(print!=null&&s.Flow.Started==1&&s.Flow.Waiting==0&&s.Flow[VoiceResult.InsufficientTiming]==1&&
                    p.Speaker.Encounters==0,"Türkçe test kaydı bir kez çözümleniyor, bağımsız yüz zamanlaması yoksa kişiye yazılmıyor");
            }
        }
    }
}
