using System;
using System.Collections.Generic;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;

namespace Tunek
{
    public static partial class Checks
    {
        static Record.RecoveryAccount RecoveryBill(Record contact,Power law,double share,
            int side=0,Source source=Source.Combined,bool mechanical=false,
            HeatWaterBalance.SensoryReserve supply=null,double releaseJ=ReserveUnit,int afterInputMs=0,bool checkLimit=false){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return contact.Account(source,side,flux,.5,4,.5,ReserveUnit,ReserveUnit,.5*ReserveUnit,
                releaseJ,supply??shearSupply,shearLag,law,share,mechanical?.25:0,mechanical,afterInputMs,checkLimit);
        }

        // Reconstruct from arrival times alone. An arrival at s adds
        // 10*(1-exp(-(t-s)/40)) ms to the effective clock at t.
        // Each earlier release decays over the difference of two clocks.
        // No terminal reads, stored activity or one-step recovery here.
        static double[] RemainingReleases(Shear a,Shear b){
            var result=new double[251];
            foreach(var site in new[]{a,b})foreach(bool positive in new[]{true,false})
                foreach(int bit in new[]{1,2,4}){
                    var arrivals=new List<int>();
                    double sum=0;
                    for(int t=1;t<=250;t++){
                        double clock=t;
                        foreach(int s in arrivals)clock+=10*(1-Math.Exp((s-t)/40.0));
                        double previous=sum*Math.Exp(-clock/80);
                        if((site.ArrivalMask(t,positive)&bit)!=0){
                            double released=1-.25*previous;
                            sum+=released*Math.Exp(clock/80);
                            previous+=released;
                            arrivals.Add(t);
                        }
                        result[t]+=previous;
                    }
                }
            return result;
        }

        static void ContactRefillChecks(){
            var m=new HeatWaterBalance.ObliqueContact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2);
            var held=new Motion(m,-12,Motion.DriveLimit.HoldEnd);
            var law=new Power(.25,32,FootTickJ);
            var r=ContactSample(held,128,.25,64,1);
            int bad=0;
            foreach(double share in new[]{-1.0,1.01,double.NaN,double.NegativeInfinity})
                try{RecoveryBill(r,law,share);}catch(ArgumentOutOfRangeException){bad++;}
            foreach(int t in new[]{-1,251})
                try{r.Missing(t,Source.Combined);}catch(ArgumentOutOfRangeException){bad++;}
            try{r.Missing(0,(Source)3);}catch(ArgumentOutOfRangeException){bad++;}
            var together=RecoveryBill(r,law,1);
            var pressure=RecoveryBill(r,law,1,source:Source.Pressure);
            var traction=RecoveryBill(r,law,1,source:Source.Traction);
            var direct=ContactBill(r,Source.Combined,law);
            var split=RecoveryBill(r,law,.5,1);
            var free=RecoveryBill(r,law,1,releaseJ:0);
            SameRefillTraffic(direct,together.Balance);
            var small=new HeatWaterBalance.SensoryReserve(1.999*together.Balance.LeftMinimumJ,shearSupply.RechargeW,.75);
            Check(bad==7&&r.Missing(0,Source.Combined)==0&&pressure.PendingJ>0&&traction.PendingJ>0&&
                NearToe(together.PendingJ,pressure.PendingJ+traction.PendingJ)&&NearToe(2*split.PendingJ,together.PendingJ)&&
                together.Balance.QuietRefillMs==null&&direct.QuietRefillMs.HasValue&&free.PendingJ==0&&
                together.Balance.AfterDraws==null&&direct.AfterDraws!=null&&
                RecoveryBill(r,law,1,supply:small)==null,
                "Sinyal, henüz harcanmamış sinaps işi ve enerji açığı ayrı. Toparlanma sürerken sessiz dolum süresi verilmiyor");

            // Zero spread is a shortcut only for equal delays. Recover
            // all three terminals in each path, including a staggered one.
            foreach(var delays in new[]{new Shear.FibreDelays(3,3,3),new Shear.FibreDelays(1,3,5)}){
                var record=new Record(held,128,40,.00135,.00025,.5,0,64,24,0,delays,1);
                var a=new Shear(false,24,FootTransmission.ActivityRecovery,0,1,delays);
                var b=new Shear(true,24,FootTransmission.ActivityRecovery,0,1,delays);
                var force=new Shear.Wave(m,40,held);
                for(int t=0;t<250;t++){
                    a.Observe(force,(t-128)*.001);b.Observe(force,(t-128)*.001);
                }
                var due=RemainingReleases(a,b);
                for(int t=0;t<=250;t++)
                    if(!NearToe(due[t],record.Missing(t,Source.Combined)))
                        throw new Exception("Synchronous terminal multiplicity lost");
            }
            ContactReference(.5);ContactReference(1);
        }
    }
}
