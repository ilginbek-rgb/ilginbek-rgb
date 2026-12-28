using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static HeardWord TimedSymbol(char key,double start,double end,double confidence=.91){
            var token=Symbol(key);token.Start=start;token.End=end;token.Confidence=confidence;return token;
        }
        enum PartnerCase { Continuous, Arrival, Return, Change, Shared }
        static void PartnerTrial(double offset,double lag,bool late,bool profile,PartnerCase mode){
            var b=Fresh();var p=SpeakerOwner(b);var other=new Person{Vector=SpeechAxis(7).Cells};b.People.Add(other);
            var id=new PeopleMemory();var scene=b.Attention.Language;b.Attention.Speaker.Enabled=profile;
            for(int pass=0;pass<2;pass++){
                double at=100+40*pass,end=offset+at;
                id.NoFace();b.VisiblePerson=null;b.PersonSeen=false;
                if(mode==PartnerCase.Return||mode==PartnerCase.Change){
                    var first=mode==PartnerCase.Return?p:other;
                    for(int k=0;k<4;k++){
                        At(b,at-6+.75*k);id.Frame(b,first.Vector,.75,null,end-6+.75*k);
                    }
                    if(id.Current!=first)throw new Exception("İlk iz");
                    if(mode==PartnerCase.Return)id.NoFace();
                }
                for(double t=mode==PartnerCase.Continuous?-6:-2.5;t<=lag;t+=.75){
                    At(b,at+t);id.Frame(b,p.Vector,.75,null,end+t);
                }
                if(id.Current!=p)throw new Exception("Son iz");
                At(b,at+lag+.01);b.VisiblePerson=id.Current;b.PersonSeen=true;
                var item=scene.Begin(b,"deney",shared:mode==PartnerCase.Shared,soundEnd:end,overlap:id.During(p,end,5),
                    clock:new WordClock(at+lag+.01,0,lag+.01,5));
                if(late){At(b,at+lag+2.4);id.NoFace();b.VisiblePerson=other;}
                // The repeated word's best audio came before the second face.
                var words=new[]{TimedSymbol('a',.3,.7),TimedSymbol('b',1,1.3,.99),
                    TimedSymbol('c',2.3,2.7),TimedSymbol('d',2.5,2.95),TimedSymbol('e',4,4.5),
                    TimedSymbol('b',4.6,4.9,.8),Symbol('x'),TimedSymbol('y',4.8,5.1),TimedSymbol('z',4,3)};
                scene.Recognized(b,item,words.ToList());At(b,at+10);scene.Tick(b);
            }
            string keys=mode==PartnerCase.Continuous?"abcde":mode==PartnerCase.Shared?"":"bde";
            if(mode!=PartnerCase.Shared){
                var link=p.SoundLinks.Single(l=>l.Number==MixedWord(b,'b').Voice.Number);
                if(!Near(link.Updated,mode==PartnerCase.Continuous?136.3:139.9)||!Near(link.LastExposure,139.9))
                    throw new Exception("Geç gelen kişinin sözcük zamanı "+mode);
            }
            if(b.Mind.Language.Entries.Count!=8||p.SoundLinks.Count!=keys.Length||other.SoundLinks.Any()||
                p.SoundLinks.Any(l=>l.Pairings!=2)||p.Speaker.Encounters!=0)throw new Exception("Kişi aralığı "+mode);
            foreach(var w in b.Mind.Language.Entries)
                if(w.Voice.Heard!=2||p.SoundLinks.Any(l=>l.Number==w.Voice.Number)!=keys.Contains(w.Key[0]))
                    throw new Exception("Sözcük aralığı "+mode+" "+w.Key[0]);
        }
        static void NewcomerExposureChecks(){
            int trials=0;
            foreach(double step in new[]{.5,.75,1,1.25})
            foreach(bool changeFace in new[]{false,true}){
                var b=Fresh();var id=new PeopleMemory();id.AllowNewcomers(true);
                var visitor=SpeechAxis(3).Cells;var previous=changeFace?SpeechAxis(2).Cells:visitor;
                double stamp=1000;
                // Forty-five confirmed seconds. Report a larger callback delta
                // so using delivery time in place of exposure fails the test.
                for(int k=0;k*step<=45;k++){
                    At(b,stamp);id.Frame(b,previous,2,null,stamp);
                    if(k==2||k==28)id.Positive(b);
                    stamp+=step;
                }
                for(int k=0;k<110;k++)id.Frame(b,previous,2,null,stamp-step-(k%2)*step);
                if(b.People.Count!=0)throw new Exception("Tekrarlar yabancı yüzü tanıttı");
                stamp+=20;
                for(int k=0;k<10;k++){
                    stamp+=3;At(b,stamp);id.Frame(b,visitor,2,null,stamp);
                    if(k==1||k==8)id.Positive(b);
                }
                int remaining=(int)((changeFace?90:45)/step);
                for(int k=1;k<=remaining;k++){
                    stamp+=step;At(b,stamp);id.Frame(b,visitor,2,null,stamp);
                    if(k<remaining&&b.People.Count!=0)throw new Exception("Görülmeyen süre kişiye yazıldı");
                }
                if(b.People.Count!=1||!Near(b.People[0].Seconds,90)||b.People[0].Exchanges<2)
                    throw new Exception("Ölçülen ziyaret süresi hatalı");
                trials++;
            }
            Check(trials==8,"Sekiz dizide kişiye yalnız doğrulanmış görüş süresi yazılıyor, gecikme ve tekrar tanışmayı hızlandırmıyor");
        }
        static void KnownFaceExposure(){
            int cases=0;
            foreach(double step in new[]{.25,.5,.75,1.25})foreach(double reported in new[]{0.0,.2,2})
            foreach(bool delayed in new[]{false,true}){
                var b=Fresh();var p=SpeakerOwner(b);var id=new PeopleMemory();
                for(int j=0;j<3;j++)id.Frame(b,p.Vector,.5,null,50+j*.5);
                double initial=p.Seconds,trust=p.Trust;
                int votes=0;
                for(int k=1;k*step<=15;k++){
                    double stamp=51+k*step;
                    if(delayed){
                        id.Frame(b,SpeechAxis(3).Cells,reported,null,stamp-step);
                        id.Frame(b,p.Vector,reported,null,stamp-step-.1);
                    }
                    id.Frame(b,p.Vector,reported,null,stamp);
                    if(id.Current==p)votes++;
                }
                if(votes!=(int)(15/step)||!Near(p.Seconds-initial,15)||
                    Math.Abs(p.Trust-(1-(1-trust)*Math.Exp(-.000012*15)))>1e-12)
                    throw new Exception("Kişiyle geçirilen süre teslim aralığından veya eski kareden etkilendi · "+step+" / "+reported+" / "+delayed);
                double measured=p.Seconds;
                id.Frame(b,p.Vector,1,null,double.NaN);
                id.Frame(b,p.Vector,1,null,90);
                id.Frame(b,p.Vector,1,null,90.5);
                if(!Near(p.Seconds,measured+.5))throw new Exception("Kayıp saat veya boşluk tanışıklığa eklendi");
                cases++;
            }
            var newcomer=Fresh();var enrollment=new PeopleMemory();enrollment.Begin("",true);
            var face=SpeechAxis(1).Cells;
            for(int i=0;i<24;i++)enrollment.Frame(newcomer,face,.75,null,70-i%2);
            for(int i=0;i<4;i++)enrollment.Frame(newcomer,face,.75,null,double.NaN);
            if(newcomer.People.Count!=0)throw new Exception("Tek görünümden yüz profili oluştu");
            for(int i=1;i<=3;i++)enrollment.Frame(newcomer,face,.75,null,70+.75*i);
            Check(cases==24&&newcomer.People.Count==1,"24 dizide tanıdık yüzün görüş süresi kamera saatini izliyor, bir kareyi yinelemek tanışma oluşturmuyor");
        }
        static void FaceArrivalAtWordOnset(){
            int paths=0;
            foreach(double origin in new[]{71.0,10000000.0,2209032000.0})
            foreach(int onset in new[]{0,17325,44003})
            foreach(double microseconds in new[]{-40.0,-15,-1,0,1,15,40}){
                const double duration=5.03125;
                double end=origin+.03125,start=onset/(double)Acoustics.Rate;
                double first=end-(duration-start)+microseconds*.000001;
                var b=Fresh();var p=SpeakerOwner(b);var eyes=new PeopleMemory();
                for(int i=0;first+i*.5<=end;i++)eyes.Frame(b,p.Vector,.5,null,first+i*.5);
                var overlap=eyes.During(p,end,duration);
                var word=TimedSymbol('x',start,start+.25);
                bool covered=microseconds<=0;
                At(b,110);
                b.Mind.Language.Learn(b,new[]{word},new double[LanguageMemory.Dimensions],110,"oda",p,
                    overlap:overlap,clock:new WordClock(110,0,1,duration));
                if(overlap.Covers(word)!=covered||overlap.Whole!=(covered&&onset==0)||
                    p.SoundLinks.Count!=(covered?1:0)||MixedWord(b,'x').Voice.Heard!=1)
                    throw new Exception("Sözcük başlangıcından sonra görülen yüz erkene kaydı · "+origin+" / "+onset+" / "+microseconds);
                paths++;
            }
            Check(paths==63,"63 zaman dizisinde görüntü ve sözcük başlangıcı mikrofon örnekleri arasında da ayrılıyor, duyulan sözcük bağımsız olarak korunuyor");
        }
        // Construct camera times from the total number of PCM samples
        // before delivery. No intermediate block or clip subtraction.
        static void DeviceClipChecks(){
            const int length=16640;
            double duration=length/(double)Acoustics.Rate;
            int windows=0,mentions=0;
            var subject=Fresh();var owner=SpeakerOwner(subject);var speaker=subject.Attention.Speaker;
            foreach(double origin in new[]{11.125,127.991,1024.5,65536.0,3000000.25,2147483647.5,2209032000})
            foreach(double part in new[]{-.49,0,.49})foreach(int queued in new[]{0,1,640,4171})
            foreach(int tail in new[]{4480,4816,16320}){
                double delivered=origin+part/Acoustics.Rate;
                double start=delivered-(queued+tail+length)/(double)Acoustics.Rate;
                double end=delivered-(queued+tail)/(double)Acoustics.Rate;
                var clip=new DeviceClip(new WordClock(delivered,queued,tail/(double)Acoustics.Rate,duration));
                foreach(bool first in new[]{true,false})foreach(bool outside in new[]{false,true}){
                    speaker.Clear();
                    double at=first?start:end;
                    if(outside)at=BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(at)+(first?-1:1));
                    // Three direct matches are needed. Neither a duplicate
                    // nor a third match beyond this clip can complete it.
                    var run=new object();
                    double a=first?at:start+.25,c=first?start+.80:at;
                    speaker.ViewAt(a,true,null,.12,0,run);
                    speaker.ViewAt(a,true,null,.12,0,run);
                    speaker.ViewAt(start+.5,true,null,.24,0,run);
                    speaker.ViewAt(c,true,owner,.12,0,run);
                    var sample=speaker.Capture(subject,clip,false);
                    if((sample!=null)==outside||sample!=null&&(sample.Start!=start||sample.End!=end||
                        sample.Duration!=duration||sample.LastFrame!=c||sample.Owner!=owner))
                        throw new Exception("Kamera karesi ile ses kesiti aynı sınırı kullanmadı");
                    if(sample!=null)speaker.Discard(sample);
                    if(speaker.Flow.Waiting!=0||owner.Speaker.Encounters!=0)throw new Exception("Tanıma izine ek gözlem yazıldı");
                    windows++;
                }
                foreach(double onset in new[]{0.0,137,3600.25,6825}){
                    double at=delivered-(queued+tail+length-onset)/Acoustics.Rate;
                    var token=TimedSymbol('x',onset/Acoustics.Rate,onset/Acoustics.Rate+.1);
                    for(int step=-1;step<=1;step++){
                        double seen=BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(at)+step);
                        var interval=new PartnerInterval(seen,clip);
                        if(interval.Covers(token)!=(step<=0)||interval.Whole!=(onset==0&&step<=0))
                            throw new Exception("İlk görüntü sözcüğün öbür tarafına kaydı");
                        mentions++;
                    }
                }
            }
            Check(windows==1008,"1.008 kesitte kamera ve mikrofon aynı sınırı kullanıyor, komşu kareler içeri taşınmıyor");
            Check(mentions==3024,"3.024 eşlik ölçümünde sözcük başlangıcı ve kesirli örnekler ilk görüntüden ayrılıyor");

            int invalid=0;
            foreach(var timing in new[]{default(WordClock),new WordClock(.11,1,.28,duration),
                new WordClock(71,-1,.28,duration),new WordClock(double.NaN,0,.28,duration)}){
                var clip=new DeviceClip(timing);
                var interval=new PartnerInterval(0,clip);
                if(interval.Whole||interval.Covers(TimedSymbol('x',.1,.4))||speaker.Capture(subject,clip,false)!=null)
                    throw new Exception("Ölçülemeyen kesite yüz veya ses eklendi");
                invalid++;
            }
            Check(invalid==4&&speaker.Flow.Waiting==0,"Eksik veya bozuk cihaz zamanı kişi ve konuşmacı belleğine kanıt eklemiyor");

            int streams=0;
            var data=new short[24000];
            for(int j=0;j<16000;j++)data[j]=TimingSample(j,1800);
            foreach(double origin in new[]{71.25,65535.8,3000000.25,2147483647.5})
            foreach(int size in new[]{640,319,79,0})foreach(int batch in new[]{1,3,8})
            using(var ear=new Hearing()){
                FeedChunks(ear,data,size,batch,origin,42.15,audio=>{
                    double seconds=audio.Length/(double)Acoustics.Rate;
                    var clip=new DeviceClip(ear.DeviceTiming(seconds));
                    foreach(int step in new[]{0,1}){
                        var b=Fresh();var p=SpeakerOwner(b);var eyes=new PeopleMemory();
                        double seen=BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(clip.Start)+step);
                        for(int k=0;k<3;k++)eyes.Frame(b,p.Vector,.25,null,seen+.25*k);
                        var overlap=eyes.During(p,clip);
                        var word=TimedSymbol('x',0,.3);
                        At(b,origin+3);
                        b.Mind.Language.Learn(b,new[]{word},new double[LanguageMemory.Dimensions],b.ObservationTime,
                            "oda",p,overlap:overlap,clock:ear.Timing(seconds));
                        if(overlap.Whole!=(step==0)||p.SoundLinks.Count!=1-step||MixedWord(b,'x').Voice.Heard!=1)
                            throw new Exception("Sesin duyulması ile yüze eşlik etmesi karıştı");
                        streams++;
                    }
                });
            }
            Check(streams==96,"96 tampon dizisinde ses hep duyuluyor, ilk kare sesten sonra gelirse kişi bağı kurulmuyor");
        }
        static void PartnerIntervalChecks(){
            DeviceClipChecks();
            FaceArrivalAtWordOnset();
            KnownFaceExposure();
            NewcomerExposureChecks();
            var tone=TimingTone(1500,640);var quiet=new short[640];
            double tail=0,longest=0;
            using(var ear=new Hearing()){
                for(int k=0;k<33;k++)ear.Segment(k<25?tone:quiet,640,a=>tail=ear.TailSeconds);
            }
            using(var ear=new Hearing()){
                for(int k=0;k<2000;k++)ear.Segment(tone,640,a=>longest=Math.Max(longest,ear.TailSeconds));
            }
            Check(Near(tail,.28)&&Near(longest,1.02),
                "Yapay girişte sessizlik 280 ms, uzun sesin tekrarlı bölünmesi en çok 1020 ms kuyruk bırakıyor");
            int trials=0;
            foreach(double offset in new[]{0.0,10000.0})
            foreach(double lag in new[]{0,.28,.56,.99,1.30,1.40,1.75})
            foreach(bool late in new[]{false,true})
            foreach(bool profile in new[]{false,true})
            foreach(PartnerCase mode in Enum.GetValues(typeof(PartnerCase))){
                PartnerTrial(offset,lag,late,profile,mode);trials++;
            }
            Check(trials==280,"280 dizide geç gelen yüze erken sözcükler bağlanmıyor, her geçerli sözcük ve kişi bağı kesit başına bir oy alıyor");
            var b=Fresh();var p=SpeakerOwner(b);var id=new PeopleMemory();var scene=b.Attention.Language;
            var code=ThreeIntervals(new[]{10,8,12},0);int calls=0;
            int recovered=0;
            foreach(double broken in new[]{double.NaN,101.5,101.25,103.5}){
                id.NoFace();
                foreach(double t in new[]{100,100.75,101.5,broken})id.Frame(b,p.Vector,.75,null,t);
                if(id.During(p,103.5,5).Covers(TimedSymbol('a',3,4)))throw new Exception("Kopuk iz");
                foreach(double t in new[]{104.25,105,105.75})id.Frame(b,p.Vector,.75,null,t);
                var recent=id.During(p,106,5);
                if(recent.Covers(TimedSymbol('a',4,4.5))&&!recent.Covers(TimedSymbol('a',1,1.2))&&
                    !id.During(p,108,5).Covers(TimedSymbol('a',4,4.5))&&!id.During(p,double.NaN,1).Whole&&
                    !id.During(new Person(),106,1).Whole)recovered++;
            }
            Check(recovered==4,"Eksik, yinelenen, geriye giden veya kopan kimlik saatinden sonra yalnızca yeni iz kanıt oluyor");
            foreach(double first in new[]{-3,-1.5,.10}){
                id.NoFace();double at=200+40*calls;
                for(double t=first;t<=1.75;t+=.75){At(b,at+t);id.Frame(b,p.Vector,.75,null,at+t);}
                At(b,at+1.75);b.VisiblePerson=id.Current;b.PersonSeen=true;
                var item=scene.Begin(b,"deney",soundEnd:at,overlap:id.During(p,at,2));
                id.NoFace();b.VisiblePerson=null;scene.Nonverbal(b,item,code);calls++;
            }
            Check(b.Sounds.Single().Heard==3&&p.SoundLinks.Single().Pairings==1&&Near(p.SoundLinks.Single().Updated,201.75),
                "Üç sözcük dışı ses öğreniliyor, yalnız bütünüyle aynı kişi izine denk gelen kesit bağ kuruyor");
        }
    }
}
