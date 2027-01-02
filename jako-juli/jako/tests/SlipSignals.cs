using System;
using Collision=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class SlipReadout {
            internal double Input,Heat,Water,Units;
            internal readonly int[] Normal=new int[5],Shear=new int[5];
            internal int? First;
            internal int Total;
        }

        // Two separate banks in an isolated pad model. The second bank
        // is a comparison using shear magnitude in pressure units. No
        // assumption that the animal has this particular receptor.
        static SlipReadout SlipRead(Collision impact,double entryMs){
            var pads=new PlantarAfferents(true);
            var all=BreathingFeet(pads,40,true);
            var load=new double[PlantarAfferents.Pads];var bin=new[]{load};
            pads.Observe(0,load);
            const int ticks=PlantarAfferents.WindowMs;
            const double at=ticks*.001;
            for(int t=0;t<ticks;t++){
                double begin=(t-32-entryMs)*.001;
                SetDigitLoad(load,0,0,impact.Normal.SampleLoad(begin,begin+.001)/40);
                SetDigitLoad(load,0,1,Math.Abs(impact.SampleShear(begin,begin+.001))/40);
                if(!pads.ObserveBins(pads.Generation,t,1,bin))throw new Exception("Invalid oblique load");
            }
            var end=all.Read(at);
            CountPadEvents(pads,end,ticks);
            var tail=all.Outstanding(at,2).Value;
            var result=new SlipReadout{
                Units=PadUnits(end.Signals),Input=end.Body.MetabolicJ.Value+tail.InputJ,
                Heat=end.Body.StoredJ.Value+tail.HeatJ,Water=end.Body.WaterChangeMg.Value+tail.WaterMg
            };
            for(int ch=0;ch<5;ch++){
                var a=pads.DigitAt(at,0,0,ch).Value;
                var b=pads.DigitAt(at,0,1,ch).Value;
                result.Normal[ch]=a.Pulses;result.Shear[ch]=b.Pulses;
                if(b.FirstMs.HasValue&&(!result.First.HasValue||b.FirstMs<result.First))result.First=b.FirstMs;
                result.Total+=b.Pulses;
            }
            if(end.Signals.Relays!=result.Total+SlipSum(result.Normal))
                throw new Exception("Unexpected relay outside the two banks");
            return result;
        }
        static int SlipSum(int[] counts){
            int sum=0;foreach(int count in counts)sum+=count;
            return sum;
        }
        static bool SlipEqual(int[] a,int[] b){
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }

        static void SlipSignals(){
            int groups=0,opposite=0,similar=0,switched=0,changed=0,overlap=0,tied=0,afterRelease=0;
            var stopped=new int[3];var late=new int[3];var silent=new int[3];
            var mm=new double[3];var cost=new double[3];var pulses=new int[3];
            double[] mu={.2,.4,.6};
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})foreach(double e in new[]{.25,.5,1.0}){
                var forecast=new bool[3];var expected=new SlipReadout[3];
                foreach(int change in new[]{0,-400,400}){
                    var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                    double closing=entry[1]*.001;
                    var normal=SlipRead(new Collision(closing,-.15,1,e,.01025,.13,-.05,0,.25,2),entry[0]);
                    if(normal.Total!=0||normal.First.HasValue)throw new Exception("Relay without shear");
                    SlipReadout weak=null;bool weakStop=false;
                    for(int i=0;i<mu.Length;i++){
                        var m=new Collision(closing,-.15,1,e,.01025,.13,-.05,mu[i],.25,2);
                        var read=SlipRead(m,entry[0]);
                        if(!SlipEqual(normal.Normal,read.Normal))throw new Exception("Shear contaminated pressure");
                        double input=(read.Units-normal.Units)*ReserveUnit/.75;
                        if(input<0||!NearToe(read.Input-normal.Input,input)||
                            !NearToe(read.Heat-normal.Heat,input*.625)||!NearToe(read.Water-normal.Water,-input*.0625))
                            throw new Exception("Shear bank budget or respiratory tail");
                        bool stop=m.Stop.HasValue;
                        if(stop)stopped[i]++;
                        if(!read.First.HasValue)silent[i]++;
                        else{
                            double time=(read.First.Value-32-entry[0])*.001;
                            if(time>=(m.Stop??m.Normal.Duration))late[i]++;
                            if(time>=m.Normal.Duration)afterRelease++;
                        }
                        mm[i]+=1000*m.At(m.Normal.Duration).SlipM;
                        cost[i]+=input;pulses[i]+=read.Total;
                        if(change==0){forecast[i]=stop;expected[i]=read;}
                        else{
                            if(forecast[i]!=stop)switched++;
                            if(!SlipEqual(read.Shear,expected[i].Shear)){
                                changed++;
                                if(forecast[i]!=stop)overlap++;
                            }
                        }
                        if(i==0){weak=read;weakStop=stop;}
                        if(i==2&&weakStop!=stop){
                            opposite++;
                            if(SlipEqual(weak.Shear,read.Shear)){
                                similar++;
                                if(weak.First==read.First)tied++;
                            }
                        }
                    }
                    groups++;
                }
            }
            Console.WriteLine("    Slip groups {0} · opposite {1} equal counts {2} · changes stop {3} relay {4}",
                groups,opposite,similar,switched,changed);
            Console.WriteLine("    Slip tied tick {0} · changed together {1} · after release {2}",tied,overlap,afterRelease);
            for(int i=0;i<3;i++)Console.WriteLine("    mu {0} · stop {1} mm {2:F6} · silent {3} late {4} pulses {5} cost {6:F9}",
                mu[i],stopped[i],mm[i]/groups,silent[i],late[i],pulses[i],cost[i]/groups);
            Check(groups==306&&opposite==294&&stopped[0]==6&&stopped[1]==220&&stopped[2]==300&&
                Math.Abs(mm[0]/groups-1.48189249)<1e-7&&Math.Abs(mm[1]/groups-1.01416769)<1e-7&&
                Math.Abs(mm[2]/groups-.79796850)<1e-7,
                "Aynı dik yük altında 306 karşılaştırmanın 294’ünde kaymanın durup durmadığı yüzeye bağlı");
            Check(similar==34&&tied==0&&SlipSum(pulses)==622&&SlipSum(late)==622&&SlipSum(silent)==296&&
                afterRelease==514&&switched==2&&changed==2&&overlap==0&&cost[0]>0&&cost[1]>0&&cost[2]>0,
                "Kayma sinyali 34 eşit toplamda farklı zamanda geliyor. Gecikmiş ısı ve su hesabı her izde kapanıyor");
        }
    }
}
