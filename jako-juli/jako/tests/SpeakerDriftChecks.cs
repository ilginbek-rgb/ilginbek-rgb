using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird DriftHistory(){
            var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
            for(int k=0;k<8;k++)
                s.Receive(b,VariedUtterance(b,p,95+35*k,45000+k,false),SpeechAxis(0),true);
            // The verification period has ended. The offset is near enough
            // to pass the same timing and agreement gates as the centre.
            s.Receive(b,VariedUtterance(b,p,1300,46000,false),SpeechAxis(0,.60),true);
            return b;
        }
        static void SpeakerDriftChecks(){
            var b=DriftHistory();var p=b.VisiblePerson;var s=b.Attention.Speaker;var m=p.Speaker;
            Check(m.Last==1300&&m.Encounters==8&&m.Mean[127]>0&&m.Mean[127]<.005&&m.Coherence>.998,
                "Tek sıra dışı ses eşleşmesi sayılıyor, yerleşmiş ses merkezini ve tutarlılığını çok az değiştiriyor");
            var saved=(float[])m.Mean.Clone();double cohesion=m.Coherence;
            s.Receive(b,VariedUtterance(b,p,1308,46801,false),SpeechAxis(0,.60),true);
            s.Receive(b,VariedUtterance(b,p,1327,46000,false),SpeechAxis(0,.60),true);
            Check(m.Last==1300&&m.Encounters==8&&saved.SequenceEqual(m.Mean)&&m.Coherence==cohesion,
                "Yakın kesit ve aynı sesin yeniden oynatılması kalıcı değişim kanıtı oluşturmuyor");
            var control=DriftHistory();var c=control.VisiblePerson;
            for(int k=1;k<9;k++){
                s.Receive(b,VariedUtterance(b,p,1300+35*k,46000+k,false),SpeechAxis(0,.60),true);
                control.Attention.Speaker.Receive(control,VariedUtterance(control,c,1300+35*k,46000+k,false),SpeechAxis(0,.60),true);
            }
            Check(m.Encounters==16&&m.Mean[127]>.18&&m.Mean.SequenceEqual(c.Speaker.Mean)&&
                m.Coherence==c.Speaker.Coherence&&b.Seed==77&&b.Action==Act.Bakiniyor&&b.VocalMotif==0,
                "Ayrı ifadelerde aynı yöndeki değişim öğreniliyor, araya giren tekrarların ve kısa aralıkların ek ağırlığı yok");
            var split=DriftHistory();var q=split.VisiblePerson;
            for(int k=1;k<9;k++)
                split.Attention.Speaker.Receive(split,VariedUtterance(split,q,1300+35*k,46000+k,false),
                    SpeechAxis(0,k%2==0?.60:-.60),true);
            Check(q.Speaker.Encounters==16&&Math.Abs(q.Speaker.Mean[127])<.006&&q.Speaker.Coherence>.99,
                "Karşıt yönde eşit büyüklükte ses sapmaları tek yönde bir değişim olarak birikmiyor");
            // Compare each reset to a copy containing only persistent fields.
            int resetCount=0;
            foreach(string reset in new[]{"ara","kilit","izin","saat","duraklama","sahip"}){
                var test=DriftHistory();var who=test.VisiblePerson;var trace=who.Speaker;
                var baseline=new SpeakerTrace{Encounters=trace.Encounters,Coherence=trace.Coherence,
                    Last=trace.Last,ProtectedMean=(byte[])trace.ProtectedMean.Clone()};
                baseline.Unlock();
                double at=1335;
                switch(reset){
                    case "ara":at=1361;break;
                    case "kilit":trace.Lock();trace.Unlock();break;
                    case "izin":test.Attention.Speaker.Enabled=false;break;
                    case "saat":trace.ExpireVerification(1299);break;
                    case "duraklama":test.Paused=true;test.Attention.Speaker.Expire(test);break;
                    case "sahip":who.Owner=false;test.Attention.Speaker.Expire(test);break;
                }
                trace.Learn(SpeechAxis(0,.60),at,1);baseline.Learn(SpeechAxis(0,.60),at,1);
                if(trace.Last!=at||!trace.Mean.SequenceEqual(baseline.Mean)||trace.Coherence!=baseline.Coherence)
                    throw new Exception("Geçici ses yönü korundu / "+reset);
                resetCount++;
            }
            Check(resetCount==6,"Süre aşımı, kilit, izin kaybı, saat kesintisi, duraklama ve sahip kaydının devreden çıkması geçici ses yönünü siliyor");
        }
    }
}
