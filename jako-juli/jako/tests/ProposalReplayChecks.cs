using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ProposalReplayChecks(){
            int shifted=0,clean=0,similar=0,abandoned=0,changed=0,unrelated=0;
            foreach(string mode in new[]{"shift","clean","similar","abandoned","changed","unrelated"})
            for(int k=0;k<24;k++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                var a=SpeechAxis(0);int id=875137+113*k;
                bool replace=mode=="abandoned"||mode=="changed"||mode=="unrelated";
                int state=b.Seed;var action=b.Action;byte[] first=null;
                for(int j=0;j<(replace?4:3);j++){
                    int token=mode=="clean"||replace&&j!=2||mode=="unrelated"?id+13*j:id;
                    int delay=mode=="shift"?60*j:mode=="abandoned"&&j==2?99:0;
                    bool near=mode=="similar"&&j>0||mode=="changed"&&j==2;
                    var w=ShiftTraining(b,p,220+j*40,token,delay,946271+k*233+j,near);
                    if(j==0)first=w.ReplayShape;
                    s.Receive(b,w,replace&&j==0?SpeechAxis(1):a,true);
                    s.Receive(b,w,SpeechAxis(1),true);
                    if(j==1&&first.All(x=>x==0)||j==2&&first.Any(x=>x!=0))
                        throw new Exception("Aday özeti kendi süresini korumadı "+mode);
                }
                var t=p.Speaker;bool paired=t.Encounters==2&&t.VerifiedFloor>0&&t.Mean.SequenceEqual(a.Cells);
                if(state!=b.Seed||action!=b.Action||t.Recalls!=0||s.Flow.Started!=Ended(s.Flow)||
                    s.Flow.Waiting!=0||s.Flow[VoiceResult.Restarted]!=(replace?1:0))
                    throw new Exception("Adayın bağımsızlığı bozuldu "+mode);
                switch(mode){
                    case "shift":if(t.Encounters==0&&s.Flow[VoiceResult.Repeat]>=1)shifted++;break;
                    case "clean":if(paired)clean++;break;
                    case "similar":if(paired)similar++;break;
                    case "abandoned":if(t.Encounters==0&&s.Flow[VoiceResult.Repeat]==1)abandoned++;break;
                    case "changed":if(paired)changed++;break;
                    case "unrelated":if(paired)unrelated++;break;
                }
                s.Clear();
            }
            Check(shifted==24&&clean==24,"İlk tanışmada üç kaymış kopya çift kurmuyor, üç ayrı kesit kurabiliyor");
            Check(similar>4&&changed>=18&&unrelated==24,"Benzer ritimli ayrı kesitler ile aday değişimi · "+similar+", "+changed+", "+unrelated);
            Check(abandoned==24,"Yerini başka adaya bırakan kesit 80 saniye sonra kaydırılarak tekrar oy veremiyor");
            var bird=Fresh();var person=SpeakerOwner(bird);var binding=bird.Attention.Speaker;
            var w1=VariedUtterance(bird,person,100,17,false);var data=w1.ReplayShape;
            binding.Receive(bird,w1,SpeechAxis(0),true);
            binding.Enabled=false;
            Check(data.All(x=>x==0)&&person.Speaker.Encounters==0&&binding.Flow.Started==0,
                "İzin kapanınca doğrulanmamış adayın karşılaştırma özeti de siliniyor");
        }
    }
}
