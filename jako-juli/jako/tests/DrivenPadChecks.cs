using System;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using PatchRoute=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip.FootprintPath;
using Bands=Tunek.HeatWaterBalance.ShearTrace.Bands;

namespace Tunek
{
    public static partial class Checks
    {
        static void DrivenPadLimits(){
            var m=new Impact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2,0,1);
            var zero=new PatchRoute(new Motion(m,0));
            var a=new Motion(m,4,Motion.DriveLimit.HoldStart);
            var b=new Motion(m,4,Motion.DriveLimit.HoldEnd);
            var first=new PatchRoute(a);var second=new PatchRoute(b);
            double end=m.Normal.Duration;
            if(a.DriveSeconds>=b.DriveSeconds)throw new Exception("No static interval");
            for(int i=0;i<=128;i++){
                double t=end*i/128;
                double from=a.DriveSeconds,to=Math.Max(from,Math.Min(t,b.DriveSeconds));
                // After sticking, acceleration of the patch relative to
                // the wood is -4/5 m/s² until the later drive cut.
                double extra=-.8*(to-from)*(t-.5*(from+to));
                if(!NearToe(zero.At(t),m.FootprintAt(t))||!NearToe(a.SlipAt(t),b.SlipAt(t))||
                    !NearToe(a.LossAt(t),b.LossAt(t))||!NearToe(second.At(t)-first.At(t),extra))
                    throw new Exception("Cut during rolling");
            }
            Console.WriteLine("    Pivot example ms {0:F8} {1:F8} slip um {2:F8} patch um {3:F8} {4:F8}",
                1000*a.DriveSeconds,1000*b.DriveSeconds,1e6*a.SlipAt(end),1e6*first.At(end),1e6*second.At(end));
            Check(second.At(end)<first.At(end)&&b.HoldShear!=0&&a.HoldShear==0,
                "Kayma durduktan sonra çekişin sürmesi yeni kayma kaybı olmadan izin yerini değiştiriyor");

            // A band edge 90 micrometres away. Both patches cross it,
            // but only the later cut returns to the first band.
            var early=new Bands(m,40,.00036,0,.25,.6,driven:a);
            var late=new Bands(m,40,.00036,0,.25,.6,driven:b);
            double p,n;
            Check(first.Count==1&&second.Count==2&&NearToe(second.End(0),.01)&&
                early.Drive(0,.009,true,out p,out n)<0&&late.Drive(0,.009,true,out p,out n)<0&&
                early.Drive(0,.017,true,out p,out n)<0&&late.Drive(0,.017,true,out p,out n)>0,
                "Sabit tutunmadaki yön değişimi ikinci doku geçişinin basınç işaretine yansıyor");

            // Zero friction. The footprint travels out and back while
            // the two surfaces slide in one direction the whole time.
            var free=new Impact(.25,0,1,1,.01,.04,0,0,.25,2,0,0,1,.12);
            var full=new Motion(free,4);
            var arc=new PatchRoute(full);
            int refused=0;
            try{new Bands(free,40,.0004/4097,0,0,1,driven:full);}
            catch(ArgumentOutOfRangeException){refused++;}
            try{arc.At(-.1);}catch(ArgumentOutOfRangeException){refused++;}
            try{arc.SpeedAt(double.NaN);}catch(ArgumentOutOfRangeException){refused++;}
            var band=new Bands(free,40,.0004,0,.25,.6,driven:full);
            Check(refused==3&&arc.Count==2&&NearToe(arc.End(0),.01)&&NearToe(arc.At(1),0)&&
                NearToe(arc.Distance,.0004)&&full.SpeedAt(1)>0&&full.LossJ==0&&
                band.Drive(0,.001,true,out p,out n)>0&&band.Drive(0,.009,true,out p,out n)<0&&
                band.Drive(0,.018,true,out p,out n)>0,
                "İz geri döndüğünde net yol sıfır olsa da iki doku geçişi ve toplam yol korunuyor");
        }

        // In the ground frame only the axle is externally driven.
        // Recover its distance while driven from the integral of the
        // friction impulse. Compare work against all four kinetic terms.
        static double DrivenPadClosure(Motion motion,double mass,double wood,double toe,
            double upper,double lower,double centre,double axle,double drive){
            double t=motion.DriveSeconds,j=motion.Impulse;
            double initial=centre+lower-axle-upper;
            double integral=(t*(initial-.5*drive*t)-motion.SlipAt(t))/(1+toe+(1+wood)/mass);
            double displacement=t*(axle+.5*drive*t)+integral/mass;
            double recoil=drive*t+j/mass;
            double kinetic=-j*(centre-.5*j)+mass*recoil*(axle+.5*recoil)+
                j*(upper+.5*j*wood/mass)-j*(lower-.5*j*toe);
            return Math.Abs(mass*drive*displacement-kinetic-motion.LossJ);
        }

