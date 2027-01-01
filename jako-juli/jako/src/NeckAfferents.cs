using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Both neck displacement and leg angle use this relay. Only the
    // calculation is shared. Each direction has its own membrane state.
    internal struct StretchChannel
    {
        // Three sensitivities share one direction. Each ending has its
        // own refractory period, delivery queue and recovery state.
        struct Ending
        {
            PlantarAfferents.Cell sensor;
            PlantarAfferents.Synapse terminal;
            internal double Deficit {get{return terminal.Deficit;}}
            internal double Advance(double drive,ref long sent,ref long received,ref double release){
                bool fired=sensor.StepCurrent(drive);
                if(fired)sent++;
                double weight=terminal.Advance(fired);
                if(weight>0)received++;
                release+=weight;
                return terminal.WeightedConductance;
            }
        }
        Ending low,middle,high;
        // Read after any arrivals on this tick. The relay's conductance
        // decays on a different clock and cannot supply these fractions.
        internal double Deficit(int ending){
            switch(ending){
                case 0:return low.Deficit;
                case 1:return middle.Deficit;
                case 2:return high.Deficit;
                default:throw new ArgumentOutOfRangeException("ending");
            }
        }
        PlantarAfferents.Cell relay;
        internal long Sent,Received,Relayed,Last;
        internal double Conductance {get;private set;}
        // Return only the new release. Conductance also contains decaying
        // contributions from previous ticks, which have already been counted.
        internal double Advance(double drive,long tick){
            long before=Sent+Received+Relayed;
            double input=Math.Max(0,drive),release=0;
            Conductance=low.Advance(.5*input,ref Sent,ref Received,ref release)+
                middle.Advance(input,ref Sent,ref Received,ref release)+high.Advance(2*input,ref Sent,ref Received,ref release);
            if(relay.StepCurrent(Conductance))Relayed++;
            if(before!=Sent+Received+Relayed)Last=tick;
            return release;
        }
    }

    // Session-local observer of passive neck displacement in the projected
    // rig. A head turn or a hypothetical path is not a measurement here.
    // Gain and adaptation time are model assumptions.
    internal sealed class NeckAfferents
    {
        const double Step=PlantarAfferents.Step,Gain=64,ReferenceSeconds=.060;
        static readonly double Adapt=1-Math.Exp(-Step/ReferenceSeconds);
        readonly StretchChannel[] channels=new StretchChannel[4];
        internal StretchChannel Read(int index){return channels[index];}
        internal Vector Reference {get;private set;}
        internal Vector Offset {get;private set;}
        internal long ElapsedMs {get;private set;}
        double origin,at=double.NaN;
        string peer;
        Vector3D view;
        bool held;
        internal bool Current(double now){
            return now>=at&&now-at<=PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance;
        }
        internal void Clear(){
            if(double.IsNaN(at))return;
            Array.Clear(channels,0,channels.Length);
            Offset=Reference=new Vector();ElapsedMs=0;at=double.NaN;peer=null;
        }
        internal void Observe(double now,string session,Vector3D camera,Vector measured,bool constrained){
            if(string.IsNullOrEmpty(session)||!SensoryTrace.Finite(now)||!(camera.LengthSquared>0)||
                !SensoryTrace.Finite(camera.LengthSquared)||!SensoryTrace.Finite(measured.LengthSquared)){
                Clear();return;
            }
            if(!Current(now)||session!=peer||camera!=view){
                Clear();origin=now;peer=session;view=camera;
            }else{
                // The incoming offset applies from now onward. Never spend the
                // preceding interval at a load first observed at its end.
                // An unconstrained neck relaxes between observations.
                long end=(long)Math.Floor((now-origin+SensoryTrace.TimeTolerance)/Step);
                while(ElapsedMs<end){
                    double age=Math.Max(0,(++ElapsedMs)*Step-(at-origin));
                    var input=held?Offset:Offset*Math.Exp(-age/NeckContact.ReleaseTime);
                    Reference+=Adapt*(input-Reference);
                    var change=Gain*(input-Reference);
                    channels[0].Advance(-change.X,ElapsedMs);
                    channels[1].Advance( change.X,ElapsedMs);
                    channels[2].Advance(-change.Y,ElapsedMs);
                    channels[3].Advance( change.Y,ElapsedMs);
                }
            }
            // Same-time revisions replace only the anchor for the next step.
            if(now==origin)Reference=measured;
            at=now;Offset=measured;held=constrained;
        }
    }
}
