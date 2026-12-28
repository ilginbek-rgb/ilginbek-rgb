using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void CueEvidenceChecks(){
            var voice=SpeechAxis(0);var other=SpeechAxis(1);
            Person p;var b=CueTrialBird(1081,0,out p);var s=b.Attention.Speaker;
            var initial=p.Speaker.ProtectedMean;var choice=b.Action;int seed=b.Seed;
            s.Receive(b,VariedUtterance(b,p,425,914,false),voice,true);
            double second=0,visual=0;bool unchanged=true;
            foreach(int at in new[]{436,452,468,483}){
                var w=ReplayCue(b,at,at==468?1473:1081);
                s.Receive(b,w,voice,true);s.Receive(b,w,voice,true);
                VisibleAfterCue(b,p,BandTest(at==436?0:1),at);
                var reply=VariedUtterance(b,p,at+5,at*11,false);
                s.Receive(b,reply,at==436?other:voice,true);
                s.Receive(b,reply,other,true);
                if(at==436){second=p.Speaker.Error;visual=p.Engram.Error;}
                int expected=at<468?1:at==468?2:3;
                unchanged&=p.Engram.Tests==expected&&p.Speaker.Checks==expected&&
                    w.PriorEvidence==null&&w.PriorOwner==null&&s.Flow.Waiting==0;
                if(at==452)unchanged&=Near(p.Speaker.Error,second*2/3)&&Near(p.Engram.Error,visual*2/3);
            }
            Check(unchanged&&second>.4&&visual>0&&p.Speaker.Recalls==5&&s.Flow[VoiceResult.Reviewed]==5&&
                s.Flow.Conflicting==1&&s.Flow.Compatible==4&&Ended(s.Flow)==10&&
                p.Speaker.Encounters==3&&p.Speaker.ProtectedMean==initial&&choice==b.Action&&b.Seed==seed,
                "Aynı ses hatırlamayı ve çelişkiyi koruyor, farklı ve süresi dolan ipuçları ayrı kanıt oluyor");

            int correct=0;
            foreach(int at in new[]{479,480,481})foreach(double delay in new[]{0,1.5,2.95}){
                b=CueTrialBird(1081,0,out p);s=b.Attention.Speaker;
                s.Receive(b,VariedUtterance(b,p,425,914,false),voice,true);
                var w=ReplayCue(b,at,1081);
                At(b,at+delay);s.Receive(b,w,voice,true);
                for(int k=1;k<7;k++)s.ViewAt(at+k*.5,false,null,0);
                At(b,at+3.5);b.Attention.Recall.See(b,p,p.Vector,BandTest(1),at+3.5);
                s.ViewAt(at+3.5,true,p,.18,.2);
                s.Receive(b,VariedUtterance(b,p,at+7,1111,false),other,true);
                int expected=at<=480?1:2;
                if(p.Engram.Tests==expected&&p.Speaker.Checks==expected&&Near(p.Speaker.Error,.4)&&
                    p.Speaker.Recalls==2&&s.Flow[VoiceResult.Reviewed]==2&&s.Flow.Waiting==0)correct++;
            }
            Check(correct==9,"Aynı ipucunun karşılaştırma süresini çözümleme gecikmesi değiştirmiyor");

            b=CueTrialBird(1081,943,out p);s=b.Attention.Speaker;
            s.Receive(b,ReplayCue(b,440,1081),voice,true);
            VisibleAfterCue(b,p,BandTest(1),440);
            s.Receive(b,VariedUtterance(b,p,445,93,false),other,true);
            Check(p.Speaker.Recalls==2&&p.Engram.Tests==1&&p.Speaker.Checks==1&&Near(p.Speaker.Error,.8),
                "İlk yüz karşılaştırmasının ardından eksik ses denetimi ayrı kesitle tamamlanabiliyor");

            int released=0;
            foreach(string reason in new[]{"queue","timeout","pause","session","lock","revoke","reset","clock"}){
                b=CueTrialBird(1081,0,out p);s=b.Attention.Speaker;
                var w=ReplayCue(b,440,1081);var shape=w.ReplayShape;
                if(w.PriorEvidence==null||w.PriorOwner==null)throw new Exception("İpucu izi yok");
                switch(reason){
                    case "queue":s.Discard(w,true);break;
                    case "timeout":b.Time=444;break;
                    case "pause":b.Paused=true;break;
                    case "session":b.Attention.Recall.Clear();break;
                    case "lock":p.Speaker.Lock();break;
                    case "revoke":s.Enabled=false;break;
                    case "reset":s.Clear();break;
                    case "clock":b.Time=400;break;
                }
                s.Expire(b);
                if(w.PriorEvidence==null&&w.PriorOwner==null&&w.ReplayShape==null&&shape.All(x=>x==0)&&
                    s.Flow.Waiting==0&&p.Speaker.Recalls==1&&p.Speaker.Checks==0&&p.Engram.Tests==1)released++;
            }
            Check(released==8,"Bekleyen sesle taşınan karşılaştırma bilgisi iptal, kilit ve saat değişiminde temizleniyor");
            BriefCueChecks();

            // Recompute the complete sequence independently on every revision.
            int comparisons=0;
            foreach(int span in new[]{12,16}){
                var random=new Random(409731+span);
                var groups=Enumerable.Range(0,40).Select(i=>new TrialError()).ToArray();
                var sums=new double[40];var counts=new int[40];
                int trials=0;double error=0;
                for(int n=0;n<240;n++){
                    int group=n%3==0&&trials<40?trials:random.Next(trials);
                    double value=random.NextDouble();sums[group]+=value;counts[group]++;
                    TrialError.Observe(groups[group],value,span,ref trials,ref error);
                    double reference=0;
                    for(int i=0;i<counts.Length&&counts[i]>0;i++)
                        reference+=(sums[i]/counts[i]-reference)/Math.Min(span,i+1);
                    if(trials==counts.Count(c=>c>0)&&Math.Abs(error-reference)<1e-12)comparisons++;
                }
            }
            Check(comparisons==480,"Araya başka ipuçları girince yalnız eski ölçümün kalan ağırlığı güncelleniyor");
        }

        static void BriefCueChecks(){
            var voice=SpeechAxis(0);int correct=0;
            foreach(int gap in new[]{15,25,26})foreach(int variant in new[]{0,1,2,3}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                foreach(int at in new[]{45,80,115})p.Speaker.Learn(voice,at,1);
                for(int i=0;i<2;i++){
                    int at=420+i*gap;
                    var levels=new[]{.2,.7,.1,.8,.25,.5,.12};
                    if(i==1&&variant==2)levels[3]=.1;
                    var pcm=EdgeEnvelope(levels);
                    if(i==1&&variant==1)pcm=pcm.Select(q=>(short)(q*.62)).ToArray();
                    if(i==1&&variant==3)pcm=pcm.Select((q,k)=>(short)((k/3%2==0?1:-1)*Math.Abs((int)q))).ToArray();
                    At(b,at);b.PersonSeen=false;b.VisiblePerson=null;
                    for(int k=0;k<=6;k++)s.ViewAt(at-1.5+.25*k,false,null,0);
                    var w=s.Capture(b,at,1.5,false,pcm);
                    s.Receive(b,w,voice,true);
                    if(w.ShortRhythm!=0||w.ReplayShape!=null)throw new Exception("Kısa ipucu kuyrukta kaldı");
                    VisibleAfterCue(b,p,BandTest(1),at);
                    s.Receive(b,VariedUtterance(b,p,at+5,811+i*139,false),voice,true);
                }
                int expected=gap<=25&&variant<2?1:2;
                if(p.Engram.Tests==expected&&p.Speaker.Checks==expected&&s.Flow.Compatible==2&&
                    p.Speaker.Recalls==2&&p.Speaker.Encounters==3&&s.Flow.Waiting==0)correct++;
            }
            Check(correct==12,"Kısa seslerde aynı ve kısılmış tekrarlar, farklı ritim, taşıyıcı ve süre sonundan ayrılıyor");
        }
    }
}
