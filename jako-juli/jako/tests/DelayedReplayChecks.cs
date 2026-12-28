using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void DelayedReplayChecks(){
            int stopped=0,expired=0,changed=0,added=0;
            foreach(string mode in new[]{"minute","limit","expired","replaced"})for(int k=0;k<24;k++){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;var a=SpeechAxis(0);
                int id=875137+113*k;var initial=ShiftTraining(b,p,220,id,0,k);
                var detail=initial.ReplayShape;var decision=b.Action;int seed=b.Seed;
                s.Receive(b,initial,a,true);var prior=p.Speaker.ProtectedMean;
                At(b,281);s.Expire(b);
                if(detail==null||detail.Any(x=>x!=0))throw new Exception("Ayrıntılı özetin süresi uzadı");
                if(mode=="replaced"){
                    var replacement=new SpeakerTrace();p.Speaker=replacement;
                    foreach(int at in new[]{45,80,115})replacement.Learn(a,at,1);
                }
                int when=mode=="limit"?1120:mode=="expired"?1121:281;
                var later=ShiftTraining(b,p,when,id,99,k);
                int d=0;for(int mask=initial.Rhythm^later.Rhythm;mask!=0;mask&=mask-1)d++;
                s.Receive(b,later,a,true);s.Receive(b,later,a,true);
                if(s.Flow.Waiting!=0||s.Flow.Started!=Ended(s.Flow)||s.Flow.Started!=2||
                    decision!=b.Action||seed!=b.Seed||p.Speaker.Recalls!=0)
                    throw new Exception("Gecikmeli ses karşılaştırması başka bir yol açtı");
                if(mode=="expired"){if(p.Speaker.Encounters==5&&s.Flow[VoiceResult.Repeat]==0)expired++;}
                else if(mode=="replaced"){if(p.Speaker.Encounters==4&&s.Flow[VoiceResult.Repeat]==0)changed++;}
                else if(p.Speaker.Encounters==4&&prior==p.Speaker.ProtectedMean&&s.Flow[VoiceResult.Repeat]==1){
                    stopped++;if(d>=4)added++;
                }
                s.Clear();
            }
            Check(stopped==48&&added>32,"61 ve 900 saniyedeki kaymış kopyalar yeni örnek olmuyor, ek engel "+added+"/48");
            Check(expired==24&&changed==24,"901 saniye veya profil değişiminde önceki ritim yeni sesi engellemiyor");
            LateProposalReplay();
            DifferentCarrierReplay();
            CoarseRhythmCollisions();
            SpanReplayChecks();
            GainReplayChecks();
        }
        static void CoarseRhythmCollisions(){
            // Independent envelopes from the mixed history study and the
            // conflict transfer study. Each pair collides in the 24-bit test.
            int separated=0,replays=0;
            foreach(var pair in new[]{new[]{978692,3120536,8},new[]{623914,3120980,8},
                new[]{437994,3122275,8},new[]{137,153,12},new[]{163,166,12}}){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;var a=SpeechAxis(0);
                int seed=b.Seed;var action=b.Action;
                var first=VariedUtterance(b,p,220,pair[0],false,length:pair[2]);
                var detail=first.ReplayShape;s.Receive(b,first,a,true);
                var second=VariedUtterance(b,p,281,pair[1],false,length:pair[2]);
                int d=0;for(int m=first.Rhythm^second.Rhythm;m!=0;m&=m-1)d++;
                if(d>3||detail.Any(x=>x!=0)||second.Different==null||second.Different.Count!=1)
                    throw new Exception("Beklenen kaba ritim çakışması sınanmadı");
                s.Receive(b,second,a,true);
                if(p.Speaker.Encounters==5&&s.Flow[VoiceResult.Repeat]==0)separated++;
                for(int i=0;i<2;i++){
                    var again=VariedUtterance(b,p,342+61*i,pair[i],false,length:pair[2]);
                    s.Receive(b,again,a,true);s.Receive(b,again,a,true);
                }
                if(p.Speaker.Encounters==5&&s.Flow[VoiceResult.Repeat]==2)replays++;
                if(b.Seed!=seed||b.Action!=action||s.Flow.Started!=4||Ended(s.Flow)!=4||s.Flow.Waiting!=0)
                    throw new Exception("Çakışma denetimi dışarıya taştı");
                s.Clear();
            }
            Check(separated==5,"Kaba ritimleri çakışan beş ayrı ses çifti ayrı deneyim sayılıyor");
            Check(replays==5,"İki sesin de sonraki kopyası engelleniyor, başka bir eşleşme onu geçersiz kılamıyor");
        }
        static void LateProposalReplay(){
            int kept=0;
            for(int k=0;k<24;k++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var a=SpeechAxis(0);
                int id=875137+113*k;
                var first=ShiftTraining(b,p,220,id,0,k);var data=first.ReplayShape;
                s.Receive(b,first,SpeechAxis(1),true);
                var second=ShiftTraining(b,p,290,id+13,0,k);
                if(data.Any(x=>x!=0))throw new Exception("Eski adayın ayrıntısı hâlâ açık");
                s.Receive(b,second,a,true);
                s.Receive(b,ShiftTraining(b,p,330,id,99,k),a,true);
                s.Receive(b,ShiftTraining(b,p,370,id+39,0,k),a,true);
                if(p.Speaker.Encounters==0&&s.Flow[VoiceResult.Repeat]==1&&s.Flow[VoiceResult.Restarted]==1)kept++;
                s.Clear();
            }
            Check(kept==24,"Ayrıntısı silindikten sonra reddedilen adayın kaymış kopyası yeni çifti doğrulamıyor");
        }
        static void DifferentCarrierReplay(){
            var rng=new Random(71039);
            var levels=Enumerable.Range(0,13).Select(i=>.1+.8*rng.NextDouble()).ToArray();
            var pcm=EdgeEnvelope(levels);var shape=VoiceReplay.Describe(pcm);
            for(int j=0;j<pcm.Length;j++)pcm[j]=(short)(((j/3)%2==0?1:-1)*Math.Abs((int)pcm[j]));
            var other=VoiceReplay.Describe(pcm);
            Check(VoiceReplay.Cadence(shape,0)==VoiceReplay.Cadence(other,0)&&
                Math.Abs(VoiceReplay.Variation(shape)-VoiceReplay.Variation(other))>8&&
                VoiceReplay.Variation(VoiceReplay.Describe(pcm.Take(Acoustics.Rate).ToArray()))<0&&
                VoiceReplay.Variation(VoiceReplay.Describe(Enumerable.Repeat((short)2000,48000).ToArray()))<0,
                "Aynı zarfın başka frekansı ayrılıyor, kısa veya düz kesit ek engel üretmiyor");
        }
    }
}
