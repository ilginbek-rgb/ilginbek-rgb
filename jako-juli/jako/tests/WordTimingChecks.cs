using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PhraseEvidence(){
            StutteredPhraseBoundaries();
            var a=Symbol('a');var d=Symbol('d');var other=Symbol('z');
            var cue=new double[LanguageMemory.Dimensions];cue[0]=1;
            var scores=new double[4];var footprints=new uint[4];
            for(int mode=0;mode<4;mode++){
                var b=Fresh();var m=b.Mind.Language;
                for(int i=0;i<12;i++){
                    b.Time=120+60*i;int times=i%4+1;
                    var words=new List<HeardWord>();
                    if(mode==0)words.AddRange(new[]{a,d});
                    if(mode==1){for(int j=0;j<times;j++)words.Add(a);words.Add(d);}
                    if(mode==2)for(int j=0;j<times;j++)words.AddRange(new[]{a,d});
                    if(mode==3)words.AddRange(new[]{a,Symbol((char)('d'+i%4))});
                    m.Learn(b,words,cue,b.Time,"test",null);
                    b.Time+=30;m.Learn(b,new[]{other},new double[LanguageMemory.Dimensions],b.Time,"test",null);
                }
                var t=m.Lookup(a.Key);
                scores[mode]=t.Fit(cue,m);footprints[mode]=t.Neighbors;
                Check(t.Voice.Heard==12&&t.Receptive.Trials[0]==12,
                    "Sözcük ve bağlam aynı on iki bağımsız duyuma dayanıyor · "+mode);
            }
            Check(footprints[0]==footprints[1]&&footprints[0]==footprints[2]&&scores[0]==scores[1]&&
                scores[0]==scores[2]&&scores[3]>scores[0],
                "Tek sözcüğün veya bütün ifadenin tekrarı çeşitlilik puanı kazanmıyor, yeni komşular ayırt ediliyor");
            var aba=LanguageMemory.ContextShape(new[]{a,d,a});
            Check(aba==LanguageMemory.ContextShape(new[]{a,d,a,a,d,a})&&
                aba!=LanguageMemory.ContextShape(new[]{a,d})&&
                LanguageMemory.ContextShape(new[]{a,d})!=LanguageMemory.ContextShape(new[]{d,a}),
                "Birleşme yerinde yinelenen sözcük, gerçek sıra farkı ve yarım tekrar birbirinden ayrılıyor");
            var symbols=new[]{a,d,other};int examined=0,mismatches=0;
            for(int length=1;length<=7;length++)for(int code=0;code<(int)Math.Pow(3,length);code++){
                int digits=code;var phrase=new List<HeardWord>();
                for(int j=0;j<length;j++){phrase.Add(symbols[digits%3]);digits/=3;}
                uint original=LanguageMemory.ContextShape(phrase);
                var copies=new List<HeardWord>(phrase);
                for(int repeat=2;repeat<=5;repeat++){
                    copies.AddRange(phrase);examined++;
                    if(LanguageMemory.ContextShape(copies)!=original)mismatches++;
                }
            }
            Check(examined==13116&&mismatches==0,
                "Üç simgeyle bir ila yedi sözcüklük tüm diziler iki ila beş kez yinelenince 13.116 karşılaştırmada bağlam korunuyor");
        }
        static void UncertainPhraseChecks(string dir){
            // Same four rows throughout. Vary only the confidence of the
            // three companions, including loss of both ends and the middle.
            var tone=TimingTone(1500,Acoustics.Rate*3/2);
            var clips=new List<HeardWord>[8];
            var companion=new[]{1,0,2,4};
            for(int mask=0;mask<clips.Length;mask++){
                var rows=new[]{"sol","ses","ara","son"}.Select((name,j)=>new TurkishDecoder.Row{
                    start=.08+.32*j,end=.33+.32*j,word=name,
                    conf=(mask&companion[j])==0?.97:.72}).ToArray();
                clips[mask]=new List<HeardWord>();
                TurkishDecoder.ExtractWords(rows,tone,"t",clips[mask],null);
                if(clips[mask].Count!=rows.Count(r=>r.conf>=.73)||clips[mask].Any(w=>w.IncompleteSequence!=(mask!=0)))
                    throw new Exception("Eksik söz işaretlenmedi");
            }
            var cue=new double[LanguageMemory.Dimensions];cue[3]=1;
            string key=TurkishDecoder.Key("t","ses");
            double reference=0;uint full=1u<<(int)(LanguageMemory.ContextShape(clips[0])>>27);
            for(int mode=0;mode<3;mode++){
                var b=Fresh();var m=b.Mind.Language;var scene=b.Attention.Language;
                var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
                for(int i=0;i<16;i++){
                    double now=100+48*i;
                    int mask=mode==0?0:mode==1?i%8:1+i%7;
                    At(b,now);scene.Mark(b,Surrounding.Arrival);
                    var item=scene.Begin(b,"t",clock:new WordClock(now,0,0,1.5));
                    At(b,now+(i%2)*8);scene.Recognized(b,item,clips[mask]);
                    At(b,now+9);scene.Tick(b);
                    At(b,now+24);m.Learn(b,new[]{Symbol('z')},new double[cue.Length],b.Time,"t",null);
                }
                var word=m.Lookup(key);var link=word.Receptive.Links.Single(l=>l.Cue==3);
                if(mode==0)reference=word.Fit(cue,m);
                if(word.Voice.Heard!=16||word.Receptive.Trials[0]!=16||link.Hits!=16||
                    (link.Company==null?0:link.Company.Measured)!=(mode==0?16:mode==1?2:0)||
                    word.Neighbors!=(mode==2?0:full)||!m.Valid(b.Time)||b.Seed!=seed||b.Action!=action||
                    b.Target!=goal||b.Mind.Intention!=intent)
                    throw new Exception("Kesik sözün duyumu ve bağlamı ayrılmadı · "+mode);
                if(mode==1)Check(reference>0&&word.Fit(cue,m)==reference,
                    "Yedi farklı eksik çözüm aynı ifadeye fazladan çeşitlilik kazandırmıyor, 16 duyum korunuyor");
                if(mode!=2)continue;
                var store=new Store(Path.Combine(dir,"eksik-soz"));store.Save(b);
                var copy=Store.Read(store.FileName);var restored=copy.Mind.Language.Lookup(key);
                bool unknown=restored.Neighbors==0&&restored.Voice.Heard==16&&Near(restored.Fit(cue,copy.Mind.Language),reference);
                At(copy,900);
                copy.Mind.Language.Learn(copy,clips[0],cue,900,"t",null,clock:new WordClock(900,0,0,1.5));
                Check(unknown&&restored.Neighbors==full&&restored.Voice.Heard==17&&copy.Mind.Language.Valid(900),
                    "Eksik sıralar kayıtta bağlam gücünü düşürmüyor, ilk güvenilir sıra sonradan öğrenilebiliyor");
            }

            var subject=Fresh();var memory=subject.Mind.Language;
            foreach(string cause in new[]{"back","overlap","truncated","missing","clip","gap","clock"}){
                var words=cause=="gap"?"ad".Select(Symbol).ToArray():OrderedTokens("ad");
                if(cause=="back")Array.Reverse(words);
                if(cause=="overlap")words[1].Start=words[0].End-SampleTime;
                if(cause=="truncated")words[0].CoreEndSample=(int)Math.Round(words[0].End*Acoustics.Rate)-1;
                if(cause=="missing")words[0].Start=double.NaN;
                if(cause=="clip")words[1].End=1.6;
                if(cause=="gap")words[1].OmittedEnds=new[]{double.NaN};
                At(subject,subject.Time+60);
                WordClock? clock=cause=="gap"||cause=="clock"?(WordClock?)null:new WordClock(subject.Time,0,0,1.5);
                memory.Learn(subject,words,cue,subject.Time,"t",null,clock:clock);
            }
            var a=memory.Lookup(Symbol('a').Key);
            bool separate=memory.Entries.All(w=>w.Neighbors==0&&w.Voice.Heard==7)&&
                a.Receptive.Links.Single(l=>l.Cue==3).Company.Measured==6;
            foreach(string phrase in new[]{"ad","da"}){
                At(subject,subject.Time+60);
                memory.Learn(subject,OrderedTokens(phrase),cue,subject.Time,"t",null,clock:new WordClock(subject.Time,0,0,1.5));
            }
            Check(separate&&a.Voice.Heard==9&&(a.Neighbors&(a.Neighbors-1))!=0&&memory.Valid(subject.Time),
                "Belirsiz sıra ve eksik söz yeni dizilim üretmiyor, zamanları doğrulanan iki farklı sıra ayrı tutuluyor");
        }
        static void StutteredPhraseBoundaries(){
            int cases=0;
            foreach(string phrase in new[]{"aba","acabca","bdcb","ababa"}){
                var baseWords=phrase.Select(Symbol).ToArray();
                uint original=LanguageMemory.ContextShape(baseWords);
                for(int repeats=2;repeats<=5;repeats++)for(int copy=0;copy<repeats;copy++)
                for(int extra=0;extra<phrase.Length;extra++){
                    var words=new List<HeardWord>();
                    for(int i=0;i<repeats;i++)for(int k=0;k<baseWords.Length;k++){
                        words.Add(baseWords[k]);
                        if(i==copy&&k==extra)words.Add(baseWords[k]);
                    }
                    if(LanguageMemory.ContextShape(words)!=original)
                        throw new Exception("Tek sözcüğün fazladan söylenmesi yinelenen ifadenin bağlamını değiştirdi · "+phrase+" / "+copy+" / "+extra);
                    cases++;
                }
            }
            Func<string,uint> shape=words=>LanguageMemory.ContextShape(words.Select(Symbol).ToArray());
            Check(cases==252&&shape("ababa")!=shape("aba")&&shape("abacabaca")!=shape("abaca")&&
                shape("abaab")!=shape("aba")&&shape("abcacbca")!=shape("abca"),
                "252 karma tekrarda sözcük bağlamı korunuyor, eksik birleşme veya farklı sıra yeni dizi olarak kalıyor");
            var plain=Fresh();var repeated=Fresh();var cue=new double[LanguageMemory.Dimensions];cue[0]=1;
            var variants=new[]{"aabaaba","abaabba","abaabaa","abaabaabaa"};
            for(int i=0;i<12;i++)foreach(var bird in new[]{plain,repeated}){
                string text=bird==plain?"aba":variants[i%variants.Length];
                At(bird,100+60*i);bird.Mind.Language.Learn(bird,text.Select(Symbol).ToArray(),cue,bird.Time,"test",null);
                At(bird,130+60*i);bird.Mind.Language.Learn(bird,new[]{Symbol('z')},new double[cue.Length],bird.Time,"test",null);
            }
            foreach(char symbol in "ab"){
                var a=plain.Mind.Language.Lookup(Symbol(symbol).Key);var b=repeated.Mind.Language.Lookup(Symbol(symbol).Key);
                if(a.Neighbors!=b.Neighbors||a.Voice.Heard!=12||b.Voice.Heard!=12||
                    a.Fit(cue,plain.Mind.Language)!=b.Fit(cue,repeated.Mind.Language))
                    throw new Exception("İç içe tekrar sözcük-bağlam gücünü artırdı");
            }
            Check(true,"12 ayrı karşılaşmada iki sözcüğün bağlam gücü, bütün söz ve içindeki tek sözcük birlikte tekrarlandığında sabit kaldı");
        }
        static void ReplyTiming(){
            int paths=0;
            foreach(double origin in new[]{125.25,3000000.125})
            foreach(bool tickFirst in new[]{false,true})foreach(bool batch in new[]{false,true})
            foreach(double offset in new[]{0,SampleTime,8-SampleTime,8.0,8+SampleTime,9.0,9+SampleTime}){
                if(batch&&offset<1)continue;
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Language;var token=Symbol('w');
                At(b,origin-10);memory.Learn(b,new[]{token},new double[LanguageMemory.Dimensions],b.ObservationTime,"a",null);
                var word=memory.Lookup(token.Key);
                b.PersonSeen=true;b.VisiblePerson=new Person();b.Muted=false;b.Action=Act.Bakiniyor;
                At(b,origin);scene.Said(b,word.Voice);
                if(batch){
                    // Pending life steps on the first update have not yet been observed.
                    b.Time=Math.Floor(origin)+1;b.Fraction=8.5;scene.Tick(b);
                }
                At(b,origin+offset);
                if(tickFirst)scene.Tick(b);
                scene.Mark(b,Surrounding.Water);scene.Tick(b);
                if(offset==0){
                    if(word.Bids!=0)throw new Exception("Eşzamanlı su eklenmesi sesin sonucu sayıldı");
                    At(b,origin+.1);scene.Mark(b,Surrounding.Food);
                }
                bool observed=offset<=9,food=offset==0,water=offset>0&&offset<8;
                if(word.Bids!=(observed?1:0)||word.Replies[0]!=(food?1:0)||word.Replies[1]!=(water?1:0))
                    throw new Exception("Sese verilen karşılık yanlış zamana bağlandı · "+offset+" / "+tickFirst+" / "+batch);
                paths++;
            }
            Check(paths==48,"48 dizide söze karşılık aynı saatle ölçülüyor, eşzamanlı ve geç olaylar su yanıtı olarak öğrenilmiyor");
            foreach(bool tickFirst in new[]{false,true})foreach(double interval in new[]{8-SampleTime,8.0,8+SampleTime,9+SampleTime}){
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Language;var a=Symbol('x');var z=Symbol('z');
                At(b,100);memory.Learn(b,new[]{a,z},new double[LanguageMemory.Dimensions],100,"a",null);
                var first=memory.Lookup(a.Key);var second=memory.Lookup(z.Key);
                b.PersonSeen=true;b.VisiblePerson=new Person();b.Muted=false;b.Action=Act.Bakiniyor;
                At(b,120);scene.Said(b,first.Voice);
                At(b,120+interval);if(tickFirst)scene.Tick(b);scene.Said(b,second.Voice);
                At(b,120+interval+.25);scene.Mark(b,Surrounding.Water);
                if(first.Bids!=(interval>=8&&interval<=9?1:0)||first.Replies.Sum()!=0||
                    second.Bids!=1||second.Replies[1]!=1)throw new Exception("Yeni sözcük bitmiş karşılık gözlemini sildi");
            }
        }
        static void SpeechSceneTiming(){
            int paths=0;
            foreach(double origin in new[]{125.25,3000000.625})foreach(bool screen in new[]{false,true})
            foreach(bool delayed in new[]{false,true})foreach(double offset in new[]{.02,6-SampleTime,6.0,6+SampleTime}){
                var b=Fresh();var scene=b.Attention.Language;var token=Symbol('x');
                b.Action=Act.Bakiniyor;b.ScreenBird=false;
                At(b,origin);var item=scene.Begin(b,"a",screenFresh:true);
                var words=new List<HeardWord>{token};
                if(!delayed)scene.Recognized(b,item,words);
                At(b,origin+offset);b.Action=screen?Act.Bakiniyor:Act.Oynuyor;b.ScreenBird=screen;
                scene.Tick(b);
                int k=(int)(screen?Surrounding.OtherBird:Surrounding.Play);
                double level=offset>6?0:screen?.75:1;
                if(!Near(item.Scene[k],level)||scene.Contains(item)!=(delayed||offset<=6))
                    throw new Exception("Sözün çevre penceresi kesirli gözlem anıyla uyuşmadı · "+offset+" / "+delayed);
                b.Action=Act.Bakiniyor;b.ScreenBird=false;
                At(b,origin+offset+.15);
                if(!screen&&!Near(scene.SpeakingContext(b)[k],1-.40*.15/6))
                    throw new Exception("Görülen oyun eski tam saniyeye kaydı");
                At(b,origin+7);
                if(delayed)scene.Recognized(b,item,words);
                scene.Tick(b);
                var word=b.Mind.Language.Lookup(token.Key);
                if(word==null||word.Voice.Heard!=1||!Near(word.Scenes[k],level))
                    throw new Exception("Sözcük bağlamı çözüm gecikmesiyle değişti");
                paths++;
            }
            Check(paths==32,"32 zaman dizisinde oyun ve diğer kuş görüntüsü altı saniyelik pencereye yalnız görüldüğü anda giriyor");
            foreach(bool water in new[]{false,true})foreach(bool within in new[]{false,true}){
                var b=Fresh();var scene=b.Attention.Language;var token=Symbol('x');int k=water?1:0;
                At(b,500.25);var item=scene.Begin(b,"öğün");scene.Recognized(b,item,new List<HeardWord>{token});
                At(b,within?505.75:506.75);b.Action=water?Act.Iciyor:Act.Yiyor;b.Station=water?Place.Suluk:Place.Yemlik;
                b.Duration=16;b.Elapsed=Enumerable.Range(0,12).First(i=>FeedingPose.Mouthful(b,i)>0);
                Life.Advance(b,1);
                if((water?b.Drunk:b.Eaten)<=0||scene.Contains(item)||
                    !Near(b.Mind.Language.Lookup(token.Key).Scenes[k],within?1-.40*5.75/6:0))
                    throw new Exception("Tamamlanan yaşam adımındaki gerçek alım, sözcük belleğine yanlış zamanda yazıldı");
            }
            foreach(double origin in new[]{125.25,3000000.625}){
                var b=Fresh();var scene=b.Attention.Language;
                At(b,origin);var missing=scene.Begin(b,"a");
                At(b,origin+1);var ready=scene.Begin(b,"b");
                var words=new List<HeardWord>{Symbol('x')};scene.Recognized(b,ready,words);
                At(b,origin+20-SampleTime);scene.Tick(b);
                if(!scene.Contains(missing)||!scene.Contains(ready))throw new Exception("Konuşma kuyruğu erken kapandı");
                At(b,origin+20);scene.Tick(b);
                Check(!scene.Contains(missing)&&!scene.Contains(ready)&&b.Mind.Language.Lookup(words[0].Key).Voice.Heard==1,
                    "Önceki çözümün süresi dolunca bekleyen zamanında çözüm aynı anda okunuyor · "+origin);
            }
        }
        static void IntakeTiming(string dir){
            int paths=0;
            // Same circadian phase on the first day and after 100 days.
            foreach(double start in new[]{500.0,500.0+100*86400})foreach(bool water in new[]{false,true})
            foreach(bool delayed in new[]{false,true})foreach(bool reversed in new[]{false,true})
            foreach(double offset in new[]{-SampleTime,0,SampleTime}){
                var b=Fresh();var scene=b.Attention.Language;int k=water?1:0;
                At(b,start+4.25);
                var clock=new WordClock(b.ObservationTime,Acoustics.Rate/8,.125,4);
                var item=scene.Begin(b,"öğün",clock:clock);
                var x=Symbol('x');var y=Symbol('y');
                x.Start=reversed?double.NaN:.25;x.End=1+offset;y.Start=3;y.End=3.75;
                var words=new List<HeardWord>{x,y};if(reversed)words.Reverse();
                if(!delayed)scene.Recognized(b,item,words);
                At(b,start+6.75);b.Action=water?Act.Iciyor:Act.Yiyor;b.Station=water?Place.Suluk:Place.Yemlik;
                b.Duration=16;b.Elapsed=Enumerable.Range(0,12).First(i=>FeedingPose.Mouthful(b,i)>0);
                Life.Advance(b,1);
                At(b,start+11);
                if(delayed)scene.Recognized(b,item,words);
                scene.Tick(b);
                var m=b.Mind.Language;var early=m.Lookup(x.Key);var late=m.Lookup(y.Key);
                double a=offset<0?0:1-.40*(6-offset)/6,z=1-.40*3.25/6,broad=1-.40*2.75/6;
                if(early==null||late==null||(water?b.Drunk:b.Eaten)<=0||!Near(early.Scenes[k],a)||!Near(early.Support[k],a)||
                    !Near(late.Scenes[k],z)||!Near(late.Support[k],z)||early.Scenes[1-k]!=0||late.Scenes[1-k]!=0||
                    !Near(m.Background[k],broad)||!Near(m.CueExposure[k],broad)||m.Observations!=1||
                    m.ReceptivePool.Present[k]!=1||!m.Valid(b.Time))
                    throw new Exception("Lokma ve sözcüklerin zaman aralığı değişti · "+offset+" / "+start+" / "+water);
                if(paths++==0){
                    var store=new Store(Path.Combine(dir,"ogun-zamani"));store.Save(b);
                    var saved=Store.Read(store.FileName).Mind.Language;
                    Check(saved.Valid(b.Time)&&saved.Lookup(x.Key).Support[k]==0&&Near(saved.Lookup(y.Key).Scenes[k],z),
                        "Aynı kayıttaki iki ayrı sözcüğün öğün izleri yeniden açıldığında korunuyor");
                }
            }
            Check(paths==48,"48 dizide yutma kanıtı her sözcüğün kendi bitişine göre tartılıyor, ortak bağlam bir kez sayılıyor");
            foreach(bool reversed in new[]{false,true}){
                var b=Fresh();var scene=b.Attention.Language;At(b,504.25);
                var item=scene.Begin(b,"tekrar",clock:new WordClock(504.25,0,.25,4));
                var a=Symbol('x');a.Start=0;a.End=.5;
                var z=Symbol('x');z.Start=2;z.End=3;
                var clipped=Symbol('y');clipped.Start=.55;clipped.End=1.5;clipped.CoreEndSample=Acoustics.Rate-1;
                var words=new List<HeardWord>{a,z,clipped};if(reversed)words.Reverse();
                At(b,507);scene.Ingested(Surrounding.Water,507);scene.Ingested(Surrounding.Food,507);
                At(b,508);scene.Ingested(Surrounding.Water,508);At(b,509);scene.Mark(b,Surrounding.Food);
                At(b,511);scene.Recognized(b,item,words);scene.Tick(b);
                var x=b.Mind.Language.Lookup(a.Key);var y=b.Mind.Language.Lookup(clipped.Key);
                Check(x.Voice.Heard==1&&Near(x.Scenes[1],1-.40*4/6)&&y.Support[1]==0&&
                    Near(y.Scenes[0],1-.40*4.75/6)&&x.Bids==0&&y.Bids==0,
                    "Ortak ses payı süreyi uzatmıyor, tekrarlar birikmiyor ve sonraki bakım olayı korunuyor · "+reversed);
            }
            var bird=Fresh();var language=bird.Attention.Language;At(bird,499);
            language.Mark(bird,Surrounding.Food);At(bird,504.25);
            var timed=language.Begin(bird,"eski bağlam",clock:new WordClock(504.25,0,.25,4));
            var first=Symbol('x');first.Start=.25;first.End=.5;var unknown=Symbol('y');
            At(bird,507);language.Ingested(Surrounding.Food,507);
            At(bird,511);language.Recognized(bird,timed,new List<HeardWord>{first,unknown});language.Tick(bird);
            Check(Near(bird.Mind.Language.Lookup(first.Key).Scenes[0],1-.40*5.25/6)&&
                Near(bird.Mind.Language.Lookup(unknown.Key).Scenes[0],1-.40*2.75/6),
                "Önceki bakımın izi korunuyor, sözcük zamanı eksikken süre uydurulmuyor");
        }
        static void WordTiming(string dir,HeardWord first,HeardWord second){
            SpeechSceneTiming();
            IntakeTiming(dir);
            ReplyTiming();
            PhraseEvidence();
            UncertainPhraseChecks(dir);
            var one=new List<HeardWord>{first};var two=new List<HeardWord>{second};
            foreach(bool water in new[]{false,true})foreach(bool reachable in new[]{false,true}){
                var b=Fresh();var scene=b.Attention.Language;b.Time=500;
                b.Station=reachable?(water?Place.Suluk:Place.Yemlik):Place.Tunek;
                b.Action=water?Act.Iciyor:Act.Yiyor;b.Duration=20;
                var exposure=scene.Begin(b,"öğün");int k=water?1:0;double initial=exposure.Scene[k];
                Life.Advance(b,2);scene.Recognized(b,exposure,one);Life.Advance(b,5);
                var word=b.Mind.Language.Entries.Single();double amount=water?b.Drunk:b.Eaten;
                Check(initial==0&&word.Scenes[1-k]==0&&(reachable?word.Scenes[k]>.8&&amount>0:word.Scenes[k]==0&&amount==0),
                    "Kelime bağlamına ulaşılabilen kaptaki ilk gerçek alım giriyor · su "+water+" · erişim "+reachable);
            }
            var subject=Fresh();var oral=subject.Attention.Language;subject.Time=500;subject.Action=Act.Bakiniyor;
            var old=oral.Begin(subject,"erken");oral.Recognized(subject,old,one);Life.Advance(subject,7);
            subject.Action=Act.Iciyor;subject.Station=Place.Suluk;subject.Duration=20;subject.Elapsed=0;Life.Advance(subject,4);
            Check(subject.Drunk>0&&old.Scene[1]==0&&subject.Mind.Language.Entries.Single().Scenes[1]==0,
                "Öğrenme penceresi kapandıktan sonraki yudum eski söze bağlanmıyor");
            subject.PersonSeen=true;subject.VisiblePerson=new Person{Trust=.65};
            var uttered=subject.Mind.Language.Entries.Single();subject.Muted=false;oral.Said(subject,uttered.Voice);
            subject.Duration=20;subject.Elapsed=0;Life.Advance(subject,4);
            Check(uttered.Bids==0&&uttered.Replies.Sum()==0,"Jako’nun kendi yudumu insanın sözüne karşılık verdiği deneyim sayılmıyor");
            subject.WaterBowl=2;Life.FillWater(subject);
            Check(uttered.Bids>0&&uttered.Replies[1]>0,"İnsanın su eklemesi ayrı bir dış olay olarak alınabiliyor");

            var sparse=Fresh();var dense=Fresh();var cue=new double[LanguageMemory.Dimensions];cue[0]=1;
            for(int t=100;t<=110;t++)foreach(var b in new[]{sparse,dense}){
                if(b==sparse&&t!=100&&t!=110)continue;
                b.Time=t;b.Mind.Language.Learn(b,one,cue,t,"dizi",null);
            }
            var sm=sparse.Mind.Language;var dm=dense.Mind.Language;
            var sw=sm.Entries.Single();var dw=dm.Entries.Single();
            Console.WriteLine("    İki ayrı duyum, 2 veya 11 okuma · bağlam ağırlığı {0:F5} / {1:F5}, sözcük desteği {2:F5} / {3:F5}",sm.Observations,dm.Observations,sw.Support[0],dw.Support[0]);
            Check(sw.Voice.Heard==2&&dw.Voice.Heard==2&&sm.Observations==dm.Observations&&sm.Background.SequenceEqual(dm.Background)
                &&sw.Scenes.SequenceEqual(dw.Scenes)&&sw.Support.SequenceEqual(dw.Support),"Reddedilen tekrarlar bağlam tabanını ve önceki sözcük desteğini değiştirmiyor");
            dense.Time=111;dm.Learn(dense,new List<HeardWord>{first,second,second},cue,111,"dizi",null);
            Check(dm.Entries.Count==2&&dw.Voice.Heard==2&&dm.Entries[1].Voice.Heard==1&&Near(dm.Observations,.98*sm.Observations+1),
                "Karışık cümlede yeni sözcük kabul edilince tek bağlam gözlemi oluşuyor");
            var saved=new Store(Path.Combine(dir,"duyum-zamani"));saved.Save(dense);var restored=Store.Read(saved.FileName);
            Check(restored.Id==dense.Id&&dm.Background.SequenceEqual(restored.Mind.Language.Background)
                &&dw.Support.SequenceEqual(restored.Mind.Language.Entries.Single(w=>w.Key==first.Key).Support),
                "Zaman aralığıyla öğrenilen sözcük ve bağlam ağırlıkları kayıt dönüşünde korunuyor");

            var immediate=Fresh();var delayed=Fresh();var late=delayed.Attention.Language;var early=immediate.Attention.Language;
            immediate.Time=delayed.Time=600;immediate.Fraction=delayed.Fraction=.25;
            var a=early.Begin(immediate,"hemen");var c=late.Begin(delayed,"geç");early.Recognized(immediate,a,one);
            delayed.Time=602;delayed.Fraction=.50;late.Recognized(delayed,c,one);
            double at=delayed.Time+delayed.Fraction;double expected=Math.Exp(-(at-a.At)/1.15);
            Check(Near(early.Alert(at),expected)&&Near(late.Alert(at),expected)&&early.Alert(a.At-.01)==0&&late.Alert(at-.01)==0,
                "Çözümleyici 2,25 saniye sonra dönünce yalnız o anda kalan dikkat sinyali kullanılabiliyor");
            late.Recognized(delayed,c,two);
            Check(c.Tokens==one&&Near(late.Alert(at),expected),"Aynı işitme bölümünün ikinci sonucu dikkati yenilemiyor");
            var order=Fresh();var queued=order.Attention.Language;order.Time=800;var older=queued.Begin(order,"ilk");
            order.Time++;var newer=queued.Begin(order,"ikinci");queued.Recognized(order,newer,two);
            order.Time=808;queued.Tick(order);
            Check(order.Mind.Language.Entries.Count==0&&queued.Contains(newer),"Geç ilk çözüm beklenirken daha yeni duyum belleğe önce yazılmıyor");
            queued.Recognized(order,older,one);queued.Tick(order);
            Check(order.Mind.Language.Entries.Select(w=>w.Key).SequenceEqual(new[]{first.Key,second.Key})
                &&!queued.Contains(older)&&!queued.Contains(newer),"Ters sırada tamamlanan çözümlemeler işitildikleri sırayla öğreniliyor");
            order.Time=900;var missed=queued.Begin(order,"a");var timely=queued.Begin(order,"b");
            queued.Recognized(order,timely,two);order.Time+=21;queued.Tick(order);queued.Recognized(order,missed,one);
            Check(order.Mind.Language.Entries.Single(w=>w.Key==second.Key).Voice.Heard==2
                &&order.Mind.Language.Entries.Single(w=>w.Key==first.Key).Voice.Heard==1,"Sonucu gelmeyen bölüm sona ererken zamanında çözülen komşu bölüm korunuyor");
        }
        static void IntakeTransfer(HeardWord[] training,HeardWord[] otherVoice){
            foreach(bool reversed in new[]{false,true}){
                var b=Fresh();var scene=b.Attention.Language;
                for(int trial=0;trial<32;trial++){
                    int kind=trial%2;bool water=(kind==1)!=reversed;
                    b.Time+=40;b.Action=water?Act.Iciyor:Act.Yiyor;b.Station=water?Place.Suluk:Place.Yemlik;b.Duration=18;b.Elapsed=0;
                    var item=scene.Begin(b,"öğün");Life.Advance(b,2);
                    scene.Recognized(b,item,new List<HeardWord>{training[kind]});Life.Advance(b,6);
                }
                b.Action=Act.Bakiniyor;b.Station=Place.Tunek;
                for(int i=0;i<2;i++){
                    b.Time+=40;var item=scene.Begin(b,"yeni kayıt");
                    b.Time+=2;scene.Recognized(b,item,new List<HeardWord>{otherVoice[i]});
                    Place expected=((i==1)!=reversed)?Place.Suluk:Place.Yemlik;
                    Check(scene.Expected(b.Time)==expected&&!scene.Expected(item.At+1).HasValue&&!scene.Expected(item.At+5.1).HasValue,
                        "Aynı sözcüğün ayrı insan kaydı gerçek öğünde edinilmiş bağlama aktarılıyor · "+expected);
                    scene.Discard(item);
                }
                b.Time+=30;var first=scene.Begin(b,"ilk");var second=scene.Begin(b,"ikinci");
                scene.Recognized(b,second,new List<HeardWord>{otherVoice[1]});scene.Recognized(b,first,new List<HeardWord>{otherVoice[0]});
                Check(scene.Expected(b.Time)==(reversed?Place.Yemlik:Place.Suluk),"Aynı saat değerindeki eski sonuç yeni dikkat odağının üzerine yazmıyor");
            }
        }
    }
}
