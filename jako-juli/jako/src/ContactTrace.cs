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
            internal sealed partial class ContactTrace {
                internal enum Source { Pressure, Traction, Combined }
                readonly ShearTrace low,high,strain,rate;
                readonly ObliqueContact.DrivenSlip slip;
                readonly double onset;
                readonly double[] pressureMissing=new double[Window],tractionMissing=new double[Window];
                internal ContactTrace(ObliqueContact.DrivenSlip motion,double onsetMs,
                    double scale,double pitch,double width,double phase,double contrast,int samples,
                    double sensitivity,double spread,FibreDelays delays,double pressureGain){
                    if(motion==null)throw new ArgumentNullException("motion");
                    Validate(onsetMs,"onsetMs");Validate(phase,"phase",true);
                    if(onsetMs>=Window)throw new ArgumentOutOfRangeException("onsetMs");
                    if(!(pitch>0&&pitch<=double.MaxValue))throw new ArgumentOutOfRangeException("pitch");
                    if(!(width>0&&width<=pitch))throw new ArgumentOutOfRangeException("width");
                    slip=motion;onset=onsetMs;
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
                        pressureMissing[t]=low.MissingUnits+high.MissingUnits;
                        tractionMissing[t]=strain.MissingUnits+rate.MissingUnits;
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
                // Cumulative mechanical loss through a clock boundary.
                // Keep sub-tick contact onset and truncate at the end of
                // the observed prefix, even if contact is still in progress.
                internal double SlidingLoss(int through){
                    if(through<0||through>Window)throw new ArgumentOutOfRangeException("through");
                    return through<=onset?0:slip.LossAt((through-onset)*Dt);
                }

                // The normal model partitions irreversible loading work
                // at construction. Do not count recoverable strain energy,
                // heat it again on rebound, or spend a cooling equivalent.
                internal double ImpactHeat(int through){
                    if(through<0||through>Window)throw new ArgumentOutOfRangeException("through");
                    if(through<=onset)return 0;
                    var normal=slip.Contact.Normal;
                    double age=(through-onset)*Dt;
                    return age>=normal.Compression?normal.Impact.Dissipation.HeatJ:
                        normal.EnergyAt(age).Loss.HeatJ;
                }

                // The two groups may recover at different rates. Read the
                // sum only after the individual terminals have advanced.
                internal double Missing(int through,Source source){
                    if(through<0||through>Window)throw new ArgumentOutOfRangeException("through");
                    if(source!=Source.Pressure&&source!=Source.Traction&&source!=Source.Combined)
                        throw new ArgumentOutOfRangeException("source");
                    if(through==0)return 0;
                    double p=pressureMissing[through-1],s=tractionMissing[through-1];
                    return source==Source.Pressure?p:source==Source.Traction?s:p+s;
                }
                internal sealed class RecoveryAccount {
                    internal readonly FootBalance Balance;
                    // This future work has not drawn down the energy store
                    // or heated the foot. It covers only observed releases.
                    internal readonly double PendingJ;
                    // The releases and relay spikes resulting from these
                    // impulses have not been priced in PendingJ.
                    internal long InTransit {get{return Balance.Signals.Emissions-Balance.Signals.Arrivals;}}
                    internal readonly QuietLimit? Limit;
                    internal RecoveryAccount(FootBalance balance,double pending,QuietLimit? limit){
                        Balance=balance;PendingJ=pending;Limit=limit;
                    }
                }
                // One opening reserve and one power response, even when
                // pressure and traction arrive on the same millisecond.
                internal FootBalance Balance(Source source,int foot,BodyFlux other,double baseline,
                    double energy,double water,double emit,double arrival,double relay,double releaseJ,
                    SensoryReserve total,RespiratoryLag respiratory,RefillPower power,double heatShare=0,
                    bool includeImpactHeat=false){
                    var account=Account(source,foot,other,baseline,energy,water,emit,arrival,relay,
                        releaseJ,total,respiratory,power,0,heatShare,includeImpactHeat);
                    return account==null?null:account.Balance;
                }
                internal RecoveryAccount Account(Source source,int foot,BodyFlux other,double baseline,
                    double energy,double water,double emit,double arrival,double relay,double releaseJ,
                    SensoryReserve total,RespiratoryLag respiratory,RefillPower power,double recoveryShare,
                    double heatShare=0,bool includeImpactHeat=false,int afterInputMs=0,bool checkLimit=false){
                    if(afterInputMs<0)throw new ArgumentOutOfRangeException("afterInputMs");
                    if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
                    if(!(recoveryShare>=0&&recoveryShare<=1))throw new ArgumentOutOfRangeException("recoveryShare");
                    if(!(heatShare>=0&&heatShare<=1))throw new ArgumentOutOfRangeException("heatShare");
                    // An optional projection, starting from the same
                    // recorded end on each call. Replay the entire supply
                    // history so power and respiratory lag never restart.
                    var tail=afterInputMs>0?new QuietTail(this,source):null;
                    // The caller excludes the selected inputs from the
                    // background dry flow. Sliding has its own fraction.
                    // Neither source is fuel or obligatory evaporation.
                    // An unknown net dry rate stays unknown.
                    Func<long,BodyFlux> environment=null;
                    if(heatShare>0||includeImpactHeat)environment=tick=>{
                        if(tick>Window)return other;
                        int t=(int)tick;
                        var flux=other;
                        double heat=heatShare>0?heatShare*(SlidingLoss(t)-SlidingLoss(t-1)):0;
                        if(includeImpactHeat)heat+=ImpactHeat(t)-ImpactHeat(t-1);
                        flux.DryOutW-=heat/Dt;
                        return flux;
                    };
                    // At each tick, restored = opening + new release - closing.
                    // Recovery precedes arrival. A release cannot pay for
                    // its own restoration on the same tick.
                    Func<long,int,double,double> work=null;
                    if(recoveryShare>0&&releaseJ>0)work=(tick,side,weight)=>{
                        if(side!=foot)return weight;
                        double difference=tick>Window?tail.PreviousUnits-tail.MissingUnits:
                            Missing((int)tick-1,source)-Missing((int)tick,source);
                        double units=weight+recoveryShare*difference;
                        if(units < -1e-10)throw new InvalidOperationException("Negative contact refill");
                        return Math.Max(0,units);
                    };
                    var balance=AdvanceFootEvents(0,Window+(long)afterInputMs,null,other,baseline,energy,water,emit,arrival,relay,
                        total,.5,environment,respiratory,releaseJ,(tick,side)=>
                            side!=foot?new Traffic():tick<=Window?Read((int)tick,source):tail.Advance(),
                        releaseWork:work,availablePower:new RefillPower.Replay(power,foot));
                    if(balance==null)return null;
                    double due=recoveryShare*(tail==null?Missing(Window,source):tail.MissingUnits);
                    double pending=Finite(due*releaseJ).Value;
                    QuietLimit? limit=null;
                    if(checkLimit&&balance.Signals.Emissions==balance.Signals.Arrivals&&other.LatentJPerMg.HasValue){
                        var copy=tail??new QuietTail(this,source);
                        limit=copy.Finish(balance,pending,recoveryShare*releaseJ,total,power,
                            respiratory,energy,water,other.LatentJPerMg.Value);
                    }
                    return new RecoveryAccount(balance,pending,limit);
                }
            }
        }
    }
}
