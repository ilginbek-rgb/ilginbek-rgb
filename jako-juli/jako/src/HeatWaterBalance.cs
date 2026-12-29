using System;

namespace Tunek
{
    // One interval, one reference body mass. Every rate is per kg of
    // body mass, never per kg of muscle. Null is an unknown measurement.
    internal struct BodyFlux
    {
        internal double? MetabolicW {get;set;}
        internal double? WorkOutW {get;set;}
        internal double? DryOutW {get;set;}
        internal double? EvaporationMgPerSec {get;set;}
        internal double? OtherLossMgPerSec {get;set;}
        internal double? GainMgPerSec {get;set;}
        internal double? LatentJPerMg {get;set;}

        internal static double FromMgPerGramHour(double value){
            return value/3.6;
        }
    }

    // Offline accounting only. The application's water, reserve and pixel
    // scales have no calibrated conversion to these units. No Bird input.
    internal sealed class HeatWaterBalance
    {
        internal readonly double Seconds;
        internal readonly double? MetabolicJ, WorkOutJ, DryOutJ, EvaporativeJ;
        internal readonly double? EvaporatedMg, OtherLossMg, GainMg;
        internal double? StoredJ {
            get{return Finite(MetabolicJ-WorkOutJ-DryOutJ-EvaporativeJ);}
        }
        internal double? WaterChangeMg {
            get{return Finite(GainMg-OtherLossMg-EvaporatedMg);}
        }
        internal HeatWaterBalance(){
            MetabolicJ=WorkOutJ=DryOutJ=EvaporativeJ=0;
            EvaporatedMg=OtherLossMg=GainMg=0;
        }
        static double? Finite(double? value){
            if(value.HasValue&&(double.IsNaN(value.Value)||double.IsInfinity(value.Value)))
                throw new OverflowException("Non-finite body balance");
            return value;
        }
        static void Validate(double? rate,string field,bool signed=false){
            if(rate.HasValue&&(double.IsNaN(rate.Value)||double.IsInfinity(rate.Value)||(!signed&&rate.Value<0)))
                throw new ArgumentOutOfRangeException(field);
        }
        internal HeatWaterBalance Add(double seconds,BodyFlux flux){
            Validate(seconds,"seconds");
            if(seconds<=0||Seconds+seconds<=Seconds)throw new ArgumentOutOfRangeException("seconds");
            Validate(flux.MetabolicW,"MetabolicW");
            Validate(flux.WorkOutW,"WorkOutW");
            Validate(flux.DryOutW,"DryOutW",true);
            Validate(flux.GainMgPerSec,"GainMgPerSec");
            Validate(flux.OtherLossMgPerSec,"OtherLossMgPerSec");
            Validate(flux.EvaporationMgPerSec,"EvaporationMgPerSec");
            Validate(flux.LatentJPerMg,"LatentJPerMg");
            if(flux.LatentJPerMg==0)throw new ArgumentOutOfRangeException("LatentJPerMg");
            return new HeatWaterBalance(this,seconds,flux);
        }
        HeatWaterBalance(HeatWaterBalance prior,double dt,BodyFlux f){
            Seconds=Finite(prior.Seconds+dt).Value;
            MetabolicJ=Finite(prior.MetabolicJ+dt*f.MetabolicW);
            WorkOutJ=Finite(prior.WorkOutJ+dt*f.WorkOutW);
            DryOutJ=Finite(prior.DryOutJ+dt*f.DryOutW);
            GainMg=Finite(prior.GainMg+dt*f.GainMgPerSec);
            OtherLossMg=Finite(prior.OtherLossMg+dt*f.OtherLossMgPerSec);
            // The very same water term cools the bird. Apply the coefficient
            // inside this interval, before summing across different conditions.
            double? mass=Finite(dt*f.EvaporationMgPerSec);
            EvaporatedMg=Finite(prior.EvaporatedMg+mass);
            EvaporativeJ=Finite(prior.EvaporativeJ+(f.EvaporationMgPerSec==0?0:mass*f.LatentJPerMg));
        }
    }
}
