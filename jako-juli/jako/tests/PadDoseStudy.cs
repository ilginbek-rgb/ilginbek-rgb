using System;

namespace Tunek
{
    public static partial class Checks
    {
        // One-way copy of the installed depths. No additional motor step,
        // prediction or choice. The two accounts each pay for the same
        // hock inputs and exactly one version of the skin stream.
        sealed class PadDoseStudy {
            internal PadOnset Endpoint;
            PadOnset installed;
            HeatWaterBalance.SkinSeries prior,current;
            readonly double[] depths=new double[PlantarAfferents.Pads];
            int flights,timing,counts,more,less;
            int earlier,later,missing,gained,both,neither;
            long longest;
            long oldEmitted,newEmitted,oldRelays,newRelays;
            double change,absolute,heat,water;
            bool shifted;

            internal void Start(PadOnset source,HockAfferents[] joints){
                installed=source;Endpoint=new PadOnset();shifted=false;
                prior=SkinAccount(Endpoint,joints[0],joints[1],8,.001);
                current=SkinAccount(installed,joints[0],joints[1],8,.001);
            }
            void FirstSignal(PadOnset.Onset old,PadOnset.Onset measured){
                if(old.ObservedAt!=measured.ObservedAt||old.ClearAt!=measured.ClearAt||
                    old.LoadedAt!=measured.LoadedAt||old.Mask!=measured.Mask||old.Ticks!=measured.Ticks)
                    throw new Exception("Different geometry or measured bearing");
                if(old.FirstRelay==0){
                    if(measured.FirstRelay==0)neither++;else gained++;
                }else if(measured.FirstRelay==0)missing++;
                else {
                    both++;
                    if(measured.FirstRelay>old.FirstRelay)later++;
                    longest=Math.Max(longest,measured.FirstRelay-old.FirstRelay);
                    if(measured.FirstRelay<old.FirstRelay)earlier++;
                }
            }
            internal void Measure(int frame,double now,PlantarSense soles){
                if(!installed.CopyDepths(now,depths))throw new Exception("No measured geometry");
                int bearing=(soles.BearingDigits(0)>0?1:0)|(soles.BearingDigits(1)>0?2:0);
                Endpoint.Observe(now,depths,bearing);
                if(frame<10||frame%10!=0)return;
                for(int side=0;side<2;side++)for(int t=0;t<250;t++){
                    var a=Endpoint.Tick(t,side);var b=installed.Tick(t,side);
                    oldEmitted+=a.Emitted;newEmitted+=b.Emitted;
                    oldRelays+=a.RelayPulses;newRelays+=b.RelayPulses;
                    if(a.RelayPulses!=b.RelayPulses)shifted=true;
                }
                var x=prior.Read(now);var y=current.Read(now);
                if(x==null||y==null)throw new Exception("Incomplete sensory balance");
                if(frame!=80)return;
                var previous=Endpoint.Latest.Value;var measured=installed.Latest.Value;
                FirstSignal(previous.Left,measured.Left);
                FirstSignal(previous.Right,measured.Right);
                double delta=SkinClosure(y,8,.001)-SkinClosure(x,8,.001);
                if(!NearToe(delta,0)){if(delta>0)more++;else less++;}
                change+=delta;absolute+=Math.Abs(delta);
                heat+=y.Body.StoredJ.Value-x.Body.StoredJ.Value;
                water+=y.Body.WaterChangeMg.Value-x.Body.WaterChangeMg.Value;
                if(x.Signals.Relays!=y.Signals.Relays)counts++;
                if(shifted)timing++;
                flights++;
            }
            internal void Report(){
                Console.WriteLine("    Pad dose flights {0} skin {1}/{2} relay {3}/{4} timing {5} totals {6} higher {7} lower {8}",
                    flights,oldEmitted,newEmitted,oldRelays,newRelays,timing,counts,more,less);
                Console.WriteLine("    Pad dose mean costs {0:E10} absolute {1:E10} stored {2:E10} water {3:E10}",
                    change/flights,absolute/flights,heat/flights,water/flights);
                Console.WriteLine("    Pad first signal both {0} earlier {1} later {2} missing {3} gained {4} neither {5}",
                    both,earlier,later,missing,gained,neither);
                Console.WriteLine("    Pad first peak delay {0} ms",longest);
                Check(both==25&&later==15&&longest==1&&earlier==0&&missing==0&&gained==0&&neither==15,
                    "40 ayaktan 25’inde iki hesapta da yük ölçümüne kadar aktarma atımı var, 15’inde ilk atım 1 ms geç");
                Check(flights==20&&timing==20&&counts==16&&more==0&&less==20&&
                    oldEmitted==9908&&newEmitted==9858&&oldRelays==1794&&newRelays==1772&&
                    NearToe(change/20,-.0082960535574)&&NearToe(heat/20,-.0062179029746)&&
                    NearToe(water/20,.0000020685966958),
                    "Aynı uçuşların deri akımları karşılaştırılırken iki ayrı hesapta da eklem sinyalleri bir kez sayılıyor");
            }
        }
    }
}
