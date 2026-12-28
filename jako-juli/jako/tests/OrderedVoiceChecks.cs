using System;

namespace Tunek
{
    public static partial class Checks
    {
        // A is the off-camera cue, B an intervening off-camera clip and C
        // a held-out, visible utterance. Delivery is independent of capture.
        static SpeakerBinding.Window BetweenClips(Bird b,double offset,double from,double end,double duration){
            var s=b.Attention.Speaker;
            for(double t=from+.25;t<=end;t+=.25)s.ViewAt(offset+t,false,null,0);
            At(b,end);return s.Capture(b,offset+end,duration,false);
        }
        static void ConfirmedShape(Bird b,Person p,double when){
            At(b,when);b.PersonSeen=true;b.VisiblePerson=p;
            b.Attention.Recall.See(b,p,p.Vector,BandTest(0),when);
            b.Attention.Speaker.ViewAt(when,true,p,.2,.2);
        }
        static void OrderedVoiceChecks(){
            SpeechSeparationChecks();
            int reviews=0,neutral=0;double reference=-1;
            foreach(double offset in new[]{0,10000})foreach(bool foreign in new[]{false,true})
            for(int delivery=1;delivery<=7;delivery++){
                Person p;var b=PreparedRecall(offset,out p);var s=b.Attention.Speaker;var e=b.Attention.Recall;
                var mean=p.Speaker.ProtectedMean;var middle=BetweenClips(b,offset,200,202,1.5);
                b.PersonSeen=true;b.VisiblePerson=p;int seed=b.Seed;var action=b.Action;
                for(int j=1;j<=7;j++){
                    double t=202+j*.25;At(b,t+.1);
                    if(j==1||j==4)e.See(b,p,p.Vector,j==1?null:BandTest(0),offset+t);
                    s.ViewAt(offset+t,true,p,.18,.2);
                    if(j==4&&delivery>=4&&(p.Engram.Tests!=0||e.Surprise(b.ObservationTime)!=0||p.Engram.Encounters!=2))
                        throw new Exception("Çözülmemiş ses sırasında görsel hata erken kaydedildi");
                    if(j==delivery){
                        s.Receive(b,middle,SpeechAxis(foreign?1:0),true);
                        s.Receive(b,middle,SpeechAxis(foreign?0:1),true);s.Discard(middle);
                    }
                }
                double surprise=e.Surprise(b.ObservationTime);
                if(reference<0)reference=surprise;
                var clip=TimedVoice(b,p,207,sensorOffset:offset);s.Receive(b,clip,SpeechAxis(0),true);
                if(p.Engram.Tests!=(foreign?0:1)||p.Speaker.Checks!=p.Engram.Tests||p.Speaker.Encounters!=3||
                    !Near(surprise,foreign?0:reference)||!Near(p.Engram.Error,foreign?0:4.0/7)||
                    !Near(p.Speaker.Error,foreign?0:.2*4/7)||p.Speaker.ProtectedMean!=mean||s.Flow.Waiting!=0||
                    s.Flow.Started!=Ended(s.Flow)||seed!=b.Seed||action!=b.Action)
                    throw new Exception("Ses ve görüntü sırası "+delivery+" "+offset+" "+foreign);
                if(foreign)neutral++;else reviews++;
            }
            Check(reviews==14&&neutral==14&&reference>0,"İki cihaz saatinde yedi çözüm sırası aynı hatayı koruyor, araya giren yabancı ses yansız kalıyor");
            MultipleInterveningClips();UnresolvedVoiceChecks();CueStillDecoding();ReplacedVoiceTrial();
        }
        static void MultipleInterveningClips(){
            foreach(bool reverse in new[]{false,true})foreach(int foreign in new[]{0,1,2}){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var first=BetweenClips(b,0,200,201.5,1);var second=BetweenClips(b,0,201.5,202.5,1);
                ConfirmedShape(b,p,202.75);
                At(b,203);s.Receive(b,reverse?second:first,SpeechAxis(foreign==(reverse?2:1)?1:0),true);
                if(p.Engram.Tests!=0)throw new Exception("Tek ara ses iki kesiti birden çözdü");
                At(b,203.1);s.Receive(b,reverse?first:second,SpeechAxis(foreign==(reverse?1:2)?1:0),true);
                var clip=VariedUtterance(b,p,205,1,false,length:8);
                if(clip==null||!clip.Distinct)throw new Exception("İkinci ses bağımsız değil");
                s.Receive(b,clip,SpeechAxis(0),true);
                if(p.Engram.Tests!=(foreign==0?1:0)||p.Speaker.Checks!=p.Engram.Tests||s.Flow.Waiting!=0||
                    p.Speaker.Recalls!=1||p.Speaker.Encounters!=3)throw new Exception("İki ara sesin sırası "+foreign+" "+reverse);
            }
            Check(true,"İki ara kesit her iki sırada çözüldüğünde tek yabancı ses doğrulamayı engelliyor");
        }
        static void UnresolvedVoiceChecks(){
            foreach(string mode in new[]{"good","foreign","early","earlyForeign","timeout","discard","queue","noVector","short","sleep","permission","reset","removed"}){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var middle=BetweenClips(b,0,200,202,1.5);ConfirmedShape(b,p,202.25);
                if(mode=="good"||mode=="foreign"||mode.StartsWith("early")){
                    var c=VariedUtterance(b,p,205,1,false,length:9);
                    if(c==null||!c.Reviewable||!c.Distinct)throw new Exception("Sınama kesiti eksik");
                    if(mode.StartsWith("early"))s.Receive(b,c,SpeechAxis(0),true);
                    s.Receive(b,middle,SpeechAxis(mode=="foreign"||mode=="earlyForeign"?1:0),true);
                    if(!mode.StartsWith("early"))s.Receive(b,c,SpeechAxis(0),true);
                }else{
                    At(b,202.5);
                    switch(mode){
                        case "timeout":At(b,205.01);s.Expire(b);break;
                        case "discard":case "queue":s.Discard(middle,mode=="queue");break;
                        case "noVector":s.Receive(b,middle,null,true);break;
                        case "short":s.Receive(b,middle,SpeechAxis(0,0,50),true);break;
                        case "sleep":b.Action=Act.Uyuyor;s.Expire(b);break;
                        case "permission":b.Attention.Recall.Enabled=false;b.Attention.Recall.Enabled=true;break;
                        case "reset":s.Clear();break;
                        case "removed":b.People.Remove(p);break;
                    }
                    s.Receive(b,middle,SpeechAxis(0),true);
                }
                if(p.Engram.Tests!=(mode=="good"?1:0)||p.Speaker.Checks!=p.Engram.Tests||p.Speaker.Encounters!=3||
                    s.Flow.Waiting!=0||Ended(s.Flow)!=s.Flow.Started)
                    throw new Exception("Bekleyen kesit sonlandırma hatası "+mode);
            }
            Check(true,"Erken doğrulama, zaman aşımı, izin kaybı ve kuyruk hatası dahil 13 kapanışta tek kesin sonuç");
        }
        static void CueStillDecoding(){
            foreach(string mode in new[]{"discardBefore","discardAfter","missingBefore","missingAfter","same","foreign"}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var voice=SpeechAxis(0);
                foreach(int i in new[]{45,80,115})p.Speaker.Learn(voice,i,1);
                var cue=SpeechWindow(b,null,200);var middle=BetweenClips(b,0,200,202,1.5);
                if(mode=="discardBefore")s.Discard(middle,true);
                if(mode=="missingBefore")s.Receive(b,middle,null,true);
                At(b,202.1);s.Receive(b,cue,voice,true);
                if(mode=="discardAfter")s.Discard(middle,true);
                if(mode=="missingAfter")s.Receive(b,middle,null,true);
                ConfirmedShape(b,p,202.25);
                if(p.Engram.Tests!=0)throw new Exception("Kuyruktaki ilk ses erken puan aldı "+mode);
                At(b,202.5);s.Receive(b,middle,SpeechAxis(mode=="foreign"?1:0),true);
                var c=VariedUtterance(b,p,205,1,false,length:9);s.Receive(b,c,voice,true);
                if(p.Speaker.Recalls!=1||p.Engram.Tests!=(mode=="same"?1:0)||p.Speaker.Checks!=p.Engram.Tests||
                    p.Speaker.Encounters!=3||s.Flow.Waiting!=0)throw new Exception("Geç çözülen ilk ses "+mode);
            }
            Check(true,"İlk ses henüz çözülmeden araya giren kesitin kaybolması sonradan olumlu kanıt olmuyor");
        }
        static void ReplacedVoiceTrial(){
            foreach(int outcome in new[]{0,1,2}){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var old=BetweenClips(b,0,200,202,1.5);
                ConfirmedShape(b,p,202.25);b.PersonSeen=false;b.VisiblePerson=null;
                var next=BetweenClips(b,0,202.25,204.5,1.5);
                s.Receive(b,next,SpeechAxis(0),true);
                At(b,204.75);
                if(outcome==0)s.Discard(old);else s.Receive(b,old,SpeechAxis(outcome-1),true);
                if(p.Engram.Tests!=0)throw new Exception("Eski deneme yeni beklentiyi puanladı");
                s.ViewAt(204.75,false,null,0);ConfirmedShape(b,p,205);s.ViewAt(205.25,true,p,.2,.2);
                var verify=VariedUtterance(b,p,208,1,false,length:9);s.Receive(b,verify,SpeechAxis(0),true);
                if(p.Speaker.Recalls!=2||p.Speaker.Checks!=1||p.Engram.Tests!=1||p.Speaker.Encounters!=3||
                    s.Flow.Waiting!=0||s.Flow[VoiceResult.Reviewed]!=1)throw new Exception("Eski ses yeni denemeye karıştı");
            }
            Check(true,"Eski denemenin geciken sonucu sonraki görsel tahmini doğrulamıyor veya engellemiyor");
        }
    }
}
