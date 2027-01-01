using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Offline only. Start at the oldest edge of the first complete
        // window. Subsequent reads append only the newly covered ticks.
        // Missing history requires a new series and an explicit fresh start.
        internal sealed class SkinSeries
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
        }
    }
}
