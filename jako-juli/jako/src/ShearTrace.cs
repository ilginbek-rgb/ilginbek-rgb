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
            readonly double gain;
            double strain;
            internal int Ticks {get;private set;}
            internal ShearTrace(bool rate,double gain,bool recovery=false){
                Validate(gain,"gain");Finite(2*gain);
                this.rate=rate;this.gain=gain;this.recovery=recovery;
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

            struct Path {
                // Three synchronized copies of the same ending converge
                // on one relay. Opposite directions never share a queue.
                PlantarAfferents.Cell sensor,relay;
                PlantarAfferents.Synapse terminal;
                internal Traffic Step(double input,bool recovery){
                    bool fired=sensor.StepCurrent(input);
                    double release=terminal.Advance(fired);
                    double drive=recovery?terminal.WeightedConductance:terminal.Conductance;
                    return new Traffic{Emitted=fired?3:0,Arrivals=release>0?3:0,
                        Sum=3*release,RelayPulses=relay.StepCurrent(3*drive)?1:0};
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
                plus[Ticks]=forward.Step(gain*a,recovery);
                minus[Ticks]=back.Step(gain*b,recovery);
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
