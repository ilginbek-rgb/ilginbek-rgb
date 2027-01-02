using System;
using System.Globalization;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Generated audio samples only. The segmenter includes lead
        // and tail windows, so the learner sees the measured clips, not
        // the intended pulse durations. No playback or device access.
        static double[] ClipTrain(int seed,bool shuffled,int packet,int batch){
            const int count=96,stride=28*Hearing.Samples,origin=4*Hearing.Samples;
            var input=new short[origin+count*3*stride];
            var rng=new Random(3416+seed);var times=new Random(76015+seed);
            int[] windows={4,12,7};
            for(int n=0;n<count;n++){
                int direction=rng.Next(2)==0?1:-1;
                int centre=(n<56?3:8)+rng.Next(3);
                int rotate=shuffled?times.Next(3):0;
                for(int pos=0;pos<3;pos++){
                    int band=centre+direction*(pos-1);
                    double hz=700*(Math.Pow(1+8000.0/700,(4*band+1.5)/47)-1);
                    int start=origin+(3*n+pos)*stride;
                    int size=Hearing.Samples*windows[(pos+rotate)%3];
                    for(int i=0;i<size;i++)
                        input[start+i]=(short)Math.Round(6000*Math.Sin(2*Math.PI*hz*i/Acoustics.Rate));
                }
            }
            // Score the same spectra against two hypothetical decoder
            // latencies, bracketing the shortest gap by one sample.
            var early=new CallTransition();var late=new CallTransition();
            var m=new CallTransition();var score=new LengthScore();int clips=0;
            double[] durations=new double[3];
            using(var ear=new Hearing()){
                FeedChunks(ear,input,packet,batch,1024,0,audio=>{
                    var code=PeerCall.Describe(audio,Acoustics.Encode(audio));
                    var clip=ear.DeviceTiming(audio.Length/(double)Acoustics.Rate);
                    double start,end;
                    if(!clip.TryClip(out start,out end)||code==null)throw new Exception("Unusable synthetic clip");
                    if(clips<3)durations[clips]=clip.Duration;
                    var exposure=new PeerListening{Start=start,At=end,DeviceTime=clip};
                    m.Observe(exposure,code,end+.4,()=>end+.4);
                    if(!shuffled&&seed==0){
                        early.Observe(exposure,code,end+.48-SampleTime,()=>end+.48-SampleTime);
                        late.Observe(exposure,code,end+.48+SampleTime,()=>end+.48+SampleTime);
                    }
                    if(clips>=56*3)score.Note(m.Latest.Value.Shift.Value);
                    clips++;
                });
            }
            if(clips!=count*3||m.Timed!=clips-3||score.Count!=120)throw new Exception("Broken synthetic chain");
            if(!shuffled&&seed==0){
                Console.WriteLine("    DURATION deadlines {0} → {1}, pairs {2} → {3}",
                    early.Timed,late.Timed,early.Pairs,late.Pairs);
                if(early.Timed!=m.Timed||late.Timed!=0||late.Pairs==0)
                    throw new Exception("Sequence crossed a late clip");
            }
            return new[]{score.Baseline,score.WithLength,(double)score.Supported,durations[0],durations[1],durations[2]};
        }
        static void ClipWaveCheck(){
            const int runs=8;
            foreach(bool random in new[]{false,true}){
                double a=0,b=0,support=0;int wins=0;
                for(int run=0;run<runs;run++){
                    var row=ClipTrain(run,random,640,1);
                    if(run==0){
                        var fragmented=ClipTrain(run,random,0,4);
                        if(row.Zip(fragmented,(u,v)=>Math.Abs(u-v)).Max()>1e-8)
                            throw new Exception("Packet boundaries changed the duration forecast");
                        Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                            "    DURATION clips {0:F6} {1:F6} {2:F6}",row[3],row[4],row[5]));
                    }
                    a+=row[0];b+=row[1];support+=row[2];if(row[1]<row[0])wins++;
                }
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    DURATION samples random={0} n={1} support={2} wins={3} base={4:F6} combined={5:F6}",
                    random,120*runs,support,wins,a/(120*runs),b/(120*runs)));
                Check(support>0&&(random?Math.Abs(a-b)<.02*120*runs:b<a&&wins>runs/2),
                    "Yapay dalga, kesitleme ve tayf kodlama · değişken paketler ve 640 örnekli paketler tutarlı · karışık "+random);
            }
        }
    }
}
