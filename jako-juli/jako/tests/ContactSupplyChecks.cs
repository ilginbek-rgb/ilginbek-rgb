using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using ContactTrace=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Balance=Tunek.HeatWaterBalance.FootBalance;
using Supply=Tunek.HeatWaterBalance.SensoryReserve;
using Traffic=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        static ContactTrace ContactSample(Motion path,double onset,double phase,int samples,double gain,double contrast=.6){
            return new ContactTrace(path,onset,40,.00135,.00025,phase,contrast,samples,24,.5,
                new Shear.FibreDelays(2,3,4),gain);
        }
        static Balance ContactBill(ContactTrace trace,Source source,Power law,int side=0,Supply supply=null,
            double heatShare=0,bool includeImpactHeat=false){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return trace.Balance(source,side,flux,.5,4,.5,ReserveUnit,ReserveUnit,.5*ReserveUnit,
                ReserveUnit,supply??shearSupply,shearLag,law,heatShare,includeImpactHeat);
        }
        static bool SameContactTick(Traffic a,Traffic b){
            return a.Emitted==b.Emitted&&a.Arrivals==b.Arrivals&&a.RelayPulses==b.RelayPulses&&NearToe(a.Sum,b.Sum);
        }
        static Traffic SiteTraffic(Shear a,Shear b,int tick){
            var sum=a.Read(tick,true);
            sum.Include(a.Read(tick,false));sum.Include(b.Read(tick,true));sum.Include(b.Read(tick,false));
            return sum;
        }
        static void ContactLimits(){
            var m=new HeatWaterBalance.ObliqueContact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2);
            var held=new Motion(m,-12,Motion.DriveLimit.HoldEnd);
            var law=new Power(.25,32,FootTickJ);
            var a=ContactSample(held,128,.25,64,1,0);
            var x=ContactBill(a,Source.Combined,law);
            var y=new TractionReadout(held,128,law).Bill;
            SameRefillTraffic(x,y);
            int bad=0;
            foreach(double onset in new[]{-1.0,250,double.NaN,double.PositiveInfinity})
                try{ContactSample(held,onset,0,64,1);}catch(ArgumentOutOfRangeException){bad++;}
            foreach(int tick in new[]{0,251})
                try{a.Read(tick,Source.Combined);}catch(ArgumentOutOfRangeException){bad++;}
            try{a.Read(2,(Source)3);}catch(ArgumentOutOfRangeException){bad++;}
            try{ContactBill(a,Source.Combined,law,2);}catch(ArgumentOutOfRangeException){bad++;}
            var small=new Supply(x.LeftMinimumJ*1.999,shearSupply.RechargeW,.75);
            Check(bad==8&&x.LeftMinimumJ==y.LeftMinimumJ&&x.Body.StoredJ==y.Body.StoredJ&&
                ContactBill(a,Source.Combined,law,0,small)==null&&a.Read(156,Source.Combined).Arrivals==1,
                "Düz yüzeyde yalnız gerinim yolları maliyet oluşturuyor. Ayrılmadan sonra gelen sinyal de tutuluyor");
        }

        // Recreate the two groups independently, then convolve past draws
        // directly. Compute debt by reflecting cumulative draw minus supply
        // at zero. No access to the four traces inside the combined record.
        static void ContactReference(double fraction=0){
            var rng=new Random(58215);
            var law=new Power(.25,32,FootTickJ);
            var s=new Shear(true,24);
            for(int t=0;t<250;t++)s.Observe(0);
            var quiet=PowerAccount(s,null,law).Body;
            double worst=0;
            int both=0,pending=0,total=0;
            for(int i=0;i<64;i++){
                double time=i%4==0?107+rng.NextDouble()*10:rng.NextDouble()*10;
                double onset=128+time,phase=rng.NextDouble()*6-3,gain=.7+.8*rng.NextDouble();
                var m=new HeatWaterBalance.ObliqueContact(.18+.12*rng.NextDouble(),-.1,1,.4+.5*rng.NextDouble(),
                    .01025,.04,.12,.08+.5*rng.NextDouble(),.25,2,2);
                var path=new Motion(m,32*rng.NextDouble()-16,(Motion.DriveLimit)(i%3));
                var x=ContactSample(path,onset,phase,64,gain);
                var p=RecontactRecord(null,new RecontactLoad(m,time,phase,samples:64,driven:path),96,time,gain,true);
                var v=new Shear(false,24,FootTransmission.ActivityRecovery,.5,1,new Shear.FibreDelays(2,3,4));
                var u=new Shear(true,24,FootTransmission.ActivityRecovery,.5,1,new Shear.FibreDelays(2,3,4));
                var w=new Shear.Wave(m,40,path);
                double paid=0,draw=0,unused=0,offer=0,peak=0,debt=0,area=0,breath=0;
                var activity=new double[250];
                for(int t=0;t<250;t++){
                    v.Observe(w,(t-onset)*.001);u.Observe(w,(t-onset)*.001);
                }
                var pressure=RemainingReleases(p.Low,p.High);var shear=RemainingReleases(v,u);
                for(int t=0;t<250;t++){
                    worst=Math.Max(worst,Math.Abs(pressure[t+1]-x.Missing(t+1,Source.Pressure)));
                    worst=Math.Max(worst,Math.Abs(shear[t+1]-x.Missing(t+1,Source.Traction)));
                    var a=SiteTraffic(p.Low,p.High,t+1);var b=SiteTraffic(v,u,t+1);
                    if(!SameContactTick(a,x.Read(t+1,Source.Pressure))||!SameContactTick(b,x.Read(t+1,Source.Traction)))
                        throw new Exception("Contact component moved to another tick");
                    a.Include(b);
                    if(!SameContactTick(a,x.Read(t+1,Source.Combined)))throw new Exception("Merged signals changed");
                    double r=PowerDraw(p.Low,p.High,t+1),q=PowerDraw(v,u,t+1),cost=r+q;
                    cost+=fraction*ReserveUnit*(pressure[t]-pressure[t+1]+shear[t]-shear[t+1]);
                    if(r>0&&q>0)both++;
                    activity[t]=Math.Min(1,cost/FootTickJ);
                    double state=0;
                    for(int j=0;j<t;j++)state+=activity[j]*Math.Exp((j+1-t)/32.0)*(1-Math.Exp(-1.0/32));
                    offer+=FootTickJ*(.25+.75*state);
                    unused=Math.Max(unused,offer-draw);
                    draw+=cost;
                    peak=Math.Max(peak,debt+cost);
                    double next=draw+unused-offer,input=(debt+cost-next)/.75;
                    area+=.0005*(debt+next);
                    breath+=.1875*input*Math.Exp((t-250)/40.0);
                    debt=next;paid+=input;total++;
                }
                var account=RecoveryBill(x,law,fraction,i%2);
                var bill=account.Balance;
                worst=Math.Max(worst,Math.Abs(account.PendingJ-fraction*ReserveUnit*(pressure[250]+shear[250])));
                if(bill.Signals.Emissions>bill.Signals.Arrivals)pending++;
                double lost=.1875*paid-breath;
                foreach(double error in new[]{peak-bill.LeftMinimumJ-bill.RightMinimumJ,
                    debt-bill.Body.UnreplenishedJ,area-bill.LeftDebtAreaJs-bill.RightDebtAreaJs,
                    breath-bill.PendingBreathMg,bill.Body.MetabolicJ.Value-quiet.MetabolicJ.Value-paid,
                    bill.Body.StoredJ.Value-quiet.StoredJ.Value-(paid+debt-2*lost),
                    bill.Body.WaterChangeMg.Value-quiet.WaterChangeMg.Value-(paid/8-lost)})
                    worst=Math.Max(worst,Math.Abs(error));
            }
            Console.WriteLine("    Contact reference {0} simultaneous {1} in transit {2} worst {3:E5} share {4}",total,both,pending,worst,fraction);
            Check(total==16000&&both>0&&pending>0&&worst<1e-10,
                fraction+" · Basınç ve tutunma atımları aynı ayakta bir kez sayılıyor. Gecikmeli güç, ısı ve su hesabı bağımsız toplamla uyuşuyor");
        }
    }
}
