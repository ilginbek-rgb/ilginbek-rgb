using System;
using Lag=Tunek.HeatWaterBalance.RespiratoryLag;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Supply=Tunek.HeatWaterBalance.SensoryReserve;
using Tail=Tunek.HeatWaterBalance.RefillPower.Replay.QuietExchange;

namespace Tunek
{
    public static partial class Checks
    {
        static void QuietExchangeChecks(){
            var rng=new Random(531873);int cases=0,probes=0;
            double worst=0;
            // Allocate each tick independently, then decay respiratory
            // stock and new input by their respective ages. Compare with
            // direct queries in arbitrary order, including equal rates.
            foreach(double tau in new[]{0.0,.25,32,40,40.0000001,5000})
            foreach(double share in new[]{0,.5,1})
            foreach(Lag.InputTiming timing in Enum.GetValues(typeof(Lag.InputTiming)))
            for(int i=0;i<12;i++){
                double floor=i==0?1:.15+.7*rng.NextDouble();
                var supply=new Supply(4,.3+.5*rng.NextDouble(),.6+.4*rng.NextDouble());
                var replay=new Power.Replay(new Power(floor,tau,1.5));
                var l=new LocalSupply();var r=new LocalSupply();
                double rate=tau==0?0:Math.Exp(-1/tau);
                for(int j=0;j<20;j++){
                    double a=rng.NextDouble()*2,b=rng.NextDouble()*2;
                    replay.Offer(0,a);replay.Offer(1,b);
                    l.Activity=rate*l.Activity+(1-rate)*Math.Min(1,a/1.5);
                    r.Activity=rate*r.Activity+(1-rate)*Math.Min(1,b/1.5);
                }
                l.Debt=i%4==0?0:1+70*rng.NextDouble();
                r.Debt=i%5==0?0:1+70*rng.NextDouble();
                double unit=supply.RechargeW*.0005*supply.Efficiency;
                double stock=.002*rng.NextDouble(),pending=stock,input=0;
                var tail=new Tail(replay,l.Debt*unit,r.Debt*unit,share,supply,
                    new Lag(.1875,40,timing),stock,4,.5,2);
                // Later recruitment cannot change an earlier snapshot.
                replay.Offer(0,0);replay.Offer(1,1.5);
                double hold=Math.Exp(-.025);
                double fresh=timing==Lag.InputTiming.Opening?hold:
                    timing==Lag.InputTiming.Closing?1:40*(1-hold);
                int filled=-1;
                for(int t=0;t<=600;t++){
                    if(filled<0&&l.Debt+r.Debt==0)filled=t;
                    if(t%13==0||t==filled||t==tail.FullMs-1||t==600){
                        var point=tail.At(t);
                        double lost=stock+.1875*input-pending;
                        foreach(double err in new[]{point.LeftDebtJ-unit*l.Debt,point.RightDebtJ-unit*r.Debt,
                            point.InputJ-input,point.ProducedMg-.125*input,point.PendingMg-pending,
                            point.EvaporatedMg-lost,point.HeatJ.Value-((1-supply.Efficiency)*input-2*lost),
                            point.WaterMg-(.125*input-lost)})worst=Math.Max(worst,Math.Abs(err));
                        probes++;
                    }
                    double paid=SupplyStep(ref l,ref r,0,0,share,floor,rate)*unit/supply.Efficiency;
                    pending=hold*pending+fresh*.1875*paid;input+=paid;
                }
                if(filled<0||tail.FullMs!=filled||tail.At(0).PendingMg!=stock)
                    throw new Exception("Recovery time or snapshot changed");
                cases++;
            }
            Console.WriteLine("    Quiet exchange cases {0} probes {1} worst {2:E6}",cases,probes,worst);
            Check(cases==648&&probes>30000&&worst<1e-11,
                "İki ayağın etkinliğe bağlı ikmali, ısı ve suyu üç solunum zamanlamasında bağımsız adım hesabına uyuyor");
            QuietExchangeLimits();
        }

        static void QuietExchangeLimits(){
            var power=new Power.Replay(new Power(1,32,1));
            var lag=new Lag(.1875,40);var both=new Supply(20,2000,1);
            var pair=new Tail(power,1.5,2.25,.5,both,lag,.01,4,.5,null);
            var a=pair.At(1);var b=pair.At(2);
            var idle=new Tail(power,1,0,1,new Supply(2,0),lag,.25,4,.5,2);
            var end=idle.At(int.MaxValue);
            // The first shared tick pays exactly the final 0.25.
            Check(a.LeftDebtJ==.5&&a.RightDebtJ==1.25&&b.LeftDebtJ==0&&b.RightDebtJ==0&&
                b.InputJ==3.75&&!b.HeatJ.HasValue&&pair.FullMs==2&&idle.FullMs==null&&
                end.LeftDebtJ==1&&end.InputJ==0&&end.PendingMg==0&&NearToe(end.HeatJ.Value,-.5),
                "İlk kısmi paylaşımda tamamlanma, bilinmeyen gizli ısı ve güç yokken bekleyen su ayrı izleniyor");
            var slowly=new Power.Replay(new Power(.5,1e15,1));
            var many=new Tail(slowly,0,2.0*int.MaxValue,1,new Supply(1e10,2000,1),lag,0,4,.5,2);
            var later=many.At(int.MaxValue);
            var before=many.At(1);
            int rejected=0;
            try{many.At(-1);}catch(ArgumentOutOfRangeException){rejected++;}
            try{lag.RepeatFading(2,1,-1,ref a.PendingMg,ref a.EvaporatedMg);}
            catch(ArgumentOutOfRangeException){rejected++;}
            try{new Tail(power,0,1,1,both,null,.1,4,.5,2);}catch(ArgumentException){rejected++;}
            try{new Tail(new Power.Replay(new Power(1,1,1),1),1,0,1,both,lag,0,4,.5,2);}
            catch(ArgumentException){rejected++;}
            var dry=new Tail(power,1,0,1,both,null,0,4,.5,null).At(1);
            Check(rejected==4&&dry.HeatJ==0&&dry.WaterMg==.125&&many.FullMs==null&&later.RightDebtJ==int.MaxValue&&
                later.InputJ==int.MaxValue&&before.InputJ==1&&
                Math.Abs(later.PendingMg-.1875/(Math.Exp(.025)-1))<1e-11,
                "Çok uzak sorgu her milisaniyeyi dolaşmadan sürüyor ve daha eski okumayı değiştirmiyor");
        }
    }
}
