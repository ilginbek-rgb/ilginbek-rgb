using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum CueInterval { Foreign, Delayed, Same, Noise, Discarded, Visible }
        static void SpeechSeparationChecks(){
            int tested=0,integrated=0;
            foreach(double origin in new[]{9.0,30,61,1021,65533,86400,1073741821,2147483645,2209032000})
            for(int j=0;j<20;j++)foreach(int side in new[]{-1,0,1}){
                double offset=origin+.05*j,shift=side*.000001;
                for(int k=0;k<=16;k++){
                    double stop=201.65+.05*k;
                    var w=new SpeakerBinding.Window{End=offset+stop,Duration=stop-200.35-shift};
                    if(w.SeparatedFrom(offset+200)!=(side>=0))
                        throw new Exception("Ses kesitleri arasında farklı süre "+origin+" / "+j+" / "+k);
                    tested++;
                }
                // Sweep every interval above. Sample five phases with actual
                // capture, ordering, recognition and independent verification.
                if(j!=0&&j!=3&&j!=6&&j!=12&&j!=17)continue;
                foreach(CueInterval mode in Enum.GetValues(typeof(CueInterval))){
                    SeparationTrial(mode,offset,201.65+.05*(j%17),side);
                    integrated++;
                }
            }
            var near=new SpeakerBinding.Window{End=32,Duration=1.65000001};
            Check(tested==9180&&!near.SeparatedFrom(30),
                "9180 aralıkta iki sesin ayrılığı kesit süresinden bağımsız, kısa saatte 10 nanosaniyelik eksik de korunuyor");
            Check(integrated==810,
                "810 sıralamada yabancı konuşma, geç çözümleme, kayıp ses, aynı kişi, gürültü ve görünür konuşma ayrılıyor");
        }

        static void SeparationTrial(CueInterval mode,double offset,double stop,int side){
            Person p;var b=PreparedRecall(offset,out p);var s=b.Attention.Speaker;
            var mean=p.Speaker.ProtectedMean;int seed=b.Seed;var action=b.Action;
            bool visible=mode==CueInterval.Visible;
            double shift=side*.000001;
            var middle=visible?null:BetweenClips(b,offset,200,stop,stop-200.35-shift);
            if(!visible){
                if(middle==null)throw new Exception("Ara ses kesiti eksik");
                // Keep visual coverage identical when the audio ends early.
                for(int i=7;i<=9;i++)if(200+i*.25>stop)s.ViewAt(offset+200+i*.25,false,null,0);
            }
            b.PersonSeen=true;b.VisiblePerson=p;
            double time=visible?200.2:202.5;
            At(b,time+.05);
            if(mode==CueInterval.Discarded)s.Discard(middle,true);
            else if(!visible&&mode!=CueInterval.Delayed)
                s.Receive(b,middle,SpeechAxis(mode==CueInterval.Same?0:1),mode!=CueInterval.Noise);
            b.Attention.Recall.See(b,p,p.Vector,BandTest(1),offset+time);
            s.ViewAt(offset+time,true,p,.15,.2);
            if(mode==CueInterval.Delayed){
                if(side>=0&&p.Engram.Tests!=0)throw new Exception("Çözümü bekleyen ses erken puan aldı");
                At(b,202.65);s.Receive(b,middle,SpeechAxis(1),true);
            }
            var next=visible?TimedVoice(b,p,203,delay:.35+shift,sensorOffset:offset):
                TimedVoice(b,p,206,sensorOffset:offset);
            if(next==null||!next.Distinct||next.Trial==0)throw new Exception("Bağımsız görünür ses eksik");
            s.Receive(b,next,SpeechAxis(0),true);
            s.Receive(b,next,SpeechAxis(1),true);
            bool visual=visible||mode==CueInterval.Same||mode==CueInterval.Noise||side<0;
            bool reviewed=visible?side>=0:visual;
            if(p.Engram.Tests!=(visual?1:0)||p.Speaker.Checks!=(reviewed?1:0)||
                p.Speaker.Recalls!=1||p.Speaker.Encounters!=3||!Object.ReferenceEquals(mean,p.Speaker.ProtectedMean)||
                s.Flow[reviewed?VoiceResult.Reviewed:VoiceResult.Inconclusive]!=1||
                s.Flow.Waiting!=0||Ended(s.Flow)!=s.Flow.Started||b.Seed!=seed||b.Action!=action||b.VocalMotif!=0)
                throw new Exception("Ses ayrılığı "+mode+" / "+offset+" / "+side);
        }
    }
}
