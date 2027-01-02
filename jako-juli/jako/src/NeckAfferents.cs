using System;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Both neck displacement and leg angle use this relay. Only the
    // calculation is shared. Each direction has its own membrane state.
    internal struct StretchChannel
    {
        // The default stream keeps fixed recovery. A separate observer
        // can compare another history without switching midway through it.
        internal readonly bool ActivityDependent;
        internal StretchChannel(bool activityDependent):this(){ActivityDependent=activityDependent;}
        readonly RelayThreshold threshold;
        internal StretchChannel(bool activityDependent,RelayThreshold threshold):this(activityDependent){
            this.threshold=threshold;
        }
        internal struct Rest {
            internal double Deficit,Activity;
            internal double After(int ticks){
                if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
                double left;
                return Deficit*PlantarAfferents.ActivityRecovery.Residual(ticks,Activity,
                    PlantarAfferents.ActivityRecovery.ExampleGain,out left);
            }
        }
        // Three sensitivities share one direction. Each ending has its
        // own refractory period, delivery queue and recovery state.
        struct Ending
        {
            PlantarAfferents.Cell sensor;
            PlantarAfferents.Synapse terminal;
            double activity;
            internal Rest State {get{return new Rest{Deficit=terminal.Deficit,Activity=activity};}}
            internal double Advance(double drive,bool active,ref long sent,ref long received,ref double release,out bool fired){
                fired=sensor.StepCurrent(drive);
                if(fired)sent++;
                double weight=active?terminal.Advance(fired,ref activity):terminal.Advance(fired);
                if(weight>0)received++;
                release+=weight;
                return terminal.WeightedConductance;
            }
        }
        Ending low,middle,high;
        // Read after any arrivals on this tick. The relay's conductance
        // decays on a different clock and cannot supply these fractions.
        internal double Deficit(int ending){return State(ending).Deficit;}
        internal Rest State(int ending){
            switch(ending){
                case 0:return low.State;
                case 1:return middle.State;
                case 2:return high.State;
                default:throw new ArgumentOutOfRangeException("ending");
            }
        }
        PlantarAfferents.Cell relay;
        double meanVoltage;
        internal long Sent,Received,Relayed,Last;
        internal double Conductance {get;private set;}
        // Return only the new release. Conductance also contains decaying
        // contributions from previous ticks, which have already been counted.
        internal double Advance(double drive,long tick){
            int unused;
            return Advance(drive,tick,out unused);
        }
        // A detached receiver can follow the same three spikes without
        // advancing the sensors twice or inferring timing from a total.
        internal double Advance(double drive,long tick,out int emissions){
            long before=Sent+Received+Relayed;
            double input=Math.Max(0,drive),release=0;
            bool a,b,c;
            Conductance=low.Advance(.5*input,ActivityDependent,ref Sent,ref Received,ref release,out a)+
                middle.Advance(input,ActivityDependent,ref Sent,ref Received,ref release,out b)+
                high.Advance(2*input,ActivityDependent,ref Sent,ref Received,ref release,out c);
            emissions=(a?1:0)|(b?2:0)|(c?4:0);
            if(threshold.Step(ref relay,Conductance,ref meanVoltage))Relayed++;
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
