using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void CheckVoiceReview(Bird bird,Person p,int at,int id,SpeechPrint cue,SpeechPrint check,double delay=0){
            var s=bird.Attention.Speaker;
            int recalls=p.Speaker.Recalls,views=p.Engram.Tests;
            s.Receive(bird,SpeechWindow(bird,null,at),cue,true);
            VisibleAfterCue(bird,p,BandTest(1),at);
            var clip=VariedUtterance(bird,p,at+5,id,false);
            if(clip==null||!clip.Reviewable||!clip.Distinct||clip.Trial==0)
                throw new Exception("Bağımsız ses sınaması oluşmadı · "+id);
            At(bird,at+5+delay);s.Receive(bird,clip,check,true);s.Receive(bird,clip,check,true);
            if(p.Speaker.Recalls!=recalls+1||p.Engram.Tests!=views+1||
                s.Flow.Waiting!=0||s.Flow.Started!=Ended(s.Flow))
                throw new Exception("Ses ve görsel sınamanın sayıları ayrılmadı · "+id);
        }
        static void VoiceReviewChecks(){
            var a=SpeechAxis(0);var r=new Random(113593);
            var near=StudyVoice(r,.86,0,16);var weak=StudyVoice(r,.61,0,16);
            var far=StudyVoice(r,.10,0,16);
            var rotated=new float[SpeechPrint.Size];rotated[0]=near.Cells[0];rotated[2]=near.Cells[1];
            var equal=SpeechPrint.From(rotated,180);
            foreach(string mode in new[]{"AA","BA","AB","BB","NA","AC","AX"}){
                int consistent=0;
                // Verify both sides of expiry and simulated decoder lag.
                foreach(int time in new[]{420,1044,1051,1600})foreach(double delay in new[]{0,2.75}){
                    var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                    for(int i=0;i<4;i++)s.Receive(b,VariedUtterance(b,p,80+35*i,i+1,false),a,true);
                    var trace=p.Speaker;trace.Recalls=trace.Checks=1;trace.Error=.8;
                    var key=trace.ProtectedMean;var mean=trace.Mean.ToArray();int seed=b.Seed;var act=b.Action;
                    var cue=mode[0]=='B'?near:mode[0]=='N'?equal:a;
                    var check=mode[1]=='B'?near:mode[1]=='X'?far:mode[1]=='C'?weak:a;
                    double before=trace.Evidence(a,2000,1);
                    CheckVoiceReview(b,p,time,8,cue,check,delay);
                    bool scored=mode=="AA"||mode=="AX";
                    double after=trace.Evidence(a,2000,1);
                    bool trust=mode=="AA"?after>before&&Near(trace.Error,.4):
                        mode=="AX"?after<before&&Near(trace.Error,.8):after==before&&trace.Error==.8;
                    if(trust&&trace.Checks==(scored?2:1)&&s.Flow[scored?VoiceResult.Reviewed:VoiceResult.Inconclusive]==1&&
                        key==trace.ProtectedMean&&mean.SequenceEqual(trace.Mean)&&trace.Encounters==3&&
                        seed==b.Seed&&act==b.Action)consistent++;
                }
                Check(consistent==8,"İki bağımsız ses, iki çözüm süresi ve dört gözlem zamanı · "+mode);
            }
            // Older profiles have no recent validation metadata. A test must
            // not become an update, even when replayed after its trial ends.
            var bird=Fresh();var owner=SpeakerOwner(bird);var binding=bird.Attention.Speaker;
            var t=owner.Speaker;foreach(int when in new[]{45,80,115})t.Learn(a,when,1);
            t.Recalls=t.Checks=1;t.Error=.8;var stored=t.ProtectedMean;
            CheckVoiceReview(bird,owner,220,11,near,a);
            binding.Receive(bird,VariedUtterance(bird,owner,265,11,false),a,true);
            Check(binding.Flow[VoiceResult.Repeat]==1&&t.Checks==1&&t.Error==.8&&t.ProtectedMean==stored,
                "Eski profilde belirsiz denetimin tekrarı ne ses ortalamasını ne güveni değiştiriyor");
            for(int i=0;i<3;i++)CheckVoiceReview(bird,owner,310+40*i,12+i,a,a);
            Check(t.Recalls==5&&t.Checks==4&&Near(t.Error,.2)&&stored==t.ProtectedMean&&
                t.Encounters==3&&binding.Flow[VoiceResult.Reviewed]==3,
                "Belirsiz kesitten sonra üç bağımsız uyumlu sınama önceki hatayı 0,8’den 0,2’ye indiriyor");
        }
    }
}
