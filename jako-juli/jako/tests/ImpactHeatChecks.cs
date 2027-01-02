using System;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Power=Tunek.HeatWaterBalance.RefillPower;

namespace Tunek
{
    public static partial class Checks
    {
        static void ImpactHeatChecks(){
            var power=new Power(.25,32,FootTickJ);
            var fixedHit=new Impact(.25,-.1,1,.5,.01,.04,.12,.4,.25,2,2);
            var fixedTrace=ContactSample(new Motion(fixedHit,0),120,.5,64,1);
            int bad=0;
            foreach(int tick in new[]{-1,251})
                try{fixedTrace.ImpactHeat(tick);}catch(ArgumentOutOfRangeException){bad++;}
            var flux=SensoryFlux();flux.DryOutW=null;
            var missing=fixedTrace.Balance(Source.Combined,1,flux,.5,4,.5,ReserveUnit,ReserveUnit,
                .5*ReserveUnit,ReserveUnit,shearSupply,null,power,0,true);
            Check(bad==2&&missing.Body.StoredJ==null&&missing.Body.DryOutJ==null&&
                missing.Body.WaterChangeMg.HasValue&&fixedTrace.ImpactHeat(120)==0&&
                NearToe(2*fixedTrace.ImpactHeat(125),fixedTrace.ImpactHeat(130))&&
                fixedTrace.ImpactHeat(130)==fixedTrace.ImpactHeat(135)&&
                fixedTrace.ImpactHeat(135)==fixedTrace.ImpactHeat(250),
                "Sıkışma sonunda darbe ısısı sabit kalıyor. Eksik ısı akışı bilinmeyen olarak korunuyor");

            // Reconstruct loss from relative kinetic energy at the last
            // instant of loading. Later recoil returns only the elastic
            // part. Compare a sliding-only control at the same onset.
            var rng=new Random(178654);
            double worst=0,areaError=0;
            int n=0,partial=0,elastic=0,plastic=0;
            for(int i=0;i<128;i++){
                double onset=i%2==0?239+10.99*rng.NextDouble():100+2*rng.NextDouble();
                double closing=.12+.21*rng.NextDouble(),ratio=.4+2*rng.NextDouble();
                double compression=.01025+.004*rng.NextDouble();
                double bounce=i%5==0?1:i%5==1?0:rng.NextDouble();
                double fraction=i%7==0?0:i%7==1?1:rng.NextDouble();
                double sliding=i%3==0?0:rng.NextDouble();
                double drift=2*rng.NextDouble()-1;
                var hit=new Impact(closing,drift,ratio,bounce,compression,.14,.12,.38,fraction,2,2);
                var trace=ContactSample(new Motion(hit,8),onset,.25,64,1);
                var a=ContactBill(trace,Source.Combined,power,i%2,heatShare:sliding);
                var b=ContactBill(trace,Source.Combined,power,i%2,heatShare:sliding,includeImpactHeat:true);
                SameRefillTraffic(a,b);
                double previous=0,area=0;
                for(int t=1;t<=250;t++){
                    double age=Math.Max(0,(t-onset)*.001);
                    var point=hit.Normal.At(Math.Min(age,compression));
                    double v=point.BodyMps-point.SupportMps;
                    double kinetic=.5*ratio/(1+ratio)*(closing*closing-v*v);
                    double heat=kinetic*(1-bounce*bounce)*fraction;
                    worst=Math.Max(worst,Math.Abs(heat-trace.ImpactHeat(t)));
                    if(trace.ImpactHeat(t)<trace.ImpactHeat(t-1))throw new Exception("Recovered dissipated heat");
                    area+=.0005*(previous+heat);previous=heat;n++;
                }
                if(onset+1000*compression>250&&previous>0)partial++;
                if(bounce==1){
                    if(trace.ImpactHeat(250)!=0||a.Body.StoredJ!=b.Body.StoredJ)
                        throw new Exception("Elastic rebound generated heat");
                    elastic++;
                }
                if(bounce==0&&previous>0)plastic++;
                var x=a.Body;var y=b.Body;
                areaError=Math.Max(areaError,Math.Abs(y.HeatAreaJs.Value-x.HeatAreaJs.Value-area));
                if(!NearToe(y.StoredJ.Value-x.StoredJ.Value,previous)||
                    !NearToe(x.DryOutJ.Value-y.DryOutJ.Value,previous)||x.MetabolicJ!=y.MetabolicJ||
                    x.WorkOutJ!=y.WorkOutJ||x.WaterChangeMg!=y.WaterChangeMg||x.EvaporatedMg!=y.EvaporatedMg||
                    a.PendingBreathMg!=b.PendingBreathMg||a.QuietRefillMs!=b.QuietRefillMs||
                    !a.AfterDraws.At(40).HeatJ.HasValue||!a.AfterDraws.At(40).Equals(b.AfterDraws.At(40))||
                    a.LeftMinimumJ!=b.LeftMinimumJ||a.RightMinimumJ!=b.RightMinimumJ)
                    throw new Exception("Impact energy charged twice or confused with fuel");
            }
            Console.WriteLine("    Impact reference {0} partial {1} elastic {2} plastic {3} energy {4:E5} area {5:E5}",
                n,partial,elastic,plastic,worst,areaError);
            Check(n==32000&&partial>0&&elastic>0&&plastic>0&&worst<1e-12&&areaError<1e-12,
                "Darbe ısısı iki cismin bağıl hareketinden hesaplanan kayıpla uyumlu. Sinyal, su ve yakıt hesabı aynı");
        }
    }
}
