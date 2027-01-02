using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Start at equilibrium with one observed millisecond. Under zero
        // pressure both traces are sums of exponentials. Reconstruct the
        // voltage from its inputs since the last refractory interval.
        static int UnloadedEmissions(double level,int channel,bool coupled){
            double fast=Math.Exp(-1.0/12),slow=Math.Exp(-1.0/60);
            double carry=coupled?.25:(1-slow)*fast/(slow-fast);
            var input=new double[401];
            int emissions=0,first=0;
            for(int t=0;t<input.Length;t++){
                double skin=level*Math.Pow(fast,t);
                double baseline=level*(1+carry)*Math.Pow(slow,t)-carry*skin;
                input[t]=channel==1?12*Math.Max(0,skin-baseline):channel==2?12*Math.Max(0,baseline-skin):
                    skin*(channel==0?6:channel==3?24:2.25);
                double v=0;
                for(int j=first;j<=t;j++)v+=input[j]*(1-Math.Exp(-.1))*Math.Exp((j-t)*.1);
                if(v<1)continue;
                if(t>0)emissions++;
                first=t+5;
            }
            return emissions;
        }
        static void UnloadedBoundaryChecks(){
            foreach(bool coupled in new[]{false,true})foreach(bool all in new[]{false,true})
            foreach(double level in new[]{0,.12,.43,.82,1}){
                var p=new PlantarAfferents(coupled);var load=new double[PlantarAfferents.Pads];
                SetDigitLoad(load,0,1,level);SetDigitLoad(load,1,3,.6*level);
                var stream=BreathingFeet(p,40,all);
                p.Observe(0,load);
                if(stream.IfUnloaded(0,2).HasValue)throw new Exception("No completed observation");
                p.Observe(.001,load);
                var result=stream.IfUnloaded(.001,2).Value;
                int[] counts=new int[5];
                for(int i=0;i<(all?5:3);i++)
                    counts[i]=3*(UnloadedEmissions(level,i,coupled)+UnloadedEmissions(.6*level,i,coupled));
                if(result.Rising!=counts[1]||result.Falling!=counts[2]||
                    result.Sustained!=counts[0]+counts[3]+counts[4]||result.CheckedMs>PlantarAfferents.FootTail.UnloadedLimitMs)
                    throw new Exception("Unloaded convolution");
                if(stream.IfUnloaded(.002,2).HasValue)throw new Exception("Old pressure");
                p.Observe(.0015,load);
                if(stream.IfUnloaded(.0015,2).HasValue)throw new Exception("Fractional tick");
                p.Clear();
                if(stream.IfUnloaded(.0015,2).HasValue)throw new Exception("Expired pressure");
            }
            Check(true,"Basınç sıfırlandıktan sonra iki ayağın 20 ayrı hesabı doğrudan gerilim toplamıyla eşleşiyor");
            var pads=new PlantarAfferents(true);var input=new double[PlantarAfferents.Pads];SetDigitLoad(input,0,0,1);
            pads.Observe(0,input);pads.Observe(.001,input);
            var low=new HeatWaterBalance.FootSeries(pads,SensoryFlux(),.5,4,.5,1,0,0,
                new HeatWaterBalance.SensoryReserve(6,1),0,true,null,null,true);
            Check(low.IfEmissionsStop(.001,2).HasValue&&!low.IfUnloaded(.001,2).HasValue,
                "Yeni atımlar yerel rezervi aşarsa basınçsız devam için maliyet tahmini verilmiyor");
        }

        // Replay 400 full milliseconds, past the analytical bound. Count
        // each channel in the original ring before the next packet evicts it.
        static HeatWaterBalance.QuietTransmission ReplayUnloaded(PlantarAfferents p,FootTransmission path,out double extra){
            var s=TransmissionSeries(p,path);long cut=p.ElapsedMs;double at=cut*.001;
            var first=s.Read(at);
            var quiet=s.IfEmissionsStop(at,2).Value;
            var projected=s.IfUnloaded(at,2).Value;
            if(first!=s.Read(at)||cut!=p.ElapsedMs||!projected.Equals(s.IfUnloaded(at,2).Value)||
                s.ProjectRelease(at,1,1)!=null)throw new Exception("Mean used as endpoint or projection mutated observation");
            var cost=projected.Remaining;
            extra=cost.InputJ-quiet.Remaining.InputJ;
            if(!NearToe(cost.HeatJ-quiet.Remaining.HeatJ,.625*extra)||
                !NearToe(cost.WaterMg-quiet.Remaining.WaterMg,-.0625*extra))
                throw new Exception("Effect on heat and water");
            int rising=0,falling=0,last=0,arrival=0,relay=0,late=0;
            var zero=new double[PlantarAfferents.Pads];
            var end=first;
            for(int n=0;n<400;n+=100){
                if(!p.ObserveBins(p.Generation,cut+n,100,new[]{zero}))throw new Exception("Empty pressure bin");
                end=s.Read(p.ElapsedMs*.001);
                for(int t=n+1;t<=n+100;t++)for(int foot=0;foot<2;foot++)for(int c=0;c<5;c++){
                    var w=p.ReleaseTick(cut+t,foot,c);
                    if(w.Emitted>0)last=t;
                    if(c==1)rising+=w.Emitted;
                    if(c==2)falling+=w.Emitted;
                    if(w.Arrivals>0)arrival=t;
                    int count=path==FootTransmission.FixedRecovery?w.RelayPulses:w.ActivityPulses;
                    if(count>0)relay=t;
                    if(t>3)late+=count;
                }
            }
            var a=projected.Additional;
            if(projected.ThroughMs!=cut||projected.CheckedMs>=400||
                projected.CheckedMs<Math.Max(relay,arrival)||last!=projected.LastEmissionMs||
                arrival!=projected.LastArrivalMs||relay!=projected.LastRelayMs||late!=projected.AfterDelay||
                rising!=projected.Rising||falling!=projected.Falling||
                a.Arrivals!=a.Emissions+quiet.Additional.Arrivals||
                a.Emissions!=end.Signals.Emissions-first.Signals.Emissions||
                a.Arrivals!=end.Signals.Arrivals-first.Signals.Arrivals||
                a.Relays!=end.Signals.Relays-first.Signals.Relays||
                !NearToe(a.ReleaseWeight,end.Signals.ReleaseWeight-first.Signals.ReleaseWeight))
                throw new Exception("Post-contact signal timing");
            // Include the remaining local debt and delayed respiratory loss.
            double debt=end.LeftDebtJ+end.RightDebtJ;
            double paid=end.Body.MetabolicJ.Value-first.Body.MetabolicJ.Value-.8;
            double input=paid+debt/.75;
            double evaporation=end.PendingBreathMg+.1875*debt/.75;
            if(!NearToe(projected.DrawJ,.75*paid+debt-first.Body.UnreplenishedJ)||
                !NearToe(cost.InputJ,input)||!NearToe(cost.ProducedMg,.125*input)||
                !NearToe(cost.EvaporatedMg,first.PendingBreathMg+.1875*input)||
                !NearToe(cost.HeatJ,end.Body.StoredJ.Value-first.Body.StoredJ.Value-.3+debt/.75-debt-2*evaporation)||
                !NearToe(cost.WaterMg,end.Body.WaterChangeMg.Value-first.Body.WaterChangeMg.Value+.125*debt/.75-evaporation))
                throw new Exception("Post-contact balance");
            return projected;
        }

        static void UnloadedTransmissionChecks(){
            PressureFallChecks();
            UnloadedBoundaryChecks();
            foreach(var path in new[]{FootTransmission.FixedRecovery,FootTransmission.ActivityRecovery}){
                int cases=0,rising=0,higher=0,changed=0,relayChanges=0,longest=0,more=0,less=0;
                double peak=0;
                foreach(int speed in new[]{160,220,280,340})foreach(double nominal in new[]{5.5,7.5})
                foreach(double e in new[]{.25,.55,.85}){
                    long reference=0,relays=0;
                    foreach(int change in new[]{0,-450,450}){
                        var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.004);
                        int cut=(int)Math.Ceiling(entry[0]+10.25*(1+e));
                        double a,b,both;
                        var impact=ReplayUnloaded(EntryPrefix(cut,entry,e,false),path,out a);
                        var prior=ReplayUnloaded(EntryPrefix(cut,null,0,true),path,out b);
                        var pair=ReplayUnloaded(EntryPrefix(cut,entry,e,true),path,out both);
                        if(impact.Falling!=0||pair.Rising!=0||impact.Sustained==0||pair.Sustained==0||
                            prior.Falling==0||pair.Falling<prior.Falling||a<=0||both<=0)
                            throw new Exception("Unloaded control");
                        if(change==0){reference=pair.Additional.Emissions;relays=pair.Additional.Relays;}
                        else{
                            if(reference!=pair.Additional.Emissions)changed++;
                            if(relays!=pair.Additional.Relays)relayChanges++;
                        }
                        if(impact.Rising>0)rising++;
                        if(pair.Falling>prior.Falling)higher++;
                        if(both>a+b+1e-10)more++;
                        if(both<a+b-1e-10)less++;
                        peak=Math.Max(peak,both);
                        longest=Math.Max(longest,pair.LastEmissionMs);
                        cases++;
                    }
                }
                Console.WriteLine("    Unloaded {0} · cases {1} · rising {2} · higher {3} · changed {4}/{5} · last {6} · peak {7:R} · interaction {8}/{9}",
                    path,cases,rising,higher,changed,relayChanges,longest,peak,more,less);
                bool fixedRate=path==FootTransmission.FixedRecovery;
                Check(cases==72&&rising==14&&higher==51&&changed==2&&relayChanges==(fixedRate?0:1)&&
                    longest==60&&NearToe(peak,fixedRate?.051279263766222466:.057025580246975682)&&more==29&&less==43,
                    "Dal teması, önceki bası ve ikisi birlikte 216 kayıtta sinyal, enerji, ısı ve su hesabını doğruluyor · "+path);
            }
        }
    }
}
