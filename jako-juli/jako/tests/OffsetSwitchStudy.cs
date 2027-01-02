using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        enum OffsetSwitch { Stable, Reversal, SingleCue, OneBlock, Independent }
        sealed class OffsetScore {
            internal double Pool,Established,Short,Revised,Share;
            internal int Count;
            internal void Add(OpposedLoad.Prediction p,double outcome){
                Count++;
                Pool+=Math.Pow(p.Baseline-outcome,2);
                Established+=Math.Pow(p.Adaptive-outcome,2);
                Short+=Math.Pow(p.Recent-outcome,2);
                Revised+=Math.Pow(p.Revised-outcome,2);
                Share+=p.RecentWeight;
            }
            internal void Show(string label){
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Switch {0} n={1} pool={2:F8} established={3:F8} short={4:F8} mix={5:F8} share={6:F6}",
                    label,Count,Pool/Count,Established/Count,Short/Count,Revised/Count,Share/Count));
            }
        }

        // Every block contains each cue once in a new random order.
        // Transfer to a new arrangement of the six drives in every arm.
        // All arms have the same opening states, noise and evidence clocks.
        static void OffsetSwitchStudy(){
            const int runs=48,train=1200,test=500;
            foreach(OffsetSwitch arm in Enum.GetValues(typeof(OffsetSwitch))){
                var total=new OffsetScore();var switched=new OffsetScore();var unchanged=new OffsetScore();
                var blocks=new OffsetScore[5];int wins=0;
                for(int i=0;i<blocks.Length;i++)blocks[i]=new OffsetScore();
                for(int run=0;run<runs;run++){
                    var rng=new Random(703103+run*461);
                    var observer=new OpposedLoad();var cues=new[]{0,1,2,3,4};
                    var x=new double[6];var y=new double[6];var individual=new OffsetScore();
                    for(int n=0;n<train+test;n++){
                        if(n%5==0)for(int j=4;j>0;j--){
                            int pick=rng.Next(j+1),temp=cues[j];cues[j]=cues[pick];cues[pick]=temp;
                        }
                        int cue=cues[n%5];
                        double high=.53+.39*rng.NextDouble();
                        double credit=.06+.16*rng.NextDouble();
                        for(int i=0;i<6;i++)x[i]=Math.Sqrt((n<train?i<3:i%2==0)?high:1-high);
                        observer.Open(cue,x);
                        var frozen=observer.Pending;
                        int noise=rng.Next(5);
                        bool flip=n>=train&&(arm==OffsetSwitch.Reversal||arm==OffsetSwitch.SingleCue&&cue==0||
                            arm==OffsetSwitch.OneBlock&&n<train+5);
                        int level=arm==OffsetSwitch.Independent?noise:flip?4-cue:cue;
                        double fraction=.15+.10*level+.12*(rng.NextDouble()-.5);
                        for(int i=0;i<6;i++){
                            double v=high*(1-fraction);
                            y[i]=Math.Sqrt((n<train?i<3:i%2==0)?v:1-v);
                        }
                        var shift=OpposedLoad.Measure(x,y).Value;
                        if(!NearToe(shift.Down,shift.Up)||!NearToe(shift.Offset,3*high*fraction))
                            throw new Exception("Unmatched drive transfer");
                        if(n>=train&&frozen.HasValue&&frozen.Value.Comparable){
                            var p=frozen.Value;
                            total.Add(p,shift.Offset);individual.Add(p,shift.Offset);
                            blocks[(n-train)/100].Add(p,shift.Offset);
                            if(arm==OffsetSwitch.SingleCue)(cue==0?switched:unchanged).Add(p,shift.Offset);
                        }
                        observer.Observe(cue,3*n+2,0,credit,shift);
                    }
                    if(individual.Revised<individual.Established)wins++;
                }
                total.Show(arm+" wins="+wins);
                if(arm==OffsetSwitch.SingleCue){
                    switched.Show("one changed");unchanged.Show("others");
                }
                if(arm==OffsetSwitch.Reversal)for(int k=0;k<5;k++)blocks[k].Show("after "+k);
                bool ok=arm==OffsetSwitch.Reversal?total.Revised<total.Established&&wins>runs/2:
                    arm==OffsetSwitch.SingleCue?switched.Revised<switched.Established&&unchanged.Revised<1.05*unchanged.Established:
                    total.Revised<=1.05*total.Established;
                Check(total.Count==runs*test&&ok,arm+" · Beş ipucu, değişken kanıt ve yeni beden düzeninde 24.000 eşlenmiş tahmin");
            }
        }
    }
}
