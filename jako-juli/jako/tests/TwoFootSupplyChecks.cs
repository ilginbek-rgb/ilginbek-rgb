using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Balance=Tunek.HeatWaterBalance.FootBalance;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Supply=Tunek.HeatWaterBalance.SensoryReserve;

namespace Tunek
{
    public static partial class Checks
    {
        static Balance TwoFootAccount(Shear a,Shear b,Shear c,Shear d,Power law,double share,Supply supply=null){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return Shear.PairedBalance(a,b,c,d,flux,.5,4,.5,ReserveUnit,ReserveUnit,.5*ReserveUnit,
                ReserveUnit,supply??shearSupply,shearLag,law,share);
        }
        static void TwoFootLimits(){
            var full=new Power(1,0,1);
            var pair=new Power.Replay(full);
            if(pair.QuietBoth(1.5,2.25,1,.5)!=2||pair.QuietBoth(2.25001,1.5,1,.5)!=3||
                pair.QuietBoth(2.25,1.5,1,0)!=3||pair.QuietBoth(1,1,1,1)!=1||
                pair.QuietBoth(0,0,0,0)!=0||pair.QuietBoth(0,1,0,1)!=null||
                pair.QuietBoth(double.Epsilon,0,2,1)!=1||
                pair.QuietBoth(0,2.0*int.MaxValue,1,1)!=int.MaxValue||
                pair.QuietBoth(1,2.0*int.MaxValue,1,1)!=null)
                throw new Exception("Partial transfer or overflow");
            var a=new Shear(true,24,true);var b=new Shear(true,24,true);
            var c=new Shear(true,24,true);var d=new Shear(true,24,true);
            int bad=0;
            foreach(double x in new[]{double.NaN,double.NegativeInfinity,-.1,1.1})
                try{TwoFootAccount(a,b,c,d,full,x);}catch(ArgumentOutOfRangeException){bad++;}
            try{TwoFootAccount(b,c,a,b,full,1);}catch(ArgumentException){bad++;}
            try{TwoFootAccount(null,c,d,b,full,1);}catch(ArgumentException){bad++;}
            if(TwoFootAccount(a,b,c,d,full,.5)!=null)throw new Exception("No samples");
            a.Observe(.6);
            try{TwoFootAccount(a,b,c,d,full,.5);}catch(ArgumentException){bad++;}
            var slow=new Power(.25,32,FootTickJ);
            for(int t=0;t<45;t++){
                if(t>0)a.Observe(t%2==0?.6:-.6);
                b.Observe(t%5==0?.4:-.3);c.Observe(0);d.Observe(0);
                var x=PowerAccount(a,b,slow);
                var y=TwoFootAccount(c,d,a,b,slow,.5);
                if(x.LeftMinimumJ!=y.RightMinimumJ||x.LeftDebtJ!=y.RightDebtJ||
                    x.QuietRefillMs!=y.QuietRefillMs||x.Body.StoredJ!=y.Body.StoredJ||
                    x.Body.WaterChangeMg!=y.Body.WaterChangeMg||y.LeftMinimumJ!=0)
                    throw new Exception("Silent foot changed single-foot result");
            }
            var empty=new Supply(0,100,1);
            var frozen=TwoFootAccount(a,b,c,d,slow,1,new Supply(1,0,1));
            Check(bad==7&&TwoFootAccount(a,b,c,d,slow,1,empty)==null&&frozen.QuietRefillMs==null&&
                frozen.Body.UnreplenishedJ>0,
                "İlk ayak dolduğu anda kısmi güç paylaşılabiliyor. Sessiz ayak tek taraflı hesabı değiştirmiyor");
        }

        // Independent tick-by-tick allocation. Ask for the fraction of a
        // supply line needed by each foot before accepting either request.
        // Old deficits are in units of one fully recruited local tick.
        struct LocalSupply {
            internal double Debt,Maximum,Area,Activity;
            internal double Rate(double floor){return floor+(1-floor)*Activity;}
            internal double Spend(double request,double opposite,double rate,double draw,double share,double decay){
                double used=Math.Min(request,1+share*(1-Math.Min(1,opposite)));
                double remaining=rate*Math.Max(0,request-used);
                Maximum=Math.Max(Maximum,Debt+draw);
                Area+=.0005*(Debt+remaining+draw);
                Debt=remaining+draw;
                Activity=Activity*decay+(1-decay)*Math.Min(1,draw/1.5);
                return used*rate;
            }
        }
        static double SupplyStep(ref LocalSupply a,ref LocalSupply b,double x,double y,double share,double floor,double decay){
            double u=a.Rate(floor),v=b.Rate(floor);
            double p=a.Debt/u,q=b.Debt/v;
            double input=a.Spend(p,q,u,x,share,decay)+b.Spend(q,p,v,y,share,decay);
            if(input>2+1e-12)throw new Exception("Duplicated supply");
            return input;
        }

