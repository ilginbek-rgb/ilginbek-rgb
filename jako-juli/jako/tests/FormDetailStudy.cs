using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class DetailPairs {
            internal int Total,Prior,Current,Plain,Full,Lost,Gained,Missing;
            internal void Note(ColourTrials trials,EyeEvidence.Sample known,EyeEvidence.Sample query){
                Total++;
                if(query==null){Missing++;return;}
                int before=trials.Test(WithoutDetail(known),WithoutDetail(query),true);
                int old=before+trials.PossibleBehind;
                int after=trials.Test(known,query,true);
                int now=after+trials.PossibleBehind;
                if(after>before||now>1||old>1||trials.Tentative!=0)throw new Exception("Detail comparison");
                Prior+=before;Current+=after;Plain+=old;Full+=now;
                if(old>now)Lost++;
                if(now>old)Gained++;
            }
            internal void Show(string name){
                Console.WriteLine("    Fine {0} n={1} direct={2}/{3} incl-gap={4}/{5} lost={6} gained={7} missing={8}",
                    name,Total,Prior,Current,Plain,Full,Lost,Gained,Missing);
            }
        }

        // Two simultaneous shapes. Count separation only when two
        // memories survived both visits. Probe each one at the new
        // resolution and verify which original it was nearest to.
        sealed class DetailChoice {
            readonly SpatialFrame[] frames;
            internal int Separate,Recovered,Switched;
            internal DetailChoice(DateTime at){
                frames=new[]{0,600,26000,26600,28000,29000}.Select(t=>{
                    var stamp=at.AddMilliseconds(t);
                    return new SpatialFrame(EyeSample(0),stamp){CameraAt=stamp,Evidence=new EyeEvidence()};
                }).ToArray();
            }
            internal void Run(EyeEvidence.Sample a,EyeEvidence.Sample b,EyeEvidence.Sample smallA,
                EyeEvidence.Sample smallB){
                var memory=new FormMemory();
                for(int i=0;i<4;i++){
                    var frame=frames[i];var list=frame.Evidence.Forms;list.Clear();
                    list.Add(i%2==0?a:b);list.Add(i%2==0?b:a);
                    memory.Observe(frame,100+(frame.At-frames[0].At).TotalSeconds);
                }
                if(memory.Patterns.Count!=2||memory.Patterns.Any(p=>p.Pattern.Visits!=2))return;
                Separate++;
                int correct=0;
                for(int i=4;i<6;i++){
                    var query=i==4?smallA:smallB;
                    var frame=frames[i];frame.Evidence.Forms.Clear();frame.Evidence.Forms.Add(query);
                    memory.Observe(frame,100+(frame.At-frames[0].At).TotalSeconds);
                    if(memory.Familiar!=1)continue;
                    var winner=memory.Patterns.OrderBy(p=>p.Signal.Distance(GapView(query))).First();
                    if(winner.Signal.Distance(GapView(i==4?a:b))<1e-10)correct++;
                    else Switched++;
                }
                if(memory.Patterns.Any(p=>p.Pattern.Visits!=2))throw new Exception("Probe changed memory");
                if(correct==2)Recovered++;
            }
        }

        // Test a second family with an internal opening. Vary scale,
        // angle and thickness. One query adds a fourth lobe, keeping
        // the same colours, base radius, thickness and phase.
        static void DetailStudy(DateTime at){
            var trials=new ColourTrials(at);var f=new SpatialFrame(EyeSample(0),at);
            var resized=new DetailPairs();var covered=new DetailPairs();
            var other=new DetailPairs();var hidden=new DetailPairs();
            var legacy=new DetailChoice(at);var fine=new DetailChoice(at);
            var rng=new Random(416783);const int n=512;
            for(int run=0;run<n;run++){
                double phase=rng.NextDouble()*2*Math.PI;
                double shift=rng.NextDouble()*2*Math.PI;
                double radius=.52+.08*rng.NextDouble();
                double width=.10+.10*rng.NextDouble();
                double depth=.08+.10*rng.NextDouble();
                double skew=rng.NextDouble()-.5;
                Func<int,int,bool,EyeEvidence.Sample> render=(side,lobes,strip)=>{
                    Array.Clear(f.Source,0,f.Source.Length);
                    for(int j=0;j<side;j++)for(int i=0;i<side;i++){
                        double x=(2*i+1.0)/side-1,y=(2*j+1.0)/side-1;
                        int k=(9+j)*SpatialFrame.W+23+i;
                        if(strip&&Math.Abs(x+skew*y)<.20){
                            f.Source[k]=1;f.Distance[k]=.4f;continue;
                        }
                        double a=Math.Atan2(y,x);
                        double centre=radius+depth*Math.Sin(lobes*a+phase)+.04*Math.Cos(2*a+shift);
                        if(Math.Abs(Math.Sqrt(x*x+y*y)-centre)>width)continue;
                        f.Source[k]=3;f.Distance[k]=.6f;
                        f.Bgr[4*k]=168;f.Bgr[4*k+1]=120;f.Bgr[4*k+2]=96;
                    }
                    return EyeEvidence.Read(f).Forms.SingleOrDefault();
                };
                var a3=render(33,3,false);
                var a4=render(33,4,false);var b3=render(23,3,false);var b4=render(23,4,false);
                resized.Note(trials,a3,b3);
                covered.Note(trials,a3,render(33,3,true));
                other.Note(trials,a3,a4);
                hidden.Note(trials,a3,render(33,4,true));
                legacy.Run(WithoutDetail(a3),WithoutDetail(a4),WithoutDetail(b3),WithoutDetail(b4));
                fine.Run(a3,a4,b3,b4);
            }
            resized.Show("scale");covered.Show("covered");other.Show("four");hidden.Show("covered-four");
            Console.WriteLine("    Fine choice separate={0}/{1} recovered={2}/{3} switched={4}/{5}",
                legacy.Separate,fine.Separate,legacy.Recovered,fine.Recovered,legacy.Switched,fine.Switched);
            Check(fine.Separate>legacy.Separate&&fine.Recovered>legacy.Recovered&&fine.Switched<=legacy.Switched,
                "İki şekil birlikte öğrenildiğinde daha çok çift yeni ölçekte ayrı ayrı eşleşiyor");
            Check(resized.Current>.95*n&&other.Current<other.Prior&&hidden.Current<=hidden.Prior,
                "Halka biçimlerinde boyut, örtü ve yeni çıkıntı ayrı karşılaştırılıyor");
        }
    }
}
