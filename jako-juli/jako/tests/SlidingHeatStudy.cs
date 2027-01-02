using System;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Balance=Tunek.HeatWaterBalance.FootBalance;

namespace Tunek
{
    public static partial class Checks
    {
        // Hold the normal impact, material coordinate and clock fixed.
        // Compare only the tangential entry forecast and its update.
        sealed class SlidingHeatStudy {
            readonly int[] changes=new int[512];
            readonly int[] reversals=new int[4];
            int total,sameTraffic,hidden,large,settled,retained,example;
            double sumSignal,sumSlip,sumWater,strongest;
            double[] values;
            static int Sign(double d){return Math.Abs(d)<1e-10?0:Math.Sign(d);}
            internal void Note(int k,Record planned,Record updated,Power law,Balance a){
                var b=ContactBill(updated,Source.Combined,law);
                var x=ContactBill(planned,Source.Combined,law,heatShare:.25);
                var y=ContactBill(updated,Source.Combined,law,heatShare:.25);
                CheckSlidingBudget(planned,a,x,.25);
                CheckSlidingBudget(updated,b,y,.25);
                double signal=b.Body.StoredJ.Value-a.Body.StoredJ.Value;
                double combined=y.Body.StoredJ.Value-x.Body.StoredJ.Value;
                double slip=updated.SlidingLoss(250)-planned.SlidingLoss(250);
                double input=b.Body.MetabolicJ.Value-a.Body.MetabolicJ.Value;
                double water=b.Body.WaterChangeMg.Value-a.Body.WaterChangeMg.Value;
                var afterA=PhaseComparison.Cost(a);var afterB=PhaseComparison.Cost(b);
                var afterX=PhaseComparison.Cost(x);var afterY=PhaseComparison.Cost(y);
                double late=afterB[1]-afterA[1],lateBoth=afterY[1]-afterX[1];
                if(!NearToe(combined-signal,.25*slip)||!NearToe(lateBoth-late,.25*slip)||
                    !NearToe(afterB[0]-afterA[0],afterY[0]-afterX[0])||
                    !NearToe(afterB[2]-afterA[2],afterY[2]-afterX[2]))
                    throw new Exception("Sliding heat leaked into signalling costs");
                total++;
                sumSignal+=Math.Abs(signal);sumSlip+=Math.Abs(.25*slip);sumWater+=Math.Abs(water);
                int p=Sign(signal),q=Sign(combined);
                changes[k]=5+3*p+q;
                if(p==0&&q!=0)hidden++;
                bool same=true;
                for(int t=1;t<=250&&same;t++)
                    same=SameContactTick(planned.Read(t,Source.Combined),updated.Read(t,Source.Combined));
                if(same&&q!=0){
                    if(p!=0)throw new Exception("Equal traffic changed heat");
                    sameTraffic++;
                }
                // The direct heat contribution is affine in the chosen
                // fraction. Only the quarter-share column uses a new replay.
                double[] fractions={.1,.25,.5,1};
                for(int i=0;i<fractions.Length;i++)
                    if(p*Sign(signal+fractions[i]*slip)<0)reversals[i]++;
                bool later=Sign(late)*Sign(lateBoth)<0;
                if(later)settled++;
                if(p*q<0){
                    if(later&&Sign(late)==p)retained++;
                    double scale=Math.Min(Math.Abs(signal),Math.Abs(combined));
                    if(scale>=.00001)large++;
                    if(scale>strongest){
                        strongest=scale;example=k;
                        values=new[]{1000*signal,250*slip,1000*combined,1000*input,1e6*water,
                            -signal/slip,1000*late,1000*lateBoth};
                    }
                }
            }
            internal void Report(int samples,SlidingHeatStudy coarse){
                int stable=0;
                if(coarse!=null)for(int i=0;i<total;i++)
                    if((changes[i]==3||changes[i]==7)&&coarse.changes[i]==changes[i])stable++;
                Console.WriteLine("    Slip heat {0} n {1} flips {2} stable {3} large {4} hidden {5} identical {6} after {7} retained {8}",
                    samples,total,string.Join(",",reversals),stable,large,hidden,sameTraffic,settled,retained);
                Console.WriteLine("    Slip heat {0} mean absolute mJ/kg signal {1:F7} sliding {2:F7} water ng/kg {3:F7}",
                    samples,1000*sumSignal/total,1000*sumSlip/total,1e6*sumWater/total);
                if(values!=null)Console.WriteLine("    Slip heat {0} pair {1} signal slip both input water fraction settled settledBoth {2}",
                    samples,example,string.Join(" ",values));
                if(total!=512||reversals[0]>reversals[1]||reversals[1]>reversals[2]||reversals[2]>reversals[3])
                    throw new Exception("Invalid sensitivity comparison");
                if(coarse!=null)Check(stable>0&&large>0&&sumSignal>0&&sumSlip>0&&sumWater>0,
                    "Yalnız teğetsel giriş hızı değiştiğinde kayma ısısı bazı temaslarda toplam ısı farkının işaretini değiştiriyor");
            }
        }
    }
}
