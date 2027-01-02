using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        static void RollStudy(){
            var idle=new Shear(true,24);
            for(int i=0;i<250;i++)idle.Observe(0);
            var quiet=ShearBudget(idle,0);
            int n=0,stops=0,freeStops=0,relay=0,extra=0,miss=0,compared=0,changed=0,switches=0,detected=0;
            int sameInput=0,sameBill=0,atRelease=0,edgeSwitch=0;
            double distance=0,shorter=0,arc=0,loss=0,rotLoss=0,signal=0,rotSignal=0;
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})
            foreach(double e in new[]{.25,.5,1.0})foreach(double mu in new[]{.2,.4,.6}){
                Shear original=null;bool stop=false,boundary=false;
                foreach(int change in new[]{0,-400,400}){
                    var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                    double start=32+entry[0],closing=entry[1]*.001;
                    var locked=new Impact(closing,-.15,1,e,.01025,.13,-.05,mu,.25,2);
                    var free=new Impact(closing,-.15,1,e,.01025,.13,-.05,mu,.25,2,2);
                    // Equal masses, solid cylinder. Double both the initial
                    // slip speed and its response to a unit impulse. Shear
                    // now ends at exactly the same time as on the locked axle.
                    var counter=new Impact(closing,-.15,1,e,.01025,.13,-.05,mu,.25,2,2,-.13);
                    var a=ReplayWave(locked,start,true,true);
                    var b=ReplayWave(free,start,true,true);
                    var c=ReplayWave(counter,start,true,true);
                    if(locked.Stop!=counter.Stop||locked.ShearAmplitude!=counter.ShearAmplitude)
                        throw new Exception("Controlled pair has different loading");
                    for(int t=1;t<=a.Ticks;t++){
                        SameShear(a.Read(t,true),c.Read(t,true));
                        SameShear(a.Read(t,false),c.Read(t,false));
                    }
                    var first=locked.At(.03);var second=free.At(.03);var third=counter.At(.03);
                    double fixedCost;
                    double left=WaveCost(a,quiet,out fixedCost),right=WaveCost(b,quiet,out fixedCost);
                    if(first.SlipM<=0||first.Loss.EnergyJ<=0||!NearToe(first.BodyMps,third.BodyMps)||
                        !NearToe(first.SupportMps,third.SupportMps)||!NearToe(2*first.SlipM,third.SlipM)||
                        !NearToe(2*first.Loss.EnergyJ,third.Loss.EnergyJ)||
                        !NearToe(2*first.Loss.HeatJ,third.Loss.HeatJ)||
                        !NearToe(2*first.Loss.CoolingEquivalentMg,third.Loss.CoolingEquivalentMg)||
                        !NearToe(first.SlipM,third.SlipM+third.RimTravelM)||
                        left!=WaveCost(c,quiet,out fixedCost))
                        throw new Exception("Matched neural trace, different mechanical dissipation");
                    bool diff=WaveRelayDiff(a,b);
                    if(diff)relay++;
                    if(locked.Stop.HasValue)stops++;
                    if(free.Stop.HasValue)freeStops++;
                    if(locked.Stop.HasValue&&!free.Stop.HasValue)throw new Exception("Lost stop");
                    if(!locked.Stop.HasValue&&free.Stop.HasValue){
                        if(free.Stop==free.Normal.Duration){
                            if(diff||first.ImpulsePerKg!=second.ImpulsePerKg)
                                throw new Exception("A stop at separation changed the load");
                            atRelease++;
                        }else if(second.ImpulsePerKg>=first.ImpulsePerKg)
                            throw new Exception("Early stop did not shorten the shear impulse");
                        extra++;
                        if(!diff){
                            miss++;
                            bool matching=true;
                            for(int t=1;t<=a.Ticks;t++)
                                if(a.Read(t,true).Emitted!=b.Read(t,true).Emitted||
                                    a.Read(t,false).Emitted!=b.Read(t,false).Emitted)matching=false;
                            if(matching)sameInput++;
                            if(NearToe(left,right))sameBill++;
                        }
                    }
                    distance+=first.SlipM;shorter+=second.SlipM;arc+=second.RimTravelM;
                    loss+=first.Loss.EnergyJ;rotLoss+=second.Loss.EnergyJ;signal+=left;rotSignal+=right;n++;
                    if(change==0){
                        original=b;stop=free.Stop.HasValue;boundary=free.Stop==free.Normal.Duration;
                        continue;
                    }
                    bool altered=WaveRelayDiff(original,b);
                    if(altered)changed++;
                    if(stop!=free.Stop.HasValue){
                        switches++;if(altered)detected++;
                        if(boundary||free.Stop==free.Normal.Duration)edgeSwitch++;
                    }
                    compared++;
                }
            }
            Console.WriteLine("    Roll n {0} stops {1}/{2} relay {3} extra {4} missed {5} speed pairs {6} changed {7} switches {8} detected {9}",
                n,stops,freeStops,relay,extra,miss,compared,changed,switches,detected);
            Console.WriteLine("    Roll mm {0:F8}/{1:F8} arc {2:F8} friction mJ/kg {3:F8}/{4:F8} signal {5:F8}/{6:F8}",
                1000*distance/n,1000*shorter/n,1000*arc/n,1000*loss/n,1000*rotLoss/n,1000*signal/n,1000*rotSignal/n);
            Console.WriteLine("    Roll missed at endings {0} same cost {1}",sameInput,sameBill);
            Console.WriteLine("    Roll extra stops at separation {0} switches at separation {1}",atRelease,edgeSwitch);
            Check(n==918&&signal>0&&loss>0,
                "918 çiftte ayak ve merkez hızları koşullar arasında eşleşti. Ters dönüşte kayma ve kayıp iki katına çıktı, sinir iletimi aynı kaldı");
            Check(stops==526&&freeStops==832&&extra==306&&miss==252&&sameInput==miss&&sameBill==miss&&
                atRelease==2&&edgeSwitch==2&&relay==221&&shorter<distance&&
                arc>0&&rotLoss<loss&&rotSignal<signal&&compared==612&&changed==9&&switches==2&&detected==0,
                "Başlangıçta durgun yüzeyin serbest dönüşü kaymayı kısaltıyor. Bazı duruş farkları aktarımda görünmüyor");
        }
    }
}
