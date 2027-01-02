using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            // Ordered coincidences across two sites on the same foot.
            // Emissions, delayed arrivals, released amount and relay
            // spikes have separate histories. None can drive another's
            // score. No displacement, surface phase or speed enters.
            internal sealed class RelayOrder {
                readonly ShearTrace lower,higher;
                readonly double keep;
                struct Lag {
                    double low,high;
                    internal double Score;
                    internal void Add(double a,double b,double retain){
                        Score+=retain*(a*high-b*low);
                        low=retain*low+a;high=retain*high+b;
                    }
                }
                Lag emitted,arrived,released,relay,unsigned;
                internal int Through {get;private set;}
                internal double Emitted {get{return emitted.Score;}}
                internal double Arrived {get{return arrived.Score;}}
                internal double Released {get{return released.Score;}}
                internal double Contrast {get{return relay.Score;}}
                internal double Unsigned {get{return unsigned.Score;}}

                // Begin a readout after a completed tick without
                // resetting tissue, queued spikes or terminal pools.
                // Earlier spikes can still arrive during the readout.
                internal RelayOrder(ShearTrace low,ShearTrace high,double seconds,int after=0){
                    if(low==null||high==null)throw new ArgumentNullException(low==null?"low":"high");
                    if(low==high)throw new ArgumentException("Expected two sites");
                    if(after<0||after>low.Ticks||after>high.Ticks)throw new ArgumentOutOfRangeException("after");
                    Through=after;
                    Validate(seconds,"seconds");
                    if(seconds==0)throw new ArgumentOutOfRangeException("seconds");
                    lower=low;higher=high;
                    keep=Math.Exp(-Dt/seconds);
                }

                // Positive for higher site leading lower site at like
                // polarity. Compare with the same timing stripped of
                // polarity. Coincident impulses give no ordering vote.
                internal void Advance(int through){
                    if(through<Through||through>lower.Ticks||through>higher.Ticks)
                        throw new ArgumentOutOfRangeException("through");
                    while(Through<through){
                        int i=Through++;
                        var a=lower.plus[i];var b=lower.minus[i];
                        var c=higher.plus[i];var d=higher.minus[i];
                        emitted.Add(a.Emitted-b.Emitted,c.Emitted-d.Emitted,keep);
                        arrived.Add(a.Arrivals-b.Arrivals,c.Arrivals-d.Arrivals,keep);
                        released.Add(a.Sum-b.Sum,c.Sum-d.Sum,keep);
                        relay.Add(a.RelayPulses-b.RelayPulses,c.RelayPulses-d.RelayPulses,keep);
                        unsigned.Add(a.RelayPulses+b.RelayPulses,c.RelayPulses+d.RelayPulses,keep);
                    }
                }
            }
        }
    }
}
