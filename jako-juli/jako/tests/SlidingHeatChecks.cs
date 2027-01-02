using System;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Balance=Tunek.HeatWaterBalance.FootBalance;

namespace Tunek
{
    public static partial class Checks
    {
        static void CheckSlidingBudget(Record trace,Balance cold,Balance hot,double fraction){
            SameRefillTraffic(cold,hot);
            double retained=fraction*trace.SlidingLoss(250);
            var a=cold.Body;var b=hot.Body;
            if(!NearToe(b.StoredJ.Value-a.StoredJ.Value,retained)||
                !NearToe(a.DryOutJ.Value-b.DryOutJ.Value,retained)||a.WorkOutJ!=b.WorkOutJ||
                a.MetabolicJ!=b.MetabolicJ||a.WaterChangeMg!=b.WaterChangeMg||a.EvaporatedMg!=b.EvaporatedMg||
                cold.PendingBreathMg!=hot.PendingBreathMg||cold.QuietRefillMs!=hot.QuietRefillMs||
                cold.LeftMinimumJ!=hot.LeftMinimumJ||cold.RightMinimumJ!=hot.RightMinimumJ||
                cold.LeftDebtAreaJs!=hot.LeftDebtAreaJs||cold.RightDebtAreaJs!=hot.RightDebtAreaJs)
                throw new Exception("Inconsistent heat at the contact interface");
        }
        static void SlidingHeatChecks(){
            var m=new Impact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2);
            var driven=new Motion(m,4);
            var x=ContactSample(driven,243.375,.5,64,1);
            var power=new Power(.25,32,FootTickJ);
            int bad=0;
            foreach(double f in new[]{-.1,1.1,double.NaN,double.PositiveInfinity})
                try{ContactBill(x,Source.Combined,power,heatShare:f);}catch(ArgumentOutOfRangeException){bad++;}
            foreach(int t in new[]{-1,251})
                try{x.SlidingLoss(t);}catch(ArgumentOutOfRangeException){bad++;}
            try{driven.LossAt(-.1);}catch(ArgumentOutOfRangeException){bad++;}
            var flux=SensoryFlux();flux.DryOutW=null;
            var missing=x.Balance(Source.Combined,0,flux,.5,4,.5,ReserveUnit,ReserveUnit,.5*ReserveUnit,
                ReserveUnit,shearSupply,null,power,.25);
            Check(bad==7&&missing.Body.StoredJ==null&&missing.Body.DryOutJ==null&&
                missing.Body.WaterChangeMg.HasValue&&x.SlidingLoss(243)==0&&x.SlidingLoss(244)>0&&
                x.SlidingLoss(250)<driven.LossJ,
                "Bilinmeyen kuru ısı akışı bilinmeyen kalıyor. Kesilen temasta yalnız geçmiş kayma sayılıyor");

            // The same early slide, followed by either a loaded or an
            // unloaded hold. The force alone cannot produce sliding heat.
            var start=new Motion(m,4,Motion.DriveLimit.HoldStart);
            var end=new Motion(m,4,Motion.DriveLimit.HoldEnd);
            if(!(start.Stuck>0&&end.HoldShear!=0&&start.HoldShear==0))throw new Exception("Missing hold");
            for(int i=0;i<=200;i++){
                double t=.0001*i;
                if(start.LossAt(t)!=end.LossAt(t)||t>start.DriveSeconds&&start.LossAt(t)!=start.LossJ)
                    throw new Exception("Traction generated sliding heat while stationary");
            }
            Check(true,"Basınç altında hareketsiz dururken çekme kuvveti kayma ısısı üretmiyor");

            // Independent energy budget at each millisecond boundary.
            // Kinetic loss in the relative coordinate minus work against
            // the imposed acceleration. All runs start in net heat gain,
            // so the difference of the integrals is a trapezoid sum.
            var rng=new Random(158624);
            double worst=0,areaError=0;
            int n=0,cut=0;
            for(int run=0;run<96;run++){
                double ratio=.5+rng.NextDouble(),spin=2*rng.NextDouble(),v=.4*rng.NextDouble()-.2;
                double drive=run%4==0?0:48*rng.NextDouble()-24;
                double onset=run%2==0?237+12*rng.NextDouble():100+2*rng.NextDouble();
                var hit=new Impact(.25,-.02,ratio,.9,.01025,v,.12,run%7==0?0:.35,.25,2,spin);
                var path=new Motion(hit,drive,(Motion.DriveLimit)(run%3));
                var trace=ContactSample(path,onset,.25,64,1);
                var a=ContactBill(trace,Source.Combined,power,run%2);
                double portion=(run%5+1)*.2;
                var b=ContactBill(trace,Source.Combined,power,run%2,heatShare:portion);
                CheckSlidingBudget(trace,a,b,portion);
                double area=0,prior=0;
                for(int t=1;t<=250;t++){
                    double age=Math.Max(0,(t-onset)*.001);
                    double speed=path.SpeedAt(age);
                    double mechanical=(.5*(v*v-speed*speed)-drive*path.SlipAt(age))/(1+(1+spin)/ratio);
                    worst=Math.Max(worst,Math.Abs(trace.SlidingLoss(t)-mechanical));
                    if(trace.SlidingLoss(t)+1e-14<trace.SlidingLoss(t-1))throw new Exception("Negative dry input");
                    area+=.0005*portion*(prior+mechanical);prior=mechanical;n++;
                }
                if(trace.SlidingLoss(250)<path.LossJ)cut++;
                double gain=b.Body.HeatAreaJs.Value-a.Body.HeatAreaJs.Value;
                areaError=Math.Max(areaError,Math.Abs(gain-area));
            }
            Console.WriteLine("    Sliding reference {0} partial {1} energy {2:E5} area {3:E5}",n,cut,worst,areaError);
            Check(n==24000&&cut>0&&worst<1e-11&&areaError<1e-11,
                "Enerji ve ısı birikimi bağımsız mekanik hesapla uyuşuyor. Isı aktarımı sinyal, su ve yakıt hesabını değiştirmiyor");
        }
    }
}
