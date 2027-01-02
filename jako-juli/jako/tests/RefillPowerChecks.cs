using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Balance=Tunek.HeatWaterBalance.FootBalance;
using Power=Tunek.HeatWaterBalance.RefillPower;

namespace Tunek
{
    public static partial class Checks
    {
        const double FootTickJ=1.125*ReserveUnit;
        static Balance PowerAccount(Shear a,Shear b,Power law,int side=0,HeatWaterBalance.SensoryReserve supply=null,
            bool extraEvaporation=true){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return a.Balance(side,flux,.5,4,.5,ReserveUnit,ReserveUnit,.5*ReserveUnit,
                supply??shearSupply,extraEvaporation?shearLag:null,ReserveUnit,b,law);
        }
        static double PowerDraw(Shear a,Shear b,int t){
            var p=a.Read(t,true);p.Include(a.Read(t,false));
            p.Include(b.Read(t,true));p.Include(b.Read(t,false));
            return (p.Emitted+p.Arrivals+p.Sum+.5*p.RelayPulses)*ReserveUnit;
        }
        static void PowerLimits(){
            int bad=0;
            foreach(double x in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-1}){
                try{new Power(.5,x,1);}catch(ArgumentOutOfRangeException){bad++;}
                try{new Power(x,1,1);}catch(ArgumentOutOfRangeException){bad++;}
                try{new Power(.5,1,x);}catch(ArgumentOutOfRangeException){bad++;}
            }
            try{new Power(0,1,1);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Power(1.001,1,1);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Power(.5,1,0);}catch(ArgumentOutOfRangeException){bad++;}
            var slow=new Power(.25,1e16,1);
            double state=0;
            if(slow.Advance(10,ref state)!=.25||state<=0||Math.Abs(state*1e16-1)>1e-12)
                throw new Exception("Small power response vanished");
            var quick=new Power(.25,0,1);
            state=0;
            if(quick.Advance(2,ref state)!=.25||quick.Advance(.5,ref state)!=1||
                quick.Advance(0,ref state)!=.625||quick.Advance(0,ref state)!=.25)
                throw new Exception("Current demand paid for itself");
            var a=new Shear(true,24,true);var b=new Shear(true,24,true);
            for(int t=0;t<70;t++){a.Observe(t%2==0?.7:-.6);b.Observe(0);}
            var baseBill=PowerAccount(a,b,null);
            var unrestricted=PowerAccount(a,b,new Power(1,32,1));
            if(baseBill.LeftMinimumJ!=unrestricted.LeftMinimumJ||
                baseBill.Body.WaterChangeMg!=unrestricted.Body.WaterChangeMg||
                baseBill.Body.StoredJ!=unrestricted.Body.StoredJ)
                throw new Exception("Full power changed previous results");
            var law=new Power(.25,32,FootTickJ);
            var limited=PowerAccount(a,b,law);
            var dry=PowerAccount(a,b,law,extraEvaporation:false);
            try{new HeatWaterBalance.Recovery(dry.Body,shearSupply,dry);}catch(ArgumentException){bad++;}
            var minimal=new Power.Replay(slow,1);
            if(minimal.QuietTicks(0,0)!=0||minimal.QuietTicks(1,0)!=null||
                minimal.QuietTicks(1,1e-14)!=null||minimal.QuietTicks(.25,1)!=1)
                throw new Exception("Unreachable or exact refill time");
            minimal.Offer(1,1);
            if(minimal.QuietTicks(1,1)!=4)throw new Exception("Extremely slow response");
            double capacity=baseBill.LeftMinimumJ+limited.LeftMinimumJ;
            var small=new HeatWaterBalance.SensoryReserve(capacity,shearSupply.RechargeW,.75);
            Check(bad==16&&limited.LeftMinimumJ>baseBill.LeftMinimumJ&&
                PowerAccount(a,b,null,0,small)!=null&&PowerAccount(a,b,law,0,small)==null&&
                PowerAccount(a,b,law,1).RightMinimumJ==limited.LeftMinimumJ,
                "Aynı rezerv hızlı ikmalde yetip gecikmeli ikmalde yetersiz kalabiliyor. Yeni talep kendini ödemiyor");
        }

