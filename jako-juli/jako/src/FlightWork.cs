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
        // Offline reconstruction. Independent budgets, no constraint on
        // energy lost. Tighten upper endpoints forward and lower endpoints
        // backward. Each surviving value extends to both a prefix and a
        // suffix, though different steps may need different witnesses.
        internal static Limits[] Reconcile(Limits[] samples,double?[] ceilings){
            if(samples==null||ceilings==null||samples.Length==0||ceilings.Length!=samples.Length-1)
                throw new ArgumentException("Expected one ceiling between successive samples");
            var work=new Limits?[ceilings.Length];
            for(int i=0;i<work.Length;i++){
                if(!ceilings[i].HasValue)return null;
                if(ceilings[i].Value<0)throw new ArgumentOutOfRangeException("ceilings");
                work[i]=new Limits(0,ceilings[i]);
            }
            return ReconcileWork(samples,work);
        }
        // Work here is exactly max(0, E_next - E_previous). If zero
        // belongs to the band a decline of any size is possible. A
        // positive floor instead requires an increase of at least that
        // size. A missing band means the two balances cannot be met.
        internal static Limits[] ReconcileWork(Limits[] samples,Limits?[] work){
            if(samples==null||work==null||samples.Length==0||work.Length!=samples.Length-1)
                throw new ArgumentException("Expected one work interval between successive samples");
            var ranges=(Limits[])samples.Clone();
            for(int i=1;i<ranges.Length;i++){
                if(!work[i-1].HasValue)return null;
                var band=work[i-1].Value;
                band.Nonnegative();
                var prior=ranges[i-1];
                var allowed=band.High.HasValue?Reachable(prior,ranges[i],band.High):ranges[i];
                if(!allowed.HasValue)return null;
                if(band.Low>0&&prior.Low.HasValue){
                    if(allowed.Value.High<=prior.Low)return null;
                    double lower=Checked(prior.Low.Value+band.Low.Value);
                    double scale=Math.Max(Math.Abs(prior.Low.Value),band.Low.Value);
                    if(lower>allowed.Value.High&&lower-allowed.Value.High.Value<=4*2.2204460492503131e-16*scale)
                        lower=allowed.Value.High.Value;
                    allowed=allowed.Value.Common(new Limits(lower,null));
                    if(!allowed.HasValue)return null;
                }
                ranges[i]=allowed.Value;
            }
            // Every surviving level must also be able to reach the next
            // interval. The forward pass already admitted boundary ties.
            for(int i=ranges.Length-2;i>=0;i--){
                var band=work[i].Value;
                var next=ranges[i+1];
                double? low=ranges[i].Low,high=ranges[i].High;
                if(next.Low.HasValue&&band.High.HasValue){
                    double lower=Checked(next.Low.Value-band.High.Value);
                    if(lower>high)lower=high.Value;
                    if(!low.HasValue||lower>low)low=lower;
                }
                if(next.High.HasValue&&band.Low>0){
                    double upper=Checked(next.High.Value-band.Low.Value);
                    if(upper<low)upper=low.Value;
                    if(!high.HasValue||upper<high)high=upper;
                }
                ranges[i]=new Limits(low,high);
            }
            return ranges;
        }
        // A single least-work trajectory through the compatible intervals.
        // Start as high as allowed. At each step retain that level unless
        // forced down by an upper bound or up by the next lower bound.
        // The backward pass has already reserved any necessary early rise.
        // A higher voluntary rise now can save at most its own cost later.
        // If the initial upper end is unknown, the largest required lower
        // end suffices. No unbounded speed is chosen or inferred.
        internal static double[] LeastWorkPath(Limits[] samples,double?[] ceilings){
            return ChooseLevels(Reconcile(samples,ceilings),null);
        }
        internal static double[] LeastWorkInRanges(Limits[] samples,Limits?[] work){
            return ChooseLevels(ReconcileWork(samples,work),work);
        }
        // Subtracting cumulative work floors leaves only positive
        // increments above those floors to minimize. The same clamping
        // argument applies after this change of origin.
        static double[] ChooseLevels(Limits[] range,Limits?[] work){
            if(range==null)return null;
            var path=new double[range.Length];
            if(range[0].High.HasValue)path[0]=range[0].High.Value;
            else foreach(var point in range)path[0]=Math.Max(path[0],point.Low??0);
            for(int i=1;i<path.Length;i++){
                double level=Checked(path[i-1]+(work==null?0:work[i-1].Value.Low??0));
                if(level<range[i].Low)level=range[i].Low.Value;
                if(level>range[i].High)level=range[i].High.Value;
                path[i]=level;
            }
            return path;
        }
        // Project independent interval budgets onto the whole path.
        // Each candidate pair of adjacent levels within its work band
        // extends to a prefix and suffix after reconciliation. Endpoints
        // on different steps may require different middle levels.
        internal static Limits[] WorkAlongPath(Limits[] samples,Limits?[] work){
            var range=ReconcileWork(samples,work);
            if(range==null)return null;
            var result=new Limits[work.Length];
            for(int i=0;i<work.Length;i++){
                var a=range[i];var b=range[i+1];var band=work[i].Value;
                double low=Math.Max(band.Low??0,StepMinimum(a,b));
                double? high=band.High;
                if(a.Low.HasValue&&b.High.HasValue){
                    double rise=Math.Max(0,Checked(b.High.Value-a.Low.Value));
                    if(!high.HasValue||rise<high)high=rise;
                }
                // An empty path has already been rejected. Retain the
                // original work endpoint at rounded subtraction ties.
                if(low>band.High)low=band.High.Value;
                if(high<low)high=low;
                result[i]=new Limits(low,high);
            }
            return result;
        }
        // The middle reading is shared. Oxygen and water are both
        // piecewise linear there. A finite oxygen ceiling at each step
        // bounds the rise from the start and the rise needed at the end.
        struct Exchange {
            internal double Level,Oxygen,Water,WaterScale,FirstWater,SecondWater;
            internal Exchange(double level,double x,double y,HeatWaterBalance.FixedCooling first,HeatWaterBalance.FixedCooling second){
                Level=level;Oxygen=Checked(x+y);
                FirstWater=first.NetWater(x);SecondWater=second.NetWater(y);
                Water=Checked(FirstWater+SecondWater);
                WaterScale=Math.Max(Math.Abs(Water),Math.Max(first.NetWater(0),second.NetWater(0)));
            }
            internal double WaterAt(double oxygen,Exchange other){
                if(oxygen==Oxygen)return Water;
                if(oxygen==other.Oxygen)return other.Water;
                double t=(oxygen-Oxygen)/(other.Oxygen-Oxygen);
                return Checked((1-t)*Water+t*other.Water);
            }
        }
        static Exchange[] Corners(double start,Limits middle,double end,
            HeatWaterBalance.FixedCooling first,HeatWaterBalance.FixedCooling second){
            var levels=new[]{new Limits(start,start),middle,new Limits(end,end)};
            var ranges=ReconcileWork(levels,new[]{first.Work(),second.Work()});
            if(ranges==null)return null;
            double low=ranges[1].Low.Value,high=ranges[1].High.Value;
            var cuts=new[]{low,Math.Min(start,end),Math.Max(start,end),high};
            var points=new Exchange[cuts.Length];
            for(int i=0;i<cuts.Length;i++){
                double m=Math.Max(low,Math.Min(high,cuts[i]));
                double x=first.Volume(Math.Max(0,Checked(m-start)));
                double y=second.Volume(Math.Max(0,Checked(end-m)));
                points[i]=new Exchange(m,x,y,first,second);
            }
            return points;
        }
        internal static Limits? TotalOxygen(double start,Limits middle,double end,
            HeatWaterBalance.FixedCooling first,HeatWaterBalance.FixedCooling second){
            var points=Corners(start,middle,end,first,second);
            if(points==null)return null;
            double min=double.PositiveInfinity,max=double.NegativeInfinity;
            foreach(var p in points){min=Math.Min(min,p.Oxygen);max=Math.Max(max,p.Oxygen);}
            return new Limits(min,max);
        }
        // On one linear section, keep the fractions compatible with
        // the observed interval. A constant signal either accepts the
        // entire section or rules it out.
        const double ExchangeEpsilon=16*2.2204460492503131e-16;
        static Limits? Fractions(double a,double b,Limits wanted,double tolerance){
            double low=Math.Min(a,b),high=Math.Max(a,b);
            if(wanted.Low-high>tolerance||low-wanted.High>tolerance)return null;
            // Do not divide by a slope indistinguishable from rounding
            // in the original terms, particularly for a net near zero.
            if(high-low<=tolerance)return new Limits(0,1);
            double width=Checked(b-a);
            double p=(Math.Max(low,Math.Min(high,wanted.Low??low))-a)/width;
            double q=(Math.Max(low,Math.Min(high,wanted.High??high))-a)/width;
            return new Limits(Math.Min(p,q),Math.Max(p,q));
        }
        static Limits? JointFractions(Exchange a,Exchange b,Limits oxygenMl,Limits netWaterMg){
            double o=ExchangeEpsilon*Math.Max(a.Oxygen,b.Oxygen);
            double w=ExchangeEpsilon*Math.Max(a.WaterScale,b.WaterScale);
            var oxygen=Fractions(a.Oxygen,b.Oxygen,oxygenMl,o);
            var water=Fractions(a.Water,b.Water,netWaterMg,w);
            if(!oxygen.HasValue||!water.HasValue)return null;
            var exact=oxygen.Value.Common(water.Value);
            if(exact.HasValue)return exact;
            // Independently rounded totals can put a shared endpoint on
            // opposite sides of a tie. Use the better resolved boundary.
            double dx=Math.Abs(b.Oxygen-a.Oxygen),dy=Math.Abs(b.Water-a.Water);
            if(dx==0||dy==0)return null;
            bool earlier=oxygen.Value.High<water.Value.Low;
            double x=(earlier?oxygen.Value.High:oxygen.Value.Low).Value;
            double y=(earlier?water.Value.Low:water.Value.High).Value;
            double errorX=o/dx,errorY=w/dy;
            if(Math.Abs(x-y)>errorX+errorY)return null;
            double t=errorX<=errorY?x:y;
            return new Limits(t,t);
        }
        static double LevelAt(double a,double b,double fraction){
            return fraction==0?a:fraction==1?b:Checked(a+fraction*Checked(b-a));
        }
        // Both totals must describe the same intermediate energy.
        // Clip each original section before projecting or merging.
        // A gap can be present in each of two different observations.
        internal static Limits[] EnergyFromTotals(double start,Limits middle,double end,
            HeatWaterBalance.FixedCooling first,HeatWaterBalance.FixedCooling second,
            Limits oxygenMl,Limits netWaterMg){
            oxygenMl.Nonnegative();
            var points=Corners(start,middle,end,first,second);
            if(points==null)return new Limits[0];
            var result=new Limits[points.Length-1];
            int n=0;
            for(int i=1;i<points.Length;i++){
                var a=points[i-1];var b=points[i];
                var both=JointFractions(a,b,oxygenMl,netWaterMg);
                if(!both.HasValue)continue;
                double low=LevelAt(a.Level,b.Level,both.Value.Low.Value);
                double high=LevelAt(a.Level,b.Level,both.Value.High.Value);
                if(n>0&&low<=result[n-1].High)
                    result[n-1]=new Limits(result[n-1].Low,Math.Max(result[n-1].High.Value,high));
                else result[n++]=new Limits(low,high);
            }
            Array.Resize(ref result,n);
            return result;
        }
        // Infer the missing intermediate speed from an independent height
        // interval. Each surviving energy interval projects to kinetic energy
        // E - g*h. Height may be negative relative to the chosen datum.
        static double SpeedAt(double kinetic){
            return kinetic<=double.MaxValue/2?Math.Sqrt(2*kinetic):Math.Sqrt(kinetic)*Math.Sqrt(2);
        }
        internal static Limits[] SpeedsFromTotals(double start,Limits height,double end,
            HeatWaterBalance.FixedCooling first,HeatWaterBalance.FixedCooling second,
            Limits oxygenMl,Limits netWaterMg){
            var energies=EnergyFromTotals(start,new Limits(),end,first,second,oxygenMl,netWaterMg);
            double? floor=Energy(0,height.Low),ceiling=Energy(0,height.High);
            // The interval can expand enough to close a gap. Keep the
            // original scale for ties after subtracting the height term.
            // Compact into the already visited prefix of the array.
            int n=0;
            double priorScale=0;
            foreach(var part in energies){
                double a=part.Low.Value,b=part.High.Value;
                double scale=Math.Max(Math.Abs(b),Math.Abs(floor??0));
                double? upper=null;
                if(floor.HasValue){
                    double diff=Checked(b-floor.Value);
                    if(diff < -ExchangeEpsilon*scale)continue;
                    upper=Math.Max(0,diff);
                }
                double low=ceiling.HasValue?Math.Max(0,Checked(a-ceiling.Value)):0;
                double tie=ExchangeEpsilon*Math.Max(priorScale,Math.Max(Math.Abs(a),Math.Abs(ceiling??0)));
                if(n>0&&(!energies[n-1].High.HasValue||low-energies[n-1].High.Value<=tie))
                    energies[n-1]=new Limits(energies[n-1].Low,upper);
                else energies[n++]=new Limits(low,upper);
                priorScale=scale;
                if(!upper.HasValue)break;
            }
            Array.Resize(ref energies,n);
            for(int i=0;i<n;i++){
                var k=energies[i];
                energies[i]=new Limits(SpeedAt(k.Low.Value),k.High.HasValue?(double?)SpeedAt(k.High.Value):null);
            }
            return energies;
        }
        // Water lost relative to the start, measured at the two step
        // boundaries. This also covers the interior if rates are constant
        // within each step. No claim about unmeasured within-step peaks.
        static double PeakAt(Exchange a,Exchange b,double t){
            double first=LevelAt(a.FirstWater,b.FirstWater,t);
            double total=LevelAt(a.Water,b.Water,t);
            return Math.Max(0,Math.Max(first,total));
        }
        internal static Limits[] PeakDeficit(double start,Limits middle,double end,
            HeatWaterBalance.FixedCooling first,HeatWaterBalance.FixedCooling second,
            Limits oxygenMl,Limits netWaterMg){
            oxygenMl.Nonnegative();
            var points=Corners(start,middle,end,first,second);
            if(points==null)return new Limits[0];
            var parts=new Limits[points.Length-1];
            int count=0;
            for(int i=1;i<points.Length;i++){
                var a=points[i-1];var b=points[i];
                var allowed=JointFractions(a,b,oxygenMl,netWaterMg);
                if(!allowed.HasValue)continue;
                double left=allowed.Value.Low.Value,right=allowed.Value.High.Value;
                double x=PeakAt(a,b,left),y=PeakAt(a,b,right);
                double low=Math.Min(x,y);
                // Before clamping to zero, the larger of two affine
                // deficits can have an interior minimum where the second
                // step changes sign. Its maximum is at an endpoint.
                if(a.SecondWater<0&&b.SecondWater>0||a.SecondWater>0&&b.SecondWater<0){
                    double scale=Math.Max(Math.Abs(a.SecondWater),Math.Abs(b.SecondWater));
                    double s=a.SecondWater/scale;
                    double cross=s/(s-b.SecondWater/scale);
                    if(cross>left&&cross<right)low=Math.Min(low,PeakAt(a,b,cross));
                }
                parts[count++]=new Limits(low,Math.Max(x,y));
            }
            return MergeWater(parts,count);
        }
        // A lower bound on total oxygen can cut out the middle of
        // the path. Only merge water ranges that really meet. Empty
        // means incompatible, not zero evaporative loss.
        internal static Limits[] TotalWater(double start,Limits middle,double end,
            HeatWaterBalance.FixedCooling first,HeatWaterBalance.FixedCooling second,Limits oxygenMl){
            oxygenMl.Nonnegative();
            // If both steps have the same yield, water depends only
            // on total oxygen. Evaluate the shared endpoints once to
            // avoid introducing a rounding gap between equivalent paths.
            if(first.WaterYield==second.WaterYield){
                var possible=TotalOxygen(start,middle,end,first,second);
                if(!possible.HasValue)return new Limits[0];
                var allowed=possible.Value.Common(oxygenMl);
                if(!allowed.HasValue)return new Limits[0];
                double lo=allowed.Value.Low.Value*.5,hi=allowed.Value.High.Value*.5;
                return new[]{new Limits(Checked(first.NetWater(hi)+second.NetWater(hi)),
                    Checked(first.NetWater(lo)+second.NetWater(lo)))};
            }
            var points=Corners(start,middle,end,first,second);
            if(points==null)return new Limits[0];
            var parts=new Limits[3];
            int count=0;
            for(int i=1;i<points.Length;i++){
                var a=points[i-1];var b=points[i];
                var allowed=oxygenMl.Common(new Limits(Math.Min(a.Oxygen,b.Oxygen),Math.Max(a.Oxygen,b.Oxygen)));
                if(!allowed.HasValue)continue;
                double x=a.Water,y=b.Water;
                // At fixed oxygen the entire segment can still span
                // distinct net water values if the yields differ.
                if(a.Oxygen!=b.Oxygen){
                    x=a.WaterAt(allowed.Value.Low.Value,b);
                    y=a.WaterAt(allowed.Value.High.Value,b);
                }
                parts[count++]=new Limits(Math.Min(x,y),Math.Max(x,y));
            }
            return MergeWater(parts,count);
        }
        static Limits[] MergeWater(Limits[] parts,int count){
            Array.Sort(parts,0,count,System.Collections.Generic.Comparer<Limits>.Create(
                (a,b)=>a.Low.Value.CompareTo(b.Low.Value)));
            int n=0;
            for(int i=0;i<count;i++){
                var part=parts[i];
                if(n==0||part.Low>parts[n-1].High)parts[n++]=part;
                else if(part.High>parts[n-1].High)parts[n-1]=new Limits(parts[n-1].Low,part.High);
            }
            Array.Resize(ref parts,n);
            return parts;
        }
        // Minimum for this edge alone, using reconciled neighbouring
        // samples. Do not sum these minima as a whole-flight budget.
        internal static double StepMinimum(Limits from,Limits to){
            if(!from.High.HasValue||!to.Low.HasValue)return 0;
            return Math.Max(0,Checked(to.Low.Value-from.High.Value));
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