        // Integrate the four velocities with a midpoint friction impulse.
        // Static traction is the impulse remaining after the drive. The
        // contact solver supplies no slip events or spin coefficients.
        static void DrivenPadReference(){
            var rng=new Random(212490);
            const int count=32768;
            int turns=0,multiple=0,held=0;
            double errorX=0,errorV=0,errorD=0,errorI=0,errorJ=0;
            for(int i=0;i<512;i++){
                double mass=.4+2.6*rng.NextDouble();
                double wood=i%7==0?0:3*rng.NextDouble(),toe=.2+2*rng.NextDouble();
                double upper=wood==0?0:.2*(rng.NextDouble()-.5),lower=.4*(rng.NextDouble()-.5);
                double axle=.15,centre=axle+.5*(rng.NextDouble()-.5);
                double mu=i%13==0?0:.15+.5*rng.NextDouble();
                double acc=(i%2==0?1:-1)*(.1+45*rng.NextDouble());
                double v=.17+.16*rng.NextDouble(),e=(i%5)*.25,c=.01025;
                var m=new Impact(v,.25,mass,e,c,centre-axle,axle,mu,.25,2,wood,upper,toe,lower);
                var motion=new Motion(m,acc,(Motion.DriveLimit)(i%3));
                var path=new PatchRoute(motion);
                errorJ=Math.Max(errorJ,DrivenPadClosure(motion,mass,wood,toe,upper,lower,centre,axle,acc));
                if(motion.DriveSeconds<m.Normal.Duration)held++;
                if(path.Count>1)turns++;
                if(path.Count>2)multiple++;
                double x=0,travel=0,impulse=0;
                double dt=c*(1+e)/count,rate=Math.PI/(2*c),gain=1+toe+(1+wood)/mass;
                for(int j=0;j<count;j++){
                    double t=(j+.5)*dt;
                    double force=v*mass/(1+mass)*rate*(t<c?Math.Sin(t*rate):Math.Cos((t-c)*rate/e));
                    double cap=mu*force*dt;
                    double drive=acc*Math.Max(0,Math.Min(dt,motion.DriveSeconds-j*dt));
                    double before=centre-axle-upper;
                    double slip=before+lower,sign=Math.Sign(slip),change=cap*gain;
                    double slowing=change+sign*drive;
                    double after;
                    if(sign!=0&&Math.Abs(slip)>slowing)after=slip-drive-sign*change;
                    else{
                        double spent=sign==0?0:Math.Abs(slip)/slowing;
                        after=-Math.Sign(drive)*Math.Max(0,Math.Abs(drive)-change)*(1-spent);
                    }
                    double push=(slip-after-drive)/gain;
                    impulse+=push;
                    centre-=push;axle+=drive+push/mass;
                    lower-=push*toe;upper+=push*wood/mass;
                    double next=centre-axle-upper;
                    x+=.5*dt*(before+next);
                    travel+=.5*dt*(Math.Abs(before)+Math.Abs(next));
                    if((j+1)%(count/16)!=0)continue;
                    errorX=Math.Max(errorX,Math.Abs(path.At((j+1)*dt)-x));
                    errorV=Math.Max(errorV,Math.Abs(path.SpeedAt((j+1)*dt)-next));
                }
                errorI=Math.Max(errorI,Math.Abs(motion.Impulse-impulse));
                errorD=Math.Max(errorD,Math.Abs(path.Distance-travel));
                if(!NearToe(path.At(1),path.At(m.Normal.Duration)))
                    throw new Exception("Travel after separation");
                // Each branch used for the texture scan is monotone.
                double begin=0;
                for(int k=0;k<path.Count;k++){
                    double end=path.End(k),direction=Math.Sign(path.At(end)-path.At(begin));
                    for(int h=1;h<=64;h++){
                        double t=begin+(end-begin)*h/64;
                        if(direction*path.SpeedAt(t)<-1e-10)throw new Exception("Hidden reversal");
                    }
                    begin=end;
                }
            }
            Console.WriteLine("    Pivot reference 512 turn {0} multiple {1} cut {2} error m {3:E5} m/s {4:E5} path {5:E5} impulse {6:E5}",
                turns,multiple,held,errorX,errorV,errorD,errorI);
            Console.WriteLine("    Pivot energy closure J/kg {0:E6}",errorJ);
            Check(turns>0&&multiple>0&&held>0&&errorJ<1e-12&&errorX<1e-9&&errorD<1e-9&&errorV<1e-6&&errorI<1e-6,
                "İki yüzey de dönerken 512 dal ivmesinde temas izinin hızı ve toplam yolu bağımsız itki hesabıyla uyuşuyor");
        }
    }
}
