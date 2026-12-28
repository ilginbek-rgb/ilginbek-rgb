using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Feed only the recall-time scalars. Each distinct entry is scored
        // afterwards, and a repeated trial may edit only its own outcome.
        sealed class MatchHistory
        {
            internal readonly VoiceConfidence Memory=new VoiceConfidence();
            internal int Checks;
            internal double Error;
            internal double Prior {get{return Error*Checks/(Checks+3.0);}}
            internal VoiceConfidence.Sample Probe(int frames,double distance){
                return Memory.Predict(frames,120+14*Checks,1-.5*distance*distance,Prior);
            }
            internal void Review(VoiceConfidence.Sample sample,double outcome,TrialError entry=null){
                var trial=entry??new TrialError();
                Memory.Reserve(trial,sample);
                TrialError.Observe(trial,outcome,12,ref Checks,ref Error);
            }
            internal double Estimate(int frames,double distance){
                return Memory.Estimate(Probe(frames,distance),Prior);
            }
        }

        static void CueMatchChecks(string dir){
            CueRangeChecks();
            AcousticTransferChecks();
            MatchedDurationChecks();
            SoleDurationPartnerChecks();
            BalancedPartnerChecks();
            DurationSpreadChecks();
            SparseDurationChecks();
            DurationStepChecks();
            DurationIntervalChecks();
            SparseIntervalChecks();
            DistanceControlChecks();
            DurationChangeChecks();
            DurationRecallFlow();
            var combined=new MatchHistory();var separated=new MatchHistory();var neutral=new MatchHistory();
            for(int i=0;i<48;i++){
                bool brief=i%4<2,far=i%2==0;
                double gap=far?.35:.06;
                var current=combined.Probe(brief?113:268,gap);
                if(i<10&&current.Match.Supported)throw new Exception("Erken ses güveni");
                combined.Review(current,(brief^far)?.8:0);
                separated.Review(separated.Probe(far?126:139,gap),far?.8:0);
                neutral.Review(neutral.Probe(180,gap),i%4<2?.8:0);
            }
            Check(combined.Estimate(145,.10)>.65&&combined.Estimate(145,.31)<.15&&
                combined.Estimate(225,.10)<.15&&combined.Estimate(225,.31)>.65,
                "Benzerliğin güvenle ilişkisi süreye göre tersine dönebiliyor ve yeni örneklere aktarılıyor");
            Check(!combined.Probe(145,.205).Match.Compared&&!combined.Probe(622,.10).Match.Compared,
                "Desteklenmeyen akustik uzaklığa veya süreye koşullu güven aktarılmıyor");
            Check(!separated.Probe(133,.06).Match.Compared&&!separated.Probe(133,.35).Match.Compared&&
                !neutral.Probe(180,.31).Match.Supported&&Near(neutral.Estimate(180,.1),neutral.Prior),
                "Yakın ama ayrık süreler ile ilgisiz karşılaştırmalar ek benzerlik kanıtı sayılmıyor");
            var repeated=new MatchHistory();var once=new MatchHistory();
            for(int i=0;i<40;i++){
                double gap=i%2==0?.34:.07;
                var current=repeated.Probe(182,gap);var trial=new TrialError();
                once.Review(once.Probe(182,gap),i%2==0?.8:0);
                for(int n=0;n<11;n++)
                    repeated.Review(n==0?current:repeated.Probe(86,.22),i%2==0?.8:0,trial);
            }
            Check(repeated.Checks==40&&repeated.Memory.Count==24&&Near(repeated.Estimate(182,.11),once.Estimate(182,.11))&&
                Near(repeated.Estimate(182,.30),once.Estimate(182,.30))&&once.Estimate(182,.30)>.7,
                "Yinelenen karşılaştırmalar ilk sesin süresini, uzaklığını ve ağırlığını çoğaltmıyor");
            var frozen=once.Probe(182,.31);double before=once.Memory.Estimate(frozen,once.Prior);
            once.Review(frozen,0);
            var surprise=once.Probe(182,.31);
            Check(surprise.Match.Since==0&&surprise.Match.Weight<frozen.Match.Weight&&
                once.Memory.Estimate(frozen,once.Prior)==before,
                "Tek çelişki sonraki güveni azaltıyor, geçmiş tahmini değiştirmiyor ve ilişkiyi silmiyor");
            bool retired=false;
            for(int i=0;i<36;i++){
                bool far=i%2==1;
                once.Review(once.Probe(182,far?.34:.07),far?0:.8);
                if(i==6)retired=once.Probe(182,.31).Match.Since==frozen.At;
            }
            Check(retired&&once.Probe(182,.31).Match.Since==0&&once.Estimate(182,.31)<.1&&once.Estimate(182,.11)>.7,
                "Kalıcı tersine dönüşte eski başarı yeni ilişkinin doğrulamasına katılmıyor");
            once.Memory.Expire(3200);
            Check(once.Memory.Count==0&&once.Memory.EarlierCount==0&&!once.Probe(182,.31).Match.Compared,
                "Süre dolduğunda akustik karşılaştırma ve değişim bilgisi birlikte unutuluyor");
            CueMatchFlow(dir);
        }

        // Earlier comparisons can establish both directions at this
        // duration without ever forecasting the intermediate distance.
        static void AcousticTransferChecks(){
            int pending=0,learned=0,retained=0,corrected=0,scored=0;
            foreach(int frames in new[]{145,190,244})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{false,true})foreach(bool high in new[]{false,true}){
                var h=new MatchHistory();
                for(int i=0;i<36;i++){
                    bool far=(i%2==0)^reverse;
                    h.Review(h.Probe(frames,far?.38:.02),(far^invert)?.8:0);
                }
                for(int i=0;i<3;i++){
                    var cue=h.Probe(frames,.20);
                    if(i>=2&&cue.Match.Compared&&!cue.Match.Supported&&
                        Near(h.Memory.Estimate(cue,h.Prior),h.Prior))pending++;
                    var trial=new TrialError();
                    for(int j=0;j<8;j++)h.Review(cue,high?.8:0,trial);
                }
                var fourth=h.Probe(frames,.20);var entry=new TrialError();
                if(fourth.Match.Compared&&!fourth.Match.Supported&&
                    Near(h.Memory.Estimate(fourth,h.Prior),h.Prior))pending++;
                h.Review(fourth,high?.8:0,entry);
                var next=h.Probe(frames+2,.21);
                if(next.Match.Supported&&h.Checks==40&&
                    Math.Abs(h.Memory.Estimate(next,h.Prior)-(high?.8:0))<.1)learned++;
                if(h.Probe(frames,.03).Match.Supported&&h.Probe(frames,.37).Match.Supported)retained++;
                double prior=h.Prior,frozen=h.Memory.Estimate(next,prior);
                h.Review(fourth,high?0:.8,entry);
                var revised=h.Probe(frames+2,.21);
                for(int i=0;i<10;i++)h.Review(fourth,high?.8:0,entry);
                if(revised.Match.Compared&&!revised.Match.Supported&&h.Probe(frames+2,.21).Match.Supported&&
                    h.Checks==40&&Near(frozen,h.Memory.Estimate(next,prior)))corrected++;
            }
            Check(pending==48,
                "İki ses uzaklığındaki başarı, ara uzaklıkta henüz sınanmamış tahmine güven kazandırmıyor");
            Check(learned==24&&retained==24,
                "Yinelemeler tek oy sayılıyor, bağımsız karşılaştırmalarla ara seslere aktarım iki yönde de açılıyor");

            Check(corrected==24,
                "Tek kaydın düzeltmesi eski tahmine dokunmadan ara ses desteğini geri çekip yeniden sağlayabiliyor");

            // Check the actual path from voice vectors to recall strength.
            var centre=SpeechAxis(0);var other=SpeechAxis(1);
            foreach(bool high in new[]{false,true}){
                var t=new SpeakerTrace{Mean=(float[])centre.Cells.Clone(),Coherence=1,Encounters=8,Last=100};
                for(int i=0;i<41;i++){
                    bool far=i%2==0;
                    var cue=SpeechAxis(0,i<36?(far?.41:.02):.205);
                    double at=120+14*i,prior=t.Evidence(cue,at,1);
                    VoiceConfidence.Sample sample;
                    double strength=t.RecallEvidence(cue,at,1,out sample);
                    if(i>=38&&i<40&&prior>.20&&sample.Match.Compared&&Near(prior,strength))scored++;
                    if(i==40&&(high?prior-strength:strength-prior)>.08)scored++;
                    t.Recalls++;
                    t.Review(cue.Cells,(i<36?far:high)?other:centre,0,new TrialError(),sample);
                }
                if(t.Checks==41&&t.Encounters==8&&t.Mean.SequenceEqual(centre.Cells))scored++;
            }
            Check(scored==8,
                "Ara sesin kendi doğrulaması yüzü hatırlama güvenini değiştirebiliyor, ses şablonu korunuyor");
        }

        static void MatchedDurationChecks(){
            int isolated=0,neutral=0,transfer=0;
            foreach(bool invert in new[]{false,true})foreach(bool reverse in new[]{false,true}){
                var bridge=new MatchHistory();
                for(int i=0;i<48;i++){
                    bool far=(i%2==0)^reverse;
                    bool brief=far^invert^(i==24);
                    var cue=bridge.Probe(brief?126:139,far?.35:.06);
                    var trial=new TrialError();
                    // This is the only cue connecting the two ranges. Its
                    // reviews may correct its error but never provide a pair.
                    for(int n=0;n<(i==24?11:1);n++)bridge.Review(cue,far?.8:0,trial);
                }
                if(bridge.Checks==48&&!bridge.Probe(132,.33).Match.Compared&&
                    !bridge.Probe(132,.08).Match.Compared)isolated++;
                foreach(int skew in new[]{3,4,5,6,8}){
                    var length=new MatchHistory();var both=new MatchHistory();
                    for(int i=0;i<80;i++){
                        bool far=(i%2==0)^reverse;
                        bool brief=far^invert^((i/2)%skew==0);
                        int frames=brief?126:139;double distance=far?.35:.06;
                        length.Review(length.Probe(frames,distance),brief?.8:0);
                        both.Review(both.Probe(frames,distance),(far?.62:.02)+(brief?.15:0));
                    }
                    var probe=length.Probe(132,.33);
                    if(!probe.Match.Compared&&Near(probe.Match.Conditional,probe.Match.WithoutMatch)&&
                        Near(length.Estimate(132,.33),length.Estimate(132,.08)))neutral++;
                    var farCue=both.Probe(132,.33);var nearCue=both.Probe(132,.08);
                    if(farCue.Match.Supported&&nearCue.Match.Supported&&
                        Near(farCue.Match.Conditional-nearCue.Match.Conditional,.6)&&
                        both.Estimate(132,.33)-both.Estimate(132,.08)>.5)transfer++;
                }
            }
            Check(isolated==4,"Tek bir sesin on bir kez sınanması ayrık süreleri karşılaştırılabilir yapmıyor");
            Check(neutral==20&&transfer==20,
                "20 dengesiz geçmişte süre etkisi ayrılıyor ve bağımsız ses farkı yeni bir süreye taşınıyor");
        }

        // Every 220-frame observation is paired only with the one
        // 232-frame cue. Withholding that cue also takes all of those
        // 220s out of the duration range, leaving 165 versus 156 and 174.
        static void SoleDurationPartnerChecks(){
            int[] first={220,174,220,232,165,156,220,156,165,156,165,174,220,174,165,174,165,174};
            int[] later={232,220,174,165,156,165};
            int withheld=0,eligible=0,confirmed=0;
            foreach(int shift in new[]{-7,0,9})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{false,true}){
                var history=new MatchHistory();
                for(int i=0;i<first.Length+2*later.Length;i++){
                    int frames=i<first.Length?first[i]:later[(i-first.Length)%later.Length];
                    bool far=i<first.Length?i%2==1:i%2==0;
                    var sample=history.Probe(frames+shift,far^reverse?.35:.06);
                    var trial=new TrialError();
                    for(int j=0;j<(i==3?11:1);j++)history.Review(sample,far^invert?.8:0,trial);
                    int added=i+1-first.Length;
                    if(added!=0&&added!=1&&added!=2*later.Length)continue;
                    foreach(bool distant in new[]{false,true}){
                        var q=history.Probe(180+shift,distant?.33:.08);
                        double value=history.Memory.Estimate(q,history.Prior);
                        if(history.Checks!=i+1)throw new Exception("Tek ses birden fazla karşılaştırma sayıldı");
                        if(added==0&&!q.Match.Compared&&!q.Match.Supported&&Near(value,history.Prior))withheld++;
                        if(added==1&&q.Match.Compared&&!q.Match.Supported&&Near(value,history.Prior))eligible++;
                        if(added==2*later.Length&&q.Match.Supported&&Math.Abs(value-((distant^reverse^invert)?.8:0))<.1)
                            confirmed++;
                    }
                }
            }
            Check(withheld==24,"Bir sesin tek başına karşılaştırılabilir kıldığı bütün süreler o sesle birlikte dışarıda kalıyor");
            Check(eligible==24,"İkinci bağımsız sesle karşılaştırma başlıyor, güven henüz değişmiyor");
            Check(confirmed==24,"Sonraki bağımsız karşılaşmalar süre ile ses benzerliğini iki yönde de ayırabiliyor");
        }

        static void BalancedPartnerChecks(){
            int isolated=0,retained=0,corrected=0;
            foreach(int shift in new[]{-5,0,5})foreach(bool invert in new[]{false,true}){
                // Only the middle duration contributes after balancing.
                // Its two distances need their own usable contrast.
                foreach(bool distinct in new[]{false,true})foreach(int count in new[]{24,64}){
                    var h=new MatchHistory();
                    for(int i=0;i<count;i++){
                        int k=i%4;
                        int frames=k==0?160:k==3?180:170;
                        double gap=k==0?.02:k==1?(distinct?.11:.20):k==2?.28:.45;
                        h.Review(h.Probe(frames+shift,gap),((k>=2)^invert)?.82:.05);
                    }
                    foreach(double gap in new[]{.10,.38}){
                        var sample=h.Probe(170+shift,gap);
                        if(!distinct&&!sample.Match.Compared&&!sample.Match.Supported)isolated++;
                        double expected=((gap>.2)^invert)?.82:.05;
                        if(distinct&&sample.Match.Supported&&Near(sample.Match.Conditional,expected))retained++;
                    }
                }

                // Both possible partners for the first 198-frame cue
                // lose their weight. Its own error still counts in the
                // ordinary history but cannot tilt the acoustic contrast.
                int[] lengths={167,167,140,158,158,166,198,166,254,206,140,166,140,254,130,167,130,166,140,198};
                foreach(bool flip in new[]{false,true})foreach(double changed in new[]{.25,.75}){
                    var h=new MatchHistory();
                    for(int i=0;i<lengths.Length;i++){
                        bool far=i%2==1;
                        double outcome=i==6?changed:far?.82:.05;
                        var sample=h.Probe(lengths[i]+shift,(far^flip)?.35:.06);
                        var trial=new TrialError();
                        for(int k=0;k<(i==6?11:1);k++)h.Review(sample,invert?.87-outcome:outcome,trial);
                    }
                    foreach(double gap in new[]{.08,.33}){
                        var match=h.Probe(180+shift,gap).Match;
                        double expected=((gap>.2)^flip^invert)?.82:.05;
                        if(h.Checks==20&&match.Compared&&Near(match.Conditional,expected)&&Near(match.WithoutMatch,.435))corrected++;
                    }
                }
            }
            Check(isolated==24,"Süre dengelenince ağırlıksız kalan uç örnekler iki yakın sesi ayırt etmek için kullanılamıyor");
            Check(retained==24,"Aynı sürede karşılaştırılabilen sesler iki yönde de sonraki tahmini destekliyor");
            Check(corrected==48,"Eşleri elenen sesin sonucu kalan seslerin farkına veya ortak hata düzeyine taşınmıyor");
        }

        static void DurationSpreadChecks(){
            int isolated=0,balanced=0,transfer=0,levels=0;
            foreach(int middle in new[]{136,157,184,212})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{false,true})foreach(int skew in new[]{3,4,5,6}){
                var bridge=new MatchHistory();var curved=new MatchHistory();var both=new MatchHistory();
                double centre=(middle-180.0)/(middle+180.0);
                double width=centre-(middle-12-180.0)/(middle-12+180.0);
                for(int i=0;i<64;i++){
                    bool far=(i%2==0)^reverse;
                    int side=i/2%2==0?1:-1;
                    double distance=far?.35:.06;
                    // One group spans the other. Only one recording in the
                    // middle group crosses the outer group's duration range.
                    bool outside=far^invert;
                    bool single=i==((reverse^invert)?52:51);
                    int length=middle+(single?15:outside?side*12:0);
                    var sample=bridge.Probe(length,distance);var trial=new TrialError();
                    for(int j=0;j<(single?11:1);j++)bridge.Review(sample,far?.8:0,trial);
                    // Two groups now share durations but in different ratios.
                    // Give one a real acoustic effect on top of the same curve.
                    int frames=middle+((outside^(i/2%skew==0))?side*12:0);
                    double t=((frames-180.0)/(frames+180.0)-centre)/width;
                    double cost=reverse?1-t*t:t*t;
                    curved.Review(curved.Probe(frames,distance),.8*cost);
                    both.Review(both.Probe(frames,distance),((far^reverse)?.62:.02)+.15*cost);
                }
                int query=middle+4;
                if(bridge.Checks==64&&!bridge.Probe(query,.08).Match.Compared&&
                    !bridge.Probe(query,.33).Match.Compared)isolated++;
                var a=curved.Probe(query,.08).Match;var b=curved.Probe(query,.33).Match;
                if(!a.Compared&&!b.Compared&&a.Conditional>0&&Near(a.Conditional,b.Conditional)&&
                    Near(curved.Estimate(query,.08),curved.Estimate(query,.33)))balanced++;
                var near=both.Probe(query,.08).Match;var farMatch=both.Probe(query,.33).Match;
                if(near.Supported&&farMatch.Supported&&Near(farMatch.Conditional-near.Conditional,reverse?-.6:.6))transfer++;
                double dx=((query-180.0)/(query+180.0)-centre)/width;
                double common=.15*(reverse?1-dx*dx:dx*dx);
                if(Near(near.Conditional,(reverse?.62:.02)+common)&&
                    Near(farMatch.Conditional,(reverse?.02:.62)+common))levels++;
            }
            Check(isolated==64,"64 dizide tek sesin tekrarı orta ve uç süreleri karşılaştırmaya yetmiyor");
            Check(balanced==64,"64 dizide kısa ve uzun seslerin ortak hata payı ses benzerliğine yüklenmiyor");
            Check(levels==64,"64 dizide ortak hata düzeyi duyulmamış bir ara süreye taşınıyor");
            Check(transfer==64,"64 dizide süre etkisine eklenen iki yönlü akustik bilgi yeni ses uzunluğunda korunuyor");
        }

        static void SparseDurationChecks(){
            int recovered=0,isolated=0,neutral=0,expired=0,retired=0,durationOnly=0;
            foreach(int middle in new[]{140,160,185,210})
            foreach(bool reverse in new[]{false,true})foreach(bool invert in new[]{false,true}){
                var sparse=new MatchHistory();var nested=new MatchHistory();var flat=new MatchHistory();
                var changed=new MatchHistory();var sharp=new MatchHistory();
                for(int i=0;i<64;i++){
                    bool far=(i%2==0)^reverse;
                    bool edge=far^invert^(i<40&&i/2%3==0);
                    double distance=far?.35:.06;
                    int length=middle+(edge?(i/2%2==0?12:-12):0);
                    double error=far?.8:0;
                    nested.Review(nested.Probe(length,distance),error);
                    flat.Review(flat.Probe(i<40?length:middle,distance),i<40?error:.4);
                    // In the most recent 24 cues a single trial spans both
                    // groups. Replaying it cannot turn it into two trials.
                    if(!edge&&i/2==26)length=middle+15;
                    sharp.Review(sharp.Probe(length,distance),((length==middle)^reverse)?.8:0);
                    changed.Review(changed.Probe(length,distance),i<36?error:.8-error);
                    var trial=new TrialError();
                    var cue=sparse.Probe(length,distance);
                    for(int n=0;n<11;n++)sparse.Review(cue,error,trial);
                }
                int query=middle+4;
                if(sparse.Estimate(query,.08)<.12&&sparse.Estimate(query,.33)>.68&&
                    sparse.Checks==64&&sparse.Memory.Count==24&&sparse.Memory.EarlierCount==24)recovered++;
                if(!nested.Probe(query,.08).Match.Compared&&!nested.Probe(query,.33).Match.Compared)isolated++;
                if(Near(flat.Probe(query,.08).Match.Conditional,.4)&&Near(flat.Probe(query,.33).Match.Conditional,.4))neutral++;
                if(!sharp.Probe(query,.08).Match.Compared&&!sharp.Probe(query,.33).Match.Compared)durationOnly++;
                var after=changed.Probe(query,.08).Match;
                if(after.Since==0&&!after.Compared&&!changed.Probe(query,.33).Match.Compared)retired++;
                sparse.Memory.Expire(120+14*39+1800.1);
                if(sparse.Memory.Count==24&&sparse.Memory.EarlierCount==0&&
                    !sparse.Probe(query,.08).Match.Compared&&!sparse.Probe(query,.33).Match.Compared)expired++;
            }
            Check(recovered==16,"Seyrek süre kesişimi önceki bağımsız karşılaştırmalarla tamamlanıyor");
            Check(isolated==16,"Yeni örneklerde süre ve ses ayrışmıyorsa eski karşılaştırmalar kullanılmıyor");
            Check(neutral==16,"Güncel karşılaştırmada fark yoksa eski ses etkisi geri getirilmiyor");
            Check(durationOnly==16,"Tek bir uç değer sürenin keskin etkisini ses benzerliğine yükleyemiyor");
            Check(retired==16,"Değişim anı yakın geçmişten çıktığında önceki ilişki yeniden kullanılmıyor");
            Check(expired==16,"Tekrarlanan tek kesişim, eski karşılaştırmalar süresini doldurunca yetmiyor");
        }

        static void DurationStepChecks(){
            int isolated=0,retained=0,shifted=0,recovered=0,steady=0;
            int[] outer={-15,19,-15,2,-5,19,19,2,-15,9,-15,19};
            int[] inner={-5,2,9,-5,19,2,9,-5,-15,9,2,9};
            foreach(int middle in new[]{144,171,193,210})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{false,true})foreach(int skew in new[]{2,3,4,5}){
                int query=middle+3;
                var step=new MatchHistory();var sound=new MatchHistory();var change=new MatchHistory();
                for(int i=0;i<64;i++){
                    bool far=(i%2==0)^reverse;
                    double distance=far?.35:.06;
                    int d=(far?outer:inner)[i/2%outer.Length];
                    // The same durations occur in both groups, with different
                    // frequencies. Only the second history depends on sound.
                    bool high=skew==2?d<0:skew==3?d>16:skew==4?d<-9||d>16:d<0||d>6;
                    double error=(high?.8:.04)+(i%3)*.016;
                    step.Review(step.Probe(middle+d,distance),invert?.90-error:error);
                    sound.Review(sound.Probe(middle+d,distance),(far^invert)?.83:.1);
                }
                double sign=invert?-1:1;
                if(!step.Probe(query,.31).Match.Compared&&!step.Probe(query,.10).Match.Compared)isolated++;
                if(sign*(sound.Estimate(query,.31)-sound.Estimate(query,.10))>.55)retained++;
                // Temporarily replace an established contrast with a new
                // duration effect. Repeating each review adds no evidence.
                var stable=new MatchHistory();double before=0;
                for(int i=0;i<120;i++){
                    bool far=(i%2==0)^reverse;
                    bool changed=i>=64&&i<80;
                    bool edge=far^(!changed&&i/2%skew==0);
                    int length=middle+(edge?(i/2%2==0?12:-12):0);
                    double error=changed?(edge?.84:.03):(.04+(far?.51:0)+(edge?.18:0));
                    var cue=change.Probe(length,far?.35:.06);var trial=new TrialError();
                    for(int j=0;j<(reverse?11:1);j++)change.Review(cue,invert?.90-error:error,trial);
                    if(i<80)stable.Review(stable.Probe(length,far?.35:.06),(far^invert)?.83:.1);
                    if(i==63)before=sign*(change.Estimate(query,.31)-change.Estimate(query,.10));
                    if(i==79&&before>.30&&!change.Probe(query,.31).Match.Compared&&
                        Near(change.Estimate(query,.31),change.Estimate(query,.10)))shifted++;
                }
                if(sign*(stable.Estimate(query,.31)-stable.Estimate(query,.10))>.55)steady++;
                if(change.Checks==120&&sign*(change.Estimate(query,.31)-change.Estimate(query,.10))>.30)recovered++;
            }
            Check(isolated==64,"64 dizide süreye bağlı keskin değişim ses benzerliğine yüklenmiyor");
            Check(retained==64,"64 dizide aynı sürede farklı sonuç veren seslerin bağı korunuyor");
            Check(shifted==64,"64 dizide yeni süre etkisi ortaya çıktığında eski ses farkı geri çekiliyor");
            Check(steady==64,"64 dizide süre dağılımı değişse de aynı kalan hata düzeyleri önceki kanıtı geçersiz kılmıyor");
            Check(recovered==64,"64 dizide bağımsız ses ilişkisi geri geldiğinde yeniden doğrulanıyor");
        }

        static void DurationIntervalChecks(){
            int learned=0,held=0,confounded=0,single=0,reversed=0;
            foreach(int middle in new[]{134,170,207,241})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{false,true})foreach(int repeats in new[]{1,11}){
                var h=new MatchHistory();var alias=new MatchHistory();
                for(int i=0;i<48;i++){
                    int offset=(i%6)*6-15;
                    bool edge=Math.Abs(offset)>6;
                    bool far=(i%2==0)^(i/6%2==0)^reverse;
                    double error=(edge^invert)?.82:.06;
                    var cue=h.Probe(middle+offset,far?.35:.06);
                    var other=alias.Probe(middle+offset,(edge^reverse^(i==40))?.35:.06);
                    if(i<12&&cue.UseInterval)throw new Exception("Erken süre tahmini");
                    var trial=new TrialError();var bridge=new TrialError();
                    for(int j=0;j<repeats;j++){
                        h.Review(cue,error,trial);
                        alias.Review(other,error,bridge);
                    }
                }
                // The three probes lie strictly between observed lengths.
                var centre=h.Probe(middle,.08);
                double start=h.Memory.Estimate(centre,h.Prior),sign=invert?-1:1;
                if(h.Checks==48&&centre.UseInterval&&!centre.Match.Compared&&
                    Near(start,h.Estimate(middle,.32))&&sign*(h.Estimate(middle-12,.08)-start)>.60&&
                    sign*(h.Estimate(middle+12,.32)-start)>.60)learned++;
                if(!h.Probe(middle+6,.08).InInterval&&!h.Probe(middle+17,.32).InInterval&&
                    Near(h.Estimate(middle+6,.08),h.Prior)&&Near(h.Estimate(middle+17,.32),h.Prior))held++;
                if(alias.Checks==48&&!alias.Probe(middle,.08).UseInterval&&
                    Near(alias.Estimate(middle,.08),alias.Prior))confounded++;
                // A single new length cannot move a boundary on its own.
                var next=h.Probe(middle+5,.08);var entry=new TrialError();
                for(int j=0;j<repeats;j++)h.Review(next,invert?.82:.06,entry);
                var boundary=h.Probe(middle+5,.08);
                if(boundary.InInterval&&!boundary.UseInterval&&h.Checks==49)single++;
                for(int i=0;i<48;i++){
                    int offset=(i%6)*6-15;
                    h.Review(h.Probe(middle+offset,.08),((Math.Abs(offset)>6)^invert)?.06:.82);
                    if(i==0&&h.Probe(middle,.08).UseInterval)throw new Exception("Çelişkili süre");
                }
                if(Near(start,h.Memory.Estimate(centre,h.Prior))&&
                    sign*(h.Estimate(middle,.08)-h.Estimate(middle+12,.08))>.60)reversed++;
            }
            Check(learned==32,"32 dizide yeni ses sürelerinde orta ve iki uç aralığın hatası ayrı öngörülüyor");
            Check(held==32,"32 dizide hata düzeyleri arasındaki boşluğa ve dışına tahmin taşınmıyor");
            Check(confounded==32,"32 dizide bir sesin tekrarı süreyi ses benzerliğinden ayırmaya yetmiyor");
            Check(single==32,"32 dizide tek bir yeni süre kendi başına tahmine güven kazandırmıyor");
            Check(reversed==32,"32 dizide süre bağı tersine döndüğünde eski tahmin korunarak yeni hata öğreniliyor");
        }

        static void SparseIntervalChecks(){
            int gained=0,isolated=0,consistent=0,expired=0,revised=0;
            foreach(int middle in new[]{134,170,207,241})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{false,true})foreach(int repeats in new[]{1,11}){
                var sparse=new MatchHistory();var absent=new MatchHistory();var alias=new MatchHistory();
                var contrary=new MatchHistory();var otherLevel=new MatchHistory();
                var anchor=new TrialError();
                for(int i=0;i<48;i++){
                    // One side of a new duration occurs only once among the last 24.
                    int offset=i%6*6-15;
                    bool far=(i%2==0)^(i/6%2==0)^reverse;
                    if(i>=24&&i!=39&&offset==3)offset=-3;
                    bool edge=Math.Abs(offset)>6;
                    double error=(edge^invert)?.82:.06;
                    foreach(var h in new[]{sparse,absent,alias,contrary,otherLevel}){
                        int d=h==absent&&i==39?-3:offset;
                        double outcome=error;
                        if(i<24&&h==contrary&&offset==3)outcome=.88-error;
                        if(i<24&&h==otherLevel)outcome=error>.5?.77:.12;
                        var trial=h==sparse&&i==21?anchor:new TrialError();
                        var probe=h.Probe(middle+d,(h==alias&&i>=24?edge^reverse:far)?.35:.06);
                        for(int j=0;j<repeats;j++)h.Review(probe,outcome,trial);
                    }
                }
                var sample=sparse.Probe(middle,.08);
                double first=sparse.Memory.Estimate(sample,sparse.Prior);
                var level=otherLevel.Probe(middle,.32);
                if(sample.UseInterval&&sample.HighError==invert&&sparse.Checks==48&&
                    (invert?first>.70:first<.18))gained++;
                if(!absent.Probe(middle,.08).InInterval&&!alias.Probe(middle,.08).UseInterval&&
                    !contrary.Probe(middle,.08).UseInterval)isolated++;
                // The old levels differ, but both sets support the same
                // interval. The local estimate must not average them.
                if(level.UseInterval&&Near(level.IntervalError,sample.IntervalError)&&
                    Near(level.IntervalBoundary,sample.IntervalBoundary))consistent++;
                // Revise one older comparison in place. No new encounter
                // should be counted, even after the second revision.
                for(int i=0;i<repeats;i++)sparse.Review(sample,invert?.06:.82,anchor);
                bool withheld=!sparse.Probe(middle,.08).UseInterval;
                for(int i=0;i<8*repeats;i++)sparse.Review(sample,invert?.82:.06,anchor);
                if(withheld&&sparse.Probe(middle,.08).UseInterval&&sparse.Checks==48)revised++;
                double at=120+14*24+1800-1;
                sparse.Memory.Expire(at);
                var held=sparse.Memory.Predict(middle,at,1-.08*.08/2,sparse.Prior);
                if(sparse.Memory.EarlierCount==0&&sparse.Memory.Count==24&&held.InInterval&&!held.UseInterval&&
                    Near(first,sparse.Memory.Estimate(sample,sparse.Prior)))expired++;
            }
            Check(gained==32,"32 dizide eski bir bağımsız ölçüm aynı hata aralığının seyrek kalan yanını doğruluyor");
            Check(isolated==32,"Eksik güncel taraf, sesle karışmış süre veya eski çelişki aralık desteği oluşturmuyor");
            Check(consistent==32,"Eski ölçümler güncel hata düzeyini ve ayrım değerini değiştirmiyor");
            Check(revised==32,"Eski karşılaştırmanın düzeltilmesi yeni kanıt eklemeden süre desteğini değiştiriyor");
            Check(expired==32,"Eski süre desteği dolunca yeni tahmin geri çekiliyor, ilk tahmin korunuyor");

            int flow=0;
            foreach(bool invert in new[]{false,true})foreach(bool reverse in new[]{false,true}){
                var b=Fresh();var p=SpeakerOwner(b);var t=p.Speaker;var s=b.Attention.Speaker;
                var centre=SpeechAxis(0);var other=SpeechAxis(1);
                foreach(int time in new[]{45,80,115})t.Learn(centre,time,1);
                var frozen=t.ProtectedMean;var seed=b.Seed;var intent=b.Mind.Intention;var action=b.Action;
                for(int i=0;i<48;i++){
                    int at=415+22*i;
                    int d=i%6*6-15;
                    if(i>=24&&i!=39&&d==3)d=-3;
                    bool far=(i%2==0)^(i/6%2==0)^reverse;
                    var cue=SpeechAxis(0,far?.33:.05,180+d);
                    s.Receive(b,ReplayCue(b,at,82311+2*i),cue,true);
                    VisibleAfterCue(b,p,BandTest(1),at);
                    var check=VariedUtterance(b,p,at+5,82312+2*i,false);
                    s.Receive(b,check,((Math.Abs(d)>6)^invert)?other:centre,true);
                    s.Receive(b,check,other,true);
                }
                var fresh=SpeechAxis(0,.075,181);
                double baseline=t.Evidence(fresh,1500,b.Traits.Retention);
                VoiceConfidence.Sample predicted;
                double adjusted=t.RecallEvidence(fresh,1500,b.Traits.Retention,out predicted);
                s.Receive(b,ReplayCue(b,1500,85941),fresh,true);
                double anticipation=b.Attention.Recall.Anticipation(1500);
                if(predicted.UseInterval&&(adjusted-baseline)*(invert?-1:1)>.05&&Near(adjusted,anticipation)&&
                    t.Checks<=48&&t.Confidence.EarlierCount>0&&t.Confidence.Count==24&&
                    t.Encounters==3&&frozen==t.ProtectedMean&&t.Mean.SequenceEqual(centre.Cells)&&
                    b.Seed==seed&&b.Action==action&&b.Mind.Intention==intent)flow++;
            }
            Check(flow==4,"Yeni ses uzunluğunda görsel beklenti güncellenirken kişi şablonu ve kararlar korunuyor");
        }


        static void DurationChangeChecks(){
            int paused=0,learned=0,corrected=0,frozen=0;
            foreach(int middle in new[]{134,170,207,241})foreach(bool reverse in new[]{false,true})
            foreach(bool invert in new[]{false,true})foreach(int repeats in new[]{1,11}){
                var h=new MatchHistory();
                for(int i=0;i<48;i++){
                    int offset=i%6*6-15;
                    bool far=(i%2==0)^(i/6%2==0)^reverse;
                    h.Review(h.Probe(middle+offset,far?.35:.06),((Math.Abs(offset)>6)^invert)?.82:.06);
                }
                var first=h.Probe(middle-15,reverse?.35:.06);
                double prior=h.Prior,before=h.Memory.Estimate(first,prior);
                var trial=new TrialError();
                h.Review(first,invert?.82:.06,trial);
                var stop=h.Probe(middle,.08);
                if(first.UseInterval&&stop.IntervalStart==first.At&&!stop.UseInterval&&stop.Match.Since==0&&
                    h.Probe(middle+400,.08).IntervalStart==0)paused++;
                // Revising the same outcome can undo a spurious break.
                for(int i=0;i<10;i++)h.Review(first,invert?.06:.82,trial);
                var restored=h.Probe(middle,.08);
                if(restored.IntervalStart==0&&restored.UseInterval&&h.Checks==49)corrected++;

                // Change only the relation between duration and error. The
                // first new forecast must earn its own independent support.
                double start=0;
                for(int i=0;i<20;i++){
                    int offset=i%6*6-15;
                    bool far=(i%2==0)^(i/6%2==0)^reverse;
                    var cue=h.Probe(middle+offset,far?.35:.06);
                    if(i==0)start=cue.At;
                    if(i>0&&i<12&&cue.UseInterval)throw new Exception("Eski süre kanıtı taşındı");
                    var entry=new TrialError();
                    for(int j=0;j<repeats;j++)h.Review(cue,((Math.Abs(offset)>6)^invert)?.06:.82,entry);
                }
                var centre=h.Probe(middle,.08);
                double sign=invert?-1:1,now=h.Memory.Estimate(centre,h.Prior);
                if(h.Checks==69&&h.Memory.Count==24&&centre.IntervalStart==start&&centre.UseInterval&&
                    centre.Match.Since==0&&!h.Probe(middle+6,.08).InInterval&&
                    sign*(now-h.Estimate(middle-12,.08))>.60&&sign*(now-h.Estimate(middle+12,.32))>.60)learned++;
                if(Near(before,h.Memory.Estimate(first,prior)))frozen++;
            }
            Check(paused==32,"32 dizide beklenmeyen sonuç yalnız ilgili süre aralığının desteğini askıya alıyor");
            Check(corrected==32,"32 dizide tek kaydın düzelmesi yeni deneme eklemeden süre bağını geri getiriyor");
            Check(learned==32,"32 dizide önceki kayıtlar dururken yeni süre ilişkisi ara uzunluklara taşınıyor");
            Check(frozen==32,"32 dizide sonradan öğrenilen süre bağı geçmişteki tahmini değiştirmiyor");
        }

        static void DurationRecallFlow(){
            var centre=SpeechAxis(0);var other=SpeechAxis(1);
            var t=new SpeakerTrace{Mean=(float[])centre.Cells.Clone(),Coherence=1,Encounters=8,Last=100};
            int correct=0;
            for(int i=0;i<48;i++){
                int offset=i%6*6-15;
                bool edge=Math.Abs(offset)>6;
                var cue=SpeechAxis(0,.08,180+offset);
                VoiceConfidence.Sample predicted;
                t.RecallEvidence(cue,120+14*i,1,out predicted);
                t.Recalls++;
                var score=t.Review(cue.Cells,edge?other:centre,0,new TrialError(),predicted);
                if(score==(edge?VoiceComparison.Conflicting:VoiceComparison.Compatible))correct++;
            }
            double[] changes=new double[3];
            for(int i=0;i<3;i++){
                var cue=SpeechAxis(0,.08,168+i*12);
                VoiceConfidence.Sample predicted;
                changes[i]=t.RecallEvidence(cue,800,1,out predicted)-t.Evidence(cue,800,1);
            }
            Check(correct==48&&t.Checks==48&&changes[0]<-.05&&changes[1]>.10&&changes[2]<-.05&&
                t.Encounters==8&&t.Mean.SequenceEqual(centre.Cells),
                "Süreye göre düzeltme sesle yüzü hatırlamaya ulaşıyor, kişi şablonuna eklenmiyor");
            int ordered=0;
            foreach(int frames in new[]{168,180,192}){
                VoiceConfidence.Sample estimate;
                t.RecallEvidence(SpeechAxis(0,.08,frames),800,1,out estimate);
                double previous=.20;
                for(int k=1;k<=180;k++){
                    double support=.20+k*.001,corrected=t.RecallStrength(estimate,support);
                    if(corrected>previous&&corrected<=1&&(frames==180?corrected>support:corrected<support))ordered++;
                    previous=corrected;
                }
            }
            Check(ordered==540,"Aynı süre düzeltmesi zayıf ve güçlü ses kanıtlarının sırasını koruyor");
            for(int i=0;i<20;i++){
                int offset=i%6*6-15;
                bool conflict=Math.Abs(offset)<=6;
                var cue=SpeechAxis(0,.08,180+offset);
                VoiceConfidence.Sample predicted;
                t.RecallEvidence(cue,810+14*i,1,out predicted);
                t.Recalls++;
                var score=t.Review(cue.Cells,conflict?other:centre,0,new TrialError(),predicted);
                if(score==(conflict?VoiceComparison.Conflicting:VoiceComparison.Compatible))correct++;
            }
            for(int i=0;i<3;i++){
                var cue=SpeechAxis(0,.08,168+i*12);
                VoiceConfidence.Sample predicted;
                changes[i]=t.RecallEvidence(cue,1100,1,out predicted)-t.Evidence(cue,1100,1);
            }
            Check(correct==68&&t.Checks==68&&changes[0]>.05&&changes[1]<-.10&&changes[2]>.05&&
                t.Encounters==8&&t.Mean.SequenceEqual(centre.Cells),
                "Değişen süre bağı sesle yüzü hatırlama güvenine yansıyor ve kişi şablonu korunuyor");
            t.ExpireVerification(3000);
            VoiceConfidence.Sample reset;
            var fresh=SpeechAxis(0,.08,180);
            Check(Near(t.RecallEvidence(fresh,3000,1,out reset),t.Evidence(fresh,3000,1))&&
                !reset.InInterval&&reset.IntervalStart==0,
                "Süre dolduğunda geçici aralık tahmini de geri çekiliyor");
        }

        static void CueMatchFlow(string dir){
            var b=Fresh();var p=SpeakerOwner(b);var t=p.Speaker;var s=b.Attention.Speaker;
            var centre=SpeechAxis(0);var other=SpeechAxis(1);
            foreach(int at in new[]{45,80,115})t.Learn(centre,at,1);
            var frozen=t.ProtectedMean;var seed=b.Seed;var intent=b.Mind.Intention;var action=b.Action;
            int gains=0,losses=0;
            for(int i=0;i<42;i++){
                int at=415+22*i;
                bool far=i%2==0;
                // The more similar cues are the ones independently
                // contradicted here. Neither outcome is tied to identity.
                var cue=SpeechAxis(0,far?.35:.05,190);
                double prior=t.Evidence(cue,at,b.Traits.Retention);
                var window=ReplayCue(b,at,87131+2*i);
                s.Receive(b,window,cue,true);
                double observed=b.Attention.Recall.Anticipation(at);
                if(i>=22){
                    if(far&&observed>prior+.07)gains++;
                    if(!far&&observed<prior-.07)losses++;
                }
                VisibleAfterCue(b,p,BandTest(1),at);
                var check=VariedUtterance(b,p,at+5,87132+2*i,false);
                s.Receive(b,check,far?centre:other,true);
                s.Receive(b,check,other,true);
            }
            Check(gains>=8&&losses>=8&&t.Recalls==42&&t.Checks<=42&&t.Confidence.Count==24&&t.Confidence.EarlierCount>0,
                "Ses ve görünür yüz akışında en yakın ses her zaman en güvenilir hatırlama sayılmıyor");
            VoiceConfidence.Sample prediction;
            int count=t.Confidence.Count;
            double unknown=t.RecallEvidence(other,1500,1,out prediction);
            Check(unknown==0&&!prediction.Match.Measured&&t.RecallEvidence(null,1500,1,out prediction)==0&&
                t.RecallEvidence(SpeechAxis(0,.05,79),1500,1,out prediction)==0&&
                t.Confidence.Count==count&&t.Encounters==3&&frozen==t.ProtectedMean&&t.Mean.SequenceEqual(centre.Cells)&&
                b.Seed==seed&&b.Action==action&&b.Mind.Intention==intent,
                "Geçersiz veya tanınmayan ses içeri alınmıyor, kişi şablonu ve kararlar korunuyor");
            var store=new Store(Path.Combine(dir,"ses-yakinligi"));store.Save(b);
            var copy=Store.Read(store.FileName).People.Single().Speaker;
            var xml=XDocument.Load(store.FileName).Descendants("Speaker").Single();
            Check(copy.Confidence.Count==0&&copy.Confidence.EarlierCount==0&&copy.Checks==t.Checks&&Near(copy.Error,t.Error)&&
                !xml.Descendants("IntervalError").Any()&&!xml.Descendants("CueMatch").Any()&&!xml.Descendants("Distance").Any()&&!xml.Descendants("Conditional").Any(),
                "Ses uzaklığı ve karşılaştırma örnekleri oturumdan sonra geri yüklenmiyor");
            s.Enabled=false;s.Expire(b);
            Check(t.Confidence.Count==0&&t.Confidence.EarlierCount==0&&
                !t.Confidence.Predict(190,1500,.95,.4).Match.Compared,
                "Ses izni bittiğinde benzerlikten öğrenilen geçici güven de siliniyor");
        }
    }
}
