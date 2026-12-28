using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        const double SampleTime=1.0/Acoustics.Rate;
        static Bird WordClockSequence(double interval,double offset,string mode){
            var b=Fresh();var p=SpeakerOwner(b);b.Attention.Speaker.Enabled=false;
            var scene=b.Attention.Language;var id=new PeopleMemory();
            for(int i=0;i<32;i++){
                double wordEnd=100.13+i*interval;
                bool odd=i%2==1;
                double suffix=mode=="segment"&&odd?1.15:.15;
                double tail=mode=="tail"&&odd?1.02:mode=="jitter"?.28+.02*(i%8):.28;
                int queued=mode=="queued"?640*(i%8):0;
                double end=wordEnd+suffix,at=end+tail+queued*SampleTime,duration=1+suffix;
                id.NoFace();
                for(int j=-3;j<=0;j++){
                    At(b,end+j);id.Frame(b,p.Vector,1,null,offset+end+j);
                }
                // Pump runs before Life.Advance processes this tick.
                At(b,at-(mode=="step"?.016*(1+i%6):0));
                b.VisiblePerson=id.Current;b.PersonSeen=true;
                var episode=scene.Begin(b,"t",soundEnd:offset+end,overlap:id.During(p,offset+end,duration),
                    clock:new WordClock(at,queued,tail,duration));
                if(mode=="decode")At(b,at+2.4);
                scene.Recognized(b,episode,new[]{TimedSymbol('m',.5,1)}.ToList());
                At(b,at+7.5);scene.Tick(b);
                var link=p.SoundLinks.Single();int expected=interval>=30?i+1:1;
                if(link.Pairings!=expected||!Near(link.LastExposure,wordEnd)||
                    !Near(link.Updated,expected==1?100.13:wordEnd))
                    throw new Exception("Kişi zamanlaması "+interval+" "+mode+" "+offset+" "+i);
            }
            return b;
        }
        static void WordClockChecks(string dir){
            int sequences=0;
            foreach(double gap in new[]{29.75,30-SampleTime,30,30+SampleTime,30.25,31,40}){
                double strength=-1;
                foreach(double offset in new[]{0,11000,3000000})
                foreach(string mode in new[]{"fixed","tail","segment","jitter","queued","decode","step"}){
                    var b=WordClockSequence(gap,offset,mode);var link=b.People.Single().SoundLinks.Single();
                    if(strength<0)strength=link.Strength;
                    if(link.Strength!=strength||!b.Mind.Language.Valid(b.Time)||MixedWord(b,'m').Voice.Heard!=32)
                        throw new Exception("Ses kuyruğu veya teslim zamanı bağı değiştirdi");
                    sequences++;
                }
            }
            Check(sequences==147,"4.704 eşlikte kuyruk, bölüm sonu, çözümleme, cihaz saati ve kare adımı kişi bağını değiştirmiyor");
            WordClockRepeats(dir);WordClockInvalid();BufferedWordTime();
            FragmentedHearingChecks();
        }
        static void BufferedWordTime(){
            var tone=TimingTone(1500,640);var quiet=new short[640];
            int windows=0;
            foreach(int batch in new[]{1,3,8})foreach(double offset in new[]{0,11000}){
                const double origin=100.13;
                int processed=0;
                using(var ear=new Hearing()){
                    for(int i=0;i<2008;i++){
                        int delivered=Math.Min(2008,(i/batch+1)*batch);
                        double at=origin+delivered*.04;
                        ear.BeginBlock(offset+at,at,(delivered-i-1)*640);
                        ear.Segment(i<2000?tone:quiet,640,a=>{
                            double length=a.Length*SampleTime;
                            double end=ear.Timing(length).EndOf(TimedSymbol('x',.04,.12));
                            if(!Near(end,origin+processed*SampleTime+.12)||
                                !Near(ear.BlockEnd-ear.TailSeconds-offset,origin+(processed+a.Length)*SampleTime))
                                throw new Exception("Kesilmiş sesin zaman ızgarası");
                            processed+=a.Length;windows++;
                        });
                    }
                }
                if(processed!=2001*640)throw new Exception("Kesilmiş seste örnek kaybı");
            }
            Check(windows>6,"80 saniyelik yapay seste bir, üç ve sekiz tampon aynı sözcük zamanlarını veriyor");
        }
        static void ClockPhrase(Bird b,double first,double from,bool reverse){
            double end=first+4;At(b,end+1);
            var words=new[]{TimedSymbol('x',.5,1,.99),TimedSymbol('x',2,2.5,.88),TimedSymbol('x',4,4.5,.82)};
            if(reverse)Array.Reverse(words);
            b.Mind.Language.Learn(b,words,new double[LanguageMemory.Dimensions],end+1,"t",b.People.Single(),
                overlap:new PartnerInterval(from,5,5),clock:new WordClock(end+1,0,1,5));
        }
        static void WordClockRepeats(string dir){
            int cases=0;
            foreach(double from in new[]{0,1.5,2.01,4,4.1})foreach(bool reverse in new[]{false,true}){
                var b=Fresh();var p=new Person();b.People.Add(p);
                ClockPhrase(b,100,from,reverse);
                if(from>4){if(p.SoundLinks.Count!=0)throw new Exception("Kısmi sözcük eşleşti");}
                else{
                    var link=p.SoundLinks.Single();
                    if(link.Updated!=(from==0?100:from<=2?101.5:103.5)||link.LastExposure!=103.5||link.Pairings!=1)
                        throw new Exception("İlk ve son doğrulanmış eşlik");
                }
                cases++;
            }
            Check(cases==10,"Sözcük sırası ve en net tekrar kişiyi belirlemiyor, yalnız tam örtüşen tekrarlar süreyi belirliyor");
            var saved=Fresh();saved.People.Add(new Person());ClockPhrase(saved,100,0,true);
            var storage=new Store(Path.Combine(dir,"ses-kuyrugu"));storage.Save(saved);
            var xml=XDocument.Load(storage.FileName);
            var loaded=Store.Read(storage.FileName);
            ClockPhrase(loaded,133.5-SampleTime,0,false);
            var current=loaded.People.Single().SoundLinks.Single();
            bool stayed=current.Updated==100&&current.Pairings==1&&Near(current.LastExposure,137-SampleTime);
            ClockPhrase(loaded,167-SampleTime,0,false);
            Check(stayed&&current.Pairings==2&&Near(current.Updated,167-SampleTime)&&
                !xml.Descendants("WordClock").Any()&&!xml.Descendants("Clock").Any(),
                "Yükleme son tekrarı koruyor, bir örnek kısa aralık güçlenmiyor, oturum saati saklanmıyor");
            xml.Descendants("LastExposure").Remove();
            var old=Path.Combine(dir,"eski-eslik.xml");xml.Save(old);var legacy=Store.Read(old);
            ClockPhrase(legacy,130,0,false);
            Check(legacy.People.Single().SoundLinks.Single().Pairings==2,
                "Son maruziyeti olmayan eski kayıtta son güçlenme zamanı korunuyor");
        }
        static void WordClockInvalid(){
            int invalid=0;
            foreach(var clock in new[]{new WordClock(double.NaN,0,.28,2),new WordClock(200,0,0,2),
                new WordClock(100,-1,0,2),new WordClock(100,0,-1,2),new WordClock(.1,0,.28,2)}){
                var b=Fresh();var p=new Person();b.People.Add(p);At(b,100);
                b.Mind.Language.Learn(b,new[]{TimedSymbol('x',.25,.75)},new double[LanguageMemory.Dimensions],
                    100,"t",p,overlap:new PartnerInterval(0,2,2),clock:clock);
                if(p.SoundLinks.Count!=0||MixedWord(b,'x').Voice.Heard!=1)throw new Exception("Geçersiz eşlik saati");
                invalid++;
            }
            Check(invalid==5,"Eksik, gelecek veya bozuk zaman kişi bağlantısı kurmuyor, işitilen sözcük korunuyor");
        }
    }
}
