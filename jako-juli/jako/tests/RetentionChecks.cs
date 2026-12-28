using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void RetentionChecks(string dir)
        {
            HearingCoverageChecks(dir);
            WordClockChecks(dir);
            TimedRetentionChecks(dir);
            var bird=Fresh();var mem=bird.Mind.Language;var person=new Person();
            bird.People.Add(person);
            var cues=new double[LanguageMemory.Dimensions];cues[0]=1;
            var other=new double[cues.Length];other[1]=1;
            var first=Symbol('m');At(bird,100);
            mem.Learn(bird,new[]{first},cues,100,"a",person);
            var word=mem.Entries.Single();int original=word.Voice.Number;
            var words=Enumerable.Range(0,1024).Select(i=>new HeardWord{Key=i.ToString("D24"),Confidence=.91,
                Features=new byte[108],Envelope=new byte[128*WordVoice.Width]}).ToList();
            At(bird,400);
            mem.Learn(bird,words,other,400,"a",person);
            Check(mem.Entries.Count==1025&&word==mem.Lookup(first.Key)&&mem.Find(original)==word.Voice&&
                person.SoundLinks.Count==1025&&person.SoundLinks.Any(l=>l.Number==original),
                "1024 yeni sözcük ilk izi ve kişi bağlantılarını silmiyor");
            Check(word.Support[0]==1&&mem.CueExposure[0]==1,"İlgisiz konuşma eski ipucunun desteğini aşındırmıyor");
            At(bird,500);mem.Learn(bird,new[]{words[0]},cues,500,"a",null);
            Check(word.Support[0]<1&&mem.CueExposure[0]>1,"Aynı ipucunda rakip deneyim desteği değiştiriyor");
            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName);var loaded=copy.Mind.Language;
            Check(new FileInfo(store.FileName).Length>8388608&&loaded.Entries.Count==1025&&
                loaded.Lookup(first.Key).Voice.Number==original&&loaded.Find(original).Heard==1&&
                loaded.CueExposure.SequenceEqual(mem.CueExposure)&&copy.People[0].SoundLinks.Count==1025,
                "8 MiB üzerindeki bellek tüm sözcük ve kişi bağlarıyla geri geliyor");
            double weak=word.Access(bird,90000);
            for(int i=0;i<500;i++)word.Access(bird,200+i);
            Check(weak<.35&&word.Access(bird,90000)==weak&&word.Voice.Heard==1&&word.Consolidation==0,
                "Geçen zaman erişimi azaltıyor, sık yoklama iz öğretmiyor");
            At(bird,90000);mem.Learn(bird,new[]{first,first},cues,90000,"b",person);
            mem.Learn(bird,new[]{first},cues,90001,"b",null);
            Check(word.Access(bird,90001)>.99&&word.Voice.Heard==2&&word.Voice.First==100&&
                word.Consolidation>0&&mem.Entries.Count==1025,"Geç yeniden duyum aynı izi tek seferde canlandırıyor");
            var a=Fresh();var b=Fresh();
            for(int i=0;i<4;i++){
                At(a,11000-12*(3-i));At(b,11000-3600*(3-i));
                foreach(var s in new[]{a,b})s.Mind.Language.Learn(s,new[]{first},cues,s.ObservationTime,"a",null);
            }
            var rapid=a.Mind.Language.Entries[0];var spaced=b.Mind.Language.Entries[0];
            Check(rapid.Voice.Heard==spaced.Voice.Heard&&rapid.LastEvidence==spaced.LastEvidence&&
                rapid.Access(a,100000)<spaced.Access(b,100000),"Eşit sayıda ve aynı son tarihte aralıklı deneyimin erişimi daha kalıcı");
            store.Save(b);var reloaded=Store.Read(store.FileName);var saved=reloaded.Mind.Language.Entries[0];
            Check(saved.Consolidation==spaced.Consolidation,"Pekişme kayıtla korunuyor");
            saved.Consolidation=Double.NaN;
            Check(!reloaded.Mind.Language.Valid(reloaded.ObservationTime),"Bozuk pekişme kaydı reddediliyor");
            loaded.CueExposure[0]=Double.NaN;
            Check(!loaded.Valid(copy.ObservationTime),"Geçersiz ipucu geçmişi reddediliyor");
        }
    }
}
