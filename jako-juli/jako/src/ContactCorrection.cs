using System;

namespace Tunek
{
    // Error of the last supported narrow forecast and the variation of
    // adjacent errors. Each region and each profile owns its own trace.
    public sealed class ContactCorrection
    {
        public double Last,Variation;

        internal double Observe(double error,double support,double separation,double loss,double step){
            // Similar misses in the same direction suggest a persistent
            // bias. Compare with the loss on prior speed changes and the
            // variation within a run before admitting the current error.
            double energy=Last*Last+error*error,noise=loss+Variation;
            double agreement=energy>0?Life.Unit(2*(Last*error-noise)/energy):0;
            double uncertain=noise>0?Variation/(noise+Last*Last):0;
            double overlap=1-separation;
            double adjustment=support*overlap*overlap*(agreement-(1-agreement)*uncertain);

            // Half the squared difference estimates the variance for
            // independent errors of equal variance. Drop the local trace
            // completely when the two speeds are a field width apart.
            double delta=error-Last;
            Variation=(1-separation*separation)*((1-step)*Variation+step*.5*delta*delta);
            Last=error;
            return adjustment;
        }
        internal bool Valid(int episodes,double maxSupport){
            // A forecast first has support on the second encounter.
            // Variation needs two such forecasts. |outcome - estimate| <= 2.
            return episodes>=2&&maxSupport>0&&Math.Abs(Last)<=2*maxSupport+1e-10&&
                Variation>=0&&Variation<=8*maxSupport*maxSupport+1e-10&&
                (episodes>2||Variation==0)&&Variation<=8*.32*(episodes-2)+1e-10;
        }
    }
}
