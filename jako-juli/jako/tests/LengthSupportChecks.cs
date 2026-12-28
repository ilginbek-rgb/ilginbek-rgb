using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void LengthSupportChecks(){
            int held=0,transferred=0,unhelpful=0;
            foreach(bool reverse in new[]{true,false})foreach(bool invert in new[]{false,true})
            foreach(int briefFrames in new[]{91,115,142})foreach(int longFrames in new[]{264,338})
            foreach(DistanceSeries mode in Enum.GetValues(typeof(DistanceSeries))){
                var byLength=new MatchHistory();var byDistance=new MatchHistory();
                for(int i=0;i<48;i++){
                    bool brief=i%2==0;
                    bool cross=mode==DistanceSeries.One&&i==38||mode==DistanceSeries.Two&&(i==37||i==38)||
                        mode==DistanceSeries.Crossed&&i/2%2==0||mode==DistanceSeries.Prior&&(i==14||i==38)||
                        mode==DistanceSeries.PastOnly&&(i==13||i==14);
                    double jitter=mode==DistanceSeries.Jitter?.014*(i%3-1):0;
                    int frames=brief?briefFrames:longFrames;
                    bool far=brief^reverse^cross;
                    double distance=(far?.302:.064)+jitter;
                    var trial=new TrialError();
                    var first=byLength.Probe(frames,distance);
                    for(int j=0;j<(cross?9:1);j++)
                        byLength.Review(first,(brief^invert)?.82:.06,trial);
                    byDistance.Review(byDistance.Probe(frames,distance),(far^invert)?.82:.06);
                }
                foreach(bool brief in new[]{true,false}){
                    int frames=brief?briefFrames+4:longFrames-7;
                    // Present the opposite distance at an unseen duration.
                    double distance=brief^reverse?.064:.302;
                    var sample=byLength.Probe(frames,distance);
                    double e=byLength.Memory.Estimate(sample,byLength.Prior);
                    if(byLength.Checks!=48||byLength.Memory.Count!=24||byLength.Memory.EarlierCount!=24||
                        sample.Match.Supported||sample.UseInterval||Math.Abs(sample.Forecast-byLength.Prior)<.13)
                        throw new Exception("Doğrusal süre kontrolü "+mode);
                    if(mode==DistanceSeries.Two||mode==DistanceSeries.Crossed){
                        if(Math.Abs(e-((brief^invert)?.82:.06))<.19)transferred++;
                    }else if(Near(e,byLength.Prior))held++;
                    var sound=byDistance.Probe(frames,distance);
                    if(Near(sound.Match.Reference,byDistance.Prior))unhelpful++;
                }
            }
            Check(held==240,"Süre ve benzerlik birlikte değiştiğinde tek kesişme, tekrar ve eski gözlemler yeni birleşimi doğrulamıyor");
            Check(transferred==96,"Süreyi destekleyen ayrı karşılaşmalar yeni uzunluğa aktarılıyor");
            Check(unhelpful==336,"Hata akustik uzaklığa bağlıyken süre tahmininin yanıldığı kesişmeler ona dayanak olmuyor");
            ChangingLengthCentre();
            RevisedLengthSupport();
            LengthConfidenceFlow();
        }
        static void ChangingLengthCentre(){
            int held=0,transfers=0;
            // Rising and falling durations can give a cue opposite offsets
            // on the way up and down, without any change in its distance.
            const int span=13;
            for(int phase=0;phase<2*span;phase++)foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{false,true})foreach(bool linked in new[]{false,true}){
                var h=new MatchHistory();
                for(int i=0;i<48;i++){
                    int k=(i+phase)%(2*span);
                    if(k>=span)k=2*span-1-k;
                    int frames=85+(230*k)/(span-1);
                    double x=(frames-85)/230.0;
                    double distance=linked?.065+.24*(reverse?1-x:x):.145;
                    h.Review(h.Probe(frames,distance),.06+.76*(invert?1-x:x));
                }
                foreach(bool high in new[]{false,true}){
                    double e=h.Estimate(high?303:107,(high^reverse)?.085:.282);
                    if(linked&&Near(e,h.Prior))held++;
                    if(!linked&&(e-h.Prior)*(high^invert?1:-1)>.05)transfers++;
                }
            }
            Check(held==208&&transfers==208,"Kısalıp uzayan seslerde ortalamanın kayması yapay örtüşme yaratmıyor, sabit uzaklıkta süre öğrenilebiliyor");
        }
        static void RevisedLengthSupport(){
            int checkedTrials=0;
            foreach(bool reverse in new[]{true,false})foreach(bool invert in new[]{false,true}){
                var h=new MatchHistory();var corrected=new TrialError();
                for(int i=0;i<48;i++){
                    bool brief=i%2==0;
                    bool far=brief^reverse^(i==37||i==38);
                    double score=(brief^invert^(i==37))?.82:.06;
                    h.Review(h.Probe(brief?95:312,far?.302:.064),score,i==37?corrected:null);
                }
                var frozen=h.Probe(110,reverse?.302:.064);double prior=h.Prior;
                for(int k=0;k<8;k++)h.Review(h.Probe(312,.17),invert?.82:.06,corrected);
                var revised=h.Probe(110,reverse?.302:.064);double after=h.Prior;
                for(int k=0;k<30;k++)h.Review(h.Probe(95,.25),invert?.06:.82,corrected);
                var last=h.Probe(110,reverse?.302:.064);
                if(h.Checks==48&&h.Memory.Count==24&&h.Memory.EarlierCount==24&&
                    Near(h.Memory.Estimate(frozen,prior),prior)&&Near(h.Memory.Estimate(last,h.Prior),h.Prior)&&
                    (h.Memory.Estimate(revised,after)-after)*(invert?-1:1)>.2)checkedTrials++;
            }
            Check(checkedTrials==4,"Tek karşılaşmanın sonucu düzelince süre desteği değişiyor, eski tahmin ile deneyim sayısı korunuyor");
        }
        static void LengthConfidenceFlow(){
            int held=0,transferred=0;
            foreach(bool vary in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{true,false})foreach(bool shortQuery in new[]{true,false}){
                var b=Fresh();var p=SpeakerOwner(b);var t=p.Speaker;var s=b.Attention.Speaker;
                var centre=SpeechAxis(0);var other=SpeechAxis(1);
                foreach(int time in new[]{45,80,115})t.Learn(centre,time,1);
                var frozen=t.ProtectedMean;var seed=b.Seed;var purpose=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                for(int i=0;i<48;i++){
                    int at=415+22*i;
                    bool brief=i%2==0,far=brief^reverse^(vary&&i/2%2==0);
                    var cue=SpeechAxis(0,far?.275:.081,brief?97:306);
                    s.Receive(b,ReplayCue(b,at,53455+2*i),cue,true);
                    VisibleAfterCue(b,p,BandTest(1),at);
                    var review=VariedUtterance(b,p,at+5,53456+2*i,false);
                    s.Receive(b,review,(brief^invert)?other:centre,true);
                    s.Receive(b,review,other,true);
                }
                var fresh=SpeechAxis(0,shortQuery^reverse?.081:.275,shortQuery?109:290);
                double baseline=t.Evidence(fresh,1500,b.Traits.Retention);
                VoiceConfidence.Sample sample;
                double adjusted=t.RecallEvidence(fresh,1500,b.Traits.Retention,out sample);
                s.Receive(b,ReplayCue(b,1500,55701),fresh,true);
                double anticipation=b.Attention.Recall.Anticipation(1500);
                if(t.Checks<36||t.Encounters!=3||frozen!=t.ProtectedMean||!t.Mean.SequenceEqual(centre.Cells)||
                    b.Seed!=seed||b.Action!=action||b.Mind.Intention!=purpose||b.Target!=goal||!Near(adjusted,anticipation)||
                    !sample.Match.Measured||sample.Match.Supported||sample.UseInterval||s.Flow.Waiting!=0)
                    throw new Exception("Süre, ses ve yüz kanıtı karıştı");
                if(!vary&&Near(anticipation,baseline))held++;
                if(vary&&(anticipation-baseline)*(shortQuery^invert?-1:1)>.05)transferred++;
            }
            Check(held==8&&transferred==8,"Sesin uzunluğu ancak benzerlikten bağımsız yararı varsa yüz beklentisini düzeltiyor");
        }
    }
}
