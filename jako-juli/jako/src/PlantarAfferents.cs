using System;

namespace Tunek
{
    // Alternative readouts of the same impulses, never concurrent costs.
    internal enum FootTransmission { Raw, FixedRecovery, ActivityRecovery }

    // Private to one observation stream. The inputs are simulated pad loads,
    // not forces in newtons. No anatomical count or measured grey-parrot
    // membrane constant is implied by these engineering parameters.
    internal sealed class PlantarAfferents
    {
        internal const int Pads=2*GripMemory.Pads,WindowMs=250;
        // Indices 0,1,2 retain the original tonic and signed-change paths.
        // Two additional tonic populations share strain, never membrane state.
        internal const int Sensitive=3,Resistant=4,Channels=5;
        internal const int DelayMs=3,DeadMs=4;
        internal const double Step=.001,MaxGap=.125;
        internal const double TissueTime=.012;
        const double ReferenceTime=.060;
        // Integrate a held depth for its actual duration. For coupled
        // tissue the slow reference follows the entire strain trajectory.
        // Adjacent slices at a constant depth compose to one longer slice.
        internal struct TissueStep {
            readonly double skin,adapt,carry;
            readonly double time,leak,fastGain,slowGain;
            const double Scale=ReferenceTime/(ReferenceTime-TissueTime);
            // Convolution with the membrane leak over this slice. Keep
            // both gains even when the slice ends between two ticks.
            internal TissueStep(double seconds){
                if(!(seconds>0&&seconds<=Step))throw new ArgumentOutOfRangeException("seconds");
                time=seconds;
                double fast=Math.Exp(-seconds/TissueTime),slow=Math.Exp(-seconds/ReferenceTime);
                skin=1-fast;
                adapt=1-slow;
                carry=TissueTime/(ReferenceTime-TissueTime)*(skin-adapt);
                leak=Math.Exp(-seconds/MembraneSeconds);
                fastGain=TissueTime/(TissueTime-MembraneSeconds)*(fast-leak);
                slowGain=ReferenceTime/(ReferenceTime-MembraneSeconds)*(slow-leak);
            }
            // For a held depth, strain minus reference is the sum of two
            // decaying exponentials. Its sign can change at most once.
            // Rectify before integration, including the early positive
            // part when the difference crosses zero during unloading.
            internal double Positive(double level,double tissue,double baseline,double prefix){
                double first=tissue-baseline,a=Scale*(tissue-level);
                double last=first*(1-adapt)+a*(adapt-skin);
                double total=first*slowGain+a*(fastGain-slowGain);
                if(first*last<0){
                    double zero=Math.Log(a/(a-first))/(1/TissueTime-1/ReferenceTime);
                    if(zero>0&&zero<time){
                        var head=new TissueStep(zero);
                        double early=(first*head.slowGain+a*(head.fastGain-head.slowGain))*
                            Math.Exp((zero-time)/MembraneSeconds);
                        total=first>0?early:total-early;
                    }
                }
                return leak*prefix+Math.Max(0,total);
            }
            internal void Apply(double level,ref double tissue,ref double baseline,bool coupled=true){
                double before=tissue;
                tissue+=skin*(level-tissue);
                if(coupled)baseline+=adapt*(level-baseline)+carry*(before-level);
                else baseline+=adapt*(tissue-baseline);
            }
        }
        internal static readonly TissueStep FullStep=new TissueStep(Step);
        readonly bool coupled;
        internal PlantarAfferents(){}
        internal PlantarAfferents(bool coupleReference){coupled=coupleReference;}
        internal const double MembraneSeconds=.010;
        static readonly double Leak=1-Math.Exp(-Step/MembraneSeconds);
        internal static readonly double Retain=Math.Exp(-Step/.012);

        // Voltage in threshold units. Delay and reset are measured in ms.
        internal struct Cell
        {
            internal double Voltage;
            internal int Remaining;
            internal bool StepCurrent(double input,double threshold=1){
                if(Remaining>0){Remaining--;return false;}
                Voltage+=(input-Voltage)*Leak;
                if(Voltage<threshold)return false;
                Voltage=0;Remaining=DeadMs;
                return true;
            }
        }
        // Parallel comparison only. The deficit is local to one terminal.
        // 25% use and 80 ms recovery are numerical assumptions. A delayed
        // arrival consumes a fraction of what remained, after the time step.
        internal const double Use=.25;
        static readonly double Unrecovered=ResidualFraction(1);
        // Fixed recovery only, after the last in-flight impulse has arrived.
        internal static double ResidualFraction(int ticks){
            if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
            return Math.Exp(-ticks*Step/.080);
        }
        internal struct Synapse
        {
            internal double Conductance,WeightedConductance;
            double deficit;
            int pending;
            // A zero-initialized terminal always uses DelayMs. Only the
            // isolated shear comparison constructs alternative axons.
            // The queue length cannot change with an impulse in transit.
            readonly int offset;
            internal Synapse(int delayMs):this(){
                // Bit delayMs is the arrival bit, below the sign bit.
                if(delayMs<1||delayMs>30)throw new ArgumentOutOfRangeException("delayMs");
                offset=delayMs-DelayMs;
            }
            internal double Deficit {get{return deficit;}}
            internal double Advance(bool pulse){
                return Advance(pulse,Unrecovered);
            }
            // Same axon and release rule, with an optional activity trace.
            // Only earlier arrivals can aid recovery over the current tick.
            internal double Advance(bool pulse,ref double activity){
                double left;
                double fraction=ActivityRecovery.Residual(1,activity,ActivityRecovery.ExampleGain,out left);
                double weight=Advance(pulse,fraction);
                activity=activity*left+(weight>0?1:0);
                return weight;
            }
            internal double AdvanceWithRecovery(bool pulse,double remaining){
                if(!(remaining>=0&&remaining<=1))throw new ArgumentOutOfRangeException("remaining");
                return Advance(pulse,remaining);
            }
            double Advance(bool pulse,double remaining){
                pending=(pending<<1)|(pulse?1:0);
                int delay=DelayMs+offset;
                int arrived=pending>>delay;
                pending&=(1<<delay)-1;
                Conductance=Conductance*Retain+arrived;
                deficit*=remaining;
                double weight=arrived*(1-deficit);
                deficit+=Use*weight;
                WeightedConductance=WeightedConductance*Retain+weight;
                return weight;
            }
        }

