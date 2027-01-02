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
            readonly bool rate,recovery;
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
                FibreDelays? delays=null){
                if(!(spread>=0&&spread<1))throw new ArgumentOutOfRangeException("spread");
                if(!(relayGain>=.5&&relayGain<=2))throw new ArgumentOutOfRangeException("relayGain");
                Validate(gain,"gain");Finite(2*gain*(1+spread));
                this.spread=spread;this.relayGain=relayGain;
                this.rate=rate;this.gain=gain;this.recovery=recovery;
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
                internal Ending(int ms):this(){terminal=new PlantarAfferents.Synapse(ms);}
                internal double Step(double input,bool recovery,ref Traffic events){
                    bool fired=sensor.StepCurrent(input);
                    double release=terminal.Advance(fired);
                    if(fired)events.Emitted++;
                    if(release>0)events.Arrivals++;
                    events.Sum+=release;
                    return recovery?terminal.WeightedConductance:terminal.Conductance;
                }
            }
            struct Path {
                Ending middle,low,high;
                PlantarAfferents.Cell relay;
                readonly bool staggered;
                internal Path(FibreDelays delays):this(){
                    low=new Ending(delays.Low);middle=new Ending(delays.Middle);high=new Ending(delays.High);
                    staggered=delays.Low!=delays.Middle||delays.High!=delays.Middle;
                }
                internal Traffic Step(double input,bool recovery,double spread,double outputGain){
                    var events=new Traffic();
                    double drive=middle.Step(input,recovery,ref events);
                    if(spread==0&&!staggered){
                        // Identical states remain synchronous. Preserve
                        // the original single calculation and triple cost.
                        drive*=3;
                        events.Emitted*=3;events.Arrivals*=3;events.Sum*=3;
                    }else{
                        // Three independent paths, unchanged total input.
                        drive+=low.Step(input*(1-spread),recovery,ref events);
                        drive+=high.Step(input*(1+spread),recovery,ref events);
                    }
                    events.RelayPulses=relay.StepCurrent(outputGain*drive)?1:0;
                    return events;
                }
            }
            Path forward,back;
            const int Window=PlantarAfferents.WindowMs;
            readonly Traffic[] plus=new Traffic[Window],minus=new Traffic[Window];
            internal void Observe(double load){
                if(Ticks==Window)throw new InvalidOperationException("Shear window full");
                double a,b;
                strain=Integrate(strain,load,rate,out a,out b);
                Record(a,b);
            }
            void Record(double a,double b){
                plus[Ticks]=forward.Step(gain*a,recovery,spread,relayGain);
                minus[Ticks]=back.Step(gain*b,recovery,spread,relayGain);
                Ticks++;
            }
            internal Traffic Read(int tick,bool positive){
                if(tick<1||tick>Ticks)throw new ArgumentOutOfRangeException("tick");
                return (positive?plus:minus)[tick-1];
            }

            // Both sites on a foot draw on the same reserve each tick.
            // A relay read a second time for order contributes no new
            // event. Pending impulses are billed only on arrival.
            internal FootBalance Balance(int foot,BodyFlux other,double baseline,double energy,double water,
                double emit,double arrival,double relay,SensoryReserve total,RespiratoryLag respiratory,
                double releaseJ=0,ShearTrace secondSite=null){
                if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
                if(secondSite==this||secondSite!=null&&secondSite.Ticks!=Ticks)
                    throw new ArgumentException("Expected two synchronous sites","secondSite");
                if(Ticks==0)return null;
                return AdvanceFootEvents(0,Ticks,null,other,baseline,energy,water,emit,arrival,relay,
                    total,.5,null,respiratory,releaseJ,(tick,side)=>{
                        if(side!=foot)return new Traffic();
                        var sum=plus[tick-1];sum.Include(minus[tick-1]);
                        if(secondSite!=null){
                            sum.Include(secondSite.plus[tick-1]);sum.Include(secondSite.minus[tick-1]);
                        }
                        return sum;
                    });
            }
        }
    }
}
