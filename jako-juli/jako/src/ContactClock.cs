using System;
using Account=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.RecoveryAccount;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class ShearTrace
        {
            // The first touch has a continuous time, but the receptors
            // integrate on a 1 ms clock. Each possible clock alignment
            // needs its own terminals, reserve and respiratory history.
            internal sealed class ContactClock {
                readonly Account[] samples;
                ContactClock(Account[] records){samples=records;}

                // Equal-width midpoints over one clock period. A single
                // point replays the nominal onset. Never round first
                // touch, wrap a late contact or drop an infeasible phase.
                internal static ContactClock Sample(double onsetMs,int count,Func<double,Account> replay){
                    if(replay==null)throw new ArgumentNullException("replay");
                    if(count<1)throw new ArgumentOutOfRangeException("count");
                    double edge=(count-1)/(2.0*count);
                    if(!(onsetMs>=edge&&onsetMs+edge<Window))
                        throw new ArgumentOutOfRangeException("onsetMs");
                    var records=new Account[count];
                    for(int i=0;i<count;i++){
                        double offset=(2.0*i+1-count)/(2.0*count);
                        var result=replay(onsetMs+offset);
                        if(result==null)return null;
                        records[i]=result;
                    }
                    return new ContactClock(records);
                }

                // Extrema are observed at sampled offsets, not guaranteed
                // bounds between them. MeanMagnitude retains cancellation
                // information when positive and negative changes coexist.
                internal struct Difference {
                    internal readonly double Minimum,Maximum,Mean,MeanMagnitude;
                    // Zero means no strict direction across this grid.
                    internal int StrictSign(double tolerance){
                        Validate(tolerance,"tolerance");
                        return Minimum>tolerance?1:Maximum< -tolerance?-1:0;
                    }
                    internal Difference(double low,double high,double mean,double magnitude){
                        Minimum=low;Maximum=high;Mean=mean;MeanMagnitude=magnitude;
                    }
                }
                // Compare at the SAME clock offset. Subtracting separate
                // extrema would compare two different clocks. If a body
                // flux is missing, keep the other channels available.
                internal Difference? ChangeTo(ContactClock revised,Func<Account,double?> read){
                    if(revised==null)throw new ArgumentNullException("revised");
                    if(read==null)throw new ArgumentNullException("read");
                    int n=samples.Length;
                    if(n!=revised.samples.Length)throw new ArgumentException("Unpaired contact clocks","revised");
                    var signed=new BalanceSum();var magnitude=new BalanceSum();
                    double low=double.PositiveInfinity,high=double.NegativeInfinity;
                    for(int i=0;i<n;i++){
                        double? d=Finite(read(revised.samples[i])-read(samples[i]));
                        if(!d.HasValue)return null;
                        low=Math.Min(low,d.Value);high=Math.Max(high,d.Value);
                        signed.Add(d.Value);magnitude.Add(Math.Abs(d.Value));
                    }
                    return new Difference(low,high,signed.Amount/n,magnitude.Amount/n);
                }
            }
        }
    }
}
