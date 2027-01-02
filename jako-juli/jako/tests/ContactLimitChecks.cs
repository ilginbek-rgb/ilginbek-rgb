using System;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Supply=Tunek.HeatWaterBalance.SensoryReserve;
using Delays=Tunek.HeatWaterBalance.ShearTrace.FibreDelays;

namespace Tunek
{
    public static partial class Checks
    {
        static void QuietLimitChecks(){
            var m=new HeatWaterBalance.ObliqueContact(.25,-.1,1,.65,.01,.04,.12,.4,.25,2,2);
            var held=new Motion(m,-12,Motion.DriveLimit.HoldEnd);
            var law=new Power(.25,32,FootTickJ);
            var late=new Record(held,244.5,40,.00135,.00025,.5,.6,64,24,.5,new Delays(1,3,30),1);
            var raw=RecoveryBill(late,law,1,checkLimit:true);
            var dry=RecoveryBill(late,law,1,supply:new Supply(1,0,.75),afterInputMs:128,checkLimit:true);
            var unknown=SensoryFlux();unknown.LatentJPerMg=null;
            var noHeat=late.Account(Source.Combined,1,unknown,.5,4,.5,ReserveUnit,ReserveUnit,
                .5*ReserveUnit,ReserveUnit,shearSupply,null,law,1,afterInputMs:128,checkLimit:true);
            Check(raw.InTransit>0&&!raw.Limit.HasValue&&dry.PendingJ>0&&!dry.Limit.HasValue&&
                noHeat.Balance.Body.StoredJ==null&&!noHeat.Limit.HasValue,
                "Yoldaki darbe, eksik güç veya bilinmeyen buharlaşma ısısı varken son bilanço açık kalıyor");

            double worst=0;
            int cases=0,exact=0,sharper=0;
            foreach(double spread in new[]{0.0,.5})
            foreach(int foot in new[]{0,1})
            foreach(double share in new[]{0.0,.5,1.0})
            foreach(Source source in Enum.GetValues(typeof(Source))){
                var delays=spread==0?new Delays(3,3,3):new Delays(1,3,30);
                var trace=new Record(held,217.25,40,.00135,.00025,.5,.6,64,24,spread,delays,1.6);
                var x=RecoveryBill(trace,law,share,foot,source,true,afterInputMs:104,checkLimit:true);
                var control=RecoveryBill(trace,law,share,foot,source,true,afterInputMs:104);
                var end=RecoveryBill(trace,law,share,foot,source,true,afterInputMs:3000);
                if(!x.Limit.HasValue||control.Limit.HasValue||!x.Balance.Signals.Equals(end.Balance.Signals)||
                    x.PendingJ!=control.PendingJ||x.Balance.Body.StoredJ!=control.Balance.Body.StoredJ)
                    throw new Exception("Settlement changed the recording");
                var f=x.Limit.Value;
                var b=x.Balance;var e=end.Balance;
                double min=Math.Max(e.LeftMinimumJ,e.RightMinimumJ);
                if(min<f.MinimumLowJ-1e-11||min>f.MinimumHighJ+1e-11)throw new Exception("Reserve interval");
                if(f.MinimumLowJ==f.MinimumHighJ)exact++;
                if(f.MinimumHighJ+1e-12<b.LeftDebtJ+b.RightDebtJ+x.PendingJ)sharper++;

                // Long direct replay, after subtracting background flows.
                // All mechanical work is already in the observed prefix.
                double dt=(3000-104)*.001;
                var due=f.Cost;
                foreach(double d in new[]{
                    e.Body.MetabolicJ.Value-b.Body.MetabolicJ.Value-2*dt-due.InputJ,
                    e.Body.MetabolicWaterMg.Value-b.Body.MetabolicWaterMg.Value-.25*dt-due.ProducedMg,
                    e.Body.RespiratoryMg.Value-b.Body.RespiratoryMg.Value-.125*dt-due.EvaporatedMg,
                    e.Body.StoredJ.Value-b.Body.StoredJ.Value-.75*dt-due.HeatJ,
                    e.Body.WaterChangeMg.Value-b.Body.WaterChangeMg.Value-due.WaterMg,
                    end.PendingJ,e.PendingBreathMg,e.LeftDebtJ,e.RightDebtJ})
                    worst=Math.Max(worst,Math.Abs(d));
                cases++;
            }
            Console.WriteLine("    Quiet proof {0} exact {1} sharper {2} worst {3:E5}",cases,exact,sharper,worst);
            Check(cases==36&&worst<1e-10&&exact>0,
                "İki ayakta 36 toparlanma limiti üç saniyelik açık hesapla uyuşuyor, ölçülen sinyal ve ısı korunuyor");
            QuietLimitInventory(held);
        }

        static void QuietLimitInventory(Motion path){
            var record=ContactSample(path,222,.5,64,1);
            var fast=new Power(1,0,FootTickJ);
            var slow=new Power(.01,10,FootTickJ);
            int covered=0,uncertain=0,failed=0;
            foreach(var law in new[]{fast,slow})foreach(double factor in new[]{8.0,32.0,128.0})
            foreach(int t in new[]{40,64,100,150,240}){
                double price=factor*ReserveUnit;
                var x=RecoveryBill(record,law,1,releaseJ:price,afterInputMs:t,checkLimit:true);
                double floor=x.Balance.LeftMinimumJ;
                var tight=new Supply((floor+1e-10)*2,shearSupply.RechargeW,.75);
                var cut=RecoveryBill(record,law,1,supply:tight,releaseJ:price,afterInputMs:t,checkLimit:true);
                var end=RecoveryBill(record,law,1,supply:tight,releaseJ:price,afterInputMs:t+300);
                if(cut.Limit.HasValue){
                    if(end==null)throw new Exception("False reserve certificate");
                    if(x.Balance.LeftDebtJ+x.PendingJ>floor+1e-10)covered++;
                }else if(end==null)failed++;
                else uncertain++;
            }
            Console.WriteLine("    Quiet narrow reserve {0} open {1} fails {2}",covered,uncertain,failed);
            Check(covered>0&&failed>0&&uncertain>0,
                "Kalan işin tamamı aynı anda gerekmiyor. Belirsiz üst sınır ile yetersiz rezerv ayrı tutuluyor");
        }
    }
}
