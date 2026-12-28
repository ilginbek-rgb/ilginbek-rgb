using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird TrainingVoice(out Person p){
            var b=Fresh();p=SpeakerOwner(b);
            foreach(int at in new[]{45,80,115})p.Speaker.Learn(SpeechAxis(0),at,1);
            return b;
        }
        static SpeakerBinding.Window ShiftTraining(Bird b,Person p,int end,int id,int ms,int seed,
            bool similar=false,int noise=0){
            var r=new Random(4763*id+349);var z=new Random(seed);var levels=new double[13];
            for(int i=0;i<=12;i++){
                double value=.1+.8*r.NextDouble();
                levels[i]=similar?(value>.5?.56:.1)+.34*z.NextDouble():value;
            }
            var pcm=EdgeEnvelope(levels);int shift=ms*Acoustics.Rate/1000;
            if(shift>0){Array.Copy(pcm,0,pcm,shift,pcm.Length-shift);Array.Clear(pcm,0,shift);}
            if(noise>0)for(int i=0;i<pcm.Length;i++)pcm[i]=(short)(.75*pcm[i]+z.Next(-noise,noise+1));
            b.Time=end;b.Fraction=0;b.PersonSeen=true;b.VisiblePerson=p;var s=b.Attention.Speaker;
            for(int j=0;j<=12;j++){
                double at=end-3+j*.25+shift/(double)Acoustics.Rate;
                if(at<=end)s.ViewAt(at,true,p,levels[j]*.25,.2);
            }
            var clip=s.Capture(b,end,3,false,pcm);
            if(clip==null||!clip.Distinct)throw new Exception("Eşzamanlı ses kesiti eksik "+id);
            return clip;
        }
        static void VisibleReplayChecks(){
            int blocked=0,collisions=0,freed=0,noisy=0;
            foreach(int ms in new[]{0,23,71,99,114,-1,-2})for(int k=0;k<24;k++){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;var a=SpeechAxis(0);
                int id=875137+113*k;var one=VariedUtterance(b,p,220,id,false);
                var data=one.ReplayShape;int state=b.Seed;var action=b.Action;
                s.Receive(b,one,a,true);var stored=p.Speaker.ProtectedMean;
                var next=ShiftTraining(b,p,260,id,Math.Max(ms,0),946271+k*233,ms==-1,ms==-2?350:0);
                int diff=0;for(int d=one.Rhythm^next.Rhythm;d!=0;d&=d-1)diff++;
                s.Receive(b,next,a,true);s.Receive(b,next,a,true);
                bool same=p.Speaker.Encounters==4&&stored==p.Speaker.ProtectedMean&&s.Flow[VoiceResult.Repeat]==1;
                if(ms>=0&&same)blocked++;
                if(ms==-2&&same)noisy++;
                if(ms==-1&&diff<4){collisions++;if(p.Speaker.Encounters==5)freed++;}
                if(data==null||data.Length>1218||one.ReplayShape!=null||next.ReplayShape!=null||
                    s.Flow.Waiting!=0||Ended(s.Flow)!=2||b.Seed!=state||b.Action!=action)
                    throw new Exception("Ses kesiti sahipliği veya mükerrer sonuç");
                At(b,280);s.Expire(b);
                if(!data.Any(x=>x!=0))throw new Exception("Özet erken silindi");
                At(b,280.01);s.Expire(b);
                if(data.Any(x=>x!=0))throw new Exception("Tekrar özeti uzattı");
            }
            Check(blocked==120,"Görünür konuşmacıda beş kesit kayması ve çift teslim ikinci kez öğretmiyor");
            Check(noisy==24,"Gürültüyle dolan sessiz aralıklar aynı ritimde yeni oy açmıyor");
            Check(collisions>=10&&freed>collisions/2,"Benzer ritimli farklı zarflarda kaldırılan gereksiz engel "+freed+"/"+collisions);
            ClearVisibleVoice();
            ReviewCannotTrain();
        }
        static void ClearVisibleVoice(){
            int cleared=0;
            foreach(string reason in new[]{"clear","permission","face","removed","sleep","rewind","lock","timeout","discard","reject"}){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;
                var one=VariedUtterance(b,p,220,1081,false);var saved=one.ReplayShape;
                s.Receive(b,one,SpeechAxis(0),true);
                var two=VariedUtterance(b,p,250,93,false);var waiting=two.ReplayShape;
                if(saved==null||waiting==null||!saved.Any(x=>x!=0)||!waiting.Any(x=>x!=0))
                    throw new Exception("Geçici ses özeti hazırlanamadı");
                switch(reason){
                    case "clear":s.Clear();break;
                    case "permission":s.Enabled=false;break;
                    case "face":b.Attention.Recall.Enabled=false;break;
                    case "removed":b.People.Remove(p);break;
                    case "sleep":b.Action=Act.Uyuyor;break;
                    case "rewind":At(b,210);break;
                    case "lock":p.Vector=null;break;
                    case "timeout":At(b,253.1);break;
                    case "discard":s.Discard(two,true);break;
                    case "reject":s.Receive(b,two,null,true);break;
                }
                s.Expire(b);s.Receive(b,two,SpeechAxis(0),true);
                bool keep=reason=="timeout"||reason=="discard"||reason=="reject";
                if(saved.Any(x=>x!=0)==keep&&waiting.All(x=>x==0)&&s.Flow.Waiting==0&&
                    p.Speaker.Encounters==4&&s.Flow.Started==Ended(s.Flow))cleared++;
                s.Clear();
            }
            Check(cleared==10,"Geçici konuşma özeti izin, kimlik, saat, uyku, kuyruk ve süre değişimlerinde temizleniyor");
        }
        static void ReviewCannotTrain(){
            Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;var a=SpeechAxis(0);
            var buffers=new byte[4][];
            for(int j=0;j<4;j++){
                int at=220+j*12;
                s.Receive(b,SpeechWindow(b,null,at),a,true);VisibleAfterCue(b,p,BandTest(1),at);
                var check=VariedUtterance(b,p,at+5,100+j,false);
                buffers[j]=check.ReplayShape;s.Receive(b,check,a,true);
            }
            Check(p.Speaker.Checks==4&&buffers[0].All(x=>x==0)&&buffers.Skip(1).All(v=>v.Any(x=>x!=0)),
                "Dördüncü bağımsız sınama ilk özeti siliyor, en çok üç özet kalıyor");
            var later=ShiftTraining(b,p,295,103,99,1);
            s.Receive(b,later,a,true);
            Check(p.Speaker.Encounters==3&&s.Flow[VoiceResult.Repeat]==1&&p.Speaker.Checks==4,
                "Zamanı kayan doğrulama kesiti sonradan eğitim örneğine dönüşmüyor");
            s.Clear();
            Check(buffers.All(v=>v.All(x=>x==0)),"Oturum kapanınca tüm karşılaştırma özetleri sıfırlanıyor");
        }
    }
}
