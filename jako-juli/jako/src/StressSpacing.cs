using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        // A pause can predict a different level even when repeats and
        // switches have the same outcome at that pause. Keep this estimate
        // separate from the within-interval order comparison.
        sealed partial class AlertOrder {
            internal struct GapResidual {
                internal double Mass,Squares,Sum;
                internal void Add(double residual,double weight,double decay){
                    Mass=Mass*decay+weight;
                    Squares=Squares*decay*decay+weight*weight;
                    Sum=Sum*decay+weight*residual;
                }
            }

            GapResidual allGaps;
            Errors gapErrors;

            internal Forecast? AtGap(double gap,double previous){
                Interval item;
                if(!times.TryGetValue(gap,out item))return null;
                // Lazy decay uses the same confirmed pairs for every gap
                // of this cue, strength band and current leading input.
                double decay=Math.Pow(Keep,confirmed-item.At);
                var local=item.Residual;
                double n=decay*local.Mass,q=decay*decay*local.Squares;
                if(!Ready(n,q)||!Ready(allGaps.Mass-n,allGaps.Squares-q))return null;
                double difference=local.Sum/local.Mass-allGaps.Sum/allGaps.Mass;
                return GapResult(previous,difference,gapErrors);
            }
            static Forecast GapResult(double previous,double difference,Errors e){
                double candidate=BoundChange(previous+difference);
                bool ready=Ready(e.Mass,e.Squares);
                // Four effective examples of baseline loss penalize large
                // gains. Never amplify or reverse the measured contrast.
                double share=ready&&e.Power>1e-28*e.Mass?
                    Life.Unit(e.Cross/(e.Power+4*e.Base*e.Squares/(e.Mass*e.Mass))):0;
                return new Forecast{Start=previous,WithCue=candidate,Share=share,
                    Adaptive=previous+share*(candidate-previous),Comparable=ready,
                    StartError=ready?Math.Sqrt(e.Base/e.Mass):0,
                    AdaptiveError=ready?Math.Sqrt(e.Learned/e.Mass):0};
            }
            // Test interpolation even where an exact estimate exists.
            // Skip the requested interval when constructing the contrast.
            // Keep repeats and switches separate within each leading input.
            Errors repeatErrors,switchErrors;
            internal void BetweenGaps(double gap,bool same,ref DetailForecast result){
                if(times.Count<2)return;
                double left=0,right=double.PositiveInfinity,low=0,high=0;
                double mass=0,sum=0;
                foreach(var pair in times){
                    double at=pair.Key;
                    if(at==gap)continue;
                    var item=pair.Value;
                    var group=same?item.Repeats:item.Switches;
                    double age=Math.Pow(Keep,confirmed-item.At);
                    if(!Ready(age*group.Mass,age*age*group.Squares))continue;
                    mass+=group.Mass*age;sum+=group.Sum*age;
                    if(at<gap&&at>left){left=at;low=group.Sum/group.Mass;}
                    if(at>gap&&at<right){right=at;high=group.Sum/group.Mass;}
                }
                if(left==0||double.IsInfinity(right))return;
                double fraction=(gap-left)/(right-left);
                double between=low+fraction*(high-low);
                result.LowerGap=left;result.UpperGap=right;
                result.Interpolated=GapResult(result.WithoutSpacing,between-sum/mass,
                    same?repeatErrors:switchErrors);
            }
            void RecordGap(Interval item,double decay,bool same,DetailForecast frozen,double observed,double weight){
                double residual=observed-frozen.WithoutSpacing;
                item.Residual.Add(residual,weight,decay);
                allGaps.Add(residual,weight,Keep);
                gapErrors.Add(frozen.Spacing,observed,weight);
                // Both groups age on this pair. Only one earns credit,
                // using the prediction frozen at the second reading.
                item.Repeats.Add(residual,same?weight:0,decay);
                item.Switches.Add(residual,same?0:weight,decay);
                repeatErrors.Add(same?frozen.Interpolated:null,observed,weight);
                switchErrors.Add(same?null:frozen.Interpolated,observed,weight);
            }
        }
    }
}
