using System;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Account=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.RecoveryAccount;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;

namespace Tunek
{
    public static partial class Checks
    {
        // Use the two actual signal histories to locate the first common
        // tick at or after both contacts and both final emissions. This
        // retrospective cut is not a forecast of the last emission.
        sealed class ContactTailStudy {
            static int Last(Record r,Motion m,double onset){
                int last=(int)Math.Ceiling(onset+1000*m.Contact.Normal.Duration);
                for(int t=250;t>last;t--)if(r.Read(t,Record.Source.Combined).Emitted!=0)return t;
                return last;
            }

            // Compare a full earlier contact with an identical contact
            // moved to the end of the window and then continued. Subtract
            // the extra resting interval. Its net water change is zero.
            double worst;
            void Compare(Account original,Account extended,int shift){
                var a=original.Balance;var b=extended.Balance;
                if(a.Signals.Emissions!=b.Signals.Emissions||a.Signals.Arrivals!=b.Signals.Arrivals||
                    a.Signals.Relays!=b.Signals.Relays||extended.InTransit!=0)
                    throw new Exception("Traffic changed across contact boundary");
                double dt=shift*.001;
                foreach(double diff in new[]{b.Signals.ReleaseWeight-a.Signals.ReleaseWeight,
                    b.LeftMinimumJ-a.LeftMinimumJ,b.LeftDebtJ-a.LeftDebtJ,
                    b.LeftDebtAreaJs-a.LeftDebtAreaJs,b.PendingBreathMg-a.PendingBreathMg,
                    extended.PendingJ-original.PendingJ,b.Body.MetabolicJ.Value-a.Body.MetabolicJ.Value-2*dt,
                    b.Body.StoredJ.Value-a.Body.StoredJ.Value-.75*dt,
                    b.Body.WaterChangeMg.Value-a.Body.WaterChangeMg.Value})
                    worst=Math.Max(worst,Math.Abs(diff));
            }
            static double[] Diff(Account planned,Account observed){
                var a=planned.Balance;var b=observed.Balance;
                return new[]{b.LeftMinimumJ-a.LeftMinimumJ,b.Body.MetabolicJ.Value-a.Body.MetabolicJ.Value,
                    b.Body.StoredJ.Value-a.Body.StoredJ.Value,b.Body.WaterChangeMg.Value-a.Body.WaterChangeMg.Value};
            }
            readonly int[] later={32,128,512};
            readonly int[,] changed=new int[3,4];
            readonly int[] any=new int[4],every=new int[4];
            readonly int grid;
            internal ContactTailStudy(int count){grid=count;}
            int pairs,queued,relayed,grew,low=250,high;
            long waiting;
            double largest;
            int example;
            double[] course;

            internal void Note(int k,Motion planned,Motion observed,double time,double corrected,double phase,
                double patch,int samples,double gain,Power power){
                // A shared shift for both trajectories. Recalculate the
                // common cut at each alignment since final firing can move.
                int union=0,intersection=15;
                for(int i=0;i<grid;i++){
                    double shift=(2.0*i+1-grid)/(2*grid);
                    int flips=Measure(k,planned,observed,time+shift,corrected+shift,phase,patch,samples,gain,power);
                    union|=flips;intersection&=flips;
                }
                for(int i=0;i<any.Length;i++){
                    if((union&(1<<i))!=0)any[i]++;
                    if((intersection&(1<<i))!=0)every[i]++;
                }
            }

            int Measure(int k,Motion planned,Motion observed,double time,double corrected,double phase,
                double patch,int samples,double gain,Power power){
                var before=ContactSample(planned,time,phase,samples,gain);
                var after=ContactSample(observed,corrected,patch,samples,gain);
                int t=Math.Max(Last(before,planned,time),Last(after,observed,corrected));
                if(t<=0||t>=250)throw new Exception("No room for continuation");
                int shift=250-t;
                low=Math.Min(low,t);high=Math.Max(high,t);pairs++;
                var first=ContactSample(planned,time+shift,phase,samples,gain);
                var second=ContactSample(observed,corrected+shift,patch,samples,gain);
                Func<Record,int,Account> read=(r,ms)=>RecoveryBill(r,power,1,mechanical:true,afterInputMs:ms);
                Compare(read(before,0),read(first,shift),shift);
                Compare(read(after,0),read(second,shift),shift);

                var a=read(first,0);var b=read(second,0);
                var start=Diff(a,b);
                var row=new double[4];
                row[0]=start[0];
                foreach(var q in new[]{a,b}){
                    if(q.InTransit>0)queued++;
                    waiting+=q.InTransit;
                }
                int flips=0;
                for(int i=0;i<later.Length;i++){
                    var x=read(first,later[i]);var y=read(second,later[i]);
                    if(x.InTransit!=0||y.InTransit!=0||
                        x.Balance.Signals.Emissions!=a.Balance.Signals.Emissions||
                        y.Balance.Signals.Emissions!=b.Balance.Signals.Emissions)
                        throw new Exception("Queued signals did not settle");
                    if(i==0){
                        if(x.Balance.Signals.Relays>a.Balance.Signals.Relays)relayed++;
                        if(y.Balance.Signals.Relays>b.Balance.Signals.Relays)relayed++;
                    }
                    if(i==later.Length-1){
                        if(x.Balance.LeftMinimumJ>a.Balance.LeftMinimumJ+1e-10)grew++;
                        if(y.Balance.LeftMinimumJ>b.Balance.LeftMinimumJ+1e-10)grew++;
                    }
                    var end=Diff(x,y);
                    row[i+1]=end[0];
                    for(int j=0;j<end.Length;j++){
                        if(Math.Min(Math.Abs(start[j]),Math.Abs(end[j]))<=1e-10||
                            Math.Sign(start[j])==Math.Sign(end[j]))continue;
                        changed[i,j]++;
                        if(i==later.Length-1)flips|=1<<j;
                        if(i==later.Length-1&&j==0){
                            double score=Math.Min(Math.Abs(start[j]),Math.Abs(end[j]));
                            if(score>largest){largest=score;example=k;course=row;}
                        }
                    }
                }
                return flips;
            }

            internal void Report(double acceleration){
                Console.WriteLine("    Tail {0} pairs {1} cuts {2}..{3} queued {4} impulses {5} later relay {6} larger minimum {7} worst {8:E6}",
                    acceleration,pairs,low,high,queued,waiting,relayed,grew,worst);
                for(int i=0;i<later.Length;i++)
                    Console.WriteLine("    Tail {0} after {1} signs {2} {3} {4} {5}",
                        acceleration,later[i],changed[i,0],changed[i,1],changed[i,2],changed[i,3]);
                Console.WriteLine("    Tail {0} grid {1} any {2} every {3}",
                    acceleration,grid,string.Join(" ",any),string.Join(" ",every));
                if(grid==1&&course!=null)Console.WriteLine("    Tail {0} example {1} reserve uJ/kg {2:F4} {3:F4} {4:F4} {5:F4}",
                    acceleration,example,1e6*course[0],1e6*course[1],1e6*course[2],1e6*course[3]);
                Check(pairs==64*grid&&queued>0&&waiting>=queued&&relayed>0&&grew>0&&grew<2*pairs&&worst<1e-10,
                    acceleration+" · "+grid+" örnekleme anında son atımdan sonra geçişteki sinyaller, enerji, ısı ve su kesintisiz hesapla uyuşuyor");
            }
        }
    }
}
