using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Balance=Tunek.HeatWaterBalance.FootBalance;
using Power=Tunek.HeatWaterBalance.RefillPower;

namespace Tunek
{
    public static partial class Checks
    {
        // Match the integrated offer over this record, including idle
        // time. This control uses the complete trace and cannot forecast.
        static Balance MeanOffer(RecontactReading r,double tau){
            double area=0;
            int n=r.Low.Ticks;
            for(int t=1;t<n;t++){
                double request=Math.Min(1,PowerDraw(r.Low,r.High,t)/FootTickJ);
                area+=request*(tau==0?1:1-Math.Exp((t-n)/tau));
            }
            var stock=new HeatWaterBalance.SensoryReserve(shearSupply.CapacityJ,
                shearSupply.RechargeW*(.25+.75*area/n),shearSupply.Efficiency);
            return PowerAccount(r.Low,r.High,null,0,stock);
        }
        static void PowerClose(Balance x,Balance unlimited){
            SameRefillTraffic(x,unlimited);
            var tail=HeatWaterBalance.OutstandingCost.From(x.LeftDebtJ,x.PendingBreathMg,
                shearSupply,shearLag,4,.5,2).Value;
            var baseTail=HeatWaterBalance.OutstandingCost.From(unlimited.LeftDebtJ,unlimited.PendingBreathMg,
                shearSupply,shearLag,4,.5,2).Value;
            if(x.RightMinimumJ!=0||x.LeftMinimumJ+1e-10<unlimited.LeftMinimumJ||
                !NearToe(x.Body.MetabolicJ.Value+tail.InputJ,unlimited.Body.MetabolicJ.Value+baseTail.InputJ)||
                !NearToe(x.Body.StoredJ.Value+tail.HeatJ,unlimited.Body.StoredJ.Value+baseTail.HeatJ)||
                !NearToe(x.Body.WaterChangeMg.Value+tail.WaterMg,unlimited.Body.WaterChangeMg.Value+baseTail.WaterMg))
                throw new Exception("Recharge changed the settled cost");
        }

        sealed class PowerSeries {
            internal int Total,Less,More,Open,Higher,Lower,HeatUp,WaterUp,HeatDown,WaterDown;
            internal double Peak,Uniform,Debt,Heat,Water,Demand;
            internal int Remaining,Latest;
            internal void Add(Balance point,Balance averaged,Balance unlimited,Balance fast){
                PowerClose(point,unlimited);
                if(averaged!=null){
                    PowerClose(averaged,unlimited);
                    Uniform+=averaged.LeftMinimumJ;
                    if(point.LeftMinimumJ+1e-10<averaged.LeftMinimumJ)Less++;
                    if(point.LeftMinimumJ>averaged.LeftMinimumJ+1e-10)More++;
                }
                Total++;Peak+=point.LeftMinimumJ;Debt+=point.LeftDebtJ;
                if(point.HasPowerResponse){
                    int n=point.QuietRefillMs.Value;
                    Remaining+=n;Latest=Math.Max(Latest,n);
                }
                if(point.LeftDebtJ>1e-10)Open++;
                if(point.LeftMinimumJ>fast.LeftMinimumJ+1e-10)Higher++;
                if(point.LeftMinimumJ+1e-10<fast.LeftMinimumJ)Lower++;
                double heat=point.Body.StoredJ.Value-fast.Body.StoredJ.Value;
                double water=point.Body.WaterChangeMg.Value-fast.Body.WaterChangeMg.Value;
                Demand+=point.Body.MetabolicJ.Value-fast.Body.MetabolicJ.Value;
                Heat+=heat;Water+=water;
                if(heat>1e-10)HeatUp++;if(heat< -1e-10)HeatDown++;
                if(water>1e-10)WaterUp++;if(water< -1e-10)WaterDown++;
            }
            internal void Show(int interval,int tau){
                Console.WriteLine("    Refill power {0} tau {1} n {2} peak {3:F7} uniform {4:F7} less/more {5}/{6} open {7} owed {8:F7} up/down {9}/{10} heat {11:F7} water {12:F7} heat up/down {13}/{14} water up/down {15}/{16} paid {17:F7}",
                    interval,tau,Total,1000*Peak/Total,1000*Uniform/Total,Less,More,Open,1000*Debt/Total,
                    Higher,Lower,1000*Heat/Total,1e6*Water/Total,HeatUp,HeatDown,WaterUp,WaterDown,1000*Demand/Total);
                if(tau>=0)Console.WriteLine("    Quiet refill {0} tau {1} mean {2:F5} latest {3}",
                    interval,tau,(double)Remaining/Total,Latest);
            }
        }

