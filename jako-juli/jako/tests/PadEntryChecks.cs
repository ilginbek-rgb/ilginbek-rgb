using System;
using System.Windows;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Motion=Tunek.HeatWaterBalance.RoundEntry.RimMotion;

namespace Tunek
{
    public static partial class Checks
    {
        static void PadClearanceChecks(){
            const double r=.014,pad=.0025,gap=.0005,T=.024;
            var zero=new Vector();var x=new Vector(1,0);
            Func<Vector,Vector,double,Round> touch=(offset,motion,p)=>Round.First(
                r,offset,motion,zero,zero,T,T,new Motion(),zero,0,0,p);
            int refused=0;
            foreach(double bad in new[]{double.NaN,double.PositiveInfinity,-.00001})
                try{touch(.02*x,-x,bad);}catch(ArgumentOutOfRangeException){refused++;}
            try{touch((r+pad/2)*x,-x,pad);}catch(ArgumentException){refused++;}
            var edge=touch((r+pad)*x,-x,pad);
            var end=touch((r+pad+T)*x,-x,pad);
            var graze=touch(new Vector(.01,r+pad),-x,pad);
            if(refused!=4||edge==null||edge.Time!=0||end==null||!NearToe(end.Time,T)||graze!=null)
                throw new Exception("Invalid pad boundary");
            // A point on the initially closest side of a translating
            // disk clears the wood. A different part of the disk lands.
            var v=new Vector(-.078,.300);
            var start=(r+gap)*x;
            var centre=start+pad*x;
            var point=touch(start,v,0);var hit=touch(centre,v,pad);
            double clearance=Vector.CrossProduct(start,v)/v.Length-r;
            double normal=Vector.CrossProduct(centre,v)/v.Length-(r+pad);
            if(point!=null||hit==null||clearance<=0||normal>=0||(centre+T*v).Length<=r+pad)
                throw new Exception("Missed glancing entry");
            var location=centre+hit.Time*v;
            double projected=Vector.Multiply(location,hit.Outward);
            Console.WriteLine("    Pad glancing free clearance um {0:F6}/{1:F6} time ms {2:F9} speed mm/s {3:F8} arc mm {4:F8}",
                1e6*clearance,1e6*normal,1e3*hit.Time,1e3*hit.Closing,1e3*hit.MaterialM);
            Check(NearToe(hit.Time,.00978481893804)&&NearToe(projected,r+pad)&&
                NearToe(hit.MaterialM,.00250401045556)&&NearToe(hit.Closing,.02338396710046),
                "Aynı açıklıkta en yakın nokta dalı ıskalarken yuvarlak yastığın başka bir noktası yüzeye değiyor");
        }

        // A straight line intersects the inflated circle at the nearer
        // root. Recover both physical surface points independently. Only
        // the wood's radius belongs in the circumferential coordinate.
        static void PadGeometryChecks(){
            PadClearanceChecks();
            var rng=new Random(478173);
            double clock=0,position=0,velocity=0,phase=0;
            int touched=0,missed=0;
            for(int i=0;i<2048;i++){
                double r=.009+.012*rng.NextDouble(),pad=.0005+.003*rng.NextDouble();
                double rho=r+pad,gap=.0002+.001*rng.NextDouble(),angle=2*Math.PI*rng.NextDouble();
                var x=new Vector(Math.Cos(angle),Math.Sin(angle));var y=new Vector(-x.Y,x.X);
                var start=(rho+gap)*x;
                double speed=.08+.2*rng.NextDouble(),along=.8*rng.NextDouble()-.4;
                var relative=along*y-speed*x;
                var branch=new Vector(.4*rng.NextDouble()-.2,.4*rng.NextDouble()-.2);
                // Equal acceleration leaves the relative line unchanged.
                var a=new Vector(2*rng.NextDouble()-1,2*rng.NextDouble()-1);
                const double T=.02;
                double turn=T*rng.NextDouble();
                var rim=new Motion(.05,3,.004,-7);
                var hit=Round.First(r,start,branch+relative,branch,a,turn,T,rim,a,turn,T,pad);
                double b=(rho+gap)*speed,c=gap*(2*rho+gap),disc=b*b-c*relative.LengthSquared;
                double t=disc>0?c/(b+Math.Sqrt(disc)):double.PositiveInfinity;
                if(t>T){
                    if(hit!=null)throw new Exception("Spurious pad contact");
                    missed++;continue;
                }
                if(hit==null)throw new Exception("Missing pad contact");
                touched++;
                clock=Math.Max(clock,Math.Abs(t-hit.Time));
                var offset=start+relative*t;
                var wood=r*hit.Outward;
                var foot=offset-pad*hit.Outward;
                position=Math.Max(position,(wood-foot).Length);
                double delayed=Math.Max(0,t-.004);
                double arc=.05*t+1.5*t*t-5*delayed*delayed;
                double theta=Math.Asin(t*along/rho);
                double reference=.42+64*(theta-arc/r)/(2*Math.PI);
                phase=Math.Max(phase,Math.Abs(hit.SurfacePhase(64,.42)-(reference-Math.Floor(reference))));
                position=Math.Max(position,Math.Abs(hit.MaterialM-r*theta+arc));
                velocity=Math.Max(velocity,Math.Abs(hit.Closing-Math.Sqrt(disc)/rho));
                velocity=Math.Max(velocity,Math.Abs(hit.Tangent-(rho+gap)*along/rho));
                var surface=hit.Impact(1,.5,.01025,.4,.25,2,2).At(0);
                velocity=Math.Max(velocity,Math.Abs(surface.RelativeMps-hit.Tangent+.05+3*t-10*delayed));
            }
            Console.WriteLine("    Pad geometry {0}/{1} max s {2:E4} m {3:E4} m/s {4:E4} cycles {5:E4}",
                touched,missed,clock,position,velocity,phase);
            Check(touched>0&&missed>0&&clock<1e-12&&position<1e-12&&velocity<1e-10&&phase<1e-10,
                "2.048 bağımsız yaklaşmada temas noktaları çakışıyor, kabuk dokusu yalnız dal yarıçapına bağlı");
        }

