using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class MagnitudeScore {
            internal double Before,After;
            internal int Count,Supported;
            internal void Note(CallShift.Trial step){
                var previous=step.Duration??step.Timing.Value;
                var fit=step.Magnitude;
                Before+=previous.Error;After+=fit.HasValue?fit.Value.Error:previous.Error;
                Count++;
                if(!fit.HasValue)return;
                var t=fit.Value;
                if(!step.Duration.HasValue||t.Prior!=previous.Prior||t.Contrast!=Math.Abs(previous.Contrast)||
                    !(t.Share>=0&&t.Share<=1&&t.Error>=0&&t.Error<=1+1e-10))
                    throw new Exception("Invalid change magnitude");
                Supported++;
            }
            internal void Add(MagnitudeScore sample){
                Before+=sample.Before;After+=sample.After;
                Count+=sample.Count;Supported+=sample.Supported;
            }
            internal void Show(string name){
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    MAGNITUDE {0} n={1} support={2} signed={3:F7} extra={4:F7}",
                    name,Count,Supported,Before/Count,After/Count));
            }
        }

        // Two completed clips can shorten, lengthen or stay equal. The
        // subsequent spectral step depends on the presence of a change.
        // Neither the group boundaries nor the generator's rule are inputs.
        static void MagnitudeTransfer(){
            foreach(string mode in new[]{"change","shuffle","reverse","direction","shorter"}){
                var all=new MagnitudeScore();var ends=new MagnitudeScore();var first=new MagnitudeScore();
                int wins=0;
                for(int seed=0;seed<64;seed++){
                    var score=new MagnitudeScore();
                    var m=new CallTransition();var rng=new Random(78100+seed);
                    var other=new Random(424404+seed);var third=new Random(95016+seed);
                    for(int n=0;n<112;n++){
                        int centre=(n<64?3:8)+rng.Next(3);
                        bool a=rng.Next(2)==1,b=rng.Next(2)==1;
                        bool c=third.Next(2)==1;
                        bool up=mode=="direction"?(a==b?other.Next(2)==1:b):a!=b;
                        if(mode=="shuffle"){a=other.Next(2)==1;b=other.Next(2)==1;}
                        if(mode=="reverse"&&n>=64)up=!up;
                        for(int pos=0;pos<3;pos++){
                            int band=pos<2?centre:centre+(up?1:-1);
                            bool longer=pos==0?a:pos==1?b:c;
                            double length=longer?.5:.125;
                            if(mode=="shorter"&&n>=64)length*=.75;
                            double start=1+n*3+pos;
                            var exposure=new PeerListening{Start=start,At=start+length};
                            m.Observe(exposure,SequenceShape(band,band,band),start+length+.125);
                            if(n<64)continue;
                            var step=m.Latest.Value.Shift.Value;
                            score.Note(step);
                            if(pos==2){
                                ends.Note(step);
                                if(n==64)first.Note(step);
                            }
                        }
                    }
                    all.Add(score);if(score.After<score.Before-1e-10)wins++;
                }
                all.Show(mode+" wins="+wins);ends.Show(mode+" endings");first.Show(mode+" first");
                bool ok=all.Count==9216&&ends.Count==3072&&first.Count==64;
                if(mode=="change"||mode=="shorter")ok&=wins>48&&ends.After<ends.Before&&first.After<first.Before;
                if(mode=="shuffle"||mode=="direction")ok&=Math.Abs(all.After-all.Before)<.01*all.Count;
                if(mode=="reverse")ok&=first.After>first.Before&&ends.After<ends.Before;
                Check(ok,"Süre değişiminin büyüklüğü · "+mode+" · yeni bantlarda 64 akışın bütün tahminleri");
            }
        }

        static CallShift.TimingTrial MagnitudeClock(double lastStart,double lastLength,int copies){
            var m=new CallTransition();var rng=new Random(345099);
            var shape=SequenceShape(4,4,4);
            double last=0,prior=0;
            for(int i=0;i<100;i++){
                double onset=i==99?lastStart:4200000+i;
                double length=i==99?lastLength:rng.Next(2)==0?.125:.5;
                var exposure=SequenceClip(1+i*copies);
                exposure.DeviceTime=new WordClock(onset+length,0,0,length);
                int band=i>0&&i%3==0?(last==prior?3:5):4;
                var code=SequenceShape(band,band,band);
                for(int j=0;j<copies;j++)m.Observe(exposure,code,exposure.At+.1,()=>onset+length+.1);
                prior=last;last=length;
            }
            var f=m.Latest.Value.Shift.Value.Magnitude.Value;
            if(f.Prior!=96||m.Timed!=97||f.Share<=0||f.Error==f.CandidateError&&f.Share<1)throw new Exception("Wrong timing credits");
            m.Interrupt();
            for(int i=1;i<=3;i++)m.Observe(SequenceClip(i),shape,i+.1);
            if(m.Timed!=97||m.Latest.Value.Shift.Value.Magnitude.HasValue)throw new Exception("Crossed interruption");
            m.Clear();
            for(int i=1;i<=8;i++)m.Observe(SequenceClip(i),shape,i+.1);
            if(m.Timed!=5||m.Latest.Value.Shift.Value.Magnitude.HasValue)throw new Exception("Stale magnitude history");
            return f;
        }
        static void CallMagnitudeChecks(){
            var a=MagnitudeClock(4200099,.125,1);var b=MagnitudeClock(4200102,.625,4);
            Check(a.Equals(b),"Kesit tekrarı, sonraki başlangıç ve uzunluk, önceki değişimin tahminini etkilemiyor");
            var memory=new CallTransition();var shape=SequenceShape(4,4,4);
            int signed=0,extra=0;
            for(int i=0;i<100;i++){
                double length=i%3==0?.125:i%3==1?.5:.25;
                memory.Observe(new PeerListening{Start=i,At=i+length},shape,i+length+.1);
                if(i<4)continue;
                var t=memory.Latest.Value.Shift.Value;
                if(t.Duration.HasValue)signed++;
                if(t.Magnitude.HasValue)extra++;
            }
            Check(signed>80&&extra==0,"Yalnız iki farklı süre karşıtlığı yeni bir büyüklük eğimi için kanıt sağlamıyor");
            MagnitudeTransfer();
        }
    }
}
