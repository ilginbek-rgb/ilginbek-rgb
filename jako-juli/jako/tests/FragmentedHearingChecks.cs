using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // All data here is generated in memory. No capture device is opened.
        // A 2 kHz square wave gives timing fixtures a precise amplitude on
        // every sample while keeping the microphone's zero level independent.
        static short TimingSample(int index,int amplitude){return (short)((index&4)==0?amplitude:-amplitude);}
        static short[] TimingTone(int amplitude,int count){
            return Enumerable.Range(0,count).Select(i=>TimingSample(i,amplitude)).ToArray();
        }
        static void FeedChunks(Hearing ear,short[] stream,int size,int batch,double origin,
            double offset,Action<short[]> take)
        {
            var buffer=new short[640];
            int[] chunks={79,1,639,257,480,320,431,640,17};
            int at=0,index=0;
            while(at<stream.Length){
                int delivered=at;
                for(int i=0;i<batch;i++)delivered+=size>0?size:chunks[(index+i)%chunks.Length];
                delivered=Math.Min(stream.Length,delivered);
                double time=origin+delivered*SampleTime;
                while(at<delivered){
                    int n=Math.Min(delivered-at,size>0?size:chunks[index%chunks.Length]);
                    Array.Copy(stream,at,buffer,0,n);at+=n;index++;
                    ear.BeginBlock(offset+time,time,delivered-at);
                    ear.Segment(buffer,n,take);
                }
            }
        }

        // The same analysis window ends 640 samples before delivery.
        // The second packet may also contain part of the NEXT window.
        static double[][] WindowClockRows(){
            var rows=new System.Collections.Generic.List<double[]>();
            const long rate=10000000;
            foreach(int origin in new[]{100,65536,10000000})
            for(int phase=0;phase<16;phase++)
            foreach(int split in new[]{0,1,80,159,319,320,503,639})
            foreach(int level in new[]{0,1800})using(var ear=new Hearing()){
                long end=origin*rate+phase*(rate/Acoustics.Rate);
                long stamp=end+640*(rate/Acoustics.Rate);
                var input=TimingTone(level,1280);
                if(split>0){
                    ear.BeginTimedBlock(stamp,rate,0,1280-split);
                    ear.Segment(input,split,null);
                    if(ear.WindowActivity(end/(double)rate).HasValue)throw new Exception("Partial vote");
                }
                ear.BeginTimedBlock(stamp,rate,0,640-split);
                ear.Segment(input.Skip(split).Take(640).ToArray(),640,null);
                long bits=BitConverter.DoubleToInt64Bits(end/(double)rate);
                for(int d=-1;d<=1;d++){
                    bool? heard=ear.WindowActivity(BitConverter.Int64BitsToDouble(bits+d));
                    rows.Add(new[]{(double)origin,phase,split,level,d,heard.HasValue?(heard.Value?1:0):-1});
                }
            }
            return rows.ToArray();
        }
        static void WindowClockChecks(){
            var rows=WindowClockRows();
            foreach(var r in rows)if(r[5]!=(r[4]<0?-1:r[3]>0?1:0))
                throw new Exception("Window end "+string.Join(" ",r));
            Check(rows.Length==2304,"Parçalı sesle tam ses aynı 40 ms sınırında ölçülüyor, gelecek duyum erken görünmüyor");
            var input=TimingTone(1800,640);
            foreach(long hz in new long[]{3579545,10000000}){
                using(var ear=new Hearing()){
                    long stamp=100*hz+hz/25;
                    ear.BeginTimedBlock(stamp,hz,0,960);ear.Segment(input,320,null);
                    ear.BeginTimedBlock(stamp,hz,0,320);ear.Segment(input,640,null);
                    double end=stamp/(double)hz-.04;
                    if(ear.WindowActivity(end)!=true||ear.WindowActivity(end-.000001).HasValue)
                        throw new Exception("Fractional tick");
                }
            }
        }
        static void MicrophoneQueueGaps(){
            WindowClockChecks();
            foreach(double origin in new[]{10.0,10000000.0})foreach(int ready in new[]{1,8}){
                using(var ear=new Hearing()){
                    int count=0;
                    Action<short[]> take=clip=>{
                        if(!clip.SequenceEqual(TimingTone(1400,5120)))throw new Exception("Kesinti öncesi ses yeni kesite katıldı");
                        count++;
                    };
                    ear.BeginDrain(origin,1,8);
                    FeedChunks(ear,TimingTone(-1600,3901),79,3,7,0,take);
                    bool empty=ear.BeginDrain(origin+.30,0,8);
                    bool stale=ear.BeginDrain(origin+.32+SampleTime,ready,8);
                    bool resumed=ear.BeginDrain(origin+.32+SampleTime+.04,1,8);
                    FeedChunks(ear,TimingTone(1400,5120),79,3,9,0,take);
                    ear.Finish(take);
                    Check(!empty&&!stale&&resumed&&count==1,
                        "Kapasiteyi aşan mikrofon boşluğu önceki sesi ve yarım pencereyi yeni sesle birleştirmiyor · "+origin+" / "+ready);
                }
                using(var ear=new Hearing()){
                    ear.BeginDrain(origin,1,8);
                    Check(ear.BeginDrain(origin+.32,ready,8),"Tam sekiz tamponluk sürede teslim edilen ses korunuyor · "+origin+" / "+ready);
                }
            }
        }
        static void MicrophoneListeningBoundary(){
            var old=TimingTone(-1800,640);
            var current=TimingTone(1400,640);
            var straddling=old.Take(320).Concat(current.Take(320)).ToArray();
            int paths=0;
            foreach(bool gap in new[]{false,true})for(int ready=0;ready<=8;ready++)
            foreach(int batch in new[]{1,3,8}){
                if(gap&&ready==0)continue;
                using(var ear=new Hearing()){
                    if(gap){
                        ear.UnusablePrefix(true,8,8,false);
                        if(ear.UnusablePrefix(true,2,8,false)!=0)throw new Exception("Test akışı kurulamadı");
                    }else ear.UnusablePrefix(false,3,8,false);
                    int clips=0;
                    Action<short[]> take=clip=>{
                        if(!clip.SequenceEqual(TimingTone(1400,6400)))throw new Exception("Dinleme sınırı ses kesitine karıştı");
                        clips++;
                    };
                    int skip=ear.UnusablePrefix(true,ready,8,gap);
                    for(int i=skip;i<ready;i++)ear.Segment(old,640,take);
                    int partial=ready<8?1:0;
                    for(int drained=0;drained<10+partial;){
                        ear.UnusablePrefix(true,0,8,false);
                        int count=Math.Min(batch,10+partial-drained);
                        skip=ear.UnusablePrefix(true,count,8,false);
                        for(int i=skip;i<count;i++)ear.Segment(drained+i<partial?straddling:current,640,take);
                        drained+=count;
                    }
                    ear.Finish(take);
                    if(clips!=1)throw new Exception("Yeni dinleme aralığının ilk temiz sesi kayboldu");
                    paths++;
                }
            }
            Check(paths==51,"51 tampon düzeninde dinleme sınırını aşan ses eleniyor ve sonraki ilk temiz kesit korunuyor");
        }
        static void MicrophoneWindowChecks(){
            var tone=TimingTone(1900,640);
            var quiet=new short[640];
            Action<short[]> ignore=clip=>{};
            foreach(int hz in new[]{25,60,120})using(var ear=new Hearing()){
                const double origin=1000;
                ear.BeginBlock(origin,0,0);ear.Segment(tone,639,ignore);
                if(ear.WindowActivity(origin).HasValue)throw new Exception("Yarım pencere duyum üretti");
                ear.BeginBlock(origin+SampleTime,0,0);ear.Segment(tone,1,ignore);
                int windows=0;
                for(int tick=1;tick<=hz;tick++){
                    double elapsed=tick/(double)hz;
                    ear.Pump(true,ignore);
                    int due=(int)Math.Floor(elapsed*25+1e-10);
                    while(windows<due){
                        windows++;
                        ear.BeginBlock(origin+.04*windows,0,0);
                        ear.Segment(windows<=14?tone:quiet,640,ignore);
                    }
                    if(ear.WindowActivity(origin+elapsed)!=(due<=14))throw new Exception("Ölçümler arasında yapay ses kenarı");
                }
                Check(!ear.WindowActivity(origin+1.081).HasValue,
                    "Kesintisiz ses boş ekran adımlarında kapanmıyor, ölçüm gecikince belirsizleşiyor · "+hz);
            }
            using(var ear=new Hearing()){
                ear.BeginBlock(100,0,640);ear.Segment(tone,640,ignore);
                ear.BeginBlock(100,0,0);ear.Segment(quiet,640,ignore);
                Check(ear.Activity&&ear.WindowActivity(100)==false&&!ear.WindowActivity(99.9).HasValue,
                    "Tek teslimde biten ses panelde duyulmuş sayılıyor, son sessiz pencere güncel görsel duyumla eşleşiyor");
                ear.UnusablePrefix(false,0,8,false);
                Check(!ear.WindowActivity(100).HasValue,"Dinlemeye ara verilince tutulmuş son ölçüm kapanıyor");
            }
        }
        static void OffsetHearingChecks(){
            int paths=0;
            foreach(int bias in new[]{-14000,0,14000})foreach(int size in new[]{640,0}){
                using(var ear=new Hearing()){
                    int events=0;
                    var silence=Enumerable.Repeat((short)bias,640*12).ToArray();
                    FeedChunks(ear,silence,size,3,7,0,clip=>events++);
                    bool? heard=ear.WindowActivity(7+silence.Length*SampleTime);
                    ear.Finish(clip=>events++);
                    if(events!=0||heard!=false||ear.Activity||ear.DisplayRms!=0)
                        throw new Exception("Sabit mikrofon düzeyi oda sesi sayıldı · "+bias);
                }
                foreach(int gap in new[]{4480,5120,5480})foreach(int phase in new[]{0,319,637}){
                    int first=6700+phase,second=first+gap,end=second+8700;
                    var pcm=new short[end+6400];
                    for(int i=0;i<pcm.Length;i++){
                        bool voice=i<first||i>=second&&i<end;
                        pcm[i]=TimingSample(i,voice?1280:45);
                    }
                    var cuts=new System.Collections.Generic.Queue<short[]>();
                    var times=new System.Collections.Generic.Queue<double>();
                    using(var reference=new Hearing()){
                        FeedChunks(reference,pcm,640,1,7,0,clip=>{
                            cuts.Enqueue(clip);times.Enqueue(reference.BlockEnd-reference.TailSeconds);
                        });
                    }
                    if(cuts.Count!=(gap>=5120?2:1))throw new Exception("Sıfır merkezli karşılaştırma akışı ayrışmadı");
                    using(var ear=new Hearing()){
                        FeedChunks(ear,pcm.Select(x=>(short)(x+bias)).ToArray(),size,3,7,0,clip=>{
                            if(cuts.Count==0||!cuts.Dequeue().SequenceEqual(clip.Select(x=>(short)(x-bias)))||
                                !Near(times.Dequeue(),ear.BlockEnd-ear.TailSeconds))
                                throw new Exception("Mikrofon sıfırı kesiti veya ses saatini değiştirdi");
                        });
                    }
                    if(cuts.Count!=0)throw new Exception("Ofsetli akışta ses kesiti kayboldu");
                    paths++;
                }
            }
            Check(paths==54,"54 oda sesi dizisinde mikrofonun sabit kayması duyulan aralıkları ve ham örneklerin zamanını değiştirmiyor");
        }
        static void FragmentedHearingChecks(){
            OffsetHearingChecks();
            MicrophoneQueueGaps();
            MicrophoneListeningBoundary();
            MicrophoneWindowChecks();
            int paths=0,inside=0;
            int[] sizes={640,639,480,320,160,80,79,1,0};
            foreach(int size in sizes)foreach(int batch in new[]{1,3,8})foreach(int gap in new[]{0,4480,5120}){
                const double origin=100.13,offset=3000000;
                int length=gap==0?16000:32000+gap;
                var stream=new short[length+5120];
                for(int i=0;i<length;i++)if(i<16000||i>=16000+gap)stream[i]=TimingSample(i,1800+i%47);
                int calls=0;
                using(var ear=new Hearing()){
                    FeedChunks(ear,stream,size,batch,origin,offset,clip=>{
                        int from=calls==0?0:16000+gap;
                        int count=gap==5120?16640:length+640;
                        double end=ear.BlockEnd-offset-ear.TailSeconds;
                        double word=ear.Timing(clip.Length*SampleTime).EndOf(TimedSymbol('x',.04,.12));
                        if(clip.Length!=count||!Near(end,origin+(from+count)*SampleTime)||
                            !Near(word,origin+from*SampleTime+.12))
                            throw new Exception("Parçalı işitme saati "+size+" / "+gap);
                        for(int k=0;k<count;k++)if(clip[k]!=stream[from+k])throw new Exception("Ses örneği kayıp veya çift");
                        if(ear.TailSeconds>.28)inside++;
                        calls++;
                    });
                }
                if(calls!=(gap==5120?2:1))throw new Exception("Kısa veya tam sessizlik yanlış bölündü");
                paths++;
            }
            Check(paths==81&&inside>0,"81 parçalı ses akışında 280 ms ve 320 ms ara, tampon içi bitiş ve sözcük saati korunuyor");
            FragmentedHearingLimits(sizes);
            LongSoundBoundary();
            LongHearingChecks();
            FragmentedHearingPartners(sizes);
            FragmentedPauseEdges();
            HearingEdgeChecks();
        }

        // Delivery boundaries may cut right through both edges of a pause.
        // Compare the resulting clips to the same stream in 640-sample blocks.
        static void FragmentedPauseEdges(){
            int checks=0;
            foreach(int gap in new[]{4480,5119,5120,5121,5440,5759,5760})
            for(int phase=0;phase<640;phase+=10){
                int first=16000+phase,second=first+gap;
                var stream=new short[second+16000+6400];
                for(int i=0;i<stream.Length;i++)if(i<first||i>=second&&i<second+16000)stream[i]=TimingSample(i,1800);
                var expected=new System.Collections.Generic.Queue<short[]>();
                var ends=new System.Collections.Generic.Queue<double>();
                using(var ear=new Hearing()){
                    FeedChunks(ear,stream,640,1,100,11000,clip=>{
                        expected.Enqueue(clip);ends.Enqueue(ear.BlockEnd-ear.TailSeconds);
                    });
                }
                if(expected.Count!=(gap>=5120?2:1))
                    throw new Exception("Sessizlik denetimi");
                using(var ear=new Hearing()){
                    FeedChunks(ear,stream,0,8,100,11000,clip=>{
                        if(expected.Count==0||!expected.Dequeue().SequenceEqual(clip)||
                            !Near(ends.Dequeue(),ear.BlockEnd-ear.TailSeconds))
                            throw new Exception("Paket sınırı sesin içeriğini veya bitişini değiştirdi");
                    });
                }
                if(expected.Count!=0)throw new Exception("Kısmi pakette kaybolan kesit");
                checks++;
            }
            Check(checks==448,"64 farklı başlangıç ve yedi ara süresinde karışık paketler ile tam paketler aynı içeriği ve saati veriyor");
        }

        static void FragmentedHearingLimits(int[] sizes){
            int runs=0;
            foreach(int size in sizes){
                // Near-threshold input after the same period of background noise.
                var weak=new short[9600+16000+5120];
                for(int i=0;i<25600;i++)weak[i]=TimingSample(i,i<9600?100:255);
                using(var ear=new Hearing()){
                    int events=0;
                    FeedChunks(ear,weak,size,3,11,0,clip=>{
                        if(clip.Length!=18560||clip.Count(x=>Math.Abs(x)==255)!=16000||clip.Count(x=>Math.Abs(x)==100)!=1920)
                            throw new Exception("Gürültü tabanı veya ön tampon");
                        events++;
                    });
                    if(events!=1)throw new Exception("Parça sayısı zayıf sesi bastırdı");
                }
                var stream=new short[224000+5120];
                for(int i=0;i<224000;i++)stream[i]=TimingSample(i,1700+i%101);
                using(var ear=new Hearing()){
                    int at=0,calls=0;
                    FeedChunks(ear,stream,size,8,100.13,11000,clip=>{
                        double stop=ear.BlockEnd-ear.TailSeconds-11000;
                        double word=ear.Timing(clip.Length*SampleTime).EndOf(TimedSymbol('x',.04,.12));
                        if(!Near(word,100.13+at*SampleTime+.12)||!Near(stop,100.13+(at+clip.Length)*SampleTime))
                            throw new Exception("Uzun ses bölme zamanı");
                        for(int j=0;j<clip.Length;j++)if(clip[j]!=stream[at++])throw new Exception("Uzun ses örnek sırası");
                        calls++;
                    });
                    if(at!=224640||calls!=3)throw new Exception("Uzun ses korunmadı");
                }
                using(var ear=new Hearing()){
                    int calls=0;
                    var voice=TimingTone(1500,16000);
                    Action<short[]> take=clip=>{
                        if(clip.Length!=16640||!clip.Take(16000).SequenceEqual(voice)||clip.Skip(16000).Any(x=>x!=0))
                            throw new Exception("Sessizlik sonu");
                        calls++;
                    };
                    FeedChunks(ear,voice,size,1,7,0,take);
                    FeedChunks(ear,new short[5119],size,1,8,0,take);
                    if(calls!=0)throw new Exception("Bir örnek erken bölündü");
                    FeedChunks(ear,new short[1],size,1,8+5119*SampleTime,0,take);
                    if(calls!=1)throw new Exception("Tam sessizlikte bölünmedi");
                }
                foreach(int count in new[]{2879,2880,3199,3200,3201}){
                    using(var ear=new Hearing()){
                        int calls=0;
                        Action<short[]> take=clip=>{
                            if(clip.Length!=count||ear.TailSeconds!=0)throw new Exception("Son kısmi pencere");
                            calls++;
                        };
                        FeedChunks(ear,TimingTone(1100,count),size,3,7,0,take);
                        ear.Finish(take);ear.Finish(take);
                        if(calls!=(count>=2880?1:0))throw new Exception("Son pencere iki kez öğrenildi veya kayboldu");
                    }
                }
                using(var ear=new Hearing()){
                    int calls=0;
                    Action<short[]> take=clip=>{
                        if(clip.Length!=16640||!clip.Take(16000).SequenceEqual(TimingTone(1500,16000))||
                            clip.Skip(16000).Any(x=>x!=0))throw new Exception("Kesilen ses yeni akışa karıştı");
                        calls++;
                    };
                    FeedChunks(ear,TimingTone(-1200,4159),size,3,7,0,take);
                    ear.Pump(false,take);
                    if(ear.Activity)throw new Exception("Kesilen etkinlik");
                    var after=new short[21120];for(int i=0;i<16000;i++)after[i]=TimingSample(i,1500);
                    FeedChunks(ear,after,size,8,10,0,take);
                    if(calls!=1)throw new Exception("Kesinti sonrası toparlanma");
                }
                runs++;
            }
            Check(runs==9,"Dokuz paket düzeninde zayıf ses, uzun kesit, 5119/5120 örnek, akış sonu ve dinleme kesintisi ayrılıyor");
        }

        static void LongSoundBoundary(){
            int paths=0;
            foreach(int bias in new[]{-12000,0,12000})
            foreach(int polarity in new[]{-1,1})
            foreach(int quietHop in new[]{11,24,39})
            foreach(int size in new[]{640,0}){
                int quietStart=5*Acoustics.Rate+quietHop*Acoustics.Hop;
                var stream=new short[Hearing.PhraseLimit+4*Hearing.Samples];
                for(int i=0;i<stream.Length;i++){
                    int amplitude=i>=quietStart&&i<quietStart+Acoustics.Hop?1400:3600;
                    double phase=3*Math.PI*(i%(2*Acoustics.Hop))/Acoustics.Hop;
                    stream[i]=(short)(bias+polarity*(int)Math.Round(amplitude*Math.Sin(phase)));
                }
                using(var ear=new Hearing()){
                    int at=0,calls=0;
                    Action<short[]> take=clip=>{
                        if(calls++==0&&clip.Length!=quietStart+Acoustics.Hop/2)
                            throw new Exception("Mikrofonun sıfır düzeyi uzun sesin kesildiği yeri değiştirdi");
                        for(int j=0;j<clip.Length;j++)
                            if(clip[j]!=stream[at++])throw new Exception("Kesim ses örneklerini değiştirdi");
                    };
                    FeedChunks(ear,stream,size,3,7,0,take);
                    ear.Finish(take);
                    if(calls!=2||at!=stream.Length)throw new Exception("Kesimden sonra sesin kalanı kayboldu");
                }
                paths++;
            }
            Check(paths==36,"Uzun sesin en zayıf aralığı üç mikrofon sıfır düzeyinde, her iki kutupta ve iki paket düzeninde aynı kalıyor");
        }

        static void FragmentedHearingPartners(int[] sizes){
            int runs=0;
            foreach(int size in sizes)foreach(int arrival in new[]{-1,0,1})foreach(int gap in new[]{-1,0,1}){
                var b=Fresh();var p=SpeakerOwner(b);var id=new PeopleMemory();
                b.Attention.Speaker.Enabled=false;
                for(int pass=0;pass<2;pass++){
                    double origin=100.13+pass*(30+gap*SampleTime),offset=3000000;
                    id.NoFace();
                    for(int f=0;f<3;f++){
                        double seen=origin+.5+arrival*SampleTime+f*.25;
                        At(b,seen);id.Frame(b,p.Vector,.25,null,offset+seen);
                    }
                    At(b,origin+1.32);b.VisiblePerson=id.Current;b.PersonSeen=true;
                    var stream=new short[21120];for(int i=0;i<16000;i++)stream[i]=TimingSample(i,1500);
                    using(var ear=new Hearing()){
                        FeedChunks(ear,stream,pass==0?640:size,8,origin,offset,clip=>{
                            double duration=clip.Length*SampleTime,end=ear.BlockEnd-ear.TailSeconds;
                            var overlap=id.During(p,end,duration);
                            b.Mind.Language.Learn(b,new[]{TimedSymbol('a',.2,.36),TimedSymbol('b',.5,.75),
                                TimedSymbol('c',.82,.96)},new double[LanguageMemory.Dimensions],b.ObservationTime,
                                "t",p,overlap:overlap,clock:ear.Timing(duration));
                        });
                    }
                }
                var c=MixedWord(b,'c');
                if(p.SoundLinks.Count!=(arrival>0?1:2)||p.SoundLinks.Any(l=>l.Number==MixedWord(b,'a').Voice.Number)||
                    p.SoundLinks.Any(l=>l.Pairings!=(gap<0?1:2))||c.Voice.Heard!=2||
                    !Near(p.SoundLinks.Single(l=>l.Number==c.Voice.Number).LastExposure,131.09+gap*SampleTime))
                    throw new Exception("Paket boyutu yüz ve sözcük bağını değiştirdi "+size+" / "+arrival+" / "+gap);
                runs++;
            }
            Check(runs==81,"81 yapay kişi ve sözcük dizisinde bir örneklik görünme ve tekrar farkı farklı tamponlarda korunuyor");
        }
    }
}
