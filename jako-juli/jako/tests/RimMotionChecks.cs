using System;
using System.Windows;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Motion=Tunek.HeatWaterBalance.RoundEntry.RimMotion;

namespace Tunek
{
    public static partial class Checks
    {
        static void RimBoundaryChecks(){
            var zero=new Vector();var x=new Vector(1,0);
            Func<Vector,Motion,Round> touch=(p,motion)=>Round.First(1,p,-x,zero,zero,.5,1,motion,zero,0,0);
            int rejected=0;
            try{touch(x,new Motion(0,0,-1,0));}catch(ArgumentOutOfRangeException){rejected++;}
            try{touch(x,new Motion(0,0,1.1,0));}catch(ArgumentOutOfRangeException){rejected++;}
            try{touch(x,new Motion(0,double.NaN,0,0));}catch(ArgumentOutOfRangeException){rejected++;}
            try{touch(x,new Motion(0,0,.2,double.PositiveInfinity));}catch(ArgumentOutOfRangeException){rejected++;}
            try{touch(x,new Motion(double.NaN,0,0,0));}catch(ArgumentOutOfRangeException){rejected++;}
            var drive=new Motion(.25,2,.5,-2);
            var first=touch(x,drive);var edge=touch(1.5*x,drive);var end=touch(2*x,drive);
            var late=touch(1.5*x,new Motion(.25,2,.75,1e9));
            if(first.Rim!=.25||first.RimTravel!=0||edge.Rim!=1.25||edge.RimTravel!=.375||
                end.Rim!=.25||end.RimTravel!=.75||end.MaterialM!=-end.RimTravel||
                edge.Rim!=late.Rim||edge.MaterialM!=late.MaterialM||
                touch(2.01*x,drive)!=null||touch(new Vector(.5,1),drive)!=null)
                throw new Exception("Spin changed the outline or used a future velocity");
            // A fast drive that stops at first touch can still advance
            // the material by several revolutions. Preserve signed travel.
            double turns=6*Math.PI;
            var spin=touch(2*x,new Motion(0,4*turns,.5,-4*turns));
            if(spin.Rim!=0||!NearToe(spin.MaterialM,-turns))throw new Exception("Lost full turns");
            try{spin.SurfacePhase(0,0);}catch(ArgumentOutOfRangeException){rejected++;}
            try{spin.SurfacePhase(64,1);}catch(ArgumentOutOfRangeException){rejected++;}
            try{spin.SurfacePhase(64,double.NaN);}catch(ArgumentOutOfRangeException){rejected++;}
            foreach(int periods in new[]{1,17,64}){
                if(!NearToe(spin.SurfacePhase(periods,.375),.375))throw new Exception("Full-turn offset");
                // Exactly one metre per revolution. The geometric arc
                // would lose precision if subtracted from the full turn count.
                const double r=1/(2*Math.PI);
                var p=r*new Vector(2,1);var v=r*new Vector(-1,-1);
                Func<double,Round> at=s=>Round.First(r,p,v,zero,zero,0,1,s);
                foreach(double many in new[]{1e12,-1e12})
                    if(!NearToe(at(many).SurfacePhase(periods,.25),at(0).SurfacePhase(periods,.25)))
                        throw new Exception("Texture lost the local offset");
            }
            Check(rejected==8,"Dalın dönmesi dış sınırı değiştirmiyor. Temas sonrası ivme ilk okumaya girmiyor, tam turlar korunuyor");
        }

        static void RimGeometryChecks(){
            RimBoundaryChecks();
            var rng=new Random(412593);
            double speed=0,position=0,energy=0,impulse=0;
            int reversed=0;
            for(int i=0;i<2048;i++){
                double r=.011+.01*rng.NextDouble();
                var start=new Vector(r+.0007+.0007*rng.NextDouble(),0);
                var rail=new Vector(.15,-.05);
                var toe=rail+new Vector(-.26-.12*rng.NextDouble(),.25*rng.NextDouble()-.125);
                var a=new Vector(4,-2);var b=new Vector(-6,5);
                double v=.20*rng.NextDouble()-.1;
                double left=60*rng.NextDouble()-30,right=60*rng.NextDouble()-30;
                var initial=Round.First(r,start,toe,rail,a,.003,.010,v,b,.0025,.0075);
                if(initial==null)throw new Exception("Missing reference touch");
                double t=initial.Time;
                double change=i%5==0?0:i%5==1?t:i%5==2?.010:.010*rng.NextDouble();
                var hit=Round.First(r,start,toe,rail,a,.003,.010,new Motion(v,left,change,right),b,.0025,.0075);
                if(hit.Time!=t||hit.Outward!=initial.Outward||hit.Closing!=initial.Closing||
                    hit.Tangent!=initial.Tangent||hit.NormalSupport!=initial.NormalSupport||
                    hit.TangentSupport!=initial.TangentSupport)
                    throw new Exception("Rotation moved the contact");
                // Independent truncated powers, not the segment recurrence.
                double s=Math.Max(0,t-change);
                double end=v+left*t+(right-left)*s;
                double arc=v*t+.5*(left*t*t+(right-left)*s*s);
                speed=Math.Max(speed,Math.Abs(end-hit.Rim));
                position=Math.Max(position,Math.Abs(arc-hit.RimTravel));
                position=Math.Max(position,Math.Abs(initial.MaterialM+v*t-arc-hit.MaterialM));
                double phase=hit.SurfacePhase(64,.375);
                double reference=.375+(Math.Atan2(Vector.CrossProduct(start,hit.Outward),
                    Vector.Multiply(start,hit.Outward))-arc/r)*32/Math.PI;
                if(!(phase>=0&&phase<1&&Math.Abs(phase-(reference-Math.Floor(reference)))<1e-12))
                    throw new Exception("Misplaced texture at impact");
                if((hit.Tangent-end)*(hit.Tangent-v)<0)reversed++;

                // Equal masses, solid cylinder. Integrate drive torque
                // times angular velocity to the contact. From there on
                // only the impact impulse acts on rotation.
                double work=.5*(left*(v+.5*left*(t-s))*(t-s)+right*(end-.5*right*s)*s);
                var contact=hit.Impact(1,.5,.01025,.4,.25,2,2);
                var before=contact.At(0);var after=contact.At(1);
                speed=Math.Max(speed,Math.Abs(before.RelativeMps-(hit.Tangent-end)));
                double loss=.25*(v*v-after.RimMps*after.RimMps)+work-
                    after.BodyJ-after.SupportJ;
                energy=Math.Max(energy,Math.Abs(loss-after.Loss.EnergyJ));
                impulse=Math.Max(impulse,Math.Abs(after.BodyMps-before.BodyMps+.5*(after.RimMps-end)));
            }
            Console.WriteLine("    Rim max speed {0:E4} travel {1:E4} work {2:E4} impulse {3:E4} reversed {4}",
                speed,position,energy,impulse,reversed);
            Check(speed<1e-12&&position<1e-12&&energy<1e-12&&impulse<1e-12&&reversed>0,
                "2.048 hareketli dalda dönüşün yaptığı iş, sürtünme kaybı, açısal itki ve yüzeyin aldığı yol ayrı hesapla uyuşuyor");
        }
    }
}
