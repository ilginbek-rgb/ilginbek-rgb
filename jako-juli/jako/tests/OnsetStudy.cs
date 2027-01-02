using System;
using Clock=Tunek.HeatWaterBalance.ShearTrace.ContactClock;
using Account=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.RecoveryAccount;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        static void OnsetChecks(){
            var law=new Power(.25,32,FootTickJ);
            var held=new Motion(new Impact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2),-12,Motion.DriveLimit.HoldEnd);
            Func<double,Account> play=t=>RecoveryBill(ContactSample(held,t,.25,64,1),law,1,mechanical:true);
            Func<Account,double?> peak=x=>x.Balance.LeftMinimumJ;
            var nominal=Clock.Sample(128,1,play);
            int bad=0,calls=0;
            foreach(double onset in new[]{.374,249.625,double.NaN,double.NegativeInfinity})
                try{Clock.Sample(onset,4,play);}catch(ArgumentOutOfRangeException){bad++;}
            try{Clock.Sample(90,0,play);}catch(ArgumentOutOfRangeException){bad++;}
            var a=Clock.Sample(128,4,t=>{
                if(t!=127.625+.25*calls++)throw new Exception("Wrong onset");
                return play(t);
            });
            var b=Clock.Sample(128.1875,4,play);
            try{a.ChangeTo(nominal,peak);}catch(ArgumentException){bad++;}
            var change=a.ChangeTo(b,peak).Value;
            var reverse=b.ChangeTo(a,peak).Value;
            var zero=a.ChangeTo(a,peak).Value;
            var raw=new double[4];
            double mean=0,mag=0;
            for(int j=0;j<4;j++){
                double t=127.625+j*.25;
                raw[j]=play(t+.1875).Balance.LeftMinimumJ-play(t).Balance.LeftMinimumJ;
                mean+=raw[j]/4;mag+=Math.Abs(raw[j])/4;
            }
            Array.Sort(raw);
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            flux.DryOutW=null;
            var unknown=Clock.Sample(128,4,t=>t!=128.125?play(t):ContactSample(held,t,.25,64,1).Account(
                HeatWaterBalance.ShearTrace.ContactTrace.Source.Combined,0,flux,.5,4,.5,ReserveUnit,ReserveUnit,
                .5*ReserveUnit,ReserveUnit,shearSupply,shearLag,law,1,.25,true));
            var missing=a.ChangeTo(unknown,x=>x.Balance.Body.StoredJ);
            Check(calls==4&&bad==6&&!missing.HasValue&&Clock.Sample(128,4,t=>t==128.125?null:play(t))==null&&
                a.ChangeTo(unknown,peak).Value.MeanMagnitude==0&&a.ChangeTo(unknown,x=>x.Balance.Body.WaterChangeMg).HasValue&&
                change.Maximum==raw[3]&&change.Minimum==raw[0]&&change.Maximum>change.Minimum&&
                NearToe(change.Mean,mean)&&NearToe(change.MeanMagnitude,mag)&&zero.MeanMagnitude==0&&
                reverse.Mean== -change.Mean&&reverse.Maximum== -change.Minimum&&reverse.MeanMagnitude==change.MeanMagnitude,
                "Aynı saat kaymasındaki temaslar eşleşiyor. Eksik veri sıfır sayılmıyor ve çözülemeyen temas atlanmıyor");
            // A shift by one midpoint spacing permutes the alignments.
            // One sample rolls forward by a whole tick. On this early
            // contact all pulses arrive and the peak has passed, but
            // that sample has one less tick of recovery at 250 ms.
            var shifted=Clock.Sample(128.25,4,play);
            var one=play(127.625);var late=play(128.625);
            var due=a.ChangeTo(shifted,x=>x.PendingJ).Value;
            var reserve=a.ChangeTo(shifted,peak).Value;
            var traffic=a.ChangeTo(shifted,x=>x.Balance.Signals.Arrivals).Value;
            Check(reserve.StrictSign(0)==0&&Math.Abs(reserve.Mean)<1e-12&&reserve.MeanMagnitude>1e-10&&traffic.Mean==0&&
                due.Mean>0&&NearToe(4*due.Mean,late.PendingJ-one.PendingJ),
                "Bir örnek aralığı ötelenince ortalama sinyal sayısı ve en yüksek ihtiyaç korunuyor. Dönem sonundaki eksik yenilenme ayrıca ölçülüyor");
        }

        // A: forecast. B: revised velocities and wood, original time.
        // C: revised velocities, wood and time. B and C have identical
        // mechanical trajectories after first touch. No continued drive.
        sealed class OnsetStudy {
            static readonly Func<Account,double?>[] channels={
                a=>a.Balance.LeftMinimumJ,a=>a.Balance.Body.MetabolicJ,
                a=>a.Balance.Body.StoredJ,a=>a.Balance.Body.WaterChangeMg,
                a=>a.PendingJ,a=>a.Balance.Signals.Arrivals,a=>a.Balance.Signals.Relays
            };
            const double tolerance=1e-10;
            sealed class Grid {
                internal readonly int Count;
                internal readonly int[] both=new int[channels.Length],uniform=new int[channels.Length];
                internal readonly double[] mean=new double[channels.Length],magnitude=new double[channels.Length];
                internal int opposite,stable,oppositeClock;
                internal Grid(int n){Count=n;}
                internal Clock.Difference Note(Clock forecast,Clock prior,Clock actual,Clock.Difference? single){
                    var all=forecast.ChangeTo(actual,channels[0]).Value;
                    if(single.HasValue&&Opposite(all.Mean,single.Value.Mean))opposite++;
                    if(all.StrictSign(tolerance)!=0)stable++;
                    for(int i=0;i<channels.Length;i++){
                        var diff=prior.ChangeTo(actual,channels[i]).Value;
                        if(diff.Minimum< -tolerance&&diff.Maximum>tolerance)both[i]++;
                        if(diff.StrictSign(tolerance)!=0)uniform[i]++;
                        mean[i]+=Math.Abs(diff.Mean);magnitude[i]+=diff.MeanMagnitude;
                        if(i!=0)continue;
                        var partial=forecast.ChangeTo(prior,channels[i]).Value;
                        if(Opposite(all.Mean,partial.Mean))oppositeClock++;
                        if(!NearToe(all.Mean,partial.Mean+diff.Mean))throw new Exception("Unpaired phase means");
                    }
                    return all;
                }
                static bool Opposite(double x,double y){
                    return Math.Min(Math.Abs(x),Math.Abs(y))>tolerance&&Math.Sign(x)!=Math.Sign(y);
                }
                internal void Report(int n){
                    Console.WriteLine("    Onset {0} phases full strict {1} vs single opposite {2} vs old time opposite {3} timing both {4} uniform {5}",
                        Count,stable,opposite,oppositeClock,string.Join(" ",both),string.Join(" ",uniform));
                    Console.WriteLine("    Onset {0} timing abs mean {1} mean abs {2}",Count,
                        string.Join(" ",Scaled(mean,n)),string.Join(" ",Scaled(magnitude,n)));
                }
                static string[] Scaled(double[] values,int n){
                    var result=new string[channels.Length];
                    for(int i=0;i<result.Length;i++)result[i]=(values[i]/n*(i<5?1e6:1)).ToString("F5");
                    return result;
                }
            }

            // Use 128 for the denser independent midpoint grid.
            const int FineCount=32;
            readonly Grid[] grids={new Grid(1),new Grid(8),new Grid(FineCount)};
            readonly ContactTailStudy[] tails={new ContactTailStudy(1),new ContactTailStudy(8)};
            int total,earlier,example;
            double shift,widest;
            double[] best;
            internal void Note(int k,Impact planned,Impact observed,double time,double corrected,double phase,
                double patch,int samples,double gain,Power power){
                var before=new Motion(planned,0);var after=new Motion(observed,0);
                foreach(var tail in tails)tail.Note(k,before,after,time,corrected,phase,patch,samples,gain,power);
                total++;shift+=Math.Abs(time-corrected);
                if(corrected<time)earlier++;
                Func<Motion,double,double,Account> play=(motion,t,p)=>
                    RecoveryBill(ContactSample(motion,t,p,samples,gain),power,1,mechanical:true);
                Clock.Difference? single=null;
                foreach(var grid in grids){
                    var a=Clock.Sample(128+time,grid.Count,t=>play(before,t,phase));
                    var b=Clock.Sample(128+time,grid.Count,t=>play(after,t,patch));
                    var c=Clock.Sample(128+corrected,grid.Count,t=>play(after,t,patch));
                    var all=grid.Note(a,b,c,single);
                    if(!single.HasValue)single=all;
                    if(grid.Count!=FineCount)continue;
                    var diff=b.ChangeTo(c,channels[0]).Value;
                    double span=diff.Maximum-diff.Minimum;
                    if(span<=widest)continue;
                    widest=span;example=k;
                    best=new[]{1000*(corrected-time),1e6*diff.Minimum,1e6*diff.Maximum,1e6*diff.Mean,
                        1e6*single.Value.Mean,1e6*all.Mean,1e6*all.Minimum,1e6*all.Maximum};
                }
            }
            internal void Report(double acceleration){
                foreach(var tail in tails)tail.Report(acceleration);
                Console.WriteLine("    Onset a {0} n {1} earlier {2} mean us {3:F4} example {4} time us timing min/max/mean full single/mean/min/max uJ/kg {5}",
                    acceleration,total,earlier,1000*shift/total,example,string.Join(" ",best));
                foreach(var grid in grids)grid.Report(total);
                var fine=grids[2];
                Check(total==64&&earlier>0&&earlier<total&&fine.both[0]>0&&fine.both[5]>0&&
                    fine.stable>0&&fine.stable<total&&fine.opposite>0&&fine.magnitude[0]>fine.mean[0]&&
                    fine.magnitude[2]>0&&fine.magnitude[3]>0&&fine.magnitude[4]>0,
                    acceleration+" · İlk temas anının düzeltilmesi, aynı hız ve yüzeyde bile sinir sinyalini ve enerji hesabını etkileyebiliyor");
            }
        }
    }
}
