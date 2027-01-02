using System;
using Ramp=Tunek.PlantarAfferents.PressureFall;
using Plan=Tunek.PlantarAfferents.PadRelease;
using Bill=Tunek.HeatWaterBalance.FootBalance;
using Totals=Tunek.HeatWaterBalance.SignalTotals;

namespace Tunek
{
    public static partial class Checks
    {
        static void CompareRoll(Bill projected,Bill read){
            var x=projected.Body;var y=read.Body;
            if(!SameFallTotals(projected.Signals,read.Signals)||projected.LastDrawMs!=read.LastDrawMs||
                projected.FullAgainMs!=read.FullAgainMs||!NearToe(projected.LeftMinimumJ,read.LeftMinimumJ)||
                !NearToe(projected.RightMinimumJ,read.RightMinimumJ)||!NearToe(projected.LeftDebtJ,read.LeftDebtJ)||
                !NearToe(projected.RightDebtJ,read.RightDebtJ)||!NearToe(projected.LeftDebtAreaJs,read.LeftDebtAreaJs)||
                !NearToe(projected.RightDebtAreaJs,read.RightDebtAreaJs)||!NearToe(projected.PendingBreathMg,read.PendingBreathMg)||
                !NearToe(x.MetabolicJ.Value,y.MetabolicJ.Value)||!NearToe(x.StoredJ.Value,y.StoredJ.Value)||
                !NearToe(x.WaterChangeMg.Value,y.WaterChangeMg.Value)||!NearToe(x.EvaporatedMg.Value,y.EvaporatedMg.Value)||
                !NearToe(x.HeatAreaJs.Value,y.HeatAreaJs.Value)||!NearToe(x.WaterAreaMgs.Value,y.WaterAreaMgs.Value))
                throw new Exception("Different pad release accounts");
        }

        // A second computation uses only the measured pressure path.
        // Generate the 24 samples from integer clocks without asking
        // either the plan or the detached terminal model for a value.
        static void ReplayPadRoll(int seed,FootTransmission path,bool all,bool coupled){
            var p=new PlantarAfferents(coupled);
            var series=FallSeries(p,path,all,.5);
            var rng=new Random(60085+seed);
            int cut=71+seed*3,last=0;
            var hold=new int[24];var length=new int[24];var ramps=new Ramp[24];
            var x=new double[24];var y=new double[24];
            for(int j=0;j<24;j++){
                hold[j]=rng.Next(0,51);length[j]=rng.Next(1,58);
                last=Math.Max(last,hold[j]+length[j]);
                ramps[j]=new Ramp(hold[j],length[j]);
            }
            var plan=Plan.From(ramps);
            Array.Clear(ramps,0,24);
            for(int i=0;i<=cut;i++){
                for(int j=0;j<24;j++)x[j]=.5+.35*Math.Sin(.03*(i+j*seed)+.26*j);
                p.Observe(.001*i,x);
            }
            double now=.001*cut;
            var opening=series.Read(now);
            var report=series.IfPressureFalls(now,2,plan).Value;
            int[] at={1,17,60,last,last+113,last+290,last+420};
            var expected=new Bill[at.Length];
            if(last<=60||plan.EndMs!=last||series.ProjectPadRelease(now,0,plan)!=opening)
                throw new Exception("Release anchor");
            for(int i=at.Length-1;i>=0;i--)expected[i]=series.ProjectPadRelease(now,at[i],plan);
            if(series.Read(now)!=opening||p.ElapsedMs!=cut||
                !series.IfPressureFalls(now,2,plan).Value.Equals(report))
                throw new Exception("Forecast modified its starting state");
            var totals=new Totals();var after=new Totals();
            int check=0;
            double scale=path==FootTransmission.Raw?0:.001;
            for(int t=1;t<=at[at.Length-1];t++){
                for(int j=0;j<24;j++)y[j]=x[j]*Math.Max(0,1.0-Math.Max(0,t-hold[j])/(double)length[j]);
                double time=(cut+t)*.001;
                p.Observe(time,y);
                for(int foot=0;foot<2;foot++)for(int c=0;c<(all?5:3);c++){
                    var row=p.FootTick(cut+t,foot,c,path);
                    totals.Add(row);
                    if(t>last)after.Add(row);
                }
                if(t!=at[check])continue;
                var bill=series.Read(time);
                CompareRoll(expected[check++],bill);
                SkinClosure(bill,96,scale);
            }
            var closing=series.Read((cut+last+420)*.001);
            double diff=SkinClosure(closing,96,scale)-SkinClosure(opening,96,scale);
            double input=opening.Body.MetabolicJ.Value-2*opening.Body.Seconds;
            if(check!=at.Length||!SameFallTotals(totals,report.Additional)||!SameFallTotals(after,report.AfterBoth)||
                !NearToe(report.DrawJ,diff*.75)||!NearToe(input+report.Remaining.InputJ,SkinClosure(closing,96,scale))||
                !NearToe(opening.Body.StoredJ.Value-.75*opening.Body.Seconds+report.Remaining.HeatJ,
                    .625*SkinClosure(closing,96,scale))||
                !NearToe(opening.Body.WaterChangeMg.Value+report.Remaining.WaterMg,-.0625*SkinClosure(closing,96,scale)))
                throw new Exception("Unsettled pad release");
        }

