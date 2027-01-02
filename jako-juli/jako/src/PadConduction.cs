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
            double activity;
            internal Fibre(int delayMs):this(){
                if(delayMs<MinimumMs||delayMs>MaximumMs)throw new ArgumentOutOfRangeException("delayMs");
                extra=delayMs-MinimumMs;
            }
            internal double Advance(bool fired,bool active,ref PlantarAfferents.ReleaseWindow events){
                if(fired)events.Emitted++;
                queue=(queue<<1)|(fired?1:0);
                bool due=(queue>>extra)!=0;
                queue&=(1<<extra)-1;
                double amount=active?terminal.Advance(due,ref activity):terminal.Advance(due);
                if(amount>0)events.Arrivals++;
                events.Sum+=amount;
                return terminal.WeightedConductance;
            }
        }

        Fibre low,middle,high;
        readonly RelayThreshold threshold;
        readonly bool active;
        PlantarAfferents.Cell relay;
        double meanVoltage;

        internal PadConduction(int lowMs,int middleMs,int highMs,bool active,RelayThreshold threshold):this(){
            low=new Fibre(lowMs);middle=new Fibre(middleMs);high=new Fibre(highMs);
            this.active=active;this.threshold=threshold;
        }

        // A value copy includes every pending spike. Sending zero after
        // a cut silences the input alone. Recovery, arrivals and firing
        // continue on the same clock, including the last transit tick.
        internal PlantarAfferents.ReleaseWindow Advance(int emissions){
            if((emissions&~7)!=0)throw new ArgumentOutOfRangeException("emissions");
            var events=new PlantarAfferents.ReleaseWindow();
            double drive=low.Advance((emissions&1)!=0,active,ref events)+
                middle.Advance((emissions&2)!=0,active,ref events)+
                high.Advance((emissions&4)!=0,active,ref events);
            if(threshold.Step(ref relay,drive,ref meanVoltage))events.RelayPulses++;
            return events;
        }
    }
}
