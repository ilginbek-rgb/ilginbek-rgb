using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void SetAuditoryTime(Bird bird,double when){
            bird.Time=Math.Floor(when);bird.Fraction=when-bird.Time;
        }
        static Bird SoundBouts(byte[] features,int samples,int bouts){
            var bird=Fresh();var partner=new Person();bird.People.Add(partner);bird.VisiblePerson=partner;
            var scene=bird.Attention.Language;
            for(int i=0;i<bouts;i++)for(int j=0;j<samples;j++){
                double at=100.25+240*i+j;SetAuditoryTime(bird,at);
                var sample=scene.Begin(bird,"ofis");SetAuditoryTime(bird,at+.55);
                scene.Nonverbal(bird,sample,features);
            }
            SetAuditoryTime(bird,280.8+240*(bouts-1));return bird;
        }
        static void NonverbalTiming(byte[] code){
            AcousticCaptureClock(code);
            SoundOutcomeClock();
            var b=Fresh();var a=new Person();var c=new Person();b.People.Add(a);b.People.Add(c);
            var scene=b.Attention.Language;b.Station=Place.Yemlik;b.VisiblePerson=a;
            SetAuditoryTime(b,100.25);var sample=scene.Begin(b,"ilk");b.VisiblePerson=c;b.Station=Place.Suluk;
            SetAuditoryTime(b,102.7);var sound=scene.Nonverbal(b,sample,code);
            Check(sound.Locations[(int)Place.Yemlik]==1&&sound.Locations[(int)Place.Suluk]==0&&a.SoundLinks.Single().Updated==100.25
                &&c.SoundLinks.Count==0&&scene.Nonverbal(b,sample,code)==null&&sound.Heard==1,
                "Geciken akustik sonuca ilk duyumdaki kişi, tünek ve kesirli zaman bir kez yazılıyor");
            b.VisiblePerson=a;b.People.Remove(a);SetAuditoryTime(b,180.7);sample=scene.Begin(b,"eski kişi");scene.Nonverbal(b,sample,code);
            Check(a.SoundLinks.Single().LastExposure==100.25,"Silinmiş bir kişinin nesnesinde işitsel bağlantı güncellenmiyor");
            b.VisiblePerson=null;sample=scene.Begin(b,"görünmüyor");b.VisiblePerson=c;scene.Nonverbal(b,sample,code);
            sample=scene.Begin(b,"kaynak belirsiz",true);scene.Nonverbal(b,sample,code);
            Check(c.SoundLinks.Count==0&&sound.Heard==4,"Sonradan görünen kişiye ve iki kaynağın paylaştığı ses kesitine kişi bağı eklenmiyor");
            SetAuditoryTime(b,200);var old=scene.Begin(b,"bir");var current=scene.Begin(b,"iki");scene.Nonverbal(b,current,code);
            SetAuditoryTime(b,200.3);var future=scene.Begin(b,"gelecek");SetAuditoryTime(b,200.2);
            var rejected=scene.Nonverbal(b,future,code)==null&&scene.Nonverbal(b,old,code)==null;
            var expired=scene.Begin(b,"süresi doldu");SetAuditoryTime(b,203.3);
            Check(rejected&&scene.Nonverbal(b,expired,code)==null&&sound.Heard==5,"Ters zaman, ters teslim sırası ve süresi dolan ses yeni bir karşılaşmaya dönüşmüyor");
        }
        static void AcousticCaptureClock(byte[] code){
            var quick=Fresh();var delayed=Fresh();
            Func<Bird,double,int,double,Motif> hear=(bird,delivery,queued,lag)=>{
                var scene=bird.Attention.Language;
                SetAuditoryTime(bird,delivery);
                var clip=scene.Begin(bird,"ofis",clock:new WordClock(delivery,queued,.25,.5));
                SetAuditoryTime(bird,delivery+lag);return scene.Nonverbal(bird,clip,code);
            };
            foreach(var bird in new[]{quick,delayed}){
                var first=hear(bird,101.25,8000,bird==quick?0:1.75);
                Check(first.First==100.5&&first.Last==100.5&&bird.Attention.PatternAlert(100.4)==0&&
                    Near(bird.Attention.PatternAlert(103),Math.Exp(-2.5/1.15)),
                    "Sesin dikkat izi, çözümleme gecikmesinden bağımsız olarak son ses örneğinden itibaren azalıyor");
            }
            var a=hear(quick,110.5,0,.25);var b=hear(delayed,111,8000,2);
            Check(a.Last==110.25&&b.Last==a.Last&&a.Heard==2&&b.Heard==2&&Near(a.Habituation,b.Habituation)&&
                Near(quick.Attention.PatternAlert(113),delayed.Attention.PatternAlert(113)),
                "Aynı iki fiziksel kayıtta tampon ve çözüm süreleri farklı olsa da alışma aynı");
            Check(Near(quick.Attention.PatternAlert(110),Math.Exp(-(110-100.5)/1.15)),
                "Beden önceki saniyeyi okurken henüz gelmemiş yeni ses, önceki duyumun izini silmiyor");
            var late=hear(delayed,113.25,48000,0);
            var replay=hear(delayed,113.5,48000,0);
            Check(late==null&&replay==null&&b.Heard==2&&b.Last==110.25,"Yeniden iletilen ve daha eski mikrofon aralığı yeni duyum sayılmıyor");
        }
        static void SoundOutcomeClock(){
            var forward=ThreeIntervals(new[]{10,8,12},0);
            var backward=ThreeIntervals(new[]{10,8,12},0,true);
            int paths=0;
            foreach(double origin in new[]{100.0,10000000.0})foreach(double phase in new[]{.125,.75})
            foreach(bool delayed in new[]{false,true})foreach(bool water in new[]{false,true})
            foreach(int edge in new[]{-1,0,1}){
                var b=Fresh();var scene=b.Attention.Language;
                double start=origin+phase,otherStart=start+.5;
                Func<double,byte[],Motif> hear=(at,code)=>{
                    double lag=delayed?.20:0;
                    SetAuditoryTime(b,at+lag);
                    return scene.Nonverbal(b,scene.Begin(b,"oda",clock:new WordClock(at+lag,0,lag,.5)),code);
                };
                var first=hear(start,forward);var second=hear(otherStart,backward);
                if(first==null||second==null||first==second)throw new Exception("Testin ayrı sesleri ölçülemedi");
                first.FoodExpectation=.72;first.WaterExpectation=.08;
                second.FoodExpectation=.1;second.WaterExpectation=.7;
                if(b.Attention.ExpectedBowl(start-1.0/Acoustics.Rate).HasValue||
                    b.Attention.ExpectedBowl(start)!=Place.Yemlik||
                    b.Attention.ExpectedBowl(otherStart-1.0/Acoustics.Rate)!=Place.Yemlik||
                    b.Attention.ExpectedBowl(otherStart).HasValue)throw new Exception("İlerideki ses önceki anın beklentisine karıştı");
                double span=14*b.Traits.Retention,atOutcome=start+span+edge/(double)Acoustics.Rate;
                SetAuditoryTime(b,atOutcome);
                if(water){b.WaterBowl=12;Life.FillWater(b);}
                else{b.Bowl=new double[3];Life.Fill(b,Food.Pelet);}
                bool both=edge<=0;
                double foodError=(water?0:1)-.10-(both?.72:0);
                double waterError=(water?1:0)-.70-(both?.08:0);
                double rate=.25*b.Traits.LearningRate/(both?2:1);
                double recent=rate*(1-.55*Life.Unit((atOutcome-otherStart)/span));
                double prior=rate*(1-.55*Life.Unit((atOutcome-start)/span));
                double fade=1-.17*b.Traits.LearningRate;
                if(!Near(first.FoodExpectation,both?Life.Unit(.72+prior*foodError):.72*fade)||
                    !Near(first.WaterExpectation,both?Life.Unit(.08+prior*waterError):.08*fade)||
                    !Near(second.FoodExpectation,Life.Unit(.10+recent*foodError))||
                    !Near(second.WaterExpectation,Life.Unit(.70+recent*waterError)))
                    throw new Exception("Kap sonucu sesin kesirli süresinin dışında paylaşıldı: "+origin+" / "+phase+" / "+edge);
                paths++;
            }
            Check(paths==48,"48 dizide yem ve su sonucunu yalnız süresi dolmamış sesler paylaşıyor, önceki anda ilerideki sesin beklentisi görünmüyor");
        }
        static void SharedWords(HeardWord token,bool swapped){
            var b=Fresh();var a=new Person();var c=new Person();b.People.Add(a);b.People.Add(c);
            var words=new List<HeardWord>{token,token};var scene=b.Attention.Language;
            for(int i=0;i<8;i++){
                double at=100.25+i*60;SetAuditoryTime(b,at);b.VisiblePerson=swapped?c:a;
                var first=scene.Begin(b,"ev");SetAuditoryTime(b,at+2);b.VisiblePerson=swapped?a:c;
                var second=scene.Begin(b,"ev");SetAuditoryTime(b,at+3);scene.Recognized(b,second,words);scene.Recognized(b,first,words);
                SetAuditoryTime(b,at+10);scene.Tick(b);
            }
            var word=b.Mind.Language.Entries.Single();var firstLink=(swapped?c:a).SoundLinks.Single();var secondLink=(swapped?a:c).SoundLinks.Single();
            Console.WriteLine("    Sekiz çift söz · sıralama {0}, kişi ağırlıkları {1:F6} / {2:F6}, sözcük kanıtı {3}",swapped,firstLink.Strength,secondLink.Strength,word.Voice.Heard);
            Check(word.Voice.Heard==8&&Near(firstLink.Strength,secondLink.Strength)&&secondLink.Updated-firstLink.Updated==2,
                "İki saniye arayla görülen kişiler sözcükle ayrı bağ kuruyor, ortak sözcük kanıtı tek kalıyor");
            var stranger=new Person();b.People.Add(stranger);b.VisiblePerson=stranger;
            var mixed=scene.Begin(b,"belirsiz",true);scene.Recognized(b,mixed,words);b.Time+=8;scene.Tick(b);
            Check(stranger.SoundLinks.Count==0,"Birden çok olası kaynakla işitilen sözcük tek kişiye yazılmıyor");
        }
        static void LinkClocks(string directory,byte[] features){
            var b=SoundBouts(features,181,1);var partner=b.People[0];var sound=b.Sounds[0];var link=partner.SoundLinks.Single();
            var store=new Store(directory);store.Save(b);var restored=Store.Read(store.FileName);
            var resumed=restored.People[0].SoundLinks.Single();Check(Near(resumed.Strength,link.Strength)&&resumed.Updated==link.Updated&&resumed.LastExposure==link.LastExposure,
                "Kesintisiz ses sürerken kaydedilen iki bağlantı saati birlikte açılıyor");
            foreach(var bird in new[]{b,restored}){
                SetAuditoryTime(bird,300.25);SocialLearning.Hear(bird,bird.People[0],bird.Sounds[0],300.25);
            }
            Check(link.Updated==100.25&&resumed.Updated==link.Updated&&resumed.LastExposure==300.25,"Oturum açılması aynı ses dizisine ikinci bir güçlenme eklemiyor");
            double old=link.Strength;SetAuditoryTime(b,330.25);SocialLearning.Hear(b,partner,sound,330.25);
            double next=link.Strength;SocialLearning.Hear(b,partner,sound,281);SocialLearning.Hear(b,partner,sound,Double.NaN);SocialLearning.Hear(b,partner,sound,331);
            Check(next>old&&link.Strength==next&&link.Updated==330.25&&link.LastExposure==330.25,"Otuz saniye aradan sonra güçlenme yeniden açılıyor, eski ve geçersiz zamanlar kaydı değiştirmiyor");
            var legacy=XElement.Load(store.FileName);foreach(var x in legacy.Descendants("LastExposure").ToList())x.Remove();
            var path=Path.Combine(directory,"onceki.xml");legacy.Save(path);var previous=Store.Read(path);
            var prior=previous.People[0].SoundLinks.Single();double priorValue=prior.Strength;
            SocialLearning.Hear(previous,previous.People[0],previous.Sounds[0],prior.Updated);
            Check(prior.LastExposure==-1&&prior.Strength==priorValue,"Eski kayıttaki son güçlenme zamanı ilk tekrar için korunuyor");
            var invalid=XElement.Load(store.FileName);invalid.Descendants("LastExposure").Single().Value="999999";
            path=Path.Combine(directory,"gecersiz.xml");invalid.Save(path);bool refused=false;
            try{Store.Read(path);}catch(InvalidDataException){refused=true;}
            Check(refused,"Gelecekte görünen bir duyum zamanı kayıttan kabul edilmiyor");
            var delayed=Fresh();var immediate=Fresh();
            foreach(var bird in new[]{immediate,delayed}){
                var p=new Person();bird.People.Add(p);foreach(double at in new[]{40.25,172840.75}){
                    SetAuditoryTime(bird,at+(bird==delayed?18:0));SocialLearning.Hear(bird,p,sound,at);
                }
            }
            Check(immediate.People[0].SoundLinks[0].Strength==delayed.People[0].SoundLinks[0].Strength,
                "İki gün aralıklı duyumun 18 saniye geç işlenmesi bağlantının kalıcı gücünü değiştirmiyor");
        }
        static int RehearsalAfterBouts(bool spaced){
            var bird=Fresh();var scene=bird.Attention.Language;var partner=new Person();
            bird.People.Add(partner);bird.VisiblePerson=partner;
            var cue=ThreeIntervals(new[]{10,8,12},0);var other=ThreeIntervals(new[]{10,8,12},0,true);
            for(int i=0;i<6;i++){
                SetAuditoryTime(bird,spaced?100+i*60:395+i);
                scene.Nonverbal(bird,scene.Begin(bird,"ofis"),cue);
            }
            bird.VisiblePerson=null;
            for(int i=0;i<6;i++){
                SetAuditoryTime(bird,450+i*60);scene.Nonverbal(bird,scene.Begin(bird,"ofis"),other);
            }
            var familiar=bird.Sounds[0];var control=bird.Sounds[1];SetAuditoryTime(bird,900);bird.VisiblePerson=partner;
            Check(familiar.Heard==6&&control.Heard==6&&familiar.Locations.SequenceEqual(control.Locations)&&familiar.Sessions==control.Sessions,
                "İki ses taklit seçimine aynı duyum sayısı, yer ve oturum deneyimiyle giriyor");
            var seeds=new Random(940);int count=0;
            for(int i=0;i<256;i++){
                bird.Seed=seeds.Next();familiar.LastAttempt=control.LastAttempt=-1000;
                if(Acoustics.Rehearse(bird)==familiar)count++;
            }
            return count;
        }
        static void SocialSoundTiming(string dir,HeardWord token){
            var features=ThreeIntervals(new[]{10,8,12},0);var once=SoundBouts(features,1,1);var steady=SoundBouts(features,181,1);
            var spaced=SoundBouts(features,1,6);var dense=SoundBouts(features,11,6);
            Func<Bird,double> evidence=b=>b.People[0].SoundLinks.Single().Evidence(b);
            Console.WriteLine("    Kişi ve ses · bir duyum {0:F6}, kesintisiz 181 {1:F6}, altı ayrı karşılaşma {2:F6}",evidence(once),evidence(steady),evidence(spaced));
            Check(Near(evidence(once),evidence(steady))&&Near(evidence(spaced),evidence(dense))&&evidence(spaced)>evidence(once)+.45,
                "Aynı karşılaşmada daha çok kesit kişiye özgü ses bağını şişirmiyor, ayrı karşılaşmalar güçlendiriyor");
            NonverbalTiming(features);SharedWords(token,false);SharedWords(token,true);LinkClocks(dir,features);
            int packed=RehearsalAfterBouts(false),apart=RehearsalAfterBouts(true);
            Console.WriteLine("    Aynı 256 taklit seçimi · tek dizide {0}, altı karşılaşmada {1}",packed,apart);
            Check(apart>packed+15&&apart<256&&packed>0,"Aynı sayıda duyum ayrı karşılaşmalara yayıldığında sonraki taklit tercihi değişiyor");
        }
    }
}
