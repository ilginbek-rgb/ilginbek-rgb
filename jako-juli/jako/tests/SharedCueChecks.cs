using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird LinkedCues(int count,out Person p,out Person rival){
            var b=Fresh();p=SpeakerOwner(b);b.Attention.Speaker.Enabled=false;
            rival=new Person{Vector=SpeechAxis(9).Cells};b.People.Add(rival);
            var words=Enumerable.Range(0,count).Select(k=>Symbol((char)('a'+k))).ToArray();
            foreach(double t in new[]{100.0,140.0,180.0,220.0}){
                At(b,t);
                var sample=t<=140?words.Concat(new[]{Symbol('z')}).ToArray():words;
                b.Mind.Language.Learn(b,sample,new double[LanguageMemory.Dimensions],t,"deney",p);
                if(t<=140)SocialLearning.Hear(b,rival,Learned(b,'a').Voice,t);
            }
            b.PersonSeen=false;b.VisiblePerson=null;b.Attention.Recall.Clear();return b;
        }
        static void SharedCueTrials(){
            int trials=0;
            foreach(int count in new[]{1,2,3,5})
            foreach(bool reverse in new[]{false,true})
            foreach(bool swap in new[]{false,true})
            foreach(bool repeat in new[]{false,true})
            foreach(int result in new[]{0,1,2})
            foreach(bool delayed in new[]{false,true}){
                Person p,other;var b=LinkedCues(count,out p,out other);var recall=b.Attention.Recall;
                var weak=p.SoundLinks.Single(l=>l.Pairings==2);
                var numbers=p.SoundLinks.Select(l=>l.Number).ToArray();
                if(reverse){p.SoundLinks.Reverse();b.People.Reverse();}
                if(swap)Array.Reverse(numbers);
                if(repeat)numbers=numbers.Concat(Enumerable.Repeat(Learned(b,'a').Voice.Number,12)).ToArray();
                At(b,230);int seed=b.Seed;var action=b.Action;var intention=b.Mind.Intention;
                recall.Cue(b,230,10230,numbers);double before=recall.Anticipation(230);
                // A duplicate subset cannot replace the original prediction.
                if(repeat){At(b,230.4);recall.Cue(b,230.4,10230.4,Learned(b,'a').Voice.Number);}
                var seen=result==2?other:p;var edges=BandTest(result==0?1:0);
                if(delayed){At(b,231);recall.See(b,seen,seen.Vector,null,10231);}
                At(b,231.25);recall.See(b,seen,seen.Vector,edges,10231.25);
                for(int i=1;i<=4;i++){At(b,231.25+.25*i);recall.See(b,seen,seen.Vector,edges,10231.25+.25*i);}
                // A different, initially unusable face cancels the pending review.
                bool scored=result!=2||!delayed;
                double error=!scored||result==0?0:result==1?4.0/7:1;
                if(!(before>.12)||p.Engram.Tests!=(scored?1:0)||!Near(p.Engram.Error,error)||
                    !Near(p.SoundLinks.Sum(l=>l.ReviewMass),p.Engram.Tests)||weak.ReviewMass!=0||
                    other.SoundLinks.Single().ReviewMass!=0||b.Seed!=seed||b.Action!=action||b.Mind.Intention!=intention)
                    throw new Exception("Ortak ipucu sınaması "+count+" "+result+" "+delayed);
                foreach(var link in p.SoundLinks.Where(l=>l!=weak)){
                    if(!Near(link.ReviewMass,scored?1.0/count:0)||!Near(link.PredictionError,error)||
                        link.Probes!=(scored&&count==1?1:0))throw new Exception("Bağın kanıt payı");
                }
                trials++;
            }
            Check(trials==192,"192 dizide bağlantı ve sözcük sırası ile tekrarlar sonucu değiştirmiyor, tek sınama en güçlü bağlarda paylaşılıyor");
        }

        static void SharedCueChecks(string dir){
            RecheckLearning(dir);
            CloseCueChecks();
            SharedCueTrials();
            foreach(bool reverse in new[]{false,true}){
                Person a,rival;var pair=LinkedCues(2,out a,out rival);var memory=pair.Attention.Recall;
                var voice=Learned(pair,'a').Voice;
                foreach(double t in new[]{180.0,220.0})SocialLearning.Hear(pair,rival,voice,t);
                if(reverse){pair.People.Reverse();a.SoundLinks.Reverse();}
                At(pair,230);memory.Cue(pair,230,230,new[]{voice.Number,Learned(pair,'b').Voice.Number});
                if(memory.Activity!=null||memory.Anticipation(230)!=0)throw new Exception("Kişiler arası ortak ipucu");
                At(pair,231);memory.See(pair,a,a.Vector,BandTest(0),231);
                Check(a.Engram.Tests==0&&pair.People.SelectMany(x=>x.SoundLinks).All(l=>l.ReviewMass==0),
                    "İki kişide eşit destek, bir kişide ek sözcük olsa bile sahte doğrulama üretmiyor · sıra "+(reverse?2:1));
            }
            Person p,other;var b=LinkedCues(3,out p,out other);var recall=b.Attention.Recall;
            var links=p.SoundLinks.Where(l=>l.Pairings==4).ToArray();
            var numbers=links.Select(l=>l.Number).ToArray();
            At(b,230);recall.Cue(b,230,230,numbers);
            p.SoundLinks.Remove(links[1]);At(b,231);recall.See(b,p,p.Vector,BandTest(0),231);
            Check(p.Engram.Tests==0&&links.All(l=>l.ReviewMass==0),
                "Kaldırılan bağın ortak sınama payı sonradan kalanlara yazılmıyor");
            p.SoundLinks.Add(links[1]);other.SoundLinks.Clear();
            double before=0,after=0;
            for(int i=0;i<8;i++){
                double at=270+40*i;At(b,at);recall.Cue(b,at,at,numbers);
                if(i==0)before=recall.Anticipation(at);
                if(i==1)after=recall.Anticipation(at);
                At(b,at+1);recall.See(b,other,other.Vector,BandTest(0),at+1);
            }
            Check(p.Engram.Tests==8&&after<before*.93&&after>before*.91&&
                links.All(l=>Near(l.ReviewMass,8.0/3)&&Near(l.PredictionError,1)),
                "Sekiz bağımsız çelişki üç eşit bağda toplam sekiz gözlem, ilkinde ortak beklenti azalıyor");
            At(b,600);recall.Cue(b,600,600,numbers[0]);At(b,601);recall.See(b,p,p.Vector,p.Engram.Pattern,601);
            Check(p.Engram.Tests==9&&links[0].Probes==1&&Near(links[0].PredictionError,8.0/11)&&
                links.Skip(1).All(l=>l.Probes==0&&Near(l.PredictionError,1)),
                "Sonraki tekil doğrulama yalnızca duyulan sözcüğün hatasını azaltıyor");
            b.People.Remove(other);
            var store=new Store(Path.Combine(dir,"ortak-ipucu"));store.Save(b);
            var loaded=Store.Read(store.FileName);var saved=loaded.People.Single().SoundLinks;
            Check(!loaded.Attention.Recall.Enabled&&loaded.Attention.Recall.Activity==null&&
                links.All(l=>saved.Any(x=>x.Number==l.Number&&Near(x.ReviewMass,l.ReviewMass)&&Near(x.PredictionError,l.PredictionError))),
                "Paylaştırılmış kanıt ve tekil doğrulama kayıt dönüşünde korunuyor, geçici tahmin saklanmıyor");
            var xml=XElement.Load(store.FileName);var path=Path.Combine(dir,"ortak-eski.xml");
            foreach(var x in xml.Descendants("SharedProbes").ToList())x.Remove();
            xml.Save(path);var old=Store.Read(path).People.Single().SoundLinks;
            Check(old.All(x=>x.ReviewMass==x.Probes)&&old.Sum(x=>x.Probes)==1,
                "Eski kayda geriye dönük ortak sınama eklenmiyor");
            int refused=0;
            foreach(string value in new[]{"-0.01","NaN","INF","1000000001"}){
                xml=XElement.Load(store.FileName);xml.Descendants("SharedProbes").First().Value=value;
                xml.Save(path);try{Store.Read(path);}catch(InvalidDataException){refused++;}
            }
            Check(refused==4,"Geçersiz ortak kanıt değerleri kayıttan yüklenmiyor");
        }
    }
}