        static void PadRollChecks(){
            var p=new PlantarAfferents(true);var m=FallSeries(p,FootTransmission.ActivityRecovery,true);
            var x=new double[24];var ramps=new Ramp[24];
            for(int i=0;i<24;i++){x[i]=.6;ramps[i]=new Ramp(0,16);}
            var plan=Plan.From(ramps);
            ramps[3]=default(Ramp);
            if(Plan.From(null)!=null||Plan.From(ramps)!=null||Plan.From(new Ramp[23])!=null||
                Plan.From(new Ramp[25])!=null||Plan.Feet(ramps[3],ramps[0])!=null)throw new Exception("Incomplete schedule");
            p.Observe(0,x);p.Observe(.001,x);
            var small=FallSeries(p,FootTransmission.ActivityRecovery,true,0,.001);
            if(m.ProjectPadRelease(.001,1,null)!=null||m.IfPressureFalls(.001,2,null).HasValue||
                small.ProjectPadRelease(.001,100,plan)!=null||small.IfPressureFalls(.001,2,plan).HasValue)
                throw new Exception("Unknown pressure or exhausted inventory");
            CompareRoll(m.ProjectPadRelease(.001,125,plan),m.ProjectRelease(.001,125,16));
            if(!m.IfPressureFalls(.001,2,plan).Equals(m.IfPressureFalls(.001,2,ramps[1],ramps[2])))
                throw new Exception("Per-foot compatibility");
            p.Observe(.0015,x);
            if(m.ProjectPadRelease(.0015,8,plan)!=null||m.IfPressureFalls(.0015,2,plan).HasValue)
                throw new Exception("Partial tick");
            p.Clear();p.Observe(0,x);
            if(!p.ObserveBins(p.Generation,0,1,new[]{x})||m.ProjectPadRelease(.001,1,plan)!=null||
                m.IfPressureFalls(.001,2,plan).HasValue)throw new Exception("Mean is not an endpoint");
            bool rejected=false;
            try{m.ProjectPadRelease(.001,-1,plan);}catch(ArgumentOutOfRangeException){rejected=true;}
            Check(rejected,"Eksik, geçersiz ve yarım ölçümler eleniyor. Tekdüze basınç düşüşü önceki sonucu koruyor");
            int count=0;
            foreach(FootTransmission path in Enum.GetValues(typeof(FootTransmission)))
            foreach(bool coupled in new[]{false,true})foreach(bool all in new[]{false,true})
            for(int seed=1;seed<=4;seed++){ReplayPadRoll(seed,path,all,coupled);count++;}
            Check(count==48,"24 ayrı basınç eğrisi · 48 doğrudan kayıtta 336 ara hesap ve son enerji, ısı ve su dengesi eşleşiyor");
            PadRollStudy();
        }
    }
}
