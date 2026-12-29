using System;
using Limits=Tunek.HeatWaterBalance.Limits;

namespace Tunek
{
    // Offline point mass, SI inputs only. No desktop coordinates or Bird.
    // Count positive changes of kinetic plus gravitational energy. Assume
    // no external supply and no recovery of energy lost between samples.
    // This omits aerodynamic cost, wing motion and muscle efficiency.
    internal struct FlightWork
    {
        const double Gravity=9.81;
        double? level;
        internal double MinimumJ {get;private set;} // per reference kg

        static double Checked(double value){
            if(!SensoryTrace.Finite(value))throw new OverflowException("Non-finite flight energy");
            return value;
        }
        static double? Energy(double? speed,double? height){
            if(!speed.HasValue||!height.HasValue)return null;
            return Checked(.5*speed.Value*speed.Value+Gravity*height.Value);
        }
        internal static Limits MechanicalRange(Limits speed,Limits height){
            speed.Nonnegative();
            return new Limits(Energy(speed.Low??0,height.Low),Energy(speed.High,height.High));
        }
        // Independent, consecutive budgets. A reachable upper energy is
        // carried forward. Unused capacity cannot pay for a later climb.
        // Energy may fall freely, with no recovery to the next interval.
        internal static Limits? Reachable(Limits? previous,Limits next,double? workCeiling){
            if(!previous.HasValue||!workCeiling.HasValue)return null;
            if(Checked(workCeiling.Value)<0)throw new ArgumentOutOfRangeException("workCeiling");
            if(!previous.Value.High.HasValue)return next;
            double upper=Checked(previous.Value.High.Value+workCeiling.Value);
            // A rounded sum can lie one or two units below the same
            // endpoint supplied as a single number.
            double scale=Math.Max(Math.Abs(previous.Value.High.Value),workCeiling.Value);
            if(next.Low>upper&&next.Low.Value-upper<=4*2.2204460492503131e-16*scale)
                upper=next.Low.Value;
            return next.Common(new Limits(null,upper));
        }
        // Speed magnitude in m/s, height in m above a common reference.
        // At minimum cost keep the highest attainable energy. An increase
        // paid for earlier could save at most that same increase later.
        // One intermediate sample cannot take two different values.
        internal void Observe(Limits speed,Limits height){
            var range=MechanicalRange(speed,height);
            double? low=range.Low,high=range.High;
            if(low>level){
                MinimumJ=Checked(MinimumJ+Checked(low.Value-level.Value));
                level=low;
            }
            if(!level.HasValue||level>high)level=high;
        }

        // Same whole interval and reference kg as SharedEvaporation.
        // Dry exchange plus heat storage may be signed. A missing lower
        // bound leaves the thermal constraint open. Never assume zero.
        internal Limits? Evaporation(Limits oxygenMl,double? dryAndStorageMinJ,Limits waterNetMg,
            double energyJPerMl,double waterMgPerMl,double latentJPerMg){
            double? lower=dryAndStorageMinJ.HasValue?(double?)Checked(MinimumJ+dryAndStorageMinJ.Value):null;
            return HeatWaterBalance.SharedEvaporation(oxygenMl,new Limits(lower,null),waterNetMg,
                energyJPerMl,waterMgPerMl,latentJPerMg);
        }
    }
}
