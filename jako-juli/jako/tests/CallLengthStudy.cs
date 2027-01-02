using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class LengthScore {
            internal double Spectrum,Baseline,WithLength,Share;
            internal int Count,Supported;
            internal void Note(CallShift.Trial step){
                var onset=step.Timing.Value;
                var fit=step.Duration;
                Spectrum+=step.Error;Baseline+=onset.Error;Count++;
                if(!fit.HasValue){WithLength+=onset.Error;return;}
                var t=fit.Value;
                if(t.Prior!=onset.Prior||!(t.Error>=0&&t.Error<=1+1e-10&&t.Share>=0&&t.Share<=1))
                    throw new Exception("Invalid length correction");
                Supported++;WithLength+=t.Error;Share+=t.Share;
            }
            internal void Show(string mode){
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Clip length {0} n={1} support={2} spacing={3:F6} extra={4:F6} share={5:F5} spectrum={6:F6}",
                    mode,Count,Supported,Baseline/Count,WithLength/Count,Share/Count,Spectrum/Count));
            }
        }

        // A continuous stream. The reader receives only completed
        // spectra and clip boundaries, never positions or group labels.
        static void CallLengthStudy(){
            foreach(string mode in new[]{"regular","faster","padded","jitter","extra","shuffle","switch","equal","redundant","independent","partial","partialShuffle"}){
                var all=new LengthScore();var ends=new LengthScore();var first=new LengthScore();
                int wins=0;
                for(int run=0;run<64;run++){
                    var rng=new Random(600221+run);var timing=new Random(95743+run);
                    var gaps=new Random(5637+run);
                    var noise=mode=="extra"?new Random(901+run):null;
                    var m=new CallTransition();double t=1,saved=0;
                    var x=new int[3];var y=new int[3];var z=new int[3];
                    for(int n=0;n<112;n++){
                        int start=n<64?2:7;
                        for(int p=0;p<3;p++){
                            int sign=2*rng.Next(2)-1;
                            rng.Next(2); // Match the spacing experiment.
                            y[p]=start+1+rng.Next(3);x[p]=y[p]-sign;z[p]=y[p]+sign;
                            if(mode=="independent"){
                                x[p]=start+rng.Next(5);y[p]=start+rng.Next(5);z[p]=start+rng.Next(5);
                            }
                        }
                        int rotate=mode=="shuffle"||mode=="partialShuffle"?timing.Next(3):mode=="switch"&&n>=64?1:0;
                        for(int pos=0;pos<3;pos++){
                            int phase=(pos+rotate)%3;
                            double length=phase==0?.125:phase==1?.5:.25;
                            double dt=.875;
                            // A longer interval before about half of the groups.
                            // The two arms have identical spectra and onsets.
                            if((mode=="partial"||mode=="partialShuffle")&&pos==0&&gaps.Next(2)==1)dt=1.625;
                            if(mode=="redundant")dt=3*length+.375;
                            if(mode=="equal")length=.25;
                            if(mode=="faster"&&n>=64){dt*=.75;length*=.75;}
                            if(mode=="padded"&&n>=64)length+=.125;
                            if(mode=="jitter")length*=.7+.6*timing.NextDouble();
                            if(n>0||pos>0)t+=dt;
                            var shape=ShiftPattern(pos==0?x:pos==1?y:z,start,noise);
                            m.Observe(new PeerListening{Start=t,At=t+length},shape,t+length+.0625);
                            if(n<64)continue;
                            var step=m.Latest.Value.Shift.Value;
                            if(step.Timing.Value.Prior!=3*n+pos-3)throw new Exception("Missed duration event");
                            all.Note(step);
                            if(pos==2){
                                ends.Note(step);
                                if(n==64)first.Note(step);
                            }
                            if(step.Duration.HasValue)saved+=step.Timing.Value.Error-step.Duration.Value.Error;
                        }
                    }
                    if(saved>1e-10)wins++;
                }
                all.Show(mode+" wins="+wins);ends.Show(mode+" ends");first.Show(mode+" first");
                bool ok=all.Count==9216&&ends.Count==3072&&first.Count==64;
                if(mode=="regular"||mode=="faster"||mode=="padded"||mode=="extra"||mode=="jitter")
                    ok&=all.WithLength<all.Baseline&&ends.WithLength<ends.Baseline&&wins>48;
                if(mode=="equal"||mode=="redundant")ok&=all.Supported==0&&all.Baseline==all.WithLength;
                if(mode=="partial"||mode=="partialShuffle")ok&=all.Baseline<all.Spectrum;
                if(mode=="partial")ok&=all.WithLength<all.Baseline&&wins>48;
                if(mode=="shuffle"||mode=="independent"||mode=="partialShuffle")ok&=Math.Abs(all.WithLength-all.Baseline)<.01*all.Count;
                if(mode=="switch")ok&=first.WithLength>first.Baseline;
                Check(ok,"Kesit süresi · "+mode+" · 64 dizide süre bilgisi eklenmeden önce ve sonra aynı 9.216 tahmin");
            }
        }
    }
}
