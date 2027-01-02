using System;
using Balance=Tunek.HeatWaterBalance.FootBalance;

namespace Tunek
{
    public static partial class Checks
    {
        // Compare both records at the same physical time. The later
        // refill defines the first tick with all four stores full.
        sealed class QuietDifference {
            internal bool LastReversed;
            internal int Count,Reversed,Larger,InitiallyUp,FinallyUp,Multiple,Longer,Last;
            internal double Initial,AtFull,After40,Wait;
            int example,cut,crossing;
            double best,from,to;

            internal void Note(Balance before,Balance after,double input,double heat,double water){
                int stop=Math.Max(before.QuietRefillMs.Value,after.QuietRefillMs.Value);
                Count++;Wait+=stop;Last=Math.Max(Last,stop);
                int initial=PeakSign(water),sign=initial,flips=0,first=0;
                Initial+=water;
                if(initial>0)InitiallyUp++;
                if(stop>0)Longer++;
                for(int t=0;t<=stop;t++){
                    var x=before.AfterDraws.At(t);var y=after.AfterDraws.At(t);
                    double w=water+y.WaterMg-x.WaterMg;
                    if(!NearToe(heat+y.HeatJ.Value-x.HeatJ.Value,2*w))throw new Exception("Timing mismatch");
                    int next=PeakSign(w);
                    if(next*sign<0){
                        flips++;
                        if(flips==1)first=t;
                    }
                    if(next!=0)sign=next;
                    if(t<stop)continue;
                    if(x.LeftDebtJ+x.RightDebtJ+y.LeftDebtJ+y.RightDebtJ>0||
                        !NearToe(input+y.InputJ,x.InputJ)||!NearToe(w,y.PendingMg-x.PendingMg))
                        throw new Exception("Remaining difference must equal pending evaporation");
                    AtFull+=w;
                    if(next>0)FinallyUp++;
                    if(Math.Abs(w)>Math.Abs(water)+1e-10)Larger++;
                    LastReversed=initial*next<0;
                    if(flips>1)Multiple++;
                    if(LastReversed){
                        Reversed++;
                        double margin=Math.Min(Math.Abs(water),Math.Abs(w));
                        if(margin>best){
                            best=margin;example=Count;from=water;to=w;cut=stop;crossing=first;
                        }
                    }
                    var u=before.AfterDraws.At(t+40);var v=after.AfterDraws.At(t+40);
                    double residual=water+v.WaterMg-u.WaterMg;
                    if(!NearToe(residual,w/Math.E))throw new Exception("Residual loss mismatch");
                    After40+=residual;
                }
            }

            // Rebuild each foot from the actual synthetic impulses.
            // Pay one tick at a time and sum all earlier respiratory
            // contributions directly. No block or forecast state here.
            internal static void Verify(Balance record,RecontactReading left,RecontactReading right,int stop){
                var l=new LocalSupply();var r=new LocalSupply();
                var input=new double[250+stop+40];
                double paid=0,unit=.75*ReserveUnit;
                for(int t=1;t<=input.Length;t++){
                    double a=t<=250?PowerDraw(left.Low,left.High,t)/unit:0;
                    double b=t<=250?PowerDraw(right.Low,right.High,t)/unit:0;
                    input[t-1]=SupplyStep(ref l,ref r,a,b,.5,.25,Math.Exp(-1.0/32))*ReserveUnit;
                    paid+=input[t-1];
                    if(t<250)continue;
                    double pending=0;
                    for(int i=0;i<t;i++)pending+=.1875*input[i]*Math.Exp((i-t)/40.0);
                    double loss=.1875*paid-pending;
                    var value=record.AfterDraws.At(t-250);
                    if(!NearToe(record.Body.MetabolicJ.Value+value.InputJ,.5+paid)||
                        !NearToe(value.LeftDebtJ,l.Debt*unit)||!NearToe(value.RightDebtJ,r.Debt*unit)||
                        !NearToe(value.PendingMg,pending)||
                        !NearToe(record.Body.WaterChangeMg.Value+value.WaterMg,.125*paid-loss)||
                        !NearToe(record.Body.StoredJ.Value+value.HeatJ.Value,.1875+paid+unit*(l.Debt+r.Debt)-2*loss))
                        throw new Exception("Recovery differs from raw impulse history");
                }
            }

            internal void Report(int ms){
                Console.WriteLine("    Quiet compare {0} debt {1} mean/max wait {2:F4}/{3} larger/flip/up before/up after/multiple {4}/{5}/{6}/{7}/{8} initial {9:F6} end {10:F6} after40 {11:F6}",
                    ms,Longer,Wait/Count,Last,Larger,Reversed,InitiallyUp,FinallyUp,Multiple,
                    Initial*1e6/Count,AtFull*1e6/Count,After40*1e6/Count);
                if(example!=0)Console.WriteLine("    Quiet reversal {0} pair {1} gap {2:F6}/{3:F6} flip {4} stop {5}",
                    ms,example,1e6*from,1e6*to,crossing,cut);
            }
        }
    }
}
