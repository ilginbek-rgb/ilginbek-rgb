using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum CueScene { Clear, Flash, Coincidence, Step, Unrelated, SharedMotion, Rhythm, Stranger, Missing, Shifted }

        // The nuisance frame is selected without looking at either signal.
        // All modes consume the same random sequence. Repeating a delivery
        // cannot change the amount of information in that observation.
        static SpeakerBinding.Window CueWindow(Bird b,Person p,int end,int id,int length,CueScene scene,
            bool shared=true,bool duplicate=false,double offset=0){
            var r=new Random(unchecked(193771+1009*id+89*length));
            var s=b.Attention.Speaker;
            int fault=2+r.Next(length-4);
            var x=new double[length+1];var y=new double[length+1];
            var control=new double[length+1];var times=new double[length+1];
            b.Time=end;b.Fraction=0;b.VisiblePerson=p;b.PersonSeen=true;
            for(int i=0;i<=length;i++){
                double a=.14+.67*r.NextDouble(),other=.14+.67*r.NextDouble();
                double noise=(r.NextDouble()-.5)*.07;
                double jitter=(r.NextDouble()-.5)*.042;
                times[i]=end+offset+(i-length)*.25+(i==0||i==length?0:jitter);
                control[i]=.16+.012*r.NextDouble();
                if(scene==CueScene.Rhythm&&i>=4)a=x[i-4];
                x[i]=a;y[i]=(scene==CueScene.Unrelated?other:a)+noise;
                if(scene==CueScene.Coincidence||scene==CueScene.Step){
                    bool high=scene==CueScene.Step?i>=fault:i==fault;
                    x[i]=(high?.88:.14)+.045*a;
                    y[i]=(high?.88:.14)+.06*other;
                }
            }
            if(scene==CueScene.Shifted)for(int i=0;i<=length;i++)y[i]=x[(i+3)%length];
            for(int i=0;i<=length;i++){
                double mouth=.25*x[i],refLevel=control[i];
                if(scene==CueScene.SharedMotion)refLevel=mouth;
                if(i==fault&&scene!=CueScene.Clear&&scene!=CueScene.Coincidence&&
                    scene!=CueScene.Step&&scene!=CueScene.SharedMotion){
                    mouth+=.32;refLevel+=.31;
                }
                bool seen=scene!=CueScene.Missing||i!=fault;
                var owner=seen&&(scene!=CueScene.Stranger||i!=fault)?p:null;
                s.ViewAt(times[i],seen,owner,mouth,refLevel);
                if(duplicate)s.ViewAt(times[i],seen,owner,mouth,refLevel);
            }
            return s.Capture(b,end+offset,length*.25,shared,EdgeEnvelope(y));
        }

        static int[] DistributedTimingSweep(int seed,int count){
            int[] totals=new int[Enum.GetValues(typeof(CueScene)).Length];
            foreach(CueScene scene in Enum.GetValues(typeof(CueScene))){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                foreach(int length in new[]{12,16,20})for(int j=0;j<count;j++){
                    var w=CueWindow(b,p,100+10*((length-12)*count+j),seed+j,length,scene,true,j%2==0);
                    if(w!=null&&w.Distinct)totals[(int)scene]++;
                    s.Discard(w);
                }
                if(s.Flow.Started!=3*count||Ended(s.Flow)!=s.Flow.Started||s.Flow.Waiting!=0||
                    p.Speaker.Encounters!=0||b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0)
                    throw new Exception("Kesit sayımı veya karar değişti "+scene);
            }
            Console.WriteLine("    Görsel kesinti · her koşul {0} · {1}",3*count,String.Join(", ",totals));
            return totals;
        }

        // Test the whole path with one pre-existing pairing as well as
        // a fresh profile. No acoustic template from the real bird is used.
        static int[] CueHistories(int seed,int count){
            var scenes=new[]{CueScene.Clear,CueScene.Flash,CueScene.Coincidence,CueScene.Step,
                CueScene.Unrelated,CueScene.Flash};
            var totals=new int[scenes.Length];
            for(int mode=0;mode<scenes.Length;mode++)for(int j=0;j<count;j++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                if(j%2==1)p.Speaker.Learn(SpeechAxis(0),40,1);
                var original=p.Speaker.ProtectedMean;
                for(int k=0;k<6;k++){
                    int id=seed+97*j+(mode==5?0:k);
                    var w=CueWindow(b,p,100+k*35,id,16,scenes[mode],j%4<2,k%2==0,1073741821.3);
                    var v=SpeechAxis(0,.025*(k-2));
                    s.Receive(b,w,v,true);s.Receive(b,w,v,true);
                }
                var trained=p.Speaker.ProtectedMean;
                s.Receive(b,SpeechWindow(b,null,320,sensorOffset:1073741821.3),SpeechAxis(1),true);
                if(p.Speaker.Recalls!=0)throw new Exception("Farklı ses yüz çağırdı");
                s.Receive(b,SpeechWindow(b,null,340,sensorOffset:1073741821.3),SpeechAxis(0),true);
                if(p.Speaker.Recalls==1&&b.Attention.Recall.Anticipation(340)>.12)totals[mode]++;
                if(p.Speaker.ProtectedMean!=trained||p.Speaker.Checks!=0||p.Engram.Tests!=0||
                    s.Flow.Started!=8||Ended(s.Flow)!=8||s.Flow.Waiting!=0||b.Seed!=77||
                    b.Action!=Act.Bakiniyor||b.VocalMotif!=0||b.PersonSeen||b.VisiblePerson!=null)
                    throw new Exception("Sesten hatırlama eğitim, kişi varlığı veya tepki üretti");
                if(mode==5&&p.Speaker.Encounters>(j%2==0?0:2))
                    throw new Exception("Aynı kesit birden çok kez öğrenildi");
                if(mode>=2&&mode<=4&&original!=p.Speaker.ProtectedMean)
                    throw new Exception("Tek sıçrama veya bağımsız ses ağırlığı değiştirdi "+scenes[mode]+" / "+j);
            }
            Console.WriteLine("    Yüzü sesle hatırlama · grup başına {0} oturum · {1}",count,String.Join(", ",totals));
            return totals;
        }

        // Give both streams a very loud common impulse, then vary the
        // surrounding movements independently or coherently. Only the
        // evidence outside the peak can distinguish the paired trials.
        static void DominantFrameChecks(){
            var rates=new int[8];double[] scales={.04,.12,.20,.28};
            var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
            int end=100;
            foreach(int length in new[]{10,14,18})for(int id=0;id<128;id++)for(int mode=0;mode<8;mode++){
                var rng=new Random(595711+id*5993+length*677);
                int pos=2+rng.Next(length-4);var sound=new double[length+1];
                double noise=scales[mode%4];end+=10;b.Time=end;b.PersonSeen=true;b.VisiblePerson=p;
                for(int i=0;i<=length;i++){
                    double h=i==pos?.74:.10,visible=rng.NextDouble(),other=rng.NextDouble();
                    sound[i]=h+noise*(mode<4?other:visible);
                    s.ViewAt(end-.25*(length-i),true,p,.25*(h+noise*visible),.16);
                }
                var w=s.Capture(b,end,.25*length,true,EdgeEnvelope(sound));
                if(w!=null&&w.Distinct)rates[mode]++;
                s.Discard(w);
            }
            Console.WriteLine("    Tek tepe · bağımsız ve birlikte değişen çevre · "+String.Join(", ",rates));
            Check(rates[0]+rates[1]+rates[2]+rates[3]<65&&rates[5]+rates[6]+rates[7]>1080&&
                s.Flow.Started==3072&&Ended(s.Flow)==3072&&s.Flow.Waiting==0,
                "Baskın anın dışındaki ses ve görüntü değişimleri 3.072 kesitte ayrıca sınanıyor");
        }

        // Keep one camera exposure coincident with an acoustic excursion.
        // On the same background vary whether the smaller changes away
        // from that exposure carry timing information of their own.
        static SpeakerBinding.Window ModulatedClip(Bird b,Person p,int end,int length,int seed,
            int scene,bool linked,int copies=1){
            var r=new Random(unchecked(seed+1013*length));
            int pos=2+r.Next(length-4);var sound=new double[length+1];
            b.Time=end;b.PersonSeen=true;b.VisiblePerson=p;
            var s=b.Attention.Speaker;
            for(int i=0;i<=length;i++){
                double a=r.NextDouble()-.5,c=r.NextDouble()-.5;
                double level=.21,noise=.11;
                if(scene<=1){
                    level+=.21*(i%2);noise=scene==0?.08:.14;
                    if(i==pos)level=i%2==0?.94:.90;
                }else if(scene<=3){
                    noise=scene==2?.39:.49;level=i==pos?.83:.29;
                }else{
                    noise=scene==4?.38:.62;level=.5;
                }
                sound[i]=level+noise*(linked?a:c)+.018*(r.NextDouble()-.5);
                double visual=.25*(level+noise*a);
                for(int k=0;k<copies;k++)s.ViewAt(end-.25*(length-i),true,p,visual,.16);
            }
            return s.Capture(b,end,.25*length,true,EdgeEnvelope(sound));
        }

        static void ModulatedSweep(int seed,int count){
            var usable=new int[12];
            for(int mode=0;mode<usable.Length;mode++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                int end=40;
                foreach(int length in new[]{10,14,18})for(int j=0;j<count;j++){
                    end+=10;
                    var w=ModulatedClip(b,p,end,length,seed+823*j,mode%6,mode>=6);
                    if(w!=null&&w.Distinct&&!w.TimingConflict)usable[mode]++;
                    s.Discard(w);
                }
                if(s.Flow.Waiting!=0||Ended(s.Flow)!=3*count||p.Speaker.Encounters!=0)
                    throw new Exception("Kesit sayısı veya kişi izi değişti");
            }
            Console.WriteLine("    Değişen arka plan · koşul başına "+(3*count)+" · "+String.Join("/",usable));
            Check(usable[0]+usable[1]<count/2&&usable[2]+usable[3]<count&&usable[4]+usable[5]<count/3,
                "Ritmik zemin, farklı gürültü düzeyleri ve bağımsız sesler ayrı sınanıyor");
            int retained=0;
            for(int k=6;k<12;k++)retained+=usable[k];
            Check(retained>=17*count,"Sıçramanın dışına yayılan ses ve ağız uyumu korunuyor");
        }

        static void ModulatedSession(int seed,int count){
            var learned=new int[4];var proposals=new long[4];var valid=new int[4];var calls=new int[4];
            for(int mode=0;mode<4;mode++)for(int j=0;j<count;j++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                for(int k=0;k<6;k++){
                    var w=ModulatedClip(b,p,110+35*k,10+4*(k%3),seed+823*j+9137*k,mode%2,mode>=2,1+k%3);
                    if(w!=null&&w.Distinct&&!w.TimingConflict)valid[mode]++;
                    var v=SpeechAxis(0,.02*(k-2));
                    s.Receive(b,w,v,true);s.Receive(b,w,v,true);
                }
                proposals[mode]+=s.Flow[VoiceResult.Provisional];
                if(p.Speaker.Encounters>=3)learned[mode]++;
                s.Receive(b,SpeechWindow(b,null,340),SpeechAxis(0),true);
                if(p.Speaker.Recalls==1)calls[mode]++;
                if(Ended(s.Flow)!=7||s.Flow.Waiting!=0||s.Flow.Started!=7||b.Seed!=77||
                    b.Action!=Act.Bakiniyor||b.VocalMotif!=0||b.PersonSeen||b.VisiblePerson!=null)
                    throw new Exception("Yinelenen ölçüm veya eylem değişikliği");
            }
            Console.WriteLine("    "+count+" oturum · uyum "+String.Join("/",valid)+" · ilk "+String.Join("/",proposals)+
                " · öğrenme "+String.Join("/",learned)+" · hatırlama "+String.Join("/",calls));
            Check(learned[0]+learned[1]<=2&&calls[0]+calls[1]<=2&&proposals[0]+proposals[1]<count,
                "Sabit ritmin üzerinde tek ortak sıçrama, farklı konuşmaların yerini tutmuyor");
            Check(learned[2]==count&&learned[3]==count&&calls[2]==count&&calls[3]==count,
                "Sıçrama dışındaki uyum kalıcı ses izine ve daha sonra yüzü hatırlamaya ulaşabiliyor");
        }

        static void ModulatedReview(){
            int conflicts=0,blocked=0,recovered=0,stable=0;
            for(int j=0;j<32;j++){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var original=p.Speaker.ProtectedMean;
                VisibleAfterCue(b,p,BandTest(1),200);
                var w=ModulatedClip(b,p,205,12,827023+j*929,j%2,false,2);
                bool conflict=w!=null&&w.Distinct&&w.TimingConflict;
                s.Receive(b,w,SpeechAxis(0),true);
                if(!conflict)continue;
                conflicts++;
                if(p.Speaker.Checks==0&&s.Flow[VoiceResult.WeakTiming]==1&&
                    p.Speaker.Encounters==3&&p.Speaker.ProtectedMean==original)blocked++;
                var next=ModulatedClip(b,p,208,10,399091+j*701,j%2,true);
                s.Receive(b,next,SpeechAxis(0),true);
                if(p.Speaker.Checks==1&&s.Flow.Compatible==1&&p.Speaker.ProtectedMean==original)recovered++;
                var mature=TrainingVoice(out p);var m=mature.Attention.Speaker;
                original=p.Speaker.ProtectedMean;double last=p.Speaker.Last;
                w=ModulatedClip(mature,p,205,12,827023+j*929,j%2,false);
                m.Receive(mature,w,SpeechAxis(0,.1),true);
                if(p.Speaker.Last==last&&p.Speaker.ProtectedMean==original&&p.Speaker.Encounters==3&&
                    m.Flow[VoiceResult.WeakTiming]==1)stable++;
            }
            Check(conflicts>=26&&blocked==conflicts&&stable==conflicts&&recovered==conflicts,
                "Tek sıçramaya dayanan uyum bilinen sesi veya yüz beklentisini doğrulamıyor, sonraki bağımsız kesit kullanılabiliyor · "+conflicts);
        }

        static SpeakerBinding.Window IntervalClip(Bird b,Person p,double end,int n,int seed,
            double modulation,int mode,bool shared=true,int copies=1,double offset=0,bool review=false){
            var r=new Random(seed);
            var t=new double[n+1];var lips=new double[n+1];var level=new double[n+1];
            t[0]=.11;
            for(int j=1;j<=n;j++){
                double dt=.22+.26*r.NextDouble(),x=2*r.NextDouble()-1,y=2*r.NextDouble()-1;
                t[j]=t[j-1]+dt;
                // Directions are independent. Temporal evidence concerns
                // the magnitude of change within each channel.
                double signX=r.Next(2)==0?-1:1,signY=r.Next(2)==0?-1:1;
                lips[j]=lips[j-1]+signX*dt*(1+modulation*x);
                // Independent, matched, opposite or weakly noisy rates.
                double sound=mode==0?y:mode==1?x:mode==2?-x:.92*x+.08*y;
                level[j]=level[j-1]+signY*dt*(1+modulation*sound);
            }
            return ChangeWindow(b,p,end,seed,t,lips,level,shared,copies,offset,review);
        }

        static SpeakerBinding.Window LevelClip(Bird b,Person p,double end,int n,int seed,
            double modulation,int mode,bool rate,bool shared=true,int copies=1,double offset=0,bool review=false,bool gradual=false){
            var r=new Random(seed);
            var t=new double[n+1];var lips=new double[n+1];var level=new double[n+1];
            int split=3+r.Next(n-5);
            bool rising=r.Next(2)==0;
            double scale=2+2*r.NextDouble();
            t[0]=.11;
            for(int j=1;j<=n;j++){
                t[j]=t[j-1]+.22+.26*r.NextDouble();
                double x=2*r.NextDouble()-1,y=2*r.NextDouble()-1;
                // The same change of scale in both channels, but only
                // some histories share the smaller variations within it.
                double mix=gradual?AviaryGeometry.Smooth(-2,2,j-split-.5):(j>split?1:0);
                double step=1+(scale-1)*(rising?mix:1-mix);
                if(rate)step*=t[j]-t[j-1];
                double sound=mode==0?y:mode==1?x:mode==2?-x:.88*x+.12*y;
                lips[j]=lips[j-1]+(r.Next(2)==0?1:-1)*step*(1+modulation*x);
                level[j]=level[j-1]+(r.Next(2)==0?1:-1)*step*(1+modulation*sound);
            }
            return ChangeWindow(b,p,end,seed,t,lips,level,shared,copies,offset,review);
        }

        static SpeakerBinding.Window ChangeWindow(Bird b,Person p,double end,int seed,double[] t,double[] lips,
            double[] level,bool shared,int copies,double offset,bool review){
            int n=t.Length-1;
            var s=b.Attention.Speaker;
            At(b,end);b.PersonSeen=true;b.VisiblePerson=p;
            // Keep a check between two known observations of the face.
            if(review){
                double scale=3.20/(t[n]-t[0]);
                for(int j=1;j<=n;j++)t[j]=t[0]+(t[j]-t[0])*scale;
            }
            double span=t[n]+.18;
            var pcm=new short[(int)Math.Round(Acoustics.Rate*span)];
            int written=0;
            double lowX=0,highX=0,lowY=0,highY=0;
            for(int j=1;j<=n;j++){
                lowX=Math.Min(lowX,lips[j]);highX=Math.Max(highX,lips[j]);
                lowY=Math.Min(lowY,level[j]);highY=Math.Max(highY,level[j]);
            }
            for(int j=0;j<=n;j++){
                double a=.10+.25*(lips[j]-lowX)/(highX-lowX);
                for(int k=0;k<copies;k++)s.ViewAt(end+offset-span+t[j],true,p,a,.15);
                int next=j==n?pcm.Length:(int)Math.Round(Acoustics.Rate*(.055+.5*(t[j]+t[j+1])));
                double v=(level[j]-lowY)/(highY-lowY);
                int amplitude=(int)Math.Round(Math.Exp(5+3.6*(seed%2==0?1-v:v)));
                for(;written<next;written++)pcm[written]=(short)((written%2==0?1:-1)*amplitude);
            }
            return s.Capture(b,end+offset,span,shared,pcm);
        }

        enum SignalScale { Constant, Step, Gradual }
        static void IntervalSessions(int seed,int count,SignalScale pattern=SignalScale.Constant){
            bool levels=pattern!=SignalScale.Constant,gradual=pattern==SignalScale.Gradual;
            var calls=new int[5];var learned=new int[5];var usable=new int[5];var votes=new long[5];
            for(int m=0;m<5;m++)for(int j=0;j<count;j++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                double clock=(j%2==0?0:1073741819.3);
                for(int k=0;k<6;k++){
                    var w=levels?LevelClip(b,p,110+35*k,8+2*(k%3),seed+1033*j+4789*k,m==4?0:.14,m,j%4<2,k%2==0,1+k%3,clock,gradual:gradual):
                        IntervalClip(b,p,110+35*k,8+2*(k%3),seed+1033*j+4789*k,m==4?0:.14,m,k%2==0,1+k%3,clock);
                    if(w!=null&&w.Distinct&&!w.TimingConflict)usable[m]++;
                    var v=SpeechAxis(0,.02*(k-2));
                    s.Receive(b,w,v,true);s.Receive(b,w,v,true);
                }
                votes[m]+=s.Flow[VoiceResult.Provisional];
                if(p.Speaker.Encounters>=3)learned[m]++;
                var original=p.Speaker.ProtectedMean;
                s.Receive(b,SpeechWindow(b,null,330,sensorOffset:clock),SpeechAxis(1),true);
                if(p.Speaker.Recalls!=0)throw new Exception("Farklı bir ses yüz çağırdı");
                s.Receive(b,SpeechWindow(b,null,350,sensorOffset:clock),SpeechAxis(0),true);
                if(p.Speaker.Recalls==1&&b.Attention.Recall.Anticipation(350)>.12)calls[m]++;
                if(s.Flow.Started!=8||Ended(s.Flow)!=8||s.Flow.Waiting!=0||original!=p.Speaker.ProtectedMean||
                    b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0||b.PersonSeen||b.VisiblePerson!=null)
                    throw new Exception("Eşleşme ölçümü kesit sayısını, kimlik varlığını veya eylemi değiştirdi");
            }
            Console.WriteLine((gradual?"    Kademeli değişim":levels?"    Düzeyler":"    Aralıklar")+" · grup başına {0} oturum · uyum {1} · öneri {2} · öğrenme {3} · hatırlama {4}",
                count,String.Join("/",usable),String.Join("/",votes),String.Join("/",learned),String.Join("/",calls));
            if(gradual){
                Check(usable[0]<2*count&&usable[2]<count&&usable[4]<count&&
                    learned[0]+learned[2]+learned[4]+calls[0]+calls[2]+calls[4]==0,
                    "Tek kademeli değişim, bağımsız veya ters dalgalanma kalıcı ses ve yüz eşleşmesi üretmiyor");
                Check(usable[1]>=5*count&&usable[3]>=5*count&&calls[1]>=count-2&&calls[3]>=count-2&&
                    calls[1]==learned[1]&&calls[3]==learned[3],
                    "Genel artış veya azalış dışında da uyum sürünce yüz görüşten çıksa bile ses yüzü hatırlatabiliyor");
                return;
            }
            Check(usable[0]<count/3&&usable[2]==0&&usable[4]==0&&
                learned[0]+learned[2]+learned[4]+calls[0]+calls[2]+calls[4]==0,
                levels?"Yalnızca birlikte güçlenen veya zayıflayan ses ve ağız değişimleri kalıcı bağ kurmuyor":
                "Sadece kare aralığı ortak olan değişimler, ters hızlar ve sabit hızlar ses kimliği oluşturmuyor");
            // In the two-level fixtures, three histories in each linked
            // group already hit the replay guard before the third pairing.
            int minimum=levels?count-3:count-2;
            Check((!levels||usable[1]==6*count&&usable[3]==6*count)&&
                calls[1]>=minimum&&calls[3]>=minimum&&learned[1]==calls[1]&&learned[3]==calls[3],
                levels?"Düzeylerin içinde de zamanlama uyuştuğunda yüz görüşten çıksa bile ses yüzü yeniden hatırlatabiliyor":
                "Aralık etkisi dışında da uyumlu değişimler, yüz gözden kaybolduktan sonra sesle hatırlanabiliyor");
        }

        static void IntervalReview(SignalScale pattern=SignalScale.Constant){
            bool levels=pattern!=SignalScale.Constant,gradual=pattern==SignalScale.Gradual;
            int conflicts=0,neutral=0,recovered=0,stable=0;
            for(int j=0;j<32;j++){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                VisibleAfterCue(b,p,BandTest(1),200);
                var original=p.Speaker.ProtectedMean;
                int id=levels?68931+1297*j:357371+j*997;
                var w=levels?LevelClip(b,p,205.25,10,id,gradual?0:.14,2,j%2==0,true,3,review:true,gradual:gradual):
                    IntervalClip(b,p,205.25,8,id,0,0,true,3,review:true);
                bool conflict=w!=null&&w.Distinct&&w.TimingConflict&&w.Reviewable;
                s.Receive(b,w,SpeechAxis(0),true);
                if(!conflict)continue;
                conflicts++;
                if(p.Speaker.Checks==0&&s.Flow[VoiceResult.WeakTiming]==1&&
                    p.Speaker.Encounters==3&&p.Speaker.ProtectedMean==original)neutral++;
                At(b,208);
                var next=ModulatedClip(b,p,208,10,399091+j*701,j%2,true);
                s.Receive(b,next,SpeechAxis(0),true);
                if(p.Speaker.Checks==1&&s.Flow.Compatible==1&&p.Speaker.ProtectedMean==original)recovered++;
                var mature=TrainingVoice(out p);var m=mature.Attention.Speaker;
                original=p.Speaker.ProtectedMean;double last=p.Speaker.Last;
                w=levels?LevelClip(mature,p,205.25,10,id,gradual?0:.14,2,j%2==0,true,1,review:true,gradual:gradual):
                    IntervalClip(mature,p,205.25,8,id,0,0,true,1,review:true);
                m.Receive(mature,w,SpeechAxis(0,.1),true);
                if(p.Speaker.Last==last&&p.Speaker.ProtectedMean==original&&p.Speaker.Encounters==3&&
                    m.Flow[VoiceResult.WeakTiming]==1)stable++;
            }
            Check(conflicts>=28&&conflicts==neutral&&stable==conflicts&&recovered==conflicts,
                (gradual?"Kademeli ortak değişim":levels?"Ortak düzey değişimi":"Aralık kaynaklı uyum")+" bilinen ses izini güncellemiyor, sonraki bağımsız kesit beklentiyi sınayabiliyor · "+recovered);
        }

        static void WeakOppositionChecks(){
            // Either channel, or both, can fall below the single-edge
            // floor. Distinguish opposite timing from missing evidence.
            int cases=0;
            double[] detail={-.11,.14,-.07,.04,-.10,.10};
            foreach(bool rising in new[]{true,false})foreach(bool timed in new[]{false,true})
            for(int channel=0;channel<3;channel++)for(int mask=0;mask<3;mask++)for(int mode=0;mode<4;mode++){
                var summary=new ExposureIntervals();
                double[] t={.28,.32,.29,.26,.32,.28,.27,.31,.23,.25,.29,.32};
                var x=new double[12];var y=new double[12];
                for(int i=0;i<12;i++){
                    if(!timed)t[i]=.28;
                    if(mask==1&&(i==1||i==8)){x[i]=double.NaN;y[i]=1e8;t[i]=double.NaN;continue;}
                    bool quiet=rising==(i<6);
                    double unit=(quiet?1:5)*t[i]/.28;
                    double d=detail[i%6],sound=quiet&&mode!=1?-d:d;
                    double level=mode==2?.003:.0083;
                    x[i]=(channel==0?.02:level)*unit*(1+d);
                    y[i]=(channel==1?.2:10*level)*unit*(1+sound);
                    summary.Add(t[i],x[i],y[i]);
                }
                // Modes 2 and 3 have insufficient strength or duration
                // for a veto. The original comparison still applies.
                int trim=mode==3?2:mask==2?1:0;
                bool pass=summary.WithinLevels(x,y,t,x.Length,false,trim,12-trim);
                if(pass!=(mode!=0))throw new Exception("Düşük düzeyde zıtlık ile belirsizlik karıştı");
                cases++;
            }
            Check(cases==144,"144 örnekte zayıf bölümdeki zıtlık ayırt ediliyor, yetersiz ölçü kararı değiştirmiyor");
        }

        static void RelativeAmplitudeChecks(){
            // The jaw and sound follow the same fine timing but the
            // ratio between their variations changes across the split.
            int cases=0;
            double[] detail={-.11,.14,-.07,.04,-.10,.10};
            foreach(bool rising in new[]{true,false})foreach(bool timed in new[]{false,true})
            foreach(double scale in new[]{.7,1.3})foreach(int mask in new[]{0,1,2})for(int mode=0;mode<4;mode++){
                var summary=new ExposureIntervals();
                double[] t={.28,.32,.29,.26,.32,.28,.27,.31,.23,.25,.29,.32};
                var x=new double[12];var y=new double[12];
                for(int i=0;i<12;i++){
                    if(!timed)t[i]=.28;
                    if(mask==1&&(i==1||i==8)){x[i]=double.NaN;y[i]=1e8;t[i]=double.NaN;continue;}
                    bool quiet=rising==(i<6);
                    double unit=(quiet?.035:.175)*t[i]/.28;
                    double d=detail[i%6],motion=quiet?1.12:.45;
                    double sound=quiet&&mode==0?-d:quiet&&mode==2?0:d;
                    double gain=mode==3?motion:(quiet?.16:1.04);
                    x[i]=scale*unit*(1+motion*d);
                    y[i]=12*unit*(1+gain*sound);
                    summary.Add(t[i],x[i],y[i]);
                }
                bool pass=summary.WithinLevels(x,y,t,x.Length,false,mask==2?1:0,mask==2?11:12);
                // Removing one more edge per side leaves only four. The
                // original pooled comparison can still accept matched gains.
                if(pass!=(mode==3||(mode==1&&mask==0)))
                    throw new Exception("İki bölümdeki yerel uyum ve eksik ölçü ayrılmadı");
                cases++;
            }
            Check(cases==96,"96 kesitte değişen ses şiddeti, zıtlık, eksik pencere ve düz sinyal ayrılıyor");

            var recalls=new int[3];
            foreach(bool timed in new[]{false,true})foreach(bool rising in new[]{true,false})
            for(int run=0;run<4;run++)for(int mode=0;mode<3;mode++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                for(int k=0;k<8;k++){
                    int seed=2045687+run*2441+k*5233;
                    var rng=new Random(seed);
                    var t=new double[13];var lips=new double[13];var sound=new double[13];
                    t[0]=.11;
                    for(int i=0;i<12;i++){
                        bool quiet=rising==(i<6);
                        double gap=.225+.095*rng.NextDouble();
                        double unit=(quiet?1:4.5)*(timed?gap/.27:1);
                        double x=(rng.NextDouble()*2-1)*.17,y=(rng.NextDouble()*2-1)*.17;
                        double other=!quiet||mode==1?x:mode==0?-x:y;
                        t[i+1]=t[i]+gap;
                        lips[i+1]=lips[i]+(rng.Next(2)==0?1:-1)*unit*(1+x*(quiet?1.12:.45));
                        sound[i+1]=sound[i]+(rng.Next(2)==0?1:-1)*unit*(1+other*(quiet?.16:1.04));
                    }
                    var w=ChangeWindow(b,p,110+35*k,seed,t,lips,sound,k%2==0,1+k%3,0,false);
                    var voice=SpeechAxis(0,.02*(k%6-2));
                    s.Receive(b,w,voice,true);s.Receive(b,w,voice,true);
                }
                var original=p.Speaker.ProtectedMean;
                s.Receive(b,SpeechWindow(b,null,390),SpeechAxis(1),true);
                if(p.Speaker.Recalls!=0)throw new Exception("Başka ses yüz beklentisi oluşturdu");
                s.Receive(b,SpeechWindow(b,null,410),SpeechAxis(0),true);
                if(p.Speaker.Recalls==1&&b.Attention.Recall.Anticipation(410)>.12)recalls[mode]++;
                if(s.Flow.Started!=10||Ended(s.Flow)!=10||s.Flow.Waiting!=0||original!=p.Speaker.ProtectedMean||
                    b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0||b.PersonSeen||b.VisiblePerson!=null)
                    throw new Exception("Hatırlama, kayıtlı ses izini, varlık algısını veya eylemi değiştirdi");
            }
            Console.WriteLine("    Değişen genlik · ters/uyumlu/bağımsız {0}",String.Join("/",recalls));
            Check(recalls[0]==0&&recalls[1]>=12&&recalls[2]==0,
                "48 geçmişte ses şiddeti değişse de iki bölümdeki ortak ritim yüz beklentisini koruyor");
        }

        static void QuietDetailChecks(){
            int patterns=0;var accepted=new int[3];
            double[] detail={-.11,.14,-.07,.04,-.10,.10};
            foreach(bool timed in new[]{false,true})foreach(bool rising in new[]{true,false})
            foreach(double scale in new[]{.7,1.3})foreach(int mask in new[]{0,1,2})foreach(int mode in new[]{0,1,2}){
                var summary=new ExposureIntervals();
                double[] gaps={.22,.42,.29,.45,.32,.28,.37,.31,.43,.25,.29,.32};
                var x=new double[12];var y=new double[12];
                for(int i=0;i<12;i++){
                    if((mask==1&&(i==5||i==6))||(mask==2&&(i==2||i==9))){
                        x[i]=double.NaN;y[i]=1e8;gaps[i]=double.NaN;
                        continue;
                    }
                    bool quiet=rising==(i<6);
                    double unit=(quiet?.045:.18)*(timed?gaps[i]/.3:1);
                    double delta=mode==2?0:detail[i%6];
                    x[i]=scale*unit*(1+delta);y[i]=12*unit*(1+(quiet&&mode==0?-delta:delta));
                    summary.Add(gaps[i],x[i],y[i]);
                }
                if(summary.WithinLevels(x,y,gaps,x.Length,mask>0))accepted[mode]++;
                patterns++;
            }
            Check(patterns==72&&accepted[0]==0&&accepted[1]==24&&accepted[2]==0,
                "72 kesitte güçlü bölüm zayıf bölümdeki zıtlığı gizlemiyor, örtülü örnekler dışarıda kalıyor");

            // The louder half agrees in every case. Only the quieter half
            // changes. Check the subsequent voice-only expectation separately.
            var calls=new int[2];var learned=new int[2];var eligible=new int[2];
            foreach(bool timed in new[]{false,true})foreach(bool rising in new[]{true,false})
            for(int j=0;j<4;j++)for(int mode=0;mode<2;mode++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                for(int k=0;k<8;k++){
                    int seed=172349+j*463+k*3113;
                    var random=new Random(seed);
                    var t=new double[13];var mouth=new double[13];var sound=new double[13];
                    t[0]=.11;
                    for(int i=0;i<12;i++){
                        bool quiet=rising==(i<6);
                        double gap=.225+.095*random.NextDouble();
                        double level=(quiet?1:4)*(timed?gap/.27:1);
                        double change=(2*random.NextDouble()-1)*.17;
                        t[i+1]=t[i]+gap;
                        mouth[i+1]=mouth[i]+(random.Next(2)==0?1:-1)*level*(1+change);
                        sound[i+1]=sound[i]+(random.Next(2)==0?1:-1)*level*(1+(mode==0&&quiet?-change:change));
                    }
                    var w=ChangeWindow(b,p,110+35*k,seed,t,mouth,sound,k%2==0,1+k%3,0,false);
                    if(w!=null&&w.Distinct&&!w.TimingConflict)eligible[mode]++;
                    var voice=SpeechAxis(0,.02*(k%6-2));
                    s.Receive(b,w,voice,true);s.Receive(b,w,voice,true);
                }
                if(p.Speaker.Encounters>=3)learned[mode]++;
                var original=p.Speaker.ProtectedMean;
                s.Receive(b,SpeechWindow(b,null,390),SpeechAxis(1),true);
                if(p.Speaker.Recalls!=0)throw new Exception("Farklı bir ses yüz çağırdı");
                s.Receive(b,SpeechWindow(b,null,410),SpeechAxis(0),true);
                if(p.Speaker.Recalls==1&&b.Attention.Recall.Anticipation(410)>.12)calls[mode]++;
                if(s.Flow.Started!=10||Ended(s.Flow)!=10||s.Flow.Waiting!=0||original!=p.Speaker.ProtectedMean||
                    b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0||b.PersonSeen||b.VisiblePerson!=null)
                    throw new Exception("Duyusal ölçüm kayıt sayısını, varlık algısını veya eylemi değiştirdi");
            }
            Console.WriteLine("    İki düzeyde ayrıntı · uyum {0} · bağ {1} · hatırlama {2}",
                String.Join("/",eligible),String.Join("/",learned),String.Join("/",calls));
            Check(eligible[0]<32&&learned[0]==0&&calls[0]==0&&eligible[1]==128&&learned[1]==16&&calls[1]==16,
                "32 geçmişte yalnız iki bölümde de uyumlu olan ses daha sonra yüz beklentisi oluşturuyor");
        }

        static void RampDetailChecks(){
            // The spacing pattern can favour the wrong two-level units
            // even for a perfectly monotonic transition in the other units.
            int groups=0;
            foreach(int width in new[]{3,4,5,6})foreach(int n in new[]{9,11,13,15})
            foreach(bool falling in new[]{false,true})foreach(bool timed in new[]{false,true})
            foreach(int delta in new[]{0,1,2,3}){
                var intervals=new ExposureIntervals();
                var x=new double[n];var y=new double[n];var gaps=new double[n];
                for(int i=0;i<n;i++){
                    double t=.22+.14*(.5+.5*Math.Sin((i+delta)*1.1));
                    double u=AviaryGeometry.Smooth(-.5*width,.5*width,i-(n-1)*.5);
                    double basis=(.12+.26*(falling?1-u:u))*(timed?t:1);
                    x[i]=basis;y[i]=12*basis;gaps[i]=t;
                    intervals.Add(t,x[i],y[i]);
                }
                bool pass=intervals.WithinLevels(x,y,gaps,n,true);
                if(pass)throw new Exception("Tekdüze geçiş tek başına zamanlama kanıtı sayıldı");
                groups++;
            }
            Check(groups==256,"Değişken kare aralarında 256 kademeli geçiş tek başına zamanlama kanıtı vermiyor");

            int cases=0;
            foreach(bool falling in new[]{false,true})foreach(bool timed in new[]{false,true})
            foreach(bool masked in new[]{false,true})foreach(double scale in new[]{.7,1.3})
            foreach(int mode in new[]{0,1,2}){
                var intervals=new ExposureIntervals();
                double[] gaps={.22,.42,.29,.45,.32,.28,.37,.31,.43,.25,.29,.32,.35,.41};
                double[] x=new double[gaps.Length],y=new double[gaps.Length];
                for(int i=0;i<gaps.Length;i++){
                    if(masked&&(i==1||i==2)){
                        x[i]=double.NaN;y[i]=1000;
                        continue;
                    }
                    double u=AviaryGeometry.Smooth(4,10,i);
                    double basis=(.12+.26*(falling?1-u:u))*(timed?gaps[i]:1);
                    double detail=mode==0?0:.08*(i%2==0?1:-1);
                    x[i]=scale*basis*(1+detail);
                    y[i]=12*basis*(mode==2?1-detail:1+detail);
                    intervals.Add(gaps[i],x[i],y[i]);
                }
                bool pass=intervals.WithinLevels(x,y,gaps,x.Length,true);
                if(pass!=(mode==1))throw new Exception("Kademeli değişim ile yerel uyum ayrılmadı");
                cases++;
            }
            Check(cases==48,"Hızlanan ve yavaşlayan 48 dizide yalnız ortak ayrıntı zamanlamayı destekliyor, örtülü aralıklar dışarıda");
            IntervalSessions(937199,40,SignalScale.Gradual);
            IntervalReview(SignalScale.Gradual);
        }

        static void LevelTiming(){
            // No evidence comes from a masked interval, even if the
            // other stream contains an arbitrarily large value there.
            int groups=0;
            foreach(bool falling in new[]{false,true})foreach(bool timed in new[]{false,true}){
                foreach(int mode in new[]{0,1,2}){
                    var intervals=new ExposureIntervals();
                    double[] gap={.22,.44,.28,.31,.47,.23,.26,.38,.32,.27,.25,.42};
                    var x=new double[gap.Length];var y=new double[gap.Length];
                    for(int i=0;i<gap.Length;i++){
                        if(i==2||i==3){x[i]=double.NaN;y[i]=1000;continue;}
                        double a=(i<7)==falling?.36:.12,d=mode==0?0:.08*(i%3-1);
                        if(timed)a*=gap[i];
                        x[i]=a*(1+d);y[i]=12*a*(mode==2?1-d:1+d);
                        intervals.Add(gap[i],x[i],y[i]);
                    }
                    if(intervals.WithinLevels(x,y,gap,x.Length,true)!=(mode==1))
                        throw new Exception("İki bölümdeki küçük değişimler ayrılmadı");
                    groups++;
                }
            }
            Check(groups==12,"İki farklı düzey ve değişken kare süresi bağımsız uyum sayılmıyor, örtülü aralıklar dışarıda kalıyor");
            IntervalSessions(743561,48,SignalScale.Step);
            IntervalReview(SignalScale.Step);
        }

        static void ExposureIntervalChecks(){
            var ramp=new ExposureIntervals();var linked=new ExposureIntervals();
            var inverse=new ExposureIntervals();var steady=new ExposureIntervals();
            double[] gaps={.22,.47,.29,.41,.26,.33,.31,.45,.28,.24};
            for(int i=0;i<gaps.Length;i++){
                double dt=gaps[i],v=.1*dt,u=.003*(i%3-1);
                ramp.Add(dt,v,40*v);
                linked.Add(dt,v+u,40*(v+u));
                inverse.Add(dt,v+u,40*(v-u));
                steady.Add(.25+u*.001,v,40*v);
            }
            Check(!ramp.Consistent(false)&&!inverse.Consistent(false)&&linked.Consistent(true)&&
                steady.Consistent(false),"Örnekleme süresinin etkisi iki kanaldan ayrılıyor, bir ses örneğinden küçük sapma etkisiz");
            IntervalSessions(178621,48);
            IntervalReview();
        }

        static void DistributedTimingChecks(){
            WeakOppositionChecks();
            RelativeAmplitudeChecks();
            QuietDetailChecks();
            RampDetailChecks();
            LevelTiming();
            ExposureIntervalChecks();
            var a=DistributedTimingSweep(729035,128);
            var b=DistributedTimingSweep(4271943,96);
            Check(a[0]>=370&&a[1]>=340&&b[0]>=278&&b[1]>=255,
                "Tek karede iki yüz bölgesini etkileyen bozulmadan sonra ayrı zamanlardaki uyum korunuyor");
            Check(a[2]+a[3]+b[2]+b[3]==0,"Tek ani yükseliş veya tek basamak değişimi konuşmacı eşleşmesi sağlamıyor");
            Check(a[4]+b[4]<=6&&a[5]+b[5]+a[6]+b[6]+a[7]+b[7]+a[8]+b[8]==0&&a[9]+b[9]<=4,
                "İlgisiz ses, ortak hareket, ritim, bilinmeyen veya kayıp yüz ve zaman kayması denetleniyor");
            var sessions=CueHistories(194378,32);
            Check(sessions[0]==32&&sessions[1]>=30&&sessions[2]==0&&sessions[3]==0&&sessions[4]==0&&sessions[5]==0,
                "192 yapay geçmişte ayrı deneyimlerle yüzü sesten hatırlama ve sahte eşleşme denetimi");
            FlashReviewChecks();DominantFrameChecks();
            ModulatedSweep(178693,24);ModulatedSession(511033,48);ModulatedReview();
        }

        static void FlashReviewChecks(){
            int scored=0,neutral=0;
            foreach(CueScene scene in new[]{CueScene.Flash,CueScene.Coincidence,CueScene.Step,
                CueScene.Stranger,CueScene.Missing,CueScene.SharedMotion})
            for(int j=0;j<24;j++){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var original=p.Speaker.ProtectedMean;
                VisibleAfterCue(b,p,BandTest(1),200);
                var w=CueWindow(b,p,206,814572+17*j,16,scene,false,true);
                s.Receive(b,w,SpeechAxis(0),true);s.Receive(b,w,SpeechAxis(0),true);
                if(p.Speaker.ProtectedMean!=original||p.Speaker.Encounters!=3||p.Speaker.Recalls!=1||
                    s.Flow.Started!=2||Ended(s.Flow)!=2||s.Flow.Waiting!=0||
                    b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0)
                    throw new Exception("Bağımsız denetim eğitime veya eyleme dönüştü");
                if(scene==CueScene.Flash&&p.Speaker.Checks==1&&s.Flow.Compatible==1)scored++;
                if(scene!=CueScene.Flash&&p.Speaker.Checks==0&&p.Speaker.Error==0)neutral++;
            }
            Check(scored>=21&&neutral==120,"Sesten çağrılan yüzün bağımsız denetiminde tek parıltı, kimlik kaybı ve ortak hareket ayrılıyor · "+
                scored+"/24, belirsiz kalan "+neutral+"/120");
        }
    }
}
