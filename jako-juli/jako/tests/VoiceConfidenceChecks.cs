using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void VoiceConfidenceChecks(string dir){
            var a=SpeechAxis(0);var other=SpeechAxis(1);
            var bird=Fresh();var p=SpeakerOwner(bird);var s=bird.Attention.Speaker;
            var t=p.Speaker;var recall=bird.Attention.Recall;
            foreach(int stamp in new[]{45,80,115})t.Learn(a,stamp,1);
            var original=t.ProtectedMean;var seed=bird.Seed;var decision=bird.Action;
            int neutral=0,accurate=0,reversed=0;
            for(int i=0;i<64;i++){
                int at=420+22*i;
                bool brief=i%2==0,conflict=i<32?brief:!brief;
                var cue=SpeechAxis(0,0,brief?96:260);
                double prior=t.Evidence(cue,at,bird.Traits.Retention);
                var window=ReplayCue(bird,at,9137+2*i);
                s.Receive(bird,window,cue,true);
                double actual=recall.Anticipation(at);
                if(i<10&&Near(actual,prior))neutral++;
                if(conflict?actual<prior-.08:actual>prior+.08){
                    if(i>=20&&i<32)accurate++;
                    if(i>=52)reversed++;
                }
                VisibleAfterCue(bird,p,BandTest(1),at);
                var review=VariedUtterance(bird,p,at+5,9138+2*i,false);
                // Only the cue length varies. All verification vectors have
                // 180 frames, and a duplicate callback cannot train twice.
                s.Receive(bird,review,conflict?other:a,true);
                s.Receive(bird,review,a,true);
            }
            Check(neutral==10&&accurate==12,
                "İlk ipuçları güveni değiştirmiyor, ayrı sınamalar iki uzunlukta farklı hatayı öngörüyor");
            Check(reversed==12&&t.Confidence.Count==24&&t.Checks>54&&t.Checks<=64,
                "İlişki tersine döndüğünde yeni bağımsız örnekler eski güven sırasını değiştirebiliyor");
            Check(t.Encounters==3&&original==t.ProtectedMean&&t.Recalls==64&&s.Flow.Waiting==0&&
                t.Mean.SequenceEqual(a.Cells)&&bird.Seed==seed&&bird.Action==decision,
                "Güven farkı ses kimliğini, tekrar sayısını ve davranış seçimini değiştirmiyor");
            var guess=t.Confidence.Predict(260,bird.ObservationTime);
            Check(t.RecallStrength(guess,.12)==.12&&t.RecallStrength(guess,.19)==.19&&
                t.RecallStrength(guess,.24)*Math.Exp(-8/VisualRecall.StrengthDecay)>.1&&
                t.Evidence(other,bird.ObservationTime,1)==0,
                "Zayıf ipucunun kabulü ve sonraki sekiz saniyedeki karşılaştırma olanağı korunuyor");
            var store=new Store(Path.Combine(dir,"ses-guven"));store.Save(bird);
            var copy=Store.Read(store.FileName).People[0].Speaker;
            var xml=XDocument.Load(store.FileName).Descendants("Speaker").Single();
            Check(copy.Confidence.Count==0&&copy.Checks==t.Checks&&Near(copy.Error,t.Error)&&
                copy.Mean==null&&!xml.Descendants("Confidence").Any()&&!xml.Descendants("Forecast").Any(),
                "Geçici ses uzunlukları ve beklenen hatalar kayıt dosyasına yazılmıyor");

            var trial=new TrialError();var trace=new SpeakerTrace();
            foreach(int at in new[]{45,80,115})trace.Learn(a,at,1);
            trace.Recalls=40;
            for(int i=0;i<20;i++){
                var forecast=trace.Confidence.Predict(i==0?90:270,150+i);
                trace.Review(a.Cells,i%2==0?a:other,0,trial,forecast);
            }
            Check(trace.Checks==1&&trace.Confidence.Count==1&&Near(trial.Mean,.4)&&Near(trace.Error,.4),
                "Yirmi yeniden karşılaştırma aynı ilk ipucuna tek bir düzeltilmiş hata bırakıyor");
            var first=trace.Confidence.Predict(270,200);
            trace.Review(a.Cells,SpeechAxis(0,1),0,new TrialError(),first);
            trace.Review(a.Cells,other,0,null,first);
            Check(trace.Checks==2&&trace.Confidence.Count==1,
                "Belirsiz veya tekrar izi çıkarılamayan ses koşullu öğrenmeye eklenmiyor");
            for(int i=0;i<35;i++)
                trace.Review(a.Cells,i%2==0?other:a,0,new TrialError(),trace.Confidence.Predict(185,230+i));
            var flat=trace.Confidence.Predict(100,300);
            Check(trace.RecallStrength(flat,.4)==.4&&trace.Confidence.Count==24,
                "Tek uzunlukta duyulan farklı sonuçlar kısa seslere genellenmiyor");
            trace.ExpireVerification(2065);
            Check(trace.Confidence.Count==0,"Yarım saati geçen uzunluk karşılaştırmaları oturum belleğinden çıkıyor");
            int cleared=0;
            foreach(string cause in new[]{"clock","reset","revoke","session","lock","profile","pause"}){
                bird=CueTrialBird(1081,0,out p);s=bird.Attention.Speaker;
                s.Receive(bird,VariedUtterance(bird,p,425,914,false),a,true);
                if(p.Speaker.Confidence.Count!=1)continue;
                switch(cause){
                    case "clock":bird.Time=400;break;
                    case "reset":s.Clear();break;
                    case "revoke":s.Enabled=false;break;
                    case "session":bird.Attention.Recall.Clear();break;
                    case "lock":p.Speaker.Lock();break;
                    case "profile":bird.People.Remove(p);break;
                    case "pause":bird.Paused=true;break;
                }
                s.Expire(bird);
                if(p.Speaker.Confidence.Count==0)cleared++;
            }
            Check(cleared==7,"Oturum, izin, profil, kilit, duraklama ve saat sınırlarında ses güveni temizleniyor");
            CueMatchChecks(dir);
        }
    }
}
