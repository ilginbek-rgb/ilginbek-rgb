using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace Tunek
{
    public static partial class Checks
    {
        static short[] Pcm(string path)
        {
            // All fixtures are 16 kHz, mono, signed PCM.
            using(var file=new BinaryReader(File.OpenRead(path))){
                if(file.ReadUInt32()!=0x46464952)throw new IOException("RIFF");
                file.ReadUInt32();if(file.ReadUInt32()!=0x45564157)throw new IOException("WAVE");
                bool format=false;
                while(file.BaseStream.Position+8<=file.BaseStream.Length){
                    uint chunk=file.ReadUInt32();int bytes=file.ReadInt32();long next=file.BaseStream.Position+bytes+(bytes&1);
                    if(chunk==0x20746d66){format=file.ReadUInt16()==1&&file.ReadUInt16()==1&&file.ReadUInt32()==16000;
                        file.ReadUInt32();file.ReadUInt16();format&=file.ReadUInt16()==16;}
                    if(chunk==0x61746164&&format){
                        var raw=file.ReadBytes(bytes);var samples=new short[raw.Length/2];Buffer.BlockCopy(raw,0,samples,0,raw.Length);return samples;
                    }
                    file.BaseStream.Position=next;
                }
                throw new IOException("16 kHz mono PCM örneği bekleniyor.");
            }
        }
        static List<HeardWord> FromMicrophone(TurkishDecoder decoder,Bird s,string file)
        {
            var audio=Pcm(file);var list=new List<HeardWord>();var segmenter=new Hearing();var frame=new short[640];
            Action<short[]> receive=clip=>list.AddRange(decoder.Decode(clip,s.Id));
            for(int i=0;i<audio.Length;i+=640){int n=Math.Min(640,audio.Length-i);Array.Copy(audio,i,frame,0,n);segmenter.Segment(frame,n,receive);}
            Array.Clear(frame,0,frame.Length);for(int i=0;i<9;i++)segmenter.Segment(frame,640,receive);
            segmenter.Dispose();return list;
        }
        static void Expose(Bird bird,List<HeardWord> words,Place? bowl,bool before)
        {
            bird.Time+=38;bird.Action=Act.Bakiniyor;
            var scene=bird.Attention.Language;
            Action fill=delegate{
                if(bowl==Place.Yemlik){bird.Bowl[0]=4;Life.Fill(bird,Food.Pelet);}
                if(bowl==Place.Suluk){bird.WaterBowl=4;Life.FillWater(bird);}
            };
            if(before)fill();
            var episode=scene.Begin(bird,"deneme");scene.Recognized(bird,episode,words);
            if(!before){bird.Time+=2;fill();}
            bird.Time+=7;bird.Attention.Tick(bird);
        }
        static int ProbeWords(Bird bird,string key,Place place)
        {
            int matched=0;var random=new Random(3991);
            bird.Energy=140;bird.Water=28;bird.Crop=new double[3];bird.Time+=100;
            for(int i=0;i<128;i++){
                bird.Action=Act.Bakiniyor;bird.Seed=random.Next();
                foreach(var e in bird.Mind.Language.Entries)e.Voice.LastAttempt=-1000;
                bird.LastPractice=-1000;bird.Attention.Language.Mark(bird,place==Place.Suluk?Surrounding.Water:Surrounding.Food);
                var choice=Acoustics.Rehearse(bird);
                if(choice!=null&&bird.Mind.Language.Entries.Any(w=>w.Key==key&&w.Voice==choice))matched++;
                bird.Time+=20;
            }
            return matched;
        }
        static void AutonomousSpeech(Bird bird,string word)
        {
            int appropriate=0,urgentDrinks=0;
            var seeds=new Random(759);
            for(int i=0;i<64;i++){int seed=seeds.Next();foreach(bool urgent in new[]{false,true}){
                bird.Time+=110;bird.Action=Act.Bakiniyor;bird.Station=bird.Target=Place.Tunek;
                bird.Duration=1;bird.Elapsed=0;bird.Fraction=0;bird.Seed=seed;
                bird.Mind.Acting=false;bird.Mind.Intention=Intent.Look;bird.Mind.Recurrent=new double[8];
                bird.Fatigue=.12;bird.Social=.10;bird.ExploreNeed=.15;bird.Stress=.10;
                bird.Energy=125;bird.Water=urgent?3:26;bird.WaterBowl=20;bird.GutWater=0;
                bird.Attention.Language.Mark(bird,Surrounding.Water);
                bird.LastPractice=bird.Time-220;
                foreach(var e in bird.Mind.Language.Entries)e.Voice.LastAttempt=-1000;
                Life.Advance(bird,1);
                if(urgent&&bird.Mind.Intention==Intent.Drink)urgentDrinks++;
                if(!urgent&&bird.Action==Act.Sesleniyor&&bird.Mind.Language.Entries.Any(e=>e.Key==word&&e.Voice==Acoustics.CurrentVoice(bird)))appropriate++;
            }}
            Console.WriteLine("    Davranış motoru: sakin 64 karşılaşmada uygun kelime "+appropriate+", çok susadığı 64 karşılaşmada önce içme "+urgentDrinks);
            Check(appropriate>20&&urgentDrinks>54,"Kendiliğinden karar sözü sese dönüştürüyor, acil susuzlukta suya gitmeyi seçiyor");
        }
        static void GroundedRequests(HeardWord token)
        {
            var bird=Fresh();var scene=bird.Attention.Language;var mem=bird.Mind.Language;
            var utterance=new List<HeardWord>{token};
            for(int i=0;i<5;i++)Expose(bird,utterance,null,false);
            var word=mem.Entries.Single();
            var owner=new Person{Owner=true};bird.People.Add(owner);Life.ObservePerson(bird,true,owner);
            bird.Action=Act.Bakiniyor;
            for(int i=0;i<8;i++){
                bird.Time+=30;bird.WaterBowl=2;scene.Said(bird,word.Voice);bird.Time+=2;Life.FillWater(bird);
            }
            bird.Time+=30;bird.WaterBowl=0;bird.Water=3;bird.GutWater=0;
            var quiet=new double[LanguageMemory.Dimensions];
            double request=word.Use(bird,quiet,mem);double old=word.Bids;
            scene.Said(bird,word.Voice);Life.ObservePerson(bird,false,null);Life.FillWater(bird);
            Check(request>.65&&word.Use(bird,quiet,mem)==0&&word.Bids==old,"Kendi kelimesinden sonra su gelmesini öğreniyor, kişi ayrılınca yarım deneme kapanıyor");
            Life.ObservePerson(bird,true,owner);bird.Muted=true;scene.Said(bird,word.Voice);bird.WaterBowl=1;Life.FillWater(bird);
            Check(word.Bids==old,"Sessize alınmış sözcük bir isteğin sonucunu öğretmiyor");
            bird.Muted=false;bird.Action=Act.Bakiniyor;bird.WaterBowl=0;
            for(int i=0;i<22;i++){bird.Time+=30;scene.Said(bird,word.Voice);bird.Time+=8;scene.Tick(bird);}
            Check(word.Use(bird,quiet,mem)<request*.35,"Karşılıksız seslenmeler aynı kelimeyle isteme eğilimini azaltıyor");
        }
        static void CameraVocabulary(string dir,HeardWord token)
        {
            var bird=Fresh();var scene=bird.Attention.Language;
            RoomItem[] real,close;
            using(var detector=new BirdDetector(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets"),false))
            using(var image=new System.Drawing.Bitmap(Path.Combine(dir,"fincan.jpg")))
            using(var crop=new System.Drawing.Bitmap(Path.Combine(dir,"fincan-yakin.jpg"))){
                real=RoomItem.Locate(detector,image);close=RoomItem.Locate(detector,crop);
                foreach(var source in new[]{image,crop})using(var sized=new System.Drawing.Bitmap(source,496,source.Height*496/source.Width)){
                    var now=DateTime.UtcNow;
                    var field=new Retina().Read(sized,RetinalAim.Centre,now,1);
                    var f=new SpatialRetina(EyeSample(23),now).Observe(field,null,null,null);
                    var perceived=EyeRoom.From(f);
                    using(var rectified=perceived.Field.ForObjects()){
                        var seen=RoomItem.Locate(detector,rectified,perceived);
                        Check(seen.Any(o=>o.Class==41&&o.Attributes!=null)&&seen.All(o=>o.Class!=39),
                            "Eğik göz girdisinden fincanın sınıfı ve görünümü seçiliyor · "+(source==image?"geniş":"yakın"));
                    }
                }
            }
            Console.WriteLine("    Fincan fotoğrafında nesne sınıfları: "+String.Join(",",real.Select(r=>r.Class))+" / "+String.Join(",",close.Select(r=>r.Class)));
            Check(real.Any(o=>o.Class==41)&&real.Any(o=>o.Class==60)&&close.Any(o=>o.Class==41)&&close.All(o=>o.Class!=60),"Yerel kamera modeli aynı fincanı geniş ve yakın kadrajlarda buluyor");
            var sounds=new List<HeardWord>{token};
            for(int i=0;i<24;i++){
                var view=i<6||i%3==0?real:close;
                bird.Time+=55;CameraView(bird,view);bird.Time+=1;CameraView(bird,view);
                var turn=scene.Begin(bird,"nesne");scene.Recognized(bird,turn,sounds);
                if(i==5)Check(scene.NamedObject(bird.Time)==null,"Masa ve fincan her seferinde birlikteyken Jako ikisine birden kesin bir ad yüklemiyor");
                bird.Time+=7;scene.Tick(bird);CameraView(bird,new RoomItem[0]);
            }
            bird.Time+=40;CameraView(bird,real);bird.Time++;CameraView(bird,real);
            var test=scene.Begin(bird,"ses");scene.Recognized(bird,test,sounds);
            var named=scene.NamedObject(bird.Time);
            Check(named!=null&&named.Class==41,"Duyulmuş kelimeyi izinli kamerada tekrar görünen nesneyle eşleyip konumuna yöneliyor");
            if(named!=null){
                var gaze=new GazeMotion();var turns=new double[2];bird.Action=Act.Bakiniyor;bird.PersonSeen=false;
                for(int side=0;side<2;side++){
                    bird.Fraction=.1+side*.8;
                    CameraView(bird,new[]{new RoomItem{Class=named.Class,X=side==0?-.8:.8,Y=named.Y}});
                    for(int frame=0;frame<16;frame++){
                        var pose=new BirdMotion();gaze.Update(bird,pose,bird.Time+bird.Fraction+frame*.05);turns[side]=pose.HeadTurn;
                    }
                }
                Check(turns[1]-turns[0]>25,"Öğrenilen nesne yer değiştirince baş dönüşü yeni konumu izliyor");
            }
            bird.Time+=2;bird.Fraction=0;CameraView(bird,new RoomItem[0]);Check(scene.NamedObject(bird.Time)==null,"Nesne gözden kaybolunca hatırlanan sözcük sahte bir görüntü üretmiyor");
        }
        static void DecodedWordDurations(TurkishDecoder decoder,string root){
            int measured=0,shortWords=0;
            foreach(var file in Directory.GetFiles(root,"*.wav")){
                var samples=Pcm(file);
                var words=decoder.Decode(samples,"süre");
                for(int i=0;i<words.Count;i++){
                    var word=words[i];
                    int first=Math.Max(0,(int)Math.Round(word.Start*Acoustics.Rate)-256);
                    int end=Math.Min(samples.Length,(int)Math.Round(word.End*Acoustics.Rate)+352);
                    if(i>0)first=Math.Max(first,(int)Math.Round(words[i-1].End*Acoustics.Rate));
                    if(i+1<words.Count)end=Math.Min(end,(int)Math.Round(words[i+1].Start*Acoustics.Rate));
                    // A word below the decoder's confidence threshold can
                    // shorten the usable interval further. The envelope and
                    // spectrum must still describe the same measured duration.
                    int spectra=word.Features.Length/Acoustics.Stride,envelopes=word.Envelope.Length/WordVoice.Width;
                    int least=Math.Max(Acoustics.MinimumWordSamples,Math.Max(320*spectra,(envelopes-1)*160+1));
                    int most=Math.Min(end-first,Math.Min(320*(spectra+1)-1,envelopes*160));
                    if(least>most)
                        throw new Exception("Çözümlenen sözcük ölçülen ses aralığının dışına taştı");
                    measured++;if(most<9*Acoustics.Hop)shortWords++;
                }
            }
            Check(measured>0,"Konuşma kayıtlarında "+measured+" sözcüğün ölçülmüş süresi korunuyor, "+shortWords+" tanesi 180 ms altında");
        }
        static void WordTemplateMargins(){
            const int start=6000,end=10000;
            int paths=0;
            foreach(int leftGap in new[]{-80,0,96,800})foreach(int rightGap in new[]{-128,0,112,800})
            foreach(bool partial in new[]{false,true}){
                int previousEnd=start-leftGap,nextStart=end+rightGap;
                var rows=new[]{
                    new TurkishDecoder.Row{start=0,end=previousEnd*SampleTime,word="önce",conf=.4},
                    new TurkishDecoder.Row{start=partial?(double?)null:start*SampleTime,end=end*SampleTime,word="orta",conf=.95},
                    new TurkishDecoder.Row{start=nextStart*SampleTime,end=1,word="sonra",conf=.4}};
                int lo=Math.Max(partial?0:start-256,previousEnd),hi=Math.Min(end+352,nextStart);
                var audio=new short[16000];
                for(int i=0;i<audio.Length;i++){
                    double f=i<lo?820:i>=hi?570:180+60.0*i/audio.Length;
                    audio[i]=(short)(9000*Math.Sin(2*Math.PI*f*i/16000));
                }
                var words=new List<HeardWord>();var names=new List<string>();
                TurkishDecoder.ExtractWords(rows,audio,"a",words,names);
                var expected=audio.Skip(lo).Take(hi-lo).ToArray();var features=Acoustics.EncodeWord(expected);
                if(words.Count!=1||features==null||!words[0].Features.SequenceEqual(features)||
                    !words[0].Envelope.SequenceEqual(WordVoice.Encode(expected,features))||
                    !names.SequenceEqual(new[]{"orta"})||partial!=Double.IsNaN(words[0].Start))
                    throw new Exception("Komşu sözcüğün dalga biçimi ses belleğine karıştı · "+leftGap+" / "+rightGap+" / "+partial);
                paths++;
            }
            Check(paths==32,"32 kesitte sözcüğün frekansları ve ses zarfı, sınırdaki komşuların ölçülmüş seslerini içermiyor");
        }
        static void WordOverlappingMargins(){
            const int start=6000,end=10000;
            int paths=0,errors=0;
            foreach(int leftGap in new[]{-128,0,96,800})foreach(int rightGap in new[]{-112,0,112,800})
            foreach(bool unknownLeft in new[]{false,true})foreach(bool unknownRight in new[]{false,true}){
                // A short or missing row in between cannot clear the time
                // already claimed by a longer, low-confidence detection.
                var rows=new[]{
                    new TurkishDecoder.Row{start=0,end=(start-leftGap)*SampleTime,word="önce",conf=.4},
                    unknownLeft?null:new TurkishDecoder.Row{start=.20,end=.30,word="ara",conf=.4},
                    new TurkishDecoder.Row{start=start*SampleTime,end=end*SampleTime,word="orta",conf=.95},
                    unknownRight?null:new TurkishDecoder.Row{start=.70,end=.75,word="ara",conf=.4},
                    new TurkishDecoder.Row{start=(end+rightGap)*SampleTime,end=1,word="sonra",conf=.4}};
                int lo=start-Math.Min(leftGap,unknownLeft?0:256),hi=end+Math.Min(rightGap,unknownRight?0:352);
                var pcm=new short[16000];
                for(int i=0;i<pcm.Length;i++)pcm[i]=TimingSample(i,i<lo||i>=hi?15000:1400);
                var words=new List<HeardWord>();var names=new List<string>();
                TurkishDecoder.ExtractWords(rows,pcm,"a",words,names);
                var clean=pcm.Skip(lo).Take(hi-lo).ToArray();var features=Acoustics.EncodeWord(clean);
                if(words.Count!=1||!names.SequenceEqual(new[]{"orta"})||!words[0].Features.SequenceEqual(features)||
                    !words[0].Envelope.SequenceEqual(WordVoice.Encode(clean,features)))errors++;
                paths++;
            }
            if(errors!=0)throw new Exception("İç içe ses aralıkları ayrışmadı · "+errors+" / "+paths);
            Check(paths==64,"64 kesitte iç içe veya eksik satırlar başka bir sözcüğün sesini tayfa ya da ses zarfına taşımıyor");
            paths=errors=0;
            foreach(int side in new[]{1,2,3})foreach(int bias in new[]{-8000,0,8000})
            foreach(bool heard in new[]{false,true})foreach(bool partial in new[]{false,true}){
                int lo=start+((side&1)!=0?320:0),hi=end-((side&2)!=0?320:0);
                var rows=new[]{
                    new TurkishDecoder.Row{start=0,end=lo*SampleTime,word="önce",conf=.4},
                    new TurkishDecoder.Row{start=.20,end=.30,word="ara",conf=.4},
                    new TurkishDecoder.Row{start=partial?(double?)null:start*SampleTime,end=end*SampleTime,word="orta",conf=.95},
                    new TurkishDecoder.Row{start=.70,end=.75,word="ara",conf=.4},
                    new TurkishDecoder.Row{start=hi*SampleTime,end=1,word="sonra",conf=.4}};
                var pcm=new short[16000];
                for(int i=start;i<end;i++)
                    pcm[i]=(short)(bias+TimingSample(i,i<lo||i>=hi?15000:heard?1400:0));
                var words=new List<HeardWord>();var names=new List<string>();
                TurkishDecoder.ExtractWords(rows,pcm,"a",words,names);
                if(words.Count!=(heard?1:0)||names.Count!=words.Count||heard&&partial!=double.IsNaN(words[0].Start))errors++;
                paths++;
            }
            if(errors!=0)throw new Exception("Yalnız ortak seste duyuldu · "+errors+" / "+paths);
            Check(paths==36,"36 kesitte yalnızca komşuların ses verdiği bir sözcük öğrenilmiyor, kendi sesi olan korunuyor");
        }
        static void WordCoreEvidence(){
            int cases=0;
            foreach(int bias in new[]{-14000,0,14000})
            foreach(int amplitude in new[]{0,48,1400})
            foreach(int shoulder in new[]{1,2,3})
            foreach(bool overlap in new[]{false,true}){
                // The bordering word occupies the beginning of the nominal
                // interval in the overlap case. Its confidence is immaterial.
                const int start=2200,end=3800;
                int left=overlap?start+180:start-700;
                int first=Math.Max(left,start);
                var rows=new[]{
                    new TurkishDecoder.Row{start=0,end=left*SampleTime,word="önce",conf=.4},
                    new TurkishDecoder.Row{start=start*SampleTime,end=end*SampleTime,word="orta",conf=.96}};
                var pcm=new short[6300];
                for(int i=0;i<pcm.Length;i++){
                    int level=i<first?((shoulder&1)!=0?10500:0):
                        i>=end?((shoulder&2)!=0?10500:0):amplitude;
                    pcm[i]=(short)(bias+level*Math.Sin(i*.13));
                }
                var words=new List<HeardWord>();var names=new List<string>();
                TurkishDecoder.ExtractWords(rows,pcm,"kesit",words,names);
                int expected=amplitude>48?1:0;
                if(words.Count!=expected||names.Count!=expected)
                    throw new Exception("Sözcük için ayrılan sürenin dışındaki ses, belleğe kanıt oldu · "+bias+" / "+amplitude+" / "+shoulder+" / "+overlap);
                cases++;
            }
            Check(cases==54,"54 ses kesitinde sözcük belleği kendi aralığındaki işitilebilir değişime dayanıyor");
        }
        static void WordTailEvidence(){
            int paths=0;
            foreach(int length in new[]{1200,1664,1759,1903})foreach(int bias in new[]{-8000,0,8000})
            foreach(int sound in new[]{0,48,14000})foreach(int start in new[]{0,480}){
                int end=start+length,frames=length/Acoustics.Hop;
                int tail=start+frames*Acoustics.Hop;
                var rows=new[]{
                    new TurkishDecoder.Row{start=0,end=start*SampleTime,word="önce",conf=.4},
                    new TurkishDecoder.Row{start=start*SampleTime,end=end*SampleTime,word="son",conf=.95},
                    new TurkishDecoder.Row{start=end*SampleTime,end=(end+400)*SampleTime,word="sonra",conf=.4}};
                var pcm=new short[end+400];
                for(int i=0;i<pcm.Length;i++){
                    int amplitude=i<start||i>=end?14000:i<tail?0:sound;
                    pcm[i]=(short)(bias+((i%8)<4?amplitude:-amplitude));
                }
                var words=new List<HeardWord>();var names=new List<string>();
                TurkishDecoder.ExtractWords(rows,pcm,"kesit",words,names);
                bool audible=sound==14000;
                if(words.Count!=(audible?1:0)||names.Count!=words.Count)
                    throw new Exception("Sözcüğün son eksik ses aralığı işitilebilirliği değiştirdi · "+length+" / "+sound);
                if(audible){
                    var word=words[0];int stride=Acoustics.Stride;
                    if(word.Features.Length!=frames*stride||word.Features.Where((value,i)=>i%stride<2).Any(value=>value!=0)||
                        !word.Envelope.Skip(2*frames*WordVoice.Width).Where((value,i)=>i%WordVoice.Width!=0).Any(value=>value>0)||
                        word.Envelope.Where((value,i)=>i%WordVoice.Width==0).Any(value=>value!=0))
                        throw new Exception("Son aralığın tayfı veya ölçülmemiş perdesi yanlış");
                    var wav=Acoustics.Render(new Motif{Number=-9,Template=word.Features,Envelope=word.Envelope,Skill=1});
                    int samples=(wav.Length-44)/2;
                    if(wav.Skip(44).Take(2*(samples/6)).Any(value=>value!=0)||
                        !wav.Skip(44+2*(samples*2/3)).Any(value=>value!=0))
                        throw new Exception("Son ses kısa sözcüğün üretiminde kayboldu veya başa taşındı");
                }
                paths++;
            }
            Check(paths==72,"72 sözcük kesitinde son eksik aralıktaki işitilebilir ses kendi tayfıyla korunuyor, sessiz kısma perde ya da komşu ses yazılmıyor");
            foreach(int offset in new[]{0,17,63})foreach(int sign in new[]{-1,1}){
                var clip=new short[1664];clip[1600+offset]=(short)(sign*20000);
                if(!Acoustics.HasWordSignal(clip,0,clip.Length)||Acoustics.EncodeWord(clip)!=null)
                    throw new Exception("Tek örnek tüm eksik zaman aralığı boyunca ses varmış gibi sayıldı");
            }
            Check(true,"Altı kısa darbede son aralığın katkısı gerçek süresiyle sınırlı kalıyor");
        }
        static void QuietWordEndings(){
            int paths=0;
            foreach(int frames in new[]{4,8})foreach(int level in new[]{272,299,384})
            foreach(int tail in new[]{1,159,319,320,321})foreach(int bias in new[]{-12000,0,12000}){
                int core=frames*Acoustics.Hop;
                var pcm=new short[core+tail];
                for(int i=0;i<pcm.Length;i++)pcm[i]=(short)(bias+(i>=core?0:i%8<4?level:-level));
                var rows=new[]{new TurkishDecoder.Row{start=0,end=core*SampleTime,word="ses",conf=.95}};
                var words=new List<HeardWord>();var names=new List<string>();
                TurkishDecoder.ExtractWords(rows,pcm,"kesit",words,names);
                bool audible=level*(double)core/(32768*pcm.Length)>=.008;
                if(!Acoustics.HasWordSignal(pcm,0,core)||(Acoustics.EncodeWord(pcm)!=null)!=audible||
                    words.Count!=(audible?1:0)||names.Count!=words.Count)
                    throw new Exception("Sessiz sonun süresi sözcüğün işitsel kanıtına yansımadı · "+frames+" / "+level+" / "+tail);
                paths++;
            }
            Check(paths==90,"90 sınır kaydında sözcüğün sessiz sonu ölçüldüğü süreyle hesaba giriyor, ses belleği ve çözümlenen sözcük aynı kanıtı kullanıyor");
        }
        static void WordChecks(string[] args)
        {
            WordTemplateMargins();
            WordOverlappingMargins();
            WordCoreEvidence();
            WordTailEvidence();
            QuietWordEndings();
            var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Language;
            string root=Path.Combine(args[0],"konusma");
            AcousticAlignmentChecks(root,Path.Combine(args[0],"isitme-hizasi"));
            string plate=TurkishDecoder.Key(bird.Id,"tabak"),science=TurkishDecoder.Key(bird.Id,"bilim");
            using(var decoder=new TurkishDecoder()){
                DecodedWordDurations(decoder,root);
                var plates=new[]{FromMicrophone(decoder,bird,Path.Combine(root,"14695532108843169021.wav")),
                    FromMicrophone(decoder,bird,Path.Combine(root,"380873332198206097.wav"))};
                var sciences=new[]{FromMicrophone(decoder,bird,Path.Combine(root,"11680815142281915887.wav")),
                    FromMicrophone(decoder,bird,Path.Combine(root,"12851978157302391969.wav"))};
                Check(plates.All(p=>p.Any(w=>w.Key==plate))&&sciences.All(p=>p.Any(w=>w.Key==science)),
                    "Dört insan kaydında iki Türkçe sözcük mikrofon bölümleyicisi ve yerel tanıyıcıdan geçerek eşleşiyor");
                Check(plates.Concat(sciences).SelectMany(x=>x).All(w=>w.Start>=0&&w.End>w.Start),
                    "Dört açık test kaydındaki sözcüklerin kesit içi zamanları çözümleyiciden geliyor");
                PartnerIntervalChecks();
                Check(plates[0].First(w=>w.Key==plate).Features.Length<Acoustics.Stride*60,
                    "Cümlenin içindeki kelimenin kendi akustik kesiti çıkarılıyor");
                Check(decoder.Decode(new short[16000],bird.Id).Count==0,"Sessiz bir saniye kelime üretmiyor");
                var a=plates[0].First(w=>w.Key==plate);var b=sciences[0].First(w=>w.Key==science);
                WordTiming(args[0],a,b);
                SocialSoundTiming(Path.Combine(args[0],"kisi-ses-zamani"),a);
                IntakeTransfer(new[]{a,b},new[]{plates[1].First(w=>w.Key==plate),sciences[1].First(w=>w.Key==science)});
                GroundedRequests(a);CameraVocabulary(root,a);
                var shared=plates[0].First(w=>w.Key!=a.Key&&w.Key!=b.Key);
                var one=new List<HeardWord>{a,a,shared};var two=new List<HeardWord>{b,shared};
                Expose(bird,one,Place.Yemlik,false);
                Check(memory.Entries.Single(w=>w.Key==plate).Voice.Heard==1&&Acoustics.Rehearse(bird)==null,
                    "Bir cümlede yinelenen kelime tek deneyim sayılıyor, ilk duyum konuşmayı başlatmıyor");
                for(int i=0;i<12;i++){
                    Expose(bird,one,Place.Yemlik,i%2==0);Expose(bird,two,Place.Suluk,i%2==1);
                }
                var waterCue=new[]{0.0,1.0,0.0,0.0,0.0};
                Check(memory.Entries.Single(w=>w.Key==science).Fit(waterCue,memory)>.30&&memory.Entries.Single(w=>w.Key==shared.Key).Fit(waterCue,memory)<.04,
                    "Birlikte duyulan ortak kelime iki olay arasında ayrım yapmıyor, seçici kelime yapıyor");
                int food=ProbeWords(bird,plate,Place.Yemlik),water=ProbeWords(bird,plate,Place.Suluk);
                Console.WriteLine("    Aynı 128 söz seçiminde tabak, yem / su: "+food+" / "+water);
                Check(food>water+70,"Aynı kelime deneyimle öğrendiği durumda daha sık seçiliyor");
                AutonomousSpeech(bird,science);
                bird.Time+=100;bird.Action=Act.Bakiniyor;
                var hearing=scene.Begin(bird,"oturum");scene.Recognized(bird,hearing,new List<HeardWord>{b});
                Check(bird.Attention.ExpectedBowl(bird.Time)==Place.Suluk,"Önceden eşlenmemiş bilim sözcüğü yalnız duyulunca öğrenilmiş su beklentisini uyandırıyor");
                scene.Discard(hearing);
                for(int i=0;i<40;i++){Expose(bird,one,Place.Suluk,false);Expose(bird,two,Place.Yemlik,true);}
                Check(memory.Entries.Single(w=>w.Key==plate).Fit(waterCue,memory)>.30&&memory.Entries.Single(w=>w.Key==science).Fit(waterCue,memory)<.08,
                    "Kelime ve olay eşleşmeleri tersine çevrilince önceki öğrenme güncelleniyor");
                var pending=scene.Begin(bird,"oturum");scene.Recognized(bird,pending,one);int old=memory.Entries.Single(w=>w.Key==plate).Voice.Heard;
                Life.AdvanceAway(bird,60);
                Check(memory.Entries.Single(w=>w.Key==plate).Voice.Heard==old&&!scene.Contains(pending),"Kapanış bekleyen duyumu temizliyor, yoklukta yeni kelime öğrenilmiyor");
                bird.Action=Act.Uyuyor;Check(scene.Begin(bird,"gece")==null,"Uyku sırasında kelime öğrenme kapalı");
                bird.Action=Act.Bakiniyor;bird.Time+=100;
                var store=new Store(Path.Combine(args[0],"dil-kaydi"));store.Save(bird);var restored=Store.Read(store.FileName);
                Check(restored.Mind.Language.Entries.Count==memory.Entries.Count&&restored.Mind.Language.Entries.First().Voice.Envelope.SequenceEqual(memory.Entries.First().Voice.Envelope)
                    &&!File.ReadAllText(store.FileName).Contains(">tabak<"),"Kelime bağı ve söyleniş özellikleri tekrar açılıyor, sözcük metni kayda yazılmıyor");
                var voice=memory.Entries.First().Voice;voice.Skill=.8;var wave=Acoustics.Render(voice);
                Check(wave.Length>4000&&wave.Skip(44).Distinct().Count()>60,"Öğrenilen kelimenin spektral zarfından duyulabilir bir taklit sentezleniyor");
                int opt=Array.IndexOf(args,"--speech-samples");
                if(opt>=0)NaturalSentences(decoder,args[opt+1],args[0]);
            }
        }
        static void NaturalSentences(TurkishDecoder decoder,string dir,string resultDir)
        {
            var bird=Fresh();var mem=bird.Mind.Language;var sentences=new List<HeardWord>[6];
            string water=TurkishDecoder.Key(bird.Id,"su"),food=TurkishDecoder.Key(bird.Id,"yemek");
            for(int i=0;i<6;i++)sentences[i]=FromMicrophone(decoder,bird,Path.Combine(dir,(i<3?"su":"yem")+(i%3+1)+".pcm.wav"));
            int hits=0;for(int i=0;i<6;i++)if(sentences[i].Any(w=>w.Key==(i<3?water:food)))hits++;
            Console.WriteLine("    Altı farklı konuşma cümlesinde hedef sözcük: "+hits+"/6");
            Check(hits>=5,"Farklı Türkçe cümlelerde tekrarlanan su ve yemek sözcükleri bulunuyor");
            for(int i=0;i<12;i++){
                Expose(bird,sentences[i%3],Place.Suluk,i%2==0);Expose(bird,sentences[3+i%3],Place.Yemlik,i%2==1);
            }
            int nearWater=ProbeWords(bird,water,Place.Suluk),nearFood=ProbeWords(bird,water,Place.Yemlik);
            Console.WriteLine("    Farklı cümlelerden öğrenilen su, su / yem bağlamında: "+nearWater+" / "+nearFood);
            Check(nearWater>nearFood+45,"Cümlelerden özümsenen sözcük konuşma seçimine ulaşıyor");
            foreach(string k in new[]{water,food}){
                var voice=mem.Entries.Single(w=>w.Key==k).Voice;
                for(int i=0;i<16;i++){bird.Time+=180;Acoustics.Practice(bird,voice);}
                string path=Path.Combine(resultDir,k==water?"ogrenilen-su.wav":"ogrenilen-yemek.wav");File.WriteAllBytes(path,Acoustics.Render(voice));
            }
        }
    }
}