        // Per pad: deformable tissue and a slower reference for the two
        // polarities of change. Per digit: five separate relay cells,
        // each receiving that channel from the three local pads only.
        readonly double[] anchor=new double[Pads],strain=new double[Pads],reference=new double[Pads];
        readonly Cell[] sensors=new Cell[Pads*Channels],relay=new Cell[Pads/3*Channels];
        readonly Synapse[] terminals=new Synapse[Pads*Channels];
        // Second recovery hypothesis, observed at the same delayed arrivals.
        // Activity decays between arrivals. Integrate its effect before the
        // new event contributes. No look-ahead or dependence on UI cadence.
        internal struct ActivityRecovery
        {
            internal const double ExampleGain=.25;
            const double RecoveryMs=80,ActivityMs=40;
            long previousMs;
            double deficit,activity;
            // Fraction of an initial deficit remaining over an interval
            // with no intervening arrival. Activity is local to one ending.
            internal static double Residual(double dt,double initial,double gain,out double left){
                left=Math.Exp(-dt/ActivityMs);
                double area=initial*ActivityMs*(1-left);
                return Math.Exp(-(dt+gain*area)/RecoveryMs);
            }
            internal double Advance(long tick,bool arrived,ref double drive){
                drive*=Retain;
                if(!arrived)return 0;
                double weight=Receive(tick,ExampleGain);
                drive+=weight;
                return weight;
            }
            internal double Receive(long atMs,double gain){
                if(atMs<0||(activity>0&&atMs<=previousMs))throw new ArgumentOutOfRangeException("atMs");
                if(!SensoryTrace.Finite(gain)||gain<0)throw new ArgumentOutOfRangeException("gain");
                double left;
                deficit*=Residual(atMs-previousMs,activity,gain,out left);
                double weight=1-deficit;
                deficit+=Use*weight;
                activity=activity*left+1;
                previousMs=atMs;
                return weight;
            }
        }
        readonly ActivityRecovery[] recent=new ActivityRecovery[Pads*Channels];
        readonly Cell[] weightedRelay=new Cell[Pads/3*Channels];
        // Same input times and decay as the fixed model. A separate membrane
        // and refractory period keep the comparison out of the sensory history.
        readonly double[] activityDrive=new double[Pads*Channels];
        readonly Cell[] activityRelay=new Cell[Pads/3*Channels];
        internal struct ReleaseWindow
        {
            internal int Emitted,Arrivals,RelayPulses,ActivityPulses;
            internal double Sum,ActivitySum;
            internal void Include(ReleaseWindow w){
                Emitted+=w.Emitted;Arrivals+=w.Arrivals;
                Sum+=w.Sum;ActivitySum+=w.ActivitySum;
                RelayPulses+=w.RelayPulses;ActivityPulses+=w.ActivityPulses;
            }
            internal double? ActivityMean {get{return Arrivals==0?(double?)null:ActivitySum/Arrivals;}}
            internal double? Mean {get{return Arrivals==0?(double?)null:Sum/Arrivals;}}
        }
        // Both the observation and its detached continuation integrate
        // all three pads before testing either threshold for this digit.
        static void ReadDigit(double fixedDrive,double activeDrive,
            ref Cell fixedCell,ref Cell activeCell,ref ReleaseWindow w){
            if(fixedCell.StepCurrent(fixedDrive))w.RelayPulses++;
            if(activeCell.StepCurrent(activeDrive))w.ActivityPulses++;
        }
        // Previously emitted impulses still travel during a continuation.
        // Optionally keep the afferents active as pressure changes.
        internal static void Deform(double level,ref double tissue,ref double baseline,bool coupled){
            FullStep.Apply(level,ref tissue,ref baseline,coupled);
        }
        static double PadDrive(int c,double tissue,double baseline){
            if(c==0)return 6*tissue;
            if(c==Sensitive)return 24*tissue;
            if(c==Resistant)return 2.25*tissue;
            return 12*Math.Max(0,c==1?tissue-baseline:baseline-tissue);
        }
        internal bool AtAnchor(double now){
            // An interval mean supplies the tissue drive during that bin.
            // Its endpoint is unknown, even when the bin is one tick wide.
            return !usingMeans&&Current(now)&&now-previous<=SensoryTrace.TimeTolerance;
        }
        // A completed bin suffices for a new constant input. A partial
        // millisecond would mix the old and new loads in one integration.
        internal bool AtTickBoundary(double now){
            return Current(now)&&now-previous<=SensoryTrace.TimeTolerance&&
                Math.Abs(previous-start-ElapsedMs*Step)<=SensoryTrace.TimeTolerance;
        }
        // A hypothetical pressure trace at one pad, measured from a
        // sampled tick. The hold can be zero. The first lower reading is
        // at hold + 1 and the first zero on this ramp is at hold + fall.
        internal struct PressureFall {
            internal readonly int HoldMs,FallMs,EndMs;
            internal PressureFall(int holdMs,int fallMs){
                if(holdMs<0)throw new ArgumentOutOfRangeException("holdMs");
                if(fallMs<1||fallMs>=int.MaxValue-FootTail.UnloadedLimitMs-holdMs)
                    throw new ArgumentOutOfRangeException("fallMs");
                HoldMs=holdMs;FallMs=fallMs;EndMs=holdMs+fallMs;
            }
            internal double Fraction(long age){
                if(age<=HoldMs)return 1;
                return age>=EndMs?0:(EndMs-age)/(double)FallMs;
            }
        }
        // Every measured pad has its own end time. The same schedule
        // can be replayed for a finite window or all the way to silence.
        internal sealed class PadRelease {
            readonly PressureFall[] ramps;
            internal readonly int EndMs;
            PadRelease(PressureFall[] values){
                ramps=values;
                foreach(var r in ramps)EndMs=Math.Max(EndMs,r.EndMs);
            }
            internal static PadRelease From(PressureFall[] values){
                if(values==null||values.Length!=Pads)return null;
                var copy=(PressureFall[])values.Clone();
                foreach(var r in copy)if(r.FallMs==0)return null;
                return new PadRelease(copy);
            }
            internal static PadRelease Feet(PressureFall left,PressureFall right){
                if(left.FallMs==0||right.FallMs==0)return null;
                var a=new PressureFall[Pads];
                for(int i=0;i<Pads;i++)a[i]=i<GripMemory.Pads?left:right;
                return new PadRelease(a);
            }
            internal double Fraction(int pad,long age){return ramps[pad].Fraction(age);}
        }
        internal sealed class FootTail {
            // Three terminals per relay. Even without refractoriness each
            // adds at most one unit per tick. After the last possible
            // arrival this geometric upper bound only decays.
            internal static readonly int QuietLimitMs=DelayMs+1+
                (int)Math.Ceiling(Math.Log(3/(1-Retain))/-Math.Log(Retain));
            // At zero load, tissue falls below 1/64 first. The slow trace
            // is then bounded by 1/64 plus its decaying initial value.
            // Both reference updates give strain at most the adaptation coefficient.
            internal static readonly int UnloadedLimitMs=QuietLimitMs+
                (int)Math.Ceiling(Math.Log(64)*TissueTime/Step)+
                (int)Math.Ceiling(Math.Log(64)*ReferenceTime/Step);
            internal int RisingEmissions {get;private set;}
            internal int FallingEmissions {get;private set;}
            internal bool NoMoreEmissions(){
                if(sensors==null)return true;
                if(load!=null||rampPending)return false;
                // This envelope cannot grow at zero load. Even the most
                // sensitive channel has drive <= 24/32, below threshold.
                for(int i=0;i<Pads;i++)if(tissue[i]>1.0/32||baseline[i]>1.0/32)return false;
                return true;
            }
            internal long LastHighDrive {get;private set;}
            readonly Synapse[] endings;
            readonly Cell[] cells;
            readonly FootTransmission path;
            readonly ActivityRecovery[] recent;
            readonly double[] activityDrive;
            readonly Cell[] sensors;
            readonly double[] load,tissue,baseline,endpoint;
            readonly double anchorTime,duration;
            readonly double[] releaseAnchor;
            readonly PadRelease release;
            readonly long origin;
            bool rampPending;
            internal FootTail(PlantarAfferents source,FootTransmission path,PadRelease schedule)
                :this(source,path:path,unloaded:true){
                if(schedule==null)throw new ArgumentNullException("schedule");
                release=schedule;
                origin=source.ElapsedMs;
                releaseAnchor=(double[])source.anchor.Clone();
                rampPending=true;
            }
            readonly bool coupled;
            internal FootTail(PlantarAfferents source,int transitionMs=0,double[] target=null,
                FootTransmission path=FootTransmission.Raw,bool unloaded=false){
                this.path=path;
                coupled=source.coupled;
                if(transitionMs<0||target!=null&&transitionMs==0||unloaded&&transitionMs!=0)
                    throw new ArgumentOutOfRangeException("transitionMs");
                if(transitionMs>0||unloaded){
                    if(target!=null){
                        if(target.Length!=Pads)throw new ArgumentException("Pad count");
                        endpoint=(double[])target.Clone();
                        foreach(double value in endpoint)
                            if(!(value>=0&&value<=1))throw new ArgumentOutOfRangeException("target");
                    }
                    sensors=(Cell[])source.sensors.Clone();
                    if(!unloaded)load=(double[])source.anchor.Clone();
                    tissue=(double[])source.strain.Clone();
                    baseline=(double[])source.reference.Clone();
                    anchorTime=source.previous-source.start;
                    duration=transitionMs*Step;
                }
                endings=(Synapse[])source.terminals.Clone();
                // Include drive from arrivals before the cut and each
                // relay's own voltage and refractory time at that instant.
                switch(path){
                    case FootTransmission.Raw: cells=(Cell[])source.relay.Clone();break;
                    case FootTransmission.FixedRecovery: cells=(Cell[])source.weightedRelay.Clone();break;
                    case FootTransmission.ActivityRecovery:
                        cells=(Cell[])source.activityRelay.Clone();
                        recent=(ActivityRecovery[])source.recent.Clone();
                        activityDrive=(double[])source.activityDrive.Clone();
                        break;
                    default:throw new ArgumentOutOfRangeException("path");
                }
            }
            internal int RisingMask {get;private set;}
            internal ReleaseWindow Advance(long tick,int foot,bool tonic,bool falling,bool allChannels=false){
                RisingMask=0;
                var w=new ReleaseWindow();
                if(sensors!=null){
                    double part=load==null?1:Life.Unit((tick*Step-anchorTime)/duration);
                    long age=tick-origin;
                    if(release!=null)rampPending=age<release.EndMs;
                    for(int pad=foot*GripMemory.Pads;pad<(foot+1)*GripMemory.Pads;pad++){
                        double level=load==null?0:load[pad]*(1-part);
                        // Each pad deforms separately. A digit still has just
                        // one relay per channel, evaluated after all three pads.
                        if(release!=null)level=releaseAnchor[pad]*release.Fraction(pad,age);
                        if(endpoint!=null)level+=part*endpoint[pad];
                        Deform(level,ref tissue[pad],ref baseline[pad],coupled);
                    }
                }
                for(int digit=foot*Toes;digit<(foot+1)*Toes;digit++){
                    for(int c=tonic||allChannels?0:1;c<=(allChannels?Channels-1:falling?2:1);c++){
                        double drive=0;
                        for(int pad=3*digit;pad<3*digit+3;pad++){
                            int i=pad*Channels+c;
                            bool emitted=sensors!=null&&sensors[i].StepCurrent(PadDrive(c,tissue[pad],baseline[pad]));
                            if(emitted){
                                w.Emitted++;
                                if(c==1)RisingEmissions++;
                                if(c==2)FallingEmissions++;
                            }
                            double weight=endings[i].Advance(emitted);
                            if(weight>0)w.Arrivals++;
                            if(path==FootTransmission.Raw)drive+=endings[i].Conductance;
                            else if(path==FootTransmission.FixedRecovery){
                                w.Sum+=weight;
                                drive+=endings[i].WeightedConductance;
                            }else{
                                w.Sum+=recent[i].Advance(tick,weight>0,ref activityDrive[i]);
                                drive+=activityDrive[i];
                            }
                        }
                        if(load==null&&drive>=1)LastHighDrive=tick;
                        if(!cells[digit*Channels+c].StepCurrent(drive))continue;
                        w.RelayPulses++;
                        if(c==1)RisingMask|=1<<(digit%Toes);
                    }
                }
                return w;
            }
        }
        // A hypothetical zero load from the next bin. Copy one channel
        // of a digit at a time so this needs no per-forecast heap arrays.
        // The membranes, tissue and pending signals all keep evolving.
        struct UnloadedPad {
            double skin,slow;
            Cell sensor;
            Synapse terminal;
            internal UnloadedPad(PlantarAfferents source,int pad,int channel){
                skin=source.strain[pad];slow=source.reference[pad];
                sensor=source.sensors[pad*Channels+channel];
                terminal=source.terminals[pad*Channels+channel];
            }
            internal double Advance(bool coupled,int channel,ref ReleaseWindow w){
                Deform(0,ref skin,ref slow,coupled);
                bool fired=sensor.StepCurrent(PadDrive(channel,skin,slow));
                if(fired)w.Emitted++;
                double weight=terminal.Advance(fired);
                if(weight>0)w.Arrivals++;
                w.Sum+=weight;
                return terminal.Conductance;
            }
        }
        // Only the three fixed channels priced by BurstTiming. This is
        // neither a guaranteed minimum nor a command to release a grip.
        internal ReleaseWindow? IfUnloaded(int foot,int length){
            if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
            if(length<1||length>HeatWaterBalance.BurstMemory.SpanMs)
                throw new ArgumentOutOfRangeException("length");
            if(!valid||ElapsedMs==0)return null;
            var w=new ReleaseWindow();
            for(int d=foot*Toes;d<(foot+1)*Toes;d++)for(int c=0;c<3;c++){
                var a=new UnloadedPad(this,3*d,c);
                var b=new UnloadedPad(this,3*d+1,c);
                var z=new UnloadedPad(this,3*d+2,c);
                var cell=relay[d*Channels+c];
                for(int t=0;t<length;t++){
                    double drive=a.Advance(coupled,c,ref w)+b.Advance(coupled,c,ref w)+
                        z.Advance(coupled,c,ref w);
                    if(cell.StepCurrent(drive))w.RelayPulses++;
                }
            }
            return w;
        }
        // At time t, the earliest new emission is t+1. It cannot reach
        // a relay before t+1+DelayMs. A copy therefore resolves the
        // next DelayMs steps exactly, conditional on continued sampling.
        internal struct RelayPrefix {
            internal int Length,Arrivals,Pulses,FirstMs,FirstDigits;
        }
        internal RelayPrefix? Committed(int foot,int length){
            if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
            if(length<1||length>DelayMs)throw new ArgumentOutOfRangeException("length");
            if(!valid||ElapsedMs<DelayMs)return null;
            // Copy three terminals and one membrane at a time. This also
            // runs at burst onset, so avoid cloning two whole feet here.
            var result=new RelayPrefix{Length=length};
            for(int d=0;d<Toes;d++)for(int c=0;c<3;c++){
                int digit=foot*Toes+d,k=3*digit*Channels+c;
                var a=terminals[k];var b=terminals[k+Channels];var z=terminals[k+2*Channels];
                var cell=relay[digit*Channels+c];
                for(int i=1;i<=length;i++){
                    if(a.Advance(false)>0)result.Arrivals++;
                    if(b.Advance(false)>0)result.Arrivals++;
                    if(z.Advance(false)>0)result.Arrivals++;
                    if(!cell.StepCurrent(a.Conductance+b.Conductance+z.Conductance))continue;
                    result.Pulses++;
                    if(c!=1)continue;
                    if(result.FirstMs==0||i<result.FirstMs){
                        result.FirstMs=i;result.FirstDigits=0;
                    }
                    if(i==result.FirstMs)result.FirstDigits|=1<<d;
                }
            }
            return result;
        }
        // The first step that can depend on unseen pressure. At that
        // point every earlier relay reset is shared by all continuations.
        // Do not iterate these endpoint bounds past the first new arrival.
        internal struct FourthRange {
            internal int MinArrivals,MaxArrivals,MinPulses,MaxPulses;
            internal int RequiredRising,PossibleRising;
        }
        bool NextEmission(int pad,int channel,double pressure){
            double skin=strain[pad],slow=reference[pad];
            Deform(pressure,ref skin,ref slow,coupled);
            var cell=sensors[pad*Channels+channel];
            return cell.StepCurrent(PadDrive(channel,skin,slow));
        }
        bool FourthPulse(int digit,int channel,double pressure,out int count){
            int pad=3*digit,k=pad*Channels+channel;
            var a=terminals[k];var b=terminals[k+Channels];var c=terminals[k+2*Channels];
            var cell=relay[digit*Channels+channel];
            bool x=NextEmission(pad,channel,pressure),y=NextEmission(pad+1,channel,pressure),
                z=NextEmission(pad+2,channel,pressure);
            count=(x?1:0)+(y?1:0)+(z?1:0);
            bool pulse=false;
            for(int i=0;i<=DelayMs;i++){
                a.Advance(i==0&&x);b.Advance(i==0&&y);c.Advance(i==0&&z);
                pulse=cell.StepCurrent(a.Conductance+b.Conductance+c.Conductance);
            }
            return pulse;
        }
        internal FourthRange? FourthStep(int foot){
            if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
            if(!valid||ElapsedMs<DelayMs)return null;
            var result=new FourthRange();
            for(int d=0;d<Toes;d++)for(int c=0;c<3;c++){
                // Tonic and rising drive increase with load. Falling
                // drive decreases. Totals are conservative outer bounds.
                int low,high,digit=foot*Toes+d;
                bool required=FourthPulse(digit,c,c==2?1:0,out low);
                bool possible=FourthPulse(digit,c,c==2?0:1,out high);
                result.MinArrivals+=low;result.MaxArrivals+=high;
                if(required)result.MinPulses++;
                if(possible)result.MaxPulses++;
                if(c!=1)continue;
                if(required)result.RequiredRising|=1<<d;
                if(possible)result.PossibleRising|=1<<d;
            }
            return result;
        }
        internal struct RelayOutlook {
            internal FourthRange? Fourth;
            internal RelayPrefix Prefix;
            internal long? LaterSupport;
            internal double? ByEnd;
        }
        internal RelayOutlook? ProjectUpcoming(){return Project(false);}
        internal RelayOutlook? ProjectWithBounds(){return Project(true);}
        RelayOutlook? Project(bool includeFourth){
            var now=Opposite.Upcoming();
            if(!now.HasValue)return null;
            var o=now.Value;
            var prefix=Committed(o.Foot,o.NearMs);
            if(!prefix.HasValue)return null;
            var result=new RelayOutlook{Prefix=prefix.Value};
            if(result.Prefix.FirstMs!=0)result.ByEnd=1;
            else if(o.Elapsed+o.NearMs==ToeSequence.HorizonMs)result.ByEnd=0;
            else{
                int quiet=o.NearMs;
                if(includeFourth){
                    result.Fourth=FourthStep(o.Foot);
                    var edge=result.Fourth.Value;
                    if(edge.RequiredRising!=0){result.ByEnd=1;return result;}
                    if(edge.PossibleRising==0){
                        quiet++;
                        if(o.Elapsed+quiet==ToeSequence.HorizonMs){result.ByEnd=0;return result;}
                    }
                }
                var later=Opposite.AfterQuiet(quiet).Value;
                result.LaterSupport=later.Support;
                result.ByEnd=later.ByEnd;
            }
            return result;
        }
        // A detached continuation of one channel across the two feet.
        // Copy value types, including each delay line. Counts alone cannot
        // identify which terminal has recovered since its last arrival.
        internal sealed class TerminalCopy {
            readonly Synapse[] fixedRecovery=new Synapse[Pads];
            readonly ActivityRecovery[] alternative=new ActivityRecovery[Pads];
            readonly int[] refractory=new int[Pads];
            readonly double[] drive=new double[Pads];
            readonly Cell[] fixedCells=new Cell[Pads/3],activeCells=new Cell[Pads/3];
            long tick;
            internal TerminalCopy(PlantarAfferents source,int channel){
                if(channel<0||channel>=Channels)throw new ArgumentOutOfRangeException("channel");
                tick=source.ElapsedMs;
                for(int pad=0;pad<Pads;pad++){
                    int i=pad*Channels+channel;
                    fixedRecovery[pad]=source.terminals[i];
                    alternative[pad]=source.recent[i];
                    refractory[pad]=source.sensors[i].Remaining;
                    drive[pad]=source.activityDrive[i];
                }
                for(int digit=0;digit<fixedCells.Length;digit++){
                    int i=digit*Channels+channel;
                    fixedCells[digit]=source.weightedRelay[i];
                    activeCells[digit]=source.activityRelay[i];
                }
            }
            internal ReleaseWindow Advance(int mask){
                if(mask<0||mask>>Pads!=0)throw new ArgumentOutOfRangeException("mask");
                for(int pad=0;pad<Pads;pad++)
                    if((mask&(1<<pad))!=0&&refractory[pad]>0)
                        throw new ArgumentException("Impulse during refractory interval.","mask");
                var total=new ReleaseWindow();
                tick++;
                for(int pad=0;pad<Pads;pad++){
                    bool pulse=(mask&(1<<pad))!=0;
                    if(pulse){total.Emitted++;refractory[pad]=DeadMs;}
                    else if(refractory[pad]>0)refractory[pad]--;
                    double weight=fixedRecovery[pad].Advance(pulse);
                    double response=alternative[pad].Advance(tick,weight>0,ref drive[pad]);
                    if(weight<=0)continue;
                    total.Arrivals++;total.Sum+=weight;
                    total.ActivitySum+=response;
                }
                // Conductance can drive a relay even on a silent tick.
                for(int digit=0;digit<fixedCells.Length;digit++){
                    int p=3*digit;
                    double current=fixedRecovery[p].WeightedConductance+fixedRecovery[p+1].WeightedConductance+
                        fixedRecovery[p+2].WeightedConductance;
                    ReadDigit(current,drive[p]+drive[p+1]+drive[p+2],
                        ref fixedCells[digit],ref activeCells[digit],ref total);
                }
                return total;
            }
        }
        // Keep each completed millisecond separate. Reading a window cannot
        // deplete a terminal or carry roundoff through hours of evictions.
        readonly ReleaseWindow[] releases=new ReleaseWindow[WindowMs*2*Channels];
        // Ticks are numbered from one within each uninterrupted observation.
        // Equal elapsed times across a reset do not name the same data.
        internal long Generation {get;private set;}
        internal ReleaseWindow ReleaseTick(long tick,int foot,int channel){
            if(!valid||tick<=0||tick>ElapsedMs||tick<=ElapsedMs-WindowMs)
                throw new ArgumentOutOfRangeException("tick");
            if(foot<0||foot>=2)throw new ArgumentOutOfRangeException("foot");
            if(channel<0||channel>=Channels)throw new ArgumentOutOfRangeException("channel");
            return releases[((int)((tick-1)%WindowMs)*2+foot)*Channels+channel];
        }
        // Same raw rising relay as Opposite.Tick. Fixed and adapting
        // synapses are separate comparisons, not additional direct pulses.
        internal ReleaseWindow RisingFoot(long tick,int foot){
            return RawFoot(tick,foot,1);
        }
        // Match the channels selected for the foot balance. Near the end
        // of a forecast only the oldest part of the queue may be due.
        internal int? DueFromQueue(int foot,int aheadMs,bool allChannels=false){
            if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
            if(aheadMs<0)throw new ArgumentOutOfRangeException("aheadMs");
            if(!valid||ElapsedMs<DelayMs)return null;
            int n=0;
            for(int dt=1;dt<=Math.Min(DelayMs,aheadMs);dt++)
                for(int c=0;c<(allChannels?Channels:3);c++)n+=ReleaseTick(ElapsedMs+dt-DelayMs,foot,c).Emitted;
            return n;
        }
        // Match FootTail. The chosen path always occupies Sum and
        // RelayPulses. Never add both experimental paths to one foot.
        internal ReleaseWindow FootTick(long tick,int foot,int channel,FootTransmission path){
            if(path==FootTransmission.Raw)return RawFoot(tick,foot,channel);
            if(path!=FootTransmission.FixedRecovery&&path!=FootTransmission.ActivityRecovery)
                throw new ArgumentOutOfRangeException("path");
            var w=ReleaseTick(tick,foot,channel);
            bool active=path==FootTransmission.ActivityRecovery;
            return new ReleaseWindow{Emitted=w.Emitted,Arrivals=w.Arrivals,
                Sum=active?w.ActivitySum:w.Sum,RelayPulses=active?w.ActivityPulses:w.RelayPulses};
        }
        internal ReleaseWindow RawFoot(long tick,int foot,int channel){
            var w=ReleaseTick(tick,foot,channel);
            var result=new ReleaseWindow{Emitted=w.Emitted,Arrivals=w.Arrivals};
            int mask=history[((int)((tick-1)%WindowMs)*2+foot)*Channels+channel];
            for(;mask!=0;mask>>=1)result.RelayPulses+=mask&1;
            return result;
        }
        internal ReleaseWindow RisingTick(long tick){
            var a=RisingFoot(tick,0);
            var b=RisingFoot(tick,1);
            a.Emitted+=b.Emitted;a.Arrivals+=b.Arrivals;a.RelayPulses+=b.RelayPulses;
            return a;
        }
        // The last two evicted ticks can still contribute to the first
        // samples inside the window. Keep only the tonic arrival tail.
        HeatWaterBalance.ArrivalTail incoming;
        // A rate comparison in relative units, with no capacity threshold.
        // Refill applies only to earlier costs. A backlog can grow under
        // sustained input. It never limits firing or enters a health score.
        internal const double SupplyPerMs=2,Efficiency=.75;
        double openingDebt;
        // Ordered offsets inside the requested interval. Several digits
        // can fire on the same tick, and a quiet interval has no endpoints.
        internal struct RelayTiming {
            internal int Pulses,ActiveMs;
            internal int? FirstMs,LastMs;
            internal void Add(int ms,int pulses){
                if(pulses==0)return;
                Pulses+=pulses;ActiveMs++;
                if(!FirstMs.HasValue)FirstMs=ms;
                LastMs=ms;
            }
        }
        // The two counts on a single foot can arise from different toes.
        // Never infer bilateral coincidence from the pooled count.
        internal struct FootTiming {
            internal RelayTiming Both;
            internal int Left,Right,JointMs;
            // Normalized inner product of two exponentially filtered trains.
            // Compare only events from the observed window, including the
            // complete decay of each event even at its right edge. A quiet
            // side has no timing to compare. Count multiplicity on each side.
            double l,r,ll,rr,lr;
            int last;
            internal double? Similarity {
                get{return ll>0&&rr>0?(double?)Math.Min(1,lr/Math.Sqrt(ll*rr)):null;}
            }
            internal void Add(int ms,int left,int right){
                if(left==0&&right==0)return;
                double decay=Math.Pow(Retain,ms-last);
                l*=decay;r*=decay;last=ms;
                ll+=left*(2*l+left);rr+=right*(2*r+right);
                lr+=left*r+right*l+left*right;
                l+=left;r+=right;
                Both.Add(ms,left+right);
                Left+=left;Right+=right;
                if(left>0&&right>0)JointMs++;
            }
        }
        internal struct ArrivalTiming {
            internal FootTiming FixedFeet,ActivityFeet;
            internal RelayTiming FixedRelay {get{return FixedFeet.Both;}}
            internal RelayTiming ActivityRelay {get{return ActivityFeet.Both;}}
            internal int Total,Peak,Emitted,InTransit;
            // Each undelivered impulse still has its whole arrival cost.
            // Deferred covers ONLY impulses which have already arrived.
            internal double FutureCost {get{return Deferred+2*InTransit;}}
            // Relative costs for the two feet together. One per emission
            // and two per arrival, spread across three ticks.
            internal double Carried,Deferred,Spent,PeakCost;
            internal int? FirstCostMs;
            internal double OpeningDebt,ClosingDebt,PeakNeed,Replenished;
            internal int? FirstNeedMs;
            internal int OutstandingTicks,LongestRun;
            int run;
            internal void Demand(int ms,double cost){
                double need=ClosingDebt+cost;
                if(need>PeakNeed){PeakNeed=need;FirstNeedMs=ms;}
                Replenished+=Math.Min(ClosingDebt,SupplyPerMs*Efficiency);
                ClosingDebt=AfterSupply(ClosingDebt,cost);
                if(ClosingDebt>0){
                    OutstandingTicks++;
                    LongestRun=Math.Max(LongestRun,++run);
                }else run=0;
            }
            internal int Nominal {get{return Emitted+2*Total;}}
            internal int? FirstPeakMs;
            internal double? PeakToMean {
                get{return Total==0?(double?)null:(double)WindowMs*Peak/Total;}
            }
        }
        static double AfterSupply(double debt,double cost){
            return Math.Max(0,debt-SupplyPerMs*Efficiency)+cost;
        }
        // Combine both feet at matching ticks before finding the peak.
        // Read a copy of the tail so repeated display refreshes are inert.
        internal ArrivalTiming? TonicArrivals(double now){
            if(!Ready(now))return null;
            var tail=incoming;
            var timing=new ArrivalTiming{Carried=2*tail.Due,OpeningDebt=openingDebt,ClosingDebt=openingDebt};
            int first=(int)(ElapsedMs%WindowMs);
            for(int i=0;i<WindowMs;i++){
                int slot=((first+i)%WindowMs)*2*Channels;
                var left=releases[slot];var right=releases[slot+Channels];
                timing.FixedFeet.Add(i+1,left.RelayPulses,right.RelayPulses);
                timing.ActivityFeet.Add(i+1,left.ActivityPulses,right.ActivityPulses);
                int count=left.Arrivals+right.Arrivals;
                timing.Total+=count;
                int emitted=left.Emitted+right.Emitted;
                timing.Emitted+=emitted;
                if(i>=WindowMs-DelayMs)timing.InTransit+=emitted;
                double cost=emitted+2*tail.Advance(count);
                timing.Spent+=cost;
                timing.Demand(i+1,cost);
                if(cost>timing.PeakCost){timing.PeakCost=cost;timing.FirstCostMs=i+1;}
                if(count<=timing.Peak)continue;
                timing.Peak=count;timing.FirstPeakMs=i+1;
            }
            timing.Deferred=2*tail.Due;
            return timing;
        }
        internal ReleaseWindow? ReleaseAt(double now,int foot,int channel){
            if(foot<0||foot>=2)throw new ArgumentOutOfRangeException("foot");
            if(channel<0||channel>=Channels)throw new ArgumentOutOfRangeException("channel");
            if(!Ready(now))return null;
            var whole=new ReleaseWindow();
            for(int i=foot*Channels+channel;i<releases.Length;i+=2*Channels)
                whole.Include(releases[i]);
            return whole;
        }
        // Four independent relay bits per foot and channel. Each relay can
        // fire at most once in a millisecond, including simultaneous events.
        const int Toes=4;
        readonly byte[] history=new byte[WindowMs*2*Channels];
        // Three pads per digit. A relay pulse can outlast the pressure
        // sample on its own digit even if another digit still has input.
        // Store only the input mask, on the same clock as relay history.
        readonly byte[] positive=new byte[WindowMs];
        // A pressure onset is an observed zero-to-positive transition on
        // the toe that fired. Zero lag is possible. There may be no unique
        // onset, even when the last input is positive. Consult no tick
        // later than the relay, including when a packet was delivered late.
        internal int? PressureLag(long tick,int foot){
            if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
            const int span=HeatWaterBalance.BurstMemory.SpanMs;
            if(!valid||tick<=span||tick>ElapsedMs||tick-span<=ElapsedMs-WindowMs)return null;
            int slot=(int)((tick-1)%WindowMs);
            int fired=history[(slot*2+foot)*Channels+1]<<(foot*Toes);
            if(fired==0)return null;
            int? lag=null;
            for(int age=0;age<span;age++){
                int prior=slot==0?WindowMs-1:slot-1;
                int starts=fired&positive[slot]&~positive[prior];
                if(starts!=0){
                    if(starts!=fired||lag.HasValue)return null;
                    lag=age;
                }
                slot=prior;
            }
            return lag;
        }
        // Predict the next observed pressure, never an instantaneous grip
        // from an interval mean. One vote per foot and burst. Simultaneous
        // toes contribute a fraction, even when several pads fire together.
        internal sealed class PressureMemory {
            internal struct Estimate {
                internal long Onset,Start,Examples;
                internal int Width,Mask;
                internal double Drop,Prior,Forecast,Observed,SpanMs,Timed;
            }
            sealed class Fit {
                internal long N;
                internal double X,Y,XX,XY;
                double zMean,zz,xz,zy;
                internal void Learn(double x,double y,double span){
                    double z=Math.Log(1+span,2);
                    double dx=x-X,dz=z-zMean;
                    X+=dx/++N;Y+=(y-Y)/N;zMean+=dz/N;
                    XX+=dx*(x-X);XY+=dx*(y-Y);
                    zz+=dz*(z-zMean);xz+=dx*(z-zMean);zy+=dz*(y-Y);
                }
                // Compare equal pressure drops at different times. Remove
                // the part of elapsed time already explained by the drop.
                // Keep the original estimate unclipped until the final sum.
                internal double WithTime(double estimate,double drop,double span){
                    double link=xz/(.25+XX);
                    double slope=(zy-link*XY)/(.25+Math.Max(0,zz-link*xz));
                    double extra=Math.Log(1+span,2)-zMean-link*(drop-X);
                    return Math.Max(0,Math.Min(1,estimate+extra*slope));
                }
            }
            // Index zero is a point observation. Each bin duration has
            // separate evidence. Fit the slope only from completed pairs.
            readonly Fit[] fits=new Fit[126];
            internal Estimate? Pending {get;private set;}
            internal Estimate? Last {get;private set;}
            internal long Compared {get;private set;}
            internal double PriorMse {get;private set;}
            internal double ForecastMse {get;private set;}
            internal double TimedMse {get;private set;}
            internal void Interrupt(){Pending=Last=null;}
            static double Load(double[] input,int digit){
                int first=digit*3;
                return input[first]+input[first+1]+input[first+2];
            }
            internal void Resolve(double[] input,int width){
                if(!Pending.HasValue)return;
                var p=Pending.Value;Pending=null;
                if(width!=p.Width)return;
                int count=0,loaded=0;
                for(int d=0;d<2*Toes;d++)if((p.Mask&(1<<d))!=0){
                    count++;if(Load(input,d)>0)loaded++;
                }
                p.Observed=(double)loaded/count;
                if(p.Examples>0){
                    double a=p.Observed-p.Prior,b=p.Observed-p.Forecast;
                    Compared++;
                    PriorMse+=(a*a-PriorMse)/Compared;
                    ForecastMse+=(b*b-ForecastMse)/Compared;
                    double error=p.Observed-p.Timed;
                    TimedMse+=(error*error-TimedMse)/Compared;
                }
                Last=p;
                fits[width].Learn(p.Drop,p.Observed,p.SpanMs);
            }
            internal void Open(long onset,long start,int firing,int width,double[] before,double[] now,
                double spanMs=0){
                if(!(spanMs>=0)||!SensoryTrace.Finite(spanMs))throw new ArgumentOutOfRangeException("spanMs");
                int mask=0,count=0;
                double drop=0;
                for(int d=0;d<2*Toes;d++)if((firing&(1<<d))!=0){
                    double current=Load(now,d);
                    if(current==0)continue;
                    double previous=Load(before,d);
                    if(previous>current)drop+=(previous-current)/previous;
                    count++;mask|=1<<d;
                }
                if(count==0)return;
                drop/=count;
                var f=fits[width]??(fits[width]=new Fit());
                // A quarter unit of regularisation on the slope only.
                double estimate=f.Y+(drop-f.X)*f.XY/(.25+f.XX);
                Pending=new Estimate{Mask=mask,Width=width,Onset=onset,Start=start,Drop=drop,
                    Examples=f.N,Prior=f.Y,Forecast=Math.Max(0,Math.Min(1,estimate)),SpanMs=spanMs,
                    Timed=f.WithTime(estimate,drop,spanMs)};
            }
        }
        readonly PressureMemory[] persistence={new PressureMemory(),new PressureMemory()};
        internal PressureMemory Persistence(int foot){return persistence[foot];}
        int lastWidth;
        internal struct RelaySupport {
            internal int Rising,WithoutPressure,Interpolated,Means;
            internal int AllRelays,AllWithoutPressure;
            internal double CostWithoutPressure {get{return .5*AllWithoutPressure;}}
        }
        internal RelaySupport? SupportAt(double now,int ticks){
            if(ticks<1||ticks>WindowMs||ticks>ElapsedMs||!Current(now))return null;
            var count=new RelaySupport();
            for(long t=ElapsedMs-ticks;t<ElapsedMs;t++){
                int i=(int)(t%WindowMs);
                for(int foot=0;foot<2;foot++){
                    int slot=(2*i+foot)*Channels;
                    int input=positive[i]>>(foot*Toes);
                    // Exclude the two alternative tonic populations.
                    for(int c=0;c<3;c++){
                        int mask=history[slot+c];
                        for(;mask!=0;mask&=mask-1){
                            bool zero=(mask&-mask&input)==0;
                            count.AllRelays++;
                            if(zero)count.AllWithoutPressure++;
                            if(c!=1)continue;
                            count.Rising++;
                            if(zero)count.WithoutPressure++;
                            if(origins[i]==1)count.Interpolated++;
                            if(origins[i]==2)count.Means++;
                        }
                    }
                }
            }
            return count;
        }
        readonly int[] digitTotals=new int[2*Channels*Toes];
        readonly ToeSequence[] sequences={new ToeSequence(),new ToeSequence()};
        internal ToeSequence Sequence(int foot){return sequences[foot];}
        internal readonly ToeSequence.AcrossFeet Opposite=new ToeSequence.AcrossFeet();
        internal readonly ToeSequence.ChangeForecast Changes=new ToeSequence.ChangeForecast();
        ToeSequence.ChangeForecast.Pair tonicCounts;
        internal readonly HeatWaterBalance.DemandMemory Work=new HeatWaterBalance.DemandMemory();
        readonly HeatWaterBalance.BurstMemory[] bursts={
            new HeatWaterBalance.BurstMemory(),new HeatWaterBalance.BurstMemory()};
        internal HeatWaterBalance.BurstMemory Bursts(int foot){return bursts[foot];}
        internal HeatWaterBalance.ChangeDemand? LastDemand {get;private set;}
        double start,previous;
        bool valid;
        internal long ElapsedMs {get;private set;}
        internal double Strain(int site){return strain[site];}
        internal double Reference(int site){return reference[site];}
        internal double Transmission(int site,int channel){return terminals[site*Channels+channel].Conductance;}
        internal int Pulses(int foot,int channel){
            int offset=(foot*Channels+channel)*Toes,total=0;
            for(int d=0;d<Toes;d++)total+=digitTotals[offset+d];
            return total;
        }
        // The circular buffer is in chronological order only at an
        // exact window boundary. Capture here, before interpolation
        // advances beyond that tick and evicts the earliest responses.
        void CaptureRelays(GripForecast.Sample sample){
            Array.Clear(sample.Profile,0,sample.Profile.Length);
            for(int foot=0;foot<2;foot++){
                int rise=foot*Channels+1,fall=rise+1;
                for(int digit=0;digit<Toes;digit++){
                    int toe=foot*Toes+digit,mask=1<<digit;
                    int up=digitTotals[rise*Toes+digit],down=digitTotals[fall*Toes+digit];
                    int early=0,moment=0,quadratic=0,risingMoment=0;
                    for(int t=0;t<WindowMs;t++){
                        int slot=t*2*Channels;
                        int risePulse=(history[slot+rise]&mask)!=0?1:0;
                        int pulse=risePulse-((history[slot+fall]&mask)!=0?1:0);
                        // Tonic relay, before the two change channels.
                        if((history[slot+rise-1]&mask)!=0)GripPulseProfile.Add(sample.Profile,toe,t);
                        if(t<WindowMs/2)early+=pulse;
                        // Twice the signed distance from the window centre.
                        // Keep this exact even when the two counts cancel.
                        int k=2*t+1-WindowMs;
                        moment+=pulse*k;
                        risingMoment+=risePulse*k;
                        // Signed second moment about the window centre.
                        // Subtract the uniform mean before aggregating.
                        quadratic+=pulse*(3*k*k-(WindowMs*WindowMs-1));
                    }
                    sample.Balance[toe]=up-down;
                    sample.Opposed[toe]=Math.Min(up,down);
                    // Mean of the two channel centres, in half-window
                    // units. A larger count in one channel gives it no
                    // extra weight. A missing channel excludes this toe.
                    int fallingMoment=risingMoment-moment;
                    sample.OpposedTime[toe]=up==0||down==0?0:
                        (risingMoment/(double)up+fallingMoment/(double)down)/(2*WindowMs);
                    sample.Phase[toe]=up-down-2*early;
                    sample.Moment[toe]=moment;
                    sample.Quadratic[toe]=quadratic;
                }
            }
        }
        internal struct DigitWindow
        {
            internal readonly int Pulses;
            // Relative to the open left edge of the last completed window.
            // A quiet relay has zero pulses and no first time.
            internal readonly int? FirstMs;
            internal DigitWindow(int pulses,int? firstMs){Pulses=pulses;FirstMs=firstMs;}
        }
        internal DigitWindow? DigitAt(double now,int foot,int digit,int channel){
            if(foot<0||foot>=2)throw new ArgumentOutOfRangeException("foot");
            if(digit<0||digit>=Toes)throw new ArgumentOutOfRangeException("digit");
            if(channel<0||channel>=Channels)throw new ArgumentOutOfRangeException("channel");
            if(!Ready(now))return null;
            int index=foot*Channels+channel;
            int count=digitTotals[index*Toes+digit];
            if(count==0)return new DigitWindow(0,null);
            int oldest=(int)(ElapsedMs%WindowMs);
            for(int t=0;t<WindowMs;t++){
                int slot=((oldest+t)%WindowMs)*2*Channels;
                if((history[slot+index]&(1<<digit))!=0)return new DigitWindow(count,t+1);
            }
            throw new InvalidOperationException("Relay history lost a digit pulse.");
        }
        internal bool Current(double now){
            return valid&&now>=previous&&now-previous<=MaxGap+SensoryTrace.TimeTolerance;
        }
        internal bool Ready(double now){
            return ElapsedMs>=WindowMs&&Current(now);
        }
        internal void Clear(){
            if(!valid)return;
            valid=false;ElapsedMs=0;Generation++;usingMeans=false;
            incoming=default(HeatWaterBalance.ArrivalTail);openingDebt=0;
            foreach(var sequence in sequences)sequence.Interrupt();
            foreach(var memory in bursts)memory.Interrupt();
            foreach(var memory in persistence)memory.Interrupt();
            lastWidth=0;
            Opposite.Interrupt();Changes.Interrupt();Work.Interrupt();LastDemand=null;tonicCounts=default(ToeSequence.ChangeForecast.Pair);
            Array.Clear(anchor,0,Pads);Array.Clear(strain,0,Pads);Array.Clear(reference,0,Pads);
            Array.Clear(sensors,0,sensors.Length);Array.Clear(relay,0,relay.Length);
            Array.Clear(terminals,0,terminals.Length);Array.Clear(digitTotals,0,digitTotals.Length);
            Array.Clear(history,0,history.Length);Array.Clear(positive,0,positive.Length);
            Array.Clear(weightedRelay,0,weightedRelay.Length);
            Array.Clear(recent,0,recent.Length);
            Array.Clear(activityDrive,0,activityDrive.Length);Array.Clear(activityRelay,0,activityRelay.Length);
            Array.Clear(releases,0,releases.Length);
        }
        // A two-bit summary of tonic relays in a 50 ms interval ending
        // 75 ms before the last completed observation. Do not let the
        // pressure sample that produces the rise supply its own context.
        int PriorTonic(){
            if(ElapsedMs<125)return -1;
            int bits=0;
            for(int age=75;age<125&&bits!=3;age++){
                int slot=(int)((ElapsedMs-1-age)%WindowMs)*2*Channels;
                if(history[slot]!=0)bits|=1;
                if(history[slot+Channels]!=0)bits|=2;
            }
            return bits;
        }
        // Keep the source resolution alongside the last 250 relay ticks.
        // A 1 ms integration grid does not imply 1 ms observations.
        internal struct Sampling {
            internal double WidestMs;
            internal int BetweenPoints,FromMeans;
        }
        readonly double[] widths=new double[WindowMs];
        readonly byte[] origins=new byte[WindowMs];
        bool usingMeans;
        internal bool MeanInput {get{return usingMeans;}}
        internal Sampling? SamplingAt(double now){
            if(!Ready(now))return null;
            var result=new Sampling();
            for(int i=0;i<WindowMs;i++){
                result.WidestMs=Math.Max(result.WidestMs,widths[i]);
                if(origins[i]==1)result.BetweenPoints++;
                if(origins[i]==2)result.FromMeans++;
            }
            return result;
        }
        // One local stream, seeded at a known instant with Observe.
        // A row is the normalized MEAN over its own interval. Validate
        // the entire packet before allowing any row to teach the model.
        // A delivery boundary is not a new pressure observation.
        internal bool ObserveBins(long generation,long after,int widthMs,double[][] means){
            if(!valid||generation!=Generation||after!=ElapsedMs||widthMs<1||widthMs>125||
                means==null||means.Length==0||means.Length>125/widthMs||
                Math.Abs(previous-start-ElapsedMs*Step)>SensoryTrace.TimeTolerance)return false;
            for(int i=0;i<means.Length;i++){
                double[] row=means[i];
                if(row==null||row.Length!=Pads)return false;
                for(int p=0;p<Pads;p++)if(!(row[p]>=0&&row[p]<=1))return false;
                double stamp=start+(after+(i+1)*widthMs)*Step;
                if(!SensoryTrace.Finite(stamp)||Math.Abs(stamp-start-(after+(i+1)*widthMs)*Step)>
                    SensoryTrace.TimeTolerance)return false;
            }
            usingMeans=true;
            for(int i=0;i<means.Length;i++){
                int laterMs=widthMs*(means.Length-1-i);
                Integrate(start+(ElapsedMs+widthMs)*Step,means[i],widthMs,laterMs);
            }
            return true;
        }
        internal void Observe(double now,double[] pressure,GripForecast.Sample grip=null){
            if(grip!=null){grip.Tick=0;grip.StrainAt=double.NaN;}
            if(!SensoryTrace.Finite(now)||pressure==null||pressure.Length!=Pads){Clear();return;}
            for(int i=0;i<Pads;i++)
                if(!(pressure[i]>=0&&pressure[i]<=1)){Clear();return;}
            // A bin mean is not a valid endpoint for point interpolation.
            if(usingMeans&&now==previous)return;
            if(usingMeans||(valid&&(now<previous||now-previous>MaxGap+SensoryTrace.TimeTolerance)))Clear();
            if(!valid||now==start){
                // First contact has no measured onset. Initialise its tissue
                // at equilibrium and wait for an interval before integrating.
                start=previous=now;valid=true;
                Array.Copy(pressure,anchor,Pads);
                Array.Copy(pressure,strain,Pads);Array.Copy(pressure,reference,Pads);
                return;
            }
            Integrate(now,pressure,0,0,grip);
        }
        void Integrate(double now,double[] pressure,int binMs,int laterMs=0,GripForecast.Sample grip=null){
            bool mean=binMs!=0;
            if(now>previous){
                // One grid per continuous stretch, never a new grid per frame.
                // Reconstruct only intervals already bounded by two samples.
                // A bin has an exact integer duration even when the
                // clock origin is too large to subtract timestamps exactly.
                long end=mean?ElapsedMs+binMs:(long)Math.Floor((now-start+SensoryTrace.TimeTolerance)/Step);
                long before=ElapsedMs;
                // Only an actual later sample may settle a prediction.
                // This runs once per point or bin, never per interpolated tick.
                for(int foot=0;foot<2;foot++)persistence[foot].Resolve(pressure,binMs);
                int background=Opposite.MayOpen(end-ElapsedMs)?PriorTonic():-1;
                // Freeze before interpolation. A near-limit sample can span
                // 126 ticks with clock tolerance, evicting the oldest baseline
                // tick before its last reconstructed pressure reaches the ring.
                var prior=tonicCounts;
                long completed=Changes.Completed;
                while(ElapsedMs<end){
                    double at=(ElapsedMs+1)*Step;
                    double part=mean?1:Life.Unit((at-(previous-start))/(now-previous));
                    int index=(int)(ElapsedMs%WindowMs);
                    widths[index]=mean?binMs:(now-previous)/Step;
                    origins[index]=(byte)(mean?2:Math.Abs(at-(now-start))>SensoryTrace.TimeTolerance?1:0);
                    // Only the last tissue step of an actual point
                    // delivery is eligible for a new short forecast.
                    if(grip!=null&&!mean&&ElapsedMs+1==end){
                        grip.StrainAt=now;
                        for(int i=0;i<GripRelay.Toes;i++)
                            grip.PreviousStrain[i]=GripRelay.Share(strain,i);
                    }
                    Advance(pressure,part,ElapsedMs+1==end,background,prior,laterMs);
                    ElapsedMs++;
                    if(grip!=null&&!mean&&ElapsedMs%WindowMs==0){
                        grip.Capture(ElapsedMs,now,(now-start)-at,anchor,pressure,part,strain,reference);
                        CaptureRelays(grip);
                    }
                    int rising=index*2*Channels+1;
                    bool delivered=ElapsedMs==end&&laterMs==0;
                    bursts[0].Tick(this,0,history[rising],positive[index]&15,delivered);
                    bursts[1].Tick(this,1,history[rising+Channels],positive[index]>>Toes,delivered);
                    // Freeze the bill at the exact end of the prediction,
                    // including a deadline in the middle of a sample.
                    if(completed!=Changes.Completed){
                        LastDemand=HeatWaterBalance.ChangeDemand.AtCompletion(this);
                        Work.Complete(this,LastDemand);
                        completed=Changes.Completed;
                    }
                }
                // Use the last two measurements available at delivery.
                // No target can be another bin in an already delivered packet.
                if(laterMs==0&&before<ElapsedMs&&lastWidth==binMs){
                    for(int foot=0;foot<2;foot++){
                        var opened=bursts[foot].Timing.Pending;
                        if(!opened.HasValue||opened.Value.Start!=ElapsedMs)continue;
                        long onset=opened.Value.Onset;
                        int index=(int)((onset-1)%WindowMs);
                        int firing=history[(index*2+foot)*Channels+1]<<(foot*Toes);
                        // Time since the rise plus one earlier sampling
                        // interval. The next point's timestamp is unknown.
                        double age=mean?ElapsedMs-onset:Math.Max(0,(now-start)/Step-onset);
                        double spacing=mean?binMs:(now-previous)/Step;
                        persistence[foot].Open(onset,ElapsedMs,firing,binMs,anchor,pressure,age+spacing);
                        bursts[foot].Timing.LinkPressure(persistence[foot].Pending);
                    }
                }
                lastWidth=binMs;
                // A prediction can only open at the end of a pressure sample.
                if(Changes.Pending.HasValue&&!Work.Pending.HasValue)
                    Work.Open(this,Changes.Pending.Value);
            }
            // Same-time pose corrections replace only the next interval's anchor.
            Array.Copy(pressure,anchor,Pads);previous=now;
        }
        void Send(int index,double current,int slot){
            bool emitted=sensors[index].StepCurrent(current);
            double weight=terminals[index].Advance(emitted);
            double response=recent[index].Advance(ElapsedMs+1,weight>0,ref activityDrive[index]);
            if(!emitted&&weight==0)return;
            int foot=index/(GripMemory.Pads*Channels);
            int k=slot+foot*Channels+index%Channels;
            // Do not bill an in-flight spike as an arrival at the window edge.
            if(emitted)releases[k].Emitted++;
            if(weight==0)return;
            releases[k].Arrivals++;
            releases[k].Sum+=weight;
            releases[k].ActivitySum+=response;
        }
        // Read after this tick's emissions and before advancing the
        // clock. The spike emitted DelayMs ago has already arrived.
        int RisingInFlight(int slot){
            int mask=0;
            for(int i=0;i<DelayMs;i++){
                if(releases[slot+1].Emitted!=0)mask|=1;
                if(releases[slot+Channels+1].Emitted!=0)mask|=2;
                slot-=2*Channels;
                if(slot<0)slot+=releases.Length;
            }
            return mask;
        }
        void Advance(double[] pressure,double part,bool endOfSample,int background,ToeSequence.ChangeForecast.Pair prior,int laterMs){
            int slot=(int)(ElapsedMs%WindowMs)*2*Channels;
            if(ElapsedMs>=WindowMs){
                // Advance the left edge once on eviction, independently of
                // polling. Both the unpaid arrival tail and the previous
                // expenditure awaiting replenishment survive the boundary.
                var left=releases[slot];var right=releases[slot+Channels];
                double cost=left.Emitted+right.Emitted+2*incoming.Advance(left.Arrivals+right.Arrivals);
                openingDebt=AfterSupply(openingDebt,cost);
            }
            for(int i=0;i<2*Channels;i++){
                releases[slot+i]=default(ReleaseWindow);
                int mask=history[slot+i];
                if(mask==0)continue;
                for(int d=0;d<Toes;d++)
                    if((mask&(1<<d))!=0)digitTotals[i*Toes+d]--;
                history[slot+i]=0;
            }
            int present=0;
            for(int i=0;i<Pads;i++){
                double level=usingMeans?pressure[i]:anchor[i]+part*(pressure[i]-anchor[i]);
                if(level>0)present|=1<<(i/3);
                Deform(level,ref strain[i],ref reference[i],coupled);
                // Steady input above 1/gain can reach threshold. A broad
                // overlap keeps a load observable as one population saturates.
                for(int c=0;c<Channels;c++)Send(i*Channels+c,PadDrive(c,strain[i],reference[i]),slot);
            }
            for(int digit=0;digit<Pads/3;digit++){
                for(int c=0;c<Channels;c++){
                    int k=3*digit*Channels+c;
                    double drive=terminals[k].Conductance+terminals[k+Channels].Conductance+
                        terminals[k+2*Channels].Conductance;
                    int channel=(digit/Toes)*Channels+c;
                    double weighted=terminals[k].WeightedConductance+terminals[k+Channels].WeightedConductance+
                        terminals[k+2*Channels].WeightedConductance;
                    double alternative=activityDrive[k]+activityDrive[k+Channels]+activityDrive[k+2*Channels];
                    ReadDigit(weighted,alternative,ref weightedRelay[digit*Channels+c],
                        ref activityRelay[digit*Channels+c],ref releases[slot+channel]);
                    if(!relay[digit*Channels+c].StepCurrent(drive))continue;
                    int toe=digit%Toes;
                    digitTotals[channel*Toes+toe]++;
                    history[slot+channel]|=(byte)(1<<toe);
                }
            }
            positive[slot/(2*Channels)]=(byte)present;
            // Read only the finished millisecond, after all simultaneous spikes.
            for(int foot=0;foot<2;foot++)sequences[foot].Tick(history[slot+foot*Channels+1],endOfSample);
            Opposite.TickDelivered(history[slot+1],history[slot+Channels+1],endOfSample,background,
                endOfSample?RisingInFlight(slot):-1,laterMs);
            int rightSlot=slot+Channels;
            int maskNow=(history[slot+1]!=0?1:0)|(history[rightSlot+1]!=0?2:0)|
                (history[slot+2]!=0?4:0)|(history[rightSlot+2]!=0?8:0);
            int expired=(slot+2*Channels*(WindowMs-ToeSequence.HorizonMs))%releases.Length;
            tonicCounts.Left+=releases[slot].Emitted-releases[expired].Emitted;
            tonicCounts.Right+=releases[rightSlot].Emitted-releases[expired+Channels].Emitted;
            Changes.Tick(maskNow,endOfSample,Emissions(slot),Emissions(rightSlot),prior);
        }
        int Emissions(int offset){
            // Tonic and signed changes. The two alternative tonic
            // thresholds measure the same pressure and are excluded.
            return releases[offset].Emitted+releases[offset+1].Emitted+releases[offset+2].Emitted;
        }
    }
}
