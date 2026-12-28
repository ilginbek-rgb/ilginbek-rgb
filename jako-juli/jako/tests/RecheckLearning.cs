using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        enum RecheckCase {
            Correct,Other,Changed,NoPair,Repeated,TooSoon,NoView,Late,Ambiguous,Blurred,Unordered,Missing,
            Competing,Shared,ChangedSeries,EarlierSeries,Permission,VoiceProfile,Forgotten,AnotherCue,Overlap,ExpiredRepeat,
            ChangedCandidate
        }
        static Bird WeakAssociation(bool sound,out Person p,out Motif voice){
            var b=Fresh();p=SpeakerOwner(b);b.Attention.Speaker.Enabled=false;
            var recall=b.Attention.Recall;recall.Clear();At(b,100);
            if(sound)voice=Acoustics.Hear(b,ThreeIntervals(new[]{10,8,12},0),"deney");
            else{
                b.Mind.Language.Learn(b,new[]{Symbol('q')},new double[LanguageMemory.Dimensions],100,"deney",p);
                voice=Learned(b,'q').Voice;
            }
            b.PersonSeen=false;b.VisiblePerson=null;
            var link=p.SoundLinks.Single();link.Pairings=250;link.Strength=1;
            link.Probes=30;link.PredictionError=1;
            return b;
        }

        static void RecheckTrial(RecheckCase mode,bool sound,double offset){
            Person p;Motif voice;var b=WeakAssociation(sound,out p,out voice);
            var rival=new Person{Vector=SpeechAxis(7).Cells};b.People.Add(rival);
            var recall=b.Attention.Recall;var link=p.SoundLinks.Single();var scene=b.Attention.Language;
            At(b,140);
            if(mode!=RecheckCase.NoPair)SocialLearning.Hear(b,p,voice,140);
            if(mode==RecheckCase.Competing)rival.SoundLinks.Add(new SoundLink{Number=voice.Number,
                Pairings=250,Updated=140,Strength=1,Probes=30,PredictionError=1});
            if(mode==RecheckCase.EarlierSeries)scene.NewCameraSeries(b.ObservationTime);
            if(mode==RecheckCase.Repeated){
                for(int i=1;i<40;i++){At(b,140+i);recall.Cue(b,140+i,offset+140+i,voice.Number);}
            }
            double time=mode==RecheckCase.TooSoon?169.99:180,end=offset+time;
            At(b,time);var episode=scene.Begin(b,"deney",shared:mode==RecheckCase.Shared,
                soundEnd:mode==RecheckCase.Missing?double.NaN:end);
            if(sound)scene.Nonverbal(b,episode,ThreeIntervals(new[]{10,8,12},0));
            else scene.Recognized(b,episode,new[]{Symbol('q'),Symbol('q')}.ToList());
            if(recall.Activity!=null||recall.Anticipation(time)!=0||recall.Strength(time)!=0||recall.Surprise(time)!=0||
                link.ReviewMass!=30||link.PredictionError!=1)throw new Exception("Sınama etkinliğe dönüştü "+mode);
            if(mode==RecheckCase.ChangedSeries)scene.NewCameraSeries(time);
            if(mode==RecheckCase.Permission){recall.Enabled=false;recall.Enabled=true;}
            if(mode==RecheckCase.VoiceProfile)b.Attention.Speaker.Enabled=true;
            if(mode==RecheckCase.Forgotten)p.SoundLinks.Remove(link);
            if(mode==RecheckCase.AnotherCue){At(b,time+.05);recall.Cue(b,time+.05,end+.05,voice.Number+99);}
            if(mode==RecheckCase.Overlap){At(b,time+.05);SocialLearning.Hear(b,p,voice,time+.05);}
            var identity=new PeopleMemory();
            if(mode==RecheckCase.Ambiguous)identity.Frame(b,SpeechAxis(2).Cells,.75,null,end+.02);
            if(mode==RecheckCase.ChangedCandidate){At(b,time+.1);identity.Frame(b,rival.Vector,.75,BandTest(0),end+.1);}
            if(mode==RecheckCase.ExpiredRepeat){At(b,time+2);recall.Cue(b,time+2,end+2,voice.Number);}
            if(mode==RecheckCase.NoView){
                At(b,time+10);recall.Fade(b);time+=40;end+=40;At(b,time);recall.Cue(b,time,end,voice.Number);
            }
            double delta=mode==RecheckCase.Unordered?-.1:mode==RecheckCase.Late||mode==RecheckCase.ExpiredRepeat?1.55:.1;
            if(mode==RecheckCase.ChangedCandidate)delta=.85;
            var seen=mode==RecheckCase.Other?rival:p;int seed=b.Seed;var action=b.Action;var intent=b.Mind.Intention;
            var edges=BandTest(mode==RecheckCase.Changed?0:1);
            for(int k=0;k<5;k++){
                At(b,time+Math.Max(.01,delta)+.75*k);
                identity.Frame(b,seen.Vector,.75,mode==RecheckCase.Blurred&&k==2?null:edges,end+delta+.75*k);
            }
            bool assessed=mode==RecheckCase.Correct||mode==RecheckCase.Changed||mode==RecheckCase.Other;
            double error=mode==RecheckCase.Correct?11.0/12:mode==RecheckCase.Changed?1-3.0/84:1;
            if(link.ReviewMass!=(assessed?31:30)||!Near(link.PredictionError,error)||p.Engram.Tests!=0||
                p.Speaker.Encounters!=0||rival.SoundLinks.Any(x=>x.ReviewMass!=30)||recall.Surprise(b.ObservationTime)!=0||
                b.Action!=action||b.Seed!=seed||b.Mind.Intention!=intent||identity.Current!=seen)
                throw new Exception("Sessiz sınama "+mode+" "+sound+" "+offset+" "+link.ReviewMass+" "+link.PredictionError);
        }
        static void RecheckLearning(string dir){
            RecheckOverlapChecks(dir);
            int trials=0;
            foreach(double offset in new[]{0,10000.0})foreach(bool sound in new[]{false,true})
            foreach(RecheckCase mode in Enum.GetValues(typeof(RecheckCase))){RecheckTrial(mode,sound,offset);trials++;}
            Check(trials==92,"92 dizide yalnız yeni, ayrı ve zaman sıralı kanıt zayıflamış bağı sessizce sınıyor");
            RecheckWithoutView();
            Person p;Motif voice;var b=WeakAssociation(false,out p,out voice);var recall=b.Attention.Recall;
            var link=p.SoundLinks.Single();var storage=new Store(Path.Combine(dir,"yeniden-sinama"));
            At(b,140);SocialLearning.Hear(b,p,voice,140);At(b,180);recall.Cue(b,180,180,voice.Number);
            storage.Save(b);var copy=Store.Read(storage.FileName);var restored=copy.People.Single();restored.Unlock();
            var saved=restored.SoundLinks.Single();var again=copy.Attention.Recall;again.Enabled=true;
            At(copy,181);again.See(copy,restored,restored.Vector,BandTest(1),181);
            At(copy,220);again.Cue(copy,220,220,voice.Number);At(copy,221);again.See(copy,restored,restored.Vector,BandTest(1),221);
            Check(saved.ReviewMass==30&&saved.PredictionError==1&&restored.Engram.Tests==0,
                "Bekleyen sınama ve onu başlatan geçici iz yeni oturuma aktarılmıyor");
            At(b,181.55);recall.See(b,p,p.Vector,BandTest(1),181.55);
            At(b,220);recall.Cue(b,220,220,voice.Number);
            Check(link.Probes==31&&Near(link.PredictionError,11.0/12)&&recall.Anticipation(220)>.12,
                "Otuz yanlışın ardından yeni bağımsız doğrulama eski hataları koruyarak sonraki sınamayı mümkün kılıyor");
            storage.Save(b);var persisted=Store.Read(storage.FileName).People.Single().SoundLinks.Single();
            Check(persisted.Probes==31&&Near(persisted.PredictionError,11.0/12),
                "Yalnız tamamlanmış yeniden sınamanın sonucu kayıtta korunuyor");
        }
        static void RecheckWithoutView(){
            Person p;Motif voice;var b=WeakAssociation(false,out p,out voice);var recall=b.Attention.Recall;
            var link=p.SoundLinks.Single();
            for(int i=0;i<400;i++){
                double at=140+80*i;At(b,at);recall.Fade(b);SocialLearning.Hear(b,p,voice,at);
                At(b,at+40);recall.Cue(b,at+40,at+40,voice.Number);
                if(recall.Activity!=null||recall.Anticipation(at+40)>0)throw new Exception("Görüntüsüz doğrulama");
            }
            Check(link.Pairings==650&&link.ReviewMass==30&&link.PredictionError==1,
                "400 yeni birliktelik ayrı bir görüntü olmadan eski hataları azaltmıyor");
            var other=new Person{Vector=SpeechAxis(7).Cells};b.People.Add(other);
            double last=b.ObservationTime;At(b,last+1.55);recall.See(b,other,other.Vector,BandTest(0),last+1.55);
            At(b,last+40);recall.Cue(b,last+40,last+40,voice.Number);
            At(b,last+41.55);recall.See(b,p,p.Vector,BandTest(1),last+41.55);
            Check(link.ReviewMass==31&&link.PredictionError==1,
                "Yeni bir birliktelik olmadan yanlış sınamanın ardından gelen yüz ikinci puan üretmiyor");
        }
    }
}
