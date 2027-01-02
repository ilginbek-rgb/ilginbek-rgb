using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Traffic=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        static Shear ReplayWave(Impact m,double start,bool rate,bool detailed,int repeat=0){
            if(repeat>0&&repeat-1<m.Normal.Duration*1000)
                throw new ArgumentOutOfRangeException("repeat");
            var trace=new Shear(rate,24,true);
            var wave=new Shear.Wave(m,40);
            for(int t=0;t<250;t++){
                double begin=(t-start)*.001;
                // Two disjoint copies of a load on the same tissue.
                // Keep the entire unloaded interval and the terminal state.
                if(repeat>0&&t>=start+repeat-1)begin-=repeat*.001;
                if(detailed)trace.Observe(wave,begin);
                else trace.Observe(m.SampleShear(begin,begin+.001)/40);
            }
            return trace;
        }
        static bool WaveRelayDiff(Shear a,Shear b){
            for(int t=1;t<=a.Ticks;t++)if(a.Read(t,true).RelayPulses!=b.Read(t,true).RelayPulses||
                a.Read(t,false).RelayPulses!=b.Read(t,false).RelayPulses)return true;
            return false;
        }
        static bool WaveEarly(Shear a,Impact m,double start){
            for(int t=1;t<=a.Ticks;t++)if(a.Read(t,true).RelayPulses!=0)
                return (t-start)*.001<(m.Stop??m.Normal.Duration);
            return false;
        }
        static void WaveSpeed(bool rate){
            int compared=0,changed=0,speedOnly=0,clockOnly=0,joint=0,neither=0,stop=0,detected=0;
            int samples=0,different=0,early=0,oldEarly=0,gained=0,lost=0,first=0,reverse=0;
            int any=0,all=0,backEarly=0,backAfter=0,heldBack=0,heldFirst=0,reverseTraces=0,onlyBack=0;
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})
            foreach(double e in new[]{.25,.5,1.0})foreach(double mu in new[]{.2,.4,.6}){
                Shear original=null;Impact reference=null;double clock=0;
                foreach(int change in new[]{0,-400,400}){
                    var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                    var m=new Impact(entry[1]*.001,-.15,1,e,.01025,.13,-.05,mu,.25,2);
                    double start=32+entry[0];
                    var trace=ReplayWave(m,start,rate,true);
                    var held=ReplayWave(m,start,rate,false);
                    bool changedWave=WaveRelayDiff(trace,held);
                    if(changedWave)different++;
                    bool a=WaveEarly(trace,m,start),b=WaveEarly(held,m,start);
                    if(a)early++;if(b)oldEarly++;
                    if(a&&!b)gained++;if(b&&!a)lost++;
                    bool back=false,sameForward=true;
                    for(int t=1;t<=trace.Ticks;t++){
                        first+=trace.Read(t,true).RelayPulses;
                        heldFirst+=held.Read(t,true).RelayPulses;heldBack+=held.Read(t,false).RelayPulses;
                        if(trace.Read(t,true).RelayPulses!=held.Read(t,true).RelayPulses)sameForward=false;
                        if(trace.Read(t,false).RelayPulses==0)continue;
                        back=true;reverse++;
                        double elapsed=(t-start)*.001;
                        if(elapsed<(m.Stop??m.Normal.Duration))backEarly++;
                        if(elapsed>=m.Normal.Duration)backAfter++;
                    }
                    if(back)reverseTraces++;
                    if(sameForward&&changedWave)onlyBack++;
                    if(rate){
                        int phases=a?1:0;
                        for(int i=1;i<8;i++){
                            double shifted=start+i/8.0;
                            if(WaveEarly(ReplayWave(m,shifted,rate,true),m,shifted))phases++;
                        }
                        if(phases>0)any++;if(phases==8)all++;
                    }
                    samples++;
                    if(change==0){original=trace;reference=m;clock=start;continue;}
                    // Counterfactual traces hold either onset or entry speed
                    // fixed. Only the two actual trajectories label stops.
                    bool diff=WaveRelayDiff(original,trace);
                    bool bySpeed=WaveRelayDiff(original,ReplayWave(m,clock,rate,true));
                    bool byClock=WaveRelayDiff(original,ReplayWave(reference,start,rate,true));
                    if(diff){
                        changed++;
                        if(bySpeed&&byClock)joint++;
                        else if(bySpeed)speedOnly++;
                        else if(byClock)clockOnly++;
                        else neither++;
                    }
                    if(m.Stop.HasValue!=reference.Stop.HasValue){stop++;if(diff)detected++;}
                    compared++;
                }
            }
            Console.WriteLine("    Wave {0} n {1} relay changes {2} plus {3} reverse {4} early {5} vs {6} gained {7} lost {8} any {9} all {10}",
                rate,samples,different,first,reverse,early,oldEarly,gained,lost,any,all);
            Console.WriteLine("    Wave {0} comparisons {1} changed {2} speed {3} clock {4} both {5} neither {6} stop {7} different {8}",
                rate,compared,changed,speedOnly,clockOnly,joint,neither,stop,detected);
            Console.WriteLine("    Wave {0} old {1}/{2} reverse trials {3} early {4} at separation or later {5} only back differs {6}",
                rate,heldFirst,heldBack,reverseTraces,backEarly,backAfter,onlyBack);
            Check(samples==918&&different==(rate?157:9)&&first==(rate?674:622)&&reverse==(rate?162:0)&&
                heldFirst==(rate?673:622)&&heldBack==(rate?72:0)&&early==(rate?20:0)&&gained==0&&lost==0&&
                reverseTraces==reverse&&backEarly==0&&backAfter==reverse&&onlyBack==(rate?147:0)&&
                any==(rate?26:0)&&all==(rate?16:0),
                (rate?"Gerinim hızı":"Gerinim")+" · Sürekli yük ve ortalama yük farklı aktarım dizileri üretiyor, ilk ölçüm saatinde erken uyarı sayısı aynı");
            Check(compared==612&&changed==(rate?15:12)&&speedOnly==(rate?5:8)&&clockOnly==(rate?3:0)&&
                joint==(rate?7:0)&&neither==(rate?0:4)&&stop==2&&detected==0,
                (rate?"Gerinim hızı":"Gerinim")+" · Tahmin sonrası hız ve temas anı ayrı sınandı. Kaymanın durma sonucunun değiştiği iki çifti aktarım ayıramadı");
        }

        // Charge for individual emissions, arrivals, released amount
        // and relay events. Include outstanding refill and evaporation.
        static double WaveCost(Shear trace,HeatWaterBalance.FootBalance quiet,out double byEvents){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            var bill=trace.Balance(0,flux,.5,4,.5,ReserveUnit,ReserveUnit,.5*ReserveUnit,
                shearSupply,shearLag,ReserveUnit);
            var tail=HeatWaterBalance.OutstandingCost.From(bill.LeftDebtJ,bill.PendingBreathMg,
                shearSupply,shearLag,4,.5,2).Value;
            // Direct check from the emission times of the three terminals
            // in each direction, without using the release queue.
            double units=0,release=0;int pulses=0;
            for(int lane=0;lane<2;lane++){
                double deficit=0;int last=0;
                for(int t=1;t<=trace.Ticks;t++){
                    Traffic s=trace.Read(t,lane==0);
                    pulses+=s.RelayPulses;units+=s.Emitted+s.Arrivals+.5*s.RelayPulses;
                    if(s.Emitted==0)continue;
                    deficit*=Math.Exp(-(t-last)/80.0);
                    double value=3*(1-deficit);
                    if(t+3>trace.Ticks||!NearToe(trace.Read(t+3,lane==0).Sum,value))
                        throw new Exception("Release timing or depletion");
                    release+=value;deficit+=value/12;last=t;
                }
            }
            double input=(units+release)*ReserveUnit/.75;
            byEvents=PadUnits(bill.Signals)*ReserveUnit/.75;
            if(!NearToe(bill.Signals.ReleaseWeight,release)||pulses!=bill.Signals.Relays||
                !NearToe(bill.Body.MetabolicJ.Value+tail.InputJ-quiet.Body.MetabolicJ.Value,input)||
                !NearToe(bill.Body.StoredJ.Value+tail.HeatJ-quiet.Body.StoredJ.Value,.625*input)||
                !NearToe(bill.Body.WaterChangeMg.Value+tail.WaterMg-quiet.Body.WaterChangeMg.Value,-.0625*input))
                throw new Exception("Energy, heat or water cost of shear");
            return input;
        }
        static void WaveRepeats(){
            var idle=new Shear(true,24);
            for(int i=0;i<250;i++)idle.Observe(0);
            var quiet=ShearBudget(idle,0);
            foreach(int interval in new[]{32,64,128}){
                int n=0,relay=0,up=0,down=0,tie=0,hidden=0,less=0;double sum=0,held=0,saving=0;
                for(int speed=170;speed<=330;speed+=10)foreach(double e in new[]{.25,.5,1.0})
                foreach(double mu in new[]{.2,.4,.6})foreach(double shift in new[]{.125,.625}){
                    double start=32+shift;
                    var m=new Impact(speed*.001,-.15,1,e,.01025,.13,-.05,mu,.25,2);
                    var trace=ReplayWave(m,start,true,true,interval);
                    var flat=ReplayWave(m,start,true,false,interval);
                    double fixedA,fixedB;
                    double a=WaveCost(trace,quiet,out fixedA),b=WaveCost(flat,quiet,out fixedB);
                    if(WaveRelayDiff(trace,flat))relay++;
                    if(!NearToe(a,b)){
                        if(a>b)up++;else down++;
                        if(NearToe(fixedA,fixedB))hidden++;
                    }else tie++;
                    if(fixedA-a>1e-10)less++;
                    if(a>fixedA+1e-10)throw new Exception("Release exceeds number of arrivals");
                    sum+=a;held+=b;saving+=fixedA-a;n++;
                }
                Console.WriteLine("    Wave repeat {0} n {1} relay {2} up {3} down {4} tie {5} hidden {6} less {7} energy {8:F9} held {9:F9} saving {10:F9}",
                    interval,n,relay,up,down,tie,hidden,less,1000*sum/n,1000*held/n,1000*saving/n);
                Check(n==306&&up+down+tie==n&&up>0&&sum>held&&saving>0&&less>n/2&&
                    relay==(interval==32?131:interval==64?70:48)&&hidden==(interval==128?0:19),
                    interval+" ms · Art arda yüklerde uç başına salım, yenilenme, depolanan ısı ve su hesabı kapanıyor");
            }
        }
    }
}