        static void TwoFootReference(){
            var rng=new Random(4620017);
            int cases=0,steps=0,tails=0,partial=0;
            double worst=0;
            foreach(double tau in new[]{0.0,1,32,5000})
            foreach(double floor in new[]{.2,.65,1})
            foreach(double share in new[]{0,.25,.5,1}){
                var supply=new Supply(2,.32+.97*rng.NextDouble(),.6+.3*rng.NextDouble());
                double decay=tau==0?0:Math.Exp(-1/tau);
                double unit=supply.RechargeW*.0005*supply.Efficiency;
                var law=new Power(floor,tau,1.5*unit);
                var a=new Shear(true,24,true);var b=new Shear(true,24,true);
                var c=new Shear(true,24,true);var d=new Shear(true,24,true);
                var l=new LocalSupply();var r=new LocalSupply();
                var input=new double[250];double paid=0;
                for(int t=1;t<=250;t++){
                    a.Observe(t<81?2*rng.NextDouble()-1:0);
                    b.Observe(t%19==1?.7:0);
                    c.Observe(t<25||t>=166?0:2*rng.NextDouble()-1);
                    d.Observe(t>72&&t%8==0?-.9:0);
                    double x=PowerDraw(a,b,t)/unit,y=PowerDraw(c,d,t)/unit;
                    if(l.Debt>0&&l.Debt<l.Rate(floor)&&r.Debt>r.Rate(floor)&&share>0)partial++;
                    input[t-1]=SupplyStep(ref l,ref r,x,y,share,floor,decay)*unit/supply.Efficiency;
                    paid+=input[t-1];steps++;
                    if(t%16!=1&&t!=250)continue;
                    var point=TwoFootAccount(a,b,c,d,law,share,supply);
                    var swap=TwoFootAccount(c,d,a,b,law,share,supply);
                    var left=l;var right=r;int extra=0;
                    while(left.Debt+right.Debt>0){
                        SupplyStep(ref left,ref right,0,0,share,floor,decay);
                        if(++extra>100000)throw new Exception("Unexpected tail");
                    }
                    if(point.QuietRefillMs!=extra||swap.QuietRefillMs!=extra)
                        throw new Exception("Two feet recovery "+tau+" / "+floor+" / "+share+" / "+t+
                            " / "+point.QuietRefillMs+" vs "+extra);
                    tails++;
                    double pending=0;
                    for(int i=0;i<t;i++)pending+=.1875*input[i]*Math.Exp((i-t)/40.0);
                    double baseline=.001*t,debt=unit*(l.Debt+r.Debt),loss=.1875*paid-pending;
                    foreach(double error in new[]{
                        point.LeftMinimumJ-l.Maximum*unit,point.RightMinimumJ-r.Maximum*unit,
                        point.LeftDebtJ-l.Debt*unit,point.RightDebtJ-r.Debt*unit,
                        point.LeftDebtAreaJs-l.Area*unit,point.RightDebtAreaJs-r.Area*unit,
                        point.PendingBreathMg-pending,point.Body.UnreplenishedJ-debt,
                        point.Body.MetabolicJ.Value-(2*baseline+paid),
                        point.Body.StoredJ.Value-(.75*baseline+paid+debt-2*loss),
                        point.Body.WaterChangeMg.Value-(paid/8-loss),
                        point.LeftMinimumJ-swap.RightMinimumJ,point.RightMinimumJ-swap.LeftMinimumJ,
                        point.Body.StoredJ.Value-swap.Body.StoredJ.Value,
                        point.Body.WaterChangeMg.Value-swap.Body.WaterChangeMg.Value})
                        worst=Math.Max(worst,Math.Abs(error));
                }
                cases++;
            }
            Console.WriteLine("    Paired reference cases {0} steps {1} tails {2} partial {3} worst {4:E5}",
                cases,steps,tails,partial,worst);
            Check(cases==48&&tails==816&&steps==12000&&partial>0&&worst<1e-10,
                "İki ayağın açığı, ısısı, suyu ve toparlanma süresi bağımsız adım hesabıyla uyuşuyor");
        }
    }
}
