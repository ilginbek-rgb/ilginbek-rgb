using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird ReadSpeakerSession(Store store){
            var b=Store.Read(store.FileName);var p=b.People[0];
            if(b.Attention.Speaker.Enabled||p.Speaker.Mean!=null)throw new Exception("Ses kilidi");
            p.Unlock();
            if(p.Speaker.Mean!=null)throw new Exception("Yüz izni sesi açtı");
            p.Speaker.Unlock();b.Attention.Speaker.Enabled=b.Attention.Recall.Enabled=true;
            return b;
        }
        static void SpeakerVerificationChecks(string dir){
            var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
            var a=SpeechAxis(0);var far=SpeechAxis(1);
            for(int i=0;i<3;i++)
                s.Receive(b,VariedUtterance(b,p,80+35*i,i+1,false),i==2?SpeechAxis(0,.08):a,true);
            var trace=p.Speaker;var mean=trace.Mean.ToArray();
            double floor=trace.VerifiedFloor;
            Check(trace.Encounters==2&&trace.VerifiedAt==150&&floor>.94&&floor<.955&&mean.SequenceEqual(a.Cells),
                "Bağımsız doğrulama yalnız güveni ayarlıyor ve ilk iki sesin ortalamasına katılmıyor");
            var store=new Store(Path.Combine(dir,"dogrulanmis-ses"));
            // Normal shutdown clears session observations and locks both senses.
            s.Enabled=false;trace.Lock();p.Vector=null;p.Engram.Pattern=null;store.Save(b);
            var xml=XDocument.Load(store.FileName);
            var fields=xml.Descendants("Speaker").Single().Elements().Select(e=>e.Name.LocalName).ToArray();
            Check(fields.Except(new[]{"ProtectedMean","Encounters","Recalls","Checks","Last","Coherence","Error",
                "VerifiedAt","VerifiedFloor"}).Count()==0,"Doğrulama örneği, ritmi ve geçici adaylar kayda girmiyor");
            foreach(double similarity in new[]{.30,.86}){
                var copy=ReadSpeakerSession(store);var person=copy.People[0];var memory=person.Speaker;
                var sense=copy.Attention.Speaker;var rng=new Random(89411);
                var original=memory.ProtectedMean;
                for(int i=0;i<6;i++){
                    if(i==3){copy.Paused=true;sense.Expire(copy);copy.Paused=false;}
                    var w=VariedUtterance(copy,person,185+i*35,i+4,false);
                    sense.Receive(copy,w,StudyVoice(rng,similarity,.09,16,170),true);
                }
                Check(memory.Encounters==2&&memory.Last==150&&memory.VerifiedFloor==floor&&
                    memory.ProtectedMean==original&&memory.Mean.SequenceEqual(mean)&&
                    sense.Flow[VoiceResult.VerifiedMismatch]==3&&memory.Evidence(a,450,1)==0,
                    "Yeniden yükleme ve duraklama iki örneği başka sesle olgunlaştırmıyor · "+similarity);
                sense.Receive(copy,VariedUtterance(copy,person,460,10,false),SpeechAxis(0,.1,95),true);
                Check(memory.Encounters==3&&memory.Last==460&&memory.Evidence(a,470,1)>.12&&
                    memory.VerifiedAt==150&&memory.VerifiedFloor==floor,
                    "Yakın kısa kesit öğreniliyor, önceki doğrulamanın saati ileri taşınmıyor · "+similarity);
                copy.Time=1050;sense.Expire(copy);bool boundary=memory.VerifiedFloor==floor;
                copy.Time=1051;sense.Expire(copy);
                Check(boundary&&memory.VerifiedFloor==0&&memory.VerifiedAt==-1000&&memory.Encounters==3,
                    "İlk doğrulamanın 900 saniyesi dolunca yalnız geçici güven sınırı siliniyor · "+similarity);
            }
            int consistent=0;
            foreach(int end in new[]{1049,1050,1051})foreach(double wait in new[]{0,1.5,2.8}){
                var copy=ReadSpeakerSession(store);var person=copy.People[0];var sense=copy.Attention.Speaker;
                var w=VariedUtterance(copy,person,end,8,false);
                copy.Time=end+(int)wait;copy.Fraction=wait-(int)wait;sense.Expire(copy);
                sense.Receive(copy,w,StudyVoice(new Random(577),.86,.04,16,160),true);
                bool guarded=end<=1050;
                if(person.Speaker.Encounters==(guarded?2:3)&&sense.Flow.Waiting==0&&
                    sense.Flow[guarded?VoiceResult.VerifiedMismatch:VoiceResult.Learned]==1)consistent++;
            }
            Check(consistent==9,"Doğrulamanın son saniyesinde ses çözümleme gecikmesi öğrenme sonucunu değiştirmiyor");
            var delayed=ReadSpeakerSession(store);var owner=delayed.People[0];var binding=delayed.Attention.Speaker;
            for(int i=0;i<3;i++)
                binding.Receive(delayed,VariedUtterance(delayed,owner,1080+i*35,i+4,false),far,true);
            Check(owner.Speaker.Encounters==2&&owner.Speaker.Mean.SequenceEqual(far.Cells)&&
                owner.Speaker.VerifiedAt==1150,"Süre geçince eski yanlış çift üç bağımsız karşılaşmayla düzeltilebiliyor");
            // A legacy trace has no record of a held-out check.
            xml.Descendants("VerifiedAt").Remove();xml.Descendants("VerifiedFloor").Remove();
            var legacy=Path.Combine(dir,"eski-dogrulama.xml");xml.Save(legacy);
            var old=Store.Read(legacy).People[0].Speaker;old.Unlock();
            Check(old.VerifiedFloor==0&&old.VerifiedAt==-1000&&old.Mean.SequenceEqual(mean)&&old.Encounters==2,
                "Eski iki karşılaşmaya geriye dönük doğrulama eklenmiyor");
            old.VerifiedAt=151;old.VerifiedFloor=floor;bool bad=!old.Valid(500);
            old.VerifiedAt=150;old.VerifiedFloor=double.NaN;bad&=!old.Valid(500);
            old.VerifiedFloor=floor;old.Encounters=1;
            Check(bad&&!old.Valid(500),"Gelecekteki, geçersiz veya tek örnekli doğrulama kaydı reddediliyor");
        }
    }
}
