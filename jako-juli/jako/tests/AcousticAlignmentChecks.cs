using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static byte[] ThreeIntervals(int[] lengths,int offset,bool reversed=false){
            var code=new byte[lengths.Sum()*Acoustics.Stride];int frame=0;
            for(int part=0;part<3;part++){
                int sound=reversed?2-part:part;
                for(int i=0;i<lengths[part];i++,frame++){
                    int p=frame*Acoustics.Stride;
                    code[p]=(byte)(sound==0?70:sound==1?0:115);
                    code[p+1]=(byte)(70+45*sound+offset);
                    for(int k=2;k<Acoustics.Stride;k++)
                        code[p+k]=(byte)((sound==0?55:sound==1?135:185)+(k%2==0?10:-10)+offset);
                }
            }
            return code;
        }
        static void AcousticAlignmentChecks(string root,string dir){
            PitchSamplingPhase();
            OddPitchPeriods();
            ShortAcousticCycles();
            AlternatingPitchChecks();
            HigherHarmonicChecks();
            PitchReturnEvidence();
            IsolatedAcousticPeaks();
            ExperiencedPitch(Path.Combine(dir,"perde"));
            PitchEvidenceChecks(Path.Combine(dir,"perde-beklentisi"));
            HarmonicBoundaryChecks();
            LearnedPulseIntervals();
            VocalPulseChecks();
            VocalLevelChecks();
            LearnedVocalSpectrum();
            VocalJawTiming();
            ShortSpectralEvents();
            AcousticMotorIntervals();
            UnmeasuredVocalFeatures();
            WordSilenceChecks();
            FractionalRecognitionChecks();
            SilentAcousticEvidence();
            NewlyAudibleIntervals();
            FirstAcousticMeasurements(Path.Combine(dir,"ilk-duyum"));
            UnresolvedSoundChecks();
            ShortWordDuration(Path.Combine(dir,"kisa-soz"));
            MotifPauseChecks();
            PitchLevelOffset();
            SpectralLevelOffset();
            AcousticEndingChecks(Path.Combine(dir,"son-aralik"));
            LongSoundMemory(Path.Combine(dir,"uzun-ses"));
            int[] originalTime={10,8,12};
            var original=ThreeIntervals(originalTime,0);var changed=ThreeIntervals(new[]{18,9,3},8);
            var even=ThreeIntervals(originalTime,8);var held=ThreeIntervals(new[]{5,6,19},8);
            var backwards=ThreeIntervals(originalTime,8,true);
            var water=Fresh();var food=Fresh();var unpaired=Fresh();
            foreach(var bird in new[]{water,food,unpaired}){
                var motif=Acoustics.Hear(bird,original,"ilk");
                for(int i=0;i<12;i++){
                    bird.Time+=40;bird.WaterBowl=2;bird.Bowl=new double[3];
                    if(bird==unpaired){Life.FillWater(bird);bird.Time+=2;}
                    Acoustics.Hear(bird,changed,"oda");bird.Time+=2;
                    if(bird==water)Life.FillWater(bird);
                    if(bird==food)Life.Fill(bird,Food.Pelet);
                }
                Check(bird.Sounds.Count==1&&motif.Heard==13,"Bir bölümü uzayan ses tekrarlarında tek iz korunuyor · "+motif.Heard);
                double transfer=Acoustics.Distance(motif.Template,held),reverse=Acoustics.Distance(motif.Template,backwards);
                if(bird==water)Console.WriteLine("    Yeni süre dağılımına uzaklık {0:F4}, ters sıraya {1:F4}, su beklentisi {2:F3}",transfer,reverse,motif.WaterExpectation);
                bird.Time+=40;var same=Acoustics.Hear(bird,held,"yeni");var predicted=bird.Attention.ExpectedBowl(bird.Time);
                Place? expected=bird==water?Place.Suluk:bird==food?(Place?)Place.Yemlik:null;
                Check(same==motif&&transfer<.05&&predicted==expected,"Yeni süre dağılımında öğrenilmiş sonuç deneyimle eşleşiyor · "+expected);
                bird.Time+=40;var different=Acoustics.Hear(bird,backwards,"ters");
                Check(different!=motif&&reverse>.116&&!bird.Attention.ExpectedBowl(bird.Time).HasValue,
                    "Aynı ses parçalarının ters sırası eski kap beklentisini taşımıyor");
            }
            var stretched=Fresh();var regular=Fresh();
            var a=Acoustics.Hear(stretched,original,"a");var b=Acoustics.Hear(regular,original,"b");
            for(int i=0;i<12;i++){
                stretched.Time+=40;regular.Time+=40;
                Acoustics.Hear(stretched,changed,"a");Acoustics.Hear(regular,even,"b");
            }
            Check(a.Template.SequenceEqual(b.Template)&&a.TemplateResidual.SequenceEqual(b.TemplateResidual)&&!a.Template.SequenceEqual(original),
                "Tek sunumda bir parçanın uzaması komşu sesin ağırlıklarını değiştirmiyor ve gerçek özellik farkı öğreniliyor");
            var full=Fresh();full.Time=3600;
            for(int i=1;i<=64;i++)full.Sounds.Add(new Motif{Number=i,Heard=3,Sessions=1,Last=10,Template=(byte[])backwards.Clone()});
            var emerging=Acoustics.Hear(full,original,"oda");full.Time+=8;
            bool temporary=emerging.Number==0&&Acoustics.Hear(full,changed,"oda")==emerging&&full.Sounds.Count==64;
            full.Time+=8;Acoustics.Hear(full,changed,"oda");full.Time+=40;
            Check(temporary&&emerging.Number==65&&emerging.TemplateResidual!=null&&Acoustics.Hear(full,held,"oda")==emerging&&full.Sounds.Count==64,
                "64 seslik dolu bellekte yeni adayın hizalanan özellikleri kalıcı belleğe taşınıyor");
            WeakFeatures(dir,originalTime);
            RecordedIntervals(root);
        }
        static void VocalJawTiming(){
            var bird=Fresh();bird.Action=Act.Sesleniyor;
            var motion=new BirdMotion();int runs=0;
            foreach(int delay in new[]{0,3,7})foreach(int period in new[]{32,80})
            foreach(int amplitude in new[]{2000,8000}){
                var samples=new short[Acoustics.Rate/2];
                for(int i=0;i<samples.Length;i++){
                    int block=i/160-delay;
                    if(block>=3&&block<9||block>=19&&block<27)
                        samples[i]=(short)Math.Round(amplitude*Math.Sin(2*Math.PI*i/period));
                }
                var output=new VocalEnvelope(Acoustics.Wav(samples));
                var reference=output.At((delay+6)*.01);
                foreach(int hz in new[]{25,60,120})for(int i=0;i<hz;i++){
                    double t=i/(double)hz,age=t-delay*.01;
                    motion.Sample(bird,427+t,false,output.At(t));
                    if(motion.Gape!=output.At(t)||motion.Gape<0||motion.Gape>9||
                        (age<.04||age>=.115&&age<.20||age>=.295)&&motion.Gape>1e-10||
                        (age>.055&&age<.09||age>.215&&age<.27)&&Math.Abs(motion.Gape-reference)>1e-8)
                        throw new Exception("Gaga hareketi üretilen sesin zamanını izlemedi · "+hz+" / "+t);
                }
                if(Math.Abs(reference-9*Math.Sqrt(amplitude/(32768*Math.Sqrt(2))))>.001||
                    output.At(double.NaN)!=0||output.At(double.PositiveInfinity)!=0||output.At(-1)!=0)
                    throw new Exception("Ses düzeyi veya üretim dışındaki süre çeneyi yanlış sürdü");
                runs++;
            }
            var call=new VocalEnvelope(Voice.Call(1310,560));
            var mesh=new Plumage();
            var body=(Model3DGroup)mesh.Root.Children[0];
            var head=body.Children.OfType<Model3DGroup>().Single(group=>mesh.InsideHead(group));
            var jaw=(MeshGeometry3D)((GeometryModel3D)head.Children[1]).Geometry;
            Func<double,Point3D[]> pose=t=>{
                motion.Sample(bird,t,false,call.At(t));mesh.Pose(bird,motion,new Vector3D(0,0,1));
                return jaw.Positions.ToArray();
            };
            var closed=pose(0);var first=pose(.16);var gap=pose(.325);var second=pose(.49);var done=pose(.78);
            Check(runs==12&&closed.SequenceEqual(gap)&&closed.SequenceEqual(done)&&!closed.SequenceEqual(first)&&
                !closed.SequenceEqual(second)&&bird.Seed==77&&bird.VocalMotif==0&&bird.Action==Act.Sesleniyor,
                "İki bölümlü çağrının sessiz aralığında üç boyutlu çene kapanıyor, 12 ses dizisini üç çizim hızında izliyor");
        }
        static void PitchSamplingPhase(){
            foreach(int period in new[]{40,50,64,80})foreach(bool masked in new[]{false,true}){
                var noise=new Random(731+period);
                var cycle=new short[period];
                for(int i=0;i<period;i+=2)cycle[i]=(short)noise.Next(-6500,6501);
                var source=new short[20*Acoustics.Hop+1];
                for(int i=0;i<source.Length;i++)source[i]=(i%2==0||!masked)?cycle[i%period]:(short)noise.Next(-29000,29001);
                var a=Acoustics.Encode(source.Take(source.Length-1).ToArray());
                var b=Acoustics.Encode(source.Skip(1).ToArray());
                bool measured=true;
                for(int i=0;i<a.Length;i+=Acoustics.Stride)
                    measured&=a[i]==(masked?0:period)&&b[i]==a[i];
                var bird=Fresh();var first=Acoustics.Hear(bird,a,"oda");At(bird,40);
                Check(measured&&Acoustics.Hear(bird,b,"oda")==first&&bird.Sounds.Count==1,
                    "Sesin bir örnek kaydırılması güvenilir perdeyi veya maskelenmiş perdedeki belirsizliği değiştirmiyor · "+period+" / "+masked);
            }
        }
        static void AlternatingPitchChecks(){
            const int hop=Acoustics.Hop,stride=Acoustics.Stride;
            int retained=0,recovered=0,transfers=0;
            foreach(double period in new[]{62,71,82.5,90,103.75,121,144,167}){
                var noise=new Random(412+(int)period);
                var bank=new List<Motif>();
                for(int trial=0;trial<4;trial++){
                    var clip=new short[12*hop];
                    bool paired=trial%2!=0;
                    for(int i=0;i<clip.Length;i++){
                        double t=2*Math.PI*i/period;
                        double tone=Math.Cos(2*t+.82*trial);
                        if(paired)tone+=.04*Math.Sin(t+.51*trial);
                        double noiseFloor=.03*(2*noise.NextDouble()-1);
                        clip[i]=(short)Math.Round((trial<2?5800:-7500)+(trial<2?8200:9100)*(tone+noiseFloor));
                    }
                    var code=Acoustics.Encode(clip);var word=Acoustics.EncodeWord(clip);
                    var envelope=WordVoice.Encode(clip,word);
                    if(!code.SequenceEqual(word))throw new Exception("İki kodda zayıf temel bileşen farklı");
                    for(int f=0;f<12;f++){
                        int p=code[f*stride];
                        if(Math.Abs(p-(paired?period:period/2))>1||envelope[2*f*WordVoice.Width]!=p||
                            envelope[(2*f+1)*WordVoice.Width]!=p)
                            throw new Exception("Zayıf temel bileşen ayrılmadı · "+period+" / "+trial+" / "+f+" / "+p);
                        if(paired)recovered++;else retained++;
                    }
                    List<Motif> tied;
                    var match=Acoustics.Closest(bank,code,out tied);
                    if(trial<2){
                        if(match!=null||tied!=null)throw new Exception("Tek ve çift çevrim aynı izde birleşti");
                        bank.Add(new Motif{Template=code});
                    }else if(match==bank[trial-2])transfers++;
                }
            }
            Check(recovered==192&&retained==192,"192 zayıf temel bileşen ölçülüyor, 192 tek tonda dönem ikiye katlanmıyor");
            Check(transfers==16,"Faz, kazanç ve seviye değiştikten sonra 16 yeni ses ilk karşılaştırmada kendi şablonuyla eşleşiyor");

            int controls=0;
            foreach(int period in new[]{32,48,64,80}){
                var clip=new short[24*hop];
                for(int f=0;f<24;f++)for(int n=0;n<hop;n++){
                    double t=Math.PI*n/period,sign=n<hop/2?1:-1;
                    // Same amplitude in only one half, or opposite phase.
                    // Real alternating frames on either side exercise cache reuse.
                    double weight=f%6==0?1:f%6==1?(sign+1)/2:f%6==2?(1-sign)/2:f%6==3?sign:0;
                    double wave=Math.Cos(2*t+.41*f)+.036*weight*Math.Sin(t+.21*f);
                    if(f%6==4)wave+=.44*n/hop;
                    if(f%6==5)wave*=1-.46*n/hop;
                    clip[f*hop+n]=(short)Math.Round(9500*wave);
                }
                var code=Acoustics.EncodeWord(clip);
                for(int f=0;f<24;f++){
                    int p=code[f*stride];
                    if(Math.Abs(p-(f%6==0?2*period:period))>1)
                        throw new Exception("Yarım veya ters fazlı bileşen dönem değiştirdi · "+period+" / "+f+" / "+p);
                    controls++;
                }
            }
            Check(controls==96,"96 ardışık pencerede tek yanlı iz, faz terslenmesi ve seviye değişimi tutarlı iki çevrimden ayrılıyor");

            int tails=0;
            foreach(int length in new[]{192,224,269,320,371,479})foreach(int period in new[]{40,72}){
                const int prefix=10*hop;
                var clip=new short[prefix+length];
                for(int n=0;n<clip.Length;n++){
                    double t=2*Math.PI*n/period;
                    clip[n]=(short)Math.Round(21000+9800*(Math.Cos(2*t)+(n<prefix?0:.026*Math.Sin(t+.5))));
                }
                var code=Acoustics.Encode(clip);
                int p=code[10*stride],expected=period>=2*Acoustics.MinPeriod?period/2:0;
                if(code[9*stride]!=expected||p!=(length>hop-Acoustics.MaxPeriod+period?period:expected))
                    throw new Exception("Son aralıkta ölçülmemiş dönüş kullanıldı · "+length+" / "+period+" / "+p);
                tails++;
            }
            Check(tails==12,"12 değişken uzunluklu son aralıkta iki çevrim yalnız yeterli ölçüm varken dönem olarak kabul ediliyor");
        }
        static void HigherHarmonicChecks(){
            const int hop=Acoustics.Hop,stride=Acoustics.Stride;
            int fundamentals=0,solo=0,transfers=0;
            foreach(int order in new[]{3,4,5})foreach(double period in new[]{83.5,99,127.75,146,157.5,175}){
                var noise=new Random(order*785+(int)period);
                var bank=new List<Motif>();
                for(int trial=0;trial<4;trial++){
                    var clip=new short[12*hop];
                    bool present=trial%2==1;
                    for(int i=0;i<clip.Length;i++){
                        double t=2*Math.PI*i/period;
                        double tone=Math.Cos(order*t+.53*trial);
                        if(present)tone+=.061*Math.Sin(t+.76*trial);
                        clip[i]=(short)Math.Round((trial<2?14100:-6500)+(trial<2?8300:9200)*(tone+.015*(2*noise.NextDouble()-1)));
                    }
                    var code=Acoustics.Encode(clip);
                    if(!code.SequenceEqual(Acoustics.EncodeWord(clip)))throw new Exception("İki kodda üst ses ayrımı farklı");
                    var voice=WordVoice.Encode(clip,code);
                    double expected=present?period:period/order;
                    for(int f=0;f<12;f++){
                        int p=code[f*stride];
                        if((expected<Acoustics.MinPeriod?p!=0:Math.Abs(p-expected)>1)||
                            voice[2*f*WordVoice.Width]!=p||voice[(2*f+1)*WordVoice.Width]!=p)
                            throw new Exception("Üst ses ayrılmadı · "+order+" / "+period+" / "+trial+" / "+f+" / "+p);
                        if(present)fundamentals++;else solo++;
                    }
                    List<Motif> tied;
                    var match=Acoustics.Closest(bank,code,out tied);
                    if(trial<2){
                        if(match!=null||tied!=null)throw new Exception("Temel sesi farklı iki ölçüm aynı izle eşleşti");
                        bank.Add(new Motif{Template=code});
                    }else if(match==bank[trial-2])transfers++;
                }
            }
            Check(fundamentals==432&&solo==432,"Üçüncü, dördüncü ve beşinci harmonik baskınken 432 temel dönem ve 432 yalın ton ayrılıyor");
            Check(transfers==36,"Fazı, seviyesi ve kazancı değişen 36 yeni örnek ilk karşılaştırmada kendi akustik iziyle eşleşiyor");

            int controls=0;
            foreach(int order in new[]{3,4,5})foreach(int cycle in new[]{18,32}){
                var clip=new short[32*hop];
                for(int f=0;f<32;f++)for(int n=0;n<hop;n++){
                    double t=2*Math.PI*n/cycle,sign=n<hop/2?1:-1;
                    double strength=f%4==0?1:f%4==1?(1+sign)/2:f%4==2?sign:0;
                    double tone=Math.Cos(t+.32*f)+.032*strength*Math.Sin(t/order+.51*f);
                    clip[f*hop+n]=(short)Math.Round(8200*tone);
                }
                var code=Acoustics.EncodeWord(clip);
                for(int f=0;f<32;f++){
                    int p=code[f*stride],expected=f%4==0?cycle*order:cycle<Acoustics.MinPeriod?0:cycle;
                    if(p!=expected)throw new Exception("Yarım veya fazı dönen üst ses · "+order+" / "+cycle+" / "+f+" / "+p);
                    controls++;
                }
            }
            Check(controls==192,"192 ardışık pencerede yarıda kesilen veya fazı ters dönen bileşenden kalıcı bir temel dönem çıkmıyor");

            int tails=0;
            foreach(int period in new[]{60,96,144})foreach(int delta in new[]{-1,0,1,35,135}){
                const int start=10*hop;
                int length=hop-Acoustics.MaxPeriod+period+delta;
                var clip=new short[start+length];
                for(int i=0;i<clip.Length;i++){
                    double t=2*Math.PI*i/period;
                    clip[i]=(short)Math.Round(11200*(Math.Cos(3*t)+(i<start?0:.048*Math.Sin(t+.27))));
                }
                var code=Acoustics.Encode(clip);
                int prior=period/3<Acoustics.MinPeriod?0:period/3;
                if(code[9*stride]!=prior||code[10*stride]!=(delta>0?period:prior))
                    throw new Exception("Kısa son aralığa ölçülmeyen dönem sızdı · "+period+" / "+delta+" / "+code[10*stride]);
                tails++;
            }
            Check(tails==15,"15 değişken uzunluklu son aralıkta üçüncü çevrimin tepe noktası yeterli örnekle doğrulanıyor");
        }
        static void ShortAcousticCycles(){
            const int hop=Acoustics.Hop,stride=Acoustics.Stride;
            int fast=0,supported=0,matches=0;
            foreach(double period in new[]{30,31,32,34.5,38.5,45,51.25,58}){
                var noise=new Random(731+(int)period);
                var bank=new List<Motif>();
                for(int trial=0;trial<4;trial++){
                    // Same dominant overtone. Only alternate trials have a
                    // weaker component that requires the longer period.
                    bool longer=trial%2==1;
                    var clip=new short[12*hop];
                    for(int i=0;i<clip.Length;i++){
                        double t=2*Math.PI*i/period+trial*.67;
                        double wave=Math.Cos(2*t+.45)+(longer?.13*Math.Sin(t):0);
                        double jitter=.035*(2*noise.NextDouble()-1);
                        clip[i]=(short)Math.Round((trial<2?7300:-8100)+8000*(wave+jitter));
                    }
                    var code=Acoustics.Encode(clip);var word=Acoustics.EncodeWord(clip);
                    var envelope=WordVoice.Encode(clip,word);
                    if(!code.SequenceEqual(word))throw new Exception("Aynı kısa dönemin iki işitsel kodu farklı");
                    for(int f=0;f<12;f++){
                        int p=code[f*stride];
                        if((longer?Math.Abs(p-period)>1:p!=0)||code[f*stride+1]==0||
                            envelope[2*f*WordVoice.Width]!=p||envelope[(2*f+1)*WordVoice.Width]!=p)
                            throw new Exception("Kısa dönem ile baskın üst ses ayrılmadı · "+period+" / "+trial+" / "+f+" / "+p);
                        if(longer)supported++;else fast++;
                    }
                    List<Motif> tied;
                    var match=Acoustics.Closest(bank,code,out tied);
                    if(trial<2){
                        if(match!=null||tied!=null)throw new Exception("İki farklı dönem aynı izle eşleşti");
                        bank.Add(new Motif{Template=code});
                    }else if(match==bank[trial-2])matches++;
                }
            }
            Check(fast==192,"192 pencerede hızlı titreşimin enerjisi kalıyor, iki çevrim tek bir pes nota olarak kaydedilmiyor");
            Check(supported==192,"192 pencerede güçlü ikinci harmoniğin altındaki temel dönem kesirli sürelerde de korunuyor");
            Check(matches==16,"16 yeni faz ve mikrofon kaymasında benzer tayflı iki ses ayrı izlerle eşleşiyor");

            int mixed=0;
            foreach(double period in new[]{9.25,12.3,14.7,16.75,19.5,24.5,30.5,39.5}){
                var noise=new Random(934);var clip=new short[24*hop];
                for(int f=0;f<24;f++)for(int n=0;n<hop;n++){
                    double a=2*Math.PI*n/period+f*.42;
                    double wave=.38*Math.Sin(a)+.21*Math.Cos(2*a+.55)+.18*Math.Sin(3*a+.36)+.16*Math.Cos(4*a+.18);
                    clip[f*hop+n]=(short)Math.Round((f%2==0?5800:-6300)+11200*(wave+.025*(2*noise.NextDouble()-1)));
                }
                var code=Acoustics.EncodeWord(clip);
                for(int f=0;f<24;f++){
                    int p=code[f*stride];
                    if((period<Acoustics.MinPeriod?p!=0:Math.Abs(p-period)>1)||code[f*stride+1]==0)
                        throw new Exception("Dört bileşenli sesin kesirli dönemi yanlış · "+period+" / "+f+" / "+p);
                    mixed++;
                }
            }
            Check(mixed==192,"Dört bileşenli 192 pencerede örnekler arasına düşen ilk çevrim daha uzun bir dönemle karışmıyor");

            int tails=0;
            foreach(int length in new[]{200,279,319,350,479})foreach(double period in new[]{7.25,13,19.5,28,40}){
                var clip=new short[10*hop+length];
                for(int n=0;n<clip.Length;n++){
                    double cycle=n<10*hop?64:period;
                    clip[n]=(short)Math.Round(8200*Math.Sin(2*Math.PI*n/cycle+.37));
                }
                var code=Acoustics.Encode(clip);
                if(code.Length!=11*stride||code[9*stride]!=64||code[10*stride]!=(period==40?40:0)||code[10*stride+1]==0)
                    throw new Exception("Kısa çevrim son pencereye doğru yansımadı · "+length+" / "+period);
                tails++;
            }
            Check(tails==25,"25 kısa ve uzatılmış son pencerede perde önceki sesin gecikmelerinden bağımsız ölçülüyor");
        }
        static void OddPitchPeriods(){
            foreach(int period in new[]{31,45,63,79,89,101,179}){
                var noise=new Random(982+period);
                var cycle=Enumerable.Range(0,period).Select(i=>(short)noise.Next(-10000,10001)).ToArray();
                var bird=Fresh();Motif first=null;
                foreach(int phase in new[]{0,1,period/2,period-1}){
                    var clip=new short[12*Acoustics.Hop];
                    for(int i=0;i<clip.Length;i++)clip[i]=cycle[(i+phase)%period];
                    var code=Acoustics.Encode(clip);var envelope=WordVoice.Encode(clip,code);
                    if(Enumerable.Range(0,12).Any(i=>code[i*Acoustics.Stride]!=period)||
                        Enumerable.Range(0,24).Any(i=>envelope[i*WordVoice.Width]!=period))
                        throw new Exception("Tek sayıda örnek süren sesin perdesi yanlış · "+period+" / "+phase);
                    bird.Time+=40;var heard=Acoustics.Hear(bird,code,"oda");
                    if(first==null)first=heard;
                    if(heard!=first||bird.Sounds.Count!=1)throw new Exception("Aynı dönemin başlangıç evresi yeni ses oluşturdu");
                }
                Check(true,"Tek sayılı perde dönemi dört başlangıç evresinde aynı ses izine ulaşıyor · "+period);
            }
        }
        static void PitchReturnEvidence(){
            int windows=0;
            foreach(int period in new[]{47,64,101})foreach(int sign in new[]{-1,1})
            foreach(int offset in new[]{-8000,8000})foreach(bool curved in new[]{false,true})
            foreach(bool stepped in new[]{false,true}){
                var clip=new short[12*Acoustics.Hop];
                for(int i=0;i<clip.Length;i++){
                    int frame=i/Acoustics.Hop,within=i%Acoustics.Hop;
                    double t=within/(double)(Acoustics.Hop-1);
                    if(frame%2!=0)t=1-t;
                    double drift=sign*4000*(curved?t*t:t);
                    if(stepped)drift=32*Math.Round(drift/32)+(within%2);
                    // Matched contours without a return, then an actual
                    // repeating waveform on the same rising/falling baseline.
                    double cycle=frame>=6?5500*Math.Sin(2*Math.PI*within/period):0;
                    clip[i]=(short)Math.Round(offset+drift+cycle);
                }
                var code=Acoustics.EncodeWord(clip);
                var envelope=WordVoice.Encode(clip,code);
                for(int frame=0;frame<12;frame++){
                    int pitch=code[frame*Acoustics.Stride];
                    if((frame<6?pitch!=0:Math.Abs(pitch-period)>1)||code[frame*Acoustics.Stride+1]==0||
                        envelope[2*frame*WordVoice.Width]!=pitch||envelope[(2*frame+1)*WordVoice.Width]!=pitch)
                        throw new Exception("Tek yönlü seviye değişimi ve tekrarlayan ses ayrılmadı · "+period+" / "+frame+" / "+pitch);
                    windows++;
                }
            }
            Check(windows==576,"576 pencerede tekrarsız yükseliş ve düşüş perdeye dönüşmüyor, üstlerine eklenen dönemli ses ölçülebiliyor");
        }
        static void NewlyAudibleIntervals(){
            const int hop=Acoustics.Hop,stride=Acoustics.Stride;
            int paths=0,errors=0;
            foreach(int frame in new[]{0,5,11})foreach(int period in new[]{64,80})
            foreach(int bias in new[]{-9000,0,9000}){
                // End every cycle at the microphone baseline. The missing
                // interval then has no step at either boundary.
                var whole=Enumerable.Range(0,12*hop).Select(i=>(short)Math.Round(bias+5200*Math.Sin(2*Math.PI*(i+1)/period))).ToArray();
                var gap=(short[])whole.Clone();
                for(int i=frame*hop;i<(frame+1)*hop;i++)gap[i]=(short)bias;
                var first=Acoustics.Encode(gap);var sound=Acoustics.Encode(whole);
                int p=frame*stride;
                if(first[p+1]!=0||sound[p]!=period)throw new Exception("Test sesinde duraklama veya dönem ölçülemedi");
                var b=Fresh();var m=Acoustics.Hear(b,first,"a");At(b,100);
                if(Acoustics.Hear(b,sound,"a")!=m||m.Heard!=2||m.PeriodAt(frame)!=period||
                    !Near(m.SpectralFeatureAt(p+1),sound[p+1]/8.0)||
                    Enumerable.Range(2,stride-2).Any(k=>m.SpectralFeatureAt(p+k)!=sound[p+k]))errors++;
                paths++;
            }
            if(errors>0)throw new Exception("Sessizlikten sonraki ilk duyum eksik · "+errors+" / "+paths);
            Check(paths==18,"18 ses çiftinde daha önce sessiz olan 20 ms aralık ilk ölçülen perde ve tayfı alıyor, enerji kademeli değişiyor");
        }
        static void FirstAcousticMeasurements(string dir){
            const int stride=Acoustics.Stride;
            int paths=0,errors=0;
            foreach(int frame in new[]{0,5,11})foreach(byte padding in new byte[]{27,128,231})
            foreach(byte period in new byte[]{0,72,180})foreach(byte level in new byte[]{1,112}){
                var audible=ThreeIntervals(new[]{4,4,4},0);int p=frame*stride;
                audible[p]=period;audible[p+1]=level;
                var gap=(byte[])audible.Clone();gap[p]=(byte)(padding==128?0:83);gap[p+1]=0;
                for(int k=2;k<stride;k++)gap[p+k]=padding;
                var b=Fresh();var m=Acoustics.Hear(b,gap,"a");
                if(padding!=128){
                    m.TemplateResidual=new byte[gap.Length];m.TemplateResidual[p+2]=61;
                    m.PeriodResidual=new byte[12];m.PeriodResidual[frame]=57;
                }
                At(b,100);
                if(Acoustics.Hear(b,audible,"a")!=m||!m.ValidResidual()||m.PeriodAt(frame)!=period||
                    !Near(m.SpectralFeatureAt(p+1),level/8.0)||m.SpectralFeatureAt(p+2)!=audible[p+2]){
                    errors++;paths++;continue;
                }
                // Even when the byte still rounds to zero, its positive
                // residual means that the next sample has a measured prior.
                var next=(byte[])audible.Clone();next[p+2]++;if(period==72)next[p]++;
                At(b,120);
                if(Acoustics.Hear(b,next,"a")!=m||!Near(m.SpectralFeatureAt(p+2),audible[p+2]+.125)||
                    !Near(m.PeriodAt(frame),period==72?72.125:period))errors++;
                paths++;
            }
            if(errors>0)throw new Exception("Dolgu duyulabilir özelliğe dönüştü · "+errors+" / "+paths);
            Check(paths==54,"54 dizide sessiz dolgu ve eski kesirli değerler ilk ölçümü etkilemiyor, bir basamaktan zayıf duyum da korunuyor");
            paths=0;int experienced=0;
            foreach(bool reversed in new[]{false,true})foreach(byte other in new byte[]{0,65,128,90}){
                var first=Enumerable.Repeat((byte)24,12*stride).ToArray();
                for(int i=0;i<12;i++){first[i*stride]=120;first[i*stride+1]=200;}
                first[0]=first[1]=0;
                var longer=new byte[13*stride];Array.Copy(first,stride,longer,2*stride,11*stride);
                int a=reversed?stride:0,c=stride-a;
                bool quiet=other==90; // A plausible period in silent padding.
                longer[a]=64;longer[c]=other;longer[a+1]=64;longer[c+1]=(byte)(quiet?0:64);
                for(int k=2;k<stride;k++){longer[a+k]=222;longer[c+k]=223;}
                var b=Fresh();var m=Acoustics.Hear(b,first,"a");At(b,100);
                double expected=other==65?64.5:quiet?64:0;
                if(Acoustics.Hear(b,longer,"a")!=m||m.PeriodAt(0)!=expected||m.SpectralFeatureAt(1)!=(quiet?4:8)||
                    m.SpectralFeatureAt(2)!=(quiet?222:222.5)||!m.ValidResidual())
                    throw new Exception("İlk duyumun ortak dönem kanıtı · "+other+" / "+reversed);
                var store=new Store(dir);store.Save(b);var restored=Store.Read(store.FileName).Sounds.Single();
                if(restored.PeriodAt(0)!=m.PeriodAt(0)||restored.SpectralFeatureAt(2)!=m.SpectralFeatureAt(2))
                    throw new Exception("İlk ölçüm kayıt dönüşünde değişti");
                paths++;
                // With a measured prior, a silent neighbour supplies timing
                // but cannot veto an independently measured small pitch shift.
                first[0]=64;first[1]=100;
                for(int k=2;k<stride;k++)first[k]=221;
                longer[a]=65;longer[a+1]=100;longer[c+1]=(byte)(quiet?0:100);
                b=Fresh();m=Acoustics.Hear(b,first,"a");At(b,100);
                if(Acoustics.Hear(b,longer,"a")!=m||m.PeriodAt(0)!=(quiet||other==65?64.125:64)||
                    m.SpectralFeatureAt(1)!=(quiet?93.75:100)||m.SpectralFeatureAt(2)!=(quiet?221.125:221.1875))
                    throw new Exception("Sessizlik ile ölçülemeyen perde aynı kanıtı verdi · "+other+" / "+reversed);
                experienced++;
            }
            Check(paths==8,"Sekiz hizalamada yakın dönemler birlikte öğreniliyor, sessizlik, perdesiz ses ve oktav belirsizliği ayrı tutuluyor");
            Check(experienced==8,"Sekiz eski ses izinde aynı aralığa gelen sessizlik, küçük bir perde değişimini gizlemiyor veya çoğaltmıyor");
        }
        static void SilentAcousticEvidence(){
            int paths=0;
            foreach(int frame in new[]{0,5,11})foreach(byte period in new byte[]{0,72})
            foreach(byte fill in new byte[]{27,128,231}){
                var audible=ThreeIntervals(new[]{4,4,4},0);
                for(int p=0;p<audible.Length;p+=Acoustics.Stride){
                    audible[p]=period;audible[p+1]=112;
                }
                int at=frame*Acoustics.Stride;var quiet=(byte[])audible.Clone();
                quiet[at]=quiet[at+1]=0;
                for(int k=2;k<Acoustics.Stride;k++)quiet[at+k]=fill;
                var other=(byte[])quiet.Clone();
                other[at]=83;
                for(int k=2;k<Acoustics.Stride;k++)other[at+k]=(byte)(255-fill);
                if(Acoustics.Distance(quiet,other)!=0||!Near(Acoustics.Distance(audible,quiet),Acoustics.Distance(audible,other)))
                    throw new Exception("Sessiz aralığa ait ölçülmemiş tayf ses eşleşmesini değiştirdi");
                var bird=Fresh();var learned=Acoustics.Hear(bird,audible,"oda");At(bird,100);
                if(Acoustics.Hear(bird,quiet,"oda")!=learned||!(learned.SpectralFeatureAt(at+1)<112)||learned.PeriodAt(frame)!=period)
                    throw new Exception("Sessiz aralığın enerji ve perde kanıtı karıştı");
                for(int k=2;k<Acoustics.Stride;k++)if(learned.SpectralFeatureAt(at+k)!=audible[at+k])
                    throw new Exception("Sessizlik önceki işitsel tayfı değiştirdi");
                var left=new Motif{Number=1,Template=quiet};var right=new Motif{Number=2,Template=other};
                System.Collections.Generic.List<Motif> tied;
                if(Acoustics.Closest(new System.Collections.Generic.List<Motif>{left,right},quiet,out tied)!=null||tied==null||tied.Count!=2)
                    throw new Exception("Yalnız sessiz aralıkta farklı iki ses arasından biri seçildi");
                paths++;
            }
            Check(paths==18,"18 ses dizisinde sessizlik enerji belleğini değiştiriyor, ölçülmemiş tayfla iki ses ayrılmıyor");
            var silent=new byte[12*Acoustics.Stride];var weak=new Motif{Template=(byte[])silent.Clone(),TemplateResidual=new byte[silent.Length]};
            foreach(int fraction in new[]{1,31,96,127}){
                for(int p=0;p<silent.Length;p+=Acoustics.Stride)weak.TemplateResidual[p+1]=(byte)fraction;
                double level=fraction/256.0;
                if(!Near(Acoustics.MatchDistance(weak,silent,1),level*(.13+1/1500.0)))
                    throw new Exception("Sessizliğe yaklaşan enerji artığı tam sesli aralık sayıldı");
            }
        }
        static void NoisyPeriodChecks(){
            int nonperiodic=0,periodic=0;
            const int hop=Acoustics.Hop;
            foreach(int period in new[]{30,31,53,92,139,179})foreach(int sign in new[]{-1,1})
            foreach(int offset in new[]{-11000,7200})foreach(double jitter in new[]{.017,.05}){
                var noise=new Random(62771+period);
                var clip=new short[12*hop];
                for(int f=0;f<12;f++)for(int i=0;i<hop;i++){
                    double x=i/(double)(hop-1),t=2*Math.PI*(i+f*7.0)/period;
                    double u=(x-.37)/.16;
                    // Independent fluctuations can trigger many local turns on
                    // one broad excursion. Repeat the noise levels on sound
                    // with a real period, including strong upper harmonics.
                    double wave=f==0?x:f==1?x*x:f==2?Math.Exp(-u*u):f==3?Math.Sin(Math.PI*x):
                        f==4?Math.Sin(2*Math.PI*x):f==5?Math.Tanh((x-.3)*15):
                        f<8?Math.Sin(t):f<10?.17*Math.Sin(t)+.82*Math.Cos(2*t):
                        .29*Math.Sin(t)+.73*Math.Cos(3*t);
                    double dither=jitter*(2*noise.NextDouble()-1);
                    clip[f*hop+i]=(short)Math.Round(offset+sign*9700*(wave+dither));
                }
                var code=Acoustics.Encode(clip);var word=Acoustics.EncodeWord(clip);
                var envelope=WordVoice.Encode(clip,word);
                if(!code.SequenceEqual(word))throw new Exception("Aynı örneğin sözcük ve ses özellikleri ayrıldı");
                for(int f=0;f<12;f++){
                    int p=code[f*Acoustics.Stride];
                    if(code[f*Acoustics.Stride+1]==0||(f<6?p!=0:Math.Abs(p-period)>2)||
                        envelope[2*f*WordVoice.Width]!=p||envelope[(2*f+1)*WordVoice.Width]!=p)
                        throw new Exception("Gürültülü değişim ile dönemin ayrımı bozuldu · "+f+" / "+period+" / "+p);
                    if(f<6)nonperiodic++;else periodic++;
                }
            }
            Check(nonperiodic==288&&periodic==288,"288 gürültülü geçişte enerji korunup perde belirsiz kalıyor, 288 dönemli sesin ölçümü korunuyor");
        }
        static void IsolatedAcousticPeaks(){
            NoisyPeriodChecks();
            DitheredAcousticTurns();
            int isolated=0,periodic=0;
            foreach(int sign in new[]{-1,1})foreach(int offset in new[]{-6000,6000})
            foreach(bool biphasic in new[]{false,true})foreach(int period in new[]{45,96,179}){
                var clip=new short[12*Acoustics.Hop];
                for(int f=0;f<12;f++)for(int n=0;n<Acoustics.Hop;n++){
                    double phase=f*period/7.0;
                    double u=Math.Max(0,Math.Min(1,(n-12-f*3)/230.0));
                    double wave=f<6?Math.Sin((biphasic?2:1)*Math.PI*u):
                        Math.Sin(2*Math.PI*(n+phase)/period);
                    clip[f*Acoustics.Hop+n]=(short)Math.Round(offset+sign*9000*wave);
                }
                var code=Acoustics.EncodeWord(clip);
                var envelope=WordVoice.Encode(clip,code);
                for(int f=0;f<12;f++){
                    int pitch=code[f*Acoustics.Stride];
                    if((f<6?pitch!=0:Math.Abs(pitch-period)>1)||code[f*Acoustics.Stride+1]==0||
                        envelope[2*f*WordVoice.Width]!=pitch||envelope[(2*f+1)*WordVoice.Width]!=pitch)
                        throw new Exception("Tek ses darbesi ve dönemli titreşim ayrılmadı · "+f+" / "+period+" / "+pitch);
                    if(f<6)isolated++;else periodic++;
                }
            }
            Check(isolated==144&&periodic==144,"144 tek darbede enerji duyuluyor ve perde belirsiz kalıyor, 144 dönemli parçada perde ölçülüyor");
            foreach(int phase in new[]{0,30,60,100,120,145}){
                const int period=180;
                var clip=new short[12*Acoustics.Hop];int peaks=0;
                for(int n=0;n<Acoustics.Hop;n++){
                    int position=(n+phase)%period;
                    if(position==90)peaks++;
                    short sample=(short)(2000*Math.Max(0,4-Math.Abs(position-90)));
                    for(int f=0;f<12;f++)clip[f*Acoustics.Hop+n]=sample;
                }
                var code=Acoustics.EncodeWord(clip);
                for(int f=0;f<12;f++)if(code[f*Acoustics.Stride]!=(peaks==2?period:0))
                    throw new Exception("En uzun ölçülen dönemde görünmeyen ikinci darbe varsayıldı · "+phase);
            }
            Check(true,"Aynı seyrek darbe dizisinde pencere iki tepe içerdiğinde 180 örneklik dönem ölçülüyor, tek tepe yetmiyor");
        }
        static void DitheredAcousticTurns(){
            int measured=0,held=0;
            foreach(int gain in new[]{1600,6400,12000})foreach(int sign in new[]{-1,1})
            foreach(int offset in new[]{-5000,7000})foreach(int period in new[]{53,101}){
                var noise=new Random(731);var clip=new short[12*Acoustics.Hop];
                for(int f=0;f<12;f++)for(int n=0;n<Acoustics.Hop;n++){
                    double phase=n/(double)(Acoustics.Hop-1);
                    double pulse=Math.Exp(-Math.Pow((phase-.52)/.19,2));
                    double cycles=Math.Sin(2*Math.PI*(n+f*7)/period);
                    double signal=f<4?pulse:f<8?.5*(1-Math.Cos(phase*Math.PI)):f<10?cycles:.05*cycles;
                    double dither=(noise.NextDouble()-.5)*.003;
                    clip[f*Acoustics.Hop+n]=(short)Math.Round(offset+sign*gain*(signal+dither));
                }
                var code=Acoustics.EncodeWord(clip);var envelope=WordVoice.Encode(clip,code);
                for(int f=0;f<12;f++){
                    int pitch=code[f*Acoustics.Stride];
                    if((f<8?pitch!=0:Math.Abs(pitch-period)>1)||code[f*Acoustics.Stride+1]==0||
                        envelope[2*f*WordVoice.Width]!=pitch||envelope[(2*f+1)*WordVoice.Width]!=pitch)
                        throw new Exception("Düşük düzeyli gürültü işitsel perde kanıtını değiştirdi · "+gain+" / "+f+" / "+pitch);
                    if(f<8)held++;else measured++;
                }
            }
            Check(held==192&&measured==96,"192 gürültülü tek darbe ve tek yönlü seviye değişimi perde oluşturmuyor, 96 sesli pencerede güç değişse de dönem korunuyor");
        }
        static void ExperiencedPitch(string dir){
            Func<int,byte[]> pitch=period=>{
                var signal=Enumerable.Range(0,12*Acoustics.Hop).Select(i=>(short)(5200*Math.Sin(2*Math.PI*i/period))).ToArray();
                return Acoustics.Encode(signal);
            };
            var bird=Fresh();var baseCode=pitch(64);var raisedPeriod=pitch(65);
            var original=Acoustics.Hear(bird,baseCode,"oda");
            bird.Time+=40;Acoustics.Hear(bird,raisedPeriod,"oda");
            Check(original.PeriodResidual!=null&&original.PeriodResidual.All(x=>x==32)&&
                Enumerable.Range(0,12).All(i=>original.Template[i*Acoustics.Stride]==64&&original.TemplateResidual[i*Acoustics.Stride]==0),
                "Tek deneyim perdeyi bir basamak sıçratmadan 1/8 örneklik farkı koruyor");
            var storage=new Store(dir);storage.Save(bird);var resumed=Store.Read(storage.FileName);
            foreach(var input in new[]{raisedPeriod,baseCode}){
                for(int i=0;i<24;i++)foreach(var subject in new[]{bird,resumed}){
                    subject.Time+=40;Acoustics.Hear(subject,input,"oda");
                }
                var copy=resumed.Sounds.Single();
                Check(bird.Sounds.Count==1&&Enumerable.Range(0,12).All(i=>original.Template[i*Acoustics.Stride]==input[i*Acoustics.Stride])&&
                    copy.Template.SequenceEqual(original.Template)&&copy.PeriodResidual.SequenceEqual(original.PeriodResidual),
                    "Aynı çağrının perde izi iki yönde deneyimi izliyor ve kayıt aralığında korunuyor · "+input[0]);
            }
            foreach(byte period in new byte[]{0,128}){
                var altered=(byte[])baseCode.Clone();altered[5*Acoustics.Stride]=period;
                var previous=original.PeriodResidual[5];
                for(int i=0;i<12;i++){bird.Time+=40;Acoustics.Hear(bird,altered,"oda");}
                Check(bird.Sounds.Count==1&&original.Template[5*Acoustics.Stride]==64&&original.PeriodResidual[5]==previous,
                    "Bir aralıkta ölçülemeyen perde ve olası oktav hatası eski dönemi sürüklemiyor · "+period);
            }
            var invalid=new Motif{Template=new byte[9*Acoustics.Stride],PeriodResidual=new byte[9]};
            invalid.PeriodResidual[1]=20;Check(!invalid.ValidResidual(),"Perdesiz pencereye kesirli dönem yüklenemez");
        }
        static void HarmonicBoundaryChecks(){
            int cases=0;
            foreach(int target in new[]{3,7})foreach(bool reverse in new[]{false,true}){
                foreach(var trial in new[]{
                    new[]{64,-112,90,90},new[]{64,112,91,91},new[]{64,-112,45,45},new[]{64,112,45,45},
                    new[]{64,0,46,88},new[]{64,0,61,79},new[]{80,0,58,108},new[]{80,0,77,97}}){
                    const int frames=12;int baseline=trial[0],fraction=trial[1],a=trial[2],b=trial[3];
                    var original=Enumerable.Repeat((byte)128,frames*Acoustics.Stride).ToArray();
                    for(int i=0;i<frames;i++){
                        original[i*Acoustics.Stride]=(byte)baseline;
                        for(int k=2;k<Acoustics.Stride;k++)original[i*Acoustics.Stride+k]=(byte)(24+17*i);
                    }
                    var bird=Fresh();var sound=Acoustics.Hear(bird,original,"oda");
                    sound.PeriodResidual=new byte[frames];sound.PeriodResidual[target]=unchecked((byte)fraction);
                    double prior=sound.PeriodAt(target);
                    var sample=new byte[(frames+1)*Acoustics.Stride];
                    for(int i=0;i<=frames;i++)Array.Copy(original,(i<=target?i:i-1)*Acoustics.Stride,sample,i*Acoustics.Stride,Acoustics.Stride);
                    sample[target*Acoustics.Stride]=(byte)(reverse?b:a);
                    sample[(target+1)*Acoustics.Stride]=(byte)(reverse?a:b);
                    sample[target*Acoustics.Stride+2]++;
                    sample[(target+1)*Acoustics.Stride+2]++;
                    bird.Time+=40;var heard=Acoustics.Hear(bird,sample,"oda");
                    double low=Math.Min(prior,Math.Min(a,b)),high=Math.Max(prior,Math.Max(a,b));
                    double expected=high/low<Math.Sqrt(2)?prior+(.5*(a+b)-prior)/8:prior;
                    if(heard!=sound||sound.Heard!=2||Math.Abs(sound.PeriodAt(target)-expected)>.5/256||
                        !Near(sound.SpectralFeatureAt(target*Acoustics.Stride+2),original[target*Acoustics.Stride+2]+.125)||
                        Enumerable.Range(0,frames).Any(i=>i!=target&&sound.PeriodAt(i)!=baseline))
                        throw new Exception("Dönem aralığının harmonik sınırı: "+prior+" / "+a+" / "+b+" / "+sound.PeriodAt(target));
                    cases++;
                }
            }
            Check(cases==32,"32 hizalamada iki ölçüm ve önceki kesirli dönem aynı harmonik aralıkta kaldığında perde güncelleniyor");
        }
        static void FractionalRecognitionChecks(){
            var start=Enumerable.Repeat((byte)128,12*Acoustics.Stride).ToArray();
            for(int j=0;j<start.Length;j+=Acoustics.Stride)start[j]=64;
            int paths=0;
            foreach(int feature in new[]{0,1,3,8})foreach(int sign in new[]{-1,1})
            foreach(bool reversed in new[]{false,true})foreach(int frames in new[]{9,12,16}){
                var room=Fresh();var pair=new Motif[2];
                for(int source=0;source<2;source++){
                    var previous=Fresh();var example=(byte[])start.Clone();
                    int shift=source==0?-1:1;
                    for(int j=feature;j<start.Length;j+=Acoustics.Stride)example[j]=(byte)(start[j]+shift);
                    pair[source]=Acoustics.Hear(previous,start,"bir");
                    previous.Time+=40;Acoustics.Hear(previous,example,"iki");pair[source].Number=source+1;
                    if(!pair[source].Template.SequenceEqual(start))throw new Exception("Test örneği erken yuvarlandı");
                }
                room.Sounds.AddRange(reversed?pair.Reverse():pair);
                var sample=new byte[frames*Acoustics.Stride];
                for(int f=0;f<frames;f++){
                    Array.Copy(start,0,sample,f*Acoustics.Stride,Acoustics.Stride);
                    sample[f*Acoustics.Stride+feature]=(byte)(start[feature]+sign);
                }
                var expected=pair[sign>0?1:0];var other=pair[sign>0?0:1];
                double nearest=Acoustics.MatchDistance(expected,sample,1),rival=Acoustics.MatchDistance(other,sample,1);
                var raw=new Motif{Template=start};
                if(nearest>=rival||Acoustics.MatchDistance(expected,sample,rival)!=nearest||
                    Acoustics.MatchDistance(other,sample,nearest)<nearest||
                    Acoustics.MatchDistance(raw,sample,1)!=Acoustics.Distance(start,sample))
                    throw new Exception("Kesirli işitsel karşılaştırma veya eski iz ölçümü hatalı");
                room.Time=100;
                if(Acoustics.Hear(room,sample,"oda")!=expected||other.Heard!=2||expected.Heard!=3)
                    throw new Exception("Önceki küçük farklar yanlış ses izine aktarıldı");
                paths++;
            }
            Check(paths==48,"48 karşılaştırmada kesirli perde, enerji ve tayf aynı tam sayıya yuvarlanan iki izi deneyimlerine göre ayırıyor");
        }
        static void UnresolvedSoundChecks(){
            Func<int,int,byte[]> code=(frames,offset)=>{
                var bytes=Enumerable.Repeat((byte)(128+offset),frames*Acoustics.Stride).ToArray();
                for(int i=0;i<bytes.Length;i+=Acoustics.Stride){bytes[i]=64;bytes[i+1]=128;}
                return bytes;
            };
            int paths=0;
            foreach(bool full in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(int frames in new[]{10,12,15}){
                var bird=Fresh();var scene=bird.Attention.Language;
                if(full)for(int i=1;i<=64;i++)bird.Sounds.Add(new Motif{Number=i,Heard=3,Template=code(12,-84)});
                var low=code(12,-20);var high=code(12,20);
                At(bird,40);var first=Acoustics.Hear(bird,reverse?high:low,"bir");
                At(bird,41);var second=Acoustics.Hear(bird,reverse?low:high,"iki");
                if(first==second||first==null||second==null)throw new Exception("İki ayrı örüntü oluşmadı");
                At(bird,100);bird.Attention.Tick(bird);
                first.FoodExpectation=.9;second.WaterExpectation=.8;
                first.Habituation=.2;second.Habituation=.7;
                var person=new Person();bird.People.Add(person);bird.VisiblePerson=person;
                var clock=new WordClock(100,0,0,.2);
                var late=scene.Begin(bird,"eski",clock:new WordClock(99.9,0,0,.2));
                var sample=scene.Begin(bird,"oda",clock:clock);
                double retain=90*bird.Traits.Retention;
                double pulse=1-.86*(.2*Math.Exp(-60/retain)+.7*Math.Exp(-59/retain))/2;
                int bankCount=bird.Sounds.Count;
                if(scene.Nonverbal(bird,sample,code(frames,0))!=null||bird.Sounds.Count!=bankCount||
                    first.Heard!=1||second.Heard!=1||first.Habituation!=.2||second.Habituation!=.7||
                    first.TemplateResidual!=null||second.TemplateResidual!=null||person.SoundLinks.Count!=0||
                    !Near(bird.Attention.PatternAlert(100),pulse)||bird.Attention.ExpectedBowl(100).HasValue)
                    throw new Exception("Ayırt edilemeyen ses tek bir ize bağlandı: "+full+" / "+reverse+" / "+frames);
                var replay=scene.Begin(bird,"aynı kesit",clock:clock);
                scene.Nonverbal(bird,replay,low);scene.Nonverbal(bird,late,high);
                bird.Attention.Refilled(bird,Place.Yemlik);
                if(first.Heard!=1||second.Heard!=1||first.FoodExpectation!=.9||second.WaterExpectation!=.8)
                    throw new Exception("Belirsiz kesit ikinci kez kullanıldı");
                At(bird,100.25);
                var clear=scene.Begin(bird,"net",clock:new WordClock(100.25,0,0,.2));
                var target=reverse?second:first;
                if(scene.Nonverbal(bird,clear,low)!=target||target.Heard!=2)throw new Exception("Sonraki açık ses öğrenilemedi");
                paths++;
            }
            Check(paths==12,"12 dizide eşit yakın iki ses işitsel uyarım veriyor, kalıcı ya da geçici izler arasında kişi ve kap bağı uydurmuyor");
            int orders=0;
            foreach(int offset in new[]{-84,-20,-1})foreach(int frames in new[]{10,12,15}){
                var bank=new[]{new Motif{Template=code(12,-20)},new Motif{Template=code(12,20)},new Motif{Template=code(12,offset)}};
                var sample=code(frames,0);
                foreach(int first in new[]{0,1,2})foreach(int second in new[]{0,1,2}){
                    if(first==second)continue;
                    var order=new[]{bank[first],bank[second],bank[3-first-second]}.ToList();
                    System.Collections.Generic.List<Motif> tied;
                    var winner=Acoustics.Closest(order,sample,out tied);
                    if(offset==-1){
                        if(winner!=bank[2]||tied!=null)throw new Exception("Daha yakın olan üçüncü ses seçilmedi");
                    }else if(winner!=null||tied==null||!tied.Contains(bank[0])||!tied.Contains(bank[1])||
                        tied.Count!=(offset==-84?2:3))throw new Exception("Eşit yakınlıktaki ses kümesi sıralamaya göre değişti");
                    orders++;
                }
            }
            Check(orders==54,"Üçüncü ses izinin daha uzak, eşit veya daha yakın olduğu 54 sıralamada aynı işitsel kanıt korunuyor");
        }
        static double PulseInterval(byte[] wav){
            int samples=(wav.Length-44)/2,first=-1,last=-1,count=0;
            for(int i=Acoustics.Hop;i<samples-Acoustics.Hop;i++){
                int offset=44+2*i;
                if(BitConverter.ToInt16(wav,offset)<9000||BitConverter.ToInt16(wav,offset-2)>=9000)continue;
                if(first<0)first=i;
                last=i;count++;
            }
            if(count<30)throw new Exception("Test sesinde ölçülebilir darbe sayısı yetersiz");
            return (last-first)/(double)(count-1);
        }
        static void LearnedPulseIntervals(){
            int cases=0;double worst=0;
            foreach(int period in new[]{40,65,123})foreach(double skill in new[]{.5,1.0})
            foreach(int shift in new[]{-3,-1,1,3}){
                var b=Fresh();
                var code=Enumerable.Repeat((byte)128,120*Acoustics.Stride).ToArray();
                for(int j=0;j<code.Length;j+=Acoustics.Stride){code[j]=(byte)period;code[j+1]=160;}
                var motif=Acoustics.Hear(b,code,"ofis");motif.Skill=skill;
                var old=Acoustics.Render(motif);
                var changed=(byte[])code.Clone();
                for(int j=0;j<changed.Length;j+=Acoustics.Stride)changed[j]=(byte)(period+shift);
                b.Time+=40;var same=Acoustics.Hear(b,changed,"ofis");
                var learned=Acoustics.Render(motif);double interval=PulseInterval(learned),prior=PulseInterval(old);
                double target=(period+shift/8.0)/(1.2+.65*(1-skill));
                worst=Math.Max(worst,Math.Abs(interval-target));
                if(same!=motif||learned.Length!=old.Length||motif.Attempts!=0||motif.Template[0]!=period||
                    Math.Sign(interval-prior)!=Math.Sign(shift))throw new Exception("Küçük perde farkı motor dalgasına taşınmadı");
                motif.PeriodResidual=new byte[120];
                if(!Acoustics.Render(motif).SequenceEqual(old))throw new Exception("Sıfır kesir eski sesle uyuşmadı");
                cases++;
            }
            Check(cases==24&&worst<.01,"24 ses örneğinde öğrenilmiş kesirli dönem motor dalgasında ölçülüyor · en büyük hata "+worst.ToString("F4")+" örnek");
        }
        static void LearnedVocalSpectrum(){
            int cases=0;double worst=0;
            foreach(int period in new[]{0,65})foreach(double skill in new[]{.5,1.0})
            for(int feature=1;feature<Acoustics.Stride;feature++)foreach(int sign in new[]{-1,1}){
                var b=Fresh();var code=Enumerable.Repeat((byte)128,24*Acoustics.Stride).ToArray();
                for(int j=0;j<code.Length;j+=Acoustics.Stride){code[j]=(byte)period;code[j+1]=105;}
                var changed=(byte[])code.Clone();
                for(int j=feature;j<changed.Length;j+=Acoustics.Stride)changed[j]=(byte)(code[j]+sign);
                var m=Acoustics.Hear(b,code,"ofis");m.Skill=skill;
                var baseline=Acoustics.Render(m);
                var endpoint=Acoustics.Render(new Motif{Number=m.Number,Skill=skill,Template=changed});
                b.Time+=40;var same=Acoustics.Hear(b,changed,"ofis");
                var learned=Acoustics.Render(m);
                double signal=0,projection=0;
                for(int p=44;p<baseline.Length;p+=2){
                    int from=BitConverter.ToInt16(baseline,p);
                    int full=BitConverter.ToInt16(endpoint,p)-from,part=BitConverter.ToInt16(learned,p)-from;
                    signal+=(double)full*full;projection+=(double)full*part;
                }
                if(same!=m||m.Attempts!=0||!code.SequenceEqual(m.Template)||signal<=0)
                    throw new Exception("Test sesinde tek kesirli özellik korunmadı");
                double step=projection/signal;
                worst=Math.Max(worst,Math.Abs(step-.125));
                if(Math.Abs(step-.125)>.025)
                    throw new Exception("Ses üretimi küçük tayf değişimini izlemedi · "+feature+" / "+period+" / "+step);
                Array.Clear(m.TemplateResidual,0,m.TemplateResidual.Length);
                if(!Acoustics.Render(m).SequenceEqual(baseline))throw new Exception("Sıfır tayf artığı temel dalgayı değiştirdi");
                cases++;
            }
            Check(cases==88,"88 ses dalgasında öğrenilmiş enerji ve on tayf katsayısı ölçüldü · sekizde birlik adımdan en büyük sapma "+worst.ToString("F4"));
        }
        static void ShortSpectralEvents(){
            int cases=0;double worst=0;
            const int count=21,hop=160;
            foreach(double skill in new[]{0.0,.4,.8,1.0})foreach(int band in new[]{9,32}){
                var word=new Motif{Number=-3,Skill=skill,Envelope=new byte[count*WordVoice.Width]};
                var baseline=Acoustics.Render(word);int samples=(baseline.Length-44)/2;
                for(int f=0;f<count;f++){
                    int slot=f*WordVoice.Width+band;word.Envelope[slot]=162;
                    var rendered=Acoustics.Render(word);word.Envelope[slot]=0;
                    double energy=0,weighted=0;
                    for(int i=0;i<samples;i++){
                        double difference=BitConverter.ToInt16(rendered,44+i*2)-BitConverter.ToInt16(baseline,44+i*2);
                        double power=difference*difference;
                        energy+=power;weighted+=i*power;
                    }
                    double expected=(f+.5)*samples/count-.5*hop;
                    if(!(energy>0))throw new Exception("Kısa tayf olayı sözcükten kayboldu · "+skill+" / "+band+" / "+f);
                    worst=Math.Max(worst,Math.Abs(weighted/energy-expected)/hop);
                    cases++;
                }
            }
            Check(cases==168&&worst<1.6,"168 sözcük örneğinde on milisaniyelik tayf değişimi motor dalgasında zamanını koruyor · en büyük fark "+worst.ToString("F2")+" pencere");
        }
        static void AcousticMotorIntervals(){
            int cases=0;double worst=0;
            foreach(int count in new[]{11,24})foreach(double skill in new[]{0.0,.37,.75,1.0})
            foreach(byte period in new byte[]{0,61})foreach(int number in new[]{-4,4}){
                var motif=new Motif{Number=number,Skill=skill,Template=new byte[count*Acoustics.Stride]};
                for(int f=0;f<count;f++){
                    int at=f*Acoustics.Stride;motif.Template[at]=period;
                    for(int i=2;i<Acoustics.Stride;i++)motif.Template[at+i]=128;
                }
                if(!(number<0?WordVoice.ValidTemplate(motif):Acoustics.ValidTemplate(motif.Template)))
                    throw new Exception("Kaydedilmiş ses aralıkları geçersiz");
                for(int f=0;f<count;f++){
                    int at=f*Acoustics.Stride+1;motif.Template[at]=190;
                    byte[] wav=Acoustics.Render(motif);motif.Template[at]=0;
                    int samples=(wav.Length-44)/2;
                    if(samples!=Math.Max(1,(int)(count*(.40+.60*skill)))*Acoustics.Hop)
                        throw new Exception("Sesin üretim süresi değişti");
                    double energy=0,weighted=0,outside=0;
                    double start=f*samples/(double)count,end=(f+1)*samples/(double)count;
                    for(int i=0;i<samples;i++){
                        double pcm=BitConverter.ToInt16(wav,44+2*i),power=pcm*pcm;
                        energy+=power;weighted+=i*power;
                        if(i<Math.Ceiling(start)||i>=Math.Ceiling(end)+36)outside+=power;
                    }
                    if(energy<=0||outside>energy*1e-6)
                        throw new Exception("Kısa ses aralığı eksik veya yerinden kaydı · "+number+" / "+f+" / "+count+" / "+skill);
                    worst=Math.Max(worst,Math.Abs(weighted/energy-(start+end)/2)/Acoustics.Rate);
                    cases++;
                }
            }
            Check(cases==560&&worst<.006,"280 sözcük dışı ses ve 280 eski sözcük üretiminde kısa sesin enerjisi doğru zaman aralığında kaldı");
        }
        static void UnmeasuredVocalFeatures(){
            const int count=36;
            int cases=0;
            foreach(bool spectral in new[]{false,true})foreach(double skill in new[]{0.0,.37,1.0})
            foreach(int start in new[]{0,11,24})foreach(int length in new[]{1,6,12}){
                var voice=new Motif{Number=spectral?-9:9,Skill=skill,Attempts=3,
                    Template=new byte[count*Acoustics.Stride],Envelope=spectral?new byte[count*WordVoice.Width]:new byte[0]};
                for(int f=0;f<count;f++){
                    bool quiet=f>=start&&f<start+length;
                    int at=f*Acoustics.Stride;voice.Template[at]=(byte)(quiet?0:67);
                    voice.Template[at+1]=(byte)(quiet?0:168);
                    for(int k=2;k<Acoustics.Stride;k++)voice.Template[at+k]=128;
                    if(spectral&&!quiet){
                        at=f*WordVoice.Width;voice.Envelope[at]=67;
                        for(int k=4;k<=22;k++)voice.Envelope[at+k]=164;
                    }
                }
                var baseline=Acoustics.Render(voice);
                for(int f=start;f<start+length;f++){
                    if(spectral)voice.Envelope[f*WordVoice.Width]=(byte)(40+f);
                    else{
                        int at=f*Acoustics.Stride;voice.Template[at]=(byte)(40+f);
                        for(int k=2;k<Acoustics.Stride;k++)voice.Template[at+k]=(byte)((f*73+k*31)%256);
                    }
                }
                var other=Acoustics.Render(voice);
                if(!baseline.SequenceEqual(other)||!baseline.Skip(44).Any(b=>b!=0))
                    throw new Exception("Sessizlikte ölçülmeyen perde veya tayf sonraki sesi değiştirdi · "+spectral+" / "+start+" / "+length+" / "+skill);
                if(!spectral){
                    int samples=(other.Length-44)/2;
                    int first=(start*samples+count-1)/count,last=((start+length)*samples+count-1)/count;
                    for(int i=first;i<last;i++)if(BitConverter.ToInt16(other,44+2*i)!=0)
                        throw new Exception("Ölçülmüş sessizlikte eski sesin titreşimi sürdü");
                }
                cases++;
            }
            Check(cases==54,"54 eski ve yeni ses izinde ölçülmemiş perde veya tayf, sessiz aralıkları ve sonraki sesleri değiştirmiyor");
        }
        static void WordSilenceChecks(){
            int cases=0;
            foreach(double skill in new[]{0.0,.4,.8,1.0})foreach(byte period in new byte[]{0,48,127}){
                var word=new Motif{Number=-7,Skill=skill,Envelope=new byte[48*WordVoice.Width]};
                for(int f=0;f<48;f++)word.Envelope[f*WordVoice.Width]=period;
                var silent=Acoustics.Render(word);
                if(silent.Skip(44).Any(b=>b!=0))throw new Exception("Ölçülebilir bant yokken sözcük ses üretti");
                for(int f=0;f<48;f++)word.Envelope[f*WordVoice.Width+12]=1;
                var faint=Acoustics.Render(word);
                if(!faint.Skip(44).Any(b=>b!=0))throw new Exception("En zayıf ölçülmüş bant kayboldu");
                cases++;
            }
            foreach(int offset in new[]{0,79,159})foreach(double hz in new[]{330.0,1260,2430}){
                var clip=new short[16000+offset];
                for(int i=offset;i<clip.Length;i++){
                    double t=(i-offset)/(double)Acoustics.Rate;
                    if(t<.25||t>=.75)clip[i]=(short)(6000*Math.Sin(2*Math.PI*hz*t));
                }
                var spectrum=WordVoice.Encode(clip,Acoustics.EncodeWord(clip));
                foreach(double skill in new[]{0.0,.65,1.0}){
                    var wav=Acoustics.Render(new Motif{Number=-2,Envelope=spectrum,Skill=skill});
                    int count=(wav.Length-44)/2,early=0,late=0;
                    var jaw=new VocalEnvelope(wav);
                    for(int i=0;i<count;i++){
                        int magnitude=Math.Abs((int)BitConverter.ToInt16(wav,44+2*i));
                        if(i<count/5)early=Math.Max(early,magnitude);
                        if(i>4*count/5)late=Math.Max(late,magnitude);
                        if(i>2*count/5&&i<3*count/5&&(magnitude!=0||jaw.At(i/(double)Acoustics.Rate)!=0))
                            throw new Exception("Ölçülmüş sesler arasındaki sessizlikte dalga veya çene hareketi oluştu");
                    }
                    if(early<100||late<100)throw new Exception("Sessizliğin iki yanındaki sesler korunmadı");
                    cases++;
                }
            }
            foreach(int offset in new[]{-257,-256,-1,0,64,128,256,257})foreach(int level in new[]{-8000,0,8000}){
                const int centre=1600,frame=10;
                var clip=new short[4000];
                for(int i=0;i<clip.Length;i++)clip[i]=(short)(level+(i>=centre+offset?6000:0));
                var envelope=WordVoice.Encode(clip,new byte[clip.Length/Acoustics.Hop*Acoustics.Stride]);
                int first=frame*WordVoice.Width+1;
                bool measured=envelope.Skip(first).Take(WordVoice.Width-1).Any(value=>value!=0);
                if(measured!=(offset>=-256&&offset<256))throw new Exception("Seviye geçişi yanlış pencereye ait: "+offset);
                cases++;
            }
            Check(cases==63,"63 koşulda sessiz aralıkta ses ve gaga durdu, iki yandaki sesler, zayıf bant ve pencere içindeki seviye geçişi korundu");
        }
        static void ShortWordDuration(string dir){
            var bird=Fresh();var scene=bird.Attention.Language;int index=0;
            foreach(int count in new[]{1199,1200,1279,1280,1281,1440,1441,2879,2880,2881,32000}){
                var clip=Enumerable.Range(0,count).Select(i=>(short)(3600*Math.Cos(2*Math.PI*i/64))).ToArray();
                var code=Acoustics.EncodeWord(clip);
                if(count<1200){Check(code==null,"Sözcük için asgari gerçek örnek süresi korunuyor");continue;}
                var envelope=WordVoice.Encode(clip,code);int steps=envelope.Length/WordVoice.Width,frames=code.Length/Acoustics.Stride;
                var shifted=clip.Select(v=>(short)(v+15000)).ToArray();var shiftedCode=Acoustics.EncodeWord(shifted);
                bool measured=code.SequenceEqual(shiftedCode)&&WordVoice.Encode(shifted,shiftedCode).SequenceEqual(envelope);
                for(int step=0;step<steps;step++)measured&=envelope[step*WordVoice.Width]==(step<2*frames?64:0);
                if(count<9*Acoustics.Hop)measured&=Acoustics.Encode(clip)==null;
                var token=new HeardWord{Key=new string((char)('a'+index++),24),Confidence=.9,Features=code,Envelope=envelope};
                At(bird,100+index*40);
                scene.Recognized(bird,scene.Begin(bird,"oda"),new System.Collections.Generic.List<HeardWord>{token});
                bird.Time+=7;bird.Attention.Tick(bird);
                Check(measured&&steps==(count+159)/160&&frames==count/320&&bird.Mind.Language.Lookup(token.Key).Voice.Heard==1,
                    "Sözcüğün ölçülmüş süresi ve son eksik perde penceresi korunuyor · "+count);
            }
            var storage=new Store(dir);storage.Save(bird);var restored=Store.Read(storage.FileName);
            Check(restored.Mind.Language.Entries.Count==index&&bird.Mind.Language.Entries.All(w=>{
                var voice=restored.Mind.Language.Lookup(w.Key).Voice;
                return voice.Template.SequenceEqual(w.Voice.Template)&&voice.Envelope.SequenceEqual(w.Voice.Envelope);
            }),"Kısa ve uzun sözcüklerin kendi süreleri kayıt açılınca geri geliyor");
            var old=new Motif{Template=new byte[9*Acoustics.Stride],Envelope=new byte[0]};
            var broken=new Motif{Template=new byte[3*Acoustics.Stride],Envelope=new byte[14*WordVoice.Width]};
            Check(WordVoice.ValidTemplate(old)&&!WordVoice.ValidTemplate(broken)&&Acoustics.EncodeWord(Enumerable.Repeat((short)15000,1200).ToArray())==null,
                "Eski zarfsız kayıt okunuyor, kısa hasarlı kayıt ve sabit mikrofon düzeyi ses oluşturmuyor");
        }
        static void MotifPauseChecks(){
            int cases=0,hop=Acoustics.Hop,stride=Acoustics.Stride;
            foreach(int edge in new[]{-1,0,1,79})foreach(int offset in new[]{-9000,0,9000})
            foreach(double frequency in new[]{250.0,533.0,1100.0}){
                byte[] following=null,spectrum=null;
                foreach(int sign in new[]{-1,1}){
                    int stop=6*hop+edge,restart=10*hop+edge;
                    var clip=new short[19*hop];
                    for(int i=0;i<clip.Length;i++){
                        double value=offset;
                        if(i<stop)value+=sign*(5000+9000*Math.Sin(2*Math.PI*320*i/Acoustics.Rate));
                        if(i>=restart)value+=2400*Math.Sin(2*Math.PI*frequency*(i-restart+.25)/Acoustics.Rate);
                        clip[i]=(short)Math.Round(value);
                    }
                    var code=Acoustics.Encode(clip);
                    if(code==null||!code.SequenceEqual(Acoustics.EncodeWord(clip)))throw new Exception("İşitsel kesit ölçülemedi");
                    for(int f=0;f<clip.Length/hop;f++){
                        if(f*hop<=stop||(f+1)*hop>restart)continue;
                        int j=f*stride;
                        if(code[j]!=0||code[j+1]!=0||code.Skip(j+2).Take(stride-2).Any(x=>x!=128))
                            throw new Exception("Sabit mikrofon aralığı yeni ses enerjisi veya tayfı kazandı: "+edge+" / "+offset);
                    }
                    int firstFull=(restart+hop-1)/hop;
                    var next=code.Skip(firstFull*stride).ToArray();
                    if(next[1]<20||following!=null&&!next.SequenceEqual(following))throw new Exception("Önceki geçiş bağımsız sonraki sesi değiştirdi");
                    var envelope=WordVoice.Encode(clip,code).Skip(2*firstFull*WordVoice.Width).ToArray();
                    if(spectrum!=null&&!spectrum.SequenceEqual(envelope))throw new Exception("Eski geçiş sonraki sesin frekans bantlarında kaldı");
                    following=next;spectrum=envelope;
                    cases++;
                }
            }
            Check(cases==72,"72 ses dizisinde duraklamaya perde, enerji veya tayf yazılmadı, ardından gelen aynı ses önceki geçişten bağımsız ölçüldü");
        }
        static void PitchLevelOffset(){
            var clean=new short[24*Acoustics.Hop];var noise=new Random(728);
            for(int i=0;i<clean.Length;i++){
                int frame=i/Acoustics.Hop;
                if(frame<8)clean[i]=(short)(3400*Math.Sin(2*Math.PI*i/64));
                else if(frame>=16)clean[i]=(short)noise.Next(-4200,4201);
            }
            var reference=Acoustics.Encode(clean);
            foreach(int offset in new[]{-26000,-4100,0,4100,26000}){
                var code=Acoustics.Encode(clean.Select(p=>(short)(p+offset)).ToArray());
                bool measured=true;
                for(int f=0;f<24;f++)measured&=code[f*Acoustics.Stride]==(f<8?64:0);
                Check(measured&&code.SequenceEqual(reference),"Aynı ses sabit mikrofon kaymasına rağmen aynı perde, enerji ve tayf izini oluşturuyor · "+offset);
            }
            foreach(short level in new[]{short.MinValue,short.MaxValue}){
                var code=Acoustics.Encode(Enumerable.Repeat(level,10*Acoustics.Hop).ToArray());
                var bird=Fresh();
                Check(code==null&&Acoustics.Hear(bird,code,"ofis")==null&&bird.Sounds.Count==0,
                    "Sürekli doygun mikrofon sinyali işitsel belleğe ses olarak eklenmiyor · "+level);
            }
            var weak=Enumerable.Range(0,24*Acoustics.Hop).Select(i=>(short)(24000+noise.Next(-30,31))).ToArray();
            Check(Acoustics.Encode(weak)==null,"Büyük bir sabit kayma işitme eşiğinin altındaki gürültüyü yeni sese dönüştürmüyor");
            var edge=Enumerable.Range(0,24*Acoustics.Hop).Select(i=>(short)(i<8*Acoustics.Hop?-5000:5000)).ToArray();
            var transient=Acoustics.Encode(edge);
            Check(transient!=null&&transient[7*Acoustics.Stride+1]==0&&transient[8*Acoustics.Stride+1]>80&&
                transient[23*Acoustics.Stride+1]<.3*transient[8*Acoustics.Stride+1],
                "İki pencerenin sınırındaki gerçek seviye geçişi ölçülüyor ve ardından enerji sönüyor");
        }
        static void SpectralLevelOffset(){
            byte[] previousCall=null;
            foreach(int frequency in new[]{1100,2300}){
                var clip=new short[24*Acoustics.Hop+37];
                for(int i=0;i<clip.Length;i++)clip[i]=(short)(4100*Math.Cos(2*Math.PI*frequency*i/Acoustics.Rate));
                var features=Acoustics.Encode(clip);
                var envelope=WordVoice.Encode(clip,features);
                var call=PeerCall.Describe(clip,features);
                Check(call!=null&&(previousCall==null||new PeerCall{Shape=previousCall}.Distance(call)>.36),
                    "Farklı frekanslardaki ıslıklar ayırt edilebilir çağrı izleri bırakıyor · "+frequency);
                previousCall=call;
                foreach(int offset in new[]{-26000,-4100,0,4100,26000}){
                    var shifted=clip.Select(p=>(short)(p+offset)).ToArray();
                    var heard=Acoustics.Encode(shifted);
                    var shape=PeerCall.Describe(shifted,heard);
                    Check(WordVoice.Encode(shifted,heard).SequenceEqual(envelope)&&shape!=null&&shape.SequenceEqual(call),
                        "Mikrofonun sıfır düzeyi ilk ve son pencere dahil ses zarfını ve çağrı izini değiştirmiyor · "+frequency+" / "+offset);
                }
            }
        }
        static void LongSoundMemory(string dir){
            int rate=Acoustics.Rate,head=3*rate;
            var steady=new short[Hearing.PhraseLimit];var changed=new short[steady.Length];
            var noise=new Random(412);
            for(int i=0;i<steady.Length;i++){
                steady[i]=(short)(9500*Math.Sin(2*Math.PI*i/64));
                changed[i]=i<head?steady[i]:(short)noise.Next(-9500,9501);
            }
            var prefix=Acoustics.Encode(steady.Take(head).ToArray());
            var a=Acoustics.Encode(steady);var b=Acoustics.Encode(changed);
            Check(a.Length==steady.Length/Acoustics.Hop*Acoustics.Stride&&a.Length==b.Length&&
                a.Take(prefix.Length).SequenceEqual(prefix)&&b.Take(prefix.Length).SequenceEqual(prefix)&&
                !a.Skip(prefix.Length).SequenceEqual(b.Skip(prefix.Length))&&Acoustics.Distance(a,b)>.01,
                "İlk üç saniyesi aynı iki altı saniyelik sesin son bölümündeki fark işitsel şablona ulaşıyor");
            var bird=Fresh();var scene=bird.Attention.Language;At(bird,100);
            var clip=scene.Begin(bird,"ofis",clock:new WordClock(100,0,0,6));
            var sound=scene.Nonverbal(bird,clip,b);var store=new Store(dir);store.Save(bird);
            var saved=Store.Read(store.FileName).Sounds.Single();
            Check(sound!=null&&saved.Heard==1&&saved.Last==100&&saved.Template.SequenceEqual(b)&&
                Acoustics.ValidTemplate(prefix)&&!Acoustics.ValidTemplate(new byte[(Acoustics.MaxFrames+1)*Acoustics.Stride]),
                "Uzun ses tek duyum olarak kaydediliyor ve son bölümün özellikleri aynı biçimde geri yükleniyor");
            foreach(var pair in new[]{new[]{a,b},new[]{b,a},new[]{a,a},new[]{prefix,a},new[]{prefix,b}}){
                double full=Acoustics.Distance(pair[0],pair[1]);
                foreach(double cutoff in new[]{0,.015,.116,full,full+1e-10}){
                    double bounded=Acoustics.MatchDistance(pair[0],pair[1],cutoff);
                    if((bounded<cutoff)!=(full<cutoff)||full<cutoff&&full!=bounded)
                        throw new Exception("Erken kesilen hizalama en yakın ses seçimini değiştirdi");
                }
            }
            Check(true,"Beş ses eşlemesi ve beş karar sınırında kısa yoldan karşılaştırma tam hizalamayla aynı adayı koruyor");
        }
        static void WeakFeatures(string dir,int[] lengths){
            var bird=Fresh();var start=ThreeIntervals(lengths,0);var up=ThreeIntervals(lengths,1);var down=ThreeIntervals(lengths,-1);
            var motif=Acoustics.Hear(bird,start,"oda");
            for(int i=0;i<3;i++){bird.Time+=40;Acoustics.Hear(bird,up,"oda");}
            Check(motif.Template.SequenceEqual(start)&&motif.TemplateResidual.Any(x=>x!=0),"Bir özellik basamağından küçük güncelleme eşik altında tutuluyor");
            var store=new Store(dir);store.Save(bird);var resumed=Store.Read(store.FileName);
            for(int episode=0;episode<2;episode++){
                var sample=episode==0?up:down;
                for(int i=0;i<16;i++)foreach(var subject in new[]{bird,resumed}){
                    subject.Time+=40;Acoustics.Hear(subject,sample,"oda");
                }
                var restored=resumed.Sounds.Single();
                Check(motif.Template.SequenceEqual(sample)&&motif.Template.SequenceEqual(restored.Template)
                    &&motif.TemplateResidual.SequenceEqual(restored.TemplateResidual),"Zayıf akustik fark her iki yönde birikiyor, kayıt arasından aynı değerle çıkıyor · "+episode);
            }
            var legacy=XDocument.Load(store.FileName);legacy.Descendants("TemplateResidual").Remove();
            string path=Path.Combine(dir,"onceki.xml");legacy.Save(path);var previous=Store.Read(path);
            Check(previous.Sounds.Single().Template.SequenceEqual(start)&&previous.Sounds.Single().TemplateResidual==null,
                "Önceki biçimdeki akustik iz özgün özellikleriyle açılıyor");
            var broken=XDocument.Load(store.FileName);broken.Descendants("TemplateResidual").Single().Value="AQ==";
            path=Path.Combine(dir,"eksik.xml");broken.Save(path);bool rejected=false;
            try{Store.Read(path);}catch(InvalidDataException){rejected=true;}
            Check(rejected,"Boyu şablonla uyuşmayan kesirli öğrenme kaydı reddediliyor");
        }
        static byte[] Retime(byte[] data,bool holdBeginning){
            int n=data.Length/Acoustics.Stride;
            var frames=Enumerable.Range(0,n).SelectMany(i=>{
                int part=Math.Min(2,i/(n/3));
                if(part==(holdBeginning?0:2))return new[]{i,i};
                if(part==(holdBeginning?2:0)&&i%2!=0)return new int[0];
                return new[]{i};
            });
            return frames.SelectMany(i=>data.Skip(i*Acoustics.Stride).Take(Acoustics.Stride)).ToArray();
        }
        static void RecordedIntervals(string root){
            foreach(string name in new[]{"11680815142281915887","12851978157302391969","14695532108843169021","380873332198206097"}){
                var samples=Pcm(Path.Combine(root,name+".wav"));
                var source=Acoustics.Encode(samples).Skip(20*Acoustics.Stride).Take(80*Acoustics.Stride).ToArray();
                var legacy=File.ReadAllBytes(Path.Combine(root,name+".legacy-features.bin"));
                var resumed=Fresh();var old=Acoustics.Hear(resumed,legacy,"önce");At(resumed,40);
                Check(Acoustics.Hear(resumed,source,"sonra")==old&&resumed.Sounds.Count==1,
                    "Yeni perde ölçümü önceki sürümün aynı kayda ait ses izini tanıyor · "+name);
                var training=Retime(source,true);var held=Retime(source,false);
                var bird=Fresh();var motif=Acoustics.Hear(bird,source,"ilk");
                for(int i=0;i<10;i++){bird.Time+=45;Acoustics.Hear(bird,training,"deneyim");}
                double drift=Acoustics.Distance(motif.Template,source),transfer=Acoustics.Distance(motif.Template,held);
                Console.WriteLine("    Kayıt {0} · ilk sese uzaklık {1:F4}, yeni süre dağılımına {2:F4}, iz {3}",name,drift,transfer,bird.Sounds.Count);
                bird.Time+=45;Check(drift<.035&&bird.Sounds.Count==1&&Acoustics.Hear(bird,held,"sınama")==motif,
                    "İnsan kaydının süreleri farklı üçüncü biçimi aynı akustik izle eşleşiyor · "+name);
            }
        }
    }
}
