using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Reuse the same 40 Hz geometry. Two observation schedules,
        // two capacities and an independent-window control. Neither
        // the route nor the neural streams consult these accounts.
        sealed class SkinRoute
        {
            readonly PadOnset pads;
            readonly HockAfferents left,right;
            readonly HeatWaterBalance.SkinSeries frames,blocks,limited;
            readonly HeatWaterBalance.SkinSeries weighted,weightedBlocks;
            readonly RefillFlight refill=new RefillFlight();
            readonly int[][] draw={new int[2000],new int[2000]};
            readonly PlantarAfferents.ReleaseWindow[,] traffic=new PlantarAfferents.ReleaseWindow[4,2000];
            double eventual,water;
            internal double BlockMinimum,RouteMinimum,WaterGap;
            internal double WeightedMinimum;
            internal double UniformMinimum,TimingHeat,TimingWater;

            internal SkinRoute(PadOnset pads,HockAfferents[] joints){
                this.pads=pads;left=joints[0];right=joints[1];
                frames=SkinAccount(pads,left,right,8);
                blocks=SkinAccount(pads,left,right,8);
                limited=SkinAccount(pads,left,right,2);
                weighted=SkinAccount(pads,left,right,8,.001);
                weightedBlocks=SkinAccount(pads,left,right,8,.001);
            }
            internal void Measure(int frame,double now,SkinTailStudy tails){
                tails.Activity.Observe(frame,now,pads,left,right);
                tails.Thresholds.Observe(frame,now,pads,left,right);
                refill.Observe(frame,now,pads,left,right);
                if(frame<10)return;
                var current=frames.Read(now);
                var w=weighted.Read(now);
                var copy=weighted.IfEmissionsStop(now);
                if(current==null||copy==null||!NearToe(current.Body.Seconds,.025*frame))
                    throw new Exception("Skin route alignment");
                tails.Measure(frame,pads,left,right,w,copy);
                tails.Activity.Compare(frame,now,w,copy);
                tails.Thresholds.Compare(frame,now,w);
                refill.Compare(frame,w);
                if(frame%10!=0)return;
                SameSkinAccount(current,blocks.Read(now));
                SameSkinAccount(w,weightedBlocks.Read(now));
                if(w.Signals.ReleaseWeight!=current.Signals.ReleaseWeight||w.Signals.Arrivals!=current.Signals.Arrivals||
                    w.Signals.Emissions!=current.Signals.Emissions||w.Signals.Relays!=current.Signals.Relays)
                    throw new Exception("Cost model changed traffic");
                for(int side=0;side<2;side++)for(int i=0;i<250;i++){
                    var skin=pads.Tick(i,side);
                    var joint=(side==0?left:right).Tick(i);
                    traffic[2*side,25*frame-250+i]=skin;
                    traffic[2*side+1,25*frame-250+i]=(side==0?left:right).Transmission(i);
                    draw[side][25*frame-250+i]=4*(skin.Emitted+joint.Emitted)+
                        8*(skin.Arrivals+joint.Arrived)+2*(skin.RelayPulses+joint.Relayed);
                }
                var window=SkinBill(pads,now,40,left,right);
                if(window==null)throw new Exception("Control window did not fit");
                BlockMinimum=Math.Max(BlockMinimum,Math.Max(window.LeftMinimumJ,window.RightMinimumJ));
                eventual+=SkinClosure(window);
                water+=window.Body.WaterChangeMg.Value;
                RouteMinimum=Math.Max(current.LeftMinimumJ,current.RightMinimumJ);
                var available=limited.Read(now);
                if((available==null)!=(RouteMinimum>1))throw new Exception("Hidden reserve shortfall");
                if(available!=null)SameSkinAccount(current,available);
                if(frame==80){
                    VerifyIntervals(current);
                    WeightedMinimum=Math.Max(w.LeftMinimumJ,w.RightMinimumJ);
                    double gap=SkinClosure(current,8)-SkinClosure(w,8,.001);
                    if(!NearToe(gap,.001*(w.Signals.Arrivals-w.Signals.ReleaseWeight)/.75)||
                        !(gap>0&&WeightedMinimum<RouteMinimum&&current.Body.StoredJ>w.Body.StoredJ&&
                            w.Body.WaterChangeMg>current.Body.WaterChangeMg))throw new Exception("Release cost mismatch");
                    TimingControl(w,false);
                    TimingControl(w,true);
                    WaterGap=water-current.Body.WaterChangeMg.Value;
                    if(!NearToe(eventual,SkinClosure(current,8))||RouteMinimum<=BlockMinimum||WaterGap<=0)
                        throw new Exception("Unexpected effect of restarting between blocks");
                }
            }

            // Offline control with the same eventual cost on each leg,
            // separately for skin and joint. The full-route means are
            // unavailable to a running sensor. Only the test can use them.
            void TimingControl(HeatWaterBalance.FootBalance observed,bool uniform){
                var means=new double[4];
                for(int k=0;k<4;k++){
                    var total=new PlantarAfferents.ReleaseWindow();
                    for(int t=0;t<2000;t++)total.Include(traffic[k,t]);
                    means[k]=total.Mean??0;
                }
                double peak=0,input=0,pending=0,totalDebt=0;
                for(int side=0;side<2;side++){
                    double debt=0;
                    for(int t=0;t<2000;t++){
                        double cost=draw[side][t]/4000.0;
                        for(int k=2*side;k<2*side+2;k++){
                            var e=traffic[k,t];
                            cost-=.001*(e.Arrivals-(uniform?means[k]*e.Arrivals:e.Sum));
                        }
                        peak=Math.Max(peak,debt+cost);
                        double restored=Math.Min(debt,.00075);
                        debt+=cost-restored;
                        input+=restored/.75;
                        pending+=.25*restored*Math.Exp((t-2000)/40.0);
                    }
                    totalDebt+=debt;
                }
                double heat=1.5+.625*input+totalDebt+2*pending;
                double water=pending-.0625*input;
                if(!NearToe(input+totalDebt/.75,SkinClosure(observed,8,.001)))
                    throw new Exception("Total changed during redistribution");
                if(uniform){
                    UniformMinimum=peak;
                    TimingHeat=observed.Body.StoredJ.Value-heat;
                    TimingWater=observed.Body.WaterChangeMg.Value-water;
                }else if(!NearToe(peak,WeightedMinimum)||!NearToe(heat,observed.Body.StoredJ.Value)||
                    !NearToe(water,observed.Body.WaterChangeMg.Value)||!NearToe(pending,observed.PendingBreathMg))
                    throw new Exception("Release schedule, heat or water mismatch");
            }

            // Independent calculation in units of 1/4000 J/kg. Enumerate
            // every possible start of a burst ending at this tick. For n
            // ticks, max(0,n-2) refills are usable before the final draw,
            // and n-1 refills before recording the final deficit.
            void VerifyIntervals(HeatWaterBalance.FootBalance full){
                double input=0,pending=0,totalDebt=0;
                for(int side=0;side<2;side++){
                    int peak=0,previous=0;
                    var costs=draw[side];
                    for(int t=0;t<costs.Length;t++){
                        int sum=0,debt=0;
                        for(int start=t;start>=0;start--){
                            sum+=costs[start];
                            int recover=3*(t-start);
                            peak=Math.Max(peak,sum-Math.Max(0,recover-3));
                            debt=Math.Max(debt,sum-recover);
                        }
                        double supplied=(previous+costs[t]-debt)/3000.0;
                        input+=supplied;
                        pending+=.1875*supplied*Math.Exp((t-costs.Length)/40.0);
                        previous=debt;
                    }
                    totalDebt+=previous/4000.0;
                    if(!NearToe(peak/4000.0,side==0?full.LeftMinimumJ:full.RightMinimumJ)||
                        !NearToe(previous/4000.0,side==0?full.LeftDebtJ:full.RightDebtJ))
                        throw new Exception("Interval bounds differ from reserve");
                }
                if(!NearToe(pending,full.PendingBreathMg)||!NearToe(4+input,full.Body.MetabolicJ.Value)||
                    !NearToe(1.5+.625*input+totalDebt+2*pending,full.Body.StoredJ.Value)||
                    !NearToe(pending-.0625*input,full.Body.WaterChangeMg.Value))
                    throw new Exception("Respiratory sum and body totals disagree");
            }
        }
    }
}
