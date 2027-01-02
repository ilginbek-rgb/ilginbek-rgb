using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            // Isolated comparison of one local relay population across
            // contacts. Only the ratio of output spikes to presynaptic
            // release enters. No surface, motion or direction labels.
            internal sealed class RelayGain {
                long last;
                int count;
                double pulses,mass;
                FootTransmission? history;
                internal double Reference {get;private set;}
                internal double Value {get;private set;}
                internal RelayGain(){Value=1;}

                // Serial identifies the same completed contact at both
                // sites. A correction applies only to future contacts.
                internal bool Observe(long serial,ShearTrace a,ShearTrace b){
                    if(serial<=last||a==null||b==null||a==b||
                        a.Ticks!=Window||b.Ticks!=Window||a.relayGain!=Value||b.relayGain!=Value||
                        a.recovery==FootTransmission.Raw||a.recovery!=b.recovery||
                        history.HasValue&&history.Value!=a.recovery||a.gain!=b.gain||
                        a.spread!=b.spread||a.rate!=b.rate)return false;
                    double release=0,spikes=0;
                    for(int i=0;i<Window;i++){
                        release+=a.plus[i].Sum+a.minus[i].Sum+b.plus[i].Sum+b.minus[i].Sum;
                        spikes+=a.plus[i].RelayPulses+a.minus[i].RelayPulses+
                            b.plus[i].RelayPulses+b.minus[i].RelayPulses;
                    }
                    last=serial;
                    if(release==0)return false;
                    history=a.recovery;
                    mass+=release;pulses+=spikes;
                    if(count<64)count++;
                    if(Reference==0){
                        if(count<64||pulses==0)return true;
                        Reference=pulses/mass;
                    }else{
                        if(count<16)return true;
                        // Pool 16 observed windows before applying a
                        // bounded multiplicative correction. A gain of
                        // one reproduces the original postsynaptic drive.
                        double expected=Reference*mass;
                        double change=(expected-pulses)/(expected+pulses);
                        Value=Math.Max(.5,Math.Min(2,Value*Math.Exp(.25*change)));
                    }
                    count=0;pulses=mass=0;
                    return true;
                }
            }
        }
    }
}
