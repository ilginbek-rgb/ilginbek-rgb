using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            // Ordered coincidences across two sites on the same foot.
            // Read only post-synaptic events. The observer never sees a
            // displacement, surface phase, contact time or speed.
            internal sealed class RelayOrder {
                readonly ShearTrace lower,higher;
                readonly double keep;
                double priorLow,priorHigh,priorLowCount,priorHighCount;
                internal int Through {get;private set;}
                internal double Contrast {get;private set;}
                internal double Unsigned {get;private set;}

                internal RelayOrder(ShearTrace low,ShearTrace high,double seconds){
                    if(low==null||high==null)throw new ArgumentNullException(low==null?"low":"high");
                    if(low==high)throw new ArgumentException("Expected two sites");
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
                        int a=lower.plus[i].RelayPulses,b=lower.minus[i].RelayPulses;
                        int c=higher.plus[i].RelayPulses,d=higher.minus[i].RelayPulses;
                        Contrast+=keep*((a-b)*priorHigh-(c-d)*priorLow);
                        Unsigned+=keep*((a+b)*priorHighCount-(c+d)*priorLowCount);
                        priorLow=keep*priorLow+(a-b);
                        priorHigh=keep*priorHigh+(c-d);
                        priorLowCount=keep*priorLowCount+(a+b);
                        priorHighCount=keep*priorHighCount+(c+d);
                    }
                }
            }
        }
    }
}
