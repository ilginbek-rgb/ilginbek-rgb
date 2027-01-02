using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void SkinContinuationChecks(){
            // A short indentation ends five ticks before the boundary.
            // From there the ordinary tissue model emits no more pulses.
            // Compare every queued arrival and the late relay with a copy.
            foreach(int site in new[]{0,23}){
                var pads=new PadOnset();var levels=new double[24];
                var series=SkinAccount(pads,capacity:8,scaled:.001);
                for(int t=0;t<=250;t++){
                    levels[site]=t>=225&&t<245?1:0;
                    pads.Observe(t*.001,levels,0);
                }
                if(series.IfEmissionsStop(.25)!=null)throw new Exception("Unobserved start");
                var start=series.Read(.25);var forecast=series.IfEmissionsStop(.25);
                if(forecast==null||forecast.LastRelayMs!=4||series.Read(.25)!=start||
                    forecast.AtDelay.Signals.Arrivals-start.Signals.Arrivals!=3||
                    forecast.AtLimit.Signals.Relays-forecast.AtDelay.Signals.Relays!=1)
                    throw new Exception("Missing quiet relay");
                SameSkinAccount(forecast.AtLimit,series.IfEmissionsStop(.25).AtLimit);
                foreach(int invalid in new[]{0,4}){
                    try{forecast.Queued(0,invalid);throw new Exception("Outside the queue");}
                    catch(ArgumentOutOfRangeException){}
                }
                pads.Observe(.253,levels,0);
                if(series.IfEmissionsStop(.253)!=null)throw new Exception("Preview moved the observation clock");
                SameSkinAccount(forecast.AtDelay,series.Read(.253));
                pads.Observe(.298,levels,0);
                SameSkinAccount(forecast.AtLimit,series.Read(.298));
                pads.Clear();
                for(int t=0;t<=298;t++)pads.Observe(t*.001,levels,0);
                if(series.IfEmissionsStop(.298)!=null)throw new Exception("Reused old channel");
            }
            Check(true,"İki ayakta bağımsız tekrar, son varıştan bir adım sonraki atımı ve 48 ms sonundaki bütçeyi doğruluyor");

            var pulse=new PadOnset();var input=new double[24];
            var small=SkinAccount(pulse,capacity:.004,scaled:.001);
            for(int t=0;t<=250;t++){
                input[12]=t>=245?1:0;pulse.Observe(t*.001,input,null);
            }
            var before=small.Read(.25);
            Check(before!=null&&small.IfEmissionsStop(.25)==null&&small.Read(.25)==before,
                "Sıradaki iletime yetmeyen yedek, tamamlanmış ölçümü ve rezervi değiştirmiyor");

            // Same history and a revision of the left angle at the final
            // instant. The fourth tick is the first that can distinguish them.
            foreach(bool change in new[]{false,true}){
                var left=new HockAfferents();var right=new HockAfferents();
                var pads=new PadOnset();var zero=new double[24];
                for(int t=0;t<=250;t++){
                    pads.Observe(t*.001,zero,0);
                    left.Observe(t*.001,1.5);right.Observe(t*.001,1.5);
                }
                var series=SkinAccount(pads,left,right,8,.001);
                var snapshot=series.Read(.25);var forecast=series.IfEmissionsStop(.25);
                double angle=change?Math.PI:1.5;
                left.Observe(.25,angle);
                SameSkinAccount(forecast.AtLimit,series.IfEmissionsStop(.25).AtLimit);
                if(snapshot!=series.Read(.25))throw new Exception("Retimed observation");
                for(int t=1;t<=4;t++){
                    left.Observe((250+t)*.001,angle);
                    var tick=left.Transmission(249);
                    if(t==4){
                        if(tick.Arrivals!=(change?2:0))throw new Exception("Late change");
                        break;
                    }
                    var due=forecast.Queued(0,t);
                    if(due.Arrivals!=tick.Arrivals||due.RelayPulses!=tick.RelayPulses||!NearToe(due.Release,tick.Sum))
                        throw new Exception("Premature change");
                }
            }
            Check(true,"Aynı andaki açı düzeltmesi ilk üç adımı koruyor, dördüncü adımda iki yeni atım ulaşıyor");
        }

        // At each flight frame, compare the copied queues with the next
        // three real ticks from the same route, even with new receptor input.
        sealed class SkinTailStudy
        {
            const int Delay=PlantarAfferents.DelayMs;
            HeatWaterBalance.SkinSeries.Continuation previous;
            int verified,withNew,late,latest,withoutArrivals;
            readonly int[] frames={10,40,70,80};
            readonly int[] queued=new int[4],later=new int[4],higher=new int[4],lower=new int[4];
            readonly double[] input=new double[4],heat=new double[4],water=new double[4];
            readonly RecoveryStudy recovery=new RecoveryStudy();
            internal readonly ActivityFlights Activity=new ActivityFlights();
            internal readonly RelayFlights Thresholds=new RelayFlights();

            internal void Measure(int frame,PadOnset pads,HockAfferents left,HockAfferents right,
                HeatWaterBalance.FootBalance start,HeatWaterBalance.SkinSeries.Continuation copy){
                if(frame>10){
                    bool newEmission=false;
                    for(int k=1;k<=Delay;k++)for(int foot=0;foot<2;foot++){
                        int index=PlantarAfferents.WindowMs-25+k-1;
                        var observed=pads.Tick(index,foot);
                        observed.Include((foot==0?left:right).Transmission(index));
                        var due=previous.Queued(foot,k);
                        if(observed.Arrivals!=due.Arrivals||observed.RelayPulses!=due.RelayPulses||
                            !NearToe(observed.Sum,due.Release))throw new Exception("Future input changed earlier delivery");
                        if(observed.Emitted>0)newEmission=true;
                    }
                    if(newEmission)withNew++;
                    verified++;
                }
                previous=copy;
                var early=copy.AtDelay.Signals;var end=copy.AtLimit;
                long arrivals=early.Arrivals-start.Signals.Arrivals;
                if(early.Arrivals!=end.Signals.Arrivals||early.ReleaseWeight!=end.Signals.ReleaseWeight||
                    end.Signals.Emissions!=start.Signals.Emissions)throw new Exception("New emissions in a quiet continuation");
                bool delayed=end.Signals.Relays>early.Relays;
                if(delayed!=(copy.LastRelayMs>Delay))throw new Exception("Relay timestamp");
                if(delayed){
                    late++;latest=Math.Max(latest,copy.LastRelayMs);
                    if(arrivals==0)withoutArrivals++;
                }
                int j=Array.IndexOf(frames,frame);
                if(j<0)return;
                if(arrivals>0)queued[j]++;
                if(delayed)later[j]++;

                // Independent sum for the comparison with transmission removed.
                // Refill each opening debt at 1 W/kg and 75% efficiency.
                // Every input has its own time left to evaporate.
                int ticks=PlantarAfferents.FootTail.QuietLimitMs;
                double paid=0,lost=start.PendingBreathMg*(1-Math.Exp(-ticks/40.0));
                foreach(double debt in new[]{start.LeftDebtJ,start.RightDebtJ})for(int i=0;i<ticks;i++){
                    double charge=Math.Min(.001,Math.Max(0,debt/.75-i*.001));
                    paid+=charge;
                    lost+=.1875*charge*(1-Math.Exp((i-ticks)/40.0));
                }
                var zero=copy.WithoutTransmission;var control=zero.Body;
                // At the last flight frame the opening debt alone keeps
                // both supplies busy over the entire 48 ms comparison.
                if(frame==80&&(Math.Min(start.LeftDebtJ,start.RightDebtJ)<=ticks*.00075||
                    end.Body.MetabolicJ!=control.MetabolicJ||end.Body.EvaporatedMg!=control.EvaporatedMg))
                    throw new Exception("Recharge or evaporation diverged before spare capacity returned");
                if(!NearToe(control.MetabolicJ.Value-start.Body.MetabolicJ.Value,.002*ticks+paid)||
                    !NearToe(control.StoredJ.Value-start.Body.StoredJ.Value,.00075*ticks+.25*paid-2*lost)||
                    !NearToe(control.WaterChangeMg.Value-start.Body.WaterChangeMg.Value,.125*paid-lost))
                    throw new Exception("Debt or pending respiration was reset");
                double extra=SkinClosure(end,8,.001)-SkinClosure(zero,8,.001);
                if(frame==80)recovery.Compare(copy,extra);
                double dh=end.Body.StoredJ.Value-control.StoredJ.Value;
                double dw=end.Body.WaterChangeMg.Value-control.WaterChangeMg.Value;
                if(!NearToe(SkinClosure(start,8,.001),SkinClosure(zero,8,.001))||
                    !NearToe(dh-2*dw,.75*extra))throw new Exception("Heat, water and extra input disagree");
                input[j]+=extra;heat[j]+=dh;water[j]+=dw;
                if(dw>1e-10)higher[j]++;
                if(dw< -1e-10)lower[j]++;
            }

            internal void Report(){
                Activity.Report();
                Thresholds.Report();
                recovery.Report();
                Console.WriteLine("    Next 3 ms verified {0}, new emissions {1}, late {2}, no arrivals {3}, last {4} ms",
                    verified,withNew,late,withoutArrivals,latest);
                Check(verified==1400&&withNew==1217&&late==213&&withoutArrivals==5&&latest==13,
                    "8.400 ayak ve zaman eşleşmesinde varış, salım ve ara hücre atımları doğru, beş kesitte yeni varış olmadan geç atım var");
                for(int i=0;i<frames.Length;i++)
                    Console.WriteLine("    {0} ms queued {1} late {2} · J/kg {3:G8} heat {4:G8} water {5:G8} · higher/lower {6}/{7}",
                        frames[i]*25,queued[i],later[i],input[i]/20,heat[i]/20,water[i]/20,higher[i],lower[i]);
                Check(queued[2]==19&&later[2]==18&&higher[2]==10&&lower[2]==4&&
                    queued[3]==20&&later[3]==1&&higher[3]+lower[3]==0&&input[3]>input[2]&&heat[3]>heat[2],
                    "Aynı rezerv ve solunum geçmişinde son iletimlerin enerji, ısı ve su etkileri ayrı ölçülüyor");
            }
        }
    }
}
