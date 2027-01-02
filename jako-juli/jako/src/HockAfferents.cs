using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // One observer per leg. Two opposing populations encode the opening
    // between the installed links. This angle is a proxy for stretch.
    // It cannot establish foot contact, muscle force or grip pressure.
    internal sealed class HockAfferents
    {
        const double Step=PlantarAfferents.Step,StaticGain=2,ChangeGain=32;
        const int Window=PlantarAfferents.WindowMs;
        const double Membrane=PlantarAfferents.MembraneSeconds,ReferenceSeconds=6*Membrane;
        static readonly double Adapt=1-Math.Exp(-Step/ReferenceSeconds);
        static readonly double Leak=1-Math.Exp(-Step/Membrane);
        // Historical control for comparisons. Evaluate each held angle against
        // the reference at the start of the tick. Rectify the two drives
        // separately so opening and closing within one tick cannot cancel.
        static double Drives(double angle,double start,out double up,out double down){
            double next=start+Adapt*(angle-start);
            double change=ChangeGain*(angle-next);
            up=Math.Max(0,StaticGain*angle+change);
            down=Math.Max(0,StaticGain*(1-angle)-change);
            return next;
        }

        // One unfinished millisecond. Keep the final constant segment
        // open across redundant frames. The prefix of each exponential
        // filter has a different weight at the same physical time.
        struct Exposure {
            double level,membraneWeight,adaptWeight,opening,closing,shift;
            internal void Hold(double position,double phase,double start){
                if(phase>SensoryTrace.TimeTolerance&&level!=position){
                    double up,down;
                    Drives(level,start,out up,out down);
                    double m=1-(1-Math.Exp((phase-Step)/Membrane))/Leak;
                    double a=Adapt-(1-Math.Exp((phase-Step)/ReferenceSeconds));
                    opening+=(m-membraneWeight)*up;
                    closing+=(m-membraneWeight)*down;
                    shift+=(a-adaptWeight)*(level-start);
                    membraneWeight=m;adaptWeight=a;
                }
                level=position;
            }
            internal void Complete(ref double reference,out double up,out double down){
                double next=Drives(level,reference,out up,out down);
                if(membraneWeight>0){
                    up=opening+(1-membraneWeight)*up;
                    down=closing+(1-membraneWeight)*down;
                    next=reference+shift+(Adapt-adaptWeight)*(level-reference);
                    opening=closing=shift=membraneWeight=adaptWeight=0;
                }
                reference=next;
            }
        }
        // In the integrated observer the reference keeps moving while
        // the membrane charges. For a held angle the unrectified input
        // is b + h exp(-t/R). Only a negative h can cross zero.
        internal struct ContinuousExposure {
            struct Slice {
                readonly double duration,baseWeight,initialWeight;
                internal readonly double Slow,Retained;
                internal Slice(double seconds){
                    duration=seconds;
                    double q=Slow=Math.Exp(-seconds/ReferenceSeconds);
                    Retained=Math.Exp(-seconds/Membrane);
                    // R = 6 M. Factor the two integrals into nonnegative
                    // weights for b and b+h. This also resolves a very
                    // short active tail without subtracting two leaks.
                    double d=1-q;
                    baseWeight=.2*d*d*(5+q*(4+q*(3+q*(2+q))));
                    // Both weights sum to the membrane leak, including
                    // at a constant angle exactly on a firing threshold.
                    initialWeight=Math.Max(0,(1-Retained)-baseWeight);
                }
                internal double Charge(double b,double h){
                    if(b+h>=0)return b*baseWeight+(b+h)*initialWeight;
                    if(b==0||b+h*Slow<=0)return 0;
                    // At the crossing the initial drive is exactly zero.
                    double tail=duration-ReferenceSeconds*Math.Log(-h/b);
                    return tail>0?b*new Slice(tail).baseWeight:0;
                }
            }
            static readonly Slice Whole=new Slice(Step);
            double level,consumed,opening,closing;
            void Append(double end,ref double reference){
                double dt=end-consumed;
                if(dt<=0)return;
                var slice=dt==Step?Whole:new Slice(dt);
                double change=ChangeGain*(level-reference);
                opening=opening*slice.Retained+slice.Charge(StaticGain*level,change);
                closing=closing*slice.Retained+slice.Charge(StaticGain*(1-level),-change);
                reference=level+(reference-level)*slice.Slow;
                consumed=end;
            }
            internal void Hold(double position,double phase,ref double reference){
                if(level!=position&&phase>SensoryTrace.TimeTolerance)
                    Append(Math.Min(phase,Step),ref reference);
                level=position;
            }
            internal void Complete(ref double reference,out double up,out double down){
                Append(Step,ref reference);
                up=opening/Leak;down=closing/Leak;
                consumed=opening=closing=0;
            }
        }
        Exposure exposure;
        ContinuousExposure continuous;
        readonly bool integrated;
        internal static HockAfferents Integrated(bool activityDependent=false){
            return new HockAfferents(activityDependent,true);
        }
        readonly HeatWaterBalance.SignalTotals[] history=new HeatWaterBalance.SignalTotals[Window+1];
        // Keep weights as increments. Subtracting two large lifetime
        // totals can lose a small release or exceed the arrival count.
        readonly double[] release=new double[Window];
        readonly long[] contrast=new long[Window+1];
        StretchChannel opening,closing;
        readonly bool activityDependent;
        internal HockAfferents():this(false){}
        internal HockAfferents(bool activityDependent):this(activityDependent,false){}
        HockAfferents(bool activityDependent,bool integrated){
            this.integrated=integrated;
            this.activityDependent=activityDependent;
            opening=closing=new StretchChannel(activityDependent);
        }
        double origin,at=double.NaN,reference;
        internal double Radians {get;private set;}
        internal long ElapsedMs {get;private set;}
        internal long Generation {get;private set;}
        internal StretchChannel Opening {get{return opening;}}
        internal StretchChannel Closing {get{return closing;}}

        // The leg meshes run from local y=0 to y=1. Use the actual
        // articulation, even when placement changed it after motor sampling.
        internal static double? Angle(Matrix3D upper,Matrix3D lower){
            var start=new Point3D();var end=new Point3D(0,1,0);
            var joint=upper.Transform(end);
            var proximal=upper.Transform(start)-joint;
            var distal=lower.Transform(end)-lower.Transform(start);
            if(!((lower.Transform(start)-joint).Length<=1e-10&&
                Math.Abs(proximal.Length-FootPose.LegLink)<=1e-10&&
                Math.Abs(distal.Length-FootPose.LegLink)<=1e-10))return null;
            return Math.Atan2(Vector3D.CrossProduct(proximal,distal).Length,Vector3D.DotProduct(proximal,distal));
        }
        internal bool Current(double now){
            return now>=at&&now-at<=PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance;
        }
        internal void Clear(){
            if(double.IsNaN(at))return;
            opening=closing=new StretchChannel(activityDependent);
            Radians=reference=0;ElapsedMs=0;at=double.NaN;
            exposure=default(Exposure);continuous=default(ContinuousExposure);
            // Every other prefix will be overwritten before it can be read.
            history[0]=new HeatWaterBalance.SignalTotals();contrast[0]=0;Generation++;
        }
        internal void Observe(double now,double? angle){
            if(!SensoryTrace.Finite(now)||!(angle>=0&&angle<=Math.PI)){Clear();return;}
            if(!Current(now)){
                Clear();origin=now;
            }else if(now>at){
                // Commit the last reading only once it spans time. A
                // same-time revision therefore contributes no exposure.
                long end=(long)Math.Floor((now-origin+SensoryTrace.TimeTolerance)/Step);
                double phase=(at-origin)-ElapsedMs*Step;
                if(integrated)continuous.Hold(Radians/Math.PI,phase,ref reference);
                else exposure.Hold(Radians/Math.PI,phase,reference);
                while(ElapsedMs<end){
                    double up,down;
                    if(integrated)continuous.Complete(ref reference,out up,out down);
                    else exposure.Complete(ref reference,out up,out down);
                    ElapsedMs++;
                    release[(ElapsedMs-1)%Window]=opening.Advance(up,ElapsedMs)+closing.Advance(down,ElapsedMs);
                    contrast[ElapsedMs%contrast.Length]=opening.Relayed-closing.Relayed;
                    history[ElapsedMs%history.Length]=new HeatWaterBalance.SignalTotals{
                        Emissions=opening.Sent+closing.Sent,Arrivals=opening.Received+closing.Received,
                        Relays=opening.Relayed+closing.Relayed};
                }
            }
            at=now;Radians=angle.Value;
            if(now==origin)reference=Radians/Math.PI;
        }
        // Prefix through the last completed tick at a known boundary.
        // Never include later pulses from the packet that crossed it.
        internal long? ContrastAt(double now,double boundary){
            if(!Current(now)||now!=at||boundary<origin-SensoryTrace.TimeTolerance||
                !(boundary<=now+SensoryTrace.TimeTolerance))return null;
            long tick=(long)Math.Floor((boundary-origin+SensoryTrace.TimeTolerance)/Step);
            if(tick<0||tick<ElapsedMs-Window||tick>ElapsedMs)return null;
            return contrast[tick%contrast.Length];
        }
        internal bool AtAnchor(double now){return now==at&&Current(now);}
        internal bool AtTick(double now,long tick){
            return AtAnchor(now)&&tick==ElapsedMs&&Math.Abs(now-origin-tick*Step)<=SensoryTrace.TimeTolerance;
        }
        internal bool CompleteAt(double now){
            return Current(now)&&ElapsedMs>=Window&&now-at<=SensoryTrace.TimeTolerance&&
                Math.Abs(now-origin-ElapsedMs*Step)<=SensoryTrace.TimeTolerance;
        }
        // Count each arrival in the window where it reaches a terminal,
        // including spikes already in flight at the opening boundary.
        HeatWaterBalance.FootDemand Between(long first,long last){
            var a=history[first%history.Length];var b=history[last%history.Length];
            // Count only packets that arrive or leave during this interval.
            // A packet in flight throughout a tick incurs no event on it.
            long edge=Math.Min(last-first,PlantarAfferents.DelayMs);
            return new HeatWaterBalance.FootDemand{
                Emitted=(int)(b.Emissions-a.Emissions),Arrived=(int)(b.Arrivals-a.Arrivals),
                Relayed=(int)(b.Relays-a.Relays),
                CarriedIn=(int)(history[(first+edge)%history.Length].Arrivals-a.Arrivals),
                InTransit=(int)(b.Emissions-history[(last-edge)%history.Length].Emissions)};
        }
        internal HeatWaterBalance.FootDemand? Recent(double now){
            if(!Current(now)||ElapsedMs<Window)return null;
            return Between(ElapsedMs-Window,ElapsedMs);
        }
        internal HeatWaterBalance.FootDemand Tick(int index){
            if(ElapsedMs<Window||index<0||index>=Window)throw new ArgumentOutOfRangeException("index");
            long first=ElapsedMs-Window+index;
            return Between(first,first+1);
        }
        internal PlantarAfferents.ReleaseWindow Transmission(int index){
            if(ElapsedMs<Window||index<0||index>=Window)throw new ArgumentOutOfRangeException("index");
            return TransmissionAt(ElapsedMs-Window+index);
        }
        internal PlantarAfferents.ReleaseWindow LatestTick(){
            if(ElapsedMs<1)throw new InvalidOperationException();
            return TransmissionAt(ElapsedMs-1);
        }
        PlantarAfferents.ReleaseWindow TransmissionAt(long zeroBased){
            var x=Between(zeroBased,zeroBased+1);
            return new PlantarAfferents.ReleaseWindow{Emitted=x.Emitted,Arrivals=x.Arrived,
                RelayPulses=x.Relayed,Sum=release[zeroBased%Window]};
        }
    }
}
