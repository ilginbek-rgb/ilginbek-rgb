using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Skin deformation from the final local geometry. The pressure stream
    // is read separately, never replaced or driven by these receptors.
    internal sealed class PadOnset
    {
        const int Pads=PlantarAfferents.Pads;
        const double Step=PlantarAfferents.Step;
        static readonly double ToDrive=12/(1-Math.Exp(-Step/PlantarAfferents.MembraneSeconds));
        internal static double Depth(Point3D mid,int segment){
            if(!SensoryTrace.Finite(mid.X+mid.Y+mid.Z))return double.NaN;
            double radius=segment==0?FootPose.DigitRadius:segment==1?FootPose.MiddleRadius:FootPose.EndRadius;
            // Same radial section as the sole. Beyond a cut, include the
            // distance to the finite end face instead of extending the wood.
            double end=Math.Max(0,Math.Abs(mid.X)-PerchSurface.HalfLength);
            if(end>=radius)return 0;
            if(end>0)mid.X=Math.Sign(mid.X)*PerchSurface.HalfLength;
            double gap=Math.Max(0,PerchSurface.RadialError(mid));
            // A surface point reconstructed through atan2 and the bark
            // radius can lie a few ulps inside its exact tangent. Do not
            // arm a contact interval on this rounding residue alone.
            double overlap=1-Math.Sqrt(gap*gap+end*end)/radius;
            return overlap<=1e-14?0:overlap;
        }
        struct Ending {
            double tissue,reference,dose;
            bool integrate;
            internal double Held;
            internal StretchChannel Path;
            internal void Start(double level,bool integrated){tissue=reference=level;integrate=integrated;}
            internal void Deform(PlantarAfferents.TissueStep slice){
                if(integrate)dose=slice.Positive(Held,tissue,reference,dose);
                slice.Apply(Held,ref tissue,ref reference);
            }
            internal bool Advance(long tick,PlantarAfferents.TissueStep slice,ref Traffic counts){
                long sent=Path.Sent,received=Path.Received,relayed=Path.Relayed;
                Deform(slice);
                // StepCurrent applies the leak once, so supply the
                // equivalent constant drive for the completed tick.
                counts.Release+=Path.Advance(integrate?ToDrive*dose:12*(tissue-reference),tick);
                dose=0;
                counts.Sent+=(byte)(Path.Sent-sent);
                counts.Arrived+=(byte)(Path.Received-received);
                counts.Relayed+=(byte)(Path.Relayed-relayed);
                return Path.Relayed!=relayed;
            }
        }
        // Per foot and millisecond, at most 36 sensory emissions, 36
        // arrivals and 12 relay pulses. Never store positions here.
        struct Traffic {
            internal byte Sent,Arrived,Relayed;
            internal double Release;
        }
        const int Window=PlantarAfferents.WindowMs;
        readonly Traffic[] history=new Traffic[2*Window];
        internal bool CompleteAt(double now){
            return now==at&&elapsed>=Window&&Math.Abs(now-origin-elapsed*Step)<=SensoryTrace.TimeTolerance;
        }
        internal PlantarAfferents.ReleaseWindow Tick(int index,int foot){
            if(elapsed<Window||index<0||index>=Window||foot<0||foot>1)
                throw new ArgumentOutOfRangeException();
            return TrafficAt(elapsed-Window+index,foot);
        }
        internal bool AtTick(double now,long tick){
            return now==at&&tick==elapsed&&Math.Abs(now-origin-tick*Step)<=SensoryTrace.TimeTolerance;
        }
        internal PlantarAfferents.ReleaseWindow LatestTick(int foot){
            if(elapsed<1||foot<0||foot>1)throw new ArgumentOutOfRangeException();
            return TrafficAt(elapsed-1,foot);
        }
        PlantarAfferents.ReleaseWindow TrafficAt(long index,int foot){
            var counts=history[2*(index%Window)+foot];
            return new PlantarAfferents.ReleaseWindow{Emitted=counts.Sent,Arrivals=counts.Arrived,
                RelayPulses=counts.Relayed,Sum=counts.Release};
        }
        internal struct Onset {
            internal double ClearAt,ObservedAt;
            internal double? LoadedAt;
            internal long Emissions,Arrivals,Relays;
            internal long Ticks,ClearArrivals,ClearRelays,Coincident;
            // One-based steps from the last completed tick at overlap.
            // Zero means no pulse in the interval.
            internal long FirstRelay,FirstClearRelay;
            internal int Mask;
        }
        internal struct Pair {
            internal Onset Left,Right;
            internal double Earliest {get{return Right.ClearAt-Left.ObservedAt;}}
            internal double Latest {get{return Right.ObservedAt-Left.ClearAt;}}
            internal double At {get{return Math.Max(Left.LoadedAt.Value,Right.LoadedAt.Value);}}
        }
        struct Frame {
            internal bool Armed;
            internal Pair Working;
            internal Pair? Complete;
            internal int? Unweighed;
        }
        readonly double[] levels=new double[Pads];
        readonly Ending[] ends=new Ending[Pads];
        // A copy of each foot at its own first overlap. Keep the prior
        // tissue strain, queues, conductances and refractory periods.
        // Only the new overlap is absent from this comparison.
        Ending[] clear;
        readonly bool activityDependent;
        readonly RelayThreshold threshold;
        // Historical comparisons use the end-of-tick approximation.
        // The installed observer integrates the whole stimulus. A stream
        // cannot change its integration rule halfway through a contact.
        readonly bool integrated;
        internal static PadOnset Integrated(bool active=false){return new PadOnset(active,true);}
        PadOnset(bool active,bool integrate):this(active){integrated=integrate;}
        internal PadOnset():this(false){}
        internal PadOnset(bool activityDependent){this.activityDependent=activityDependent;}
        internal PadOnset(bool activityDependent,RelayThreshold threshold):this(activityDependent){
            this.threshold=threshold;
        }
        Frame prior,current;
        double origin,at=double.NaN,partialSeconds;
        long elapsed;
        internal long ElapsedMs {get{return elapsed;}}
        internal long Generation {get;private set;}
        internal Pair? Latest {get{return current.Complete;}}
        internal int? UnweighedAt(double now){
            return now>=at&&now-at<=PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance?current.Unweighed:null;
        }
        internal HeatWaterBalance.SignalTotals? RecentSignals(double now){
            if(!UnweighedAt(now).HasValue||elapsed<Window)return null;
            var result=new HeatWaterBalance.SignalTotals();
            for(int i=0;i<Window;i++)for(int side=0;side<2;side++)result.Add(Tick(i,side));
            return result;
        }
        internal StretchChannel Read(int pad){return ends[pad].Path;}
        // Transient geometry only. Do not copy the recovery state or
        // infer a load from a visible overlap.
        internal bool CopyDepths(double now,double[] depths){
            if(double.IsNaN(at)||now!=at||depths==null||depths.Length!=Pads)return false;
            for(int i=0;i<Pads;i++)depths[i]=ends[i].Held;
            return true;
        }
        internal void Clear(){
            if(double.IsNaN(at))return;
            prior=current=default(Frame);elapsed=0;partialSeconds=0;at=double.NaN;Generation++;
            clear=null;
            Array.Clear(ends,0,ends.Length);
        }
        internal void Observe(double now,Plumage rig,PlantarSense soles){
            if(!soles.Afferents.AtAnchor(now)){Clear();return;}
            rig.HomePads(levels);
            int bearing=(soles.BearingDigits(0)>0?1:0)|(soles.BearingDigits(1)>0?2:0);
            Observe(now,levels,bearing);
        }
        internal void ObserveGeometry(double now,Plumage rig){
            rig.HomePads(levels);
            Observe(now,levels,null);
        }
        bool Comparing(ref Onset side){
            return current.Armed&&side.Mask!=0&&!side.LoadedAt.HasValue;
        }
        void DeformSide(ref Onset side,int first,PlantarAfferents.TissueStep slice){
            bool compare=Comparing(ref side);
            for(int i=first;i<first+GripMemory.Pads;i++){
                ends[i].Deform(slice);
                if(compare)clear[i].Deform(slice);
            }
        }
        void AdvanceSide(ref Onset side,int first,int slot,PlantarAfferents.TissueStep slice){
            var counts=new Traffic();
            if(Comparing(ref side)){
                // Compare pulses in the same pad and millisecond. Equal
                // totals alone can hide a change of timing or location.
                var absent=new Traffic();
                for(int i=first;i<first+GripMemory.Pads;i++){
                    bool observed=ends[i].Advance(elapsed,slice,ref counts);
                    bool comparison=clear[i].Advance(elapsed,slice,ref absent);
                    if(observed&&comparison)side.Coincident++;
                }
                side.Ticks++;
                side.ClearArrivals+=absent.Arrived;
                side.ClearRelays+=absent.Relayed;
                if(counts.Relayed>0&&side.FirstRelay==0)side.FirstRelay=side.Ticks;
                if(absent.Relayed>0&&side.FirstClearRelay==0)side.FirstClearRelay=side.Ticks;
            }else{
                for(int i=first;i<first+GripMemory.Pads;i++)ends[i].Advance(elapsed,slice,ref counts);
            }
            // Only measured traffic enters the energy and water balance.
            history[slot]=counts;
        }
        internal void Observe(double now,double[] input,int? bearing){
            if(!SensoryTrace.Finite(now)||input==null||input.Length!=Pads||bearing<0||bearing>3){Clear();return;}
            int mask=0;
            for(int i=0;i<Pads;i++){
                if(!(input[i]>=0&&input[i]<=1)){Clear();return;}
                if(input[i]>0)mask|=1<<i;
            }
            if(now<at||now-at>PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance)Clear();
            if(now!=at){
                if(double.IsNaN(at)){
                    origin=now;
                    if(activityDependent||!threshold.Original)
                        for(int i=0;i<Pads;i++)ends[i].Path=new StretchChannel(activityDependent,threshold);
                }
                long end=(long)Math.Floor((now-origin+SensoryTrace.TimeTolerance)/Step);
                while(elapsed<end){
                    var slice=partialSeconds==0?PlantarAfferents.FullStep:
                        new PlantarAfferents.TissueStep(Step-partialSeconds);
                    partialSeconds=0;
                    elapsed++;
                    int slot=2*(int)((elapsed-1)%Window);
                    AdvanceSide(ref current.Working.Left,0,slot,slice);
                    AdvanceSide(ref current.Working.Right,GripMemory.Pads,slot+1,slice);
                }
                // Account for the previous depth up to the observation,
                // before installing the new one. Only complete milliseconds
                // advance membranes, in-flight spikes and metabolic costs.
                double tail=(now-origin)-elapsed*Step;
                if(tail>SensoryTrace.TimeTolerance&&tail>partialSeconds){
                    var slice=new PlantarAfferents.TissueStep(tail-partialSeconds);
                    DeformSide(ref current.Working.Left,0,slice);
                    DeformSide(ref current.Working.Right,GripMemory.Pads,slice);
                    partialSeconds=tail;
                }
                prior=current;
            }
            // A same-time correction replaces the observation and the
            // next held drive. It cannot change the completed intervals.
            for(int i=0;i<Pads;i++){
                if(now==origin)ends[i].Start(input[i],integrated);
                ends[i].Held=input[i];
            }
            current=prior;
            // A fitted foot has a measured shape even when weight is
            // unknown. Preserve the sensory clock and spikes in transit,
            // but never join a pressure onset across that missing reading.
            if(!bearing.HasValue)current=new Frame{Unweighed=mask};
            else if(mask==0&&bearing==0){
                current.Working=default(Pair);current.Armed=true;
                current.Working.Left.ClearAt=current.Working.Right.ClearAt=now;
            }else if(current.Armed){
                const int width=GripMemory.Pads;
                if(!ObserveSide(ref current.Working.Left,now,0,mask&((1<<width)-1),(bearing&1)!=0)||
                    !ObserveSide(ref current.Working.Right,now,width,mask>>width,(bearing&2)!=0))current.Armed=false;
                else if(current.Working.Left.LoadedAt.HasValue&&current.Working.Right.LoadedAt.HasValue){
                    current.Complete=current.Working;current.Armed=false;
                }
            }
            if(bearing.HasValue)current.Unweighed=null;
            at=now;
        }
        bool ObserveSide(ref Onset side,double now,int offset,int mask,bool bearing){
            if(mask==0){
                if(side.Mask!=0||bearing)return false;
                side.ClearAt=now;return true;
            }
            if(side.LoadedAt.HasValue)return true;
            if(side.Mask==0){
                side.Mask=mask;side.ObservedAt=now;
                if(!bearing&&clear==null)clear=new Ending[Pads];
                for(int i=offset;i<offset+GripMemory.Pads;i++){
                    if(!bearing){clear[i]=ends[i];clear[i].Held=0;}
                    side.Emissions-=ends[i].Path.Sent;side.Arrivals-=ends[i].Path.Received;
                    side.Relays-=ends[i].Path.Relayed;
                }
            }
            if(bearing){
                side.LoadedAt=now;
                // Include any older pulses which arrived during this
                // interval. The event times do not identify their cause.
                for(int i=offset;i<offset+GripMemory.Pads;i++){
                    side.Emissions+=ends[i].Path.Sent;side.Arrivals+=ends[i].Path.Received;
                    side.Relays+=ends[i].Path.Relayed;
                }
            }
            return true;
        }
    }
}
