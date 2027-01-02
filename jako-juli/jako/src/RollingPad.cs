using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ObliqueContact
        {
            // Fixed tangent plane. The patch under the pad centre moves
            // over the bark even during pure rolling. Its travel equals
            // sliding distance minus the signed pad arc. Integrate the
            // centre speed directly to avoid subtracting two long arcs.
            internal double FootprintAt(double seconds){
                if(!RollingPad)return SlipAt(seconds);
                Validate(seconds,"seconds");
                if(Normal.Peak==0)return 0;
                double t=Math.Min(seconds,Normal.Duration);
                double slide=Math.Min(t,Stop??t);
                double length=(along-rim)*slide-sign*(share+other+turn)*RemovedTravel(slide);
                if(t>slide)length-=(pad-sign*padTurn*speed)*(t-slide);
                return Finite(length).Value;
            }

            // Sliding friction can change the centre's velocity relative
            // to the wood in only one direction. Once traction is lost or
            // rolling begins that velocity is constant. Locate an interior
            // reversal before enumerating texture edges on each side.
            internal double? FootprintTurn(){
                if(!RollingPad||sign==0||limit==0)return null;
                double start=sign*(along-rim),end=Stop??Normal.Duration;
                if(start<=0||end<=0)return null;
                double scale=share+other+turn;
                double last=Stop.HasValue?padTurn*speed-sign*pad:start-scale*Reduction(end);
                if(last>=0)return null;
                double lo=0,hi=end;
                for(int i=0;i<60;i++){
                    double mid=lo+(hi-lo)*.5;
                    if(mid==lo||mid==hi)break;
                    if(scale*Reduction(mid)<start)lo=mid;else hi=mid;
                }
                return lo+.5*(hi-lo);
            }
        }
    }
}
