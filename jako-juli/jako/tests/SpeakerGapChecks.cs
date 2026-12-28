using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void SpeakerGapChecks(){
            int windows=0,reviews=0;
            foreach(double origin in new[]{9.0,30,61,1021,65533,86400,1073741821,2147483645,2209032000})
            for(int j=0;j<20;j++)foreach(int side in new[]{-1,0,1}){
                double start=origin+.05*j,d=side*.000001;
                foreach(var stamps in new[]{
                    new[]{.65+d,1,1.25,1.5,1.75,2},
                    new[]{.1,.4,1.05+d,1.3,1.6,2},
                    new[]{.1,.4,.8,1.15,1.45-d}}){
                    var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                    for(int i=0;i<stamps.Length;i++)s.ViewAt(start+stamps[i],true,p,.11+.10*(i%2));
                    var clip=s.Capture(b,start+2,2,false);
                    if(clip!=null)s.Discard(clip);
                    if((clip!=null)!=(side<=0)||s.Flow[VoiceResult.MissingFrames]!=(side>0?1:0)||
                        s.Flow.Waiting!=0||p.Speaker.Encounters!=0||p.Speaker.Checks!=0)
                        throw new Exception("Kesit içinde kamera aralığı "+start+" / "+side);
                    windows++;
                }
                if(j!=0&&j!=1&&j!=3&&j!=6&&j!=12&&j!=17)continue;
                // Put the same gap before, at, or after the visual comparison.
                // Only the last case may keep a visual score across a real gap.
                for(int first=0;first<3;first++){
                    Person owner;var b=PreparedRecall(start,out owner);var s=b.Attention.Speaker;
                    var mean=owner.Speaker.ProtectedMean;
                    var stamps=new[]{200.4,201.05+d,201.45,201.75,202.25,202.75};
                    for(int i=0;i<stamps.Length;i++){
                        double t=stamps[i];
                        if(i==first){At(b,t);b.Attention.Recall.See(b,owner,owner.Vector,BandTest(1),start+t);}
                        s.ViewAt(start+t,i>=first,i>=first?owner:null,.18,.2);
                    }
                    var clip=TimedVoice(b,owner,206,sensorOffset:start);
                    if(clip==null||clip.Trial==0||!clip.Distinct)throw new Exception("Ayrılmış ses sınaması yok");
                    s.Receive(b,clip,SpeechAxis(1),true);
                    if(owner.Engram.Tests!=(first==0||side<=0?1:0)||owner.Speaker.Checks!=(side<=0?1:0)||
                        owner.Speaker.Encounters!=3||!Object.ReferenceEquals(mean,owner.Speaker.ProtectedMean)||
                        s.Flow[side<=0?VoiceResult.Reviewed:VoiceResult.Inconclusive]!=1||s.Flow.Waiting!=0||
                        b.Action!=Act.Bakiniyor||b.Seed!=77||b.VocalMotif!=0)
                        throw new Exception("Ses beklentisi ve sonraki yüz "+start+" / "+first+" / "+side);
                    reviews++;
                }
            }
            Check(windows==1620,"1620 yapay ses kesitinde başlangıç, ara ve son kamera aralıkları tutarlı, ek öğrenme yok");
            Check(reviews==486,"486 ses beklentisinde görsel sınama ve bağımsız ses denetimi kopan izden ayrılıyor");
            SpeakerFrameOrderChecks();
            SpeakerTrackBreakChecks();
            SpeechEnergyChecks();
        }

        // Integrate directly over sample cells as an independent reference.
        // Sharp, opposite border values expose even a one-cell shift.
        static void SpeechEnergyChecks(){
            var random=new Random(781430);
            int rate=Acoustics.Rate,windows=0,edges=0,exact=0;
            foreach(double lag in new[]{-.04,.055,.090625,.15})
            foreach(double fraction in new[]{.03125,.25,.5,.75,.96875})
            foreach(int centre in new[]{100,1024,3280,15400,16120})
            foreach(int bias in new[]{-14000,0,14000}){
                double start=17.137;
                double at=start+(centre+fraction)/rate-lag;
                if(at<start||at>start+1)continue;
                double a=Math.Max(0,centre+fraction-1280),b=Math.Min(rate,centre+fraction+1280);
                var pcm=new short[rate];double sum=0,squares=0,level;
                for(int i=(int)a;i<b;i++){
                    int sample=i==(int)a?-16384:i+1>=b?16384:random.Next(-100,101);
                    pcm[i]=(short)(bias+sample);
                    sum+=sample*(Math.Min(i+1,b)-Math.Max(i,a));
                }
                for(int i=(int)a;i<b;i++){
                    double d=pcm[i]-bias-sum/(b-a);
                    squares+=d*d*(Math.Min(i+1,b)-Math.Max(i,a));
                }
                if(!SpeakerBinding.EnergyAt(pcm,at,start,lag,out level)||
                    !(Math.Abs(level-Math.Log(1+squares/(b-a)))<1e-8))
                    throw new Exception("Kesirli ses enerjisi "+centre+" / "+fraction);
                windows++;
            }
            Check(windows==195,"195 kesirli ses penceresinde iki kenarın payı, sabit ofset ve kırpma doğrudan hücre integraliyle uyuşuyor");

            var sound=new short[rate];
            foreach(double origin in new[]{17.25,1021.99,65535.8,86400.4,2147483645.1,2209032000.07})
            for(int j=0;j<20;j++){
                double start=origin+.031*j,level;
                foreach(double lag in new[]{.055,.090625,.15})foreach(int side in new[]{-1,0,1}){
                    double at=start+(1+.04-lag+side*.000001);
                    if(SpeakerBinding.EnergyAt(sound,at,start,lag,out level)!=(side<=0))
                        throw new Exception("Ses kesitinin son 640 örneği");
                    edges++;
                }
                int centre=2800+457*j;
                sound[centre-1281]=32767;sound[centre+1280]=-32768;
                if(!SpeakerBinding.EnergyAt(sound,start+(centre-880)/(double)rate,start,.055,out level)||level!=0)
                    throw new Exception("Ses ölçümü dışarıdaki darbeyi aldı");
                sound[centre-1281]=sound[centre+1280]=0;
                exact++;
            }
            Check(edges==1080&&exact==120,"1.080 ses süresi sınırında eksik mikrosaniye ayrılıyor, 120 tam pencerede dış darbe taşınmıyor");
            ShortTailVoiceChecks();
        }

        static void ShortTailVoiceChecks(){
            int accepted=0,late=0,stable=0;
            var times=new[]{.10,.36,.63,.89,1.24,1.56,1.985};
            for(int j=0;j<12;j++){
                var values=GainLevels(6,88171+1471*j);
                var audio=new short[2*Acoustics.Rate];
                for(int i=0;i<times.Length;i++){
                    int centre=(int)Math.Round((times[i]+.055)*Acoustics.Rate);
                    for(int k=centre-1281;k<Math.Min(audio.Length,centre+1281);k++)
                        audio[k]=(short)((k%2==0?1:-1)*Math.Exp(5+3.1*values[i]));
                }
                foreach(double origin in new[]{18.6,2209032000.09}){
                    bool? before=null;
                    foreach(int side in new[]{-1,0,1}){
                        Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;
                        var mean=p.Speaker.ProtectedMean;
                        At(b,180);double start=origin+.031*j;
                        // All seven frames are inside the clip. Only the
                        // audio coverage of the final exposure changes.
                        for(int i=0;i<times.Length;i++)
                            s.ViewAt(start+(times[i]+(i==6?side*.000001:0)),true,p,.1+.26*values[i],.19);
                        var w=s.Capture(b,start+2,2,true,audio);
                        s.Receive(b,w,SpeechAxis(0),true);
                        bool learned=p.Speaker.Encounters==4;
                        if(side<0)before=learned;
                        else if(side==0&&before==learned)stable++;
                        if(side<=0&&learned)accepted++;
                        if(side>0&&w==null&&s.Flow[VoiceResult.InsufficientTiming]==1&&
                            p.Speaker.Encounters==3&&p.Speaker.ProtectedMean==mean)late++;
                        if(s.Flow.Waiting!=0||s.Flow.Started!=1||Ended(s.Flow)!=1||
                            b.Action!=Act.Bakiniyor||b.Seed!=77||b.VocalMotif!=0)
                            throw new Exception("Ses ve görüntü gözlemi iki kez işlendi");
                    }
                }
            }
            Check(stable==24&&accepted==48&&late==24,
                "Süre sınırındaki 24 eşleşme korunuyor, yetersiz sesle biten 24 gözlem konuşmacı izini değiştirmiyor");
        }

        static void SpeakerTrackBreakChecks(){
            int blocked=0,novel=0,closed=0;
            foreach(string mode in new[]{"conflict","rollback","invalid"})
            for(int k=0;k<24;k++){
                int id=875137+113*k;
                foreach(bool repeated in new[]{false,true}){
                    Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;var voice=SpeechAxis(0);
                    s.Receive(b,VariedUtterance(b,p,220,id,false),voice,true);
                    if(p.Speaker.Encounters!=4)throw new Exception("İlk ses örneği işlenmedi");
                    var held=VariedUtterance(b,p,230,id+2481,false);
                    var data=held.ReplayShape;
                    s.ViewAt(230.25,true,p,.15,.2);
                    if(mode=="conflict")s.ViewAt(230.25,false,null,0);
                    else s.ViewAt(mode=="rollback"?230.24:Double.NaN,true,p,.15,.2);
                    s.Receive(b,held,voice,true);s.Discard(held);
                    if(s.Flow[VoiceResult.Abandoned]==1&&s.Flow.Waiting==0&&Ended(s.Flow)==2&&
                        held.ReplayShape==null&&data!=null&&Array.TrueForAll(data,x=>x==0))closed++;
                    s.Receive(b,VariedUtterance(b,p,260,repeated?id:id+777,false),voice,true);
                    if(repeated&&p.Speaker.Encounters==4&&s.Flow[VoiceResult.Repeat]==1)blocked++;
                    if(!repeated&&p.Speaker.Encounters==5&&s.Flow[VoiceResult.Learned]==2)novel++;
                    s.Enabled=false;
                    if(s.Flow.Started!=0||s.Flow.Waiting!=0)throw new Exception("Oturum kapanınca kalan ses sayacı");
                }
            }
            Check(blocked==72&&novel==72&&closed==144,
                "Kamera kesintisinde bekleyen 144 kesit kapanıyor, 72 tekrar ayrılıyor, 72 bağımsız konuşma korunuyor");
        }

        static void SpeakerFrameOrderChecks(){
            int tested=0;
            foreach(double offset in new[]{0.0,9.95,30.7,1021.25,86400.4,1073741821.3,2147483645.09,2209032000.8}){
                foreach(int side in new[]{-1,0,1}){
                    Person p;var b=PreparedRecall(offset,out p);var s=b.Attention.Speaker;
                    s.ViewAt(offset+200.25,false,null,0);
                    At(b,200.5);b.Attention.Recall.See(b,p,p.Vector,BandTest(1),offset+(200.25+side*.000001));
                    if(p.Engram.Tests!=(side>0?1:0)||p.Speaker.Checks!=0||p.Speaker.Encounters!=3)
                        throw new Exception("Eski veya aynı kamera anı yeni kanıt verdi");
                    tested++;
                }
                foreach(string mode in new[]{"plain","repeat","two","conflict","rollback","invalid","before","after","start","end"}){
                    var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                    double end=offset+1.5,start=end-1.5;
                    if(mode=="before"||mode=="after"||mode=="start"||mode=="end"){
                        bool left=mode=="before"||mode=="start";
                        // An immediately adjacent representable time is outside
                        // the clip. Only gap comparisons get rounding slack.
                        double before=start==0?-double.Epsilon:BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(start)-1);
                        double after=BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(end)+1);
                        s.ViewAt(left?(mode=="start"?start:before):start+.5,true,p,.1);
                        s.ViewAt(start+(left?.5:.95),true,p,.2);
                        s.ViewAt(left?start+.95:mode=="end"?end:after,true,p,.1);
                    }else{
                        s.ViewAt(start+.45,true,p,.1);
                        s.ViewAt(start+1,true,p,.2);
                        if(mode!="plain"){
                            double stamp=mode=="rollback"?start+.999999:mode=="invalid"?Double.NaN:start+1;
                            for(int i=0;i<5;i++)s.ViewAt(stamp,mode!="conflict",mode=="conflict"?null:p,.2);
                        }
                        if(mode!="two")s.ViewAt(start+1.25,true,p,.1);
                    }
                    var clip=s.Capture(b,end,1.5,false);
                    if(clip!=null)s.Discard(clip);
                    bool valid=mode=="plain"||mode=="repeat"||mode=="start"||mode=="end";
                    if((clip!=null)!=valid||s.Flow.Waiting!=0||p.Speaker.Encounters!=0)
                        throw new Exception("Kamera karesi tekrar veya sıralama "+mode+" / "+offset);
                    tested++;
                }
            }
            Check(tested==104,"104 zaman sırası sınamasında yinelenen kare geçmişi silmiyor ve üçüncü gözlem yerine geçmiyor");
        }
    }
}
