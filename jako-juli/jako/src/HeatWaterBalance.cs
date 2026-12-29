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
        // Supply either a total or the two component rates for an interval.
        internal double? EvaporationMgPerSec {get;set;}
        internal double? SkinMgPerSec {get;set;}
        internal double? RespiratoryMgPerSec {get;set;}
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
        internal readonly double? SkinMg, RespiratoryMg;
        internal double? StoredJ {
            get{return Finite(MetabolicJ-WorkOutJ-DryOutJ-EvaporativeJ);}
        }
        internal double? WaterChangeMg {
            get{return Finite(GainMg-OtherLossMg-EvaporatedMg);}
        }
        // Equivalent change of the whole mass at a fixed heat capacity.
        // Never substitute a surface or core temperature for this average.
        internal double? MeanChangeK(double? capacityJPerKgK){
            ValidateCapacity(capacityJPerKgK);
            return Finite(StoredJ/capacityJPerKgK);
        }
        internal static double? HeatPerKg(double? changeK,double? capacityJPerKgK){
            ValidateCapacity(capacityJPerKgK);
            Validate(changeK,"changeK",true);
            return Finite(changeK*capacityJPerKgK);
        }
        static void ValidateCapacity(double? capacityJPerKgK){
            Validate(capacityJPerKgK,"capacityJPerKgK");
            if(capacityJPerKgK==0)throw new ArgumentOutOfRangeException("capacityJPerKgK");
        }
        internal HeatWaterBalance(){
            MetabolicJ=WorkOutJ=DryOutJ=EvaporativeJ=0;
            EvaporatedMg=OtherLossMg=GainMg=SkinMg=RespiratoryMg=0;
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
            Validate(flux.SkinMgPerSec,"SkinMgPerSec");
            Validate(flux.RespiratoryMgPerSec,"RespiratoryMgPerSec");
            if(flux.EvaporationMgPerSec.HasValue&&
                (flux.SkinMgPerSec.HasValue||flux.RespiratoryMgPerSec.HasValue))
                throw new ArgumentException("Supply evaporation once, as a total or by route.");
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
            // An explicit zero total bounds both nonnegative routes at zero.
            // A positive total gives no information about the split.
            double? skin=Finite(f.EvaporationMgPerSec==0?0:dt*f.SkinMgPerSec);
            double? breath=Finite(f.EvaporationMgPerSec==0?0:dt*f.RespiratoryMgPerSec);
            SkinMg=Finite(prior.SkinMg+skin);
            RespiratoryMg=Finite(prior.RespiratoryMg+breath);
            double? mass=Finite(f.EvaporationMgPerSec.HasValue?dt*f.EvaporationMgPerSec:skin+breath);
            EvaporatedMg=Finite(prior.EvaporatedMg+mass);
            bool dry=f.EvaporationMgPerSec==0||(f.SkinMgPerSec==0&&f.RespiratoryMgPerSec==0);
            EvaporativeJ=Finite(prior.EvaporativeJ+(dry?0:mass*f.LatentJPerMg));
        }
    }
}
