using System;
using System.Linq;

namespace Tunek
{
    // Session totals only. No person, image, timestamp, audio or feature
    // vector survives a call. Counting never feeds the recognition path.
    internal sealed class RecognitionFlow
    {
        internal const int MinWidth=60;
        long frames,faces,small,blocked,scored,matched,ambiguous;
        internal void Count(CameraSense.FaceView view,Person identified){
            frames++;
            if(view.Count==0)return;
            faces++;
            if(view.Count!=1||view.Multiple){ambiguous++;return;}
            if(view.Box.Width<MinWidth){small++;return;}
            if(!view.Suitable){blocked++;return;}
            if(!view.Matched)return;
            scored++;
            if(identified!=null&&identified.Owner)matched++;
        }
        internal void Clear(){frames=faces=small=blocked=scored=matched=ambiguous=0;}
        internal string FaceSummary(){
            if(frames==0)return "Bu oturumda henüz görüş karesi değerlendirilmedi.";
            if(faces==0)return "Bu oturumda "+frames+" kare incelendi, yüz görülmedi.";
            string text="Bu oturumda "+faces+" karede yüz görüldü. "+scored+" karşılaştırma · "+matched+" bakıcı eşleşmesi";
            if(small+blocked+ambiguous>0)text+="\n"+small+" küçük · "+blocked+" örtülü · "+ambiguous+" birden çok yüz";
            return text;
        }
        internal static void Describe(CareReading reading,CameraSense camera,Bird bird){
            if(!camera.ProfilesAllowed||!bird.Attention.Recall.Enabled){
                reading.FaceLearning="Bu oturumda yüz belleği kapalı.";
                reading.VoiceLearning="Yüz belleği kapalıyken ses eşleştirilmez.";
                return;
            }
            var owner=bird.People.FirstOrDefault(p=>p.Owner);
            reading.FaceLearning=owner!=null&&owner.Vector==null?"Kayıtlı yüz şablonu açılamadı.":camera.Recognition.FaceSummary();
            var speaker=bird.Attention.Speaker;
            if(!camera.VoiceAllowed||!speaker.Enabled)reading.VoiceLearning="Bu oturumda ses eşleştirmesi kapalı.";
            else if(owner==null||owner.Vector==null||owner.Engram.Pattern==null)
                reading.VoiceLearning="Eşleştirme için kullanılabilir yüz izi bekleniyor.";
            else if(owner.Speaker.Encounters>0&&owner.Speaker.Mean==null)
                reading.VoiceLearning="Kayıtlı ses şablonu açılamadı.";
            else reading.VoiceLearning=VoiceSummary(speaker.Flow);
        }
        internal static string VoiceSummary(SpeakerFlow f){
            if(f.Started==0)return "Bu oturumda henüz ses kesiti değerlendirilmedi.";
            string summary="Bu oturumda "+f.Started+" ses kesiti · "+f[VoiceResult.Learned]+" bellek güncellemesi";
            if(f.Waiting>0)summary+=" · "+f.Waiting+" bekliyor";
            long most=0;string reason="";
            Action<long,string> consider=(n,label)=>{if(n>most){most=n;reason=label;}};
            consider(f[VoiceResult.UncertainFace],"Yüz veya ağız verisi belirsiz");
            consider(f[VoiceResult.MissingFrames],"Görüntü aralıklı");
            consider(f[VoiceResult.StillFace],"Ağız hareketi yetersiz");
            consider(f[VoiceResult.WeakTiming]+f[VoiceResult.InsufficientTiming],"Ses ve hareket uyumu belirsiz");
            consider(f[VoiceResult.CommonMotion],"Baş ve ağız birlikte hareketli");
            consider(f[VoiceResult.NoHistory],"Yüz görünmeden tanımaya yetecek ses izi yok");
            consider(f[VoiceResult.NoSpeech]+f[VoiceResult.OtherCall],"Konuşma ayrıştırılamadı");
            consider(f[VoiceResult.NoVector]+f[VoiceResult.ShortVector],"Ses özellikleri yetersiz");
            consider(f[VoiceResult.Duration],"Uygun süre dışında");
            consider(f[VoiceResult.Repeat]+f[VoiceResult.Spacing],"Tekrar veya çok kısa ara");
            consider(f[VoiceResult.Provisional]+f[VoiceResult.Restarted],"Geçici ses adayı");
            consider(f[VoiceResult.Mismatch]+f[VoiceResult.VerifiedMismatch],"Ses izi uyuşmadı");
            consider(f[VoiceResult.QueueFull]+f[VoiceResult.Expired]+f[VoiceResult.Failed],"İşleme tamamlanamadı");
            return most==0?summary:summary+"\n"+reason+" · "+most;
        }
    }
}
