using System;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Account=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.RecoveryAccount;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;

namespace Tunek
{
    public static partial class Checks
    {
        // Same forecast and revised approach as the impact comparison.
        // The release price is fixed. Vary only the time of its draw.
        sealed class ContactRefillStudy {
            const int Runs=512;
            readonly int[,] sign=new int[Runs,8];
            readonly int[] changed=new int[8];
            readonly int[] repeat=new int[Runs];
            int total,smaller,larger,example,checkedPhases,persistent;
            double timing,peak,energy,heat,water,pending,worst;
            double[] values;

            static double[] Snapshot(Account a){
                var b=a.Balance;
                if(b.Signals.Emissions!=b.Signals.Arrivals)throw new Exception("Unobserved arrivals");
                return new[]{b.LeftMinimumJ,b.Body.MetabolicJ.Value,b.Body.StoredJ.Value,b.Body.WaterChangeMg.Value};
            }
            // Conditional on paying for the remaining work, restoring
            // the reserve and completing respiratory evaporation.
            static double[] Finish(Account a){
                var b=a.Balance;
                var due=HeatWaterBalance.OutstandingCost.From(b.LeftDebtJ,b.PendingBreathMg,
                    shearSupply,shearLag,4,.5,2,a.PendingJ).Value;
                return new[]{b.Body.MetabolicJ.Value+due.InputJ,b.Body.StoredJ.Value+due.HeatJ,
                    b.Body.WaterChangeMg.Value+due.WaterMg};
            }
            double[][] Read(Record r,Power power){
                var readings=new double[3][];
                var before=RecoveryBill(r,power,0,mechanical:true);
                var settled=Finish(before);
                readings[0]=Snapshot(before);
                for(int j=1;j<=2;j++){
                    var after=RecoveryBill(r,power,.5*j,mechanical:true);
                    SameRefillTraffic(before.Balance,after.Balance);
                    var end=Finish(after);
                    for(int i=0;i<3;i++)worst=Math.Max(worst,Math.Abs(end[i]-settled[i]));
                    var s=readings[j]=Snapshot(after);
                    if(j==1)continue;
                    double diff=s[0]-readings[0][0];
                    if(diff < -1e-10)smaller++;
                    if(diff > 1e-10)larger++;
                    pending+=after.PendingJ;
                    peak+=Math.Abs(diff);
                    energy+=Math.Abs(s[1]-readings[0][1]);
                    heat+=Math.Abs(s[2]-readings[0][2]);
                    water+=Math.Abs(s[3]-readings[0][3]);
                }
                return readings;
            }

            // Shift the observation clock for both versions together.
            // Only retest full-share reserve reversals on the fine grid.
            internal void Shift(int k,Motion planned,Motion observed,double onset,double phase,
                int samples,double gain,Power power){
                if(samples!=256||sign[k,4]==0)return;
                checkedPhases++;
                for(int j=1;j<=3;j++){
                    var a=ContactSample(planned,onset+.25*j,phase,samples,gain);
                    var b=ContactSample(observed,onset+.25*j,phase,samples,gain);
                    Func<double,double> delta=share=>
                        RecoveryBill(b,power,share).Balance.LeftMinimumJ-RecoveryBill(a,power,share).Balance.LeftMinimumJ;
                    if(sign[k,4]*delta(1)>1e-10&&sign[k,4]*delta(0)< -1e-10)repeat[k]++;
                }
                if(repeat[k]==3)persistent++;
            }
            internal void Note(int k,Record planned,Record observed,Power power){
                var a=Read(planned,power);var b=Read(observed,power);
                total++;
                for(int i=0;i<4;i++){
                    double initial=b[0][i]-a[0][i];
                    for(int j=1;j<=2;j++){
                        double next=b[j][i]-a[j][i];
                        if(Math.Min(Math.Abs(initial),Math.Abs(next))<=1e-10||
                            Math.Sign(initial)==Math.Sign(next))continue;
                        int slot=4*(j-1)+i;
                        sign[k,slot]=Math.Sign(next);changed[slot]++;
                        if(slot!=4)continue;
                        double rank=Math.Min(Math.Abs(initial),Math.Abs(next));
                        if(rank<=timing)continue;
                        timing=rank;example=k;
                        values=new[]{1000*a[0][0],1000*b[0][0],1000*a[1][0],1000*b[1][0],
                            1000*a[2][0],1000*b[2][0],1e6*(b[0][2]-a[0][2]),1e6*(b[2][2]-a[2][2]),
                            1e6*(b[0][3]-a[0][3]),1e6*(b[2][3]-a[2][3])};
                    }
                }
            }
            internal void Report(int samples,ContactRefillStudy coarse){
                var stable=new int[8];
                if(coarse!=null)for(int k=0;k<Runs;k++)for(int i=0;i<8;i++)
                    if(sign[k,i]!=0&&sign[k,i]==coarse.sign[k,i])stable[i]++;
                double n=2.0*total;
                Console.WriteLine("    Terminal grid {0} n {1} lower {2} higher {3} worst {4:E6} shifts {5} persistent {6} example repeats {7}",
                    samples,n,smaller,larger,worst,checkedPhases,persistent,repeat[example]);
                Console.WriteLine("    Terminal grid {0} mean mJ/kg reserve {1:F7} input {2:F7} stored {3:F7} ng/kg water {4:F7} mJ/kg due {5:F7}",
                    samples,1000*peak/n,1000*energy/n,1000*heat/n,1e6*water/n,1000*pending/n);
                Console.WriteLine("    Terminal grid {0} flips reserve input heat water half then full {1} stable {2}",
                    samples,string.Join(" ",changed),string.Join(" ",stable));
                if(values!=null)Console.WriteLine("    Terminal grid {0} example {1} mJ/kg pairs, heat uJ/kg, water ng/kg {2}",
                    samples,example,string.Join(" ",values));
                if(coarse!=null)Check(total==Runs&&worst<1e-10&&coarse.worst<1e-10&&smaller>0&&
                    checkedPhases==changed[4]&&stable[4]>0&&pending>0&&heat>0&&water>0,
                    "Sinaps yenilenmesi sırasında ödeme, temasın ilk enerji ihtiyacını değiştirebiliyor. Geciken iş ve solunum eklenince toplamlar korunuyor");
            }
        }
    }
}
