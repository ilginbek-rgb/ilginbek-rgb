using System;

namespace Tunek
{
    public static partial class Checks
    {
        static double PadUnits(HeatWaterBalance.SignalTotals events){
            return events.Emissions+2*events.Arrivals+.5*events.Relays;
        }
        static void AgreeFootBudget(HeatWaterBalance.FootBalance a,HeatWaterBalance.FootBalance b){
            if(a==null||b==null||a.Signals.Emissions!=b.Signals.Emissions||a.Signals.Arrivals!=b.Signals.Arrivals||
                a.Signals.Relays!=b.Signals.Relays||a.LastDrawMs!=b.LastDrawMs||a.FullAgainMs!=b.FullAgainMs||
                !NearToe(a.LeftDebtJ,b.LeftDebtJ)||!NearToe(a.RightDebtJ,b.RightDebtJ)||
                !NearToe(a.LeftDebtAreaJs,b.LeftDebtAreaJs)||!NearToe(a.RightDebtAreaJs,b.RightDebtAreaJs)||
                !NearToe(a.LeftMinimumJ,b.LeftMinimumJ)||!NearToe(a.RightMinimumJ,b.RightMinimumJ)||
                !NearToe(a.Body.MetabolicJ.Value,b.Body.MetabolicJ.Value)||!NearToe(a.Body.StoredJ.Value,b.Body.StoredJ.Value)||
                !NearToe(a.PendingBreathMg,b.PendingBreathMg)||!NearToe(a.Body.WaterChangeMg.Value,b.Body.WaterChangeMg.Value))
                throw new Exception("Inconsistent local signal budget");
        }
        // Independently count the five raw sensor populations and their
        // corresponding raw relays. Weighted relay alternatives are excluded.
        static void CountPadEvents(PlantarAfferents p,HeatWaterBalance.FootBalance f,int ticks){
            long emitted=0,arrived=0,relayed=0;
            for(int t=1;t<=ticks;t++)for(int foot=0;foot<2;foot++)for(int ch=0;ch<5;ch++){
                var w=p.RawFoot(t,foot,ch);
                emitted+=w.Emitted;arrived+=w.Arrivals;relayed+=w.RelayPulses;
            }
            if(f.Signals.Emissions!=emitted||f.Signals.Arrivals!=arrived||f.Signals.Relays!=relayed)
                throw new Exception("Missing or repeated population");
        }
        static void FullPadChecks(){
            int projections=0;
            foreach(bool coupled in new[]{false,true})foreach(int foot in new[]{0,1})
            foreach(int change in new[]{1,17})foreach(bool release in new[]{true,false}){
                var pads=new PlantarAfferents(coupled);
                var stream=BreathingFeet(pads,40,true);
                var pressure=new double[PlantarAfferents.Pads];
                SetDigitLoad(pressure,foot,1,1);
                // At 56 ms both additional populations send pulses. Stop
                // one tick later so their arrivals are still in flight.
                const int cut=57;
                const double at=cut*.001;
                pads.Observe(0,pressure);pads.Observe(at,pressure);
                var opening=stream.Read(at);
                var target=new double[pressure.Length];
                if(!release)SetDigitLoad(target,1-foot,2,.92);
                var projected=release?stream.ProjectRelease(at,132-cut,change):stream.ProjectPressure(at,132-cut,change,target);
                int due=0;
                for(int ahead=1;ahead<=PlantarAfferents.DelayMs;ahead++){
                    for(int c=0;c<5;c++)due+=pads.RawFoot(cut+ahead-PlantarAfferents.DelayMs,foot,c).Emitted;
                    var quiet=stream.ProjectQuiet(at,ahead);
                    if(pads.DueFromQueue(foot,ahead,true)!=due||quiet.Signals.Arrivals!=opening.Signals.Arrivals+due||
                        quiet.Signals.Emissions!=opening.Signals.Emissions||stream.Read(at)!=opening||pads.ElapsedMs!=cut)
                        throw new Exception("Projection changed the observation or lost a queued pulse");
                }
                if(!(due>pads.DueFromQueue(foot,PlantarAfferents.DelayMs)))throw new Exception("No additional pulse in transit");
                pads.Observe((cut+change)*.001,target);pads.Observe(.132,target);
                var actual=stream.Read(.132);
                AgreeFootBudget(actual,projected);
                CountPadEvents(pads,actual,132);
                if(opening.Signals.Emissions==0||
                    (foot==0?opening.RightMinimumJ:opening.LeftMinimumJ)!=0)
                    throw new Exception("Crossed foot");
                int resistant=0;
                for(int t=1;t<=cut;t++)resistant+=pads.RawFoot(t,foot,4).Emitted;
                if(resistant==0)throw new Exception("Higher threshold not exercised");
                projections++;
            }
            Check(projections==16,"Beş duyu kanalında bağımsız öngörü, boşalma ve iki ayak arasında yük devri");
            int cases=0,more=0,different=0,reversed=0;
            double largest=0;
            for(int speed=170;speed<=330;speed+=10)foreach(int nominal in new[]{4,7})foreach(double e in new[]{.25,.5,1.0}){
                double three=0,five=0;
                foreach(int change in new[]{0,-400,400}){
                    var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.003);
                    var impact=new HeatWaterBalance.YieldingContact(entry[1]*.001,-.15,1,e,.01025,.25,2);
                    var pads=new PlantarAfferents(true);
                    var all=BreathingFeet(pads,40,true);var sparse=BreathingFeet(pads,40,true);
                    var previous=BreathingFeet(pads,40);
                    var pressure=new double[PlantarAfferents.Pads];var bin=new[]{pressure};
                    pads.Observe(0,pressure);
                    for(int t=0;t<128;t++){
                        double begin=(t-32-entry[0])*.001;
                        SetDigitLoad(pressure,0,0,impact.SampleLoad(begin,begin+.001)/40);
                        if(!pads.ObserveBins(pads.Generation,t,1,bin))throw new Exception("Missing pressure interval");
                        if(t%13==0)all.Read((t+1)*.001);
                    }
                    var end=all.Read(.128);var original=previous.Read(.128);
                    CountPadEvents(pads,end,128);
                    AgreeFootBudget(end,sparse.Read(.128));
                    var remaining=all.Outstanding(.128,2).Value;
                    var prior=previous.Outstanding(.128,2).Value;
                    double a=PadUnits(original.Signals),b=PadUnits(end.Signals);
                    // Settle both tails. Subtraction cancels the shared
                    // background flux without assuming a zero initial cost.
                    double input=(b-a)*ReserveUnit/.75;
                    double energy=end.Body.MetabolicJ.Value-original.Body.MetabolicJ.Value+remaining.InputJ-prior.InputJ;
                    double heat=end.Body.StoredJ.Value-original.Body.StoredJ.Value+remaining.HeatJ-prior.HeatJ;
                    double water=end.Body.WaterChangeMg.Value-original.Body.WaterChangeMg.Value+remaining.WaterMg-prior.WaterMg;
                    if(a>b||!NearToe(energy,input)||!NearToe(heat,input*.625)||!NearToe(water,-input*.0625))
                        throw new Exception("Unbalanced pressure cost");
                    if(change==0){three=a;five=b;}
                    else{
                        if(a-three!=b-five)different++;
                        if((a-three)*(b-five)<0)reversed++;
                    }
                    if(b>a)more++;
                    largest=Math.Max(largest,b-a);cases++;
                }
            }
            Console.WriteLine("    Populations {0} · added {1} · max {2} · different {3} · reversed {4}",
                cases,more,largest,different,reversed);
            Check(cases==306&&more==306&&largest==48&&different==2&&reversed==0,
                "Hareketli destek örneklerinde ek sinyallerin enerji, ısı ve su dengesi birlikte kapanıyor");
        }
    }
}
