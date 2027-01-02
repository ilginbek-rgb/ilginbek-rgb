using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Offline only. Start at the oldest edge of the first complete
        // window. Subsequent reads append only the newly covered ticks.
        // Missing history requires a new series and an explicit fresh start.
        internal sealed partial class SkinSeries
        {
            const int Window=PlantarAfferents.WindowMs;
            readonly PadOnset pads;
            readonly HockAfferents left,right;
            readonly SensoryReserve total;
            readonly RespiratoryLag respiratory;
            readonly BodyFlux other;
            readonly double baseline,energy,water,emit,arrival,relay,release;
            long generation,leftGeneration,rightGeneration,last,through;
            FootBalance snapshot;
            bool exhausted;

            // Arrival is the fixed part of the price. ReleaseJ is per unit
            // of fresh terminal output, never per unit of conductance.
            internal SkinSeries(PadOnset pads,BodyFlux other,double baseline,double energy,double water,
                double emit,double arrival,double relay,SensoryReserve total,RespiratoryLag respiratory=null,
                HockAfferents left=null,HockAfferents right=null,double releaseJ=0){
                if(total==null)throw new ArgumentNullException("total");
                Validate(releaseJ,"releaseJ");
                release=releaseJ;
                this.pads=pads;this.left=left;this.right=right;
                this.other=other;this.baseline=baseline;this.energy=energy;this.water=water;
                this.emit=emit;this.arrival=arrival;this.relay=relay;
                this.total=total;this.respiratory=respiratory;
            }

            internal FootBalance Read(double now){
                if(exhausted||pads==null||!pads.CompleteAt(now))return null;
                if((left!=null||right!=null)&&(left==null||right==null||left==right||
                    !left.CompleteAt(now)||!right.CompleteAt(now)))return null;
                // A reset can reproduce both the old tick number and the
                // timestamp. Check each source before reusing a snapshot.
                if(snapshot!=null&&(pads.Generation!=generation||left!=null&&
                    (left.Generation!=leftGeneration||right.Generation!=rightGeneration)))return null;
                long count=snapshot==null?Window:pads.ElapsedMs-last;
                if(count<0||count>Window)return null;
                if(count==0)return snapshot;
                long end=checked(through+count);
                var next=AdvanceFootEvents(through,end,snapshot,other,baseline,energy,water,emit,arrival,relay,
                    total,0,null,respiratory,release,(tick,foot)=>{
                        int index=Window-1-(int)(end-tick);
                        var events=pads.Tick(index,foot);
                        if(left!=null)events.Include((foot==0?left:right).Transmission(index));
                        return events;
                    });
                // A failed inventory check cannot become a fresh, fully
                // stocked interval just because the next window is quiet.
                if(next==null){exhausted=true;return null;}
                generation=pads.Generation;
                if(left!=null){leftGeneration=left.Generation;rightGeneration=right.Generation;}
                last=pads.ElapsedMs;through=end;
                return snapshot=next;
            }

            // Only downstream events are already determined. In particular
            // the next sensor emissions and their cost are still unknown.
            internal struct Delivery {
                internal int Arrivals,RelayPulses;
                internal double Release;
            }
            // After the queue clears only fixed-rate terminals share a
            // decay factor. With an activity trace, the ending with the
            // biggest initial deficit need not be the last to recover.
            internal struct TerminalGroup {
                internal readonly int Count;
                internal readonly double MeanDeficit,PeakDeficit;
                readonly StretchChannel.Rest[] endings;
                readonly int elapsed;
                internal TerminalGroup(StretchChannel[] channels,int first,int count){
                    Count=3*count;
                    elapsed=0;
                    endings=channels[first].ActivityDependent?new StretchChannel.Rest[3*count]:null;
                    double sum=0,peak=0;
                    for(int i=first;i<first+count;i++)for(int j=0;j<3;j++){
                        var state=channels[i].State(j);
                        if(endings!=null)endings[3*(i-first)+j]=state;
                        double d=state.Deficit;
                        sum+=d;peak=Math.Max(peak,d);
                    }
                    MeanDeficit=sum/Count;PeakDeficit=peak;
                }
                TerminalGroup(TerminalGroup start,int ticks){
                    Count=start.Count;
                    endings=start.endings;
                    elapsed=checked(start.elapsed+ticks);
                    if(endings==null){
                        double fraction=PlantarAfferents.ResidualFraction(ticks);
                        MeanDeficit=start.MeanDeficit*fraction;
                        PeakDeficit=start.PeakDeficit*fraction;
                    }else{
                        double sum=0,peak=0;
                        foreach(var state in endings){
                            double d=state.After(elapsed);
                            sum+=d;peak=Math.Max(peak,d);
                        }
                        MeanDeficit=sum/Count;PeakDeficit=peak;
                    }
                }
                internal TerminalGroup After(int ticks){
                    if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
                    return new TerminalGroup(this,ticks);
                }
            }
            internal sealed class Continuation {
                readonly Delivery[] due;
                readonly TerminalGroup?[] groups;
                internal readonly FootBalance AtDelay,AtLimit,WithoutTransmission;
                internal readonly Replenishment AfterLimit,AfterControl;
                internal readonly int LastRelayMs;
                internal Continuation(SkinSeries series,Delivery[] due,TerminalGroup?[] groups,FootBalance delay,FootBalance limit,
                    FootBalance control,int lastRelay){
                    this.due=due;this.groups=groups;
                    AtDelay=delay;AtLimit=limit;WithoutTransmission=control;LastRelayMs=lastRelay;
                    AfterLimit=new Replenishment(series,limit);
                    AfterControl=new Replenishment(series,control);
                }
                internal Delivery Queued(int foot,int aheadMs){
                    if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
                    if(aheadMs<1||aheadMs>PlantarAfferents.DelayMs)throw new ArgumentOutOfRangeException("aheadMs");
                    return due[2*(aheadMs-1)+foot];
                }
                // Time since emissions stopped, including the axonal delay.
                // No joint observation is different from a rested joint.
                internal TerminalGroup? Terminals(int foot,bool joint,int aheadMs){
                    if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
                    if(aheadMs<PlantarAfferents.DelayMs)throw new ArgumentOutOfRangeException("aheadMs");
                    var group=groups[2*foot+(joint?1:0)];
                    if(!group.HasValue)return null;
                    return group.Value.After(aheadMs-PlantarAfferents.DelayMs);
                }
                internal struct RecoveryPoint {
                    internal int SinceStopMs;
                    internal double PeakDeficit;
                    // Above background since the quiet limit. Both debts
                    // and pending evaporation are absolute at this tick.
                    internal Replenishment.Change Exchange;
                }
                double PeakAfter(int ticks){
                    double peak=0;
                    foreach(var g in groups)if(g.HasValue)peak=Math.Max(peak,g.Value.After(ticks).PeakDeficit);
                    return peak;
                }
                // First whole tick at or beyond the quiet limit with every
                // observed ending inside a caller-supplied tolerance. This
                // is a reporting point, never a condition for taking action.
                internal RecoveryPoint Within(double tolerance){
                    if(!(tolerance>0&&tolerance<=1))throw new ArgumentOutOfRangeException("tolerance");
                    int quiet=PlantarAfferents.FootTail.QuietLimitMs;
                    int low=quiet-PlantarAfferents.DelayMs,high=low;
                    while(PeakAfter(high)>tolerance)high=checked(high*2);
                    while(low<high){
                        int middle=low+(high-low)/2;
                        if(PeakAfter(middle)>tolerance)low=middle+1;
                        else high=middle;
                    }
                    int elapsed=low+PlantarAfferents.DelayMs;
                    return new RecoveryPoint{SinceStopMs=elapsed,
                        PeakDeficit=PeakAfter(low),
                        Exchange=AfterLimit.At(elapsed-quiet)};
                }
            }

            // Offline comparison at the last successful read. Copy the full
            // membranes, queues and terminal deficits. Zero receptor drive
            // suppresses new emissions. It does not simulate lifting a foot.
            internal Continuation IfEmissionsStop(double now){
                if(snapshot==null||last!=pads.ElapsedMs||Read(now)==null)return null;
                int count=GripMemory.Pads+(left==null?0:2);
                var channels=new StretchChannel[2*count];
                for(int side=0;side<2;side++){
                    for(int i=0;i<GripMemory.Pads;i++)
                        channels[side*count+i]=pads.Read(side*GripMemory.Pads+i);
                    if(left==null)continue;
                    var leg=side==0?left:right;
                    channels[side*count+GripMemory.Pads]=leg.Opening;
                    channels[side*count+GripMemory.Pads+1]=leg.Closing;
                }
                int lastRelay=0;
                var due=new Delivery[2*PlantarAfferents.DelayMs];
                Func<long,int,PlantarAfferents.ReleaseWindow> advance=(tick,foot)=>{
                    var w=new PlantarAfferents.ReleaseWindow();
                    for(int i=foot*count;i<(foot+1)*count;i++){
                        long received=channels[i].Received,relayed=channels[i].Relayed;
                        w.Sum+=channels[i].Advance(0,tick);
                        w.Arrivals+=(int)(channels[i].Received-received);
                        w.RelayPulses+=(int)(channels[i].Relayed-relayed);
                    }
                    int ahead=(int)(tick-through);
                    if(ahead<=PlantarAfferents.DelayMs)due[2*(ahead-1)+foot]=new Delivery{
                        Arrivals=w.Arrivals,RelayPulses=w.RelayPulses,Release=w.Sum};
                    if(w.RelayPulses>0)lastRelay=ahead;
                    return w;
                };
                // New emissions cannot reach the relay during the first
                // delay. Only downstream events are fixed over those ticks.
                long edge=checked(through+PlantarAfferents.DelayMs);
                var queued=AdvanceFootEvents(through,edge,snapshot,other,baseline,energy,water,emit,arrival,relay,
                    total,0,null,respiratory,release,advance);
                if(queued==null)return null;
                var groups=new TerminalGroup?[4];
                for(int side=0;side<2;side++){
                    groups[2*side]=new TerminalGroup(channels,side*count,GripMemory.Pads);
                    if(left!=null)groups[2*side+1]=new TerminalGroup(channels,side*count+GripMemory.Pads,2);
                }
                // Each relay also has three terminals of at most unit
                // release, so the same decay bound applies as in FootTail.
                // Once drive stays below 1, an accommodating relay below
                // threshold stays there too. Its excess voltage above 1
                // decays at least as fast as r, while A' >= r*A. After
                // a reset, voltage starts at zero.
                long end=checked(through+PlantarAfferents.FootTail.QuietLimitMs);
                var quiet=AdvanceFootEvents(edge,end,queued,other,baseline,energy,water,emit,arrival,relay,
                    total,0,null,respiratory,release,advance);
                if(quiet==null)return null;
                // Removing even the pending traffic is an artificial
                // comparison. Preserve both debts, delayed evaporation
                // and the same background fluxes over the full interval.
                var control=AdvanceFootEvents(through,end,snapshot,other,baseline,energy,water,emit,arrival,relay,
                    total,0,null,respiratory,release,(tick,foot)=>default(PlantarAfferents.ReleaseWindow));
                return new Continuation(this,due,groups,queued,quiet,control,lastRelay);
            }

            // Extra exchange above the unchanged background, starting at
            // the quiet limit. No further draws, no sharing between feet.
            // Keep the delayed respiratory amount even when both feet fill.
            internal sealed class Replenishment {
                readonly double leftJ,rightJ,openingMg,rate,efficiency,oxygenEnergy,oxygenWater;
                readonly double? latent;
                readonly RespiratoryLag lag;
                internal Replenishment(SkinSeries series,FootBalance start){
                    if(start.HasPowerResponse)throw new ArgumentException("Use the activity-dependent continuation");
                    if(start.Share!=0||start.HasRespiratoryResponse!=(series.respiratory!=null))
                        throw new ArgumentException("Expected independent stores and the same respiratory model.");
                    leftJ=start.LeftDebtJ;rightJ=start.RightDebtJ;openingMg=start.PendingBreathMg;
                    efficiency=series.total.Efficiency;
                    rate=.5*series.total.RechargeW*PlantarAfferents.Step*efficiency;
                    oxygenEnergy=series.energy;oxygenWater=series.water;
                    latent=series.other.LatentJPerMg;lag=series.respiratory;
                }
                internal struct Change {
                    internal double LeftDebtJ,RightDebtJ,InputJ,ProducedMg,EvaporatedMg,PendingMg,WaterMg;
                    internal double? HeatJ;
                }
                // The two trains of inputs may finish on different ticks.
                // Convolve each separately and add the opening amount once.
                double Pay(double debt,int ticks,ref Change result){
                    if(debt==0||rate==0||ticks==0)return debt;
                    int full=(int)Math.Min(ticks,Math.Floor(debt/rate));
                    double paid=Math.Min(debt,full*rate);
                    double last=full<ticks?debt-paid:0;
                    result.InputJ=Finite(result.InputJ+(paid+last)/efficiency).Value;
                    if(lag!=null){
                        double remaining=0,lost=0;
                        lag.Repeat(full,rate/efficiency,ref remaining,ref lost);
                        if(last>0)lag.Repeat(1,last/efficiency,ref remaining,ref lost);
                        lag.Repeat(ticks-full-(last>0?1:0),0,ref remaining,ref lost);
                        result.EvaporatedMg=Finite(result.EvaporatedMg+lost).Value;
                        result.PendingMg=Finite(result.PendingMg+remaining).Value;
                    }
                    return debt-paid-last;
                }
                internal Change At(int ticks){
                    if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
                    var result=new Change{PendingMg=openingMg};
                    if(lag!=null)lag.Repeat(ticks,0,ref result.PendingMg,ref result.EvaporatedMg);
                    result.LeftDebtJ=Pay(leftJ,ticks,ref result);
                    result.RightDebtJ=Pay(rightJ,ticks,ref result);
                    result.ProducedMg=Finite(result.InputJ/oxygenEnergy*oxygenWater).Value;
                    result.WaterMg=Finite(result.ProducedMg-result.EvaporatedMg).Value;
                    // The initial draw has already released its heat.
                    result.HeatJ=Finite((1-efficiency)*result.InputJ-
                        (result.EvaporatedMg==0?0:latent*result.EvaporatedMg));
                    return result;
                }
            }
        }
    }
}
