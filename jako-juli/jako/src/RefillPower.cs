using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Detached comparison of input power available to restore a
        // sensory reserve. It does not change firing or assign a cost
        // to an unused offer. One millisecond per step, in J/kg.
        internal sealed class RefillPower {
            readonly double standby,increment,unit,rate;
            internal RefillPower(double standbyShare,double tauMs,double fullDrawJ){
                Validate(tauMs,"tauMs");Validate(fullDrawJ,"fullDrawJ");
                if(!(standbyShare>0&&standbyShare<=1))throw new ArgumentOutOfRangeException("standbyShare");
                if(fullDrawJ==0)throw new ArgumentOutOfRangeException("fullDrawJ");
                standby=standbyShare;unit=fullDrawJ;
                double x=rate=tauMs==0?double.PositiveInfinity:1/tauMs;
                increment=x<1e-5?x*(1-x*(.5-x/6)):1-Math.Exp(-x);
            }

            // Only earlier draws contribute to this tick's power. Even at
            // zero lag a new draw can recruit power for the next tick only.
            internal double Advance(double draw,ref double previous){
                Validate(draw,"draw");
                if(!(previous>=0&&previous<=1))throw new ArgumentOutOfRangeException("previous");
                double available=standby+(1-standby)*previous;
                double target=draw>=unit?1:draw/unit;
                previous+=increment*(target-previous);
                return available;
            }

            // One fresh history per complete replay. Both sites feed the
            // same foot. The other foot never activates this response.
            internal sealed class Replay {
                readonly RefillPower law;
                internal readonly int Side;
                double active;
                internal Replay(RefillPower power,int foot){
                    if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
                    if(power==null)throw new ArgumentNullException("power");
                    Side=foot;law=power;
                }
                internal double Offer(int foot,double draw){
                    if(foot!=Side&&draw!=0)throw new InvalidOperationException("Expected one loaded foot");
                    return foot==Side?law.Advance(draw,ref active):1;
                }

                // Conditional on no further draws. The decaying part
                // of available power is a finite geometric sum. Search
                // for the first whole millisecond that can repay debt.
                // No time is assigned outside the representable range.
                double TicksAtFullPower(int n){
                    double x=law.rate*n;
                    double observed=x<1e-5?x*(1-x*(.5-x/6)):1-Math.Exp(-x);
                    return law.standby*n+(1-law.standby)*active*(observed/law.increment);
                }
                internal int? QuietTicks(double debt,double fullTickJ){
                    Validate(debt,"debt");Validate(fullTickJ,"fullTickJ");
                    if(debt==0)return 0;
                    if(fullTickJ==0)return null;
                    double need=debt/fullTickJ;
                    int lo=0,hi=1;
                    while(TicksAtFullPower(hi)<need){
                        if(hi==int.MaxValue)return null;
                        lo=hi;hi=hi>int.MaxValue/2?int.MaxValue:hi*2;
                    }
                    while(hi-lo>1){
                        int mid=lo+(hi-lo)/2;
                        if(TicksAtFullPower(mid)<need)lo=mid;else hi=mid;
                    }
                    return hi;
                }
            }
        }
    }
}
