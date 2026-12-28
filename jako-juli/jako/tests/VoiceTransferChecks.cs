using System;

namespace Tunek
{
    public static partial class Checks
    {
        static SpeechPrint VoiceAtCosine(double z,int axis){
            var cells=new float[SpeechPrint.Size];
            cells[0]=(float)z;cells[axis]=(float)Math.Sqrt(1-z*z);
            return SpeechPrint.From(cells,180);
        }
        static void VoiceTransferChecks(){
            // Equal distances from the prototype need not mean equal speakers.
            int compatible=0,conflicting=0,ambiguous=0,interrupted=0;
            foreach(double z in new[]{.85,.90,.93,.94,.97,.98})
            foreach(string mode in new[]{"mean","rotated","same","interrupted","unrelated"}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var f=s.Flow;
                var a=SpeechAxis(0);var x=SpeechAxis(1);var cue=VoiceAtCosine(z,2);
                var t=p.Speaker;foreach(int at in new[]{45,80,115})t.Learn(a,at,1);
                var mean=t.ProtectedMean;var action=b.Action;int seed=b.Seed;
                s.Receive(b,SpeechWindow(b,null,220),cue,true);
                bool broken=mode=="interrupted";
                if(broken){
                    var middle=BetweenClips(b,0,220,222,1.5);
                    s.Receive(b,middle,x,true);ConfirmedShape(b,p,222.25);
                }else VisibleAfterCue(b,p,BandTest(1),220);
                var clip=VariedUtterance(b,p,broken?226:225,100,false);
                var check=mode=="same"?cue:mode=="mean"?a:mode=="rotated"?VoiceAtCosine(z,3):x;
                s.Receive(b,clip,check,true);s.Receive(b,clip,check,true);
                long comparisons=f.Compatible+f.Conflicting+f.Ambiguous;
                // Only the two same-direction offsets at .93 and .94
                // cross the shared-residual bound. Orthogonal offsets at
                // the very same distances remain comparable.
                bool shifted=mode=="same"&&(z==.93||z==.94);
                bool neutral=!broken&&mode!="unrelated"&&(z<.92||shifted);
                if(comparisons!=(broken?0:1)||p.Engram.Tests!=(broken?0:1)||t.Recalls!=1||
                    f.Ambiguous!=(neutral?1:0)||
                    f.Compatible+f.Conflicting!=t.Checks||t.Checks!=f[VoiceResult.Reviewed]||
                    f[VoiceResult.Inconclusive]!=1-t.Checks||f.Waiting!=0||f.Started!=Ended(f)||
                    t.Encounters!=3||t.ProtectedMean!=mean||b.Seed!=seed||b.Action!=action||
                    f.Conflicting!=(mode=="unrelated"?1:0))
                    throw new Exception("Bağımsız karşılaştırma sayacı "+z+" "+mode);
                compatible+=(int)f.Compatible;conflicting+=(int)f.Conflicting;
                ambiguous+=(int)f.Ambiguous;if(broken)interrupted++;
                s.Clear();
                if(f.Compatible+f.Conflicting+f.Ambiguous!=0||f.Started!=0)
                    throw new Exception("Oturumdan ses karşılaştırması kaldı");
            }
            Check(compatible==10&&conflicting==6&&ambiguous==8&&interrupted==6,
                "30 yapay dizide uyum, çelişki, akustik belirsizlik ve araya giren ses ayrı sayılıyor");
            VoiceTransferStudy();
        }
        static void VoiceTransferStudy(){
            // These two alternatives are counterfactual calculations only.
            // No alternative may change the inputs selected by the real path.
            int global=0,soft=0,cap=0,attempts=0,scores=0,repeats=0;
            foreach(double z in new[]{.85,.90,.93,.94}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var f=s.Flow;
                var a=SpeechAxis(0);var x=SpeechAxis(1);var cue=VoiceAtCosine(z,2);
                var t=p.Speaker;foreach(int at in new[]{45,80,115})t.Learn(a,at,1);
                var mean=t.ProtectedMean;int n=0;
                while(n<100&&t.Evidence(cue,220+n*40,b.Traits.Retention)>=.12){
                    int at=220+n*40;
                    s.Receive(b,SpeechWindow(b,null,at),cue,true);
                    VisibleAfterCue(b,p,BandTest(1),at);
                    s.Receive(b,VariedUtterance(b,p,at+5,100+n,false),x,true);n++;
                }
                // The same future instant on both sides removes the decay confound.
                const int probe=5000;
                int count=t.Checks;double error=t.Error;
                double before=t.Evidence(cue,probe,b.Traits.Retention);
                double raw=before/(1-error*count/(count+3.0));
                if(n==100||t.Recalls!=n||count!=f.Conflicting||f[VoiceResult.Repeat]!=n-count||
                    before>=.12||!Near(error,.8))throw new Exception("Çelişki dizisi "+z);
                attempts+=n;scores+=count;repeats+=(int)f[VoiceResult.Repeat];
                for(int j=0;j<10&&t.Checks==count;j++){
                    int at=220+(n+j)*40;
                    s.Receive(b,SpeechWindow(b,null,at),a,true);
                    VisibleAfterCue(b,p,BandTest(1),at);
                    s.Receive(b,VariedUtterance(b,p,at+5,1000+j,false),a,true);
                }
                double after=t.Evidence(cue,probe,b.Traits.Retention);
                if(f.Compatible!=1||t.Checks!=count+1||f.Ambiguous!=0||t.Encounters!=3||
                    t.ProtectedMean!=mean||f.Waiting!=0||Ended(f)!=f.Started||
                    !Near(after,t.Evidence(VoiceAtCosine(z,3),probe,b.Traits.Retention)))
                    throw new Exception("Tek sınama başka ses örneği öğretti "+z);
                // All earlier observations had error .8 at z. The new one
                // had zero error at 1. No utterance or vector history needed.
                double w=Math.Max(0,1-(1-z)/.08);
                double local=(error*count+3*t.Error)/(count+w+3);
                double blended=raw*(1-local*t.Checks/(t.Checks+3.0));
                double limited=Math.Min(after,raw*(1-error*count/(count+w+3.0)));
                if(after>=.12)global++;if(blended>=.12)soft++;if(limited>=.12)cap++;
            }
            // CoarseRhythmCollisions separately verifies that 137/153 and
            // 163/166 are different excerpts despite their similar rhythms.
            Check(scores==135&&repeats==15&&attempts==scores+repeats,
                "150 sesli hatırlamanın 135'i çelişki olarak puanlanıyor, 15 kesit tekrar sayılıyor");
            Check(global==4&&soft==3&&cap==2,
                "Eşik geçişi karşı deneyi · genel 4, yumuşak yerel 3, yerel üst sınır 2");
        }
    }
}
