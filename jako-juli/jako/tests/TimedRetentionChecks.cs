using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void TimedRetentionChecks(string dir){
            int total=0,repeats=0;
            foreach(int delta in new[]{-4000,-1,0,1,4000,16000,32000})
            for(int k=0;k<48;k++){
                var random=new Random(391253+7103*k);long origin=1600000+random.Next(5000000);
                long last=-99999999,covered=0;int accepted=0;
                var b=Fresh();var reference=Fresh();var partner=new Person();b.People.Add(partner);
                var scene=new double[LanguageMemory.Dimensions];
                for(int i=0;i<32;i++){
                    long end=origin+(long)i*(160000+delta);
                    int suffix=random.Next(1,16001),queued=640*random.Next(8);
                    double tail=random.Next(2)==1?.28:1.02,duration=1+suffix*SampleTime;
                    double at=(end+suffix+queued)*SampleTime+tail;
                    var clock=new WordClock(at,queued,tail,duration);var words=new[]{TimedSymbol('x',.5,1)};
                    At(b,at+7);b.Mind.Language.Learn(b,words,scene,at,"s",partner,
                        overlap:new PartnerInterval(0,duration,duration),clock:clock);
                    // An independent integer reference with no listener or backlog.
                    if(end-last>=160000){
                        covered+=Math.Min(end-last,960000);last=end;accepted++;
                        double fixedEnd=end/(double)Acoustics.Rate;
                        At(reference,fixedEnd+7);
                        reference.Mind.Language.Learn(reference,words,scene,fixedEnd,"s",null,
                            clock:new WordClock(fixedEnd,0,0,1));
                    }else repeats++;
                    var w=MixedWord(b,'x');
                    if(w.Voice.Heard!=accepted||w.Receptive.Trials[0]!=accepted||w.Voice.First!=origin/(double)Acoustics.Rate||
                        w.LastEvidence!=last/(double)Acoustics.Rate||w.Voice.Last!=w.LastEvidence||
                        !Near(w.Exposure(),covered/960000.0)||!b.Mind.Language.Valid(b.Time))
                        throw new Exception("Sözcük saati "+delta+" "+k+" "+i);
                    total++;
                }
                var a=MixedWord(b,'x');var z=MixedWord(reference,'x');
                if(a.Consolidation!=z.Consolidation||a.HearingOverlapSeconds!=z.HearingOverlapSeconds||
                    !Near(HearingAccess(b,86400),HearingAccess(reference,86400))||partner.SoundLinks.Single().Pairings!=1)
                    throw new Exception("Kuyruk pekişmeye karıştı");
            }
            Check(total==10752&&repeats==1536,
                "10.752 sözcükte örnek ızgarası, duyum sayısı, örtüşme, kişi bağı ve bir günlük erişim tutarlı");
            EndOnlyRetentionChecks(dir);
            TimedRepeats();TimedRetentionStorage(dir);TimedCameraContext();TimedFeatureChecks(dir);TimedWordOverlap();
            IndependentCoreChecks();
            InterruptedViews(dir);
            RepeatedViewEvidence();
            RepeatedPairTransfer(dir);
        }
        static void EndOnlyRetentionChecks(string dir){
            // The decoder can retain a word with an end but no onset.
            // Use an actual clipped template and vary only the delivery path.
            var words=new System.Collections.Generic.List<HeardWord>();
            TurkishDecoder.ExtractWords(new[]{new TurkishDecoder.Row{end=.5,word="ses",conf=.96}},
                TimingTone(1500,2*Acoustics.Rate),"t",words,null);
            var token=words.Single();
            if(!double.IsNaN(token.Start))throw new Exception("Eksik başlangıç tamamlandı");
            int checkedEnds=0;
            var scene=new double[LanguageMemory.Dimensions];
            foreach(long age in new[]{100L,315360000L,2000000000L})
            foreach(int shift in new[]{-1,0,1})foreach(bool reverse in new[]{true,false}){
                long first=age*Acoustics.Rate+125,last=first;
                var b=Fresh();var p=new Person();b.People.Add(p);
                int count=0;
                for(int i=0;i<16;i++){
                    long sample=first+i*(10*Acoustics.Rate+shift);
                    if(i==0||sample-last>=10*Acoustics.Rate){last=sample;count++;}
                    int queued=640*(reverse?7-i%8:i%8);
                    double tail=(i%2==0)==reverse?.28:1.02;
                    double received=(sample+queued)*SampleTime+1.5+tail;
                    var clock=new WordClock(received,queued,tail,2);
                    var window=new ReceptiveWindow();
                    At(b,received+7);
                    b.Mind.Language.Learn(b,words,scene,received,"t",p,overlap:new PartnerInterval(0,2,2),
                        window:window,clock:clock);
                    var word=b.Mind.Language.Lookup(token.Key);
                    if(word.Voice.First!=first/(double)Acoustics.Rate||word.LastEvidence!=last/(double)Acoustics.Rate||
                        word.Voice.Heard!=count||word.Receptive.Trials[0]!=count||window.Sequence!=null||
                        p.SoundLinks.Count!=0||!double.IsNaN(clock.EndOf(token))||!b.Mind.Language.Valid(b.Time))
                        throw new Exception("Başlangıcı ölçülmeyen sözün tekrar zamanı "+age+" "+shift+" "+i);
                    checkedEnds++;
                }
            }
            Check(checkedEnds==288,"Başlangıcı eksik 288 sözcükte bitiş zamanı tekrarı ayırıyor, kişi veya sözcük sırası eklenmiyor");

            int ordered=0;
            foreach(bool reverse in new[]{false,true})foreach(bool full in new[]{false,true}){
                var b=Fresh();At(b,100);
                b.Mind.Language.Learn(b,new[]{Symbol('x')},scene,100,"t",null);
                var group=new[]{TimedSymbol('x',.1,.5),TimedSymbol('x',double.NaN,2,.81),
                    TimedSymbol('x',double.NaN,2.5,.99),TimedSymbol('x',full?3:double.NaN,3.5,.92)};
                if(reverse)Array.Reverse(group);
                At(b,120);
                b.Mind.Language.Learn(b,group,scene,114,"t",null,clock:new WordClock(114,0,1,5));
                var w=MixedWord(b,'x');
                if(w.Voice.Heard==2&&w.Clarity==.99&&w.LastEvidence==(full?111.5:110))ordered++;
            }
            Check(ordered==4,"Uygun tam aralık öncelikli, yoksa ilk uygun bitiş seçiliyor ve en net şablon ayrı kalıyor");

            int aligned=0;
            var pair=BorderingPair(1,false,false);
            foreach(bool delayed in new[]{true,false})foreach(int shift in new[]{-1,0,1}){
                var b=Fresh();var view=b.Attention.Language;var memory=b.Mind.Language;
                At(b,100);memory.Learn(b,words,scene,100,"t",null);
                PresentField(b,pair,108.5);
                double received=111.5+shift*SampleTime;
                At(b,received);
                var turn=view.Begin(b,"t",clock:new WordClock(received,0,0,2));
                if(delayed)At(b,received+3);
                view.Recognized(b,turn,words.ToList());At(b,received+8);view.Tick(b);
                var w=memory.Lookup(token.Key);
                int active=shift<0?0:1;
                if(w.Voice.Heard==1+active&&w.Concepts.Mass==active&&memory.ContextFrequency.Mass==active&&
                    (memory.Pairs==null?0:memory.Pairs.Clock)==active&&memory.Valid(b.Time))aligned++;
            }
            Check(aligned==6,"Erken ve geç çözümde tek nesne özellikleri ile çift karşılaştırması aynı tekrar sınırını kullanıyor");

            var valid=new WordClock(102,0,0,2);
            var invalid=new[]{new WordClock(.1,0,0,2),new WordClock(102,-1,0,2),
                new WordClock(102,0,-1,2),new WordClock(103,0,0,2)};
            Check(invalid.All(c=>double.IsNaN(c.HearingEnd(token,102)))&&
                new[]{0,.25*SampleTime,double.NaN,double.PositiveInfinity,2+SampleTime}.All(end=>
                    double.IsNaN(valid.HearingEnd(TimedSymbol('x',double.NaN,end),102)))&&
                double.IsNaN(valid.HearingEnd(TimedSymbol('x',.7,.5),102)),
                "Geçersiz kesit, ters zaman, sıfır örnek ve taşan bitişten duyum saati kurulmuyor");
            var saved=Fresh();At(saved,103);
            saved.Mind.Language.Learn(saved,words,scene,102,"t",null,clock:valid);
            var store=new Store(Path.Combine(dir,"yalniz-bitis"));store.Save(saved);
            var loaded=Store.Read(store.FileName);At(loaded,113);
            foreach(double end in new[]{112-SampleTime,112.0}){
                loaded.Mind.Language.Learn(loaded,words,scene,end,"t",null,clock:new WordClock(end,0,0,2));
                var w=loaded.Mind.Language.Lookup(token.Key);
                if(w.Voice.Heard!=(end==112?2:1)||w.LastEvidence!=(end==112?110.5:100.5))
                    throw new Exception("Kayıttan sonra bitiş zamanı değişti");
            }
            Check(loaded.Mind.Language.Valid(loaded.Time),"Kayıttan sonra bir örnek erken tekrar ve bağımsız ses ayrılıyor");
        }
        static void RepeatedViewEvidence(){
            var pair=BorderingPair(1,false,false);
            var crossing=BorderingPair(-1,false,true);
            var extra=Cutout(61,1,1);
            var left=Cutout(41,0,0);var right=Cutout(41,1,1);left.X=-.5;right.X=.5;
            var twins=new[]{new RoomItem{Class=41,Twins=new[]{left,right}}};
            var single=new[]{Cutout(70,0,0)};
            var unknown=new[]{new System.Drawing.Rectangle(8,203,10,10)};
            int paths=0,wrongFields=0,wrongPairs=0,control=0;
            foreach(var objects in new[]{pair,twins,single})
            foreach(string issue in new[]{"clear","third","uncertain","crossing"})
            foreach(double age in new[]{100,315360000})foreach(int shift in new[]{-1,0,1})
            for(int mask=0;mask<16;mask++){
                if(issue=="crossing"&&objects!=pair)continue;
                bool reverse=(mask&1)!=0,missing=(mask&2)!=0,another=(mask&4)!=0,returning=(mask&8)!=0;
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Language;
                // The first x lands one sample before, on or after eligibility.
                // The second is independent, but the scene can be ambiguous then.
                At(b,age-8.5);
                memory.Learn(b,new[]{TimedSymbol('x',.5,1)},new double[LanguageMemory.Dimensions],age-8.5,"t",null);
                double start=age+.375*SampleTime;
                var changed=issue=="third"?objects.Concat(new[]{extra}).ToArray():
                    issue=="uncertain"?objects.Select(p=>p.WithUnresolvedField(unknown)).ToArray():
                    issue=="crossing"?crossing:objects;
                PresentField(b,objects,start);At(b,start+2);CameraView(b,changed);
                PresentField(b,objects,start+3);At(b,start+4.5);
                var seed=b.Seed;var action=b.Action;var intention=b.Mind.Intention;
                var episode=scene.Begin(b,"t",clock:new WordClock(start+4.5,640,.46,5));
                var words=new[]{TimedSymbol('x',missing?double.NaN:2.2,2.5+shift*SampleTime,.99),
                    TimedSymbol('x',3.3,3.8,.8)}.ToList();
                if(returning)words.Add(TimedSymbol('x',4.1,4.35));
                if(another)words.Add(TimedSymbol('z',4.5,4.8));
                if(reverse)words.Reverse();
                scene.Recognized(b,episode,words);At(b,start+12);scene.Tick(b);
                var x=MixedWord(b,'x');
                bool paired=objects!=single;
                bool active=shift>=0||returning||issue=="clear";
                // Overlapping boxes can still identify the field, but not a pair.
                bool detailed=active||issue=="crossing";
                bool field=(another||detailed)&&objects!=twins;
                bool compare=paired&&(another||active);
                bool badField=x.Concepts.Mass!=(detailed&&objects!=twins?1:0)||x.Attributes.Mass!=(detailed&&objects==single?1:0)||
                    memory.ContextFrequency.Mass!=(field?1:0);
                bool badPair=compare?memory.Pairs==null||memory.Pairs.Clock!=1||x.PairLink==null||
                    x.PairLink.Cells.Sum(c=>c.Heard)!=(active?1:0)||x.PairLink.Cells.Sum(c=>c.Excluded)!=(active?0:1):
                    memory.Pairs!=null||x.PairLink!=null;
                // A repeat in the view prevents treating that view as a negative control.
                bool badControl=field&&(episode.Field.History.Comparison(start+14,x.Voice.Number)!=null||
                    episode.Field.History.Comparison(start+14,-190)==null);
                if(badControl)control++;
                if(badField)wrongFields++;
                if(badPair)wrongPairs++;
                if(x.Voice.Heard!=2||x.LastEvidence!=(shift<0||missing?age+2.8:age+1.5+shift*SampleTime)||
                    x.Scenes[LanguageMemory.ObjectStart+objects[0].Class]<=0||!memory.Valid(b.ObservationTime))
                    throw new Exception("Görsel tekrar genel işitme izini değiştirdi · "+paths);
                if(seed!=b.Seed||action!=b.Action||intention!=b.Mind.Intention||b.VocalMotif!=0)
                    throw new Exception("Görsel tekrar motor seçimine karıştı · "+paths);
                paths++;
            }
            Check(paths==960&&wrongFields==0&&control==0,
                "960 dizide aynı sözcüğün farklı tekrarlarından görsel ayrıntı ve bağımsız işitme birleştirilmiyor, tekrar kontrol sayılmıyor");
            Check(wrongPairs==0,"Görüşteki erken tekrar ve belirsiz aralıktaki yeni tekrar tek başına nesne çifti kanıtı oluşturmuyor");
        }
        static void RepeatedPairTransfer(string dir){
            var b=Fresh();PairSeries(b,25);var scene=b.Attention.Language;var memory=b.Mind.Language;
            var target=new[]{Cutout(65,1,1,72),Cutout(72,2,2,90)};
            long previous=memory.Pairs.Clock;int known=memory.Pairs.Transfer.Pairs.Count;
            double start=b.ObservationTime+35;
            At(b,start-8.5);memory.Learn(b,new[]{TimedSymbol('a',.1,.5)},new double[LanguageMemory.Dimensions],start-8.5,"t",null);
            var a=MixedWord(b,'a');var alternative=MixedWord(b,'b');var heard=a.Voice.Heard;
            PresentField(b,target,start);
            At(b,start+2);CameraView(b,target.Concat(new[]{Cutout(60,0,1)}).ToArray());
            PresentField(b,target.Reverse().ToArray(),start+3);
            At(b,start+4.5);
            var seed=b.Seed;var action=b.Action;var intention=b.Mind.Intention;
            // The same sound first repeats too soon, then occurs with a third
            // object. Resolve the later, unambiguous utterance first.
            var early=scene.Begin(b,"t",clock:new WordClock(start+4.5,0,.5,5));
            At(b,start+5);var late=scene.Begin(b,"t",clock:new WordClock(start+5,0,.5,.5));
            scene.Recognized(b,late,new[]{TimedSymbol('b',.1,.4)}.ToList());
            scene.Recognized(b,early,new[]{TimedSymbol('a',1.5,2.1),TimedSymbol('a',3.3,3.8)}.ToList());
            At(b,start+10.75);scene.Tick(b);
            Check(early.PairExpectation!=null&&early.PairExpectation.Read(0)>.5&&a.Voice.Heard==heard+1&&
                memory.Pairs.Clock==previous&&memory.Pairs.Transfer.Pairs.Count==known&&
                a.PairLink.Transfer==null&&alternative.PairLink.Transfer==null,
                "Aynı sözcüğün iki yetersiz tekrarı ilk çift puanını tüketmiyor, işitme izi korunuyor");
            At(b,start+12);scene.Tick(b);
            var store=new Store(Path.Combine(dir,"ilk-cift-ses"));store.Save(b);
            var saved=Store.Read(store.FileName);
            var first=MixedWord(saved,'a').PairLink.Transfer;
            var second=MixedWord(saved,'b').PairLink.Transfer;
            Check(first==null&&second!=null&&second.Trials[0]==1&&second.Correct[0]==1&&
                late.PairExpectation!=null&&late.PairExpectation.Read(0)<-.5&&
                saved.Mind.Language.Pairs.Clock==previous+1&&saved.Mind.Language.Pairs.Transfer.Pairs.Count==known+1&&
                saved.Mind.Language.Valid(saved.Time)&&seed==b.Seed&&action==b.Action&&intention==b.Mind.Intention&&b.VocalMotif==0,
                "Sonraki uygun sözcük yeni çifti bir kez öngörüyor ve kayıt sonrası yalnız bu puan kalıyor");
        }
        static void InterruptedViews(string dir){
            var pair=BorderingPair(1,false,false);
            var crossing=BorderingPair(-1,false,true);
            var extra=Cutout(61,1,1);
            var left=Cutout(41,0,0);var right=Cutout(41,1,1);left.X=-.5;right.X=.5;
            var twins=new[]{new RoomItem{Class=41,Twins=new[]{left,right}}};
            var single=new[]{Cutout(70,0,0)};
            var unknown=new[]{new System.Drawing.Rectangle(8,203,10,10)};
            int paths=0,errors=0,wrongPairs=0,wrongFields=0;
            foreach(var objects in new[]{pair,twins,single})
            foreach(string issue in new[]{"clear","third","uncertain","crossing"})
            foreach(bool delayed in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(double age in new[]{100,315360000})foreach(int shift in new[]{-1,0,1}){
                if(issue=="crossing"&&objects!=pair)continue;
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Language;
                double start=age+.375*SampleTime,lag=delayed?.125:0;
                var changed=issue=="third"?objects.Concat(new[]{extra}).ToArray():
                    issue=="uncertain"?objects.Select(p=>p.WithUnresolvedField(unknown)).ToArray():
                    issue=="crossing"?crossing:objects;
                Action<double,RoomItem[]> see=(t,items)=>{
                    At(b,start+t+lag);CameraView(b,reverse?items.Reverse().ToArray():items,lag);
                };
                see(0,objects);see(1,objects);see(2,changed);
                see(2.25,objects);see(2.5,changed); // isolated reappearance
                see(3,objects);see(4,objects);
                At(b,start+4.5);
                var episode=scene.Begin(b,"t",clock:new WordClock(start+4.5,delayed?640:0,delayed?.46:.5,5));
                var words=new[]{TimedSymbol('e',2.1,2.4),TimedSymbol('a',2.8,3+shift*SampleTime),
                    TimedSymbol('i',3.3,3.4),TimedSymbol('r',3.55,3.65,.99),TimedSymbol('z',3.8,4+shift*SampleTime),
                    TimedSymbol('r',4.2,4.4,.8)}.ToList();
                if(reverse)words.Reverse();
                if(delayed){see(5,new RoomItem[0]);At(b,start+12);}
                scene.Recognized(b,episode,words);At(b,start+13);scene.Tick(b);
                foreach(char key in "eaizr"){
                    bool inView=issue=="clear"||key=='e'||key=='r'||(key=='a'?shift<0:key=='z'&&shift>=0);
                    var word=MixedWord(b,key);
                    // The two labels remain in the field when the boxes cross,
                    // but do not support a comparison of independent surfaces.
                    bool field=inView||issue=="crossing";
                    bool badField=word.Concepts.Mass!=(field&&objects!=twins?1:0)||
                        word.Attributes.Mass!=(field&&objects==single?1:0);
                    bool badPair=objects==single?word.PairLink!=null:word.PairLink==null||
                        word.PairLink.Cells.Sum(c=>c.Heard)!=(inView?1:0)||
                        word.PairLink.Cells.Sum(c=>c.Excluded)!=(inView?0:1);
                    if(badField)wrongFields++;
                    if(badPair)wrongPairs++;
                    if(badPair||badField||word.Voice.Heard!=1||word.Scenes[LanguageMemory.ObjectStart+objects[0].Class]<=0)errors++;
                }
                if(memory.ContextFrequency.Mass!=(objects==twins?0:1)||
                    (objects==single?memory.Pairs!=null:memory.Pairs==null||memory.Pairs.Clock!=1)||
                    !memory.Valid(b.ObservationTime))throw new Exception("Kesintili görünümün tekil kanıtı değişti · "+paths);
                paths++;
            }
            if(errors!=0)throw new Exception("Kesintili görünümde yanlış sözcük · "+errors+" / "+(paths*5)+
                " · çift "+wrongPairs+" · alan "+wrongFields);
            Check(paths==240,"240 kesitte iki açık aralık korunuyor, aradaki tek kare ve belirsizlik sözcükle eşleşmiyor");
            var bird=Fresh();var language=bird.Attention.Language;
            PresentField(bird,pair,100);At(bird,102);CameraView(bird,pair.Concat(new[]{extra}).ToArray());
            PresentField(bird,pair,103);
            At(bird,104.5);var early=language.Begin(bird,"t",clock:new WordClock(104.5,0,.5,5));
            At(bird,105);var late=language.Begin(bird,"t",clock:new WordClock(105,0,.5,1));
            language.Recognized(bird,late,new[]{TimedSymbol('b',.3,.8)}.ToList());
            language.Recognized(bird,early,new[]{TimedSymbol('a',3.1,3.6)}.ToList());
            At(bird,110.75);language.Tick(bird);
            if(bird.Mind.Language.Pairs!=null||bird.Mind.Language.ContextFrequency.Mass!=0)
                throw new Exception("Üçüncü aday varken söylenen sözcük daha sonraki karşılaştırmayı tüketti");
            At(bird,112);language.Tick(bird);
            var store=new Store(Path.Combine(dir,"kesintili-gorus"));store.Save(bird);
            var saved=Store.Read(store.FileName);
            Check(MixedWord(saved,'a').PairLink==null&&MixedWord(saved,'a').Voice.Heard==1&&
                MixedWord(saved,'b').PairLink.Cells[2].Heard==1&&MixedWord(saved,'b').Concepts.Mass==1&&
                saved.Mind.Language.Pairs.Clock==1&&saved.Mind.Language.Valid(saved.Time),
                "Ters sırayla çözülen iki sesten yalnız açık aralıktaki ses ilk karşılaştırmayı alıyor ve kayıtta koruyor");
            InterruptedTransfer();
        }
        static void InterruptedTransfer(){
            var bird=Fresh();PairSeries(bird,25);
            var scene=bird.Attention.Language;var memory=bird.Mind.Language;
            var same=Learned(bird,'a').PairLink;var different=Learned(bird,'b').PairLink;
            if(PairCue(bird,"a",0)<=.5||PairCue(bird,"b",0)>=-.5)
                throw new Exception("Önceden öğrenilmiş zıt renk ilişkileri hazırlanamadı");
            var target=new[]{Cutout(65,1,1,72),Cutout(72,2,2,90)};
            long previous=memory.Pairs.Clock;int known=memory.Pairs.Transfer.Pairs.Count;
            double start=bird.ObservationTime+35;
            PresentField(bird,target,start);
            At(bird,start+2);CameraView(bird,target.Concat(new[]{Cutout(60,0,1)}).ToArray());
            PresentField(bird,target.Reverse().ToArray(),start+3);
            At(bird,start+4.5);
            // Camera attention has its own sampling. Isolate the subsequent
            // speech alignment and scoring from this already completed look.
            var seed=bird.Seed;var action=bird.Action;var intention=bird.Mind.Intention;
            var episode=scene.Begin(bird,"t",clock:new WordClock(start+4.5,0,.5,5));
            scene.Recognized(bird,episode,new[]{TimedSymbol('a',3.1,3.8),TimedSymbol('b',4.1,4.7)}.ToList());
            At(bird,start+12);scene.Tick(bird);
            Check(same.Transfer==null&&different.Transfer!=null&&different.Transfer.Trials[0]==1&&
                different.Transfer.Correct[0]==1&&memory.Pairs.Clock==previous+1&&
                memory.Pairs.Transfer.Pairs.Count==known+1&&memory.Valid(bird.ObservationTime)&&
                seed==bird.Seed&&action==bird.Action&&intention==bird.Mind.Intention&&bird.VocalMotif==0,
                "Yeni çiftte yalnız açık aralıktaki öngörü puanlanıyor, belirsiz söz hata almıyor ve motor seçimi değişmiyor");
        }
        static void TimedWordOverlap(){
            var single=new[]{Cutout(20,0,0)};var pair=PairStimuli(2,1);
            var pcm=TimingTone(1500,5*Acoustics.Rate);
            int paths=0,errors=0;
            foreach(var objects in new[]{single,pair})foreach(bool delayed in new[]{false,true})
            foreach(int shift in new[]{-1,0,1})foreach(int overlap in new[]{-160,0,320})
            foreach(string next in new[]{"belirsiz","ayrı","tekrar"}){
                // The sound template can include a margin in a gap. It
                // cannot include a shared ending. Neither extends a sighting.
                double edge=3.5+shift*SampleTime;
                double end=edge+Math.Max(0,overlap)*SampleTime;
                double start=edge-Math.Min(0,overlap)*SampleTime;
                var rows=new[]{
                    new TurkishDecoder.Row{start=3.25,end=end,word="ilk",conf=.96},
                    new TurkishDecoder.Row{start=start,end=3.82,word=next=="tekrar"?"ilk":"ikinci",conf=next=="belirsiz"?.4:.9}};
                var words=new System.Collections.Generic.List<HeardWord>();
                TurkishDecoder.ExtractWords(rows,pcm,"t",words,null);
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Language;
                double origin=100+.375*SampleTime;
                PresentField(b,objects,origin);At(b,origin+2);
                var clock=new WordClock(origin+2,delayed?640:0,delayed?.46:.5,5);
                var episode=scene.Begin(b,"t",clock:clock);
                if(delayed)At(b,origin+10);
                scene.Recognized(b,episode,words);At(b,origin+12);scene.Tick(b);
                var first=memory.Lookup(TurkishDecoder.Key("t","ilk"));
                bool concurrent=shift>=0||next=="tekrar";
                int expected=concurrent?1:0;
                double pairs=first.PairLink==null?0:first.PairLink.Cells.Sum(c=>c.Heard);
                if(first.Voice.Heard!=1||first.Voice.Last!=clock.EndOf(words[0])||words[0].End!=end||
                    first.Concepts.Mass!=expected||first.Attributes.Mass!=(objects==single?expected:0)||
                    pairs!=(objects==pair?expected:0))errors++;
                if(next=="ayrı"){
                    var second=memory.Lookup(TurkishDecoder.Key("t","ikinci"));
                    if(second.Concepts.Mass!=1||objects==pair&&second.PairLink.Cells.Sum(c=>c.Heard)!=1)
                        throw new Exception("İkinci sözcük kendi görsel kanıtını kaybetti");
                }
                paths++;
            }
            if(errors!=0)throw new Exception("Komşu ses ilk sözcüğün görsel kanıtına karıştı · "+errors+" / "+paths);
            Check(paths==108,"108 kesitte ortak ses ve dolgu, ilk sözcüğü sonraki görünüme bağlamıyor, ayrı sözcük ve tekrar kendi kanıtını kullanıyor");
        }
        static void IndependentCoreChecks(){
            var single=new[]{Cutout(20,0,0)};var pair=BorderingPair(1,false,false);
            var pcm=TimingTone(1500,2*Acoustics.Rate);
            int paths=0,controls=0;
            // The first row ends 30 ms past the repeat boundary. Only
            // its unshared samples may link it to a sight or a swallow.
            foreach(int shift in new[]{-1,0,1})foreach(bool missing in new[]{false,true})
            foreach(string next in new[]{"unclear","other","repeat"}){
                var rows=new[]{
                    new TurkishDecoder.Row{start=missing?(double?)null:.54,end=1.03,word="ses",conf=.95},
                    new TurkishDecoder.Row{start=1+shift*SampleTime,end=1.48,word=next=="repeat"?"ses":"yeni",
                        conf=next=="unclear"?.5:.84}};
                var tokens=new System.Collections.Generic.List<HeardWord>();
                TurkishDecoder.ExtractWords(rows,pcm,"k",tokens,null);
                var first=tokens[0];
                if(first.CoreEndSample!=Acoustics.Rate+shift||tokens.Count!=(next=="unclear"?1:2))
                    throw new Exception("Örtüşen iki sözün bağımsız örnekleri ayrılmadı");
                foreach(double age in new[]{100.0,315360000.0})foreach(var objects in new[]{single,pair})
                foreach(bool reversed in new[]{false,true})foreach(bool late in new[]{false,true}){
                    var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Language;
                    At(b,age);memory.Learn(b,new[]{first},new double[LanguageMemory.Dimensions],age,"t",null);
                    PresentField(b,objects,age+8.5);
                    double opened=age+11.25;At(b,opened);
                    var clock=new WordClock(opened,late?640:0,late?.21:.25,2);
                    var episode=scene.Begin(b,"t",clock:clock);
                    var batch=tokens.ToList();if(reversed)batch.Reverse();
                    var seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;
                    if(!late)scene.Recognized(b,episode,batch);
                    At(b,opened+.5);scene.Ingested(Surrounding.Water,opened+.5);scene.Ingested(Surrounding.Food,opened+.5);
                    At(b,opened+4.5);scene.Mark(b,Surrounding.Food);
                    At(b,opened+8);if(late)scene.Recognized(b,episode,batch);
                    scene.Tick(b);
                    var x=memory.Lookup(first.Key);
                    bool repeated=next=="repeat",eligible=shift>=0||repeated;
                    double weight=eligible?1-.40*(repeated?1.27:1.75-shift*SampleTime)/6:0;
                    double nominal=clock.HearingEnd(repeated&&missing?tokens[1]:first,b.ObservationTime);
                    if(x.Voice.Heard!=2||x.LastEvidence!=nominal||x.Voice.Last!=nominal||
                        x.Concepts.Mass!=(eligible?1:0)||x.Attributes.Mass!=(objects==single&&eligible?1:0)||
                        (x.PairLink==null?0:x.PairLink.Cells.Sum(c=>c.Heard))!=(objects==pair&&eligible?1:0)||
                        !Near(x.Support[1],weight)||!Near(x.Scenes[0],Math.Max(.7,weight))||
                        !Near(memory.Background[1],1-.40*.5/6)||!memory.Valid(b.Time))
                        throw new Exception("Komşu ses bağımsız görsel veya bedensel kanıtı değiştirdi · "+paths);
                    if(!eligible&&next=="other"){
                        var y=memory.Lookup(tokens[1].Key);
                        if(y.Concepts.Mass!=1||!Near(y.Support[1],1-.40*1.27/6)||
                            episode.Field.History.Comparison(opened+9,x.Voice.Number)!=null||
                            objects==pair&&(x.PairLink==null||x.PairLink.Cells.Sum(c=>c.Excluded)!=1))
                            throw new Exception("Erken tekrar yokluk sayıldı veya ikinci sözün kanıtı kayboldu");
                        controls++;
                    }
                    if(b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=action||b.VocalMotif!=0)
                        throw new Exception("İşitsel sınır hareket veya seslenme kararı üretti");
                    paths++;
                }
            }
            Check(paths==288,"288 kesitte ortak ses, görsel özellikleri, nesne çiftini ve yutma kanıtını tekrar sınırının ötesine taşımıyor");
            Check(controls==32,"32 erken tekrar yokluk örneğine dönüşmüyor, ikinci söz kendi duyusal bağlarını koruyor");

            var sampleClock=new WordClock(102,0,0,2);
            var item=new SpeechEpisode{Clock=sampleClock,Scene=new double[LanguageMemory.Dimensions]};
            item.Scene[0]=.4;
            LanguageScenes.Intake.Record(item,0,103,.9,true);
            var intake=item.Intake[0];var unknown=Symbol('u');
            var invalid=TimedSymbol('t',.5,1.25);
            foreach(int edge in new[]{-1,0,Acoustics.Rate/2-1,Acoustics.Rate/2}){
                invalid.CoreEndSample=edge;
                if(!double.IsNaN(sampleClock.CoreEnd(invalid,102))||sampleClock.DuringView(invalid,0,102)||
                    intake.Evidence(new[]{unknown,invalid},sampleClock,90,102,.9)!=.4)
                    throw new Exception("Ölçülebilir aralığı kalmayan söz yutma veya görüş kanıtı aldı");
            }
            invalid.CoreEndSample=2*Acoustics.Rate;
            Check(sampleClock.CoreEnd(invalid,102)==101.25&&intake.Evidence(new[]{unknown},sampleClock,90,102,.9)==.9,
                "Ses aralığı bildirilen sonu aşmıyor, bütünüyle zamansız eski listelerde genel bağlam korunuyor");
        }
        static void TimedFeatureChecks(string dir){
            var left=Cutout(41,0,0);var right=Cutout(41,1,1);left.X=-.5;right.X=.5;
            var twins=new[]{new RoomItem{Class=41,Twins=new[]{left,right}}};
            var single=new[]{Cutout(20,0,0)};var pair=PairStimuli(2,1);
            int paths=0;
            foreach(var objects in new[]{single,pair,twins})foreach(bool reverse in new[]{false,true})
            foreach(bool delayed in new[]{false,true})foreach(bool repeated in new[]{false,true})
            foreach(double age in new[]{100,315360000})foreach(int shift in new[]{-1,0,1}){
                var b=Fresh();var scene=b.Attention.Language;var memory=b.Mind.Language;
                double origin=age+.375*SampleTime,lag=delayed?.125:0;
                // In a two-class view one object can predate the other.
                if(objects==pair)PresentField(b,new[]{pair[0]},origin-2);
                At(b,origin+lag);CameraView(b,objects,lag);
                At(b,origin+1.25+lag);CameraView(b,objects,lag);
                At(b,origin+1.5+lag);CameraView(b,objects,lag);
                At(b,origin+2);
                var episode=scene.Begin(b,"t",clock:new WordClock(origin+2,delayed?640:0,delayed?.46:.5,5));
                var words=new[]{TimedSymbol('q',.2,.6,.99),TimedSymbol('z',3.3,3.5+shift*SampleTime),
                    TimedSymbol('c',4.3,4.7)}.ToList();
                if(repeated)words.Add(TimedSymbol('q',4.0,4.2,.8));
                if(reverse)words.Reverse();
                if(delayed)At(b,origin+10);
                scene.Recognized(b,episode,words);At(b,origin+12);scene.Tick(b);
                foreach(char key in "qzc"){
                    bool concurrent=key=='q'?repeated:key=='z'?shift>=0:true;
                    var w=MixedWord(b,key);
                    if(w.Voice.Heard!=1||w.Concepts.Mass!=(concurrent&&objects!=twins?1:0)||
                        w.Attributes.Mass!=(concurrent&&objects==single?1:0)||
                        (objects==single?w.PairLink!=null:w.PairLink==null||
                        w.PairLink.Cells.Sum(c=>c.Heard)!=(concurrent?1:0)||
                        w.PairLink.Cells.Sum(c=>c.Excluded)!=(concurrent?0:1)))
                        throw new Exception("Sözcük ile görünüm zamanı karıştı · "+paths+" / "+key);
                }
                if(memory.ContextFrequency.Mass!=(objects==twins?0:1)||
                    (objects==single?memory.Pairs!=null:memory.Pairs.Clock!=1)||
                    !memory.Valid(b.ObservationTime))throw new Exception("Tek görünüm çoğaldı · "+paths);
                paths++;
            }
            Check(paths==144,"144 dizide yalnız görünüm sırasında duyulan sözcükler özellik ve çift kanıtı alıyor");
            int boundaries=0;
            foreach(double age in new[]{100,315360000,2147483648.0})foreach(int queued in new[]{0,640,4480})
            foreach(double fraction in new[]{-.375,0,.375}){
                double delivered=age+fraction*SampleTime;
                var clock=new WordClock(delivered,queued,.5,5);
                var word=TimedSymbol('a',.1,3.5);
                double end=delivered-(2+queued*SampleTime);
                if(!clock.DuringView(word,end,delivered)||clock.DuringView(word,end+.000001,delivered)||
                    clock.DuringView(word,end,delivered-2)||clock.DuringView(TimedSymbol('b',.5,6),end,delivered)||
                    clock.DuringView(TimedSymbol('b',.5,double.NaN),end,delivered)||
                    default(WordClock).DuringView(word,end,delivered))throw new Exception("Görünüm sınırı örneğe yuvarlandı");
                boundaries++;
            }
            Check(boundaries==27,"27 ses kuyruğunda örnekten küçük saat farkı korunuyor, geçersiz süre özellik kanıtı vermiyor");
            var bird=Fresh();var view=bird.Attention.Language;var m=bird.Mind.Language;
            PresentField(bird,pair,100);At(bird,102);
            var earlier=view.Begin(bird,"t",clock:new WordClock(102,0,.5,5));
            view.Recognized(bird,earlier,new[]{TimedSymbol('q',.2,.6)}.ToList());
            At(bird,103);var later=view.Begin(bird,"t",clock:new WordClock(103,0,.5,.5));
            view.Recognized(bird,later,new[]{TimedSymbol('c',.1,.4)}.ToList());
            At(bird,108.5);view.Tick(bird);
            var first=MixedWord(bird,'q');
            Check(first.Voice.Heard==1&&first.Scenes[LanguageMemory.ObjectStart+pair[0].Class]>0&&
                first.Concepts.Mass==0&&m.Pairs==null&&m.ContextFrequency.Mass==0,
                "Önce duyulan sözcük genel bağlamı koruyor ve sonraki görünümün kanıtını tüketmiyor");
            At(bird,110);view.Tick(bird);
            var store=new Store(Path.Combine(dir,"gorunum-zamani"));store.Save(bird);
            var saved=Store.Read(store.FileName);
            Check(MixedWord(saved,'c').Concepts.Mass==1&&MixedWord(saved,'c').PairLink.Cells.Sum(c=>c.Heard)==1&&
                MixedWord(saved,'q').PairLink==null&&saved.Mind.Language.Pairs.Clock==1,
                "Sonraki bağımsız sözcük ilk karşılaştırmayı kullanabiliyor ve ayrım kayıtta korunuyor");
        }
        static void TimedRepeats(){
            double gain=-1;int orders=0;
            foreach(bool rotated in new[]{false,true})
            for(int mask=0;mask<16;mask++){
                var b=Fresh();var p=new Person();b.People.Add(p);
                var memory=b.Mind.Language;var scene=new double[LanguageMemory.Dimensions];
                At(b,100);memory.Learn(b,new[]{TimedSymbol('x',.5,1,.60)},scene,100,"t",null);
                var words=new[]{TimedSymbol('x',.1,.5,.99),TimedSymbol('x',3,3.5,.94),
                    TimedSymbol('x',double.NaN,double.NaN,.98),TimedSymbol('x',1.9,2,.70),
                    TimedSymbol('x',1.7,2,.78)}.Where((w,i)=>i==4||(mask&(1<<i))!=0).ToList();
                if(rotated)words.Reverse();
                At(b,120);memory.Learn(b,words,scene,114,"t",p,
                    overlap:new PartnerInterval(2.5,5,5),clock:new WordClock(114,0,1,5));
                var w0=MixedWord(b,'x');if(gain<0)gain=w0.Consolidation;
                bool present=(mask&2)!=0;
                if(w0.Consolidation!=gain||w0.Clarity!=words.Max(t=>t.Confidence)||w0.LastEvidence!=110||
                    w0.Voice.Heard!=2||w0.Receptive.Trials[0]!=2||p.SoundLinks.Count!=(present?1:0)||
                    present&&p.SoundLinks.Single().Updated!=111.5)throw new Exception("Tekrar güveni "+mask);
                orders++;
            }
            Check(orders==32&&gain>0,"32 sırada ilk kabulün netliği pekişmeye, en temiz ses şablona, eşlik eden tekrar kişiye gidiyor");
        }
        static void TimedRetentionStorage(string dir){
            var b=Fresh();var store=new Store(Path.Combine(dir,"duyum-izgarasi"));
            var scene=new double[LanguageMemory.Dimensions];
            Action<Bird,double> timed=(bird,t)=>{
                At(bird,t+8);bird.Mind.Language.Learn(bird,new[]{TimedSymbol('x',.5,1)},scene,t+1,"t",null,
                    clock:new WordClock(t+1,0,1,1));
            };
            timed(b,125.13);store.Save(b);var copy=Store.Read(store.FileName);
            foreach(var bird in new[]{b,copy}){
                timed(bird,135.13-SampleTime);timed(bird,135.13);
                timed(bird,145.13+SampleTime);
            }
            var one=MixedWord(b,'x');var two=MixedWord(copy,'x');
            Check(two.Voice.Heard==3&&two.LastEvidence==one.LastEvidence&&two.Consolidation==one.Consolidation&&
                Near(two.HearingOverlapSeconds,100-SampleTime)&&copy.Mind.Language.Valid(copy.Time),
                "Kayıt dönüşünde bir örnek erken, sınırda ve bir örnek geç kabul ayrılıyor");
            var old=Fresh();HearingAt(old,100.000001);At(old,101);store.Save(old);old=Store.Read(store.FileName);
            timed(old,110);bool blocked=MixedWord(old,'x').Voice.Heard==1;
            timed(old,110+SampleTime);
            Check(blocked&&MixedWord(old,'x').Voice.Heard==2,"Eski saatin örnekten küçük zaman farkı korunuyor");
            int checkedGaps=0;
            foreach(double shift in new[]{-.000001,0,.000001,SampleTime}){
                var saved=Fresh();var person=new Person();saved.People.Add(person);At(saved,101);
                saved.Mind.Language.Learn(saved,new[]{Symbol('x')},scene,100+shift,"old",person);
                store.Save(saved);var loaded=Store.Read(store.FileName);
                ClockPhrase(loaded,130,0,false);
                if(loaded.People.Single().SoundLinks.Single().Pairings!=(shift>0?1:2))
                    throw new Exception("Eski kişi saati yuvarlandı "+shift);
                checkedGaps++;
            }
            Check(checkedGaps==4,"Eski kişi kaydında bir mikrosaniye kısa aralık yeni eşleşme üretmiyor");
        }
        static void TimedCameraContext(){
            int tests=0;
            foreach(bool late in new[]{false,true})foreach(bool match in new[]{false,true}){
                var b=Fresh();var s=b.Attention.Language;
                CoverageFrame(b,0);var item=s.Begin(b,"t",clock:new WordClock(CoverageOrigin,0,1,5));
                var words=new[]{TimedSymbol('x',.5,1)}.ToList();
                if(!late)s.Recognized(b,item,words);
                CoverageFrame(b,2);CoverageFrame(b,4,true);CoverageFrame(b,6,match);
                At(b,CoverageOrigin+10);if(late)s.Recognized(b,item,words);s.Tick(b);
                var w=MixedWord(b,'x');
                if(w.LastEvidence!=CoverageOrigin-5||w.Receptive.Trials[2]!=1||
                    w.Receptive.Links.Any(l=>l.Cue==TrendCue)!=match)throw new Exception("Görüntü penceresi kaydı");
                tests++;
            }
            Check(tests==4,"Sözcük saati değişince erken ve geç çözümün altı saniyelik kamera penceresi kaymıyor");
        }
    }
}
