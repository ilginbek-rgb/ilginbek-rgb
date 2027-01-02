using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            internal sealed partial class ContactTrace
            {
                // All fields refer to the loaded foot and to the same
                // opening mass. Cost is the additional exchange still due
                // above baseline. It has no assumed date of completion.
                internal struct QuietLimit {
                    internal double MinimumLowJ,MinimumHighJ;
                    internal OutstandingCost Cost;
                }
                sealed partial class QuietTail
                {
                    // Called exactly once on a private copy, after every
                    // impulse has arrived. With zero receptor input all
                    // subsequent drives decay. The relay voltage is below
                    // threshold after a step (including reset) and cannot
                    // cross it under a subthreshold drive.
                    internal QuietLimit? Finish(FootBalance b,double pending,double price,
                        SensoryReserve total,RefillPower power,RespiratoryLag respiratory,
                        double energy,double water,double latent){
                        for(int i=0;i<sites.Length;i++)if(!sites[i].BelowThreshold())return null;
                        var signals=Advance();
                        if(signals.Emitted!=0||signals.Arrivals!=0||signals.RelayPulses!=0)return null;
                        double first=Math.Max(0,PreviousUnits-MissingUnits)*price;
                        double debt=b.LeftDebtJ+b.RightDebtJ;
                        double low=Math.Max(Math.Max(b.LeftMinimumJ,b.RightMinimumJ),debt+first);

                        // Without new releases, each ending has less to
                        // restore and its activity-dependent rate can only
                        // fall. No later draw exceeds the first. Even with
                        // no repayment the total left to draw is pending.
                        double upper=debt+pending;
                        // The other foot has no load. Its spare share is
                        // available at the same minimum fraction of power.
                        double standby=total.RechargeW*.5*Dt*(1+b.Share)*power.StandbyShare*total.Efficiency;
                        // If first <= standby, the next deficit is at most
                        // max(opening deficit, first) at every future tick.
                        if(first<=standby)upper=Math.Min(upper,Math.Max(debt,first)+first);
                        double high=Math.Max(low,upper);
                        // Failure to certify is not proof of exhaustion.
                        if(high>total.CapacityJ*.5)return null;
                        var cost=OutstandingCost.From(debt,b.PendingBreathMg,total,
                            respiratory,energy,water,latent,pending);
                        if(!cost.HasValue)return null;
                        return new QuietLimit{MinimumLowJ=low,MinimumHighJ=high,Cost=cost.Value};
                    }
                }
            }
        }
    }
}
