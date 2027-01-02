using Traffic=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            // A continuation at zero receptor current. Copy both paths
            // by value, including queued impulses, relay voltage, transmitter
            // deficits and the activity history of each individual ending.
            // No new mechanical observation or pressure release is implied.
            struct QuietSite {
                Path forward,back;
                readonly double spread,relayGain;
                readonly FootTransmission recovery;

                internal QuietSite(ShearTrace site){
                    forward=site.forward;back=site.back;
                    spread=site.spread;relayGain=site.relayGain;recovery=site.recovery;
                }
                internal bool BelowThreshold(){
                    return forward.BelowThreshold(spread,relayGain)&&back.BelowThreshold(spread,relayGain);
                }
                internal double Advance(ref Traffic signals){
                    int mask;
                    signals.Include(forward.Step(0,recovery,spread,relayGain,out mask));
                    signals.Include(back.Step(0,recovery,spread,relayGain,out mask));
                    return (forward.Missing(spread)+back.Missing(spread))/PlantarAfferents.Use;
                }
            }

            internal sealed partial class ContactTrace {
                sealed partial class QuietTail {
                    readonly QuietSite[] sites;
                    internal double MissingUnits {get;private set;}
                    internal double PreviousUnits {get;private set;}

                    internal QuietTail(ContactTrace trace,Source source){
                        MissingUnits=trace.Missing(Window,source);
                        sites=new QuietSite[source==Source.Combined?4:2];
                        int n=0;
                        if(source!=Source.Traction){
                            sites[n++]=new QuietSite(trace.low);
                            sites[n++]=new QuietSite(trace.high);
                        }
                        if(source!=Source.Pressure){
                            sites[n++]=new QuietSite(trace.strain);
                            sites[n]=new QuietSite(trace.rate);
                        }
                    }

                    // One call per tick on the loaded side, before its draw.
                    internal Traffic Advance(){
                        var events=new Traffic();
                        PreviousUnits=MissingUnits;
                        MissingUnits=0;
                        for(int i=0;i<sites.Length;i++)MissingUnits+=sites[i].Advance(ref events);
                        return events;
                    }
                }
            }
        }
    }
}
