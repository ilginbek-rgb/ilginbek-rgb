using System;
using Traffic=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Detached contact comparison. Both the held and the continuous
        // calculation deliver one pair of membrane drives per millisecond.
        internal sealed partial class ShearTrace
        {
            const double Dt=PlantarAfferents.Step,Tissue=PlantarAfferents.TissueTime;
            const double Membrane=PlantarAfferents.MembraneSeconds;
            static readonly double Decay=Math.Exp(-Dt/Tissue);
            static readonly double Leak=Math.Exp(-Dt/Membrane);
            static readonly double Factor=Tissue/(Tissue-Membrane);
            static readonly double Weight=Factor*(Decay-Leak)/(1-Leak);
            readonly bool rate;
            readonly FootTransmission recovery;
            readonly double gain,spread,relayGain;
            double strain;
            internal int Ticks {get;private set;}
            // Ordered by sensitivity. Both polarities at this site use
            // the same layout but never share axons or release pools.
            internal struct FibreDelays {
                internal readonly int Low,Middle,High;
                internal FibreDelays(int low,int middle,int high){
                    Low=low;Middle=middle;High=high;
                }
            }
            internal ShearTrace(bool rate,double gain,bool recovery=false,double spread=0,double relayGain=1,
                FibreDelays? delays=null):this(rate,gain,recovery?FootTransmission.FixedRecovery:FootTransmission.Raw,
                    spread,relayGain,delays){}
            internal ShearTrace(bool rate,double gain,FootTransmission path,double spread=0,double relayGain=1,
                FibreDelays? delays=null){
                if(path!=FootTransmission.Raw&&path!=FootTransmission.FixedRecovery&&path!=FootTransmission.ActivityRecovery)
                    throw new ArgumentOutOfRangeException("path");
                if(!(spread>=0&&spread<1))throw new ArgumentOutOfRangeException("spread");
                if(!(relayGain>=.5&&relayGain<=2))throw new ArgumentOutOfRangeException("relayGain");
                Validate(gain,"gain");Finite(2*gain*(1+spread));
                this.spread=spread;this.relayGain=relayGain;
                this.rate=rate;this.gain=gain;this.recovery=path;
                if(delays.HasValue)forward=back=new Path(delays.Value);
            }

            // For a held u and initial x, s(t)=u+(x-u)exp(-t/T).
            // T ds/dt = u-s(t) keeps its sign through this interval.
            // s(t) can cross zero, so integrate each polarity separately.
            // Return constant drives with the same leaky membrane charge.
            internal static double Integrate(double x,double u,bool rate,out double positive,out double negative){
                if(!(x>=-1&&x<=1))throw new ArgumentOutOfRangeException("x");
                if(!(u>=-1&&u<=1))throw new ArgumentOutOfRangeException("u");
                double end=x+(u-x)*(1-Decay);
                double change=(u-x)*Weight;
                double mean=rate?change:u-change;
                positive=Math.Max(0,mean);negative=Math.Max(0,-mean);
                if(!rate&&x*end<0){
                    double zero=Tissue*Math.Log(1-x/u);
                    double a=Math.Exp(-zero/Membrane),b=Math.Exp(-zero/Tissue);
                    double early=(u*(1-a)+(x-u)*Factor*(b-a))*Math.Exp((zero-Dt)/Membrane)/(1-Leak);
                    if(x>0){positive=Math.Max(0,early);negative=Math.Max(0,early-mean);}
                    else{negative=Math.Max(0,-early);positive=Math.Max(0,mean-early);}
                }
                return end;
            }

            // Each ending has its own membrane, refractory period,
            // conduction queue and releasable pool. Convergence happens
            // after release. No averaging of deficits across terminals.
            struct Ending {
                PlantarAfferents.Cell sensor;
                PlantarAfferents.Synapse terminal;
                double activity;
                internal double Missing {get{return terminal.Deficit;}}
                internal double NextWithoutArrival {get{return terminal.WeightedConductance*PlantarAfferents.Retain;}}
                internal Ending(int ms):this(){terminal=new PlantarAfferents.Synapse(ms);}
                internal double Step(double input,FootTransmission recovery,ref Traffic events,ref int mask,int bit){
                    bool fired=sensor.StepCurrent(input);
                    // This trace belongs to one terminal. Only arrivals
                    // there can speed its next recovery. The same release
                    // drives the relay and enters the energy account.
                    double release=recovery==FootTransmission.ActivityRecovery?
                        terminal.Advance(fired,ref activity):terminal.Advance(fired);
                    if(fired)events.Emitted++;
                    if(release>0){events.Arrivals++;mask|=bit;}
                    events.Sum+=release;
                    return recovery==FootTransmission.Raw?terminal.Conductance:terminal.WeightedConductance;
                }
            }
            struct Path {
                Ending middle,low,high;
                PlantarAfferents.Cell relay;
                readonly bool staggered;
                internal double Missing(double spread){
                    return spread==0&&!staggered?3*middle.Missing:low.Missing+middle.Missing+high.Missing;
                }
                // ContactTrace uses the weighted current. In the absence
                // of further arrivals the next drive is the largest left.
                internal bool BelowThreshold(double spread,double gain){
                    double x=middle.NextWithoutArrival;
                    if(spread==0&&!staggered)x*=3;
                    else {x+=low.NextWithoutArrival;x+=high.NextWithoutArrival;}
                    return gain*x<1;
                }
                internal Path(FibreDelays delays):this(){
                    low=new Ending(delays.Low);middle=new Ending(delays.Middle);high=new Ending(delays.High);
                    staggered=delays.Low!=delays.Middle||delays.High!=delays.Middle;
                }
                internal Traffic Step(double input,FootTransmission recovery,double spread,double outputGain,out int mask){
                    var events=new Traffic();
                    mask=0;
                    double drive=middle.Step(input,recovery,ref events,ref mask,2);
                    if(spread==0&&!staggered){
                        // Identical states remain synchronous. Preserve
                        // the original single calculation and triple cost.
                        drive*=3;
                        if(mask!=0)mask=7;
                        events.Emitted*=3;events.Arrivals*=3;events.Sum*=3;
                    }else{
                        // Three independent paths, unchanged total input.
                        drive+=low.Step(input*(1-spread),recovery,ref events,ref mask,1);
                        drive+=high.Step(input*(1+spread),recovery,ref events,ref mask,4);
                    }
                    events.RelayPulses=relay.StepCurrent(outputGain*drive)?1:0;
                    return events;
                }
            }
            Path forward,back;
            // Available immediately after recording the current millisecond.
            // In units of a full release, across both polarities.
            double MissingUnits {get{return (forward.Missing(spread)+back.Missing(spread))/PlantarAfferents.Use;}}
            const int Window=PlantarAfferents.WindowMs;
            readonly Traffic[] plus=new Traffic[Window],minus=new Traffic[Window];
            // Counts alone can conceal a swap between two terminals.
            // Low, middle and high use bits 0..2 for each polarity.
            readonly byte[] arrivals=new byte[Window];
            internal void Observe(double load){
                if(Ticks==Window)throw new InvalidOperationException("Shear window full");
                double a,b;
                strain=Integrate(strain,load,rate,out a,out b);
                Record(a,b);
            }
            void Record(double a,double b){
                int up,down;
                plus[Ticks]=forward.Step(gain*a,recovery,spread,relayGain,out up);
                minus[Ticks]=back.Step(gain*b,recovery,spread,relayGain,out down);
                arrivals[Ticks]=(byte)(up|(down<<3));
                Ticks++;
            }
            internal int ArrivalMask(int tick,bool positive){
                if(tick<1||tick>Ticks)throw new ArgumentOutOfRangeException("tick");
                return (arrivals[tick-1]>>(positive?0:3))&7;
            }
            internal Traffic Read(int tick,bool positive){
                if(tick<1||tick>Ticks)throw new ArgumentOutOfRangeException("tick");
                return (positive?plus:minus)[tick-1];
            }

            Traffic SitesAt(long index,ShearTrace other){
                var sum=plus[index];sum.Include(minus[index]);
                if(other!=null){
                    sum.Include(other.plus[index]);sum.Include(other.minus[index]);
                }
                return sum;
            }

            // Two independent pairs of sites on the same millisecond clock.
            // A late touch has a quiet prefix, never a shorter history.
            internal static FootBalance PairedBalance(ShearTrace left,ShearTrace leftOther,
                ShearTrace right,ShearTrace rightOther,BodyFlux other,double baseline,double energy,double water,
                double emit,double arrival,double relay,double releaseJ,SensoryReserve total,
                RespiratoryLag respiratory,RefillPower power,double share){
                if(!(share>=0&&share<=1))throw new ArgumentOutOfRangeException("share");
                var sites=new[]{left,leftOther,right,rightOther};
                for(int i=0;i<sites.Length;i++){
                    if(sites[i]==null||sites[i].Ticks!=left.Ticks)
                        throw new ArgumentException("Expected four synchronous sites");
                    for(int j=0;j<i;j++)if(sites[j]==sites[i])
                        throw new ArgumentException("Repeated site");
                }
                if(left.Ticks==0)return null;
                return AdvanceFootEvents(0,left.Ticks,null,other,baseline,energy,water,emit,arrival,relay,
                    total,share,null,respiratory,releaseJ,(tick,foot)=>foot==0?
                        left.SitesAt(tick-1,leftOther):right.SitesAt(tick-1,rightOther),
                    availablePower:new RefillPower.Replay(power));
            }

            // Both sites on a foot draw on the same reserve each tick.
            // A relay read a second time for order contributes no new
            // event. Pending impulses are billed only on arrival.
            internal FootBalance Balance(int foot,BodyFlux other,double baseline,double energy,double water,
                double emit,double arrival,double relay,SensoryReserve total,RespiratoryLag respiratory,
                double releaseJ=0,ShearTrace secondSite=null,RefillPower power=null){
                if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
                if(secondSite==this||secondSite!=null&&secondSite.Ticks!=Ticks)
                    throw new ArgumentException("Expected two synchronous sites","secondSite");
                if(Ticks==0)return null;
                return AdvanceFootEvents(0,Ticks,null,other,baseline,energy,water,emit,arrival,relay,
                    total,.5,null,respiratory,releaseJ,(tick,side)=>
                        side==foot?SitesAt(tick-1,secondSite):new Traffic(),
                    availablePower:power==null?null:new RefillPower.Replay(power,foot));
            }
        }
    }
}
