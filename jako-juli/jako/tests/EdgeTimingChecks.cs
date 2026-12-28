using System;

namespace Tunek
{
    public static partial class Checks
    {
        static short[] EdgeEnvelope(double[] levels){
            var pcm=new short[(levels.Length-1)*Acoustics.Rate/4];
            for(int i=0;i<pcm.Length;i++){
                int bin=(int)Math.Round(4*(i/(double)Acoustics.Rate-.055));
                bin=Math.Max(0,Math.Min(levels.Length-1,bin));
                pcm[i]=(short)((i%2==0?1:-1)*Math.Exp(5+4*levels[bin]));
            }
            return pcm;
        }
        static void EdgeTimingChecks(){
            int blocked=0,kept=0;double score=-1;
            foreach(bool repeats in new[]{false,true})foreach(double delay in new[]{-.01,0,.001}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                // Two training clips are already waiting for a separate check.
                var v=SpeechAxis(0);var rng=new Random(537418);
                StudyWindow(b,p,v,0,rng);StudyWindow(b,p,v,1,rng);
                var levels=new[]{.25,.84,.11,.64,.25,.84,.11,repeats?.64:.16};
                b.Time=160;
                for(int j=0;j<levels.Length;j++)
                    s.ViewAt(160+(j-7)*.25+(j==7?delay:0),true,p,levels[j]*.25,.2);
                var w=s.Capture(b,160,1.75,false,EdgeEnvelope(levels));
                s.Receive(b,w,v,true);
                if(repeats&&delay<=0){
                    if(w==null&&s.Flow[VoiceResult.WeakTiming]==1&&p.Speaker.Encounters==0)blocked++;
                }else if(w!=null&&w.Distinct&&p.Speaker.Encounters==2){
                    if(score<0)score=w.Synchrony;
                    if(Near(score,w.Synchrony))kept++;
                }
                if(s.Flow.Started!=3||Ended(s.Flow)!=3)throw new Exception("Kenar karesi sayımı");
            }
            Check(blocked==2&&kept==4,"Kenar karesi ikinci döngüyü açığa çıkarıyor, bir milisaniye sonraki kare denetimi değiştirmiyor");
            foreach(int length in new[]{7,9,11}){
                int ordinary=0,rhythmic=0;
                foreach(bool repeat in new[]{false,true}){
                    int period=(length+1)/2;var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                    for(int k=0;k<320;k++){
                        var rng=new Random(4249303+length*673+k*1193);
                        var mouth=new double[length+1];var sound=new double[length+1];
                        for(int j=0;j<=length;j++){
                            mouth[j]=repeat&&j>=period?mouth[j-period]:.1+.8*rng.NextDouble();
                            sound[j]=mouth[j]+(rng.NextDouble()-.5)*.14;
                        }
                        int end=100+10*k;b.Time=end;
                        for(int j=0;j<=length;j++){
                            double dt=j>0&&j<length?.035*(2*rng.NextDouble()-1):0;
                            s.ViewAt(end+(j-length)*.25+dt,true,p,mouth[j]*.25+.003*(rng.NextDouble()-.5),.2);
                        }
                        var clip=s.Capture(b,end,length*.25,false,EdgeEnvelope(sound));
                        if(clip!=null&&clip.Distinct){if(repeat)rhythmic++;else ordinary++;}
                        s.Discard(clip);
                    }
                    if(s.Flow.Waiting!=0||Ended(s.Flow)!=320)throw new Exception("Ritim denemesi sayımı");
                }
                Check(ordinary>=270&&rhythmic<=4,"İki tam döngü · "+length*.25+" saniye, değişken "+ordinary+
                    "/320, ortak ritim "+rhythmic+"/320");
            }
        }
    }
}
