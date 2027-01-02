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
        // Use either total gain or its three parts. Food water is moisture
        // already present in the food, separate from metabolic production.
        internal double? GainMgPerSec {get;set;}
        internal double? DrinkingMgPerSec {get;set;}
        internal double? FoodWaterMgPerSec {get;set;}
        internal double? MetabolicWaterMgPerSec {get;set;}
        internal double? LatentJPerMg {get;set;}

        internal static double FromMgPerGramHour(double value){
            return value/3.6;
        }
    }

    // Offline accounting only. The application's water, reserve and pixel
    // scales have no calibrated conversion to these units. No Bird input.
    internal sealed partial class HeatWaterBalance
    {
        internal readonly double Seconds;
        internal readonly double? MetabolicJ, WorkOutJ, DryOutJ, EvaporativeJ;
        internal readonly double? EvaporatedMg, OtherLossMg, GainMg;
        internal readonly double? SkinMg, RespiratoryMg;
        internal readonly double? DrinkingMg, FoodWaterMg, MetabolicWaterMg;
        // Extrema of cumulative changes relative to the starting point.
        // Rates are constant within an interval. Include zero at time zero
        // and keep the first boundary in case of an exact tie.
        internal readonly double? PeakStoredJ, PeakStoredAt, LowWaterMg, LowWaterAt;
        // Integrals above the initial heat and below the initial water balance.
        // Neither the baseline nor a duration is a physiological threshold.
        internal readonly double? HeatAreaJs, WaterAreaMgs, JointSeconds;
        // Integrate each balance only while both signs hold. Preserve units.
        internal readonly double? JointHeatAreaJs, JointWaterAreaMgs;
        // Strict overlap. A zero of either balance ends the current run,
        // even if the next interval departs immediately from that zero.
        internal readonly double? CurrentJointSeconds,LongestJointSeconds;
        struct PositiveSpan {
            internal readonly double From,To,Area;
            readonly double startHeight,endHeight;
            internal double AreaInside(double from,double to,double dt){
                if(to<=from)return 0;
                if(from==From&&to==To)return Area;
                // For a linear span its mean is its value at the midpoint.
                double fraction=((from-From)+.5*(to-from))/(To-From);
                fraction=Math.Max(0,Math.Min(1,fraction));
                return dt*(to-from)*(startHeight*(1-fraction)+endHeight*fraction);
            }
            internal PositiveSpan(double a,double b,double dt){
                From=To=Area=0;
                startHeight=Math.Max(0,a);endHeight=Math.Max(0,b);
                if(a<=0&&b<=0)return;
                if(a>=0&&b>=0){
                    To=1;Area=dt*(.5*a+.5*b);return;
                }
                // Scale before division to avoid overflowing a-b.
                double scale=Math.Max(Math.Abs(a),Math.Abs(b));
                double left=Math.Abs(a)/scale,right=Math.Abs(b)/scale;
                double ratio=left/(left+right);
                if(a>0){To=ratio;Area=.5*a*(dt*ratio);}
                else{From=ratio;To=1;Area=.5*b*(dt*(right/(left+right)));}
            }
        }
        // Subtracting separately accumulated gross totals can turn roundoff
        // into seconds of strict overlap. Sum signed rates before integrating.
        // Carry the small residual across intervals (Neumaier summation).
        struct BalanceSum {
            double total,correction;
            internal double Amount {get{return Finite(total+correction).Value;}}
            internal void Add(double x){
                double next=Finite(total+x).Value;
                double remainder=Math.Abs(total)>=Math.Abs(x)?(total-next)+x:(x-next)+total;
                correction=Finite(correction+remainder).Value;
                total=next;
            }
            internal static BalanceSum? Advance(BalanceSum? prior,double dt,params double?[] terms){
                if(!prior.HasValue)return null;
                foreach(var term in terms)if(!term.HasValue)return null;
                var rate=new BalanceSum();
                foreach(var term in terms)rate.Add(term.Value);
                var result=prior.Value;
                result.Add(Finite(dt*rate.Amount).Value);
                return result;
            }
        }
        readonly BalanceSum? heatNet,waterNet;
        internal double? StoredJ {
            get{return heatNet.HasValue?(double?)heatNet.Value.Amount:null;}
        }
        internal double? WaterChangeMg {
            get{return waterNet.HasValue?(double?)waterNet.Value.Amount:null;}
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
            heatNet=waterNet=new BalanceSum();
            MetabolicJ=WorkOutJ=DryOutJ=EvaporativeJ=0;
            EvaporatedMg=OtherLossMg=GainMg=SkinMg=RespiratoryMg=0;
            DrinkingMg=FoodWaterMg=MetabolicWaterMg=0;
            PeakStoredJ=PeakStoredAt=LowWaterMg=LowWaterAt=0;
            HeatAreaJs=WaterAreaMgs=JointSeconds=0;
            JointHeatAreaJs=JointWaterAreaMgs=0;
            CurrentJointSeconds=LongestJointSeconds=0;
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
        // All energies in J/kg over the same interval. A lower limit for
        // dry loss or storage can be negative. Neither defaults to zero.
        // Latent heat is constant here, or a positive lower bound throughout.
        internal static double? EvaporationCeilingMg(double? metabolicMaxJ,double? workMinJ,
            double? dryMinJ,double? storedMinJ,double? latentMinJPerMg){
            Validate(metabolicMaxJ,"metabolicMaxJ");
            Validate(workMinJ,"workMinJ");
            Validate(dryMinJ,"dryMinJ",true);
            Validate(storedMinJ,"storedMinJ",true);
            Validate(latentMinJPerMg,"latentMinJPerMg");
            if(latentMinJPerMg==0)throw new ArgumentOutOfRangeException("latentMinJPerMg");
            double? available=Finite(metabolicMaxJ-workMinJ-dryMinJ-storedMinJ);
            if(available<0)throw new ArgumentException("Heat limits rule out even zero evaporation.");
            return Finite(available/latentMinJPerMg);
        }
        // Independent limits over one interval, all masses and energies
        // per reference kg. Null means that side was not supplied.
        internal struct Limits
        {
            internal readonly double? Low,High;
            internal Limits(double? low,double? high){
                Validate(low,"low",true);Validate(high,"high",true);
                if(low>high)throw new ArgumentException("Reversed limits.");
                Low=low;High=high;
            }
            internal void Nonnegative(){
                if(Low<0||High<0)throw new ArgumentOutOfRangeException("limits");
            }
            // An empty intersection is different from two unknown bounds.
            internal Limits? Common(Limits other){
                double? low=Low.HasValue&&other.Low.HasValue?
                    Math.Max(Low.Value,other.Low.Value):Low??other.Low;
                double? high=High.HasValue&&other.High.HasValue?
                    Math.Min(High.Value,other.High.Value):High??other.High;
                if(low>high)return null;
                return new Limits(low,high);
            }
        }
        // Outer limits only. Combinations within a range can still be
        // impossible if two measured quantities depend on one another.
        internal static Limits EvaporationByHeat(Limits metabolicJ,Limits workJ,Limits dryJ,
            Limits storedJ,Limits latentJPerMg){
            metabolicJ.Nonnegative();workJ.Nonnegative();latentJPerMg.Nonnegative();
            if(latentJPerMg.Low==0||latentJPerMg.High==0)
                throw new ArgumentOutOfRangeException("latentJPerMg");
            double? upper=EvaporationCeilingMg(metabolicJ.High,workJ.Low,dryJ.Low,storedJ.Low,latentJPerMg.Low);
            double? energy=Finite(metabolicJ.Low-workJ.High-dryJ.High-storedJ.High);
            double? lower=energy<=0?0:Finite(energy/latentJPerMg.High);
            return new Limits(lower,upper);
        }
        internal static Limits EvaporationByWater(Limits gainMg,Limits otherLossMg,Limits changeMg){
            gainMg.Nonnegative();otherLossMg.Nonnegative();
            double? lower=Finite(gainMg.Low-otherLossMg.High-changeMg.High);
            double? upper=Finite(gainMg.High-otherLossMg.Low-changeMg.Low);
            if(upper<0)throw new ArgumentException("Water limits rule out even zero evaporation.");
            return new Limits(lower<0?0:lower,upper);
        }
        // Upper bound on nonnegative work in one aerobic interval. The
        // coefficients and signed terms have the same units as in
        // SharedEvaporation. Require a finite oxygen ceiling and a lower
        // bound on dry exchange plus storage. Null means no solution.
        // Optional evaporation bounds apply to the loss itself. Net water
        // excludes metabolic production, so it cannot be clipped directly.
        internal static double? WorkCeiling(Limits oxygenMl,double dryAndStorageMinJ,Limits waterNetMg,
            double energyJPerMl,double waterMgPerMl,double latentJPerMg,Limits evaporationMg=default(Limits)){
            var choice=AllocateWork(0,oxygenMl,dryAndStorageMinJ,waterNetMg,
                energyJPerMl,waterMgPerMl,latentJPerMg,evaporationMg);
            return choice.HasValue?(double?)choice.Value.CeilingJ:null;
        }
        // Project both balances onto work. With only a lower heat bound
        // every admissible oxygen volume can dissipate unused capacity.
        // This gives all volumes able to supply SOME nonnegative work.
        // A finite upper heat bound can then make zero work infeasible.
        internal static Limits? WorkRange(Limits oxygenMl,double dryAndStorageMinJ,Limits waterNetMg,
            double energyJPerMl,double waterMgPerMl,double latentJPerMg,Limits evaporationMg,double? dryAndStorageMaxJ){
            Validate(dryAndStorageMaxJ,"dryAndStorageMaxJ",true);
            if(dryAndStorageMaxJ<dryAndStorageMinJ)throw new ArgumentOutOfRangeException("dryAndStorageMaxJ");
            var possible=AllocateWork(0,oxygenMl,dryAndStorageMinJ,waterNetMg,
                energyJPerMl,waterMgPerMl,latentJPerMg,evaporationMg);
            if(!possible.HasValue)return null;
            double high=possible.Value.CeilingJ;
            double? cap=evaporationMg.High,water=waterNetMg.High;
            if(!dryAndStorageMaxJ.HasValue||!cap.HasValue&&!water.HasValue)return new Limits(0,high);

            // Minimize eV - L min(cap, bV + water) - maxHeat. Before
            // the kink the slope is e-Lb. After it the slope is e>0.
            // Every intermediate work value is feasible by convexity.
            var volume=possible.Value.PossibleOxygenMl;
            double v=volume.Low.Value,e=energyJPerMl,b=waterMgPerMl,L=latentJPerMg;
            if(water.HasValue&&e<Finite(L*b).Value){
                double limit=volume.High.Value;
                if(cap.HasValue)limit=Math.Min(limit,Finite(cap-water).Value/b);
                v=Math.Max(v,limit);
            }
            double loss=water.HasValue?Finite(b*v+water).Value:cap.Value;
            if(cap.HasValue)loss=Math.Min(loss,cap.Value);
            double gain=Finite(e*v).Value,cooling=Finite(L*loss).Value;
            double low=Finite(gain-cooling-dryAndStorageMaxJ).Value;
            double scale=Math.Max(Math.Max(gain,Math.Abs(cooling)),Math.Abs(dryAndStorageMaxJ.Value));
            if(low<=16*2.2204460492503131e-16*scale)low=0;
            return new Limits(Math.Min(low,high),high);
        }
        // At fixed oxygen and loss the heat equation fixes the sum of
        // work and dry exchange plus storage. Independent intervals fill
        // their entire sum. Project that sum without pretending either
        // summand has been measured, or choosing one particular path.
        internal static Limits? OxygenForWorkRange(Limits workJ,Limits oxygenMl,Limits dryAndStorageJ,
            Limits waterNetMg,double energyJPerMl,double waterMgPerMl,double latentJPerMg,Limits evaporationMg){
            workJ.Nonnegative();
            if(!dryAndStorageJ.Low.HasValue)throw new ArgumentException("Heat floor required","dryAndStorageJ");
            double low=Finite(dryAndStorageJ.Low+(workJ.Low??0)).Value;
            double? high=Finite(dryAndStorageJ.High+workJ.High);
            var result=AllocateWork(0,oxygenMl,low,waterNetMg,energyJPerMl,waterMgPerMl,
                latentJPerMg,evaporationMg,high);
            return result.HasValue?(Limits?)result.Value.PossibleOxygenMl:null;
        }
        // Per reference kg over one interval. The fixed dry exchange
        // plus storage can be signed. Water lost by evaporation is fixed.
        internal struct FixedCooling {
            readonly Limits OxygenMl,WaterNetMg;
            readonly double DryAndStorageJ,EvaporationMg,EnergyJPerMl,WaterMgPerMl,LatentJPerMg;
            internal FixedCooling(Limits oxygenMl,Limits waterNetMg,double dryAndStorageJ,double evaporationMg,
                double energyJPerMl,double waterMgPerMl,double latentJPerMg){
                OxygenMl=oxygenMl;WaterNetMg=waterNetMg;DryAndStorageJ=dryAndStorageJ;
                EvaporationMg=evaporationMg;EnergyJPerMl=energyJPerMl;
                WaterMgPerMl=waterMgPerMl;LatentJPerMg=latentJPerMg;
            }
            internal Limits? Work(){
                return WorkRange(OxygenMl,DryAndStorageJ,WaterNetMg,EnergyJPerMl,WaterMgPerMl,LatentJPerMg,
                    new Limits(EvaporationMg,EvaporationMg),DryAndStorageJ);
            }
            internal double WaterYield {get{return WaterMgPerMl;}}
            internal double NetWater(double oxygenMl){
                return Finite(EvaporationMg-Finite(WaterMgPerMl*oxygenMl)).Value;
            }
            // Called only for work compatible with the measured bounds.
            internal double Volume(double work){
                double heat=Finite(DryAndStorageJ+Finite(LatentJPerMg*EvaporationMg)).Value;
                return Math.Max(0,Finite(Finite(work+heat)/EnergyJPerMl).Value);
            }
        }
        internal struct AerobicAllocation {
            internal double CeilingJ,OxygenMl,EvaporationMg,NetWaterMg,DryAndStorageJ;
            internal Limits PossibleOxygenMl;
        }
        // Intersect slope*V <= work + maxDryAndStorage + L*upper.
        // A missing water or evaporation ceiling adds no cut. Compare
        // before dividing to handle flat slopes and cancellation at ties.
        static bool LimitOxygen(ref double lo,ref double hi,double slope,double work,
            double maxDryAndStorage,double L,double? upper){
            if(!upper.HasValue)return true;
            double cooling=Finite(L*upper).Value;
            double top=Finite(work+maxDryAndStorage+cooling).Value;
            double left=Finite(slope*(slope<0?hi:lo)).Value;
            double scale=Math.Max(Math.Max(work,Math.Abs(maxDryAndStorage)),Math.Max(Math.Abs(cooling),Math.Abs(left)));
            if(left-top>16*2.2204460492503131e-16*scale)return false;
            if(slope>0)hi=Math.Max(lo,Math.Min(hi,top/slope));
            if(slope<0)lo=Math.Min(hi,Math.Max(lo,top/slope));
            return true;
        }
        // One compatible allocation for a fixed demand. With a finite
        // dry exchange + storage ceiling, less work is not always feasible.
        // Keep WorkCeiling's downward-closed contract separate.
        internal static AerobicAllocation? AllocateWork(double workJ,Limits oxygenMl,double dryAndStorageMinJ,
            Limits waterNetMg,double energyJPerMl,double waterMgPerMl,double latentJPerMg,Limits evaporationMg,
            double? dryAndStorageMaxJ=null){
            Validate(workJ,"workJ");
            Validate(dryAndStorageMaxJ,"dryAndStorageMaxJ",true);
            if(dryAndStorageMaxJ<dryAndStorageMinJ)throw new ArgumentOutOfRangeException("dryAndStorageMaxJ");
            oxygenMl.Nonnegative();evaporationMg.Nonnegative();
            Validate(dryAndStorageMinJ,"dryAndStorageMinJ",true);
            Validate(energyJPerMl,"energyJPerMl");Validate(waterMgPerMl,"waterMgPerMl");
            Validate(latentJPerMg,"latentJPerMg");
            if(!oxygenMl.High.HasValue)throw new ArgumentException("Finite oxygen ceiling required","oxygenMl");
            if(energyJPerMl==0||latentJPerMg==0)throw new ArgumentOutOfRangeException("conversion");
            const double rounding=16*2.2204460492503131e-16;
            double e=energyJPerMl,w=waterMgPerMl,L=latentJPerMg;
            double lo=oxygenMl.Low??0,hi=oxygenMl.High.Value;
            double floor=evaporationMg.Low??0;
            // Retain exactly those V for which wV + [net water] intersects
            // the measured evaporation interval. Handle zero yield separately.
            if(w==0){
                if(waterNetMg.High<floor||waterNetMg.Low>evaporationMg.High)return null;
            }else{
                double top=Finite(w*hi).Value;
                if(waterNetMg.High<floor){
                    double need=Finite(floor-waterNetMg.High).Value;
                    if(need-top>rounding*Math.Max(floor,need))return null;
                    lo=Math.Max(lo,Math.Min(hi,need/w));
                }
                if(evaporationMg.High.HasValue&&waterNetMg.Low.HasValue){
                    double room=Finite(evaporationMg.High-waterNetMg.Low).Value;
                    double used=w*lo;
                    if(used-room>rounding*Math.Max(used,evaporationMg.High.Value))return null;
                    hi=Math.Max(lo,Math.Min(hi,room/w));
                }
            }
            // At each V choose the least compatible evaporation. Work
            // increases up to the kink. Beyond it the slope is e-L*w.
            double v=hi;
            if(waterNetMg.Low.HasValue&&e<Finite(L*w).Value){
                double threshold=Finite(floor-waterNetMg.Low).Value;
                v=Math.Max(lo,Math.Min(hi,threshold/w));
            }
            double loss=Math.Max(floor,Finite(w*v+waterNetMg.Low)??floor);
            double gain=Finite(e*v).Value,cooling=Finite(L*loss).Value;
            double result=Finite(gain-cooling-dryAndStorageMinJ).Value;
            // Keep boundary ties at the scale of the participating terms.
            double scale=Math.Max(Math.Max(gain,cooling),Math.Max(workJ,Math.Abs(dryAndStorageMinJ)));
            if(workJ-result>rounding*scale)return null;
            // For a fixed demand, the smallest admissible evaporation is
            // max(floor, w*V + netLow). Both branches must fit the heat
            // budget. The water constraints have already bounded [lo,hi].
            // Keep the feasible optimizer v at rounded boundary ties.
            double q=Finite(workJ+dryAndStorageMinJ).Value;
            lo=Math.Max(lo,Math.Min(v,Finite(q+L*floor).Value/e));
            if(waterNetMg.Low.HasValue&&waterNetMg.Low.Value>floor-w*hi){
                double slope=Finite(e-L*w).Value;
                // A zero slope adds a constant constraint, already checked
                // at v. A negative slope puts an upper bound on oxygen.
                if(slope!=0){
                    double cut=Finite(q+L*waterNetMg.Low.Value).Value/slope;
                    if(slope>0)lo=Math.Max(lo,Math.Min(v,cut));
                    else hi=Math.Min(hi,Math.Max(v,cut));
                }
            }
            if(dryAndStorageMaxJ.HasValue){
                // The required evaporation (eV - work - maxDryAndStorage)/L
                // must fit below both lossHigh and wV + netHigh. Rebuild
                // the allocation because the old optimum may now be outside.
                double max=dryAndStorageMaxJ.Value;
                if(!LimitOxygen(ref lo,ref hi,e,workJ,max,L,evaporationMg.High)||
                    !LimitOxygen(ref lo,ref hi,Finite(e-L*w).Value,workJ,max,L,waterNetMg.High))return null;
                v=Math.Max(lo,Math.Min(hi,v));
                gain=Finite(e*v).Value;
                loss=Math.Max(floor,Finite(w*v+waterNetMg.Low)??floor);
                loss=Math.Max(loss,Finite((gain-workJ-max)/L).Value);
                cooling=Finite(L*loss).Value;
            }
            return new AerobicAllocation{
                PossibleOxygenMl=new Limits(lo,hi),
                CeilingJ=Math.Max(0,result),OxygenMl=v,EvaporationMg=loss,
                NetWaterMg=Finite(loss-w*v).Value,
                DryAndStorageJ=Math.Max(dryAndStorageMinJ,Finite(gain-cooling-workJ).Value)
            };
        }
        // One aerobic interval. Units per kg are mL oxygen, J for work
        // plus dry loss plus storage, and mg for non-metabolic water
        // gain minus other losses minus change in body water. The latter
        // two ranges are signed. At a shared oxygen volume V and evaporation
        // E we need both e*V = L*E + Q and E = b*V + W.
        internal static Limits? SharedEvaporation(Limits oxygenMl,Limits heatOutJ,Limits waterNetMg,
            double energyJPerMl,double waterMgPerMl,double latentJPerMg){
            oxygenMl.Nonnegative();
            Validate(energyJPerMl,"energyJPerMl");Validate(waterMgPerMl,"waterMgPerMl");
            Validate(latentJPerMg,"latentJPerMg");
            if(energyJPerMl==0||latentJPerMg==0)throw new ArgumentOutOfRangeException("conversion");
            double e=energyJPerMl,b=waterMgPerMl,L=latentJPerMg;
            double v=oxygenMl.Low??0;
            var range=new EvapConstraints();
            // Each constraint on its own, projected across the oxygen range.
            if(!range.Clip(-L,heatOutJ.High,-e*v)||
                !range.Clip(L,e*oxygenMl.High,-heatOutJ.Low)||
                !range.Clip(-1,-b*v,-waterNetMg.Low)||
                !range.Clip(1,b==0?0:b*oxygenMl.High,waterNetMg.High))return null;
            // The two implied V intervals must also intersect each other.
            // No division by the water yield. At zero yield the previous
            // four constraints are sufficient. At equal slopes test offsets.
            if(b!=0){
                double c=Finite(e-b*L).Value;
                if(!range.Clip(c,e*waterNetMg.High,b*heatOutJ.High)||
                    !range.Clip(-c,-e*waterNetMg.Low,-b*heatOutJ.Low))return null;
            }
            return range.Result;
        }
        // Intersect with coefficient * E <= x + y. Missing sides add no
        // constraint. Keep a second pair of endpoints to resolve numerical
        // ties after cancellation, without widening the reported interval.
        struct EvapConstraints
        {
            double low,relaxedLow;
            double? high,relaxedHigh;
            internal bool Clip(double coefficient,double? x,double? y){
                if(!x.HasValue||!y.HasValue)return true;
                double right=Finite(x+y).Value;
                const double rounding=16*2.2204460492503131e-16;
                double tol=rounding*Math.Max(Math.Abs(x.Value),Math.Abs(y.Value));
                if(coefficient==0)return right>=-tol;
                double bound=Finite(right/coefficient).Value;
                double pad=Finite(tol/Math.Abs(coefficient)).Value;
                if(coefficient<0){
                    low=Math.Max(low,bound);
                    relaxedLow=Math.Max(relaxedLow,bound-pad);
                }else{
                    high=Math.Min(high??bound,bound);
                    relaxedHigh=Math.Min(relaxedHigh??(bound+pad),bound+pad);
                }
                return !relaxedHigh.HasValue||relaxedLow<=relaxedHigh.Value;
            }
            internal Limits Result {
                get{
                    if(low>high){
                        double tie=Math.Max(relaxedLow,Math.Min(relaxedHigh.Value,.5*low+.5*high.Value));
                        return new Limits(tie,tie);
                    }
                    return new Limits(low,high);
                }
            }
        }

        // Oxidised substrate rate in mg/(s kg) times a specified mass yield.
        // This calculation does not infer oxidation from the contents of a bowl.
        internal static double? WaterFromSubstrate(double? oxidisedMgPerSec,double? waterYield){
            Validate(oxidisedMgPerSec,"oxidisedMgPerSec");
            Validate(waterYield,"waterYield");
            return oxidisedMgPerSec==0?0:Finite(oxidisedMgPerSec*waterYield);
        }
        // Isolated comparison for ONE completed window, foot and channel.
        // Never accumulate rolling snapshots. Baseline excludes all four
        // marginal costs (J/kg per event or per unit of release weight).
        // One alternative relay at a time. Assume immediate aerobic supply
        // with no additional mechanical output or compensatory cooling.
        internal static HeatWaterBalance SensoryWindow(PlantarAfferents.ReleaseWindow? observed,
            bool activity,BodyFlux other,double baselineOxygenMlPerSec,double energyJPerMl,double waterMgPerMl,
            double emitJ,double arrivalJ,double releaseJ,double relayJ){
            const double seconds=PlantarAfferents.WindowMs*PlantarAfferents.Step;
            return new HeatWaterBalance().AddSensory(seconds,observed,activity,other,baselineOxygenMlPerSec,
                energyJPerMl,waterMgPerMl,emitJ,arrivalJ,releaseJ,relayJ);
        }
        // Offline replay of two completed angle traces. Apply one common
        // baseline per millisecond. Charge a pulse in transit for its
        // emission and arrival on the respective sides of the delay.
        internal static HeatWaterBalance HockWindow(HockAfferents left,HockAfferents right,double now,
            BodyFlux other,double baseline,double oxygenEnergy,double oxygenWater,double emit,double arrival,double relay){
            if(left==null||right==null||left==right||!left.CompleteAt(now)||!right.CompleteAt(now))return null;
            var body=new HeatWaterBalance();
            for(int i=0;i<PlantarAfferents.WindowMs;i++){
                var a=left.Tick(i);var b=right.Tick(i);
                var events=new PlantarAfferents.ReleaseWindow{Emitted=a.Emitted+b.Emitted,
                    Arrivals=a.Arrived+b.Arrived,RelayPulses=a.Relayed+b.Relayed};
                body=body.AddSensory(PlantarAfferents.Step,events,false,other,baseline,oxygenEnergy,oxygenWater,
                    emit,arrival,0,relay);
            }
            return body;
        }
        // Same rising population used by the across-foot prediction.
        // Price raw relay spikes directly. No weighted alternative, synaptic
        // release term or inferred cost of learning enters this comparison.
        internal static HeatWaterBalance RisingWindow(PlantarAfferents pads,double now,BodyFlux other,
            double baseline,double oxygenEnergy,double oxygenWater,double emit,double arrival,double relay){
            if(pads==null)throw new ArgumentNullException("pads");
            if(!pads.Ready(now))return null;
            var raw=new PlantarAfferents.ReleaseWindow();
            for(int foot=0;foot<2;foot++){
                var events=pads.ReleaseAt(now,foot,1).Value;
                raw.Emitted+=events.Emitted;raw.Arrivals+=events.Arrivals;
                raw.RelayPulses+=pads.Pulses(foot,1);
            }
            return SensoryWindow(raw,false,other,baseline,oxygenEnergy,oxygenWater,emit,arrival,0,relay);
        }
        // One independent window, starting full. Do not accumulate
        // overlapping windows. Preserve the observed timing on both feet.
        internal static HeatWaterBalance RisingReserveWindow(PlantarAfferents pads,double now,BodyFlux other,
            double baseline,double oxygenEnergy,double oxygenWater,double emit,double arrival,double relay,
            SensoryReserve reserve){
            if(pads==null)throw new ArgumentNullException("pads");
            if(reserve==null)throw new ArgumentNullException("reserve");
            if(!pads.Ready(now))return null;
            var current=new HeatWaterBalance();
            for(long i=pads.ElapsedMs-PlantarAfferents.WindowMs+1;i<=pads.ElapsedMs;i++){
                current=current.AddSensory(PlantarAfferents.Step,pads.RisingTick(i),false,other,
                    baseline,oxygenEnergy,oxygenWater,emit,arrival,0,relay,reserve);
                if(current==null)return null;
            }
            return current;
        }
        // Cumulative counts let us reconcile the whole-body calculation
        // with the observed signals even when the rolling buffer has moved.
        internal struct SignalTotals {
            internal long Emissions,Arrivals,Relays;
            internal double ReleaseWeight;
            internal void Add(PlantarAfferents.ReleaseWindow w){
                Emissions+=w.Emitted;Arrivals+=w.Arrivals;Relays+=w.RelayPulses;
                ReleaseWeight+=w.Sum;
            }
        }
        // Normal motion in the support frame, per kg. A hypothetical
        // partition if fully arrested. No work, heat or water is booked.
        internal struct ClosingWork {
            internal double EnergyJ,HeatJ,OtherJ,CoolingEquivalentMg;
            internal static ClosingWork At(double closingPxPerSec,double pixelsPerMetre,
                                          double heatFraction,double latentJPerMg){
                Validate(closingPxPerSec,"closingPxPerSec");
                Validate(pixelsPerMetre,"pixelsPerMetre");
                if(pixelsPerMetre==0)throw new ArgumentOutOfRangeException("pixelsPerMetre");
                double speed=closingPxPerSec/pixelsPerMetre;
                return Partition(Finite(.5*speed*speed).Value,heatFraction,latentJPerMg);
            }
            internal static ClosingWork Partition(double energy,double heatFraction,double latentJPerMg){
                Validate(energy,"energy");
                Validate(heatFraction,"heatFraction");
                Validate(latentJPerMg,"latentJPerMg");
                if(heatFraction>1)throw new ArgumentOutOfRangeException("heatFraction");
                if(latentJPerMg==0)throw new ArgumentOutOfRangeException("latentJPerMg");
                double heat=heatFraction*energy;
                return new ClosingWork{EnergyJ=energy,HeatJ=heat,OtherJ=energy-heat,
                    CoolingEquivalentMg=Finite(heat/latentJPerMg).Value};
            }
        }
        // Positive axis points in the closing direction. Assume normal
        // sticking to a support whose speed U is prescribed. Its impulse
        // supplies -U*w per kg. Relative dissipation is w*w/2 even if the
        // bird gains kinetic energy in the stationary frame.
        internal struct MovingSupportWork {
            internal double MinDeltaJ,MaxDeltaJ,PeakSpeed;
            internal double LowSupplyJ,HighSupplyJ;
            internal ClosingWork Low,High;
            internal static MovingSupportWork Range(double minPx,double maxPx,double supportMps,
                double pixelsPerMetre,double heatFraction,double latentJPerMg){
                Validate(supportMps,"supportMps",true);
                if(maxPx<minPx)throw new ArgumentOutOfRangeException("maxPx");
                var low=ClosingWork.At(minPx,pixelsPerMetre,heatFraction,latentJPerMg);
                var high=ClosingWork.At(maxPx,pixelsPerMetre,heatFraction,latentJPerMg);
                double a=minPx/pixelsPerMetre,b=maxPx/pixelsPerMetre;
                double left=Finite(-supportMps*a).Value,right=Finite(-supportMps*b).Value;
                // Keep the two terms paired at each speed. The maximum
                // can be strictly inside the interval at zero initial
                // ground speed. Do not lose that point by testing ends only.
                double peak=Math.Min(b,Math.Max(a,-supportMps));
                return new MovingSupportWork{Low=low,High=high,LowSupplyJ=left,HighSupplyJ=right,
                    MinDeltaJ=Finite(Math.Min(left-low.EnergyJ,right-high.EnergyJ)).Value,
                    MaxDeltaJ=Finite(-supportMps*peak-.5*peak*peak).Value,PeakSpeed=peak};
            }
        }
        // A separate limiting case. No external impulse on the pair
        // during contact. A freely translating support shares the final
        // normal velocity. Every energy is per kg of bird, even SupportJ.
        internal struct FreeCapture {
            internal double FinalMps,SupportFinalMps,BodyJ,SupportJ,ImpulsePerKg;
            // A half-sine normal load with the same integral as the
            // collision impulse. Duration is supplied, never inferred.
            internal double PeakLoad(double duration){
                Validate(duration,"duration");
                if(duration==0)throw new ArgumentOutOfRangeException("duration");
                return Finite((ImpulsePerKg/duration)*(Math.PI/2)).Value;
            }
            // Average over the full sample, including the unloaded tail.
            // Use the product identity to avoid subtracting close cosines.
            internal double MeanLoad(double duration,double start,double end){
                double peak=PeakLoad(duration);
                Validate(start,"start");Validate(end,"end");
                if(end<=start)throw new ArgumentOutOfRangeException("end");
                if(start>=duration)return 0;
                double width=Math.Min(duration,end)-start;
                double half=(Math.PI/2)*(width/duration);
                double middle=Math.PI*(start/duration)+half;
                return peak*Math.Sin(middle)*(half==0?1:Math.Sin(half)/half)*(width/(end-start));
            }
            // A sample may begin before contact. Negative times carry
            // zero load but still contribute to the averaging interval.
            internal double SampleLoad(double duration,double start,double end){
                Validate(start,"start",true);Validate(end,"end",true);
                if(end<=start)throw new ArgumentOutOfRangeException("end");
                if(start>=0)return MeanLoad(duration,start,end);
                if(end<=0){PeakLoad(duration);return 0;}
                // Form the fraction without overflowing end - start.
                double fraction=end>=-start?1/(1-start/end):(end/-start)/(1+end/-start);
                return MeanLoad(duration,0,end)*fraction;
            }
            internal ClosingWork Dissipation;
            internal static FreeCapture At(double w,double u,double massRatio,double heatFraction,double latentJPerMg){
                return Impact(w,u,massRatio,0,heatFraction,latentJPerMg);
            }
            // Restitution applies only to the initial normal impulse.
            // Neither coincident velocities nor rebound establish grip.
            internal static FreeCapture Impact(double w,double u,double massRatio,double restitution,
                                               double heatFraction,double latentJPerMg){
                Validate(w,"w");Validate(u,"u",true);ValidateImpact(massRatio,restitution);
                double recoil=(1+restitution)*(w/(1+massRatio));
                double impulse=(1+restitution)*(w*(massRatio/(1+massRatio)));
                // Impulse times mean velocity avoids subtracting two
                // nearly equal kinetic energies for a very heavy support.
                return new FreeCapture{ImpulsePerKg=impulse,
                    FinalMps=Finite(u+(recoil-restitution*w)).Value,
                    SupportFinalMps=Finite(u+recoil).Value,
                    BodyJ=Finite(-impulse*(u+.5*(1-restitution)*w+.5*recoil)).Value,
                    SupportJ=Finite(impulse*(u+.5*recoil)).Value,
                    Dissipation=ClosingWork.Partition(Finite(.5*(1-restitution)*impulse*w).Value,heatFraction,latentJPerMg)};
            }
            static void ValidateImpact(double massRatio,double restitution){
                Validate(massRatio,"massRatio");Validate(restitution,"restitution");
                if(massRatio==0)throw new ArgumentOutOfRangeException("massRatio");
                if(restitution>1)throw new ArgumentOutOfRangeException("restitution");
            }
            internal static double PeakSpeed(double u,double massRatio){
                return ImpactPeak(u,massRatio,0);
            }
            internal static double ImpactPeak(double u,double massRatio,double restitution){
                Validate(u,"u",true);ValidateImpact(massRatio,restitution);
                double curvature=(1-restitution)+(1+restitution)/(1+massRatio);
                return Finite(Math.Max(0,-u/curvature)).Value;
            }
        }
        // An isolated compression and rebound with different linear
        // stiffness on loading and unloading. The two quarter waves meet
        // at zero relative speed. Nothing here changes the flight solver.
        internal sealed class YieldingContact {
            internal readonly FreeCapture Impact;
            internal readonly double Compression,Duration,Peak,Centroid;
            internal readonly double MaxDeflection,Residual;
            readonly double approach,bounce,bodyShare,railShare,drift;
            internal YieldingContact(double speed,double support,double ratio,double restitution,
                double compression,double heatFraction,double latent){
                Validate(compression,"compression");
                if(compression==0)throw new ArgumentOutOfRangeException("compression");
                Impact=FreeCapture.Impact(speed,support,ratio,restitution,heatFraction,latent);
                approach=speed;bounce=restitution;
                bodyShare=ratio/(1+ratio);railShare=1/(1+ratio);
                drift=Finite(support+speed*railShare).Value;
                Compression=compression;
                Duration=Finite(compression+restitution*compression).Value;
                if(restitution>0&&Duration==compression)throw new ArgumentOutOfRangeException("compression");
                Peak=Impact.PeakLoad(Duration);
                double inverseFrequency=compression*(2/Math.PI);
                MaxDeflection=Finite(speed*inverseFrequency).Value;
                // Unloading stiffness is higher by 1/e^2. The force falls
                // to zero after only e^2 of the compression has unwound.
                Residual=MaxDeflection*(1-restitution)*(1+restitution);
                Centroid=restitution*compression+(1-restitution)*inverseFrequency;
            }
            internal struct Sample {
                internal double BodyM,SupportM,BodyMps,SupportMps;
                internal double DeflectionM,ClearanceM,ForcePerKg;
                internal bool LoadingEnded;
            }
            // Normal displacements of the two masses from first touch.
            // Their difference includes deformation. After unloading the
            // residual set is held fixed and the masses coast freely.
            internal Sample At(double seconds){
                Validate(seconds,"seconds");
                double relative,closure;
                var point=new Sample();
                if(seconds>=Duration){
                    point.LoadingEnded=true;
                    point.DeflectionM=Residual;
                    relative=-bounce*approach;
                    point.ClearanceM=Finite(-relative*(seconds-Duration)).Value;
                    closure=Residual-point.ClearanceM;
                }else if(seconds<Compression){
                    double angle=(Math.PI/2)*(seconds/Compression);
                    double rise=Math.Sin(angle);
                    point.ForcePerKg=Peak*rise;
                    closure=point.DeflectionM=MaxDeflection*rise;
                    relative=approach*Math.Cos(angle);
                }else{
                    double angle=(Math.PI/2)*((seconds-Compression)/(Duration-Compression));
                    double fall=Math.Cos(angle);
                    point.ForcePerKg=Peak*fall;
                    closure=point.DeflectionM=Residual+(MaxDeflection-Residual)*fall;
                    relative=-bounce*approach*Math.Sin(angle);
                }
                double centre=Finite(drift*seconds).Value;
                point.BodyM=Finite(centre+bodyShare*closure).Value;
                point.SupportM=Finite(centre-railShare*closure).Value;
                point.BodyMps=Finite(drift+bodyShare*relative).Value;
                point.SupportMps=Finite(drift-railShare*relative).Value;
                return point;
            }
            // A possible work split for this hysteresis curve. Use the
            // unloading stiffness as the elastic stiffness throughout.
            // During loading a fraction 1-e^2 of each displacement is
            // permanent. During unloading that permanent part stays fixed.
            // All energies are per kg of bird, in the centre of mass frame.
            internal struct Energy {
                internal double RelativeJ,ElasticJ,ReturnedJ;
                internal ClosingWork Loss;
            }
            internal Energy EnergyAt(double seconds){
                Validate(seconds,"seconds");
                double initial=Finite((.5*approach)*(bodyShare*approach)).Value;
                double recoverable=initial*bounce*bounce;
                var loss=Impact.Dissipation;
                if(seconds>=Duration)
                    return new Energy{RelativeJ=recoverable,ReturnedJ=recoverable,Loss=loss};
                if(seconds<Compression){
                    double angle=(Math.PI/2)*(seconds/Compression);
                    double rise=Math.Sin(angle),remaining=Math.Cos(angle);
                    double fraction=rise*rise;
                    loss.EnergyJ*=fraction;loss.HeatJ*=fraction;
                    loss.OtherJ*=fraction;loss.CoolingEquivalentMg*=fraction;
                    return new Energy{RelativeJ=initial*remaining*remaining,
                        ElasticJ=recoverable*fraction,Loss=loss};
                }
                // Restitution zero has no unloading interval. Evaluate both
                // components directly to preserve small amounts at either end.
                double phase=(Math.PI/2)*((seconds-Compression)/(Duration-Compression));
                double speed=Math.Sin(phase),stored=Math.Cos(phase);
                double returned=recoverable*speed*speed;
                return new Energy{RelativeJ=returned,ElasticJ=recoverable*stored*stored,
                    ReturnedJ=returned,Loss=loss};
            }
            // Average a quarter sine over the loaded part of a bin. Use
            // distance from the zero-force end for either direction.
            static double Quarter(double distance,double width,double phase){
                double half=(Math.PI/4)*(width/phase);
                double mid=(Math.PI/2)*(distance/phase)+half;
                return Math.Sin(mid)*(half==0?1:Math.Sin(half)/half);
            }
            // The sensor clock is independent of first touch. Include
            // the unloaded part of the bin in its duration on both sides.
            internal double SampleLoad(double start,double end){
                Validate(start,"start",true);Validate(end,"end",true);
                if(end<=start)throw new ArgumentOutOfRangeException("end");
                if(start>=0)return MeanLoad(start,end);
                if(end<=0)return 0;
                double ratio=end>=-start?1/(1-start/end):(end/-start)/(1+end/-start);
                return ratio*MeanLoad(0,end);
            }
            internal double MeanLoad(double start,double end){
                Validate(start,"start");Validate(end,"end");
                if(end<=start)throw new ArgumentOutOfRangeException("end");
                if(start>=Duration)return 0;
                double last=Math.Min(end,Duration),mean=0;
                if(start<Compression){
                    double width=Math.Min(last,Compression)-start;
                    mean=Quarter(start,width,Compression)*(width/(end-start));
                }
                // Restitution zero is the compression-only limit.
                if(last>Compression){
                    double width=last-Math.Max(start,Compression);
                    mean+=Quarter(Duration-last,width,Duration-Compression)*(width/(end-start));
                }
                return Peak*Math.Min(1,mean);
            }
        }
        // Reconcile one forecast against the ring while its entire
        // interval is still available. Charge arrivals at arrival time.
        // Count spikes crossing the two edges separately from new spikes.
        internal struct FootDemand {
            internal int Emitted,Arrived,Relayed,CarriedIn,InTransit;
            internal double Cost(double emission,double arrival,double relay){
                return SensoryCost(new PlantarAfferents.ReleaseWindow{Emitted=Emitted,Arrivals=Arrived,
                    RelayPulses=Relayed},false,emission,arrival,0,relay).Value;
            }
        }
        // Conditional minimum inside the forecast. Only arrivals and
        // relay pulses are fixed. Emissions during this interval depend
        // on the next pressure input. Never add this to RemainingDemand.
        internal static FootDemand CommittedDemand(PlantarAfferents.RelayPrefix prefix){
            return new FootDemand{Arrived=prefix.Arrivals,CarriedIn=prefix.Arrivals,Relayed=prefix.Pulses};
        }
        // Three entries only: the next emissions, their arrivals after
        // the delay, and relay pulses on that arrival tick. Intermediate
        // emissions and the earlier committed work are separate.
        internal static FootDemand FourthDemand(PlantarAfferents.FourthRange range,bool upper){
            int count=upper?range.MaxArrivals:range.MinArrivals;
            return new FootDemand{Emitted=count,Arrived=count,
                Relayed=upper?range.MaxPulses:range.MinPulses};
        }
        internal struct ChangeDemand {
            internal FootDemand Left,Right;
            internal long EndMs;
            internal static ChangeDemand? AtCompletion(PlantarAfferents pads){
                long start=pads.ElapsedMs-ToeSequence.HorizonMs;
                var left=ForecastDemand(pads,pads.Generation,start,0);
                var right=ForecastDemand(pads,pads.Generation,start,1);
                if(!left.HasValue||!right.HasValue)return null;
                return new ChangeDemand{Left=left.Value,Right=right.Value,EndMs=pads.ElapsedMs};
            }
        }
        // Relative work in one forecast window. This uses the panel's
        // illustrative prices (1 per emission, 2 per arrival, .5 per relay).
        // No debit to a reserve and no change to the observed signal stream.
        internal sealed class DemandMemory {
            internal struct FootEstimate {
                internal int Incoming;
                internal double Baseline,EmissionOnly,Expected;
                internal double WithIncoming {get{return EmissionOnly+2*Incoming;}}
            }
            internal struct Estimate {
                internal long Generation,Start;
                internal int Mask;
                internal bool Known;
                internal FootEstimate Left,Right;
                internal long EarlierErrors;
                internal double? Allowance;
                internal double Shortfall(ChangeDemand bill){
                    return Math.Max(0,Math.Max(bill.Left.Cost(1,2,.5)-Left.Expected,
                        bill.Right.Cost(1,2,.5)-Right.Expected));
                }
            }
            // One observation per completed pair. Keep the larger positive
            // error so an overestimate on one side cannot cancel the other.
            // Half-unit bins match the smallest charge in this model.
            struct Errors {
                internal long Count;
                System.Collections.Generic.SortedDictionary<int,long> bins;
                internal void Add(double excess){
                    if(bins==null)bins=new System.Collections.Generic.SortedDictionary<int,long>();
                    int key=(int)Math.Ceiling(2*excess);
                    long n;bins.TryGetValue(key,out n);bins[key]=n+1;Count++;
                }
                internal double? Allowance {
                    get{
                        // One-based ceil(4*(Count+1)/5). A descriptive
                        // rank on prior errors, without a coverage claim.
                        if(Count<4)return null;
                        long need=Count-(Count-4)/5;
                        foreach(var entry in bins){
                            need-=entry.Value;
                            if(need<=0)return entry.Key*.5;
                        }
                        return null;
                    }
                }
            }
            readonly Errors[] errors=new Errors[16];
            struct Context {
                internal long Count;
                double mean,residual;
                internal FootEstimate Predict(PlantarAfferents pads,int foot,double emitted){
                    int incoming=pads.DueFromQueue(foot,ToeSequence.HorizonMs).Value;
                    return new FootEstimate{Incoming=incoming,Baseline=mean,EmissionOnly=3*emitted,
                        Expected=2*incoming+Math.Max(0,3*emitted+residual)};
                }
                internal void Learn(FootDemand bill){
                    Count++;
                    mean+=(bill.Cost(1,2,.5)-mean)/Count;
                    // Arrivals = carried in + new emissions - still in transit.
                    // Estimate the two terms not known at the opening.
                    residual+=(.5*bill.Relayed-2*bill.InTransit-residual)/Count;
                }
            }
            readonly Context[] history=new Context[32];
            internal Estimate? Pending {get;private set;}
            internal Estimate? Last {get;private set;}
            internal void Interrupt(){Pending=Last=null;}
            internal void Open(PlantarAfferents pads,ToeSequence.ChangeForecast.Estimate forecast){
                if(pads.ElapsedMs<PlantarAfferents.DelayMs)return;
                int key=2*forecast.Mask;var counts=forecast.Combined;
                Pending=new Estimate{Generation=pads.Generation,Start=pads.ElapsedMs,Mask=forecast.Mask,
                    Known=forecast.Known&&history[key].Count>0,
                    EarlierErrors=errors[forecast.Mask].Count,Allowance=errors[forecast.Mask].Allowance,
                    Left=history[key].Predict(pads,0,counts.Left),
                    Right=history[key+1].Predict(pads,1,counts.Right)};
            }
            internal void Complete(PlantarAfferents pads,ChangeDemand? measured){
                var frozen=Pending;Pending=Last=null;
                if(!frozen.HasValue||!measured.HasValue)return;
                var p=frozen.Value;var bill=measured.Value;
                if(p.Generation!=pads.Generation||bill.EndMs-p.Start!=ToeSequence.HorizonMs||
                    p.Left.Incoming!=bill.Left.CarriedIn||p.Right.Incoming!=bill.Right.CarriedIn)return;
                Last=p;
                if(p.Known)errors[p.Mask].Add(p.Shortfall(bill));
                history[2*p.Mask].Learn(bill.Left);
                history[2*p.Mask+1].Learn(bill.Right);
            }
        }
        internal static FootDemand? ForecastDemand(PlantarAfferents pads,long generation,long opening,int foot){
            return RemainingDemand(pads,generation,opening,foot,0);
        }
        // Keep the original deadline. A packet containing the opening
        // may also have delivered part of the predicted sensory work.
        internal static FootDemand? RemainingDemand(PlantarAfferents pads,long generation,long opening,
                                                    int foot,int deliveredMs){
            return WindowDemand(pads,generation,opening,foot,deliveredMs,ToeSequence.HorizonMs);
        }
        static FootDemand? WindowDemand(PlantarAfferents pads,long generation,long opening,
                                          int foot,int deliveredMs,int horizon){
            if(deliveredMs<0||deliveredMs>horizon)
                throw new ArgumentOutOfRangeException("deliveredMs");
            if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
            if(pads==null||generation!=pads.Generation||opening<0||
                opening<pads.ElapsedMs-PlantarAfferents.WindowMs||
                opening>pads.ElapsedMs-horizon)return null;
            var bill=new FootDemand();
            for(int i=deliveredMs+1;i<=horizon;i++){
                for(int c=0;c<3;c++){
                    var w=pads.RawFoot(opening+i,foot,c);
                    bill.Emitted+=w.Emitted;bill.Arrived+=w.Arrivals;bill.Relayed+=w.RelayPulses;
                    if(i-deliveredMs<=PlantarAfferents.DelayMs)bill.CarriedIn+=w.Arrivals;
                    if(i>horizon-PlantarAfferents.DelayMs)bill.InTransit+=w.Emitted;
                }
            }
            return bill;
        }
        // A different question from the rolling forecast below. Keep the
        // deadline fixed to the first rising pulse even on delayed delivery.
        // Store only totals by age, never a list of individual landings.
        internal sealed class BurstTiming {
            const int Span=BurstMemory.SpanMs,LastEmission=Span-PlantarAfferents.DelayMs;
            internal struct Estimate {
                internal long Generation,Onset,Start,Examples;
                internal bool Loaded;
                internal int Incoming;
                internal double Uniform,Timed,Actual;
                internal int? PressureLag;
                internal long Matching;
                internal double ByLag,LagShare,Calibrated;
                internal PressureCorrection? Pressure;
                internal int FixedRelays;
                internal double ExpectedRelays,WithRelays;
                internal double FixedCost {get{return 2*Incoming+.5*FixedRelays;}}
                internal int MinSent,MaxSent,MinFourth,MaxFourth;
                internal double ExpectedSent,ExpectedFourth,WithBounds;
                internal double MinimumOnly {get{return Math.Max(MinimumCost,WithRelays);}}
                internal int BoundContext;
                internal long BoundSamples;
                internal double BoundShare,AdaptiveCost;
                internal int ReleaseContext,SentIfReleased,ArrivedIfReleased,RelayedIfReleased;
                internal double IfReleased,ReleaseShare,WithRelease;
                internal long ReleaseSamples;
                // Even if the arrival falls outside the window, the
                // emission itself is still charged inside it.
                internal bool IncludesFourth {get{return Age<LastEmission;}}
                internal double FirstPrice {get{return IncludesFourth?3:1;}}
                internal double MinimumCost {get{return FixedCost+FirstPrice*MinSent+.5*MinFourth;}}
                internal int Age {get{return (int)(Start-Onset);}}
            }
            sealed class Profile {
                readonly long[] emissions=new long[Span],relays=new long[Span];
                long count;
                internal double Sent(int age){return emissions[age];}
                internal double Fourth(int age){return age<LastEmission?relays[age+PlantarAfferents.DelayMs]:0;}
                internal double EarlyRelays(int age){
                    double total=0;
                    for(int i=age;i<Math.Min(Span,age+PlantarAfferents.DelayMs);i++)total+=relays[i];
                    return total;
                }
                internal double Forecast(ref Estimate p){
                    p.Examples=count;
                    if(count==0)return 0;
                    int age=p.Age;
                    double near=0,all=0,residual=0;
                    for(int i=0;i<Span;i++){
                        double cost=emissions[i]+.5*relays[i];
                        // Only the first 29 emission bins can contribute
                        // both an emission and an arrival by the deadline.
                        double delayed=i<LastEmission?2.0*emissions[i]:0;
                        all+=cost;near+=delayed;
                        if(i>=age)residual+=cost+delayed;
                    }
                    double fixedCost=2*p.Incoming;
                    p.Timed=fixedCost+residual/count;
                    // Same previous totals and cut-off, spread evenly
                    // across eligible emission and relay times.
                    p.Uniform=fixedCost+(all*(Span-age)/Span+
                        near*Math.Max(0,LastEmission-age)/LastEmission)/count;
                    return residual;
                }
                // One prior observation's weight from all other lags.
                // Exclude the matching history from that prior. The known
                // arrival charge is identical in every estimate.
                internal void Refine(ref Estimate p,double total){
                    var copy=p;
                    double match=Forecast(ref copy);
                    p.Matching=copy.Examples;
                    if(p.Matching==0||p.Examples==p.Matching)return;
                    double other=(total-match)/(p.Examples-p.Matching);
                    p.ByLag=2*p.Incoming+(match+other)/(p.Matching+1);
                }
                internal void Learn(PlantarAfferents pads,long onset,int foot){
                    for(int i=0;i<Span;i++)for(int c=0;c<3;c++){
                        var w=pads.RawFoot(onset+1+i,foot,c);
                        emissions[i]+=w.Emitted;relays[i]+=w.RelayPulses;
                    }
                    count++;
                }
            }
            // Freeze the pressure forecast, not the next observation. This
            // lets the cost and pressure targets mature on different clocks.
            internal struct PressureCorrection {
                internal long Examples;
                internal int Width;
                internal double Fraction,BiasOnly,WithPressure;
            }
            sealed class CostFit {
                long n;
                double weight,x,y,xx,xy;
                // Cost residual = remaining fraction of the window times
                // (intercept + slope * predicted fraction of loaded toes).
                // Compare with the same intercept alone on the same bursts.
                static double Remaining(Estimate p){return (double)(Span-p.Age)/Span;}
                internal PressureCorrection Predict(Estimate p,int width,double fraction){
                    double h=Remaining(p),floor=2*p.Incoming;
                    double bias=p.Calibrated+h*y;
                    return new PressureCorrection{Examples=n,Width=width,Fraction=fraction,
                        BiasOnly=Math.Max(floor,bias),
                        WithPressure=Math.Max(floor,bias+h*(fraction-x)*xy/(.25+xx))};
                }
                internal void Learn(Estimate p,PressureCorrection cue){
                    double h=Remaining(p),w=h*h;
                    double signal=cue.Fraction,residual=(p.Actual-p.Calibrated)/h;
                    double dx=signal-x,dy=residual-y;
                    n++;weight+=w;
                    x+=dx*w/weight;y+=dy*w/weight;
                    xx+=w*dx*(signal-x);xy+=w*dx*(residual-y);
                }
            }
            // One model per sample type and pressure status, per foot.
            // All fits store running moments only.
            readonly CostFit[,] costs=new CostFit[2,126];
            internal long PressureCompared {get;private set;}
            internal double BeforeMse {get;private set;}
            internal double BiasMse {get;private set;}
            internal double PressureMse {get;private set;}
            internal void LinkPressure(PlantarAfferents.PressureMemory.Estimate? forecast){
                if(!Pending.HasValue||!forecast.HasValue)return;
                var p=Pending.Value;var q=forecast.Value;
                if(q.Onset!=p.Onset||q.Start!=p.Start||q.Examples==0||p.Examples==0||
                   p.Pressure.HasValue)return;
                int group=p.Loaded?1:0;
                var fit=costs[group,q.Width]??(costs[group,q.Width]=new CostFit());
                p.Pressure=fit.Predict(p,q.Width,q.Timed);
                Pending=p;
            }
            void ScorePressure(Estimate p){
                if(!p.Pressure.HasValue)return;
                var cue=p.Pressure.Value;
                if(cue.Examples>0){
                    PressureCompared++;
                    double a=p.Actual-p.Calibrated,b=p.Actual-cue.BiasOnly,c=p.Actual-cue.WithPressure;
                    BeforeMse+=(a*a-BeforeMse)/PressureCompared;
                    BiasMse+=(b*b-BiasMse)/PressureCompared;
                    PressureMse+=(c*c-PressureMse)/PressureCompared;
                }
                costs[p.Loaded?1:0,cue.Width].Learn(p,cue);
            }
            readonly Profile[] groups={new Profile(),new Profile()};
            readonly Profile[] lagHistory=new Profile[2*Span];
            static int LagIndex(Estimate p){
                return (p.Loaded?Span:0)+p.PressureLag.Value;
            }
            // The comparison has its own state per foot and pressure
            // status. The arrival queue is common to both estimates.
            readonly ForecastCalibration[] calibration=new ForecastCalibration[2];
            internal double CalibratedMse {get;private set;}
            internal double EqualMse {get;private set;}
            internal double LagMse {get;private set;}
            internal long Matched {get;private set;}
            internal Estimate? Pending {get;private set;}
            internal Estimate? Last {get;private set;}
            internal long Completed {get;private set;}
            internal long Compared {get;private set;}
            internal double UniformMse {get;private set;}
            internal double TimedMse {get;private set;}
            internal double WithRelaysMse {get;private set;}
            internal double BoundedMse {get;private set;}
            // One calibration per foot, input format, pressure state at the
            // first rising relay pulse and presence of an unavoidable event.
            // Keep only error products and the number of informative outcomes.
            readonly ForecastCalibration[] blends=new ForecastCalibration[8];
            readonly long[] evidence=new long[8];
            internal double MinimumOnlyMse {get;private set;}
            internal double AdaptiveMse {get;private set;}
            // Distinguish point readings from bin means and use pressure
            // at delivery, which may have changed since the first pulse.
            readonly ForecastCalibration[] releaseFits=new ForecastCalibration[4];
            readonly long[] releaseEvidence=new long[4];
            internal double ReleasedMse {get;private set;}
            internal double HalfReleaseMse {get;private set;}
            internal double WithReleaseMse {get;private set;}
            internal void Interrupt(){Pending=Last=null;}
            // Use the very same pooling and lag weights for every term
            // removed from the historical prediction.
            static double Blend(Estimate p,double sum,double hits){
                if(p.Examples==0)return 0;
                double pooled=sum/p.Examples;
                if(p.Matching==0||p.Examples==p.Matching)return pooled;
                double other=(sum-hits)/(p.Examples-p.Matching);
                return pooled+p.LagShare*((hits+other)/(p.Matching+1)-pooled);
            }
            static double Limit(double estimate,int low,int high){
                return Math.Max(low,Math.Min(high,estimate));
            }
            internal void Open(PlantarAfferents pads,int foot,long onset,bool loaded,bool touching){
                var p=new Estimate{Generation=pads.Generation,Onset=onset,Start=pads.ElapsedMs,Loaded=loaded};
                var prefix=pads.Committed(foot,Math.Min(Span-p.Age,PlantarAfferents.DelayMs)).Value;
                p.Incoming=prefix.Arrivals;p.FixedRelays=prefix.Pulses;
                var group=groups[loaded?1:0];
                double total=group.Forecast(ref p);
                p.ByLag=p.Timed;
                p.PressureLag=pads.PressureLag(onset,foot);
                var local=p.PressureLag.HasValue?lagHistory[LagIndex(p)]:null;
                if(local!=null)local.Refine(ref p,total);
                var fit=calibration[loaded?1:0];
                p.LagShare=fit.Share;
                p.Calibrated=fit.Predict(p.Timed,p.ByLag);
                // Replace only the historical relay term that is already
                // determined by the queue and membranes at delivery. New
                // emissions in these same ticks are still unknown.
                p.ExpectedRelays=Blend(p,group.EarlyRelays(p.Age),local==null?0:local.EarlyRelays(p.Age));
                p.WithRelays=Math.Max(p.FixedCost,p.Calibrated+.5*(p.FixedRelays-p.ExpectedRelays));
                // The next input is unknown. Its two limits bound the first
                // emissions and the relay response when they arrive. Later
                // resets may diverge, so no later terms are constrained.
                var range=pads.FourthStep(foot).Value;
                p.MinSent=range.MinArrivals;p.MaxSent=range.MaxArrivals;
                p.ExpectedSent=Blend(p,group.Sent(p.Age),local==null?0:local.Sent(p.Age));
                if(p.IncludesFourth){
                    p.MinFourth=range.MinPulses;p.MaxFourth=range.MaxPulses;
                    p.ExpectedFourth=Blend(p,group.Fourth(p.Age),local==null?0:local.Fourth(p.Age));
                }
                double sent=Limit(p.ExpectedSent,p.MinSent,p.MaxSent);
                double fourth=Limit(p.ExpectedFourth,p.MinFourth,p.MaxFourth);
                p.WithBounds=Math.Max(p.MinimumCost,p.WithRelays+
                    p.FirstPrice*(sent-p.ExpectedSent)+.5*(fourth-p.ExpectedFourth));
                // Resolving one tick can overstate the *total* if it shifts
                // activity from later in the window. Both estimates retain
                // the known minimum. Freeze the weight before any feedback.
                p.BoundContext=(pads.MeanInput?4:0)+(loaded?1:0)+
                    (p.MinSent>0||p.MinFourth>0?2:0);
                p.BoundSamples=evidence[p.BoundContext];
                var blend=blends[p.BoundContext];
                p.BoundShare=blend.Share;
                p.AdaptiveCost=Math.Max(p.MinimumCost,blend.Predict(p.MinimumOnly,p.WithBounds));
                // No future sample is available. Model one possible continuation
                // on copies, including the axons already carrying signals.
                var tail=pads.IfUnloaded(foot,Span-p.Age).Value;
                p.SentIfReleased=tail.Emitted;p.ArrivedIfReleased=tail.Arrivals;
                p.RelayedIfReleased=tail.RelayPulses;
                p.IfReleased=SensoryCost(tail,false,1,2,0,.5).Value;
                p.ReleaseContext=(pads.MeanInput?2:0)+(touching?1:0);
                var release=releaseFits[p.ReleaseContext];
                p.ReleaseSamples=releaseEvidence[p.ReleaseContext];
                p.ReleaseShare=release.Share;
                p.WithRelease=Math.Max(p.MinimumCost,release.Predict(p.AdaptiveCost,p.IfReleased));
                Pending=p;
            }
            internal void Advance(PlantarAfferents pads,int foot){
                if(!Pending.HasValue||pads.ElapsedMs-Pending.Value.Onset!=Span)return;
                var p=Pending.Value;Pending=null;
                var bill=WindowDemand(pads,p.Generation,p.Onset,foot,p.Age,Span);
                if(!bill.HasValue||bill.Value.CarriedIn!=p.Incoming)return;
                p.Actual=bill.Value.Cost(1,2,.5);
                if(p.Examples>0){
                    double a=p.Actual-p.Uniform,b=p.Actual-p.Timed;
                    Compared++;
                    UniformMse+=(a*a-UniformMse)/Compared;
                    TimedMse+=(b*b-TimedMse)/Compared;
                    double c=p.Actual-p.ByLag;
                    LagMse+=(c*c-LagMse)/Compared;
                    if(p.Matching>0)Matched++;
                    double d=p.Actual-p.Calibrated,e=p.Actual-.5*(p.ByLag+p.Timed);
                    CalibratedMse+=(d*d-CalibratedMse)/Compared;
                    double error=p.Actual-p.WithRelays;
                    WithRelaysMse+=(error*error-WithRelaysMse)/Compared;
                    double bounded=p.Actual-p.WithBounds;
                    BoundedMse+=(bounded*bounded-BoundedMse)/Compared;
                    double baseline=p.Actual-p.MinimumOnly,adapted=p.Actual-p.AdaptiveCost;
                    MinimumOnlyMse+=(baseline*baseline-MinimumOnlyMse)/Compared;
                    AdaptiveMse+=(adapted*adapted-AdaptiveMse)/Compared;
                    double tail=p.Actual-p.IfReleased,half=.5*(adapted+tail),mixed=p.Actual-p.WithRelease;
                    ReleasedMse+=(tail*tail-ReleasedMse)/Compared;
                    HalfReleaseMse+=(half*half-HalfReleaseMse)/Compared;
                    WithReleaseMse+=(mixed*mixed-WithReleaseMse)/Compared;
                    if(releaseFits[p.ReleaseContext].Learn(p.AdaptiveCost,p.IfReleased,p.Actual,3))
                        releaseEvidence[p.ReleaseContext]++;
                    if(blends[p.BoundContext].Learn(p.MinimumOnly,p.WithBounds,p.Actual,3))
                        evidence[p.BoundContext]++;
                    EqualMse+=(e*e-EqualMse)/Compared;
                    // Scale by the modeled cost of one emission and its
                    // arrival. Never bill the prediction to the body.
                    calibration[p.Loaded?1:0].Learn(p.Timed,p.ByLag,p.Actual,3);
                }
                ScorePressure(p);
                Last=p;Completed++;
                if(p.PressureLag.HasValue){
                    int index=LagIndex(p);
                    if(lagHistory[index]==null)lagHistory[index]=new Profile();
                    lagHistory[index].Learn(pads,p.Onset,foot);
                }
                groups[p.Loaded?1:0].Learn(pads,p.Onset,foot);
            }
        }
        // A separate readout per foot. Learn the signal demand AFTER a
        // rising burst, counting the next 32 ms only once for this foot.
        // Price incoming pulses exactly before learning the remaining cost.
        // This estimate is never charged to a reserve or sent to a motor.
        internal sealed class BurstMemory {
            internal const int SpanMs=32;
            internal readonly BurstTiming Timing=new BurstTiming();
            internal struct Estimate {
                internal long Generation,Start,Onset,Examples;
                internal bool Loaded;
                internal int Incoming;
                internal double Baseline,Conditional,Actual;
            }
            struct Average {
                internal long Count;
                internal double Mean;
                internal void Add(double value){Mean+=(value-Mean)/++Count;}
            }
            Average pooled;
            readonly Average[] split=new Average[2];
            long lastRise,queued;
            bool loaded;
            internal Estimate? Pending {get;private set;}
            internal Estimate? Last {get;private set;}
            internal long Completed {get{return pooled.Count;}}
            internal long Compared {get;private set;}
            internal double BaselineMse {get;private set;}
            internal double ConditionalMse {get;private set;}
            internal void Interrupt(){
                lastRise=queued=0;
                Timing.Interrupt();
                Pending=Last=null;
            }
            void Close(PlantarAfferents pads,int foot){
                var p=Pending.Value;Pending=null;
                var bill=WindowDemand(pads,p.Generation,p.Start,foot,0,SpanMs);
                if(!bill.HasValue||bill.Value.CarriedIn!=p.Incoming)return;
                p.Actual=bill.Value.Cost(1,2,.5);
                if(p.Examples>0){
                    double a=p.Actual-p.Baseline,b=p.Actual-p.Conditional;
                    Compared++;
                    BaselineMse+=(a*a-BaselineMse)/Compared;
                    ConditionalMse+=(b*b-ConditionalMse)/Compared;
                }
                Last=p;
                double remainder=p.Actual-2*p.Incoming;
                pooled.Add(remainder);
                split[p.Loaded?1:0].Add(remainder);
            }
            internal void Tick(PlantarAfferents pads,int foot,int rising,int pressure,bool delivered){
                long now=pads.ElapsedMs;
                Timing.Advance(pads,foot);
                if(Pending.HasValue&&now-Pending.Value.Start==SpanMs)Close(pads,foot);
                if(rising!=0){
                    // Require a full preceding silent interval. Simultaneous
                    // digits count once. Test only the toes that fired.
                    if(now-lastRise>SpanMs){
                        queued=now;
                        loaded=(rising&pressure)!=0;
                    }
                    lastRise=now;
                }
                // A delivered sample may contain multiple pressure bins.
                // Never predict any interval already present in its packet.
                if(!delivered||queued==0)return;
                long onset=queued;queued=0;
                if(now-onset>=SpanMs)return;
                // Two onsets are at least 33 ticks apart. A delayed rolling
                // forecast can still be open when the fixed one has ended.
                Timing.Open(pads,foot,onset,loaded,pressure!=0);
                if(Pending.HasValue)return;
                var group=split[loaded?1:0];
                int incoming=pads.DueFromQueue(foot,SpanMs).Value;
                Pending=new Estimate{Generation=pads.Generation,Start=now,Onset=onset,
                    Loaded=loaded,Examples=group.Count,Incoming=incoming,
                    Baseline=2*incoming+pooled.Mean,Conditional=2*incoming+group.Mean};
            }
        }
        // A sensitivity analysis of respiratory water loss associated
        // with energy input above baseline. No estimate for a living bird.
        // The carried amount is a future flux, never a current water loss.
        internal sealed class RespiratoryLag {
            // Only the time of input to the respiratory response varies.
            // The metabolic bill and the timing of reserve use stay fixed.
            internal enum InputTiming { Opening, Uniform, Closing }
            readonly double perJ,fraction,survival,inputReleased,inputHeld;
            readonly InputTiming timing;
            internal RespiratoryLag(double mgPerJ,double tauMs):this(mgPerJ,tauMs,InputTiming.Opening){}
            internal RespiratoryLag(double mgPerJ,double tauMs,InputTiming timing){
                Validate(mgPerJ,"mgPerJ");Validate(tauMs,"tauMs");
                if(timing!=InputTiming.Opening&&timing!=InputTiming.Uniform&&timing!=InputTiming.Closing)
                    throw new ArgumentOutOfRangeException("timing");
                perJ=mgPerJ;this.timing=timing;
                double x=tauMs==0?double.PositiveInfinity:1/tauMs;
                fraction=x<1e-5?x*(1-x*(.5-x/6)):1-Math.Exp(-x);
                // Keep the historical opening-pulse calculation reproducible.
                survival=timing==InputTiming.Opening?1-fraction:Math.Exp(-x);
                if(tauMs==0||timing==InputTiming.Opening){
                    inputReleased=fraction;inputHeld=survival;return;
                }
                if(timing==InputTiming.Closing){inputHeld=1;return;}
                // Integrate exp(-age/tau) over new input spread evenly
                // through a millisecond. The opening stock ages a full ms.
                // Evaluate the small share directly at either extreme.
                if(x<.02){
                    inputReleased=x*(.5-x*(1.0/6-x*(1.0/24-x*(1.0/120-x*(1.0/720-x/5040)))));
                    inputHeld=1-inputReleased;
                }else{
                    inputHeld=tauMs*fraction;
                    inputReleased=1-inputHeld;
                }
            }
            // Additional loss from an already pending respiratory amount
            // if there is no further metabolic input above baseline. The
            // associated heat leaves only as that water evaporates.
            internal double ReleasedWithoutInput(double pending,int ticks){
                Validate(pending,"pending");
                if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
                if(ticks==0||pending==0)return 0;
                if(fraction==1)return pending;
                // Keep sub-ulp per-step fractions measurable over long spans.
                double f=fraction;
                double x=f<1e-5?ticks*f*(1+f*(.5+f/3)):-ticks*Math.Log(1-f);
                return pending*(x<1e-5?x*(1-x*(.5-x/6)):1-Math.Exp(-x));
            }
            internal double EventualExtraLoss(double pending,double input){
                Validate(input,"input");Validate(pending,"pending");
                return Finite(pending+perJ*input).Value;
            }
            // Repeat the same extra input for a block of whole ticks. A
            // block retains a fraction of the opening amount and adds the
            // part of its own inputs that has not yet evaporated. Doubling
            // the block lets a late query avoid stepping through every ms.
            internal void Repeat(int ticks,double input,ref double pending,ref double lost){
                RepeatFading(ticks,input,0,ref pending,ref lost);
            }
            // A recruited input can fade by exp(-rate) each tick.
            // Combine two adjacent blocks by scaling only the second
            // block's new inputs. The first block ages normally. No
            // division by a difference of two similar decay rates.
            internal void RepeatFading(int ticks,double input,double rate,ref double pending,ref double lost){
                if(!(rate>=0))throw new ArgumentOutOfRangeException("rate");
                if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
                Validate(pending,"pending");Validate(lost,"lost");Validate(input,"input");
                if(ticks==0)return;
                double f=fraction,s=survival;
                double amount=EventualExtraLoss(0,input);
                double added=inputHeld*amount,released=inputReleased*amount;
                int offset=0,block=1;
                while(true){
                    if((ticks&1)!=0){
                        double scale=offset==0||rate==0?1:Math.Exp(-offset*rate);
                        lost=Finite(lost+(f*pending+scale*released)).Value;
                        pending=Finite(s*pending+scale*added).Value;
                        offset+=block;
                    }
                    ticks>>=1;
                    if(ticks==0)return;
                    double scaleNext=rate==0?1:Math.Exp(-block*rate);
                    released=(1+scaleNext)*released+f*added;
                    added=scaleNext*added+s*added;
                    block*=2;
                    // Track the smaller fraction directly. Subtraction
                    // would erase slow loss or the last residual amount.
                    if(f<.5){f*=2-f;s=1-f;}
                    else{s*=s;f=1-s;}
                }
            }
            internal BodyFlux Step(BodyFlux f,double input,ref double pending){
                if(f.EvaporationMgPerSec.HasValue)
                    throw new ArgumentException("Separate respiratory and skin baselines required");
                Validate(f.RespiratoryMgPerSec,"RespiratoryMgPerSec");
                double available=EventualExtraLoss(pending,input);
                double released=timing==InputTiming.Opening?available*fraction:
                    pending*fraction+inputReleased*(perJ*input);
                f.RespiratoryMgPerSec=Finite(f.RespiratoryMgPerSec+released/PlantarAfferents.Step);
                pending=timing==InputTiming.Opening?available-released:
                    Finite(survival*pending+inputHeld*(perJ*input)).Value;
                return f;
            }
        }
        // Additional exchanges above baseline through full replenishment
        // and evaporation. Only the opening debt has already released
        // heat. Any future draw must first pass the local inventory test.
        internal struct OutstandingCost {
            internal double InputJ,ProducedMg,EvaporatedMg,HeatJ,WaterMg;
            internal static OutstandingCost? From(double debt,double pending,SensoryReserve supply,
                RespiratoryLag respiratory,double energy,double water,double latent,double futureDraw=0){
                Validate(debt,"debt");Validate(pending,"pending");
                Validate(futureDraw,"futureDraw");
                Validate(energy,"energy");Validate(water,"water");Validate(latent,"latent");
                if(energy==0||latent==0)throw new ArgumentOutOfRangeException();
                if(supply==null)throw new ArgumentNullException("supply");
                if((debt>0||futureDraw>0)&&supply.RechargeW==0)return null;
                if(respiratory==null&&pending>0)return null;
                double input=Finite((debt+futureDraw)/supply.Efficiency).Value;
                double made=Finite(input/energy*water).Value;
                double lost=respiratory==null?0:respiratory.EventualExtraLoss(pending,input);
                return new OutstandingCost{InputJ=input,ProducedMg=made,EvaporatedMg=lost,
                    HeatJ=Finite((input-debt)-latent*lost).Value,WaterMg=Finite(made-lost).Value};
            }
        }
        internal sealed class FootBalance {
            internal readonly SignalTotals Signals;
            internal readonly HeatWaterBalance Body;
            internal readonly double PendingBreathMg;
            internal readonly bool HasRespiratoryResponse;
            internal readonly bool HasPowerResponse;
            internal readonly int? QuietRefillMs;
            internal readonly RefillPower.Replay.QuietExchange AfterDraws;
            internal readonly double LeftMinimumJ,RightMinimumJ,LeftDebtJ,RightDebtJ;
            internal readonly double Share;
            // Milliseconds on the current uninterrupted sensory timeline.
            // A new draw invalidates any earlier return to full reserves.
            internal readonly long? LastDrawMs,FullAgainMs;
            // Trapezoidal integral of the millisecond endpoint deficits
            // (joule seconds per kg). A state measure, never an extra draw.
            internal readonly double LeftDebtAreaJs,RightDebtAreaJs;
            internal FootBalance(HeatWaterBalance body,double[] minimum,double[] debt,double share,
                long? lastDraw=null,long? fullAgain=null,double leftArea=0,double rightArea=0,
                SignalTotals signals=default(SignalTotals),double pendingBreath=0,bool response=false,
                bool powerResponse=false,RefillPower.Replay.QuietExchange afterDraws=null){
                AfterDraws=afterDraws;
                HasPowerResponse=powerResponse;QuietRefillMs=afterDraws==null?null:afterDraws.FullMs;
                PendingBreathMg=pendingBreath;HasRespiratoryResponse=response;
                Signals=signals;
                LeftDebtAreaJs=leftArea;RightDebtAreaJs=rightArea;
                LastDrawMs=lastDraw;FullAgainMs=fullAgain;
                Share=share;
                Body=body;LeftMinimumJ=minimum[0];RightMinimumJ=minimum[1];
                LeftDebtJ=debt[0];RightDebtJ=debt[1];
            }
        }
        // A hypothetical quiet continuation after a measured window.
        // Query each time from the original end, never from another query.
        internal sealed class Recovery {
            readonly HeatWaterBalance start;
            readonly double first,second,rate,efficiency,share;
            internal double? FullAfter {
                get{
                    double debt=Math.Max(first,second);
                    if(debt==0)return 0;
                    if(rate==0)return null;
                    if(share==0)return Finite(debt/rate);
                    return Finite((Math.Min(first,second)+Math.Abs(first-second)/(1+share))/rate);
                }
            }
            internal Recovery(HeatWaterBalance shared,SensoryReserve supply,FootBalance split=null){
                if(shared==null||supply==null)throw new ArgumentNullException();
                if(split!=null?split.Body!=shared:!shared.MinimumReserveJ.HasValue)
                    throw new ArgumentException("Reserve history required");
                if(split!=null&&split.HasRespiratoryResponse)
                    throw new ArgumentException("Continue the paired sensory timeline for variable respiration");
                if(split!=null&&split.HasPowerResponse)
                    throw new ArgumentException("Constant power cannot continue activity-dependent supply");
                start=shared;share=split==null?0:split.Share;
                first=split==null?shared.UnreplenishedJ:split.LeftDebtJ;
                second=split==null?0:split.RightDebtJ;
                efficiency=supply.Efficiency;
                double fraction=split==null?1:.5;
                if(Math.Max(first,second)>fraction*supply.CapacityJ)throw new ArgumentException("Capacity");
                rate=fraction*supply.RechargeW*efficiency;
            }
            internal HeatWaterBalance At(double seconds,BodyFlux other,double baseline,double oxygenEnergy,double oxygenWater){
                Validate(seconds,"seconds");Validate(baseline,"baseline");
                Validate(oxygenEnergy,"oxygenEnergy");Validate(oxygenWater,"oxygenWater");
                if(oxygenEnergy==0)throw new ArgumentOutOfRangeException("oxygenEnergy");
                double at=0;
                var current=start;
                // Break exactly when each active store fills. Averaging the
                // same input over the whole interval would change heat area.
                double a=rate==0?seconds:Math.Min(seconds,Math.Min(first,second)/rate);
                double b=Math.Min(seconds,FullAfter??seconds);
                foreach(double until in new[]{a,b,seconds}){
                    double dt=until-at;
                    if(dt<=0||current.Seconds+dt<=current.Seconds)continue;
                    double debt=Math.Max(0,first-rate*until)+Math.Max(0,second-rate*until);
                    if(share>0&&until>a)debt=Math.Max(0,debt-share*rate*(until-a));
                    if(FullAfter.HasValue&&until>=FullAfter.Value)debt=0;
                    double input=(current.UnreplenishedJ-debt)/efficiency;
                    current=current.ConvertOxygen(dt,other,baseline+input/oxygenEnergy/dt,
                        oxygenEnergy,oxygenWater,debt);
                    at=until;
                }
                return current;
            }
        }
        // Storage stays local. A fraction of otherwise unused recharge
        // can serve the opposite side. Assess both opening debts before
        // either changes and apply whole-body fluxes exactly once.
        internal static FootBalance SplitRisingWindow(PlantarAfferents pads,double now,BodyFlux other,
            double baseline,double oxygenEnergy,double oxygenWater,double emit,double arrival,double relay,
            SensoryReserve total,double share=0,bool includeTonic=false){
            if(!(share>=0&&share<=1))throw new ArgumentOutOfRangeException("share");
            if(pads==null)throw new ArgumentNullException("pads");
            if(total==null)throw new ArgumentNullException("total");
            if(!pads.Ready(now))return null;
            return AdvanceFeet(pads,pads.ElapsedMs-PlantarAfferents.WindowMs,null,other,baseline,
                oxygenEnergy,oxygenWater,emit,arrival,relay,total,share,includeTonic);
        }
        // Event times are offsets from ThroughMs. Zero means no event.
        // CheckedMs bounds the calculation, not the last firing time.
        // Rising and Falling describe the sensor channel, not the sign
        // of a new contact force. Pressure can already be zero.
        internal struct QuietTransmission {
            internal long ThroughMs;
            internal int LastArrivalMs,LastRelayMs,AfterDelay,CheckedMs;
            internal int LastEmissionMs,Rising,Falling;
            internal long Sustained {get{return Additional.Emissions-Rising-Falling;}}
            internal SignalTotals Additional;
            // A subset of Additional, strictly later than the final
            // zero endpoint when both feet have explicit pressure ramps.
            internal SignalTotals AfterBoth;
            internal double DrawJ;
            internal OutstandingCost Remaining;
        }
        // A series starts at the first tick of a continuous observation.
        // Never infer a full store after a missed interval. An overrun
        // requires a new generation of the pressure stream.
        internal sealed class FootSeries {
            readonly PlantarAfferents pads;
            readonly BodyFlux other;
            readonly double baseline,energy,water,emit,arrival,relay,share;
            readonly FootTransmission path;
            readonly double releaseJ;
            readonly SensoryReserve total;
            long generation,through;
            FootBalance snapshot;
            readonly bool includeFalling,allChannels;
            // Optional recorded flux at the END of each millisecond in
            // this uninterrupted stream. The function must be repeatable.
            readonly Func<long,BodyFlux> intervalFlux;
            readonly RespiratoryLag respiratory;
            // Opt in to both extra tonic channels for the same two local
            // reserves. All channels see the same millisecond of recovery.
            internal FootSeries(PlantarAfferents pads,BodyFlux other,double baseline,double energy,double water,
                double emit,double arrival,double relay,SensoryReserve total,double share,bool includeFalling=false,
                Func<long,BodyFlux> intervalFlux=null,RespiratoryLag respiratory=null,bool allChannels=false,
                FootTransmission path=FootTransmission.Raw,double releaseJ=0){
                if(path!=FootTransmission.Raw&&path!=FootTransmission.FixedRecovery&&
                    path!=FootTransmission.ActivityRecovery)throw new ArgumentOutOfRangeException("path");
                Validate(releaseJ,"releaseJ");
                if(path==FootTransmission.Raw&&releaseJ!=0)throw new ArgumentException("Raw relay has no release weight");
                this.path=path;this.releaseJ=releaseJ;
                this.intervalFlux=intervalFlux;this.respiratory=respiratory;
                this.includeFalling=includeFalling||allChannels;this.allChannels=allChannels;
                if(pads==null||total==null)throw new ArgumentNullException();
                if(!(share>=0&&share<=1))throw new ArgumentOutOfRangeException("share");
                this.pads=pads;this.other=other;this.baseline=baseline;this.energy=energy;this.water=water;
                this.emit=emit;this.arrival=arrival;this.relay=relay;this.total=total;this.share=share;
            }
            internal FootBalance Read(double now){
                if(!pads.Current(now)||pads.ElapsedMs==0)return null;
                bool fresh=generation!=pads.Generation;
                long after=fresh?0:through;
                long last=pads.ElapsedMs;
                if(last-after>PlantarAfferents.WindowMs)return null;
                if(last==after)return snapshot;
                var next=AdvanceFeet(pads,after,fresh?null:snapshot,other,baseline,energy,water,
                    emit,arrival,relay,total,share,true,includeFalling,intervalFlux,respiratory,
                    allChannels:allChannels,path:path,releaseJ:releaseJ);
                if(next==null)return null;
                snapshot=next;generation=pads.Generation;through=last;
                return snapshot;
            }
            // A fixed future latent heat is an explicit assumption. This
            // control excludes even queued arrivals. For their cost use
            // ProjectQuiet with the tail enabled and account for it once.
            internal OutstandingCost? Outstanding(double now,double latent){
                var b=Read(now);
                if(b==null)return null;
                return OutstandingCost.From(b.Body.UnreplenishedJ,b.PendingBreathMg,total,
                    respiratory,energy,water,latent);
            }
            // Stop only new emissions at the last complete tick. Pressure
            // release would be a different input. Keep any pulses in flight,
            // synaptic charge and refractory periods on both sides.
            internal QuietTransmission? IfEmissionsStop(double now,double latent){
                return Settle(now,latent,false);
            }
            // Zero pressure from the next full millisecond. Unlike a ramp
            // this requires no unobserved endpoint of the preceding bin.
            internal QuietTransmission? IfUnloaded(double now,double latent){
                if(!pads.AtTickBoundary(now))return null;
                return Settle(now,latent,true);
            }
            // Compare a pair of finite declines without changing support.
            // A bin average cannot identify the opening pressure, and a
            // partial tick would mix measured and assumed inputs.
            internal QuietTransmission? IfPressureFalls(double now,double latent,
                PlantarAfferents.PressureFall left,PlantarAfferents.PressureFall right){
                return IfPressureFalls(now,latent,PlantarAfferents.PadRelease.Feet(left,right));
            }
            internal QuietTransmission? IfPressureFalls(double now,double latent,PlantarAfferents.PadRelease release){
                if(release==null||!pads.AtAnchor(now)||!pads.AtTickBoundary(now))return null;
                return Settle(now,latent,true,release);
            }
            // A finite horizon still has outstanding refill and evaporation.
            // Always start at the observed anchor, including on repeated reads.
            internal FootBalance ProjectPadRelease(double now,int ticks,PlantarAfferents.PadRelease release){
                if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
                if(release==null||!pads.AtAnchor(now)||!pads.AtTickBoundary(now))return null;
                var start=Read(now);
                if(start==null||ticks==0)return start;
                return AdvanceFeet(pads,through,start,other,baseline,energy,water,emit,arrival,relay,
                    total,share,true,includeFalling,intervalFlux,respiratory,checked(through+ticks),
                    new PlantarAfferents.FootTail(pads,path,release),allChannels,path,releaseJ);
            }
            QuietTransmission? Settle(double now,double latent,bool unloaded,PlantarAfferents.PadRelease release=null){
                var start=Read(now);
                if(start==null)return null;
                int end=release==null?0:release.EndMs;
                var tail=release!=null?new PlantarAfferents.FootTail(pads,path,release):
                    new PlantarAfferents.FootTail(pads,path:path,unloaded:unloaded);
                var report=new QuietTransmission{ThroughMs=through};
                var each=new SensoryReserve(total.CapacityJ*.5,total.RechargeW*.5,total.Efficiency);
                var debt=new[]{start.LeftDebtJ,start.RightDebtJ};
                const double dt=PlantarAfferents.Step;
                int limit=unloaded?end+PlantarAfferents.FootTail.UnloadedLimitMs:PlantarAfferents.FootTail.QuietLimitMs;
                int silentFrom=tail.NoMoreEmissions()?0:-1;
                for(int t=1;t<=limit;t++){
                    long tick=checked(through+t);
                    double fromLeft=each.Spare(dt,debt[0],share),fromRight=each.Spare(dt,debt[1],share);
                    for(int foot=0;foot<2;foot++){
                        var w=tail.Advance(tick,foot,true,includeFalling,allChannels);
                        var cost=SensoryCost(w,false,emit,arrival,releaseJ,relay);
                        double spent;
                        if(!cost.HasValue||!each.TrySpend(dt,cost.Value,ref debt[foot],out spent,
                            foot==0?fromRight:fromLeft))return null;
                        report.Additional.Add(w);
                        if(end>0&&t>end)report.AfterBoth.Add(w);
                        report.DrawJ+=cost.Value;
                        if(w.Emitted>0)report.LastEmissionMs=t;
                        if(w.Arrivals>0)report.LastArrivalMs=t;
                        if(w.RelayPulses>0)report.LastRelayMs=t;
                        if(t>PlantarAfferents.DelayMs)report.AfterDelay+=w.RelayPulses;
                    }
                    // Once the queue has drained, every drive decreases.
                    // A subthreshold voltage mixed with a subthreshold
                    // drive stays below threshold, also after a reset.
                    if(silentFrom<0){
                        if(tail.NoMoreEmissions())silentFrom=t;
                        continue;
                    }
                    if(t-silentFrom<PlantarAfferents.DelayMs||tail.LastHighDrive==tick)continue;
                    report.CheckedMs=t;
                    report.Rising=tail.RisingEmissions;
                    report.Falling=tail.FallingEmissions;
                    var remaining=OutstandingCost.From(start.Body.UnreplenishedJ,start.PendingBreathMg,
                        total,respiratory,energy,water,latent,report.DrawJ);
                    if(!remaining.HasValue)return null;
                    report.Remaining=remaining.Value;
                    return report;
                }
                return null;
            }
            // A mechanical release can generate new sensory signals. Its
            // start is a known sample, never the age of an arbitrary poll.
            internal FootBalance ProjectRelease(double now,int ticks,int releaseMs){
                return ContinuePressure(now,ticks,releaseMs,null);
            }
            // A measured zero is a valid endpoint. An absent sample gives
            // no projection. Never send these pressures back to the feet.
            internal FootBalance ProjectPressure(double now,int ticks,int changeMs,double[] target){
                if(target==null)return null;
                return ContinuePressure(now,ticks,changeMs,target);
            }
            FootBalance ContinuePressure(double now,int ticks,int changeMs,double[] target){
                if(ticks<0||changeMs<=0)throw new ArgumentOutOfRangeException();
                if(!pads.AtAnchor(now))return null;
                var start=Read(now);
                if(start==null||ticks==0)return start;
                return AdvanceFeet(pads,through,start,other,baseline,energy,water,emit,arrival,relay,
                    total,share,true,includeFalling,intervalFlux,respiratory,checked(through+ticks),
                    new PlantarAfferents.FootTail(pads,changeMs,target,path),allChannels,path,releaseJ);
            }
            // No new emissions. A zero-charge projection is available as
            // a control. Neither continuation updates the observed history.
            internal FootBalance ProjectQuiet(double now,int ticks,bool includeTail=true){
                if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
                var start=Read(now);
                if(start==null||ticks==0)return start;
                return AdvanceFeet(pads,through,start,other,baseline,energy,water,emit,arrival,relay,
                    total,share,true,includeFalling,intervalFlux,respiratory,checked(through+ticks),
                    includeTail?new PlantarAfferents.FootTail(pads,path:path):null,allChannels,path,releaseJ);
            }
        }
        // Offline comparison of one complete skin window, optionally with
        // the two joint populations. Start full once, use one shared clock
        // and one background flux. No nominal pressure is billed here.
        internal static FootBalance SkinWindow(PadOnset pads,double now,BodyFlux other,
            double baseline,double oxygenEnergy,double oxygenWater,double emit,double arrival,double relay,
            SensoryReserve total,RespiratoryLag respiratory=null,HockAfferents left=null,HockAfferents right=null,
            double releaseJ=0){
            return new SkinSeries(pads,other,baseline,oxygenEnergy,oxygenWater,emit,arrival,relay,
                total,respiratory,left,right,releaseJ).Read(now);
        }
        static FootBalance AdvanceFeet(PlantarAfferents pads,long after,FootBalance prior,BodyFlux other,
            double baseline,double oxygenEnergy,double oxygenWater,double emit,double arrival,double relay,
            SensoryReserve total,double share,bool includeTonic,bool includeFalling=false,
            Func<long,BodyFlux> intervalFlux=null,RespiratoryLag respiratory=null,long? quietUntil=null,
            PlantarAfferents.FootTail tail=null,bool allChannels=false,
            FootTransmission path=FootTransmission.Raw,double releaseJ=0){
            return AdvanceFootEvents(after,quietUntil??pads.ElapsedMs,prior,other,baseline,oxygenEnergy,
                oxygenWater,emit,arrival,relay,total,share,intervalFlux,respiratory,releaseJ,(i,foot)=>{
                    if(tail!=null)return tail.Advance(i,foot,includeTonic,includeFalling,allChannels);
                    var pulses=new PlantarAfferents.ReleaseWindow();
                    if(!quietUntil.HasValue){
                        int first=includeTonic||allChannels?0:1;
                        int last=allChannels?PlantarAfferents.Channels-1:includeFalling?2:1;
                        for(int c=first;c<=last;c++)pulses.Include(pads.FootTick(i,foot,c,path));
                    }
                    return pulses;
                });
        }
        static FootBalance AdvanceFootEvents(long after,long end,FootBalance prior,BodyFlux other,
            double baseline,double oxygenEnergy,double oxygenWater,double emit,double arrival,double relay,
            SensoryReserve total,double share,Func<long,BodyFlux> intervalFlux,RespiratoryLag respiratory,
            double releaseJ,Func<long,int,PlantarAfferents.ReleaseWindow> read,
            Func<long,int,double,double> releaseWork=null,RefillPower.Replay availablePower=null){
            if(prior!=null&&prior.HasPowerResponse||availablePower!=null&&(prior!=null||after!=0))
                throw new ArgumentException("Expected a complete power replay from rest");
            Validate(baseline,"baseline");
            if(!(oxygenEnergy>0))throw new ArgumentOutOfRangeException("oxygenEnergy");
            var each=new SensoryReserve(total.CapacityJ*.5,total.RechargeW*.5,total.Efficiency);
            var current=prior==null?new HeatWaterBalance():prior.Body;
            var debt=new double[2];var minimum=new double[2];
            if(prior!=null){
                debt[0]=prior.LeftDebtJ;debt[1]=prior.RightDebtJ;
                minimum[0]=prior.LeftMinimumJ;minimum[1]=prior.RightMinimumJ;
            }
            const double dt=PlantarAfferents.Step;
            double leftArea=prior==null?0:prior.LeftDebtAreaJs,rightArea=prior==null?0:prior.RightDebtAreaJs;
            var signals=prior==null?new SignalTotals():prior.Signals;
            double pendingBreath=prior==null?0:prior.PendingBreathMg;
            long? lastDraw=prior==null?null:prior.LastDrawMs;
            long? fullAgain=prior==null?null:prior.FullAgainMs;
            bool paired=availablePower!=null&&availablePower.Both;
            for(long i=after+1;i<=end;i++){
                double input=0;
                double previousLeft=debt[0],previousRight=debt[1];
                // Both offers use the same opening state, before either
                // side draws, replenishes or changes its local response.
                double fromLeft=paired?availablePower.Spare(0,debt[0],each.RechargeW*dt,each.Efficiency,share):
                    each.Spare(dt,debt[0],share);
                double fromRight=paired?availablePower.Spare(1,debt[1],each.RechargeW*dt,each.Efficiency,share):
                    each.Spare(dt,debt[1],share);
                for(int foot=0;foot<2;foot++){
                    // Combine simultaneous costs before checking inventory.
                    var pulses=read(i,foot);
                    var cost=SensoryCost(pulses,false,emit,arrival,releaseJ,relay,
                        releaseLoad:releaseWork==null?(double?)null:releaseWork(i,foot,pulses.Sum));
                    if(!cost.HasValue)return null;
                    signals.Add(pulses);
                    if(cost.Value>0){lastDraw=i;fullAgain=null;}
                    minimum[foot]=Math.Max(minimum[foot],debt[foot]+cost.Value);
                    double spent;
                    double unused=foot==0?fromRight:fromLeft;
                    double fraction=availablePower==null?1:availablePower.Offer(foot,cost.Value);
                    if(!each.TrySpend(dt,cost.Value,ref debt[foot],out spent,unused,fraction))return null;
                    input+=spent;
                }
                leftArea+=.5*dt*(previousLeft+debt[0]);
                rightArea+=.5*dt*(previousRight+debt[1]);
                if(lastDraw.HasValue&&!fullAgain.HasValue&&debt[0]==0&&debt[1]==0)fullAgain=i;
                // Resolve environmental exchange on the same clock as the
                // signals. Poll frequency must not move an earlier boundary.
                var flux=intervalFlux==null?other:intervalFlux(i);
                if(respiratory!=null)flux=respiratory.Step(flux,input,ref pendingBreath);
                current=current.ConvertOxygen(dt,flux,baseline+input/oxygenEnergy/dt,
                    oxygenEnergy,oxygenWater,debt[0]+debt[1]);
            }
            // A release charge following terminal recovery can draw power
            // after the last signal. The quiet formula assumes no new draw.
            // Mechanical heat in the measured interval is not a new
            // input. Use the specified background latent heat thereafter.
            var tail=availablePower==null||(releaseWork!=null&&signals.ReleaseWeight>0)?null:
                new RefillPower.Replay.QuietExchange(availablePower,debt[0],debt[1],share,total,
                    respiratory,pendingBreath,oxygenEnergy,oxygenWater,other.LatentJPerMg);
            return new FootBalance(current,minimum,debt,share,lastDraw,fullAgain,leftArea,rightArea,signals,
                pendingBreath,respiratory!=null,availablePower!=null,tail);
        }
        // Optional isolated comparison. Start full, spend only the opening
        // inventory and restore only an earlier deficit. The power limit is
        // on metabolic input above baseline, before conversion losses.
        internal sealed class SensoryReserve {
            internal readonly double CapacityJ,RechargeW,Efficiency;
            internal SensoryReserve(double capacityJ,double rechargeW,double efficiency=1){
                Validate(capacityJ,"capacityJ");Validate(rechargeW,"rechargeW");
                if(!(efficiency>0&&efficiency<=1))throw new ArgumentOutOfRangeException("efficiency");
                CapacityJ=capacityJ;RechargeW=rechargeW;Efficiency=efficiency;
            }
            internal double Spare(double seconds,double debt,double share){
                return share*Math.Max(0,RechargeW*seconds-debt/Efficiency);
            }
            internal bool TrySpend(double seconds,double joules,ref double debt,out double input,double extra=0,
                double available=1){
                if(!(available>=0&&available<=1))throw new ArgumentOutOfRangeException("available");
                input=0;
                if(joules>CapacityJ-debt)return false;
                // A local limit also applies to spare input from the other
                // foot. It can never make a current draw payable sooner.
                double budget=available*Finite(RechargeW*seconds+extra).Value;
                double restored=Math.Min(debt,budget*Efficiency);
                input=Math.Min(budget,restored/Efficiency);
                debt=(debt-restored)+joules;
                return true;
            }
        }
        internal readonly double UnreplenishedJ;
        // Minimum opening inventory for this observed prefix at the chosen
        // supply rate. The maximum is taken before the current tick refills.
        internal double? MinimumReserveJ {get;private set;}
        internal double? PeakDemandSeconds {get;private set;}
        // Instantaneous peaks and integrated budgets share the same cost.
        // Aggregate simultaneous events from the selected feet first.
        internal static double? SensoryCost(PlantarAfferents.ReleaseWindow? observed,bool activity,
            double emitJ,double arrivalJ,double releaseJ,double relayJ,double? arrivalLoad=null,double? releaseLoad=null){
            Validate(emitJ,"emitJ");Validate(arrivalJ,"arrivalJ");
            Validate(releaseJ,"releaseJ");Validate(relayJ,"relayJ");
            if(!observed.HasValue)return null;
            var w=observed.Value;
            double sum=activity?w.ActivitySum:w.Sum;
            int relay=activity?w.ActivityPulses:w.RelayPulses;
            Validate(sum,"release");
            if(w.Emitted<0||w.Arrivals<0||relay<0||sum>w.Arrivals)
                throw new ArgumentOutOfRangeException("observed");
            // Delayed work affects energy only. Validate actual release
            // against arrivals even when replenishment continues in silence.
            Validate(arrivalLoad,"arrivalLoad");
            Validate(releaseLoad,"releaseLoad");
            return Finite(emitJ*w.Emitted+arrivalJ*(arrivalLoad??w.Arrivals)+releaseJ*(releaseLoad??sum)+relayJ*relay).Value;
        }
        HeatWaterBalance AddSensory(double seconds,PlantarAfferents.ReleaseWindow? observed,
            bool activity,BodyFlux other,double baselineOxygenMlPerSec,double energyJPerMl,double waterMgPerMl,
            double emitJ,double arrivalJ,double releaseJ,double relayJ,SensoryReserve reserve=null,
            double? arrivalLoad=null){
            Validate(baselineOxygenMlPerSec,"baselineOxygenMlPerSec");
            Validate(energyJPerMl,"energyJPerMl");
            if(energyJPerMl==0)throw new ArgumentOutOfRangeException("energyJPerMl");
            Validate(waterMgPerMl,"waterMgPerMl");
            double? expense=SensoryCost(observed,activity,emitJ,arrivalJ,releaseJ,relayJ,arrivalLoad);
            if(!expense.HasValue)return null;
            double joules=expense.Value;
            double input=joules,debt=UnreplenishedJ;
            if(reserve!=null&&!reserve.TrySpend(seconds,joules,ref debt,out input))return null;
            double oxygen=Finite(baselineOxygenMlPerSec+input/energyJPerMl/seconds).Value;
            var next=ConvertOxygen(seconds,other,oxygen,energyJPerMl,waterMgPerMl,debt);
            if(reserve!=null){
                double need=UnreplenishedJ+joules;
                if(!MinimumReserveJ.HasValue||need>MinimumReserveJ.Value){
                    next.MinimumReserveJ=need;
                    next.PeakDemandSeconds=need>0?(double?)next.Seconds:null;
                }
            }
            return next;
        }

        // Select distinct simulated populations on the two feet. A repeated
        // selection cannot create a second copy of the same axon or relay.
        internal struct SensorySet {
            readonly int mask;
            SensorySet(int mask){this.mask=mask;}
            internal bool Empty {get{return mask==0;}}
            internal bool BothFeetOnly(int channel){
                return mask==new SensorySet().With(0,channel).With(1,channel).mask;
            }
            internal SensorySet With(int foot,int channel){
                if(foot<0||foot>=2)throw new ArgumentOutOfRangeException("foot");
                if(channel<0||channel>=PlantarAfferents.Channels)throw new ArgumentOutOfRangeException("channel");
                return new SensorySet(mask|(1<<(foot*PlantarAfferents.Channels+channel)));
            }
            internal PlantarAfferents.ReleaseWindow Tick(PlantarAfferents source,long tick){
                var all=new PlantarAfferents.ReleaseWindow();
                const int width=PlantarAfferents.Channels;
                // Always reduce in the same order. Keep the two alternative
                // recovery models apart until AddSensory selects one of them.
                for(int i=0;i<2*width;i++)if((mask&(1<<i))!=0)
                    all.Include(source.ReleaseTick(tick,i/width,i%width));
                return all;
            }
        }
        // Alternative numerical response to an arrival, with unit area.
        // These are future expenses, distinct from energy already used
        // and still owed to the reserve. Never bill a tail on an unknown tick.
        internal struct ArrivalTail {
            double next,later;
            internal double Due {get{return next+later;}}
            internal double Advance(int n){
                double current=next+.5*n;
                next=later+.25*n;later=.25*n;
                return current;
            }
        }
        // Offline replay, with one fixed set of costs and one baseline.
        // Process each observable millisecond once, in chronological order.
        // Polling frequency cannot change a contiguous segment's integrals.
        internal sealed class SensorySeries {
            readonly PlantarAfferents source;
            readonly SensorySet inputs;
            readonly SensoryReserve reserve;
            readonly bool spreadArrivals;
            ArrivalTail tail;
            long failedGeneration;
            long? failedTick;
            internal long? ShortfallMs {get{return failedGeneration==source.Generation?failedTick:null;}}
            readonly bool activity;
            readonly BodyFlux other;
            readonly double baseline,energy,water,emit,arrival,release,relay;
            HeatWaterBalance balance;
            long generation,end;
            internal long Segment {get;private set;}
            internal long StartMs {get;private set;}
            internal SensorySeries(PlantarAfferents source,int foot,int channel,bool activity,BodyFlux other,
                double baselineOxygenMlPerSec,double energyJPerMl,double waterMgPerMl,
                double emitJ,double arrivalJ,double releaseJ,double relayJ)
                :this(source,new SensorySet().With(foot,channel),activity,other,baselineOxygenMlPerSec,
                    energyJPerMl,waterMgPerMl,emitJ,arrivalJ,releaseJ,relayJ){}
            internal SensorySeries(PlantarAfferents source,SensorySet inputs,bool activity,BodyFlux other,
                double baselineOxygenMlPerSec,double energyJPerMl,double waterMgPerMl,
                double emitJ,double arrivalJ,double releaseJ,double relayJ,SensoryReserve reserve=null,
                bool spreadArrivals=false){
                this.spreadArrivals=spreadArrivals;
                if(source==null)throw new ArgumentNullException("source");
                this.reserve=reserve;
                if(inputs.Empty)throw new ArgumentException("Select at least one sensory population.","inputs");
                this.source=source;this.inputs=inputs;this.activity=activity;this.other=other;
                baseline=baselineOxygenMlPerSec;energy=energyJPerMl;water=waterMgPerMl;
                emit=emitJ;arrival=arrivalJ;release=releaseJ;relay=relayJ;
            }
            // Conditional projection from the last successful read. Assume
            // NO new emissions. A missing measurement never makes that claim.
            // Only emission and arrival costs are supported. We cannot infer
            // later synaptic weights or relay output from a release window.
            // Index 0 is the observed balance. A null suffix indicates that
            // the hypothetical reserve would no longer cover the cost.
            internal HeatWaterBalance[] AfterEmissions(double now,int ticks){
                if(ticks<0||ticks>PlantarAfferents.WindowMs)throw new ArgumentOutOfRangeException("ticks");
                return ProjectEmissions(now,new int[ticks]);
            }
            // Offline comparison with a specified continuation of the
            // selected populations. Index 0 of sent is the NEXT tick.
            // Carry both already emitted spikes and partially billed arrivals.
            // Never replace a measured interval or mutate the live series.
            internal HeatWaterBalance[] ProjectEmissions(double now,int[] sent){
                if(sent==null)throw new ArgumentNullException("sent");
                foreach(int n in sent)if(n<0)throw new ArgumentOutOfRangeException("sent");
                if(release!=0||relay!=0)return null;
                return Project(now,sent.Length,i=>{
                    int from=i-PlantarAfferents.DelayMs;
                    return new PlantarAfferents.ReleaseWindow{
                        Emitted=sent[i-1],
                        Arrivals=from<=0?inputs.Tick(source,end+from).Emitted:sent[from-1]
                    };
                });
            }
            // One emission mask per millisecond, one bit per pad. The
            // chosen release model contributes its own cost upon arrival.
            // A relay cost needs both the pad identities and the digit state.
            internal HeatWaterBalance[] ProjectTerminals(double now,int channel,int[] masks){
                if(masks==null)throw new ArgumentNullException("masks");
                if(!inputs.BothFeetOnly(channel))return null;
                var copy=new PlantarAfferents.TerminalCopy(source,channel);
                return Project(now,masks.Length,i=>copy.Advance(masks[i-1]));
            }
            // Report the very same events used for energy accounting. Times
            // are offsets from the read, with the next millisecond numbered 1.
            internal sealed class TerminalSummary {
                internal PlantarAfferents.ReleaseWindow Totals;
                internal PlantarAfferents.RelayTiming Relay;
                internal int? FirstRelayMs {get{return Relay.FirstMs;}}
                internal int? LastRelayMs {get{return Relay.LastMs;}}
                internal HeatWaterBalance End;
            }
            internal TerminalSummary SummarizeTerminals(double now,int channel,int[] masks){
                if(masks==null)throw new ArgumentNullException("masks");
                if(!inputs.BothFeetOnly(channel)||!CanProject(now))return null;
                var copy=new PlantarAfferents.TerminalCopy(source,channel);
                var summary=new TerminalSummary();
                summary.End=Continue(masks.Length,i=>copy.Advance(masks[i-1]),null,summary);
                // A failed reserve must not look like a short, cheap episode.
                return summary.End==null?null:summary;
            }
            bool CanProject(double now){
                return balance!=null&&generation==source.Generation&&source.Ready(now)&&
                    end==source.ElapsedMs&&!ShortfallMs.HasValue;
            }
            HeatWaterBalance[] Project(double now,int ticks,Func<int,PlantarAfferents.ReleaseWindow> read){
                if(!CanProject(now))return null;
                var result=new HeatWaterBalance[ticks+1];
                result[0]=balance;
                Continue(ticks,read,result,null);
                return result;
            }
            HeatWaterBalance Continue(int ticks,Func<int,PlantarAfferents.ReleaseWindow> read,
                HeatWaterBalance[] path,TerminalSummary summary){
                var pending=tail;
                var current=balance;
                for(int i=1;i<=ticks;i++){
                    var tick=read(i);
                    double? load=spreadArrivals?(double?)pending.Advance(tick.Arrivals):null;
                    current=current.AddSensory(PlantarAfferents.Step,tick,
                        activity,other,baseline,energy,water,emit,arrival,release,relay,reserve,load);
                    if(current==null)return null;
                    if(path!=null)path[i]=current;
                    if(summary==null)continue;
                    summary.Totals.Include(tick);
                    summary.Relay.Add(i,activity?tick.ActivityPulses:tick.RelayPulses);
                }
                return current;
            }
            internal HeatWaterBalance Read(double now){
                double? due;
                return Read(now,out due);
            }
            internal HeatWaterBalance Read(double now,out double? deferredArrivalJ){
                deferredArrivalJ=null;
                if(!source.Ready(now))return null;
                long last=source.ElapsedMs,oldest=last-PlantarAfferents.WindowMs;
                // The first window after an overrun starts a new independent
                // balance. A missing interval is never billed as silence.
                bool restart=balance==null||generation!=source.Generation||end<oldest;
                // The reserve needs an unbroken history from tick one.
                // Neither a late first read nor a lost interval refills it.
                // A missing prefix also leaves the incoming tail unknown.
                if((reserve!=null||spreadArrivals)&&(ShortfallMs.HasValue||restart&&oldest>0))return null;
                long from=restart?oldest:end;
                var next=restart?new HeatWaterBalance():balance;
                var pending=restart?new ArrivalTail():tail;
                for(long i=from;i<last;i++){
                    var tick=inputs.Tick(source,i+1);
                    double? load=spreadArrivals?(double?)pending.Advance(tick.Arrivals):null;
                    next=next.AddSensory(PlantarAfferents.Step,tick,
                        activity,other,baseline,energy,water,emit,arrival,release,relay,reserve,load);
                    if(next==null){
                        failedGeneration=source.Generation;failedTick=i+1;return null;
                    }
                }
                deferredArrivalJ=Finite(arrival*pending.Due);
                tail=pending;
                if(restart){Segment++;StartMs=from;}
                balance=next;generation=source.Generation;end=last;
                return balance;
            }
        }
        // Aerobic comparison. Couple production of energy and metabolic
        // water to the same oxygen rate, separately from evaporative loss.
        // Rates use the same reference kg and gas volume basis as the factors.
        internal HeatWaterBalance AddOxygen(double seconds,BodyFlux flux,double? oxygenMlPerSec,
            double? energyJPerMl,double? waterMgPerMl){
            return ConvertOxygen(seconds,flux,oxygenMlPerSec,energyJPerMl,waterMgPerMl,UnreplenishedJ);
        }
        HeatWaterBalance ConvertOxygen(double seconds,BodyFlux flux,double? oxygenMlPerSec,
            double? energyJPerMl,double? waterMgPerMl,double debt){
            if(flux.MetabolicW.HasValue||flux.MetabolicWaterMgPerSec.HasValue||flux.GainMgPerSec.HasValue)
                throw new ArgumentException("Supply the two production terms only through oxygen.");
            Validate(oxygenMlPerSec,"oxygenMlPerSec");
            Validate(energyJPerMl,"energyJPerMl");
            Validate(waterMgPerMl,"waterMgPerMl");
            if(energyJPerMl==0)throw new ArgumentOutOfRangeException("energyJPerMl");
            flux.MetabolicW=oxygenMlPerSec==0?0:Finite(oxygenMlPerSec*energyJPerMl);
            flux.MetabolicWaterMgPerSec=oxygenMlPerSec==0?0:Finite(oxygenMlPerSec*waterMgPerMl);
            return AddFlux(seconds,flux,debt);
        }
        internal HeatWaterBalance Add(double seconds,BodyFlux flux){
            return AddFlux(seconds,flux,UnreplenishedJ);
        }
        HeatWaterBalance AddFlux(double seconds,BodyFlux flux,double debt){
            Validate(seconds,"seconds");
            if(seconds<=0||Seconds+seconds<=Seconds)throw new ArgumentOutOfRangeException("seconds");
            Validate(flux.MetabolicW,"MetabolicW");
            Validate(flux.WorkOutW,"WorkOutW");
            Validate(flux.DryOutW,"DryOutW",true);
            Validate(flux.GainMgPerSec,"GainMgPerSec");
            Validate(flux.DrinkingMgPerSec,"DrinkingMgPerSec");
            Validate(flux.FoodWaterMgPerSec,"FoodWaterMgPerSec");
            Validate(flux.MetabolicWaterMgPerSec,"MetabolicWaterMgPerSec");
            if(flux.GainMgPerSec.HasValue&&(flux.DrinkingMgPerSec.HasValue||
                flux.FoodWaterMgPerSec.HasValue||flux.MetabolicWaterMgPerSec.HasValue))
                throw new ArgumentException("Supply water gain once, as a total or by source.");
            Validate(flux.OtherLossMgPerSec,"OtherLossMgPerSec");
            Validate(flux.EvaporationMgPerSec,"EvaporationMgPerSec");
            Validate(flux.SkinMgPerSec,"SkinMgPerSec");
            Validate(flux.RespiratoryMgPerSec,"RespiratoryMgPerSec");
            if(flux.EvaporationMgPerSec.HasValue&&
                (flux.SkinMgPerSec.HasValue||flux.RespiratoryMgPerSec.HasValue))
                throw new ArgumentException("Supply evaporation once, as a total or by route.");
            Validate(flux.LatentJPerMg,"LatentJPerMg");
            if(flux.LatentJPerMg==0)throw new ArgumentOutOfRangeException("LatentJPerMg");
            return new HeatWaterBalance(this,seconds,flux,debt);
        }
        HeatWaterBalance(HeatWaterBalance prior,double dt,BodyFlux f,double debt){
            UnreplenishedJ=Finite(debt).Value;
            MinimumReserveJ=prior.MinimumReserveJ;
            PeakDemandSeconds=prior.PeakDemandSeconds;
            Seconds=Finite(prior.Seconds+dt).Value;
            MetabolicJ=Finite(prior.MetabolicJ+dt*f.MetabolicW);
            WorkOutJ=Finite(prior.WorkOutJ+dt*f.WorkOutW);
            DryOutJ=Finite(prior.DryOutJ+dt*f.DryOutW);
            double? drink=Finite(f.GainMgPerSec==0?0:dt*f.DrinkingMgPerSec);
            double? moisture=Finite(f.GainMgPerSec==0?0:dt*f.FoodWaterMgPerSec);
            double? metabolic=Finite(f.GainMgPerSec==0?0:dt*f.MetabolicWaterMgPerSec);
            DrinkingMg=Finite(prior.DrinkingMg+drink);
            FoodWaterMg=Finite(prior.FoodWaterMg+moisture);
            MetabolicWaterMg=Finite(prior.MetabolicWaterMg+metabolic);
            double? gain=Finite(f.GainMgPerSec.HasValue?dt*f.GainMgPerSec:drink+moisture+metabolic);
            GainMg=Finite(prior.GainMg+gain);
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

            double? lossRate=f.EvaporationMgPerSec??(f.SkinMgPerSec+f.RespiratoryMgPerSec);
            // A draw becomes heat when used. Replacing the store later
            // diverts only the stored fraction from heat. The remainder
            // already enters through metabolic power. Do not add it again.
            double drawW=(UnreplenishedJ-prior.UnreplenishedJ)/dt;
            heatNet=BalanceSum.Advance(prior.heatNet,dt,f.MetabolicW,-f.WorkOutW,-f.DryOutW,
                dry?0:-lossRate*f.LatentJPerMg,drawW);
            // Keep each measured source separate until the signed sum.
            waterNet=BalanceSum.Advance(prior.waterNet,dt,-f.OtherLossMgPerSec,
                -(f.EvaporationMgPerSec??f.SkinMgPerSec),f.EvaporationMgPerSec.HasValue?0:-f.RespiratoryMgPerSec,
                f.GainMgPerSec??f.DrinkingMgPerSec,f.GainMgPerSec.HasValue?0:f.FoodWaterMgPerSec,
                f.GainMgPerSec.HasValue?0:f.MetabolicWaterMgPerSec);

            // A missing channel makes its extremum unknown for the whole
            // trace. The other balance can still supply an exact extremum.
            var heat=StoredJ;var water=WaterChangeMg;
            var h=default(PositiveSpan);var w=default(PositiveSpan);
            if(heat.HasValue&&prior.HeatAreaJs.HasValue){
                h=new PositiveSpan(prior.StoredJ.Value,heat.Value,dt);
                HeatAreaJs=Finite(prior.HeatAreaJs+h.Area);
            }
            if(water.HasValue&&prior.WaterAreaMgs.HasValue){
                w=new PositiveSpan(-prior.WaterChangeMg.Value,-water.Value,dt);
                WaterAreaMgs=Finite(prior.WaterAreaMgs+w.Area);
            }
            if(HeatAreaJs.HasValue&&WaterAreaMgs.HasValue){
                double from=Math.Max(h.From,w.From),to=Math.Min(h.To,w.To);
                double duration=dt*Math.Max(0,to-from);
                JointSeconds=Finite(prior.JointSeconds+duration);
                // Both balances are affine over the step. The intersection
                // is one interval, which can start and end inside this step.
                // A positive tail guarantees continuity at the shared edge.
                double run=prior.CurrentJointSeconds.Value+duration;
                LongestJointSeconds=Finite(Math.Max(prior.LongestJointSeconds.Value,run));
                CurrentJointSeconds=heat>0&&water<0?run:0;
                JointHeatAreaJs=Finite(prior.JointHeatAreaJs+h.AreaInside(from,to,dt));
                JointWaterAreaMgs=Finite(prior.JointWaterAreaMgs+w.AreaInside(from,to,dt));
            }
            if(heat.HasValue&&prior.PeakStoredJ.HasValue){
                bool higher=heat>prior.PeakStoredJ;
                PeakStoredJ=higher?heat:prior.PeakStoredJ;
                PeakStoredAt=higher?Seconds:prior.PeakStoredAt;
            }
            if(water.HasValue&&prior.LowWaterMg.HasValue){
                bool lower=water<prior.LowWaterMg;
                LowWaterMg=lower?water:prior.LowWaterMg;
                LowWaterAt=lower?Seconds:prior.LowWaterAt;
            }
        }
    }
}
