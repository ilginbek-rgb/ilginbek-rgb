using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent numerical reference, in ms. Solve all three
        // differential equations directly, without exponential kernels
        // or a formula for the time at which the current changes sign.
        struct PadODE {
            internal double Skin,Slow,Charge;
            PadODE Rate(double level){
                return new PadODE{Skin=(level-Skin)/12,Slow=(Skin-Slow)/60,
                    Charge=(Math.Max(0,Skin-Slow)-Charge)/10};
            }
            PadODE Plus(double h,PadODE d){
                return new PadODE{Skin=Skin+h*d.Skin,Slow=Slow+h*d.Slow,Charge=Charge+h*d.Charge};
            }
            void Step(double x,double h){
                var a=Rate(x);
                var b=Plus(h*.5,a).Rate(x);
                var c=Plus(h*.5,b).Rate(x);
                var d=Plus(h,c).Rate(x);
                var next=Plus(h/6,a).Plus(h/3,b).Plus(h/3,c).Plus(h/6,d);
                if(h>1e-5&&(Skin-Slow)*(next.Skin-next.Slow)<0){
                    Step(x,h*.5);Step(x,h*.5);
                }else this=next;
            }
            internal void Hold(double x,double ms){
                if(ms<=0)return;
                int n=(int)Math.Ceiling(16*ms);
                for(int i=0;i<n;i++)Step(x,ms/n);
            }
        }
        static void PadDoseAccuracy(){
            var random=new Random(7034);
            double maximum=0;
            int rise=0,fall=0;
            for(int i=0;i<4096;i++){
                double level=random.NextDouble(),skin=random.NextDouble();
                double slow=i%2==0?Life.Unit(skin+.02*(level-skin)):random.NextDouble();
                double prefix=random.NextDouble()*.09,duration=.001+.999*random.NextDouble();
                var ode=new PadODE{Skin=skin,Slow=slow,Charge=prefix};
                ode.Hold(level,duration);
                double result=new PlantarAfferents.TissueStep(duration*.001).Positive(level,skin,slow,prefix);
                if(skin<slow&&ode.Skin>ode.Slow)rise++;
                if(skin>slow&&ode.Skin<ode.Slow)fall++;
                maximum=Math.Max(maximum,Math.Abs(result-ode.Charge));
            }
            Console.WriteLine("    Pad current RK4 {0:E9} · rising {1} falling {2}",maximum,rise,fall);
            Check(maximum<1e-11&&rise>500&&fall>500,
                "4.096 kısmi sürede artan ve azalan deri akımı bağımsız sayısal çözümle uyuşuyor");
        }

        // Two branches start moving after the same forecast. Measured
        // depth is held forward, with the same fractional delay in both
        // models. A full withdrawal at 200.25 ms tests unloading as well.
        sealed class DoseTotals {
            int paths,shifted,counts,more,less;
            long oldSent,newSent,oldRelay,newRelay;
            double change,absolute,stored,water;
            internal double Difference(int duration,double depth,bool slow,double phase){
                var a=new PadOnset();var b=PadOnset.Integrated();
                var levels=new double[24];
                a.Observe(0,levels,null);b.Observe(0,levels,null);
                var ode=new PadODE();var reference=new StretchChannel();
                var events=new PlantarAfferents.ReleaseWindow[250];
                for(int t=0;t<250;t++){
                    if((t>=50&&t<=150)||t==200){
                        double delay=t==200 ? .25 : phase;
                        ode.Hold(levels[0],delay);
                        levels[0]=t==200?0:BranchDepth(Life.Unit(.5+(t-100.0)/duration),depth,slow);
                        a.Observe((t+delay)*.001,levels,null);
                        b.Observe((t+delay)*.001,levels,null);
                        ode.Hold(levels[0],1-delay);
                    }else ode.Hold(levels[0],1);
                    long sent=reference.Sent,got=reference.Received,relayed=reference.Relayed;
                    events[t].Sum=reference.Advance(12*ode.Charge/(1-Math.Exp(-.1)),t+1);
                    events[t].Emitted=(int)(reference.Sent-sent);
                    events[t].Arrivals=(int)(reference.Received-got);
                    events[t].RelayPulses=(int)(reference.Relayed-relayed);
                    ode.Charge=0;
                }
                a.Observe(.25,levels,null);b.Observe(.25,levels,null);
                bool moved=false;
                for(int t=0;t<250;t++){
                    var x=a.Tick(t,0);var y=b.Tick(t,0);var r=events[t];
                    if(y.Emitted!=r.Emitted||y.Arrivals!=r.Arrivals||y.RelayPulses!=r.RelayPulses||y.Sum!=r.Sum)
                        throw new Exception("Pad membrane disagrees with differential equations at "+t);
                    if(x.RelayPulses!=y.RelayPulses)moved=true;
                }
                if(moved)shifted++;
                var before=SkinBill(a,.25,capacity:8,scaled:.001);
                var after=SkinBill(b,.25,capacity:8,scaled:.001);
                double delta=SkinClosure(after,8,.001)-SkinClosure(before,8,.001);
                if(!NearToe(delta,0)){if(delta>0)more++;else less++;}
                oldSent+=before.Signals.Emissions;newSent+=after.Signals.Emissions;
                oldRelay+=before.Signals.Relays;newRelay+=after.Signals.Relays;
                if(before.Signals.Relays!=after.Signals.Relays)counts++;
                change+=delta;absolute+=Math.Abs(delta);
                stored+=after.Body.StoredJ.Value-before.Body.StoredJ.Value;
                water+=after.Body.WaterChangeMg.Value-before.Body.WaterChangeMg.Value;
                paths++;
                return delta;
            }
            internal void Compare(double phase){
                int speedEffect=0;
                for(int d=10;d<=100;d+=10)for(int k=1;k<=20;k++){
                    double slow=Difference(d,.05*k,true,phase),fast=Difference(d,.05*k,false,phase);
                    if(!NearToe(slow,fast))speedEffect++;
                }
                Console.WriteLine("    Pad dose offset {0} skin {1}/{2} relay {3}/{4} timing {5} totals {6} higher {7} lower {8} speed {9}",
                    phase,oldSent,newSent,oldRelay,newRelay,shifted,counts,more,less,speedEffect);
                Console.WriteLine("    Pad dose mean costs {0:E10} absolute {1:E10} stored {2:E10} water {3:E10}",
                    change/paths,absolute/paths,stored/paths,water/paths);
                bool expected=phase==0?
                    oldSent==10252&&newSent==10248&&oldRelay==2165&&newRelay==2167&&
                    shifted==275&&counts==38&&more==155&&less==138&&speedEffect==160:
                    oldSent==10196&&newSent==10194&&oldRelay==2161&&newRelay==2167&&
                    shifted==280&&counts==26&&more==132&&less==150&&speedEffect==161;
                Check(paths==400&&expected&&absolute+1e-10>=Math.Abs(change),
                    "Hareketli dalda 400 iz · "+phase+" ms kaymayla her iletim ve salım bağımsız çözümle uyuşuyor");
            }
        }
        static void PadDoseClock(){
            var x=new double[24];var blank=new double[24];
            var compact=PadOnset.Integrated();var split=PadOnset.Integrated();
            compact.Observe(0,x,null);split.Observe(0,x,null);
            for(int t=1;t<=220;t++){
                double start=(t+.07)*.001,end=(t+.88)*.001;
                x[0]=t%3==0 ? .45 : 1;
                compact.Observe(start,x,null);compact.Observe(end,blank,null);
                split.Observe(start,x,null);split.Observe(start+.0003,x,null);
                split.Observe(start+.0004,blank,null);split.Observe(start+.0004,x,null);
                split.Observe(end,blank,null);
            }
            compact.Observe(.25,blank,null);split.Observe(.25,blank,null);
            var bill=SkinBill(compact,.25,capacity:8,scaled:.001);
            SameSkinAccount(bill,SkinBill(split,.25,capacity:8,scaled:.001));
            for(int t=0;t<250;t++){
                var a=compact.Tick(t,0);var b=split.Tick(t,0);
                if(a.Emitted!=b.Emitted||a.Arrivals!=b.Arrivals||a.RelayPulses!=b.RelayPulses||a.Sum!=b.Sum)
                    throw new Exception("Equivalent partial readings changed spike timing");
            }
            compact.Observe(.2503,x,null);compact.Observe(.2508,blank,null);
            compact.Observe(.4,blank,null);compact.Observe(.45,blank,null);
            Check(bill.Signals.Relays>0&&compact.ElapsedMs==50&&compact.Read(0).Sent==0,
                "Tekrarlanan ölçümler ve aynı anın düzeltmeleri iletimi değiştirmiyor, kesinti eski akımı temizliyor");
        }
        static void PadDoseChecks(){
            PadDoseAccuracy();
            PadDoseClock();
            ExposureContinuations(true);
            new DoseTotals().Compare(0);
            new DoseTotals().Compare(.75);
        }
    }
}
