using System;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Shear=Tunek.HeatWaterBalance.ShearTrace;

namespace Tunek
{
    public static partial class Checks
    {
        static void DrivenLimits(){
            var m=new Impact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2);
            var zero=new Impact(0,0,1,.5,.01,.05,0,.4,.25,2);
            var p=new Motion(m,4);
            var cut=new Motion(m,4,Motion.DriveLimit.HoldStart);
            double end=m.Normal.Duration;
            int refused=0;
            try{new Motion(null,1);}catch(ArgumentNullException){refused++;}
            try{new Motion(m,double.NaN);}catch(ArgumentOutOfRangeException){refused++;}
            try{new Motion(zero,1);}catch(ArgumentException){refused++;}
            try{p.SpeedAt(-.1);}catch(ArgumentOutOfRangeException){refused++;}
            try{p.SlipAt(double.PositiveInfinity);}catch(ArgumentOutOfRangeException){refused++;}
            try{new Shear.Bands(zero,40,.01,0,0,.5,driven:p);}catch(ArgumentException){refused++;}
            if(refused!=6||p.Stuck<=0||p.SpeedAt(end)>=0||p.Distance<=Math.Abs(p.SlipAt(end))||
                cut.SpeedAt(end)!=0||cut.Stuck<=p.Stuck||cut.LossJ>=p.LossJ||
                !NearToe(cut.DriveSeconds+cut.Stuck,end)||!NearToe(p.SlipAt(cut.DriveSeconds),cut.SlipAt(end)))
                throw new Exception("Hold or return");
            // A band that would be missed by checking final displacement
            // alone. The bound applies to travel along the whole path.
            double small=(p.Distance+Math.Abs(p.SlipAt(end)))/8192;
            try{new Shear.Bands(m,40,small,0,0,.5,driven:p);}catch(ArgumentOutOfRangeException){refused++;}
            var noGrip=new Impact(.2,0,2,.75,.01,.04,0,0,.25,2);
            var sweep=new Motion(noGrip,8);
            if(sweep.LossJ!=0||sweep.Impulse!=0||sweep.Stuck!=0||sweep.Count!=2||
                !NearToe(sweep.SlipAt(.01),0)||!NearToe(sweep.SpeedAt(.01),-.04))
                throw new Exception("Frictionless reversal");
            double pitch=2*m.SlipAt(end);
            var old=new Shear.Bands(m,40,pitch,0,0,.7);
            var current=new Shear.Bands(m,40,pitch,0,0,.7,driven:new Motion(m,0));
            for(int i=0;i<20;i++){
                double a,b,c,d;
                double x=old.Drive(0,i*.001,true,out a,out b);
                double y=current.Drive(0,i*.001,true,out c,out d);
                if(!NearToe(x,y)||!NearToe(a,c)||!NearToe(b,d))
                    throw new Exception("Resting on a boundary changed pressure");
            }
            Check(refused==7,"Temas, kayma ve ters dönüş sınırları yalnız net yer değiştirmeye bağlı kalmıyor");
        }

        // Independent, uniform time steps. Project relative velocity
        // onto zero only if the available friction impulse suffices.
        // Use a constant force over each step and split an internal
        // reversal. No global transition times or force primitives used.
        static void DrivenReference(){
            var rng=new Random(386451);
            int reverse=0,held=0,free=0;
            double errorX=0,errorV=0,errorJ=0,errorI=0,errorD=0;
            const int count=32768;
            for(int i=0;i<256;i++){
                double e=new[]{0,.25,.6,1}[i%4];
                double ratio=.4+2.6*rng.NextDouble();
                double spin=i%7==0?0:3*rng.NextDouble();
                double rim=spin==0?0:.2*(rng.NextDouble()-.5);
                double v=i%11==0?0:.48*(rng.NextDouble()-.5);
                double mu=i%13==0?0:.15+.5*rng.NextDouble();
                double acc=(i%2==0?1:-1)*(.1+45*rng.NextDouble());
                var m=new Impact(.17+.16*rng.NextDouble(),.25,ratio,e,.01025,v+rim,.12,mu,.25,2,spin,rim);
                double end=m.Normal.Duration;
                var basePath=new Motion(m,0);var at=m.At(end);
                if(!NearToe(basePath.SlipAt(end),at.SlipM)||!NearToe(basePath.Impulse,at.ImpulsePerKg)||
                    !NearToe(basePath.SpeedAt(end),at.RelativeMps)||!NearToe(basePath.LossJ,at.Loss.EnergyJ))
                    throw new Exception("Zero drive changed free impact");
                var path=new Motion(m,acc);
                if(path.Stuck>0)held++;
                if(path.Distance>Math.Abs(path.SlipAt(end))+1e-10)reverse++;
                if(path.Stuck==0&&path.Distance>0)free++;
                double x=0,work=0,area=0,impulse=0;
                double dt=end/count,gain=1+(1+spin)/ratio;
                for(int j=0;j<count;j++){
                    double cap=dt*mu*m.Normal.At((j+.5)*dt).ForcePerKg;
                    double change=cap*gain;
                    double delta=acc*dt;
                    double old=v,mean,length;
                    int sign=Math.Sign(v);
                    double slowing=change+sign*delta;
                    if(sign!=0&&Math.Abs(v)>slowing){
                        v-=delta+sign*change;
                        mean=(old+v)*.5;length=Math.Abs(mean);
                    }else{
                        double spent=sign==0?0:Math.Abs(v)/slowing;
                        v=-Math.Sign(delta)*Math.Max(0,Math.Abs(delta)-change)*(1-spent);
                        mean=.5*(old*spent+v*(1-spent));
                        length=.5*(Math.Abs(old)*spent+Math.Abs(v)*(1-spent));
                    }
                    x+=dt*mean;area+=dt*length;
                    work+=cap*length;impulse+=(old-v-delta)/gain;
                    if((j+1)%(count/16)==0){
                        errorX=Math.Max(errorX,Math.Abs(path.SlipAt((j+1)*dt)-x));
                        errorV=Math.Max(errorV,Math.Abs(path.SpeedAt((j+1)*dt)-v));
                        errorJ=Math.Max(errorJ,Math.Abs(path.LossAt((j+1)*dt)-work));
                    }
                }
                errorJ=Math.Max(errorJ,Math.Abs(path.LossJ-work));
                errorI=Math.Max(errorI,Math.Abs(path.Impulse-impulse));
                errorD=Math.Max(errorD,Math.Abs(path.Distance-area));
            }
            Console.WriteLine("    Driven 256 contacts reverse {0} held {1} free {2} max x {3:E5} v {4:E5} loss {5:E5} impulse {6:E5} path {7:E5}",
                reverse,held,free,errorX,errorV,errorJ,errorI,errorD);
            Check(reverse>0&&held>0&&free>0&&errorX<1e-9&&errorV<1e-6&&errorJ<1e-7&&errorI<1e-6&&errorD<1e-9,
                "Dal ivmesi sürerken 256 ayrı temasta kayma, hız, itki ve sürtünme kaybı bağımsız adımlarla uyuşuyor");
        }
        static void DrivenSlipChecks(){
            DrivenLimits();
            DrivenReference();
            DrivenPadLimits();
            DrivenPadReference();
            BandQuadrature(true,true);
            HoldWaveLimits();
            HoldWaveReference();
            HoldWaveExample();
            ContactLimits();
            ContactReference();
            ContactRefillChecks();
            ContactTailChecks();
            QuietLimitChecks();
            OnsetChecks();
            SlidingHeatChecks();
            ImpactHeatChecks();
            BandQuadrature(true);
            DrivenComparisons();
        }
    }
}