        // Sum the individual responses of all prior draws. Obtain debt
        // from cumulative demand and the largest unused offer prefix,
        // without the production filter or the per-tick spending method.
        static void PowerReference(){
            var random=new Random(630538);
            int steps=0,tails=0;double worst=0;
            foreach(double tau in new[]{0.0,.125,1,8,32,128,10000})
            foreach(double floor in new[]{.125,.5,1.0})foreach(int side in new[]{0,1}){
                var law=new Power(floor,tau,FootTickJ);
                var a=new Shear(true,24,FootTransmission.ActivityRecovery,.5,1.2,new Shear.FibreDelays(2,3,4));
                var b=new Shear(true,24,FootTransmission.ActivityRecovery,.5,1.2,new Shear.FibreDelays(4,3,2));
                var silent=new Shear(true,24);
                var activity=new double[250];var inputs=new double[250];
                double draws=0,offered=0,unused=0,debt=0,peak=0,area=0,paid=0,state=0;
                double response=0,request=0,alpha=tau==0?1:1-Math.Exp(-1/tau);
                for(int i=0;i<250;i++){
                    a.Observe(i>75&&i<124||i>165?0:random.NextDouble()*2-1);
                    b.Observe(i%30<15&&i<170?random.NextDouble()*2-1:0);
                    silent.Observe(0);
                    double c=PowerDraw(a,b,i+1);
                    activity[i]=Math.Min(1,c/FootTickJ);
                    double recruited=0;
                    for(int j=0;j<i;j++)
                        recruited+=activity[j]*(tau>0?alpha*Math.Exp((j+1-i)/tau):j==i-1?1:0);
                    double fraction=floor+(1-floor)*recruited;
                    worst=Math.Max(worst,Math.Abs(law.Advance(c,ref state)-fraction));
                    request+=activity[i];response+=recruited;
                    peak=Math.Max(peak,debt+c);
                    offered+=fraction*FootTickJ;
                    unused=Math.Max(unused,offered-draws);
                    draws+=c;
                    double now=draws-offered+unused;
                    area+=.0005*(debt+now);
                    inputs[i]=(debt+c-now)/.75;paid+=inputs[i];debt=now;
                    steps++;
                    if(i%17!=0&&i!=249)continue;
                    var bill=PowerAccount(a,b,law,side);
                    var quiet=ShearBudget(silent,side);
                    // Settle a copy with no new demand, leaving all
                    // signal queues and the ongoing comparison alone.
                    double due=bill.Body.UnreplenishedJ,carry=state;
                    int extra=0;
                    while(due>0){
                        due-=FootTickJ*(floor+(1-floor)*carry);
                        carry*=tau==0?0:Math.Exp(-1/tau);
                        if(++extra>100000)throw new Exception("Unbounded reserve");
                    }
                    if(!bill.HasPowerResponse||bill.QuietRefillMs!=extra)
                        throw new Exception("Recovery forecast "+tau+" / "+floor+" / "+i+" / "+bill.QuietRefillMs+" vs "+extra);
                    tails++;
                    double pending=0;
                    for(int j=0;j<=i;j++)pending+=.1875*inputs[j]*Math.Exp((j-i-1)/40.0);
                    var end=bill.AfterDraws.At(extra);
                    if(end.LeftDebtJ!=0||end.RightDebtJ!=0||!NearToe(.75*end.InputJ,bill.Body.UnreplenishedJ)||
                        !NearToe(end.PendingMg+end.EvaporatedMg,pending+.1875*end.InputJ))
                        throw new Exception("Single foot did not settle");
                    double lost=.1875*paid-pending;
                    double heat=paid+debt-2*lost,water=paid/8-lost;
                    foreach(double error in new[]{
                        (side==0?bill.LeftMinimumJ:bill.RightMinimumJ)-peak,
                        bill.Body.UnreplenishedJ-debt,bill.LeftDebtAreaJs+bill.RightDebtAreaJs-area,
                        bill.PendingBreathMg-pending,bill.Body.MetabolicJ.Value-quiet.Body.MetabolicJ.Value-paid,
                        bill.Body.StoredJ.Value-quiet.Body.StoredJ.Value-heat,
                        bill.Body.WaterChangeMg.Value-quiet.Body.WaterChangeMg.Value-water})
                        worst=Math.Max(worst,Math.Abs(error));
                }
                // Remaining excess offer extends beyond observation. It
                // is unused capacity, never heat, stock or water credit.
                if(Math.Abs(response+state/alpha-request)>1e-8)throw new Exception("Offer area changed");
            }
            Console.WriteLine("    Refill power reference {0} worst {1:E7} tails {2}",steps,worst,tails);
            Check(steps==10500&&tails==672&&worst<1e-10,
                "Gecikmeli güç, rezerv açığı, ısı ve su hesabı her önceki talebin ayrı katkısından doğrulanıyor");
        }
    }
}
