using System;
using Traffic=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            // A detached contact on one foot. The pressure sites and the
            // two traction pathways each have six private endings. Sharing
            // starts only at the metabolic account, after transmission.
            internal sealed class ContactTrace {
                internal enum Source { Pressure, Traction, Combined }
                readonly ShearTrace low,high,strain,rate;
                internal ContactTrace(ObliqueContact.DrivenSlip motion,double onsetMs,
                    double scale,double pitch,double width,double phase,double contrast,int samples,
                    double sensitivity,double spread,FibreDelays delays,double pressureGain){
                    if(motion==null)throw new ArgumentNullException("motion");
                    Validate(onsetMs,"onsetMs");Validate(phase,"phase",true);
                    if(onsetMs>=Window)throw new ArgumentOutOfRangeException("onsetMs");
                    if(!(pitch>0&&pitch<=double.MaxValue))throw new ArgumentOutOfRangeException("pitch");
                    if(!(width>0&&width<=pitch))throw new ArgumentOutOfRangeException("width");
                    // The two adjacent sites straddle the centre of contact.
                    phase-=Math.Floor(phase);
                    double a=phase-.5*(width/pitch),b=phase+.5*(width/pitch);
                    var x=new Bands(motion.Contact,scale,pitch,width,a-Math.Floor(a),contrast,samples,motion);
                    var y=new Bands(motion.Contact,scale,pitch,width,b-Math.Floor(b),contrast,samples,motion);
                    var force=new Wave(motion.Contact,scale,motion);
                    const FootTransmission recovery=FootTransmission.ActivityRecovery;
                    low=new ShearTrace(true,sensitivity,recovery,spread,pressureGain,delays);
                    high=new ShearTrace(true,sensitivity,recovery,spread,pressureGain,delays);
                    strain=new ShearTrace(false,sensitivity,recovery,spread,1,delays);
                    rate=new ShearTrace(true,sensitivity,recovery,spread,1,delays);
                    for(int t=0;t<Window;t++){
                        double start=(t-onsetMs)*Dt;
                        low.ObserveBands(x,start);high.ObserveBands(y,start);
                        strain.Observe(force,start);rate.Observe(force,start);
                    }
                }

                // Never use the combined count as a new stimulus. Reading
                // either component is a control on the same recorded pulses.
                internal Traffic Read(int tick,Source source){
                    if(tick<1||tick>Window)throw new ArgumentOutOfRangeException("tick");
                    if(source==Source.Pressure)return low.SitesAt(tick-1,high);
                    if(source==Source.Traction)return strain.SitesAt(tick-1,rate);
                    if(source!=Source.Combined)throw new ArgumentOutOfRangeException("source");
                    var signals=low.SitesAt(tick-1,high);
                    signals.Include(strain.SitesAt(tick-1,rate));
                    return signals;
                }
                // One opening reserve and one power response, even when
                // pressure and traction arrive on the same millisecond.
                internal FootBalance Balance(Source source,int foot,BodyFlux other,double baseline,
                    double energy,double water,double emit,double arrival,double relay,double releaseJ,
                    SensoryReserve total,RespiratoryLag respiratory,RefillPower power){
                    if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
                    return AdvanceFootEvents(0,Window,null,other,baseline,energy,water,emit,arrival,relay,
                        total,.5,null,respiratory,releaseJ,(tick,side)=>
                            side==foot?Read((int)tick,source):new Traffic(),
                        availablePower:new RefillPower.Replay(power,foot));
                }
            }
        }
    }
}
