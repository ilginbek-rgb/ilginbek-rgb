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
                double candidate=BoundChange(previous+difference);
                var e=gapErrors;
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
            void RecordGap(Interval item,double decay,DetailForecast frozen,double observed,double weight){
                double residual=observed-frozen.WithoutSpacing;
                item.Residual.Add(residual,weight,decay);
                allGaps.Add(residual,weight,Keep);
                gapErrors.Add(frozen.Spacing,observed,weight);
            }
        }
    }
}