        static void PowerStudy(){
            var gains=new double[8];
            for(int run=0;run<gains.Length;run++){
                var history=new Shear.RelayGain();GainHistory(8264+run,history,true);gains[run]=history.Value;
            }
            var instant=new Power(.25,0,FootTickJ);var lag=new Power(.25,32,FootTickJ);
            foreach(int interval in new[]{32,64,128}){
                var full=new PowerSeries();var immediate=new PowerSeries();var delayed=new PowerSeries();
                int speedOnly=0,clockOnly=0,either=0,joint=0,hidden=0,opposite=0,large=0,smaller=0;
                int dryLower=0;double dryHeat=0,dryWater=0;
                for(int run=0;run<gains.Length;run++){
                    var rng=new Random(1952+run);
                    for(int i=0;i<64;i++){
                        double speed=170+160*rng.NextDouble(),gap=speed*(.004+.003*rng.NextDouble());
                        var first=SwitchedEntry(gap,speed,0,0,.003);
                        var last=SwitchedEntry(gap,speed,0,i%2==0?-400:400,.003);
                        double phase=rng.NextDouble(),bounce=.25+.75*rng.NextDouble(),mu=.2+.4*rng.NextDouble();
                        var u=new RecontactLoad(first[1],first[0],phase,bounce,mu,false);
                        var v=new RecontactLoad(last[1],last[0],phase,bounce,mu,false);
                        double gain=gains[run];
                        var prior=RecontactRecord(u,u,interval,first[0],gain,true);
                        var actual=RecontactRecord(u,v,interval,last[0],gain,true);
                        var velocity=RecontactRecord(u,v,interval,first[0],gain,true);
                        var time=RecontactRecord(u,u,interval,last[0],gain,true);
                        var unlimited=PowerAccount(actual.Low,actual.High,null);
                        var fast=PowerAccount(actual.Low,actual.High,instant);
                        var slow=PowerAccount(actual.Low,actual.High,lag);
                        full.Add(unlimited,null,unlimited,fast);
                        immediate.Add(fast,MeanOffer(actual,0),unlimited,fast);
                        delayed.Add(slow,MeanOffer(actual,32),unlimited,fast);
                        // Remove only the additional respiratory response.
                        // At these prices and efficiency the heat difference
                        // is twice the water difference in J and mg.
                        var a0=PowerAccount(actual.Low,actual.High,instant,extraEvaporation:false);
                        var b0=PowerAccount(actual.Low,actual.High,lag,extraEvaporation:false);
                        double dh=b0.Body.StoredJ.Value-a0.Body.StoredJ.Value;
                        double dw=b0.Body.WaterChangeMg.Value-a0.Body.WaterChangeMg.Value;
                        if(a0.LeftDebtJ!=fast.LeftDebtJ||b0.LeftDebtJ!=slow.LeftDebtJ||
                            !NearToe(dh,2*dw)||!NearToe(dh,.25*(slow.Body.MetabolicJ.Value-fast.Body.MetabolicJ.Value))||
                            !NearToe(slow.Body.StoredJ.Value-fast.Body.StoredJ.Value,
                                2*(slow.Body.WaterChangeMg.Value-fast.Body.WaterChangeMg.Value)))
                            throw new Exception("Dry control changed the power law or broke mass balance");
                        if(dh< -1e-10&&dw< -1e-10)dryLower++;
                        dryHeat+=dh;dryWater+=dw;
                        double forecast=PowerAccount(prior.Low,prior.High,lag).LeftMinimumJ;
                        double x=slow.LeftMinimumJ-forecast;
                        double y=fast.LeftMinimumJ-PowerAccount(prior.Low,prior.High,instant).LeftMinimumJ;
                        double portion=PowerAccount(velocity.Low,velocity.High,lag).LeftMinimumJ-forecast;
                        double timing=PowerAccount(time.Low,time.High,lag).LeftMinimumJ-forecast;
                        const double margin=.0001;
                        bool a=Math.Abs(portion)>=margin,b=Math.Abs(timing)>=margin;
                        if(Math.Abs(x)<margin){
                            if(a||b)hidden++;
                        }else if(a&&b)either++;
                        else if(a)speedOnly++;
                        else if(b)clockOnly++;
                        else joint++;
                        if(x*y<0&&Math.Min(Math.Abs(x),Math.Abs(y))>=margin)opposite++;
                        if(x*y<0&&Math.Min(Math.Abs(x),Math.Abs(y))>1e-10)smaller++;
                        if(Math.Abs(x)>=margin)large++;
                    }
                }
                full.Show(interval,-1);immediate.Show(interval,0);delayed.Show(interval,32);
                Console.WriteLine("    No extra cooling {0} heat {1:F8} water {2:F8} lower {3}",
                    interval,dryHeat*1000/delayed.Total,dryWater*1e6/delayed.Total,dryLower);
                Console.WriteLine("    Power shift {0} n {1} speed {2} clock {3} either {4} joint {5} hidden {6} reversals {7}/{8}",
                    interval,large,speedOnly,clockOnly,either,joint,hidden,opposite,smaller);
                Check(delayed.Total==512&&immediate.Total==512&&full.Total==512&&
                    speedOnly+clockOnly+either+joint==large&&delayed.Higher==512&&immediate.Peak>full.Peak&&
                    delayed.Less>=510&&delayed.Peak<delayed.Uniform&&delayed.HeatUp==512&&delayed.WaterUp==512&&
                    dryHeat<0&&dryWater<0&&delayed.Remaining>0,
                    interval+" ms · Önceki sinyale göre ikmal gücü değişirken darbe dizisi ve son enerji, ısı, su hesabı korunuyor");
                if(interval==32)Check(large==31&&speedOnly==12&&clockOnly==12&&either==3&&joint==4&&hidden==7&&
                    opposite==2&&smaller==11,
                    "Kısa aralıkta eşik üstündeki rezerv farkları yalnız hıza, yalnız zamana veya ikisinin değişimine bağlı olabiliyor");
                if(interval==128)Check(delayed.Open==214&&immediate.Open==187&&delayed.More==1&&
                    NearToe(delayed.Heat,2*delayed.Water)&&dryLower>0,
                    "Geciken buharlaşma 250 ms sonundaki ısı ve su farkının yönünü değiştirebiliyor");
            }
        }
        static void RefillPowerChecks(){
            PowerLimits();PowerReference();PowerStudy();
        }
    }
}
