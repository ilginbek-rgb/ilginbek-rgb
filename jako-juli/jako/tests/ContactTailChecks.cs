using System;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Delays=Tunek.HeatWaterBalance.ShearTrace.FibreDelays;

namespace Tunek
{
    public static partial class Checks
    {
        static void ContactTailChecks(){
            var m=new HeatWaterBalance.ObliqueContact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2);
            var held=new Motion(m,-12,Motion.DriveLimit.HoldEnd);
            var law=new Power(.25,32,FootTickJ);
            // The late cut is deliberately inside the contact. No further
            // mechanical heat or receptor input is charged in this projection.
            var r=new Record(held,244.5,40,.00135,.00025,.5,.6,64,24,.5,new Delays(1,3,30),1);
            bool invalid=false;
            try{RecoveryBill(r,law,1,afterInputMs:-1);}catch(ArgumentOutOfRangeException){invalid=true;}
            // With no replenishment the minimum is just cumulative
            // draw. Put the available amount strictly between the two
            // readings and ensure the projection cannot spend the excess.
            var free=new HeatWaterBalance.SensoryReserve(1,0,.75);
            double prefix=RecoveryBill(r,law,1,supply:free).Balance.LeftMinimumJ;
            double later=RecoveryBill(r,law,1,supply:free,afterInputMs:30).Balance.LeftMinimumJ;
            var limited=new HeatWaterBalance.SensoryReserve(prefix+later,0,.75);
            Check(prefix<later&&RecoveryBill(r,law,1,supply:limited)!=null&&
                RecoveryBill(r,law,1,supply:limited,afterInputMs:30)==null&&
                RecoveryBill(r,law,1,supply:limited).Balance.LeftMinimumJ==prefix,
                "Ölçülen temasa yeten enerji, yoldaki sinyallere yetmezse uzatma reddediliyor. İlk hesap korunuyor");
            int checkedBalances=0;
            double worst=0;
            long waiting=0;
            foreach(double share in new[]{0.0,.5,1.0})foreach(int side in new[]{0,1})
                foreach(Source source in Enum.GetValues(typeof(Source))){
                    var cut=RecoveryBill(r,law,share,side,source,true);
                    var a=cut.Balance;
                    foreach(int ticks in new[]{30,1,29,640,0}){
                        var follow=RecoveryBill(r,law,share,side,source,true,afterInputMs:ticks);
                        var b=follow.Balance;
                        if(a.Signals.Emissions!=b.Signals.Emissions||follow.InTransit<0||
                            follow.InTransit>cut.InTransit||ticks>=30&&follow.InTransit!=0||
                            (side==0?b.RightMinimumJ:b.LeftMinimumJ)!=0)
                            throw new Exception("Invalid continuation traffic");
                        if(ticks==29)waiting+=follow.InTransit;
                        if(ticks==0&&(!a.Signals.Equals(b.Signals)||cut.PendingJ!=follow.PendingJ||
                            a.Body.StoredJ!=b.Body.StoredJ||a.PendingBreathMg!=b.PendingBreathMg))
                            throw new Exception("Continuation changed the recording");
                        // Independent finite-interval balances. All extra
                        // fuel yields 1/8 mg/J of water. Vapor already due
                        // at the cut can leave even when input is zero.
                        double dt=.001*ticks,paid=b.Body.MetabolicJ.Value-a.Body.MetabolicJ.Value-2*dt;
                        double debt=b.Body.UnreplenishedJ-a.Body.UnreplenishedJ;
                        double lost=.1875*paid+a.PendingBreathMg-b.PendingBreathMg;
                        double draw=ReserveUnit*(b.Signals.Arrivals-a.Signals.Arrivals+
                            b.Signals.ReleaseWeight-a.Signals.ReleaseWeight+.5*(b.Signals.Relays-a.Signals.Relays));
                        foreach(double d in new[]{draw+cut.PendingJ-follow.PendingJ-.75*paid-debt,
                            b.Body.WaterChangeMg.Value-a.Body.WaterChangeMg.Value-paid/8+lost,
                            b.Body.StoredJ.Value-a.Body.StoredJ.Value-.75*dt-paid-debt+2*lost})
                            worst=Math.Max(worst,Math.Abs(d));
                        checkedBalances++;
                    }
                }
            Console.WriteLine("    Tail balances {0} worst {1:E6} pending at 29 ms {2}",checkedBalances,worst,waiting);
            Check(invalid&&checkedBalances==90&&waiting>0&&worst<1e-10,
                "Otuz milisaniyelik gecikme korunuyor. İki ayakta üç kaynak ve üç ödeme biçimiyle enerji, ısı ve su hesabı kapanıyor");
        }
    }
}
