using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static bool SplitEvidence(int count,double duration,double gap,bool conflict,bool reverse){
            var support=new SpeechSupport();
            double[] values={.02,.1,.04,.16,.03,.13};
            for(int j=0;j<count;j++){
                double signal=values[j],other=conflict?.19-signal:signal;
                double t=(1-gap)-(count-j)*duration;
                support.Add(t,t+duration,1,.08,signal,32*(reverse?other:signal));
                t=1+gap+j*duration;
                support.Add(t,t+duration,1,.08,signal,16*(reverse?signal:other));
            }
            return support.Consistent;
        }
        // The middle exposure dominates both of its changes. Keep it
        // identical while varying independent timing outside that pair.
        static void SingleFrameSupportChecks(){
            double[] first={.7,1.3,1.3,.7,.7,.7,1.3,1.3};
            double[] second={1.3,1.3,1.3,.7,.7,.7,1.3,.7};
            int stable=0,learned=0;
            foreach(double scale in new[]{2.05,2.1})foreach(int n in new[]{10,12})
            foreach(bool paired in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(int copies in new[]{1,5})foreach(double origin in new[]{0.0,3000000.0}){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;
                var before=p.Speaker.ProtectedMean;int seed=b.Seed;var decision=b.Action;
                var t=new double[n+1];var x=new double[n+1];var y=new double[n+1];
                for(int i=1;i<=n;i++){
                    int k=(i-1)%first.Length;
                    double u=first[k],v=paired?u:second[k];
                    if(i==n/2||i==n/2+1)u=v=scale;
                    double sign=i%2==0?1:-1;
                    t[i]=i*.25;
                    x[i]=x[i-1]+sign*(reverse?v:u);
                    y[i]=y[i-1]+sign*(reverse?u:v);
                }
                var w=ChangeWindow(b,p,160,n,t,x,y,true,copies,origin,false);
                if(w==null||!w.Distinct||w.TimingConflict==paired)
                    throw new Exception("Tek kare çevresindeki uyum bağımsız değişimlerden ayrılamadı");
                s.Receive(b,w,SpeechAxis(0,.1),true);s.Receive(b,w,SpeechAxis(1),true);
                if(s.Flow.Started!=1||Ended(s.Flow)!=1||s.Flow.Waiting!=0||b.Seed!=seed||b.Action!=decision)
                    throw new Exception("Bir ses kesiti ek sonuç veya davranış üretti");
                if(paired&&p.Speaker.Encounters==4&&p.Speaker.Last==160)learned++;
                if(!paired&&s.Flow[VoiceResult.WeakTiming]==1&&p.Speaker.Encounters==3&&
                    p.Speaker.Last==115&&p.Speaker.ProtectedMean==before)stable++;
            }
            Check(stable==32&&learned==32,
                "32 kesitte tek kareye dayanan uyum bilinen sesi değiştirmiyor, 32 bağımsız uyum birer kez öğreniliyor");

            int matched=0,other=0;
            var state=Fresh();var owner=SpeakerOwner(state);var speaker=state.Attention.Speaker;
            int end=40;
            foreach(int length in new[]{10,14,18})foreach(int scene in new[]{2,3})
            for(int i=0;i<64;i++)foreach(bool paired in new[]{false,true}){
                end+=10;
                var w=ModulatedClip(state,owner,end,length,534701+1211*i,scene,paired,1+i%3);
                if(w!=null&&w.Distinct&&!w.TimingConflict){
                    if(paired)matched++;else other++;
                }
                speaker.Discard(w);
            }
            Check(matched>=380&&other<=14&&owner.Speaker.Encounters==0&&speaker.Flow.Waiting==0&&
                speaker.Flow.Started==768&&Ended(speaker.Flow)==768,
                "768 kesitte aynı sıçramanın çevresindeki bağımsız sesler ve gerçekten birlikte değişen sesler ayrılıyor");
        }

        static void SpeechSupportChecks(){
            SingleFrameSupportChecks();
            FaceContrastChecks();
            foreach(bool reversed in new[]{false,true}){
                if(SplitEvidence(6,.1,.13,true,reversed)||!SplitEvidence(6,.1,.13,false,reversed)||
                    !SplitEvidence(4,.13,.10,true,reversed)||!SplitEvidence(6,.05,.13,true,reversed)||
                    !SplitEvidence(5,.1,.01,true,reversed))
                    throw new Exception("Kesitlerin bağımsız zaman desteği hatalı");
            }
            Check(true,"İki yönde ayrı zaman denetimi kazanç farkına dayanıyor, az veya çakışan ölçümler ek kanıt vermiyor");

            var held=new[]{22039,22044,22052,22058,22063,22067,22078,22079};
            int blocked=0,recovered=0;
            foreach(int id in held){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var mean=p.Speaker.ProtectedMean;var seed=b.Seed;var action=b.Action;
                ConfirmedShape(b,p,200.5);
                var w=OffsetWindow(b,p,203,id,16,.055,OffsetCase.FirstOnly,4);
                if(w==null||!w.Distinct||!w.TimingConflict||!w.Reviewable||w.Synchrony<.65)
                    throw new Exception("Çelişkili yarım eşleşme bulunamadı");
                var summary=w.ReplayShape;
                s.Receive(b,w,SpeechAxis(0),true);s.Receive(b,w,SpeechAxis(1),true);
                if(s.Flow[VoiceResult.WeakTiming]==1&&p.Speaker.Recalls==1&&p.Speaker.Checks==0&&
                    p.Speaker.Encounters==3&&summary!=null&&summary.All(x=>x==0))blocked++;
                s.ViewAt(203.5,true,p,.2,.2);
                var fresh=OffsetWindow(b,p,206,31037+id,16,.055,OffsetCase.Aligned,2);
                s.Receive(b,fresh,SpeechAxis(0),true);
                if(p.Speaker.Checks==1&&p.Speaker.Encounters==3&&p.Speaker.ProtectedMean==mean&&
                    s.Flow.Waiting==0&&s.Flow.Started==Ended(s.Flow)&&b.Seed==seed&&b.Action==action)recovered++;
            }
            Check(blocked==held.Length&&recovered==held.Length,
                "Yalnız ilk yarısı uyuşan sekiz kesit yüz hatırlamasını doğrulamıyor, sonraki bağımsız sınama açık kalıyor");

            var totals=new int[3];var disputed=new int[3];
            var modes=new[]{OffsetCase.Aligned,OffsetCase.FirstOnly,OffsetCase.LastOnly};
            for(int k=0;k<modes.Length;k++)for(int j=0;j<96;j++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                int hz=new[]{8,12,16,20}[j%4];
                var w=OffsetWindow(b,p,100,650123+673*j,hz,.055,modes[k],1+j%4);
                if(w!=null&&w.Distinct)totals[k]++;
                s.Receive(b,w,SpeechAxis(0),true);s.Receive(b,w,SpeechAxis(0),true);
                if(w!=null&&w.TimingConflict){
                    if(s.Flow[VoiceResult.WeakTiming]!=1||s.Flow[VoiceResult.Provisional]!=0)
                        throw new Exception("Çelişkili kesit adaya katıldı");
                    disputed[k]++;
                }
                if(s.Flow.Started!=1||Ended(s.Flow)!=1||p.Speaker.Encounters!=0||b.Seed!=77||b.Action!=Act.Bakiniyor)
                    throw new Exception("Tek kesit birden fazla sonuç üretti");
            }
            Console.WriteLine("    Yarım kesit · genel uyum "+String.Join("/",totals)+" · çelişki "+String.Join("/",disputed));
            Check(totals[0]-disputed[0]>=88&&disputed[1]>=4&&disputed[2]>=4&&
                3*(disputed[1]+disputed[2])>=totals[1]+totals[2],
                "İlk veya son bölümden kaynaklanan rastlantısal uyumlar yeni konuşmacı adayına daha az aktarılıyor");

            int intact=0;
            for(int k=0;k<held.Length;k++){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;
                var m=p.Speaker.ProtectedMean;double last=p.Speaker.Last;
                var w=OffsetWindow(b,p,220,held[k],16,.055,OffsetCase.FirstOnly);
                s.Receive(b,w,SpeechAxis(0,.1),true);
                if(m==p.Speaker.ProtectedMean&&last==p.Speaker.Last&&p.Speaker.Encounters==3&&
                    s.Flow[VoiceResult.WeakTiming]==1&&s.Flow.Waiting==0)intact++;
            }
            Check(intact==held.Length,"Zamanın yalnız bir bölümünde eşleşen ses olgun kişi izini ve son öğrenme saatini değiştirmiyor");
        }
    }
}
