using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Only synthetic landing midpoints enter this replay. Hold each
        // depth until the next sample. Never extend a zero-tick interval.
        sealed class ConductionLanding {
            readonly SensitivitySummary sensitivity=new SensitivitySummary();
            readonly SensitivitySummary hold=new SensitivitySummary();
            readonly SensitivitySummary prior=new SensitivitySummary();
            readonly ExposureTotals exposure=new ExposureTotals();
            readonly double[][] samples=new double[401][];
            int start,stride,count,feet,timeOnly,more,less,same,any,common,spread;
            internal void Observe(double now,double[] depth){
                int ms=(int)Math.Round(now*1000);
                if(count==0)start=ms;
                if(count==1)stride=ms-start;
                if(count>0&&(stride<=0||start+stride*count!=ms))throw new Exception("Landing sample clock");
                if(samples[count]==null)samples[count]=new double[24];
                Array.Copy(depth,samples[count++],24);
            }
            internal void Add(PadOnset.Pair reference){
                Foot(0,reference.Left);Foot(12,reference.Right);
                // The last measured pose arrives exactly at the boundary.
                // Match two continuations of 50 ms, holding either that
                // pose or the preceding one to control for time alone.
                int end=(count-1)*stride;
                if(end!=400)throw new Exception("Different landing window");
                // Same readings. Only the time of receipt within the
                // recording step changes. Keep both observations to 450 ms.
                var early=new ExposureTrace(450,samples[0]);
                var timed=new ExposureTrace(450,samples[0]);
                for(int i=1;i<count;i++){
                    early.Observe(i*stride,samples[i]);
                    timed.Observe(i*stride+.75,samples[i]);
                }
                early.Finish();timed.Finish();
                exposure.Compare(early,timed);
                foreach(var run in new[]{sensitivity,prior,hold}){
                    int held=run==sensitivity?0:50;
                    int latest=run==prior?count-2:count-1;
                    var trial=new SensitivityTrial(end+held);
                    for(int pad=0;pad<24;pad++)
                        trial.Pad(pad/12,samples[0][pad],t=>samples[Math.Min(t/stride,latest)][pad],0);
                    run.Add(trial);
                }
                count=0;
            }
            void Foot(int first,PadOnset.Onset record){
                if(record.Ticks==0)return;
                int from=(int)Math.Round(record.ObservedAt*1000)-start;
                int until=(int)Math.Round(record.LoadedAt.Value*1000)-start;
                if(from<0||until-from!=record.Ticks||until>(count-1)*stride)
                    throw new Exception("Contact interval outside the sampled path");
                feet++;
                var threshold=new RelayThreshold(.25,false);
                var output=new int[9,until-from];
                var receivers=new PadConduction[9];
                for(int pad=first;pad<first+12;pad++){
                    var source=new StretchChannel(false,threshold);
                    double tissue=samples[0][pad],baseline=tissue;
                    for(int j=0;j<9;j++)receivers[j]=ConductionReceiver(j,false,threshold);
                    for(int t=0;t<until;t++){
                        PlantarAfferents.Deform(samples[t/stride][pad],ref tissue,ref baseline,true);
                        int mask;
                        source.Advance(12*(tissue-baseline),t+1,out mask);
                        int countDelta=0;double weightDelta=0;
                        for(int j=0;j<9;j++){
                            var step=receivers[j].Advance(mask);
                            int sign=j<3?-2:1;
                            countDelta+=sign*step.Arrivals;
                            weightDelta+=sign*step.Sum;
                            if(t>=from)output[j,t-from]+=step.RelayPulses;
                        }
                        if(countDelta!=0||!NearToe(weightDelta,0))throw new Exception("Input timing mismatch");
                    }
                }
                int pulses=0,earliest=0,total=0;
                bool shifted=false;
                for(int t=0;t<until-from;t++){
                    pulses+=output[0,t];
                    if(pulses>0&&earliest==0)earliest=1+t;
                    int delta=0;
                    for(int j=0;j<9;j++){
                        if(j<3)common+=2*output[j,t];else spread+=output[j,t];
                        delta+=(j<3?-2:1)*output[j,t];
                    }
                    if(delta!=0)shifted=true;
                    total+=delta;
                }
                if(pulses!=record.Relays||earliest!=record.FirstRelay)throw new Exception("Reference pad path");
                if(total>0)more++;else if(total<0)less++;else if(shifted)timeOnly++;else same++;
                if(pulses>0)any++;
            }
            internal void Report(int period){
                sensitivity.Report("İniş "+period+" ms",20);
                hold.Report("Son duruş "+period+" ms",20);
                prior.Report("Önceki duruş "+period+" ms",20);
                sensitivity.LandingReference(period,prior,hold);
                exposure.Report("İniş "+period+" ms + 0,75",20);
                exposure.LandingReference(period);
                Console.WriteLine("    Transit feet {0} ms · eligible {1} original pulses on {2} feet · common {3} spread {4} fewer {5} more {6} timing {7} same {8}",
                    period,feet,any,common,spread,less,more,timeOnly,same);
                bool expected=period==1?feet==40&&common==184&&spread==184&&timeOnly==11:
                    period==25?feet==40&&common==94&&spread==94&&timeOnly==7:
                    period==100&&feet==7&&common==6&&spread==5&&timeOnly==0;
                Check(period==stride&&count==0&&feet==more+less+timeOnly+same&&expected&&less==1&&more==(period==100?0:1),
                    period+" ms örneklemede yük gelmeden önceki iletim aynı temas aralığında ve aynı parmak girdileriyle karşılaştırıldı");
            }
        }
    }
}
