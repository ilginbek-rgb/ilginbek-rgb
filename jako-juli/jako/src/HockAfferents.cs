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
        static readonly double Adapt=1-Math.Exp(-Step/.060);
        readonly HeatWaterBalance.SignalTotals[] history=new HeatWaterBalance.SignalTotals[Window+1];
        // Keep weights as increments. Subtracting two large lifetime
        // totals can lose a small release or exceed the arrival count.
        readonly double[] release=new double[Window];
        readonly long[] contrast=new long[Window+1];
        StretchChannel opening,closing;
        readonly bool activityDependent;
        internal HockAfferents():this(false){}
        internal HockAfferents(bool activityDependent){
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
            // Every other prefix will be overwritten before it can be read.
            history[0]=new HeatWaterBalance.SignalTotals();contrast[0]=0;Generation++;
        }
        internal void Observe(double now,double? angle){
            if(!SensoryTrace.Finite(now)||!(angle>=0&&angle<=Math.PI)){Clear();return;}
            if(!Current(now)){
                Clear();origin=now;
            }else{
                // The latest observation applies only to future ticks.
                // Repeated samples at one timestamp revise the held angle.
                long end=(long)Math.Floor((now-origin+SensoryTrace.TimeTolerance)/Step);
                double position=Radians/Math.PI;
                while(ElapsedMs<end){
                    reference+=Adapt*(position-reference);
                    double change=ChangeGain*(position-reference);
                    ElapsedMs++;
                    release[(ElapsedMs-1)%Window]=opening.Advance(StaticGain*position+change,ElapsedMs)+
                        closing.Advance(StaticGain*(1-position)-change,ElapsedMs);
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
