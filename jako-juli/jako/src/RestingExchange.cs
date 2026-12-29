using System;

namespace Tunek
{
    // Offline powers for one whole resting bird. Never supply watts per kg
    // or mix a study-wide mean mass with a smaller reporting subgroup.
    internal sealed class RestingExchange
    {
        readonly double metabolicW,evaporationW,latent;
        internal readonly double MetabolicJ,EvaporativeJ,EvaporatedMg;
        internal readonly double? CoolingRatio;
        static double Checked(double value){
            if(double.IsNaN(value)||double.IsInfinity(value))
                throw new OverflowException("Non-finite exchange");
            return value;
        }
        static void Validate(double value,string field,bool allowZero){
            if(!SensoryTrace.Finite(value)||value<0||(!allowZero&&value==0))
                throw new ArgumentOutOfRangeException(field);
        }
        internal RestingExchange(double seconds,double metabolicW,double evaporationW,double latentJPerMg){
            Validate(seconds,"seconds",false);
            Validate(metabolicW,"metabolicW",true);
            Validate(evaporationW,"evaporationW",true);
            Validate(latentJPerMg,"latentJPerMg",false);
            this.metabolicW=metabolicW;this.evaporationW=evaporationW;latent=latentJPerMg;
            MetabolicJ=Checked(metabolicW*seconds);
            EvaporativeJ=Checked(evaporationW*seconds);
            EvaporatedMg=Checked(EvaporativeJ/latent);
            // Dry heat can enter from the environment. Do not clamp to one.
            CoolingRatio=metabolicW==0?(double?)null:Checked(evaporationW/metabolicW);
        }
        internal BodyFlux PerKg(double massKg){
            Validate(massKg,"massKg",false);
            // Dry exchange, external work, water inputs and other losses
            // stay unknown. Fill only those rates measured over this interval.
            return new BodyFlux{
                MetabolicW=Checked(metabolicW/massKg),
                EvaporationMgPerSec=Checked(evaporationW/latent/massKg),
                LatentJPerMg=latent
            };
        }
    }
}
