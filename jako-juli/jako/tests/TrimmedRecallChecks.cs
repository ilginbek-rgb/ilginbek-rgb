using System;
using System.Linq;
namespace Tunek {
    public static partial class Checks {
        static void TrimmedRecallChecks(){
            foreach(var mode in new[]{"cut","gain","reverse","other"}){
                int count=0,repeat=0,verified=0,next=0;
                var random=new Random(238419);
                for(int i=0;i<48;i++){
                    int n=12,cut=1+i%4,left=random.Next(0,cut+1);
                    var full=GainLevels(n,random.Next(100,10000000));
                    var pcm=EdgeEnvelope(full);
                    var part=full.Skip(left).Take(n+1-cut).ToArray();
                    var copy=new short[(n-cut)*Acoustics.Rate/4];
                    Array.Copy(pcm,left*Acoustics.Rate/4,copy,0,copy.Length);
                    if(mode=="other"){part=GainLevels(n-cut,random.Next(1,9000000));copy=EdgeEnvelope(part);}
                    if(mode=="gain")for(int j=0;j<copy.Length;j++)copy[j]=(short)(.48*copy[j]);
                    bool rev=mode=="reverse";
                    var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var t=p.Speaker;var voice=SpeechAxis(0);
                    foreach(int at in new[]{45,80,115})t.Learn(voice,at,1);
                    t.Recalls=t.Checks=1;t.Error=.8;var stored=t.ProtectedMean;
                    b.Time=420;b.PersonSeen=false;b.VisiblePerson=null;
                    double duration=rev?(n-cut)*.25:3;
                    for(int j=0;j<=12;j++)s.ViewAt(417+.25*j,false,null,0);
                    var cue=s.Capture(b,420,duration,false,rev?copy:pcm);
                    var shape=cue.ReplayShape;var act=b.Action;int seed=b.Seed;
                    s.Receive(b,cue,voice,true);VisibleAfterCue(b,p,BandTest(1),420);
                    for(double j=421.75;j<425-(rev?3:(n-cut)*.25);j+=.25)s.ViewAt(j,true,p,.14,.2);
                    var v=GainWindow(b,p,425,rev?full:part,rev?pcm:copy,0);
                    if(v==null||!v.Distinct||!v.Reviewable){s.Clear();continue;}
                    count++;
                    if(v.CueReplay&&v.ReplayShape!=null)throw new Exception("Tekrarın ses özeti bekletildi");
                    s.Receive(b,v,voice,true);s.Receive(b,v,voice,true);
                    if(t.Checks==2&&s.Flow[VoiceResult.Reviewed]==1&&shape.All(z=>z==0)&&
                        t.Encounters==3&&t.ProtectedMean==stored&&s.Flow.Waiting==0&&
                        b.Action==act&&b.Seed==seed)verified++;
                    if(cue.ReplayShape==null&&shape.Any(z=>z!=0)&&t.Recalls==2&&t.Checks==1&&t.Error==.8&&
                        t.Encounters==3&&p.Engram.Tests==1&&s.Flow[VoiceResult.Repeat]==1){
                        repeat++;
                        s.Receive(b,VariedUtterance(b,p,428,93,false,length:10),voice,true);
                        if(t.Checks==2&&Near(t.Error,.4)&&t.ProtectedMean==stored&&shape.All(z=>z==0)&&
                            b.Action==act&&b.Seed==seed&&s.Flow.Waiting==0&&Ended(s.Flow)==3)next++;
                    }
                    s.Clear();
                }
                if(mode=="other")
                    Check(count==47&&verified==count&&repeat==0,
                        "Farklı süredeki bağımsız 47 ses kendi başına yüz beklentisini sınayabiliyor");
                else
                    Check(count==48&&repeat==count&&next==count&&verified==0,
                        "Kırpılmış ipucu kendini doğrulamıyor ve sonraki sınama açık kalıyor · "+mode);
            }
        }
    }
}