        // Use the same initial gap at the nearest point. Changing the
        // radius never translates the entire comparison closer to the wood.
        sealed class PadStudy {
            internal readonly PhaseComparison Shape=new PhaseComparison(),Speed=new PhaseComparison(),Aligned=new PhaseComparison();
            int first,changed,flipped,updated,updatedFlip,matched,matchedFlip,slip,opposite;
            double clock,arc,normal;
            internal void Geometry(Round point,Round pad){
                if(pad.Time<point.Time)first++;
                clock+=Math.Abs(point.Time-pad.Time);
                arc+=Math.Abs(point.MaterialM-pad.MaterialM);
                normal+=Math.Abs(point.Closing-pad.Closing);
                if((pad.Tangent-pad.Rim)*(point.Tangent-point.Rim)<0)slip++;
            }
            internal void Read(int bit,ref ToeClockComparison result,HeatWaterBalance.RefillPower law,
                RecontactReading a,RecontactReading b,RecontactReading c,RecontactReading d,RecontactReading aligned,PhaseComparison point){
                var x=PowerAccount(a.Low,a.High,law);var y=PowerAccount(b.Low,b.High,law);
                var z=PowerAccount(c.Low,c.High,law);var w=PowerAccount(d.Low,d.High,law);
                double old=point.Add(a,b,x,y);
                double revised=Speed.Add(c,d,z,w);
                Shape.Add(b,d,y,w);
                Aligned.Add(b,aligned,y,PowerAccount(aligned.Low,aligned.High,law));
                result.Shape.Note(bit,b.Sign,d.Sign);result.Speed.Note(bit,c.Sign,d.Sign);
                result.Aligned.Note(bit,b.Sign,aligned.Sign);
                if(old*revised<0&&Math.Min(Math.Abs(old),Math.Abs(revised))>=.0001)opposite++;
            }
            internal void Compare(ToeClockComparison a,ToeClockComparison b){
                if((a.Shape.Different&b.Shape.Different)==255)changed++;
                if(a.Shape.SameFlip(b.Shape))flipped++;
                if((a.Speed.Different&b.Speed.Different)==255)updated++;
                if(a.Speed.SameFlip(b.Speed))updatedFlip++;
                if((a.Aligned.Different&b.Aligned.Different)==255)matched++;
                if(a.Aligned.SameFlip(b.Aligned))matchedFlip++;
            }
            internal void Summary(int paths,int samples,bool refined){
                Console.WriteLine("    Pad {0} earlier {1} slip {2} mean us {3:F6} arc um {4:F6} closing mm/s {5:F6}",
                    samples,first,slip,1e6*clock/paths,1e6*arc/paths,1000*normal/paths);
                if(refined)Console.WriteLine("    Pad shape {0}/{1} speed {2}/{3} aligned {4}/{5} interaction {6}",
                    changed,flipped,updated,updatedFlip,matched,matchedFlip,opposite);
                foreach(var pair in new[]{Shape,Speed,Aligned}){
                    Console.WriteLine("    Pad {0} {1} pairs {2} changed {3} mJ/kg {4:F8} heat {5:F8} water ng/kg {6:F8}",
                        samples,pair==Shape?"shape":pair==Speed?"speed":"aligned",pair.Total,pair.Orders,1000*pair.Paid/pair.Total,
                        1000*pair.Heat/pair.Total,1e6*pair.Water/pair.Total);
                    if(pair.Total!=paths*8||pair.Arrivals==0||pair.Input==0)
                        throw new Exception("Incomplete pad comparison");
                }
                if(refined)Check(first==paths&&slip==0&&changed==52&&flipped==15&&updated==23&&updatedFlip==8&&
                    opposite==272&&matched<changed&&matchedFlip<flipped&&Aligned.Paid<Shape.Paid,
                    "Yastık şekli ve yaklaşma hızı ayrı karşılaştırıldığında sinyal sırası ve enerji farkı değişebiliyor");
            }
        }
    }
}
