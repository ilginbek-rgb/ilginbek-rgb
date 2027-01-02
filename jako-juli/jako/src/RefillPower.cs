using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // Detached comparison of input power available to restore a
        // sensory reserve. It does not change firing or assign a cost
        // to an unused offer. One millisecond per step, in J/kg.
        internal sealed partial class RefillPower {
            readonly double standby,increment,unit,rate;
            internal double StandbyShare {get{return standby;}}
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

            // One local activation history per loaded foot. A single-foot
            // replay still rejects a charge from the unloaded side.
            internal sealed partial class Replay {
                readonly RefillPower law;
                internal readonly int Side;
                internal readonly bool Both;
                double active,second;
                internal Replay(RefillPower power):this(power,0){Both=true;}
                internal Replay(RefillPower power,int foot){
                    if(foot<0||foot>1)throw new ArgumentOutOfRangeException("foot");
                    if(power==null)throw new ArgumentNullException("power");
                    Side=foot;law=power;
                }
                internal double Offer(int foot,double draw){
                    if(Both&&foot==1)return law.Advance(draw,ref second);
                    if(foot!=Side&&draw!=0)throw new InvalidOperationException("Expected one loaded foot");
                    return foot==Side?law.Advance(draw,ref active):1;
                }

                double Fraction(double state,int after){
                    if(after!=0)state*=Math.Exp(-after*law.rate);
                    return law.standby+(1-law.standby)*state;
                }
                // Reserve raw capacity for each opening deficit at that
                // foot's current rate. Only the unused fraction can be
                // reassigned. The receiving foot applies its own rate.
                internal double Spare(int foot,double debt,double inputJ,double efficiency,double share){
                    double fraction=Fraction(foot==Side?active:second,0);
                    return share*Math.Max(0,inputJ-debt/efficiency/fraction);
                }

                // Conditional on no further draws. The decaying part
                // of available power is a finite geometric sum. Search
                // for the first whole millisecond that can repay debt.
                // No time is assigned outside the representable range.
                double TicksAtFullPower(int n,double state){
                    if(n==0)return 0;
                    double x=law.rate*n;
                    double observed=x<1e-5?x*(1-x*(.5-x/6)):1-Math.Exp(-x);
                    return law.standby*n+(1-law.standby)*state*(observed/law.increment);
                }
                internal int? QuietTicks(double debt,double fullTickJ){
                    Validate(debt,"debt");Validate(fullTickJ,"fullTickJ");
                    if(debt==0)return 0;
                    if(fullTickJ==0)return null;
                    return First(Math.Max(double.Epsilon,debt/fullTickJ),active);
                }
                int? First(double need,double state){
                    if(need<=0)return 0;
                    int lo=0,hi=1;
                    while(TicksAtFullPower(hi,state)<need){
                        if(hi==int.MaxValue)return null;
                        lo=hi;hi=hi>int.MaxValue/2?int.MaxValue:hi*2;
                    }
                    while(hi-lo>1){
                        int mid=lo+(hi-lo)/2;
                        if(TicksAtFullPower(mid,state)<need)lo=mid;else hi=mid;
                    }
                    return hi;
                }

                // Without new draws neither side has spare capacity until
                // one fills. That tick can include a partial transfer.
                // Every later tick has the full donor share. All amounts
                // inside this calculation are in full-rate ticks per foot.
                internal int? QuietBoth(double left,double right,double unitJ,double share){
                    bool leftFirst;int? first;
                    return QuietBoth(left,right,unitJ,share,out leftFirst,out first);
                }
                int? QuietBoth(double left,double right,double unitJ,double share,out bool leftFirst,out int? first){
                    leftFirst=left<=right;
                    first=left==0||right==0?(int?)0:null;
                    if(!Both)throw new InvalidOperationException("Expected both feet");
                    Validate(left,"left");Validate(right,"right");Validate(unitJ,"unitJ");
                    if(!(share>=0&&share<=1))throw new ArgumentOutOfRangeException("share");
                    if(left==0&&right==0)return 0;
                    if(unitJ==0)return null;
                    double a=left==0?0:Math.Max(double.Epsilon,left/unitJ);
                    double b=right==0?0:Math.Max(double.Epsilon,right/unitJ);
                    var l=First(a,active);var r=First(b,second);
                    leftFirst=!r.HasValue||l.HasValue&&l.Value<=r.Value;
                    first=leftFirst?l:r;
                    if(l==r)return l;
                    if(share==0){
                        if(!l.HasValue||!r.HasValue)return null;
                        return Math.Max(l.Value,r.Value);
                    }
                    int n=first.Value;
                    double donor=leftFirst?active:second,receiver=leftFirst?second:active;
                    double remaining=(leftFirst?b:a)-TicksAtFullPower(n,receiver);
                    if(n>0){
                        double last=(leftFirst?a:b)-TicksAtFullPower(n-1,donor);
                        double spare=Life.Unit(1-last/Fraction(donor,n-1));
                        remaining-=share*spare*Fraction(receiver,n-1);
                        receiver*=Math.Exp(-n*law.rate);
                    }
                    if(remaining<=0)return n;
                    var tail=First(Math.Max(double.Epsilon,remaining/(1+share)),receiver);
                    if(!tail.HasValue||tail.Value>int.MaxValue-n)return null;
                    return n+tail.Value;
                }
            }
        }
    }
}
