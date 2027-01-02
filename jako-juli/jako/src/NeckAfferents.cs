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
        const double Release=NeckContact.ReleaseTime,Membrane=PlantarAfferents.MembraneSeconds;
        const double Scale=ReferenceSeconds/(ReferenceSeconds-Release);
        static readonly double ToDrive=Gain/(1-Math.Exp(-Step/Membrane));
        static readonly Slice Full=new Slice(Step);

        // The passive offset is held or relaxes exponentially. The
        // reference tracks that entire trajectory. Integrate the positive
        // and negative parts of their difference through a leaky membrane.
        internal struct Slice {
            internal readonly double Time,Decay;
            readonly double slow,leak,heldGain,freeGain;
            internal Slice(double dt){
                if(!(dt>=0&&dt<=Step))throw new ArgumentOutOfRangeException("dt");
                Time=dt;
                slow=Math.Exp(-dt/ReferenceSeconds);
                Decay=Math.Exp(-dt/Release);
                leak=Math.Exp(-dt/Membrane);
                heldGain=ReferenceSeconds/(ReferenceSeconds-Membrane)*(slow-leak);
                freeGain=Release/(Release-Membrane)*(Decay-leak);
            }
            internal double Integrate(double input,double start,bool held,ref double negative,ref double positive){
                negative*=leak;positive*=leak;
                double before=input-start;
                double a=held?0:Scale*input;
                // Difference at time t equals a exp(-t/Release) plus
                // (before-a) exp(-t/ReferenceSeconds). At most one zero.
                double after=before*slow+a*(Decay-slow);
                double total=before*heldGain+a*(freeGain-heldGain);
                if(before*after<0){
                    double zero=Math.Log(a/(a-before))/(1/Release-1/ReferenceSeconds);
                    var first=new Slice(Math.Max(0,Math.Min(Time,zero)));
                    double early=(before*first.heldGain+a*(first.freeGain-first.heldGain))*
                        Math.Exp((first.Time-Time)/Membrane);
                    positive+=Math.Max(0,early)+Math.Max(0,total-early);
                    negative+=Math.Max(0,-early)+Math.Max(0,early-total);
                }else{
                    positive+=Math.Max(0,total);
                    negative+=Math.Max(0,-total);
                }
                return held?start+(1-slow)*before:start*slow+input*(Scale-1)*(slow-Decay);
            }
        }

        double partialSeconds;
        struct Integral {internal double X,Y;}
        Integral minus,plus;
        void Integrate(ref Vector input,Slice dt){
            double x=dt.Integrate(input.X,Reference.X,held,ref minus.X,ref plus.X);
            double y=dt.Integrate(input.Y,Reference.Y,held,ref minus.Y,ref plus.Y);
            Reference=new Vector(x,y);
            if(!held)input*=dt.Decay;
        }
        readonly StretchChannel[] channels=new StretchChannel[4];
        const int Window=PlantarAfferents.WindowMs;
        // Allocate only after the first observed interval. Store traffic,
        // never the underlying poses, session identifiers or camera data.
        PlantarAfferents.ReleaseWindow[] traffic;
        void Send(int direction,double integral,ref PlantarAfferents.ReleaseWindow totals){
            long sent=channels[direction].Sent,got=channels[direction].Received,fired=channels[direction].Relayed;
            totals.Sum+=channels[direction].Advance(ToDrive*integral,ElapsedMs);
            totals.Emitted+=(int)(channels[direction].Sent-sent);
            totals.Arrivals+=(int)(channels[direction].Received-got);
            totals.RelayPulses+=(int)(channels[direction].Relayed-fired);
        }
        internal PlantarAfferents.ReleaseWindow Tick(int index){
            if(ElapsedMs<Window||index<0||index>=Window)throw new ArgumentOutOfRangeException("index");
            return traffic[(ElapsedMs-Window+index)%Window];
        }
        internal PlantarAfferents.ReleaseWindow? Recent(double now){
            if(now!=at||ElapsedMs<Window)return null;
            var totals=new PlantarAfferents.ReleaseWindow();
            for(int i=0;i<Window;i++)totals.Include(Tick(i));
            return totals;
        }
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
            partialSeconds=0;minus=plus=new Integral();
            Offset=Reference=new Vector();ElapsedMs=0;at=double.NaN;peer=null;
        }
        internal void Observe(double now,string session,Vector3D camera,Vector measured,bool constrained){
            if(string.IsNullOrEmpty(session)||!SensoryTrace.Finite(now)||!(camera.LengthSquared>0)||
                !SensoryTrace.Finite(camera.LengthSquared)||!SensoryTrace.Finite(measured.LengthSquared)){
                Clear();return;
            }
            if(!Current(now)||session!=peer||camera!=view){
                Clear();origin=now;peer=session;view=camera;
            }else if(now>at){
                // Only complete ticks advance thresholds, spikes and
                // synapses. Keep sub-tick exposure until its boundary.
                var input=Offset;
                long end=(long)Math.Floor((now-origin+SensoryTrace.TimeTolerance)/Step);
                while(ElapsedMs<end){
                    Integrate(ref input,partialSeconds==0?Full:new Slice(Step-partialSeconds));
                    ElapsedMs++;
                    var totals=new PlantarAfferents.ReleaseWindow();
                    Send(0,minus.X,ref totals);Send(1,plus.X,ref totals);
                    Send(2,minus.Y,ref totals);Send(3,plus.Y,ref totals);
                    if(traffic==null)traffic=new PlantarAfferents.ReleaseWindow[Window];
                    traffic[(ElapsedMs-1)%Window]=totals;
                    partialSeconds=0;minus=plus=new Integral();
                }
                double tail=(now-origin)-ElapsedMs*Step;
                if(tail>SensoryTrace.TimeTolerance&&tail>partialSeconds){
                    Integrate(ref input,new Slice(tail-partialSeconds));
                    partialSeconds=tail;
                }
            }
            // Same-time revisions replace only the anchor for the next step.
            if(now==origin)Reference=measured;
            at=now;Offset=measured;held=constrained;
        }
    }
}
