using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum OffsetCase { Aligned, Unrelated, FirstOnly, LastOnly, Common, UnknownFace, Replayed }

        // Two independent synthetic envelopes. The microphone receives
        // a modulated tone. The camera samples the smooth source power
        // over a different exposure width, with jitter and contrast noise.
        static SpeakerBinding.Window OffsetWindow(Bird b,Person owner,int time,int seed,int hz,double delay,
            OffsetCase kind,int copies=1,double origin=0){
            var rnd=new Random(unchecked(8311*seed));var jitter=new Random(unchecked(5939*seed));
            var amplitudes=new double[32];var other=new double[32];
            for(int j=0;j<amplitudes.Length;j++){
                amplitudes[j]=.12+.76*rnd.NextDouble();other[j]=.12+.76*rnd.NextDouble();
            }
            double width=.13+.12*rnd.NextDouble(),pitch=120+110*rnd.NextDouble();
            int rate=Acoustics.Rate;
            var pcm=new short[2*rate];
            var power=new double[pcm.Length+1];var different=new double[pcm.Length+1];
            for(int i=0;i<pcm.Length;i++){
                double t=i/(double)rate,phase=(t+.4)/width;
                int j=(int)phase;
                double u=Life.Unit((phase-j-.38)/.24);
                double a=Math.Exp(5+4*((1-u)*amplitudes[j]+u*amplitudes[j+1]));
                double alt=Math.Exp(5+4*((1-u)*other[j]+u*other[j+1]));
                pcm[i]=(short)(a*Math.Sin(2*Math.PI*pitch*t)+120);
                power[i+1]=power[i]+a*a;different[i+1]=different[i]+alt*alt;
            }
            b.Time=time;b.Fraction=0;b.PersonSeen=true;b.VisiblePerson=owner;
            var s=b.Attention.Speaker;
            for(int j=0;j<=2*hz;j++){
                double t=(j+(j==0||j==2*hz?0:.32*(jitter.NextDouble()-.5)))/hz;
                int mid=(int)Math.Round((t+delay)*rate);
                int from=Math.Max(0,Math.Min(pcm.Length-640,mid-1200));
                int to=Math.Min(pcm.Length,Math.Max(640,mid+1200));
                bool independent=kind==OffsetCase.Unrelated||kind==OffsetCase.FirstOnly&&j>=hz||
                    kind==OffsetCase.LastOnly&&j<hz;
                var signal=independent?different:power;
                double mouth=(Math.Log(1+(signal[to]-signal[from])/(to-from))-8)/32+.012*(jitter.NextDouble()-.5);
                double reference=kind==OffsetCase.Common?mouth:.2;
                var face=kind==OffsetCase.UnknownFace&&j==hz?null:owner;
                for(int r=0;r<copies;r++)s.ViewAt(time+origin-2+t,true,face,mouth,reference);
            }
            return s.Capture(b,time+origin,2,true,pcm);
        }

        static int[] OffsetSeries(int first,int count){
            var results=new int[7];
            foreach(OffsetCase kind in Enum.GetValues(typeof(OffsetCase)))for(int j=0;j<count;j++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                int seed=b.Seed;var action=b.Action;
                int hz=new[]{8,12,16,20}[j%4];
                double delay=(j/4)%2==0?.006:.104,origin=j%3==0?1073741821.3:0;
                for(int k=0;k<7;k++){
                    int id=first+37*j+(kind==OffsetCase.Replayed?0:k);
                    var w=OffsetWindow(b,p,100+k*35,id,hz,delay,kind,1+k%3,origin);
                    var voice=SpeechAxis(0,.02*(k-3));
                    s.Receive(b,w,voice,true);s.Receive(b,w,voice,true);
                }
                var learned=p.Speaker.ProtectedMean;
                s.Receive(b,SpeechWindow(b,null,370,sensorOffset:origin),SpeechAxis(1),true);
                if(p.Speaker.Recalls!=0)throw new Exception("Farklı sesi yüze bağladı");
                s.Receive(b,SpeechWindow(b,null,400,sensorOffset:origin),SpeechAxis(0),true);
                if(p.Speaker.Recalls==1&&b.Attention.Recall.Anticipation(400)>.12)results[(int)kind]++;
                if(kind==OffsetCase.Replayed&&p.Speaker.Encounters>1)
                    throw new Exception("Tek kaydın yinelenmesi ayrı ses deneyimleri oluşturdu");
                if(s.Flow.Started!=9||Ended(s.Flow)!=9||s.Flow.Waiting!=0||b.Seed!=seed||b.Action!=action||
                    b.VocalMotif!=0||b.PersonSeen||b.VisiblePerson!=null||learned!=p.Speaker.ProtectedMean)
                    throw new Exception("Gecikme ölçümü olay sayısını, belleği veya kararı değiştirdi");
            }
            Console.WriteLine("    Sesle yüzü hatırlama · grup başına {0} dizi · {1}",count,String.Join(", ",results));
            return results;
        }

        static int[] OffsetTrials(int first,int count){
            var results=new int[6];int attempts=0;
            var birds=new[]{Fresh(),Fresh()};var people=new[]{SpeakerOwner(birds[0]),SpeakerOwner(birds[1])};
            for(int j=0;j<count;j++)for(int k=0;k<results.Length;k++){
                var kind=(OffsetCase)k;
                int hz=new[]{8,12,16,20}[j%4];
                double delay=(j/4)%2==0?.006:.104;
                double score=-2;
                for(int copies=1;copies<=3;copies+=2){
                    int index=copies/2;
                    var s=birds[index].Attention.Speaker;
                    var w=OffsetWindow(birds[index],people[index],100+10*(attempts/2),first+j,hz,delay,kind,copies);
                    double current=w!=null&&w.Distinct?w.Synchrony:-1;
                    if(copies==1){score=current;if(current>0)results[k]++;}
                    else if(score!=current)throw new Exception("Yinelenen damga gecikme ölçümünü değiştirdi");
                    s.Discard(w);attempts++;
                }
            }
            for(int i=0;i<birds.Length;i++){
                var s=birds[i].Attention.Speaker;
                if(s.Flow.Started!=attempts/2||Ended(s.Flow)!=attempts/2||s.Flow.Waiting!=0||people[i].Speaker.Encounters!=0)
                    throw new Exception("Tek gecikme adayı birden fazla oy oluşturdu");
            }
            Console.WriteLine("    Ara gecikme · grup başına {0} kesit · {1}",count,String.Join(", ",results));
            return results;
        }

        static void SpeechOffsetChecks(){
            var trials=OffsetTrials(407,64);
            Check(trials[0]>=40&&trials[1]<=1&&trials[2]<=6&&trials[3]<=6&&trials[4]==0&&trials[5]==0,
                "Ara gecikmede iki bölümü uyuşan ses ve yüz seçiliyor, üç kez teslim aynı ölçümü veriyor");
            var series=OffsetSeries(7601,24);
            Check(series[0]>=17&&series[1]+series[2]+series[3]+series[4]+series[5]+series[6]==0,
                "Yüz görünmediğinde yalnız bağımsız sesler bağı hatırlatıyor, tekrar ve yarım eşleşmeler yeterli olmuyor");
        }
    }
}
