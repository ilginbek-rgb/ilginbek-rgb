using System;
using System.Windows;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Shear=Tunek.HeatWaterBalance.ShearTrace;

namespace Tunek
{
    public static partial class Checks
    {
        static void ToeExcursion(){
            const double radius=.014,T=.020;
            var x=new Vector(1,0);var zero=new Vector();
            Func<double,Round> touch=gap=>Round.First(radius,(radius+gap)*x,zero,zero,zero,T,T,0,
                -8*x,T/4,3*T/4);
            // Without impact, both displacement and speed return to
            // zero at T. Compare the first contact only, before any
            // impulse could invalidate that continuation.
            double worst=0;
            for(int i=1;i<=200;i++){
                double gap=i*1e-6;
                var hit=touch(gap);
                if(Round.First(radius,(radius+gap)*x,zero,zero,zero,T,T,0)!=null)
                    throw new Exception("Stationary contact");
                if(i==200){
                    if(hit!=null)throw new Exception("Zero-speed graze");
                    continue;
                }
                double t=i<=100?Math.Sqrt(gap/4):T/2-Math.Sqrt((.0002-gap)/4);
                if(hit==null||Math.Abs(hit.Closing-8*Math.Min(t,T/2-t))>1e-11)
                    throw new Exception("Wrong toe speed");
                worst=Math.Max(worst,Math.Abs(hit.Time-t));
            }
            // Acceleration shared by support and toe cannot change
            // relative motion, even though impact velocities do change.
            var start=new Vector(radius+.0009,0);
            var toe=new Vector(-.21,.12);
            var nominal=Round.First(radius,start,toe,zero,zero,T,T,.06);
            foreach(double cut in new[]{0,.003,nominal.Time,.006,T}){
                var a=new Vector(7,-4);
                var hit=Round.First(radius,start,toe,zero,a,cut,T,.06,a,cut,T);
                var plain=Round.First(radius,start,toe,zero,a,cut,T,.06);
                var idle=Round.First(radius,start,toe,zero,a,cut,T,.06,zero,.001,.005);
                if(plain.Time!=idle.Time||plain.Closing!=idle.Closing||plain.Tangent!=idle.Tangent||
                    plain.MaterialM!=idle.MaterialM)throw new Exception("Inactive toe split the reference path");
                var v=a*(hit.Time-2*Math.Max(0,hit.Time-cut));
                if(Math.Abs(hit.Time-nominal.Time)>1e-12||Math.Abs(hit.MaterialM-nominal.MaterialM)>1e-12||
                    Math.Abs(hit.Closing-nominal.Closing)>1e-11||Math.Abs(hit.Tangent-nominal.Tangent)>1e-11||
                    Math.Abs(hit.NormalSupport+Vector.Multiply(hit.Outward,v))>1e-11||
                    Math.Abs(hit.TangentSupport-Vector.CrossProduct(hit.Outward,v))>1e-11)
                    throw new Exception("Common acceleration changed the relative approach");
            }
            int bad=0;
            Action<Vector,double,double> invalid=(a,l,r)=>Round.First(radius,radius*x,zero,zero,zero,T,T,0,a,l,r);
            try{invalid(x,-1,0);}catch(ArgumentOutOfRangeException){bad++;}
            try{invalid(x,.009,.008);}catch(ArgumentOutOfRangeException){bad++;}
            try{invalid(x,0,T+.001);}catch(ArgumentOutOfRangeException){bad++;}
            try{invalid(x,double.NaN,T);}catch(ArgumentOutOfRangeException){bad++;}
            try{invalid(new Vector(1,double.PositiveInfinity),0,T);}catch(ArgumentOutOfRangeException){bad++;}
            try{invalid(x,0,T);}catch(InvalidOperationException){bad++;}
            Check(worst<1e-12&&bad==6&&touch(.000201)==null,
                "Hız ve konum iki uçta aynı olsa bile arada temas oluşabiliyor. Yüzeye sıfır hızla değmek darbe üretmiyor");
        }

