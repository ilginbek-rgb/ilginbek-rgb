using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Traffic=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class ShearStudy {
            internal int Cases,Early,Late,Missing,Return,Wrong,Forward,Backward,Sent,Released;
            internal double Input,MaxLead;
            internal int FullTick,Stopped;
            internal int Changed,CountChanged,Both;
            internal void Show(string name){
                Console.WriteLine("    Shear {0} n {1} early {2} late {3} missing {4} reverse {5} wrong {6} after {7}",
                    name,Cases,Early,Late,Missing,Return,Wrong,Released);
                Console.WriteLine("    Shear {0} plus {1} minus {2} emit {3} mean {4:F9} stop {5} counts {6} both {7}",
                    name,Forward,Backward,Sent,Input/Cases,Changed,CountChanged,Both);
                Console.WriteLine("    Shear {0} ahead by 1ms {1} stopped {2} max lead {3:F6}",
                    name,FullTick,Stopped,MaxLead);
            }
        }
        static readonly HeatWaterBalance.SensoryReserve shearSupply=
            new HeatWaterBalance.SensoryReserve(4096*ReserveUnit,2000*ReserveUnit,.75);
        static readonly HeatWaterBalance.RespiratoryLag shearLag=new HeatWaterBalance.RespiratoryLag(.1875,40);
        static HeatWaterBalance.FootBalance ShearBudget(Shear trace,int side){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return trace.Balance(side,flux,.5,4,.5,ReserveUnit,2*ReserveUnit,.5*ReserveUnit,shearSupply,shearLag);
        }
        static void SameShear(Traffic a,Traffic b){
            if(a.Emitted!=b.Emitted||a.Arrivals!=b.Arrivals||a.RelayPulses!=b.RelayPulses||a.Sum!=b.Sum)
                throw new Exception("Shear direction or timing changed");
        }
        // Keep contact labels separate from the observer until all
        // samples have been delivered. Neither stop nor speed is sensed.
        static int ShearCase(ShearStudy study,Impact contact,double start,bool rate,int gain,
            HeatWaterBalance.FootBalance baseline){
            var trace=new Shear(rate,gain);var mirror=new Shear(rate,gain);
            for(int t=0;t<PlantarAfferents.WindowMs;t++){
                double begin=(t-start)*.001;
                double u=contact.SampleShear(begin,begin+.001)/40;
                trace.Observe(u);mirror.Observe(-u);
            }
            int first=0,reverse=0,plus=0,minus=0;
            var sum=new HeatWaterBalance.SignalTotals();
            for(int t=1;t<=trace.Ticks;t++){
                var a=trace.Read(t,true);var b=trace.Read(t,false);
                SameShear(a,mirror.Read(t,false));SameShear(b,mirror.Read(t,true));
                if(a.Arrivals!=(t<=3?0:trace.Read(t-3,true).Emitted)||
                    b.Arrivals!=(t<=3?0:trace.Read(t-3,false).Emitted))
                    throw new Exception("Shear queue crossed or advanced early");
                sum.Add(a);sum.Add(b);plus+=a.RelayPulses;minus+=b.RelayPulses;
                if(first==0&&a.RelayPulses>0)first=t;
                if(reverse==0&&b.RelayPulses>0)reverse=t;
            }
            var bgt=ShearBudget(trace,0);
            var tail=HeatWaterBalance.OutstandingCost.From(bgt.LeftDebtJ,bgt.PendingBreathMg,shearSupply,
                shearLag,4,.5,2).Value;
            double input=PadUnits(sum)*ReserveUnit/.75;
            if(sum.Emissions!=sum.Arrivals||sum.Emissions!=bgt.Signals.Emissions||sum.Arrivals!=bgt.Signals.Arrivals||
                sum.Relays!=bgt.Signals.Relays||bgt.RightMinimumJ!=0||
                !NearToe(bgt.Body.MetabolicJ.Value+tail.InputJ-baseline.Body.MetabolicJ.Value,input)||
                !NearToe(bgt.Body.StoredJ.Value+tail.HeatJ-baseline.Body.StoredJ.Value,.625*input)||
                !NearToe(bgt.Body.WaterChangeMg.Value+tail.WaterMg-baseline.Body.WaterChangeMg.Value,-.0625*input))
                throw new Exception("Shear activity, refill or delayed evaporation");
            double lead=1000*(contact.Stop??contact.Normal.Duration)-(first-start);
            if(first==0)study.Missing++;
            else if(lead>0){
                study.Early++;
                if(lead>=1)study.FullTick++;
                if(contact.Stop.HasValue)study.Stopped++;
                study.MaxLead=Math.Max(study.MaxLead,lead);
            }
            else study.Late++;
            if(first!=0&&(first-start)*.001>=contact.Normal.Duration)study.Released++;
            if(reverse>0)study.Return++;
            if(reverse>0&&(first==0||first>=reverse))study.Wrong++;
            study.Input+=input;study.Sent+=(int)sum.Emissions;
            study.Forward+=plus;study.Backward+=minus;study.Cases++;
            return plus;
        }
        static void ShearSignals(){
            var empty=new Shear(false,24);
            for(int t=0;t<PlantarAfferents.WindowMs;t++)empty.Observe(0);
            var baseline=ShearBudget(empty,0);
            int tested=0;
            foreach(int gain in new[]{6,12,24})foreach(bool rate in new[]{false,true}){
                var study=new ShearStudy();
                for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})
                foreach(double e in new[]{.25,.5,1.0})foreach(double mu in new[]{.2,.4,.6}){
                    int expected=0;bool stop=false;
                    foreach(int change in new[]{0,-400,400}){
                        var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                        var impact=new Impact(entry[1]*.001,-.15,1,e,.01025,.13,-.05,mu,.25,2);
                        int count=ShearCase(study,impact,32+entry[0],rate,gain,baseline);
                        if(change==0){expected=count;stop=impact.Stop.HasValue;}
                        else{
                            if(stop!=impact.Stop.HasValue)study.Changed++;
                            if(expected!=count)study.CountChanged++;
                            if(stop!=impact.Stop.HasValue&&expected!=count)study.Both++;
                        }
                    }
                }
                study.Show((rate?"rate ":"level ")+gain);
                tested+=study.Cases;
                int ahead=rate&&gain==24?20:0;
                int pulses=gain==24?(rate?673:622):rate&&gain==12?186:0;
                int returns=rate&&gain==24?72:0;
                int changed=gain==24?(rate?5:2):rate&&gain==12?6:0;
                if(study.Cases!=918||study.Early!=ahead||study.Late!=pulses-ahead||study.Missing!=918-pulses||
                    study.Forward!=pulses||study.Backward!=returns||study.Return!=returns||
                    study.Sent!=3*(pulses+returns)||study.Wrong!=0||study.Changed!=2||study.CountChanged!=changed||study.Both!=0)
                    throw new Exception("Directional shear responses or post-forecast changes");
                if(ahead>0&&(study.FullTick!=12||study.Stopped!=2||Math.Abs(study.MaxLead-1.510954)>1e-6))
                    throw new Exception("Early relay time");
            }
            Check(tested==6*918,"918 temasta iki yön, üç kazanç ve iki duyu hesabının sinyal, ısı ve su dengesi doğrulandı");
        }

        // Change only the offset of contact relative to the sampling clock.
        // All trials use the same forces, gain and fixed transmission delay.
        static void ShearPhase(){
            int all=0,any=0;
            var early=new int[8];
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})
            foreach(double restitution in new[]{.25,.5,1.0})foreach(double mu in new[]{.2,.4,.6})
            foreach(int change in new[]{0,-400,400}){
                var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                var contact=new Impact(entry[1]*.001,-.15,1,restitution,.01025,.13,-.05,mu,.25,2);
                int hits=0;
                for(int phase=0;phase<8;phase++){
                    double start=32+entry[0]+phase/8.0;
                    var trace=new Shear(true,24);
                    for(int t=0;t<250;t++){
                        double begin=(t-start)*.001;
                        trace.Observe(contact.SampleShear(begin,begin+.001)/40);
                        if(trace.Read(t+1,true).RelayPulses==0)continue;
                        if((t+1-start)*.001<(contact.Stop??contact.Normal.Duration)){
                            hits++;early[phase]++;
                        }
                        break;
                    }
                }
                if(hits!=0)any++;
                if(hits==8)all++;
            }
            Console.WriteLine("    Shear phase {0} any {1} all {2}",string.Join(",",early),any,all);
            Check(all==15&&any==26&&SlipEqual(early,new[]{20,23,25,23,21,24,24,24}),
                "Ölçüm saati sekiz farklı konumdayken 918 temastan 15’inde ilk aktarım her seferinde kayma bitmeden geldi");
        }
    }
}
