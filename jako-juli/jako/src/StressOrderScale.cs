using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        internal struct OrderEstimate {
            internal double Multiplier,Estimate;
            internal bool Scored;
            internal double LevelError,BeforeError,AfterError;
        }

        // One scale per cue, strength band and current leading input.
        // Adjacent entries are the two inputs in the same band.
        readonly OrderScale[,] scales=new OrderScale[SensoryCircuit.Channels,14];

        internal struct OrderScale {
            double mass,squares,power,cross,loss;
            double tested,testedSquares,levelLoss,beforeLoss,afterLoss;
            static double Sq(double x){return x*x;}

            // Learn a nonnegative scale for the part attributable to order.
            // Level is the independent forecast without the previous cue.
            // Divide by effective sample size so rescaling all weights
            // leaves the regularisation relative to the data unchanged.
            internal OrderEstimate? Predict(double level,TransferForecast? revision,OrderScale other){
                if(!revision.GetValueOrDefault().Comparable||!Ready(mass,squares)||power<=1e-28*mass)
                    return null;
                // The other input may help calibrate an existing estimate.
                // Its errors cannot establish support or enter the panel
                // comparison for this input. Each pair enters just once.
                const double share=.25;
                double total=mass+share*other.mass;
                double invCount=(squares+share*share*other.squares)/(total*total);
                double penalty=.25*invCount*(loss+share*other.loss);
                double slope=(cross+share*other.cross)/(power+share*other.power+penalty);
                double scale=Math.Max(0,Math.Min(1.25,slope));
                var result=new OrderEstimate{Multiplier=scale,
                    Estimate=BoundChange(level+scale*(revision.Value.Estimate-level))};
                if(Ready(tested,testedSquares)){
                    result.Scored=true;
                    result.LevelError=Math.Sqrt(levelLoss/tested);
                    result.BeforeError=Math.Sqrt(beforeLoss/tested);
                    result.AfterError=Math.Sqrt(afterLoss/tested);
                }
                return result;
            }

            // Only confirmed pairs advance this clock. Exact-interval or
            // unsupported estimates age the record without casting a vote.
            // Score the frozen result, never the fit after this update.
            internal void Age(){
                mass*=Keep;squares*=Keep*Keep;power*=Keep;cross*=Keep;loss*=Keep;
                tested*=Keep;testedSquares*=Keep*Keep;
                levelLoss*=Keep;beforeLoss*=Keep;afterLoss*=Keep;
            }
            internal void Add(double level,TransferForecast? revision,OrderEstimate? frozen,
                double observed,double weight){
                Age();
                if(!revision.GetValueOrDefault().Comparable||weight<=0)return;
                double delta=revision.Value.Estimate-level,error=observed-level;
                double prior=Sq(observed-revision.Value.Estimate);
                mass+=weight;squares+=Sq(weight);
                power+=weight*Sq(delta);cross+=weight*delta*error;loss+=weight*prior;
                if(!frozen.HasValue)return;
                tested+=weight;testedSquares+=Sq(weight);
                levelLoss+=weight*Sq(error);beforeLoss+=weight*prior;
                afterLoss+=weight*Sq(frozen.Value.Estimate-observed);
            }
        }
    }
}
