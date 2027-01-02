using System;
using Collision=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent midpoint integration. Apply the impulse to each
        // mass in the ground frame, stopping before either reverses the
        // relative velocity. Integrate both velocities for displacement.
        static void SlipQuadrature(){
            int cases=0,early=0,late=0,free=0;
            double error=0,distance=0;
            const double speed=.3125,c=.01025;
            foreach(double ratio in new[]{.125,1.0,12.0})
            foreach(double e in new[]{0,.25,.5,1.0})
            foreach(double mu in new[]{0,.25,.75})
            foreach(double tangent in new[]{-.31,-.125,-.04,0,.04,.125,.31}){
                const double baseSpeed=-.18;
                var m=new Collision(speed,-.15,ratio,e,c,tangent,baseSpeed,mu,.25,2);
                var mirror=new Collision(speed,-.15,ratio,e,c,-tangent,.65,mu,.25,2);
                double body=tangent+baseSpeed,branch=baseSpeed,slip=0;
                double dt=c/4096,peak=speed*ratio/(1+ratio)*Math.PI/(2*c);
                int ticks=(int)(4096*(1+e));
                for(int i=0;i<ticks;i++){
                    double t=(i+.5)*dt;
                    double f=peak*(i<4096?Math.Sin(t*Math.PI/(2*c)):Math.Cos((t-c)*Math.PI/(2*c*e)));
                    double before=body-branch;
                    double j=Math.Sign(before)*Math.Min(Math.Abs(before)/(1+1/ratio),mu*f*dt);
                    body-=j;branch+=j/ratio;
                    slip+=.5*dt*(before+body-branch);
                    if((i+1)%256!=0)continue;
                    double now=(i+1)*dt;
                    var a=m.At(now);var b=mirror.At(now);
                    error=Math.Max(error,Math.Max(Math.Abs(body-a.BodyMps),Math.Abs(branch-a.SupportMps)));
                    distance=Math.Max(distance,Math.Abs(slip-a.SlipM));
                    if(!NearToe(a.RelativeMps,a.BodyMps-a.SupportMps)||a.RelativeMps*tangent<0||
                        !NearToe(a.BodyJ,.5*(a.BodyMps*a.BodyMps-Math.Pow(tangent+baseSpeed,2)))||
                        !NearToe(a.SupportJ,.5*ratio*(a.SupportMps*a.SupportMps-baseSpeed*baseSpeed))||
                        !NearToe(a.BodyJ+a.SupportJ,-a.Loss.EnergyJ)||
                        !NearToe(a.Loss.EnergyJ,a.Loss.HeatJ+a.Loss.OtherJ)||
                        !NearToe(a.Loss.CoolingEquivalentMg*2,a.Loss.HeatJ)||
                        !NearToe(a.ImpulsePerKg,ratio*(a.SupportMps-baseSpeed))||
                        !NearToe(a.SlipM,-b.SlipM)||!NearToe(a.Loss.EnergyJ,b.Loss.EnergyJ)||
                        !NearToe(a.ShearPerKg,-b.ShearPerKg)||!NearToe(a.ImpulsePerKg,-b.ImpulsePerKg))
                        throw new Exception("Slip, momentum or heat balance");
                }
                var last=m.At(m.Normal.Duration);var coast=m.At(.5);
                if(last.SlipM!=coast.SlipM||coast.ShearPerKg!=0||last.RelativeMps!=coast.RelativeMps||
                    m.Stop.HasValue!=(Math.Abs(tangent)<=mu*speed*(1+e))||
                    m.Stop.HasValue&&(m.Stop<0||m.Stop>m.Normal.Duration||m.At(m.Stop.Value).RelativeMps!=0||
                        m.SampleShear(m.Stop.Value,.5)!=0))throw new Exception("Slide after the contact");
                if(!m.Stop.HasValue)free++;else if(m.Stop>c)late++;else if(m.Stop>0)early++;
                // Integrate independent, uneven bins from before contact
                // through the unloaded tail. Verify each local impulse.
                double start=-.00043,total=0;
                for(int k=0;start<.03;k++){
                    double end=start+.00037*(1+k%7);
                    double impulse=m.SampleShear(start,end)*(end-start);
                    if(!NearToe(impulse,m.At(Math.Max(0,end)).ImpulsePerKg-m.At(Math.Max(0,start)).ImpulsePerKg))
                        throw new Exception("Slip bin straddled a stop");
                    total+=impulse;start=end;
                }
                if(!NearToe(total,last.ImpulsePerKg))throw new Exception("Full shear impulse");
                cases++;
            }
            Console.WriteLine("    Slip {0} early {1} late {2} free {3} · speed {4:E8} travel {5:E8}",
                cases,early,late,free,error,distance);
            Check(cases==252&&early>0&&late>0&&free>0&&error<1e-8&&distance<2e-10,
                "252 eğik temasta hız, kayma, itki ve enerji ayrı hesapla uyuşuyor. Yön değişse de kayıp aynı");
        }

        static void SlipLimits(){
            const double c=.012;
            foreach(double tangent in new[]{0,.0625,.125,.1875,.375}){
                var m=new Collision(.25,0,1,.5,c,tangent,0,.5,1,2);
                double? expected=tangent==0?0:tangent==.0625?c*2/3:tangent==.125?c:
                    tangent==.1875?m.Normal.Duration:(double?)null;
                if(m.Stop.HasValue!=expected.HasValue||expected.HasValue&&!NearToe(m.Stop.Value,expected.Value))
                    throw new Exception("Slip limit at peak or release");
                double start=.000000001;
                if(tangent>0&&(!NearToe(m.At(start).SlipM/start,tangent)||m.At(start).ImpulsePerKg<=0))
                    throw new Exception("Tiny first interval");
            }
            var empty=new Collision(0,.1,1,.5,c,.4,-.3,.5,.5,2);
            if(empty.At(.05).SlipM!=0||empty.At(.05).RelativeMps!=.4||empty.SampleShear(-.1,.2)!=0)
                throw new Exception("No closing motion");
            int rejected=0;
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-1}){
                try{new Collision(.1,0,1,.5,c,.1,0,bad,0,2);}catch(ArgumentOutOfRangeException){rejected++;}
                try{empty.At(bad);}catch(ArgumentOutOfRangeException){rejected++;}
                try{empty.SampleShear(0,bad);}catch(ArgumentOutOfRangeException){rejected++;}
            }
            try{empty.SampleShear(.01,.01);}catch(ArgumentOutOfRangeException){rejected++;}
            Check(rejected==13,"Kaymanın durma sınırları, ilk küçük aralık ve geçersiz süreler ayrı denetleniyor");
        }
    }
}
