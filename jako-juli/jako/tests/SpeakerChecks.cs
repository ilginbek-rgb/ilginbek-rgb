using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static SpeechPrint SpeechAxis(int k,double shift=0,int frames=180){
            float[] a=new float[128];a[k]=1;a[127]=(float)shift;return SpeechPrint.From(a,frames);
        }
        static SpeakerBinding.Window SpeechWindow(Bird b,Person owner,int time,int mode=0,double sensorOffset=0){
            var sense=b.Attention.Speaker;
            double end=time+sensorOffset;
            b.Time=time;b.Fraction=0;b.PersonSeen=owner!=null;b.VisiblePerson=owner;
            for(int i=0;i<9;i++){
                if(mode==3&&i>=2&&i<=5)continue;
                sense.ViewAt(end+(i-8)*.25,owner!=null,mode==2&&i==3?null:owner,
                    mode==1?.11:.11+.10*(i%2));
            }
            return sense.Capture(b,end,2,mode==4);
        }
        static SpeakerBinding.Window TimedVoice(Bird b,Person owner,int end,bool global=false,bool periodic=false,bool shared=false,double delay=0,double sensorOffset=0){
            var s=b.Attention.Speaker;
            var values=periodic?new[]{0,1,0,0,0,1,0,0,0,1,0,0,0}:new[]{0,1,1,0,0,1,0,0,0,1,1,1,0};
            var clip=new short[3*Acoustics.Rate];
            for(int i=0;i<clip.Length;i++){
                int frame=(int)Math.Round(4*(i/(double)Acoustics.Rate-.055));
                clip[i]=(short)((i%2==0?1:-1)*(values[frame]==1?12000:300));
            }
            b.Time=end;b.Fraction=delay;b.PersonSeen=true;b.VisiblePerson=owner;
            for(int j=0;j<values.Length;j++){
                double c=.1+.2*values[j];s.ViewAt(end+delay+sensorOffset-3+j*.25,true,owner,c,global?c:.2);
            }
            return s.Capture(b,end+delay+sensorOffset,3,shared,clip);
        }
        static SpeakerBinding.Window VariedUtterance(Bird b,Person owner,int end,int id,bool shared=true,bool unrelated=false,double gain=1,int length=12,double jitter=0,double lag=.055){
            var random=new Random(4763*id+349);double[] x=new double[length+1],y=new double[length+1];
            for(int j=0;j<=length;j++)x[j]=.1+.8*random.NextDouble();
            for(int j=0;j<=length;j++)y[j]=unrelated?.1+.8*random.NextDouble():x[j];
            b.Time=end;b.Fraction=0;b.PersonSeen=true;b.VisiblePerson=owner;
            var s=b.Attention.Speaker;var clip=new short[length*Acoustics.Rate/4];
            for(int i=0;i<clip.Length;i++){
                int k=Math.Max(0,Math.Min(length,(int)Math.Round(4*(i/(double)Acoustics.Rate-lag))));
                clip[i]=(short)(gain*(i%2==0?1:-1)*Math.Exp(5+4*y[k]));
            }
            for(int j=0;j<=length;j++){
                double t=end-(length-j)*.25;
                if(j>0&&j<length)t+=jitter*(2*random.NextDouble()-1);
                s.ViewAt(t,true,owner,x[j]*.25,.2);
            }
            return s.Capture(b,end,length*.25,shared,clip);
        }
        static Person SpeakerOwner(Bird b){
            var p=new Person{Owner=true};p.SetFace(SpeechAxis(8).Cells);b.People.Add(p);b.Time=30;
            b.Attention.Recall.Enabled=b.Attention.Speaker.Enabled=true;
            b.Attention.Recall.See(b,p,p.Vector,BandTest(1));b.VisiblePerson=p;b.PersonSeen=true;
            return p;
        }
        static void MultipleSources(){
            var b=Fresh();var p=SpeakerOwner(b);var binding=b.Attention.Speaker;var f=b.Attention.Flock;
            var track=new PeerTrack{Id=10,Sight=Grey(230,100)};
            b.Time=40;f.Attend(b,new[]{track});b.Time=45;f.Attend(b,new[]{track});
            var single=f.Listening(b,new WordClock(b.ObservationTime,0,.28,3));
            Check(single!=null&&single.Shared&&f.PeerDuring(b,new WordClock(b.ObservationTime,0,.28,3)),"Tek görünür kuş ses kaynağı olasılığı olarak kalıyor");
            b.Time=46;f.Attend(b,new[]{track},2);
            Check(f.Listening(b,new WordClock(b.ObservationTime,0,.28,3))==null&&f.PeerDuring(b,new WordClock(b.ObservationTime,0,.28,3)),"Birden fazla kuşun varlığı, kimliği belirsiz olsa da korunuyor");
            b.Time=47;f.Attend(b,new PeerTrack[0]);bool overlap=f.PeerDuring(b,new WordClock(b.ObservationTime,0,.28,3));b.Time=51;
            Check(overlap&&!f.PeerDuring(b,new WordClock(b.ObservationTime,0,.28,3)),"Konuşma sürerken çıkan kuş yalnızca örtüşen zaman aralığında hesaba katılıyor");
            var known=b.Mind.Peers.Known.First();var call=new byte[PeerCall.Bands*PeerCall.Phases];
            for(int i=0;i<PeerCall.Phases;i++)call[PeerCall.Bands*i+5]=255;
            for(int i=0;i<3;i++)PeerCall.Record(known.Calls,call,10+i,6);
            var voice=SpeechAxis(0);int seed=b.Seed;var action=b.Action;
            for(int i=1;i<=3;i++)binding.Receive(b,VariedUtterance(b,p,60+35*i,i),voice,true,call);
            Check(p.Speaker.Encounters==0&&known.Calls.Single().Votes==3&&b.Mind.Peers.CallOverlap(call),
                "Tanınan kuş çağrısıyla çakışma bakıcı sesi öğretmiyor ve kuşun oy sayısını değiştirmiyor");
            for(int i=0;i<3;i++)PeerCall.Record(b.Mind.Peers.Ambient,call,20+i,12);
            Check(!b.Mind.Peers.CallOverlap(call),"Ortamda da aynı sıklıkta duyulan ses kuşa özgü sayılmıyor");
            for(int i=1;i<=3;i++)binding.Receive(b,VariedUtterance(b,p,170+35*i,i),voice,false);
            for(int i=1;i<=3;i++)binding.Receive(b,VariedUtterance(b,p,280+35*i,i),SpeechAxis(0,0,92),true);
            Check(p.Speaker.Encounters==0&&p.Speaker.ProtectedMean.Length==0,
                "Sözcük kanıtı olmayan veya çok kısa ses kalıcı aday oluşturmuyor");
            binding.Receive(b,VariedUtterance(b,p,420,1),voice,true);
            binding.Receive(b,VariedUtterance(b,p,455,2),voice,true);
            Check(p.Speaker.Mean==null&&p.Speaker.Encounters==0&&p.Speaker.ProtectedMean.Length==0&&
                p.Speaker.Evidence(voice,460,1)==0,"İki geçici örnek kalıcı ses kaydı veya hatırlama gücü oluşturmuyor");
            binding.Receive(b,VariedUtterance(b,p,490,1,gain:.5),voice,true);
            Check(p.Speaker.Mean==null,"Daha kısık sesle yinelenen ilk örnek kendi doğrulaması olamıyor");
            binding.Receive(b,VariedUtterance(b,p,525,3),SpeechAxis(0,.25),true);
            Check(p.Speaker.Encounters==2&&p.Speaker.Mean.SequenceEqual(voice.Cells)&&
                p.Speaker.Evidence(voice,531,1)==0&&b.Action==action&&b.Seed==seed,
                "Üçüncü bağımsız konuşma yalnız ilk iki örneğin ortalamasını onaylıyor, davranış seçmiyor");
            for(int i=1;i<=3;i++)binding.Receive(b,VariedUtterance(b,p,530+35*i,i),voice,true);
            Check(p.Speaker.Encounters==2,"Eğitim ve sınama kayıtları tekrar oynatıldığında karşılaşma sayılmıyor");
            binding.Receive(b,VariedUtterance(b,p,680,4),voice,true);
            Check(p.Speaker.Encounters==3&&p.Speaker.Evidence(voice,690,1)>.1,"Yeni, farklı bir konuşma sesle hatırlama eşiğine katkı veriyor");
            for(int i=5;i<=8;i++)binding.Receive(b,VariedUtterance(b,p,690+35*i,i),SpeechAxis(1),true);
            Check(p.Speaker.Encounters==3&&p.Speaker.Mean.SequenceEqual(voice.Cells),
                "Olgun ses profili görünür bir kuş varken yabancı konuşmalarla değiştirilemiyor");
        }
        static void DeferredSpeakerEvidence(){
            foreach(string order in new[]{"AABA","ABAB","BABA","ABBA","BAAB"}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                var first=SpeechAxis(0);var second=SpeechAxis(0,.35);
                for(int i=0;i<3;i++)s.Receive(b,VariedUtterance(b,p,90+35*i,i+1),
                    order[i]=='A'?first:second,true);
                Check(p.Speaker.Encounters==0&&p.Speaker.ProtectedMean.Length==0&&
                    s.Flow[VoiceResult.Deferred]==1&&s.Flow[VoiceResult.Provisional]==2,
                    "Belirsiz üçüncü kesitte ses kaydı oluşturulmuyor · "+order);
                s.Receive(b,VariedUtterance(b,p,195,3,gain:.5),order=="AABA"?SpeechAxis(9):first,true);
                Check(p.Speaker.Encounters==0,"Beklemedeki kesitin ritmi tekrar kullanılamıyor · "+order);
                s.Receive(b,VariedUtterance(b,p,230,4),order[3]=='A'?first:second,true);
                Check(order=="AABA"?p.Speaker.Encounters==2&&p.Speaker.Mean.SequenceEqual(first.Cells):
                    p.Speaker.Encounters==0&&p.Speaker.Mean==null,
                    "Yeni denetim yalnız ilk iki sesi beraber destekliyorsa öğrenme açılıyor · "+order);
            }
        }
        static void SpeakerChange(){
            foreach(double offset in new[]{.48,2.0}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                for(int i=1;i<=3;i++)s.Receive(b,VariedUtterance(b,p,40+35*i,i),SpeechAxis(0),true);
                var learned=p.Speaker.ProtectedMean.ToArray();
                for(int i=4;i<=6;i++)s.Receive(b,VariedUtterance(b,p,40+35*i,i),SpeechAxis(0,offset),true);
                Check(p.Speaker.Encounters==2&&learned.Length>0&&p.Speaker.ProtectedMean.SequenceEqual(learned)&&
                    s.Flow[VoiceResult.VerifiedMismatch]==3&&s.Flow[VoiceResult.Mismatch]==0,
                    "Yeni doğrulanmış iki örneği başka konuşmacı karıştıramıyor veya değiştiremiyor · "+offset);
                s.Receive(b,VariedUtterance(b,p,300,7),SpeechAxis(0,.12),true);
                Check(p.Speaker.Encounters==3&&p.Speaker.Mean[0]>.99,
                    "İlk konuşmacının bağımsız yeni kesiti öğrenmeyi sürdürüyor · "+offset);
            }
        }
        static void RecoverSpeaker(){
            var voice=SpeechAxis(0);var other=SpeechAxis(1);
            foreach(int mode in new[]{0,1,2,3,4,5}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                p.Speaker.Learn(other,30,1);
                for(int i=1;i<=2;i++)s.Receive(b,VariedUtterance(b,p,50+35*i,i),voice,true);
                if(mode==1)s.Clear();
                if(mode==2){s.Enabled=false;s.Expire(b);s.Enabled=true;}
                if(mode==3){b.Paused=true;s.Expire(b);b.Paused=false;}
                if(mode==4){b.Time=1020;s.Expire(b);}
                s.Receive(b,VariedUtterance(b,p,mode==4?1060:160,3),mode==5?SpeechAxis(2):voice,true);
                Check(mode==0?p.Speaker.Encounters==2&&p.Speaker.Mean.SequenceEqual(voice.Cells):
                    p.Speaker.Encounters==1&&p.Speaker.Mean.SequenceEqual(other.Cells),
                    "Tek hatalı sesin bağımsız düzeltilmesi · normal, sıfırlama, izin, duraklama, süre, uyuşmazlık · "+mode);
            }
        }
        // Six distinct opportunities in each session. The second source
        // alternates with the first, including an intentionally hard mixture.
        static void SpeakerSeries(){
            const int sessions=64;
            string[] names={"temel","ilişkisiz","tekrar","ayrı ses","geç ses","erken ses",
                "benzer ses","yakın ses","çok yakın ses"};
            double[] offsets={0,0,0,1.1,0,0,.96,.75,.54};
            for(int mode=0;mode<names.Length;mode++){
                int windows=0,established=0,mature=0;
                for(int r=0;r<sessions;r++){
                    var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                    var random=new Random(458791+73*r);
                    for(int j=0;j<6;j++){
                        int id=88000+r*10+(mode==2?0:j);
                        double lag=mode==4?.162:mode==5?-.06:.055;
                        double gain=.4+.6*random.NextDouble();
                        var window=VariedUtterance(b,p,80+35*j,id,true,mode==1,gain,16,.045,lag);
                        if(window!=null)windows++;
                        double delta=.3*(random.NextDouble()-.5)+(j%2==0?offsets[mode]:0);
                        s.Receive(b,window,SpeechAxis(0,delta),true);
                    }
                    if(p.Speaker.Encounters>=2)established++;
                    if(p.Speaker.Encounters>=3)mature++;
                }
                bool positive=mode==0||mode==4||mode==5;
                bool pass=positive?mature>=56:mode==8?established<32&&mature<16:established==0;
                Check(pass,"Ses dizisi · "+names[mode]+" · geçen kesit "+windows+"/384, iki ve üç karşılaşmaya ulaşan oturum "+
                    established+"/64 ve "+mature+"/64");
            }
        }
        static void TimingControls(){
            var b=Fresh();var s=b.Attention.Speaker;var p=new Person{Owner=true};p.SetFace(SpeechAxis(8).Cells);
            b.People.Add(p);b.Time=30;b.Attention.Recall.Enabled=s.Enabled=true;
            b.Attention.Recall.See(b,p,p.Vector,BandTest(1));b.VisiblePerson=p;b.PersonSeen=true;
            p.Speaker.Learn(SpeechAxis(4),30,1);
            // Separate seed family and twice the noise of the exploratory run.
            int stamp=120;var totals=new int[4];var rhythm=new[]{.1,.5,.3,.8};
            foreach(int count in new[]{8,12,20})for(int kind=0;kind<4;kind++){
                var data=new short[Acoustics.Rate*count/4];
                for(int seed=1;seed<=256;seed++){
                    var rnd=new Random(3347*seed+count+987213);
                    var x=new double[count+1];var y=new double[count+1];
                    for(int k=0;k<x.Length;k++)x[k]=kind==2?rhythm[k%4]:.1+.8*rnd.NextDouble();
                    for(int k=0;k<y.Length;k++)y[k]=kind==0?.1+.8*rnd.NextDouble():
                        kind==3?x[(k+3)%count]:x[k]+.16*(rnd.NextDouble()-.5);
                    stamp+=10;b.Time=stamp;
                    for(int j=0;j<=count;j++)s.ViewAt(stamp-(count-j)*.25,true,p,x[j]*.25);
                    for(int i=0;i<data.Length;i++){
                        int n=(int)Math.Round(4*(i/(double)Acoustics.Rate-.055));
                        data[i]=(short)((i%2==0?1:-1)*Math.Exp(5+4*y[n]));
                    }
                    if(s.Capture(b,stamp,count*.25,true,data)!=null)totals[kind]++;
                }
            }
            Check(totals[0]<16&&totals[1]>720&&totals[2]==0&&totals[3]<12,
                "Ses ve görüntü zamanlaması · 768'er bağımsız, uyumlu, ritmik, kaydırılmış örnekte ön elemeden geçenler "+
                String.Join(", ",totals));
        }
        static void CrossModalTiming(){
            SpeakerSamplingPhase();
            var b=Fresh();var s=b.Attention.Speaker;var p=new Person{Owner=true};p.SetFace(SpeechAxis(8).Cells);
            b.People.Add(p);b.Time=50;b.Attention.Recall.Enabled=s.Enabled=true;
            b.Attention.Recall.See(b,p,p.Vector,BandTest(1));b.VisiblePerson=p;b.PersonSeen=true;
            var pattern=SpeechAxis(4);p.Speaker.Learn(pattern,50,1);
            var changes=new[]{0,0,1,0,0,1,1,0,0};
            var clip=new short[2*Acoustics.Rate];
            for(int i=0;i<clip.Length;i++){
                int frame=(int)Math.Round(4*(i/(double)Acoustics.Rate-.055));
                clip[i]=(short)((i%2==0?1:-1)*(changes[frame]==1?12000:300));
            }
            for(int pass=0;pass<3;pass++){
                int end=100+pass*35;b.Time=end;
                for(int j=0;j<9;j++)s.ViewAt(end-2+j*.25,true,p,.1+.2*changes[j]);
                var overlap=s.Capture(b,end,2,true,clip);
                Check(overlap!=null&&overlap.Synchrony>.60&&s.Capture(b,end,2,true,new short[clip.Length])==null,
                    "Retinadaki değişim, sessizliğe karşı eşzamanlı konuşmadan ayrılıyor · "+pass);
                s.Receive(b,overlap,pass==0?SpeechAxis(7):pattern,pass!=1);
                // All passes deliberately share the same PCM. Changing
                // the decoder's speaker label cannot turn it into new audio.
                Check(p.Speaker.Encounters==1&&s.Flow[VoiceResult.Repeat]==(pass==2?1:0),
                    "İkinci kuş görünürken ses, zamanlama ve konuşma kanıtı birlikte gerekiyor · "+pass);
            }
            Check(s.Capture(b,172,2,true,clip)==null,"Gecikmiş ses penceresi eski yüz örneklerini kullanamıyor");
            Check(TimedVoice(b,p,190,true)==null&&TimedVoice(b,p,210,false,true)==null&&
                TimedVoice(b,p,230,false,true,true)==null,
                "Başın tamamındaki ortak değişim ve ritmik tekrar konuşmacıyı doğrulamıyor");
            var clean=TimedVoice(b,p,250);
            Check(clean!=null&&clean.Distinct,"Düzensiz ve eşzamanlı ses–ağız örneği kaydırmalı kontrolü geçiyor");
            s.Discard(clean);
            var fresh=VariedUtterance(b,p,285,18,true);
            s.Receive(b,fresh,pattern,true);
            Check(fresh!=null&&fresh.Distinct&&fresh.PeerVisible&&p.Speaker.Encounters==2&&
                s.Flow[VoiceResult.Learned]==1&&s.Flow.Waiting==0,
                "İkinci kuş görünürken yeni ve eşzamanlı bağımsız konuşma öğrenilebiliyor");
        }
        static void SpeakerSamplingPhase(){
            var levels=new[]{.25,.84,.11,.64,.25,.72,.37,.16,.67,.10,.53,.85,.39};
            var plain=EdgeEnvelope(levels);
            int? rhythm=null;double? score=null;int accepted=0;
            foreach(int offset in new[]{-24000,0,24000})for(int phase=0;phase<4;phase++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                var pcm=new short[plain.Length];
                for(int i=0;i<pcm.Length;i++){
                    int slot=(i+phase)%4,amplitude=Math.Abs((int)plain[i]);
                    pcm[i]=(short)(offset+(slot==0?amplitude:slot==2?-amplitude:0));
                }
                b.Time=100;b.PersonSeen=true;b.VisiblePerson=p;
                for(int j=0;j<levels.Length;j++)s.ViewAt(97+j*.25,true,p,.25*levels[j],.2);
                var window=s.Capture(b,100,3,true,pcm);
                if(window==null||!window.Measured||!window.Distinct)throw new Exception("Taşıyıcı evresi ses ve ağız eşleşmesini engelledi · "+phase);
                if(!rhythm.HasValue){rhythm=window.Rhythm;score=window.Synchrony;}
                if(window.Rhythm==rhythm&&Math.Abs(window.Synchrony-score.Value)<.00001)accepted++;
                s.Discard(window);
                var quiet=Enumerable.Repeat((short)offset,plain.Length).ToArray();
                if(SpeakerBinding.RhythmOf(quiet)!=0||s.Capture(b,100,3,true,quiet)!=null)
                    throw new Exception("Sabit mikrofon çizgisi konuşmaya kanıt oluşturdu");
            }
            Check(accepted==12,"Dört örnekleme evresi ve üç mikrofon sıfırında konuşma ritmi ve ağızla zaman eşleşmesi korunuyor");
            foreach(int level in new[]{71,501,2120,14811,32000}){
                var even=Enumerable.Range(0,48000).Select(i=>(short)(i%2==0?level:-level)).ToArray();
                if(SpeakerBinding.RhythmOf(even)!=0)throw new Exception("Düzey değişimi olmayan taşıyıcı hece ritmi oluşturdu");
            }
            Check(true,"Beş şiddette sabit kalan taşıyıcı hece ritmi oluşturmuyor");
        }
        static void SpeakerChecks(string dir){
            SpeakerDriftChecks();
            SpeakerFlowChecks();
            SpeakerSpacingChecks();
            SingleSourceChecks(dir);
            SpeakerPathChecks();
            SpeakerScoreChecks();
            SpeakerContinuityChecks();
            MultipleSources();
            PeerClockChecks();
            RecoverSpeaker();
            DeferredSpeakerEvidence();
            SpeakerChange();
            SpeakerVerificationChecks(dir);
            VoiceReviewChecks();
            VoiceConfidenceChecks(dir);
            SharedVoiceChecks();
            VoiceTransferChecks();
            VoiceFactorChecks();
            VisibleReplayChecks();
            ProposalReplayChecks();
            DelayedReplayChecks();
            VoiceReplayChecks(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"konusma"));
            SpeakerSeries();
            TimingControls();
            EdgeTimingChecks();
            DistributedTimingChecks();
            SpeechOffsetChecks();
            SpeechSupportChecks();
            CrossModalTiming();
            var bird=Fresh();var recall=bird.Attention.Recall;var binding=bird.Attention.Speaker;
            var p=new Person{Owner=true};var guest=new Person();
            bird.People.Add(p);bird.People.Add(guest);
            float[] eye=SpeechAxis(2).Cells,otherEye=SpeechAxis(3).Cells;
            p.SetFace(eye);guest.SetFace(otherEye);
            var shape=BandTest(0);var otherShape=BandTest(1);
            bird.Time=30;recall.Enabled=true;recall.See(bird,p,eye,shape);
            var voice=SpeechAxis(0);var outsider=SpeechAxis(1);
            var weak=new SpeakerTrace();weak.Learn(outsider,30,1);weak.Learn(voice,60,1);
            Check(weak.Encounters==1&&weak.Evidence(voice,65,1)==0,"Tek çelişkili örnek kayıtlı sesi değiştirmiyor");
            weak.Learn(voice,90,1);weak.Learn(voice,120,1);weak.Learn(outsider,150,1);
            Check(weak.Encounters==3&&weak.Evidence(voice,160,1)>.12&&weak.Evidence(outsider,160,1)==0,
                "Yanıltıcı ilk eşleşme üç tutarlı karşılaşmayla düzeliyor, olgunlaşan bağ tek aykırı seste bozulmuyor");
            Check(SpeechWindow(bird,p,40)==null&&p.Speaker.Encounters==0,
                "Yüz izni kendi başına konuşmacı izni vermiyor");
            binding.Enabled=true;
            Check(SpeechWindow(bird,p,50,1)==null&&SpeechWindow(bird,p,55,2)==null&&
                SpeechWindow(bird,p,60,3)==null&&SpeechWindow(bird,p,65,4)==null&&
                SpeechWindow(bird,guest,70)==null,
                "Sabit yüz, kimlik kesintisi, eksik görüntü, ortak ses ve ziyaretçi kayıt oluşturmuyor");
            var shortClip=SpeechWindow(bird,p,75);binding.Receive(bird,shortClip,SpeechAxis(0,0,65));
            var interrupted=SpeechWindow(bird,p,80);binding.Clear();binding.Receive(bird,interrupted,voice);
            var stale=SpeechWindow(bird,p,85);bird.Time+=4;binding.Receive(bird,stale,voice);
            Check(p.Speaker.Encounters==0&&SpeechPrint.From(new float[128],180)==null&&
                SpeechPrint.From(new float[127],180)==null,"Kısa, kopmuş, geç ve geçersiz konuşma gözlemleri reddediliyor");
            var first=VariedUtterance(bird,p,100,91,false);binding.Receive(bird,first,voice);binding.Receive(bird,first,voice);
            for(int t=104;t<=132;t+=4)binding.Receive(bird,VariedUtterance(bird,p,t,91,false),voice);
            Check(p.Speaker.Encounters==0&&binding.Flow[VoiceResult.Provisional]==1&&SpeechWindow(bird,null,140)==null,
                "Aynı konuşmanın tekrarı bir geçici adayı kalıcı ses izine dönüştürmüyor");
            binding.Receive(bird,VariedUtterance(bird,p,150,92,false),SpeechAxis(0,.1));
            Check(p.Speaker.Encounters==0&&binding.Flow[VoiceResult.Provisional]==2&&SpeechWindow(bird,null,160)==null,
                "İki bağımsız konuşma doğrulanmadan kaydedilmiyor ve ses tek başına yüz çağırmıyor");
            binding.Receive(bird,VariedUtterance(bird,p,175,93,false),SpeechAxis(0,-.05));
            Check(p.Speaker.Encounters==2&&SpeechWindow(bird,null,180)==null,
                "Bağımsız doğrulamada yalnız ilk iki konuşma kayda giriyor, henüz yüz geri çağrılmıyor");
            binding.Receive(bird,VariedUtterance(bird,p,200,94,false),SpeechAxis(0,-.2));
            Check(p.Speaker.Encounters==3&&p.Speaker.Mean!=null&&guest.Speaker.Encounters==0,
                "Yalnızca doğrulanmış bakıcının tutarlı konuşmaları birikiyor");
            var learned=(float[])p.Speaker.Mean.Clone();
            var link=new SoundLink{Number=432,Strength=1,Updated=172,Pairings=30};p.SoundLinks.Add(link);
            recall.Clear();var wrong=SpeechWindow(bird,null,205);
            recall.Cue(bird,205,205,432);binding.Receive(bird,wrong,outsider);p.SoundLinks.Remove(link);
            Check(recall.Activity==null&&p.Speaker.Recalls==0,
                "Çok tanıdık kelimeyi başka ses söylediğinde kelime tek başına yüz çağırmıyor");
            int seed=bird.Seed,visits=p.Visits;var choice=bird.Action;
            var probe=SpeechWindow(bird,null,220);binding.Receive(bird,probe,SpeechAxis(0,.13));
            Check(recall.Anticipation(220)>.12&&FaceModel.Similarity(recall.Activity,shape)>.12&&
                bird.VisiblePerson==null&&!bird.PersonSeen&&p.Visits==visits&&bird.Seed==seed&&bird.Action==choice&&
                p.Speaker.Recalls==1&&p.Speaker.Encounters==3&&p.Speaker.Mean.SequenceEqual(learned),
                "Sözcük olmadan tanıdık ses yüzü canlandırıyor, ziyaret, davranış ve öğrenme girdisi oluşturmuyor");
            var score=p.Speaker.Evidence(voice,300,1);
            bird.Time=221;recall.See(bird,guest,otherEye,otherShape);
            Check(p.Speaker.Checks==0&&p.Speaker.Error==0&&p.Speaker.Evidence(voice,300,1)==score&&
                p.Speaker.Mean.SequenceEqual(learned)&&guest.Vector.SequenceEqual(otherEye),
                "Ardından görünen başka bir yüz tek başına ses beklentisini cezalandırmıyor");
            binding.Receive(bird,SpeechWindow(bird,null,240),voice);
            VisibleAfterCue(bird,p,shape,240);
            Check(p.Speaker.Checks==0&&p.Speaker.Encounters==3,"Beklenen yüzü görmek tek başına ses güvenini artırmıyor");
            binding.Receive(bird,TimedVoice(bird,p,245),voice,true);
            Check(p.Speaker.Checks==1&&p.Speaker.Error<.001&&p.Speaker.Encounters==3&&
                p.Speaker.Mean.SequenceEqual(learned),"Bağımsız ikinci konuşma tahmini denetliyor, kendi eğitim girdisi olamıyor");
            var delayed=SpeechWindow(bird,null,260);bird.PersonSeen=true;binding.Receive(bird,delayed,voice);
            Check(p.Speaker.Recalls==2,"Ses çözümlenene kadar bir yüz göründüyse gerçek algı korunuyor");
            binding.Receive(bird,SpeechWindow(bird,null,280),voice);
            VisibleAfterCue(bird,p,shape,280);
            binding.Receive(bird,VariedUtterance(bird,p,285,1,false),outsider,true);
            Check(p.Speaker.Checks==2&&Near(p.Speaker.Error,.4)&&p.Speaker.Evidence(voice,300,1)<score&&
                p.Speaker.Encounters==3&&p.Speaker.Mean.SequenceEqual(learned),
                "Ayrı, görünür konuşmada akustik uyuşmazlık güveni azaltıyor, kayıtlı ses aynı kalıyor");
            binding.Receive(bird,SpeechWindow(bird,null,300),voice);
            At(bird,300.2);recall.See(bird,p,eye,shape,300.2);
            var adjacent=TimedVoice(bird,p,303,delay:.2);
            binding.Receive(bird,adjacent,voice,true);
            Check(adjacent!=null&&adjacent.Reviewable&&p.Speaker.Checks==2&&p.Speaker.Encounters==3,"İlk sesin hemen devamı bağımsız doğrulama sayılmıyor");
            binding.ViewAt(303.6,true,p,.18,.2);
            var held=VariedUtterance(bird,p,307,2,false);
            bird.Time=309;bird.Fraction=0;recall.Fade(bird);
            binding.Receive(bird,held,voice,true);
            Check(held!=null&&held.Reviewable&&p.Speaker.Checks==2&&p.Speaker.Encounters==3,
                "Sınama bittikten sonra çözülen ayrılmış ses öğrenmeye geri sızmıyor");
            binding.Receive(bird,VariedUtterance(bird,p,315,3,false),voice,true);
            Check(p.Speaker.Checks==2&&p.Speaker.Encounters==4,"Süresi geçen tahmin sonraki konuşmayı kendi sınaması olarak kullanmıyor");
            for(int i=0;i<8;i++)binding.Receive(bird,VariedUtterance(bird,p,345+35*i,3,i%2==0,gain:.6),voice,true);
            Check(p.Speaker.Encounters==4,"Tanıdık sesin aynı kaydı sekiz kez tekrarlanınca yeni öğrenme üretmiyor");
            var persisted=(float[])p.Speaker.Mean.Clone();
            var store=new Store(dir);store.Save(bird);var saved=Store.Read(store.FileName);
            var a=saved.People[0];a.Unlock();
            var xml=XDocument.Load(store.FileName);
            Check(!saved.Attention.Speaker.Enabled&&a.Speaker.Mean==null&&
                xml.Descendants("Speaker").All(n=>n.Element("Mean")==null&&n.Element("Cells")==null)&&
                a.Speaker.ProtectedMean.Length>0,"Yeniden açılışta yüz izni ses örüntüsünü açmıyor, dosyada çıplak ses vektörü yok");
            a.Speaker.Unlock();
            Check(a.Speaker.Mean.SequenceEqual(persisted)&&a.Speaker.Checks==2,
                "Konuşmacı ağırlıkları Windows hesabı korumasıyla okunabiliyor");
            a.Speaker.Lock();Check(a.Speaker.Mean==null&&a.Speaker.Evidence(voice,300,1)==0,
                "Oturum bittiğinde ses bağlantısı kullanıma kapanıyor");
            foreach(var item in xml.Descendants("Speaker").ToArray())item.Remove();
            string legacy=Path.Combine(dir,"eski-ses.xml");xml.Save(legacy);
            var old=Store.Read(legacy);
            Check(old.People[0].Speaker.Encounters==0&&old.People[0].Engram.Encounters>0,
                "Önceki yüz kaydı ses karşılaşması uydurmadan açılıyor");
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"konusma","11680815142281915887.wav");
            DecoderFlowCheck(Pcm(path));
            using(var decoder=new TurkishDecoder()){
                var audio=Pcm(path);SpeechPrint original,quiet,off,silent;
                decoder.Decode(audio,"test",true,out original);
                decoder.Decode(audio.Select(s=>(short)(s*.66)).ToArray(),"test",true,out quiet);
                decoder.Decode(audio,"test",false,out off);
                decoder.Decode(new short[32000],"test",true,out silent);
                Check(original!=null&&original.Frames>=80&&quiet!=null&&
                    FaceModel.Similarity(original.Cells,quiet.Cells)>.85&&off==null&&silent==null,
                    "Yerel konuşmacı modeli Türkçe test kaydını farklı ses düzeyinde eşliyor, izinsiz ve sessiz girdiyi almıyor");
            }
        }
    }
}
