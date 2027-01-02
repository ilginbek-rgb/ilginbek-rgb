using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Delays=Tunek.HeatWaterBalance.ShearTrace.FibreDelays;

namespace Tunek
{
    public static partial class Checks
    {
        static void FibreQueues(){
            int rejected=0,steps=0;
            foreach(int invalid in new[]{int.MinValue,-1,0,31,32,int.MaxValue}){
                foreach(var layout in new[]{new Delays(3,3,invalid),new Delays(3,invalid,3),new Delays(invalid,3,3)})
                    try{new Shear(true,24,delays:layout);}catch(ArgumentOutOfRangeException){rejected++;}
            }
            var rng=new Random(94028);
            for(int delay=1;delay<=30;delay++){
                var synapse=new PlantarAfferents.Synapse(delay);
                var baseline=new PlantarAfferents.Synapse();
                var history=new bool[512];
                for(int t=0;t<history.Length;t++){
                    history[t]=t<40||rng.Next(3)==0;
                    double amount=synapse.Advance(history[t]);
                    if((amount>0)!=(t>=delay&&history[t-delay]))throw new Exception("Impulse in wrong slot");
                    if(delay==3&&(baseline.Advance(history[t])!=amount||
                        baseline.WeightedConductance!=synapse.WeightedConductance||
                        baseline.Conductance!=synapse.Conductance))throw new Exception("Default conduction changed");
                    steps++;
                }
            }
            Check(rejected==18&&steps==15360,
                "Sabit iletim kuyruğunun tüm uzunluklarında ardışık atımlar korunuyor, varsayılan gecikme değişmiyor");
        }

        static void FibreReference(bool activity=false){
            var random=new Random(71094);
            double error=0;int samples=0,split=0;
            foreach(var ticks in new[]{new[]{3,3,3},new[]{2,3,4},new[]{4,3,2},new[]{3,4,2},new[]{1,17,30},new[]{4,4,4}})
            foreach(double spread in new[]{0,.25,.5})foreach(bool weighted in new[]{false,true})
            foreach(bool rate in new[]{false,true})foreach(double gain in new[]{13.5,24.0}){
                var layout=new Delays(ticks[0],ticks[1],ticks[2]);
                if(activity&&!weighted)continue;
                var site=activity?new Shear(rate,gain,FootTransmission.ActivityRecovery,spread,delays:layout):
                    new Shear(rate,gain,weighted,spread,delays:layout);
                var pos=new double[250];var neg=new double[250];
                double x=0;
                for(int t=0;t<250;t++){
                    double value=t>=90&&t<130?0:random.NextDouble()*2-1;
                    site.Observe(value);
                    x=Shear.Integrate(x,value,rate,out pos[t],out neg[t]);
                }
                foreach(bool positive in new[]{true,false}){
                    var masks=new int[250];
                    var batch=PopulationReference(positive?pos:neg,gain,spread,weighted,ticks,activity,masks);
                    for(int i=0;i<batch.Length;i++){
                        var a=site.Read(i+1,positive);var b=batch[i];
                        if(a.Emitted!=b.Emitted||a.Arrivals!=b.Arrivals||a.RelayPulses!=b.RelayPulses||
                            site.ArrivalMask(i+1,positive)!=masks[i])
                            throw new Exception("Dispersed conduction differs from impulse history");
                        if(spread==0&&a.Arrivals>0&&a.Arrivals<3)split++;
                        error=Math.Max(error,Math.Abs(a.Sum-b.Sum));samples++;
                    }
                }
            }
            Console.WriteLine("    Fibre history {0} split {1} error {2:E7}",samples,split,error);
            Check(samples==(activity?36000:72000)&&split>0&&error<1e-10,activity?
                "Her sinir ucunun kendi varış geçmişiyle hızlanan toparlanması bağımsız zaman integraliyle uyuşuyor":
                "Eşit duyarlılıktaki uçlar da farklı zamanlarda iletebiliyor. Salım ve aktarım doğrudan geçmiş hesabıyla uyuşuyor");
        }

        // First impulses at tick one, then four refractory ticks. A
        // shortened observation must not charge for future arrivals.
        static void FibreReserve(){
            var a=new Shear(true,24,true,delays:new Delays(2,3,4));
            var b=new Shear(true,24,true,delays:new Delays(4,3,2));
            // Each foot receives half the total capacity. Six emissions,
            // six arrivals and six full releases draw from one side.
            var full=new HeatWaterBalance.SensoryReserve(36*ReserveUnit,0);
            int verified=0;
            for(int tick=1;tick<=5;tick++){
                a.Observe(.6);b.Observe(.6);
                var bill=a.Balance(0,SensoryFlux(),.5,4,.5,ReserveUnit,ReserveUnit,ReserveUnit,
                    full,null,ReserveUnit,b);
                int arrived=2*Math.Max(0,tick-2);
                if(bill==null||bill.Signals.Emissions!=6||bill.Signals.Arrivals!=arrived||
                    bill.Signals.ReleaseWeight!=arrived||bill.Signals.Relays!=0||
                    bill.LeftDebtJ!=(6+2*arrived)*ReserveUnit||bill.RightDebtJ!=0)
                    throw new Exception("Premature or duplicate charge");
                verified++;
            }
            Check(verified==5,"İki bölgeden aynı anda çıkan altı darbenin varış ve salım bedeli üç ayrı adımda ödeniyor");
        }
    }
}
