using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird WordExpectation(out Person person,double soundEnd=150){
            var b=Fresh();person=SpeakerOwner(b);b.Attention.Speaker.Enabled=false;
            var words=b.Mind.Language;var token=Symbol('k');var scene=new double[LanguageMemory.Dimensions];
            At(b,100);words.Learn(b,new[]{token},scene,100,"a",person);
            At(b,140);words.Learn(b,new[]{token},scene,140,"b",person);
            b.VisiblePerson=null;b.PersonSeen=false;
            var recall=b.Attention.Recall;recall.Clear();At(b,150);
            recall.Cue(b,150,soundEnd,words.Lookup(token.Key).Voice.Number);
            if(recall.Anticipation(150)<=.1)throw new Exception("Sözcük beklentisi kurulmadı");
            return b;
        }
        static void DeferredViewChecks(){
            CueClockChecks();
            FaceObservationSpacing();
            var original=BandTest(1);var changed=BandTest(0);var nan=original.ToArray();nan[7]=float.NaN;
            int valid=0,neutral=0;
            foreach(var missing in new float[][]{null,new float[128],VisibleBands(original,31),nan})
            foreach(double delay in new[]{.25,.75,1.30,1.301,7.99,8}){
                Person p;var b=WordExpectation(out p);var recall=b.Attention.Recall;
                var initial=recall.Activity.ToArray();var protectedView=p.Engram.ProtectedWeights;
                double strength=recall.Anticipation(150);int seed=b.Seed;var action=b.Action;
                At(b,151);recall.See(b,p,p.Vector,missing,151);
                if(!initial.SequenceEqual(recall.Activity)||!Near(recall.Anticipation(151),strength*Math.Exp(-1.0/12))||
                    p.Engram.Tests!=0||p.Engram.Encounters!=1||protectedView!=p.Engram.ProtectedWeights)
                    throw new Exception("Eksik duyum tahmini değiştirdi");
                for(int n=0;n<120;n++){At(b,151+delay+n*.25);recall.See(b,p,p.Vector,changed,151+delay+n*.25);}
                var link=p.SoundLinks.Single();bool scored=delay<=CameraTimeline.SightTimeout;
                if(p.Engram.Tests!=(scored?1:0)||link.Probes!=p.Engram.Tests||
                    p.Engram.Encounters!=(scored||delay>=8?2:1)||
                    !Near(link.PredictionError,scored?4.0/7:0)||!Near(link.PredictionError,p.Engram.Error)||
                    seed!=b.Seed||action!=b.Action||recall.Anticipation(b.ObservationTime)!=0)
                    throw new Exception("Gecikmeli duyum karıştı "+delay);
                if(scored)valid++;else neutral++;
            }
            Check(valid==12&&neutral==12,"Dört eksik sinyal türünde 120 net kare tek gözlem sayılıyor, zaman aşımı tahmini yenilemiyor");
            foreach(int hz in new[]{2,4,12}){
                Person p;var b=WordExpectation(out p);var recall=b.Attention.Recall;
                for(int n=0;n<40*hz;n++){
                    At(b,151+n/(double)hz);recall.See(b,p,p.Vector,null,151+n/(double)hz);recall.Fade(b);
                    if(n>=2*hz&&recall.Anticipation(b.ObservationTime)>0)throw new Exception("Bekleme uzadı");
                }
                At(b,191);recall.See(b,p,p.Vector,changed,191);
                for(int n=1;n<=50*hz;n++){
                    At(b,191+n/(double)hz);recall.See(b,p,p.Vector,n==50*hz?original:null,191+n/(double)hz);
                }
                if(p.Engram.Encounters!=2||p.Engram.Tests!=0||p.SoundLinks.Single().Probes!=0||p.Engram.Last!=191)
                    throw new Exception("Kesintisiz bulanıklık yeni karşılaşma üretti "+hz);
            }
            Check(true,"2, 4 ve 12 Hz hızlarında sürekli bulanıklık tahmini uzatmıyor, aynı ziyarette ilk net görünüm bir kez öğreniliyor");
            DeferredIdentityChecks();DeferredSpeakerChecks();
        }
        static void FaceObservationSpacing(){
            int paths=0;var original=BandTest(1);var changed=BandTest(0);
            foreach(bool visit in new[]{false,true})foreach(bool delayFirst in new[]{false,true})
            foreach(double offset in new[]{0,9000000.0})foreach(double interval in new[]{.22,.47,.70})
            foreach(double difference in new[]{-.00001,0,.00001})foreach(bool late in new[]{false,true}){
                Person p;var b=WordExpectation(out p);var recall=b.Attention.Recall;recall.Clear();
                var memory=new PeopleMemory();var link=p.SoundLinks.Single();
                int seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;
                double earlier=delayFirst?.74:.09,later=delayFirst?.09:.74;
                Action<double,double,float[]> view=(t,lag,input)=>{
                    At(b,t+lag);memory.Frame(b,p.Vector,interval,input,offset+t);recall.Fade(b);
                };
                for(int i=-2;i<=0;i++)view(151+i*interval,earlier,original);
                // Continue the visit for 32 s to isolate the absence clock.
                // Otherwise place the third vote at the learning boundary.
                if(visit)for(int i=1;i<=40;i++)view(151+.8*i,earlier,original);
                if(p.Engram.Encounters!=2||p.Engram.Tests!=0)throw new Exception("İlk yüz ölçümü tekrarla değişti");
                var weights=p.Engram.ProtectedWeights;memory.NoFace();
                double start=(visit?191:181-2*interval)+difference;
                At(b,start-1);recall.Cue(b,start-1,offset+start-1,link.Number);
                for(int i=0;i<=(late?3:2);i++)view(start+i*interval,later,late&&i==2?null:changed);
                bool learn=difference>=0||late&&!visit;
                if(memory.Current!=p||p.Engram.Encounters!=(learn?3:2)||learn==(weights==p.Engram.ProtectedWeights)||
                    p.Engram.Tests!=1||link.Probes!=1||!Near(link.PredictionError,4.0/7)||!Near(p.Engram.Error,4.0/7)||
                    seed!=b.Seed||decision!=b.Mind.Intention||action!=b.Action)
                    throw new Exception("Yüzün ilk görünümü ve ilk net örneği karıştı · "+visit+" / "+interval+" / "+difference);
                paths++;
            }
            Check(paths==144,"144 dizide yüzün dönüşü ilk oyla, öğrenme net örnekle zamanlanıyor ve ses beklentisi ayrı sınanıyor");

            int boundaries=0;
            foreach(string mode in new[]{"series","session","missing","unstamped","person","unlock"})
            foreach(bool enough in new[]{false,true}){
                var b=Fresh();var recall=b.Attention.Recall;recall.Enabled=true;
                var p=new Person{Vector=SpeechAxis(0).Cells};b.People.Add(p);
                At(b,100);recall.See(b,p,p.Vector,original,mode=="unstamped"?double.NaN:500);
                At(b,110);
                if(mode=="series")b.Attention.Language.NewCameraSeries(110);
                if(mode=="session"){recall.Enabled=false;recall.Enabled=true;}
                if(mode=="unlock")p.Engram.Unlock();
                if(mode=="person"){
                    var other=new Person{Vector=SpeechAxis(1).Cells};b.People.Add(other);
                    recall.See(b,other,other.Vector,original,510);
                }
                // A different stream cannot lend elapsed time. Returning to
                // a known profile on the same stream retains its own clock.
                double stamp=mode=="missing"?double.NaN:enough?529.8:530.2;
                At(b,enough?130.2:129.8);recall.See(b,p,p.Vector,changed,stamp);
                bool learn=mode=="person"?!enough:enough;
                if(p.Engram.Encounters!=(learn?2:1)||p.Engram.Tests!=0||!p.Engram.Valid(b.ObservationTime))
                    throw new Exception("Yüz saati başka kişiye veya oturuma taşındı · "+mode);
                boundaries++;
            }
            Check(boundaries==12,"12 geçişte görüntü saati oturum sınırını aşmıyor, aynı kaynaktaki kişilerin öğrenme aralığı ayrı kalıyor");
            foreach(double lag in new[]{.1,.4,.7})foreach(bool enough in new[]{false,true}){
                var b=Fresh();var recall=b.Attention.Recall;recall.Enabled=true;
                var p=new Person{Vector=SpeechAxis(0).Cells};b.People.Add(p);
                for(int i=0;i<=32;i++){At(b,100+i);recall.See(b,p,p.Vector,original,500+i);}
                At(b,132.2);recall.See(b,p,p.Vector,original,532-lag);
                At(b,140.2);recall.See(b,p,p.Vector,changed,enough?540:540-lag/2);
                if(p.Engram.Encounters!=(enough?2:1))throw new Exception("Eski kare son görüşü geriye çekti");
            }
            Check(true,"Altı dizide geç gelen eski görüntü iki görüş arasındaki süreyi uzatmıyor");
        }
        static void DeferredIdentityChecks(){
            int tested=0;
            foreach(string mode in new[]{"continuous","lost","unknown","other","permission","stale","backwards","clockSwitch","profile"}){
                Person p;var b=WordExpectation(out p,500);var recall=b.Attention.Recall;
                var identity=new PeopleMemory();var other=new Person();other.SetFace(SpeechAxis(9).Cells);b.People.Add(other);
                for(int k=0;k<3;k++){At(b,150.5+.25*k);identity.Frame(b,p.Vector,.25,null,500.5+.25*k);}
                if(identity.Current!=p)throw new Exception("İlk üç kimlik oyu eksik");
                if(mode=="lost")identity.NoFace();
                if(mode=="unknown"){At(b,151.05);identity.Frame(b,SpeechAxis(4).Cells,.05,null,501.05);}
                if(mode=="other"){At(b,151.05);recall.See(b,other,other.Vector,BandTest(0),501.05);}
                if(mode=="permission"){recall.Enabled=false;recall.Enabled=true;}
                if(mode=="profile"){b.People.Remove(p);recall.Fade(b);b.People.Add(p);}
                for(int j=1;j<=3;j++){
                    At(b,151+.25*j);
                    double stamp=mode=="stale"?501:mode=="backwards"?500:mode=="clockSwitch"?double.NaN:501+.25*j;
                    identity.Frame(b,p.Vector,.25,BandTest(0),stamp);
                }
                if(identity.Current!=p||p.Engram.Tests!=(mode=="continuous"?1:0)||p.SoundLinks.Single().Probes!=p.Engram.Tests||
                    other.Engram.Tests!=0)throw new Exception("Kimlik sürekliliği "+mode);
                tested++;
            }
            Check(tested==9,"Kimlik izinin kopması, izin kaybı ve geri giden saat bekleyen sözcük tahminini geçersiz kılıyor");
        }
        static void DeferredSpeakerChecks(){
            int good=0,neutral=0;
            foreach(double offset in new[]{0,11000})
            foreach(string mode in new[]{"valid","changed","noFace","unknown","outage","badStamp","noClock","preCue","noView","missed","late"}){
                Person p;var b=PreparedRecall(offset,out p);var s=b.Attention.Speaker;var recall=b.Attention.Recall;
                var mean=p.Speaker.ProtectedMean;var first=p.Engram.ProtectedWeights;
                var shape=BandTest(mode=="changed"?0:1);
                for(int j=1;j<=11;j++){
                    double t=200+j*.25;At(b,t+.12);
                    if(j==6){
                        double firstAt=mode=="noClock"?double.NaN:mode=="preCue"?offset+200:offset+t;
                        recall.See(b,p,p.Vector,null,firstAt);
                        if(first!=p.Engram.ProtectedWeights||p.Engram.Tests!=0)throw new Exception("Tahmin duyum yerine geçti");
                    }
                    if(j==9&&mode!="noView"){
                        if(mode=="late")At(b,t+.71);
                        recall.See(b,p,p.Vector,shape,mode=="badStamp"?offset+201.5:offset+t);
                    }
                    if(mode=="outage"&&(j==7||j==8)||mode=="missed"&&j==7)continue;
                    bool seen=j>=6&&!(mode=="noFace"&&j==7);
                    s.ViewAt(offset+t,seen,seen&&!(mode=="unknown"&&j==7)?p:null,.18,.2);
                }
                var clip=TimedVoice(b,p,206,sensorOffset:offset);
                if(clip==null||clip.Trial==0)throw new Exception("Bekleyen ses eksik "+mode);
                s.Receive(b,clip,SpeechAxis(0),true);
                bool scored=mode=="valid"||mode=="changed"||mode=="missed";
                if(p.Speaker.Checks!=(scored?1:0)||p.Engram.Tests!=p.Speaker.Checks||
                    !Near(p.Speaker.Error,mode=="changed"?.2*4/7:0)||p.Speaker.Encounters!=3||
                    p.Speaker.Recalls!=1||mean!=p.Speaker.ProtectedMean||s.Flow.Waiting!=0||
                    s.Flow[scored?VoiceResult.Reviewed:VoiceResult.Inconclusive]!=1)
                    throw new Exception("Geç görüntülü ses "+mode+" "+offset+" "+p.Engram.Tests+"/"+p.Speaker.Checks);
                if(scored)good++;else neutral++;
            }
            Check(good==6&&neutral==16,"İki cihaz saatiyle altı geç görüş doğrulandı, diğer 16 dizi konuşmacıyı ödüllendirmedi veya cezalandırmadı");
            foreach(bool lost in new[]{false,true}){
                Person p;var b=PreparedRecall(10000,out p);var s=b.Attention.Speaker;var memory=new PeopleMemory();
                for(int j=1;j<12;j++){
                    double t=200+.25*j;At(b,t+.12);
                    if(j%3==1)memory.Frame(b,p.Vector,.75,j==7?null:BandTest(1),10000+t);
                    if(lost&&j==8)memory.NoFace();
                    s.ViewAt(10000+t,true,memory.Current,.19,.2);
                }
                var clip=TimedVoice(b,p,206,sensorOffset:10000);s.Receive(b,clip,SpeechAxis(0),true);
                Check(p.Engram.Encounters==(lost?1:2)&&p.Engram.Tests==(lost?0:1)&&p.Speaker.Checks==p.Engram.Tests&&
                    s.Flow[lost?VoiceResult.Inconclusive:VoiceResult.Reviewed]==1,
                    "Üç kimlik oyundan sonra ilk net ölçüm ve 120 ms işleme gecikmesi · iz kopması "+lost);
            }
            DeferredSpeechChecks();
            OrderedVoiceChecks();
        }
        static void DeferredSpeechChecks(){
            foreach(string mode in new[]{"same","foreign","notSpeech","short","overlap","queued"}){
                Person p;var b=PreparedRecall(10000,out p);var s=b.Attention.Speaker;var recall=b.Attention.Recall;
                var stored=p.Speaker.ProtectedMean;
                for(int j=1;j<=8;j++)s.ViewAt(10200+j*.25,false,null,0);
                At(b,202);var between=s.Capture(b,10202,mode=="overlap"?1.75:1.5,false);
                if(between==null)throw new Exception("Ara ses kesiti eksik");
                b.VisiblePerson=p;b.PersonSeen=true;
                for(int j=1;j<=7;j++){
                    double t=202+j*.25;At(b,t+.1);
                    if(j==1||j==4)recall.See(b,p,p.Vector,j==1?null:BandTest(1),10000+t);
                    s.ViewAt(10000+t,true,p,.18,.2);
                    if(j==(mode=="queued"?6:2))
                        s.Receive(b,between,SpeechAxis(mode=="same"?0:1,0,mode=="short"?95:180),mode!="notSpeech");
                }
                var clip=TimedVoice(b,p,207,sensorOffset:10000);s.Receive(b,clip,SpeechAxis(0),true);
                bool uncertain=mode=="foreign"||mode=="queued";
                Console.WriteLine("Ara ses · {0} · görsel sınama {1} · ses sınaması {2}",mode,p.Engram.Tests,p.Speaker.Checks);
                if(p.Speaker.Checks!=(uncertain?0:1)||p.Speaker.Encounters!=3||p.Speaker.Recalls!=1||
                    p.Speaker.ProtectedMean!=stored||s.Flow.Waiting!=0||
                    s.Flow[uncertain?VoiceResult.Inconclusive:VoiceResult.Reviewed]!=1)
                    throw new Exception("İlk net görünümde araya giren ses "+mode);
            }
            Check(true,"Aradaki yabancı ses net görüntüden önce veya sonra çözülse de konuşmacı şablonunu değiştirmiyor");
        }
    }
}
