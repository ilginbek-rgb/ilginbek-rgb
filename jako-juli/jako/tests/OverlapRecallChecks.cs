using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird OverlapWord(out Person person,double offset=0){
            var b=WordExpectation(out person);
            var r=b.Attention.Recall;r.Clear();
            person.Engram.Pattern=VisibleBands(BandTest(1),255);
            r.Cue(b,150,offset+150,person.SoundLinks.Single().Number);
            return b;
        }
        static void OverlapRecallChecks(){
            var old=BandTest(1);var different=BandTest(0);
            var firstHalf=VisibleBands(old,255);
            int total=0,comparable=0;
            for(int mask=0;mask<=65535;mask++){
                int bits=0;for(int n=mask;n!=0;n&=n-1)bits++;
                if(bits!=8)continue;
                total++;double mismatch;
                if(!VisualRecall.CompareVisible(firstHalf,VisibleBands(different,mask),out mismatch))continue;
                if(!Near(mismatch,4.0/7))throw new Exception("Ortak bölge kendini doğruladı");
                comparable++;
            }
            Check(total==12870&&comparable==849,
                "12.870 sekizli örtüde yalnız 849 ölçülebilir karşılaştırma var, çelişki tamamında korunuyor");

            int immediate=0,deferred=0,ignored=0;
            foreach(bool changed in new[]{false,true})foreach(int common in new[]{0,1,2,3,4,5,6,7,8})
            foreach(double delay in new[]{.25,1.299,1.3,1.301,1.6}){
                Person p;var b=OverlapWord(out p);var r=b.Attention.Recall;
                int seed=b.Seed;var action=b.Action;var identity=p.Vector.ToArray();
                var link=p.SoundLinks.Single();var track=new object();
                double strength=r.Strength(150);
                // This view is independently useful. Its unshared half points
                // the other way and must never become part of the prediction.
                var partial=VisibleBands(old,65280|((1<<common)-1));
                Array.Copy(different,64,partial,64,64);FaceModel.Normalize(partial);
                At(b,151);r.See(b,p,p.Vector,partial,151,track);
                var saved=p.Engram.ProtectedWeights;
                bool early=common>=6,late=!early&&delay<=CameraTimeline.SightTimeout;
                if(link.Probes!=(early?1:0)||p.Engram.Encounters!=2||p.Engram.Last!=151||
                    r.Anticipation(151)!=0||!r.Activity.Skip(64).SequenceEqual(partial.Skip(64)))
                    throw new Exception("İlk bağımsız görsel gözlem "+common);
                At(b,151+delay);r.See(b,p,p.Vector,changed?different:old,151+delay,track);
                double expected=late&&changed?4.0/7:0;
                if(!Near(r.Surprise(b.ObservationTime),expected*strength*Math.Exp(-(1+delay)/12)))
                    throw new Exception("İlk ipucunun gücü değişti "+common+" "+delay);
                for(int j=1;j<=20;j++){
                    double t=151+delay+j*.25;At(b,t);r.See(b,p,p.Vector,old,t,track);
                }
                if(p.Engram.Tests!=(early||late?1:0)||link.Probes!=p.Engram.Tests||!Near(p.Engram.Error,expected)||
                    !Near(link.PredictionError,expected)||p.Engram.Encounters!=2||saved!=p.Engram.ProtectedWeights||
                    !identity.SequenceEqual(p.Vector)||seed!=b.Seed||action!=b.Action)
                    throw new Exception("Örtüşme sırası "+common+" "+delay+" "+changed);
                if(early)immediate++;else if(late)deferred++;else ignored++;
            }
            Check(immediate==30&&deferred==36&&ignored==24,
                "90 dizide 30 ilk ve 36 gecikmeli sınama, 24 zaman aşımı, her ziyarette tek görsel öğrenme");
            OverlapBreaks();OverlapSpeakerChecks();OverlapJointChecks();
        }
        static void OverlapJointChecks(){
            int measured=0,skipped=0;
            foreach(int count in new[]{1,2,5})foreach(int hz in new[]{2,4,8})
            foreach(bool changed in new[]{true,false})foreach(double offset in new[]{0,11000})
            foreach(string mode in new[]{"clean","lost","clock","series","switch","first","gap"}){
                Person p,other;var b=LinkedCues(count,out p,out other);var r=b.Attention.Recall;
                var identity=new PeopleMemory();p.Engram.Pattern=VisibleBands(BandTest(1),255);
                var numbers=p.SoundLinks.Select(l=>l.Number).ToArray();
                At(b,230);r.Cue(b,230,offset+230,numbers.Concat(numbers).Reverse().ToArray());
                var partial=VisibleBands(BandTest(0),65280);var final=BandTest(changed?0:1);
                for(int j=0;j<=10;j++){
                    double t=230.5+j/(double)hz,stamp=offset+t;At(b,t);
                    if(mode=="gap"&&j<=2)stamp-=.45;
                    if(j==3)switch(mode){
                        case "lost":identity.NoFace();break;
                        case "clock":stamp=offset+230.5+2.0/hz;break;
                        case "series":b.Attention.Language.NewCameraSeries(t);break;
                        case "switch":b.Attention.Speaker.Enabled=true;break;
                    }
                    var view=mode=="first"&&j==2?null:j<4?partial:final;
                    identity.Frame(b,p.Vector,1.0/hz,view,stamp);r.Fade(b);
                }
                bool score=mode=="clean"||mode=="first"||mode=="gap"&&hz>2;
                if(p.Engram.Tests!=(score?1:0)||p.Engram.Encounters!=2||other.Engram.Tests!=0||
                    !Near(p.Engram.Error,changed&&score?4.0/7:0)||other.SoundLinks.Single().ReviewMass!=0||
                    p.SoundLinks.Any(l=>!Near(l.ReviewMass,l.Pairings>2&&score?1.0/count:0)))
                    throw new Exception("Gecikmeli ortak ipucu "+mode+" "+count+" "+hz+" "+offset);
                if(score)measured++;else skipped++;
            }
            Check(measured==96&&skipped==156,
                "252 kimlik dizisinde ortak sözcükler 96 kez tek sınamayı paylaşıyor, 156 kesinti kanıt üretmiyor");
        }
        static void OverlapBreaks(){
            int checkedTracks=0;
            foreach(string mode in new[]{"track","ambiguous","person","profile","series","permission","replay",
                "backwards","noStamp","sampleGap","deliveryGap","session","profileMode","firstBlank","onlyPartial","staleStart","identity"}){
                Person p;var b=OverlapWord(out p);var r=b.Attention.Recall;var track=new object();
                var partial=VisibleBands(BandTest(0),65280);var view=BandTest(1);
                if(mode=="firstBlank"){At(b,150.25);r.See(b,p,p.Vector,null,150.25,track);}
                At(b,151);r.See(b,p,p.Vector,partial,151,track);
                At(b,151.2);
                switch(mode){
                    case "track":track=new object();break;
                    case "ambiguous":r.AmbiguousView();break;
                    case "person":
                        var other=new Person();other.SetFace(SpeechAxis(9).Cells);b.People.Add(other);
                        r.See(b,other,other.Vector,view,151.2,track);break;
                    case "profile":b.People.Remove(p);r.Fade(b);b.People.Add(p);break;
                    case "series":b.Attention.Language.NewCameraSeries(b.ObservationTime);break;
                    case "permission":r.Enabled=false;r.Enabled=true;break;
                    case "identity":r.See(b,p,SpeechAxis(5).Cells,view,151.2,track);break;
                    case "session":r.Clear();break;
                    case "profileMode":b.Attention.Speaker.Enabled=true;break;
                    default:r.See(b,p,p.Vector,partial,151.2,track);break;
                }
                double stamp=mode=="replay"?151.2:mode=="backwards"?151:mode=="noStamp"?double.NaN:
                    mode=="sampleGap"?152.31:151.75;
                At(b,mode=="deliveryGap"?152.31:151.75);
                r.See(b,p,p.Vector,mode=="onlyPartial"?partial:view,stamp,track,mode=="staleStart"?149:151);
                if(p.Engram.Tests!=0||p.SoundLinks.Single().Probes!=0||p.Engram.Encounters!=2)
                    throw new Exception("Kesintili görsel sınama "+mode);
                checkedTracks++;
            }
            Check(checkedTracks==17,"17 kesinti ve yetersiz örtüşme koşulunda önceki iz puanlanmıyor");
        }
        static void OverlapSpeakerChecks(){
            int reviewed=0,neutral=0;
            foreach(double offset in new[]{0,11000})
            foreach(string mode in new[]{"partial","flip","track","late","gap","blank","stale","series","lost","repeat","ambiguous"}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var r=b.Attention.Recall;
                p.Engram.Pattern=VisibleBands(BandTest(1),255);
                foreach(int time in new[]{45,80,115})p.Speaker.Learn(SpeechAxis(0),time,1);
                s.Receive(b,SpeechWindow(b,null,200,sensorOffset:offset),SpeechAxis(0),true);
                var track=new object();var partial=VisibleBands(BandTest(0),65280);
                double strength=r.Strength(200);var original=p.Speaker.ProtectedMean;
                bool changed=mode=="flip"||mode=="repeat";
                for(int j=1;j<=11;j++){
                    double t=200+j*.25;At(b,t+.12);
                    if(j==6)r.See(b,p,p.Vector,partial,offset+t,track);
                    if(j==7&&mode=="series")b.Attention.Language.NewCameraSeries(b.ObservationTime);
                    if(j==7&&mode=="blank")r.See(b,p,p.Vector,null,offset+t,track);
                    if(j==7&&mode=="ambiguous")r.AmbiguousView();
                    if(j==8&&mode=="repeat")r.See(b,p,p.Vector,partial,offset+t,track);
                    if(j==9){
                        if(mode=="late")At(b,t+.71);
                        r.See(b,p,p.Vector,BandTest(changed?0:1),mode=="stale"?offset+201.5:offset+t,mode=="track"?new object():track);
                    }
                    if(mode=="gap"&&(j==7||j==8))continue;
                    bool seen=j>=6&&!(mode=="lost"&&j==7);
                    s.ViewAt(offset+t,seen,seen?p:null,.18,.2);
                }
                bool score=mode=="partial"||changed||mode=="blank";
                if(p.Speaker.Checks!=0||!Near(r.Surprise(202.37),changed?strength*Math.Exp(-2.37/12)*4/7:0))
                    throw new Exception("Bağımsız ikinci ses öncesi "+mode);
                var clip=TimedVoice(b,p,206,sensorOffset:offset);s.Receive(b,clip,SpeechAxis(0),true);
                if(p.Engram.Tests!=(score?1:0)||p.Speaker.Checks!=p.Engram.Tests||p.Engram.Encounters!=2||
                    p.Speaker.Encounters!=3||p.Speaker.Recalls!=1||p.Speaker.ProtectedMean!=original||
                    !Near(p.Speaker.Error,changed?.2*4/7:0)||s.Flow.Waiting!=0)
                    throw new Exception("Gecikmiş görsel kanıt ve ses "+mode);
                if(score)reviewed++;else neutral++;
            }
            Check(reviewed==8&&neutral==14,"İki cihaz saatinde sekiz konuşmacı sınaması, 14 kesintide tarafsız sonuç");
        }
    }
}
