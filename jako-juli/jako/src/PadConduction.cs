using System;

namespace Tunek
{
    // One detached skin relay. Bit 0/1/2 denotes an emission at the low,
    // middle or high sensitivity ending in this millisecond. All three
    // use the ordinary terminal, with an optional extra transit interval
    // upstream. The pressure and motion streams do not read this model.
    internal struct PadConduction
    {
        internal const int MinimumMs=PlantarAfferents.DelayMs,MaximumMs=MinimumMs+2;
        internal static readonly int QuietMs=PlantarAfferents.FootTail.QuietLimitMs+MaximumMs-MinimumMs;

        struct Fibre
        {
            readonly int extra;
            int queue;
            PlantarAfferents.Synapse terminal;
            PadSensitivity.Receptors receptors;
            double activity;
            internal Fibre(int delayMs):this(){
                if(delayMs<MinimumMs||delayMs>MaximumMs)throw new ArgumentOutOfRangeException("delayMs");
                extra=delayMs-MinimumMs;
            }
            internal double Advance(bool fired,bool active,PadSensitivity rates,
                                    ref PlantarAfferents.ReleaseWindow events,ref double effective){
                if(fired)events.Emitted++;
                queue=(queue<<1)|(fired?1:0);
                bool due=(queue>>extra)!=0;
                queue&=(1<<extra)-1;
                double amount,response,drive;
                if(rates.Enabled)drive=receptors.Advance(rates,ref terminal,due,out amount,out response);
                else{
                    amount=active?terminal.Advance(due,ref activity):terminal.Advance(due);
                    response=amount;
                    drive=terminal.WeightedConductance;
                }
                if(amount>0)events.Arrivals++;
                events.Sum+=amount;
                effective+=response;
                return drive;
            }
        }

        Fibre low,middle,high;
        readonly RelayThreshold threshold;
        readonly bool active;
        readonly PadSensitivity rates;
        PlantarAfferents.Cell relay;
        double meanVoltage;

        internal PadConduction(int lowMs,int middleMs,int highMs,bool active,RelayThreshold threshold):this(){
            low=new Fibre(lowMs);middle=new Fibre(middleMs);high=new Fibre(highMs);
            this.active=active;this.threshold=threshold;
        }
        internal PadConduction(int lowMs,int middleMs,int highMs,PadSensitivity rates,RelayThreshold threshold)
            :this(lowMs,middleMs,highMs,false,threshold){
            if(!rates.Enabled)throw new ArgumentException("Missing recovery times","rates");
            this.rates=rates;
        }

        // A value copy includes every pending spike. Sending zero after
        // a cut silences the input alone. Recovery, arrivals and firing
        // continue on the same clock, including the last transit tick.
        internal PlantarAfferents.ReleaseWindow Advance(int emissions){
            double ignored;
            return Advance(emissions,out ignored);
        }
        // The energy balance reads events.Sum (released). Only the
        // attenuated response is integrated by the relay.
        internal PlantarAfferents.ReleaseWindow Advance(int emissions,out double effective){
            if((emissions&~7)!=0)throw new ArgumentOutOfRangeException("emissions");
            var events=new PlantarAfferents.ReleaseWindow();
            effective=0;
            double drive=low.Advance((emissions&1)!=0,active,rates,ref events,ref effective)+
                middle.Advance((emissions&2)!=0,active,rates,ref events,ref effective)+
                high.Advance((emissions&4)!=0,active,rates,ref events,ref effective);
            if(threshold.Step(ref relay,drive,ref meanVoltage))events.RelayPulses++;
            return events;
        }
    }
}
