using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void VisibleAfterCue(Bird b,Person p,float[] edges,int cue){
            var s=b.Attention.Speaker;
            s.ViewAt(cue+.5,false,null,0);
            At(b,cue+1);b.Attention.Recall.See(b,p,p.Vector,edges,cue+1);
            s.ViewAt(cue+1,true,p,.14,.2);
            s.ViewAt(cue+1.5,true,p,.18,.2);
        }
        enum Transition { Full,BeforeFace,AfterFace,OneDropped,Late,NoMatch,LostFace,Same,Silent,Expired,NoClock }
        static Bird PreparedRecall(double offset,out Person p){
            var b=Fresh();p=SpeakerOwner(b);var s=b.Attention.Speaker;var v=SpeechAxis(0);
            foreach(int t in new[]{45,80,115})p.Speaker.Learn(v,t,1);
            s.Receive(b,SpeechWindow(b,null,200,sensorOffset:offset),v,true);
            if(p.Speaker.Recalls!=1||b.Attention.Recall.Anticipation(200)<=.12)
                throw new Exception("Önkoşul sağlanmadı, ses bir beklenti üretmeliydi.");
            return b;
        }
        static void SpeakerContinuityChecks(){
            SpeakerGapChecks();
            foreach(Transition mode in Enum.GetValues(typeof(Transition))){
                const double offset=11000;
                Person p;var b=PreparedRecall(offset,out p);var s=b.Attention.Speaker;var e=b.Attention.Recall;
                int seed=b.Seed;var choice=b.Action;var mean=p.Speaker.ProtectedMean;
                var shape=BandTest(1);
                for(int j=1;j<=11;j++){
                    double t=200+j*.25;
                    if(j==6&&mode!=Transition.Late&&mode!=Transition.NoMatch&&mode!=Transition.Expired){
                        At(b,t);e.See(b,p,p.Vector,shape,mode==Transition.NoClock?double.NaN:offset+t);
                    }
                    if(mode==Transition.BeforeFace&&j<6||mode==Transition.AfterFace&&j>6||
                        mode==Transition.OneDropped&&j==9)continue;
                    bool seen=j>=6&&!(mode==Transition.LostFace&&j==9);
                    s.ViewAt(offset+t,seen,seen?p:null,.18,.2);
                }
                var clip=TimedVoice(b,p,206,sensorOffset:offset);
                if(clip==null||clip.Trial==0||!clip.Distinct)throw new Exception("Bağımsız ikinci kesit ayrılmadı.");
                if(mode==Transition.Late){At(b,206.25);e.See(b,p,p.Vector,shape,offset+206.25);}
                if(mode==Transition.Expired){At(b,208.25);e.See(b,p,p.Vector,shape,offset+206.25);}
                s.Receive(b,clip,mode==Transition.Same?SpeechAxis(0):SpeechAxis(1),mode!=Transition.Silent);
                bool scored=mode==Transition.Full||mode==Transition.OneDropped||mode==Transition.Same;
                bool visual=mode!=Transition.BeforeFace&&mode!=Transition.NoMatch&&mode!=Transition.Expired&&mode!=Transition.NoClock;
                Check(p.Engram.Tests==(visual?1:0)&&p.Speaker.Checks==(scored?1:0)&&
                    Near(p.Speaker.Error,scored&&mode!=Transition.Same?.8:0)&&
                    p.Speaker.Encounters==3&&Object.ReferenceEquals(mean,p.Speaker.ProtectedMean)&&
                    s.Flow[scored?VoiceResult.Reviewed:VoiceResult.Inconclusive]==1&&s.Flow.Waiting==0&&
                    b.Action==choice&&b.Seed==seed,"Gecikmeli ses denetimi, görsel sınama ve ayrı tutulan konuşma · "+mode);
            }
            // Keep the two utterances exactly fixed. Vary the last empty
            // camera frame preceding a known face. The sensor and simulation
            // clocks use unrelated origins, even when the interval is identical.
            int valid=0,missing=0;
            foreach(double offset in new[]{0.0,280003.0})
            foreach(double gap in new[]{.5,.649,.65,.651,.75,1,1.5,2,3,4,5}){
                Person p;var b=PreparedRecall(offset,out p);var s=b.Attention.Speaker;
                double last=offset+205-gap;
                for(int i=1;i<=20;i++){
                    double t=offset+200+i*.25;
                    if(t<last)s.ViewAt(t,false,null,0);
                }
                if(last>offset+200)s.ViewAt(last,false,null,0);
                At(b,205);b.Attention.Recall.See(b,p,p.Vector,BandTest(1),offset+205);
                var verification=TimedVoice(b,p,208,sensorOffset:offset);
                s.Receive(b,verification,SpeechAxis(1),true);
                int expected=gap<=.65?1:0;
                if(verification==null||p.Engram.Tests!=expected||p.Speaker.Checks!=expected||
                    p.Speaker.Encounters!=3||s.Flow[VoiceResult.Inconclusive]!=1-expected)
                    throw new Exception("Kamera boşluğu yanlış yorumlandı · "+gap+" · "+offset);
                if(expected==1)valid++;else missing++;
            }
            Check(valid==6&&missing==16,
                "İki saat başlangıcında 22 karşılaştırma, kesintisiz altı görüntü dizisi sınanıyor, 16 kesinti yansız kalıyor");
            InterveningSpeech();
        }
        static void InterveningSpeech(){
            // Exercise the production identity tracker, including its three
            // votes, with a fixed 120 ms processing delay and no camera input.
            foreach(string mode in new[]{"same","foreign","return","short","noise","overlap","delayed"}){
                Person p;var b=PreparedRecall(10000,out p);var s=b.Attention.Speaker;
                var memory=new PeopleMemory();var shape=BandTest(1);var mean=p.Speaker.ProtectedMean;
                for(int j=1;j<=8;j++)s.ViewAt(10200+j*.25,false,null,0);
                At(b,202);var between=s.Capture(b,10202,mode=="overlap"?1.75:1.5,false);
                if(between==null)throw new Exception("Ara ses kesiti eksik");
                if(mode=="delayed"){b.PersonSeen=true;At(b,202.5);}
                s.Receive(b,between,SpeechAxis(mode=="same"?0:1,0,mode=="short"?95:180),mode!="noise");
                for(int j=1;j<12;j++){
                    double stamp=10202+.25*j;
                    At(b,stamp-10000+(mode=="delayed"?.5:.12));
                    if(j%3==1)memory.Frame(b,p.Vector,.75,shape,stamp);
                    s.ViewAt(stamp,true,memory.Current,.19,.2);
                }
                var confirmation=TimedVoice(b,p,208,sensorOffset:10000);
                s.Receive(b,confirmation,SpeechAxis(mode=="return"?0:1),true);
                bool ambiguous=mode=="foreign"||mode=="return"||mode=="delayed";
                Check(memory.Current==p&&p.Speaker.Recalls==1&&p.Engram.Tests==(ambiguous?0:1)&&
                    p.Speaker.Checks==(ambiguous?0:1)&&Near(p.Speaker.Error,ambiguous?0:.8)&&
                    p.Speaker.Encounters==3&&Object.ReferenceEquals(mean,p.Speaker.ProtectedMean)&&
                    s.Flow[ambiguous?VoiceResult.Inconclusive:VoiceResult.Reviewed]==1&&s.Flow.Waiting==0,
                    "İki konuşma arasındaki sesin kaynağı ve üç aşamalı yüz eşleşmesi · "+mode);
            }
        }
    }
}
