using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        internal struct TransferForecast {
            internal double Gain,Recent,Share,Estimate,PriorError,EstimateError;
            internal bool Comparable;
        }

        // One history per channel, peak band and leading input. Reuse
        // the repeat residual computed before the outcome, never the gap
        // or a stored word as a substitute for that measurement.
        internal struct TransferHistory {
            const double RecentKeep=.8;
            double repeats,switches,weights2,meanOrder,meanError,variance,covariance;
            double mass,squares,priorLoss,newLoss,power,cross;
            static double Sq(double x){return x*x;}

            internal TransferForecast? Predict(TrendForecast? borrowed){
                if(!borrowed.HasValue||!borrowed.Value.Comparable)return null;
                double total=repeats+switches;
                if(!Ready(total,weights2)||variance<=1e-10*total||
                    2*total*Math.Min(repeats,switches)<weights2)return null;
                var b=borrowed.Value;
                // Regularize by the variance of one balanced binary
                // observation. The fitted slope can have either sign.
                var p=new TransferForecast{Gain=covariance/(variance+.25),Estimate=b.Combined};
                p.Recent=BoundChange(b.Level+(b.OrderDeparture-meanOrder)*p.Gain);
                if(Ready(mass,squares)){
                    // A change earns weight only on earlier paired errors.
                    // Six prior mean squared errors favour the established
                    // estimate when the two candidates barely differ.
                    p.Share=Life.Unit(cross/(power+6*priorLoss/mass+1e-20));
                    p.Estimate=BoundChange(b.Combined+p.Share*(p.Recent-b.Combined));
                    p.Comparable=true;
                    p.PriorError=Math.Sqrt(priorLoss/mass);
                    p.EstimateError=Math.Sqrt(newLoss/mass);
                }
                return p;
            }

            internal void Add(TrendForecast? borrowed,TransferForecast? before,bool same,double observed,double weight){
                mass*=Keep;squares*=Keep*Keep;priorLoss*=Keep;newLoss*=Keep;
                power*=Keep;cross*=Keep;
                if(before.HasValue){
                    var p=before.Value;
                    double prior=borrowed.Value.Combined,delta=p.Recent-prior;
                    mass+=weight;squares+=weight*weight;
                    priorLoss+=weight*Sq(prior-observed);newLoss+=weight*Sq(p.Estimate-observed);
                    power+=weight*Sq(delta);cross+=weight*delta*(observed-prior);
                }

                // Missing or exact estimates age the trace without voting.
                bool present=borrowed.HasValue&&borrowed.Value.Comparable;
                double decay=present?RecentKeep:Keep;
                repeats*=decay;switches*=decay;weights2*=decay*decay;
                variance*=decay;covariance*=decay;
                if(!present||weight==0)return;
                var b=borrowed.Value;
                double dx=b.OrderDeparture-meanOrder,dy=observed-b.Level-meanError;
                if(same)repeats+=weight;else switches+=weight;
                weights2+=weight*weight;
                double fraction=weight/(repeats+switches);
                meanOrder+=dx*fraction;meanError+=dy*fraction;
                variance+=weight*dx*(b.OrderDeparture-meanOrder);
                covariance+=weight*dx*(observed-b.Level-meanError);
            }
        }
    }
}