        static void ToeApproachGeometry(){
            ToeExcursion();
            PadGeometryChecks();
            // Reconstruct free initial states from a given crossing.
            // Truncated powers independently integrate both schedules.
            // Over T the relative speed can change by at most 0.15 m/s,
            // less than the chosen normal speed. The earlier point stays
            // outside the tangent line through this contact.
            const double T=.010;
            var rng=new Random(58013);
            double clock=0,velocity=0,arc=0,energy=0;
            for(int i=0;i<2048;i++){
                double angle=2*Math.PI*rng.NextDouble();
                var n=new Vector(Math.Cos(angle),Math.Sin(angle));var j=new Vector(-n.Y,n.X);
                double t=i%13==0?T:.001+.008*rng.NextDouble();
                double r=.009+.016*rng.NextDouble(),rim=.2*rng.NextDouble()-.1;
                double speed=.24+.14*rng.NextDouble(),along=.5*rng.NextDouble()-.25;
                double l=i%5==0?t:i%5==1?0:T*rng.NextDouble();
                double u=i%7==0?l:i%7==1?T:l+(T-l)*rng.NextDouble();
                double turn=i%4==0?l:i%4==1?u:i%4==2?t:T*rng.NextDouble();
                var centre=new Vector(.4*rng.NextDouble()-.2,.4*rng.NextDouble()-.2);
                var a=new Vector(10*rng.NextDouble()-5,10*rng.NextDouble()-5);
                var b=new Vector(10*rng.NextDouble()-5,10*rng.NextDouble()-5);
                double z=Math.Max(t-turn,0),p=Math.Max(t-l,0),q=Math.Max(t-u,0);
                var support=centre+(t-2*z)*a;
                var contact=support-speed*n+along*j;
                var toe=contact-(t-2*p+2*q)*b;
                var start=r*n-t*(toe-centre)+(.5*t*t-z*z)*a-(.5*t*t-p*p+q*q)*b;
                var hit=Round.First(r,start,toe,centre,a,turn,T,rim,b,l,u);
                if(hit==null||(hit.Outward-n).Length>1e-11)throw new Exception("Missed first touch");
                // Translate the entire free path out along the prescribed
                // final normal. Its projected clearance from the contact
                // plane is unchanged. The starting polar angle can move.
                double pad=.001+.0005*(i%6);
                var from=start+pad*n;
                var rounded=Round.First(r,from,toe,centre,a,turn,T,new Round.RimMotion(rim,0,0,0),b,l,u,pad);
                if(rounded==null||(rounded.Outward-n).Length>1e-11||
                    Math.Abs(rounded.Time-t)>1e-12||Math.Abs(rounded.Closing-speed)>1e-11||
                    Math.Abs(rounded.Tangent-along)>1e-11||
                    Math.Abs(rounded.MaterialM+r*Math.Asin(Vector.Multiply(from,j)/from.Length)+rim*t)>1e-12)
                    throw new Exception("Inconsistent pad contact on accelerated path");
                clock=Math.Max(clock,Math.Abs(hit.Time-t));
                arc=Math.Max(arc,Math.Abs(hit.MaterialM+r*Math.Asin(Vector.Multiply(start,j)/start.Length)+rim*t));
                foreach(double d in new[]{hit.Closing-speed,hit.Tangent-along,
                    hit.NormalSupport+Vector.Multiply(support,n),hit.TangentSupport-Vector.Multiply(support,j)})
                    velocity=Math.Max(velocity,Math.Abs(d));
                var impulse=hit.Impact(1,.5,.01025,.4,.25,2,2);
                var normal=impulse.Normal.Impact;var shear=impulse.At(1);
                var exit=-normal.FinalMps*n+shear.BodyMps*j;
                var rail=-normal.SupportFinalMps*n+shear.SupportMps*j;
                double loss=.5*(contact.LengthSquared+support.LengthSquared-exit.LengthSquared-rail.LengthSquared)+
                    .25*(rim*rim-shear.RimMps*shear.RimMps);
                energy=Math.Max(energy,Math.Abs(loss-normal.Dissipation.EnergyJ-shear.Loss.EnergyJ));
                if((exit+rail-contact-support).Length>1e-11)throw new Exception("Impulse used forecast speed");
            }
            Console.WriteLine("    Toe geometry maxima s {0:E4} m/s {1:E4} m {2:E4} J/kg {3:E4}",clock,velocity,arc,energy);
            Check(clock<1e-12&&velocity<1e-11&&arc<1e-12&&energy<1e-11,
                "2.048 bağımsız dal ve parmak hareketinde ilk temas anı, yüzey hızı ve darbe enerjisi tutarlı");
        }

