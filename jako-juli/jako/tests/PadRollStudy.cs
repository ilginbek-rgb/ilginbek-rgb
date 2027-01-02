using System;
using System.Globalization;
using Ramp=Tunek.PlantarAfferents.PressureFall;
using Plan=Tunek.PlantarAfferents.PadRelease;
using Series=Tunek.HeatWaterBalance.FootSeries;
using Report=Tunek.HeatWaterBalance.QuietTransmission;

namespace Tunek
{
    public static partial class Checks
    {
        // Only the two outer pads on one digit differ. Pressure summed
        // over that digit agrees at every tick. Each pad also has the same
        // integral and sum of sampled levels in either continuation.
        static Plan RollPlan(int first,int span,bool swap){
            var ramps=new Ramp[24];
            var a=new Ramp(0,span);var b=new Ramp(span/4,span/2);
            for(int i=0;i<24;i++)ramps[i]=a;
            ramps[first+(swap?0:2)]=b;
            var schedule=Plan.From(ramps);
            Array.Clear(ramps,0,24);
            double area=0;
            for(int t=1;t<=span;t++){
                double x=schedule.Fraction(first,t),y=schedule.Fraction(first+2,t);
                if(!NearToe(x+y,a.Fraction(t)+b.Fraction(t)))throw new Exception("Unmatched digit");
                area+=x-y;
            }
            if(!NearToe(area,0)||schedule.EndMs!=span)throw new Exception("Unmatched pad integral");
            return schedule;
        }

        // Three cycles and the same four entry paths as the grip study.
        // Shift pressure between two pads on the more loaded foot over
        // one complete sine cycle. All three pads finish at the same level.
        static Series RollHistory(bool slow,bool reverse,int width,double contrast,out PlantarAfferents pads){
            pads=new PlantarAfferents();
            var m=FallSeries(pads,FootTransmission.ActivityRecovery,true);
            var x=new double[24];int first=reverse?12:0;
            double sum=0;
            for(int t=0;t<=3250;t++){
                double share=.5+BranchShift(t,slow,reverse);
                for(int i=0;i<24;i++)x[i]=i<12?share:1-share;
                int age=3250-t;
                if(age<width){
                    double delta=contrast*Math.Sin(2*Math.PI*age/width);
                    x[first]+=delta;x[first+2]-=delta;sum+=delta;
                }
                pads.Observe(t*.001,x);
                if(t>0&&t%250==0)m.Read(t*.001);
            }
            if(!NearToe(sum,0)||x[first]!=x[first+2])throw new Exception("Unmatched history");
            return m;
        }
        static double RollEnergy(Report r){
            var a=r.Additional;
            double draw=.001*(a.Emissions+a.Arrivals+a.ReleaseWeight)+.0005*a.Relays;
            if(!NearToe(draw,r.DrawJ))throw new Exception("Signal bill");
            return draw/.75;
        }

        // Keep the 24 endpoint pressures fixed. Compare two possible
        // releases after the same wait. Neither projection changes the
        // state that supplies the next, longer hold.
        sealed class RollHold {
            readonly int[] Wait={0,16,32,64,128,256,512,1024,1025};
            int reversal,conduction;
            readonly int[] count=new int[9],marked=new int[9],onlyWeight=new int[9],fired=new int[9];
            readonly double[] total=new double[9],maxSkin=new double[9],maxReference=new double[9];
            internal void Run(Series m,PlantarAfferents p,int first,double share,bool symmetric){
                var x=new double[24];
                for(int j=0;j<24;j++)x[j]=j<12?share:1-share;
                int age=0;
                var previous=new double[4];
                for(int i=0;i<Wait.Length;i++){
                    while(age<Wait[i]){
                        double stamp=(3250+(++age))*.001;
                        p.Observe(stamp,x);
                        if(age%125==0)m.Read(stamp);
                    }
                    double now=(3250+age)*.001;
                    var cut=m.Read(now);
                    maxSkin[i]=Math.Max(maxSkin[i],Math.Abs(p.Strain(first)-p.Strain(first+2)));
                    maxReference[i]=Math.Max(maxReference[i],Math.Abs(p.Reference(first)-p.Reference(first+2)));
                    if(age==1024&&!symmetric){
                        double contrast=0;
                        foreach(int c in new[]{0,PlantarAfferents.Sensitive,PlantarAfferents.Resistant})
                            contrast=Math.Max(contrast,Math.Abs(p.Transmission(first,c)-p.Transmission(first+2,c)));
                        if(contrast>1e-6)conduction++;
                    }
                    int k=0;
                    for(int span=8;span<=64;span*=2,k++){
                        var a=m.IfPressureFalls(now,2,RollPlan(first,span,false)).Value;
                        var b=m.IfPressureFalls(now,2,RollPlan(first,span,true)).Value;
                        var u=a.Additional;var v=b.Additional;
                        double signed=1000*(RollEnergy(b)-RollEnergy(a)),diff=Math.Abs(signed);
                        if(age==1025&&diff>=.01&&Math.Abs(previous[k])>=.01&&previous[k]*signed<0)reversal++;
                        previous[k]=signed;
                        if(symmetric){
                            if(diff>1e-8||!SameFallTotals(u,v))throw new Exception("Hold broke symmetry");
                            continue;
                        }
                        count[i]++;total[i]+=diff;
                        if(u.Emissions!=v.Emissions)fired[i]++;
                        if(diff>=.01){
                            marked[i]++;
                            if(u.Emissions==v.Emissions&&u.Arrivals==v.Arrivals&&u.Relays==v.Relays)onlyWeight[i]++;
                        }
                    }
                    if(cut!=m.Read(now)||p.ElapsedMs!=3250+age)throw new Exception("Hold clock changed");
                }
            }
            internal void Show(){
                for(int i=0;i<Wait.Length;i++){
                    Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "    Pad hold {0} n={1} marked={2} onlyWeight={3} emitted={4} mean={5:F8} skin={6:E5} reference={7:E5}",
                        Wait[i],count[i],marked[i],onlyWeight[i],fired[i],total[i]/count[i],maxSkin[i],maxReference[i]));
                    if(count[i]!=144)throw new Exception("Hold coverage");
                }
                Console.WriteLine("    Pad phase differing conductance={0}/36 one tick reversals={1}/144",conduction,reversal);
                Check(marked[0]==120&&onlyWeight[0]==52&&marked[7]==83&&reversal==30&&
                    conduction==32&&maxSkin[7]<1e-10&&maxReference[7]<1e-7,"Sabit yükte iki dış temas noktasındaki doku ve yavaş uyum düzeyleri birbirine yaklaşıyor");
            }
        }

        // Largest absolute input difference with identical spike counts
        // in the original grid. How much is still awaiting replenishment?
        static void PadRollTime(){
            PlantarAfferents p;
            var m=RollHistory(false,true,24,.16,out p);
            var first=RollPlan(12,64,false);var second=RollPlan(12,64,true);
            var a=m.IfPressureFalls(3.25,2,first).Value;var b=m.IfPressureFalls(3.25,2,second).Value;
            if(a.Additional.Emissions!=b.Additional.Emissions||a.Additional.Arrivals!=b.Additional.Arrivals||
                a.Additional.Relays!=b.Additional.Relays)throw new Exception("Unmatched spike counts");
            double expected=RollEnergy(b)-RollEnergy(a);
            double diff=(b.Additional.ReleaseWeight-a.Additional.ReleaseWeight)*.001/.75;
            if(!NearToe(expected,diff))throw new Exception("Different release cost");
            // Find the last scheduled recharge from opening debt after
            // all firing stops. This example has no transfer between feet.
            int through=Math.Max(a.CheckedMs,b.CheckedMs);
            Func<Plan,int> full=schedule=>{
                var read=m.ProjectPadRelease(3.25,through,schedule);
                return through+(int)Math.Ceiling(Math.Max(read.LeftDebtJ,read.RightDebtJ)/.00075);
            };
            int settled=Math.Max(full(first),full(second));
            foreach(int t in new[]{64,through,settled,settled+1200}){
                var x=m.ProjectPadRelease(3.25,t,first);var y=m.ProjectPadRelease(3.25,t,second);
                double extra=y.Body.MetabolicJ.Value-x.Body.MetabolicJ.Value;
                double heat=y.Body.StoredJ.Value-x.Body.StoredJ.Value;
                double water=y.Body.WaterChangeMg.Value-x.Body.WaterChangeMg.Value;
                double debt=y.Body.UnreplenishedJ-x.Body.UnreplenishedJ;
                double pending=y.PendingBreathMg-x.PendingBreathMg;
                if(t>=Math.Max(a.CheckedMs,b.CheckedMs)&&
                    (!NearToe(extra+debt/.75,expected)||!NearToe(.625*extra+debt+2*pending,heat)||
                     !NearToe(-.0625*extra+pending,water)))throw new Exception("Timing imbalance");
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Pad time {0} input={1:F7} heat={2:F7} water={3:F7} debt={4:F7} pending={5:F7} full={6}/{7}",
                    t,extra*1000,heat*1000,water*1000,debt*1000,pending*1000,x.FullAgainMs,y.FullAgainMs));
                if(t==settled&&!(water>0&&pending>water))
                    throw new Exception("Missing transient water gain");
                if(t==settled+1200)Check(water<0&&x.FullAgainMs.HasValue&&y.FullAgainMs.HasValue&&
                    Math.Max(x.FullAgainMs.Value,y.FullAgainMs.Value)==3250+settled&&
                    NearToe(extra,expected)&&NearToe(heat,.625*expected)&&NearToe(water,-.0625*expected),
                    "Aynı sayıda sinyal, farklı salım · zaman içinde ödenen enerji ve gecikmeli buharlaşma son hesapla uyuşuyor");
            }
        }

        static void PadRollStudy(){
            var hold=new RollHold();
            int cases=0,more=0,less=0,ties=0,delayed=0,emissions=0,relays=0,release=0;
            int[] changed=new int[4],direction=new int[4],sameCount=new int[4];
            double max=0;
            foreach(bool slow in new[]{true,false})foreach(bool reverse in new[]{false,true})
            foreach(int width in new[]{12,24,48})foreach(double strength in new[]{0,.08,.16,.24}){
                PlantarAfferents p;
                var m=RollHistory(slow,reverse,width,strength,out p);
                var cut=m.Read(3.25);
                int first=reverse?12:0;
                for(int k=0;k<4;k++){
                    int span=8<<k;
                    var a=RollPlan(first,span,false);var b=RollPlan(first,span,true);
                    var x=m.IfPressureFalls(3.25,2,a).Value;var y=m.IfPressureFalls(3.25,2,b).Value;
                    double diff=1000*(RollEnergy(y)-RollEnergy(x));
                    if(!NearToe(y.Remaining.InputJ-x.Remaining.InputJ,.001*diff)||
                        !NearToe(y.Remaining.HeatJ-x.Remaining.HeatJ,.000625*diff)||
                        !NearToe(y.Remaining.WaterMg-x.Remaining.WaterMg,-.0000625*diff))
                        throw new Exception("Energy, heat or water did not close");
                    if(strength==0){
                        if(!SameFallTotals(x.Additional,y.Additional)||Math.Abs(diff)>1e-8)
                            throw new Exception("Symmetric pads differed");
                        continue;
                    }
                    cases++;
                    var one=x.Additional;var two=y.Additional;
                    bool fired=one.Emissions!=two.Emissions,spike=one.Relays!=two.Relays;
                    if(two.Arrivals-one.Arrivals!=two.Emissions-one.Emissions)
                        throw new Exception("Different opening queues");
                    if(fired)emissions++;
                    if(spike)relays++;
                    if(!NearToe(one.ReleaseWeight,two.ReleaseWeight))release++;
                    if(!SameFallTotals(x.AfterBoth,y.AfterBoth))delayed++;
                    if(Math.Abs(diff)>1e-8){
                        changed[k]++;
                        if(diff>0){more++;direction[k]++;}else less++;
                        max=Math.Max(max,Math.Abs(diff));
                        if(!fired&&!spike)sameCount[k]++;
                    }else ties++;
                    Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "    Pad pair slow={0} reverse={1} width={2} strength={3} span={4} d={5:F8} "+
                        "n={6}/{7} relay={8}/{9} release={10:F7}/{11:F7} tail={12}/{13}",
                        slow,reverse,width,strength,span,diff,one.Emissions,two.Emissions,one.Relays,two.Relays,
                        one.ReleaseWeight,two.ReleaseWeight,x.AfterBoth.Emissions,y.AfterBoth.Emissions));
                }
                if(m.Read(3.25)!=cut||p.ElapsedMs!=3250)throw new Exception("Roll entered history");
                hold.Run(m,p,first,.5+BranchShift(3250,slow,reverse),strength==0);
            }
            hold.Show();
            PadRollTime();
            for(int k=0;k<4;k++)Console.WriteLine("    Pad span {0} changes={1} positive={2} onlyWeights={3}",
                8<<k,changed[k],direction[k],sameCount[k]);
            Console.WriteLine("    Pad cases {0} more={1} less={2} ties={3} after={4} emit={5} relay={6} release={7} max={8}",
                cases,more,less,ties,delayed,emissions,relays,release,max);
            Check(cases==144&&more==70&&less==68&&ties==6&&emissions==56&&relays==40&&delayed==130,
                "Aynı parmak yükü ve aynı basınç toplamı · 144 karşılaştırma ve 48 simetrik kontrol");
        }
    }
}