        // Two free toe paths agree in position and velocity at both
        // endpoints. Stop each one at its own first contact on the
        // moving branch. No feedback into the flight or the learned gain.
        struct ToeClockComparison {
            internal int Changes,Positive,Negative;
            internal RimMasks Shape,Speed,Aligned,Split,Free,TurningSpeed,CutSteady,CutChanging;
        }
        static ToeClockComparison[] ToeApproachStudy(int samples,ToeClockComparison[] prior){
            const int clocks=8,all=(1<<clocks)-1;
            const double pitch=.00135,radius=64*pitch/(2*Math.PI),T=.010;
            var power=new HeatWaterBalance.RefillPower(.25,32,FootTickJ);
            var pair=new PhaseComparison();
            var pads=new PadStudy();
            var rolling=new PadTurnStudy();
            var cuts=new DrivenPadStudy();
            int every=0,some=0,agree=0,reverse=0;
            double timing=0,closing=0,tangent=0,material=0;
            int consistent=0,common=0,stable=0;
            var orders=new ToeClockComparison[128];
            for(int run=0;run<8;run++){
                var history=new Shear.RelayGain();GainHistory(8264+run,history,true);
                var rng=new Random(53440+run);
                for(int i=0;i<16;i++){
                    int k=16*run+i;
                    double speed=.20+.13*rng.NextDouble(),along=.06+.12*rng.NextDouble();
                    double time=.004+.003*rng.NextDouble();
                    var start=new Vector(Math.Sqrt(radius*radius-along*along*time*time)+speed*time,0);
                    var centre=new Vector(.15,-.05);var toe=centre+new Vector(-speed,along);
                    double theta=2*Math.PI*rng.NextDouble(),phi=2*Math.PI*rng.NextDouble();
                    var a=4*new Vector(Math.Cos(theta),Math.Sin(theta));
                    var b=8*new Vector(Math.Cos(phi),Math.Sin(phi));
                    double rim=i%2==0?-.06:.06;
                    var first=Round.First(radius,start,toe,centre,a,.003,T,rim);
                    var second=Round.First(radius,start,toe,centre,a,.003,T,rim,b,T/4,3*T/4);
                    const double pad=.0025;
                    var mid=start+new Vector(pad,0);
                    var drive=new Round.RimMotion(rim,0,0,0);
                    var steady=Round.First(radius,mid,toe,centre,a,.003,T,drive,new Vector(),0,0,pad);
                    var revised=Round.First(radius,mid,toe,centre,a,.003,T,drive,b,T/4,3*T/4,pad);
                    if(first==null||second==null||steady==null||revised==null)throw new Exception("Unmatched path");
                    pads.Geometry(second,revised);
                    timing+=Math.Abs(second.Time-first.Time);
                    closing+=Math.Abs(second.Closing-first.Closing);
                    tangent+=Math.Abs(second.Tangent-first.Tangent);
                    material+=Math.Abs(second.MaterialM-first.MaterialM);
                    if((first.Tangent-rim)*(second.Tangent-rim)<0)reverse++;
                    double bounce=.25+.75*rng.NextDouble(),mu=.2+.4*rng.NextDouble(),phase=rng.NextDouble();
                    var plain=first.Impact(1,bounce,.01025,mu,.25,2,2);
                    var varying=second.Impact(1,bounce,.01025,mu,.25,2,2);
                    var steadyLocked=steady.Impact(1,bounce,.01025,mu,.25,2,2);
                    var locked=revised.Impact(1,bounce,.01025,mu,.25,2,2);
                    var matched=revised.Impact(1,bounce,.01025,mu,.25,2,1,1);
                    var free=revised.Impact(1,bounce,.01025,mu,.25,2,2,1);
                    var steadyFree=steady.Impact(1,bounce,.01025,mu,.25,2,2,1);
                    rolling.Geometry(locked,matched,free);
                    // Project the late branch acceleration once. Apply
                    // the same scalar drive to both local tangent planes.
                    cuts.Read(steady,steadyFree,revised,free,-Vector.CrossProduct(revised.Outward,a),
                        phase,samples,history.Value,power,ref orders[k]);
                    for(int h=0;h<clocks;h++){
                        // Shift the observation clock equally on both
                        // paths. Material phase is fixed at the forecast.
                        Func<Round,double,Impact,RecontactReading> sample=(hit,bark,impact)=>{
                            double at=1000*hit.Time+(h+.5)/clocks-.5;
                            var load=new RecontactLoad(impact,at,phase+bark/pitch,samples:samples);
                            return RecontactRecord(null,load,96,at,history.Value,true);
                        };
                        var x=sample(first,first.MaterialM,plain);
                        var y=sample(second,second.MaterialM,varying);
                        var z=sample(steady,steady.MaterialM,steadyLocked);
                        var w=sample(revised,revised.MaterialM,locked);
                        rolling.Read(1<<h,ref orders[k],power,w,sample(revised,revised.MaterialM,matched),
                            sample(revised,revised.MaterialM,free),sample(steady,steady.MaterialM,steadyFree));
                        // Change only the starting texture to restore the
                        // point's patch of bark at the pad's contact time.
                        var samePatch=sample(revised,second.MaterialM,locked);
                        pads.Read(1<<h,ref orders[k],power,x,y,z,w,samePatch,pair);
                        if(x.Sign!=y.Sign)orders[k].Changes|=1<<h;
                        if(x.Sign*y.Sign<0){
                            if(y.Sign>0)orders[k].Positive|=1<<h;
                            else orders[k].Negative|=1<<h;
                        }
                    }
                    var o=orders[k];
                    if(o.Changes==all)every++;
                    if(o.Changes!=0)some++;
                    if(o.Positive==all||o.Negative==all)consistent++;
                    if(prior==null)continue;
                    var old=prior[k];
                    pads.Compare(old,o);rolling.Compare(old,o);cuts.Compare(old,o);
                    if(o.Changes==old.Changes)agree++;
                    if((o.Changes&old.Changes)==all)common++;
                    if((o.Positive&old.Positive)==all||(o.Negative&old.Negative)==all)stable++;
                }
            }
            pads.Summary(orders.Length,samples,prior!=null);
            rolling.Summary(orders.Length,samples,prior!=null);
            cuts.Report(samples);
            Console.WriteLine("    Toe {0} grid 128 pairs mean absolute us {1:F6} mm/s {2:F6}/{3:F6} um {4:F6} reversals {5}",
                samples,1e6*timing/128,1000*closing/128,1000*tangent/128,1e6*material/128,reverse);
            Console.WriteLine("    Toe {0} arrival {1} order {2} flip {3} any {4} all {5} grid match {6} costs {7} mJ/kg {8:F8} heat {9:F8} water ng/kg {10:F8}",
                samples,pair.Arrivals,pair.Orders,pair.Flips,some,every,agree,pair.Input,1000*pair.Paid/pair.Total,
                1000*pair.Heat/pair.Total,1e6*pair.Water/pair.Total);
            Console.WriteLine("    Toe {0} grid constant reversal {1} shared changes at all offsets {2} shared constant reversal {3}",
                samples,consistent,common,stable);
            Check(pair.Total==orders.Length*clocks&&pair.Arrivals>0&&pair.Orders>0&&some>every&&pair.Input>0&&
                pair.Paid>0&&pair.Heat>0&&pair.Water>0&&reverse==0&&consistent>0&&
                (prior==null||agree>96&&common>stable&&stable>0),
                samples+" · Aynı dala yaklaşan parmağın ara hızı duyu iletimini ve yenileme maliyetini değiştirebiliyor. Saatin etkisi ayrı ölçülüyor");
            return orders;
        }
    }
}
