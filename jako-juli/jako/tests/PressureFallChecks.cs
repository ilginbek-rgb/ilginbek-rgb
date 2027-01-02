using System;
using Ramp=Tunek.PlantarAfferents.PressureFall;
using Series=Tunek.HeatWaterBalance.FootSeries;
using Totals=Tunek.HeatWaterBalance.SignalTotals;

namespace Tunek
{
    public static partial class Checks
    {
        static Series FallSeries(PlantarAfferents pads,FootTransmission path,bool all,
            double share=0,double capacity=96){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            double scale=path==FootTransmission.Raw?0:.001;
            return new Series(pads,flux,.5,4,.5,.001,.002-scale,.0005,
                new HeatWaterBalance.SensoryReserve(capacity,2,.75),share,true,null,
                new HeatWaterBalance.RespiratoryLag(.1875,40),all,path,scale);
        }

        static bool SameFallTotals(Totals a,Totals b){
            return a.Emissions==b.Emissions&&a.Arrivals==b.Arrivals&&a.Relays==b.Relays&&
                NearToe(a.ReleaseWeight,b.ReleaseWeight);
        }

        // Recreate both pressure traces as actual input to an isolated
        // copy, through the ordinary sample ring. Use only its observed
        // per-channel signals and settle the remaining debt separately.
        static void ReplayFall(FootTransmission path,bool coupled,bool all,int hold,int fall,bool swap){
            var p=new PlantarAfferents(coupled);
            var series=FallSeries(p,path,all,.5);
            var x=new double[24];var y=new double[24];
            int cut=swap?311:81;
            for(int t=0;t<=cut;t++){
                for(int i=0;i<24;i++)x[i]=.53+.42*Math.Sin((t+7*i)*.013);
                p.Observe(t*.001,x);
                if(t>0&&t%89==0)series.Read(t*.001);
            }
            double now=cut*.001;
            var a=new Ramp(hold,fall);
            var b=new Ramp(0,fall==1?1:fall+3);
            int end=Math.Max(a.EndMs,b.EndMs);
            var before=series.Read(now);
            var result=series.IfPressureFalls(now,2,swap?b:a,swap?a:b).Value;
            if(p.ElapsedMs!=cut||result.ThroughMs!=cut||before!=series.Read(now)||
                !result.Equals(series.IfPressureFalls(now,2,swap?b:a,swap?a:b).Value))
                throw new Exception("Pressure query changed prior history");
            if(end==1){
                var sudden=series.IfUnloaded(now,2).Value;
                if(!SameFallTotals(sudden.Additional,result.Additional)||!sudden.Remaining.Equals(result.Remaining))
                    throw new Exception("One-tick fall differed from zero input");
            }
            int last=0,arrive=0,relay=0,down=0,up=0;
            var counted=new Totals();var after=new Totals();
            var closing=before;
            for(int i=1;i<=end+400;i++){
                for(int j=0;j<24;j++){
                    bool first=(j<12)^swap;
                    int delay=first?hold:0,length=first?fall:b.FallMs;
                    y[j]=x[j]*Math.Max(0,1.0-Math.Max(0,i-delay)/(double)length);
                }
                p.Observe((cut+i)*.001,y);
                for(int foot=0;foot<2;foot++)for(int c=0;c<(all?5:3);c++){
                    var w=p.FootTick(cut+i,foot,c,path);
                    counted.Add(w);
                    if(i>end)after.Add(w);
                    if(c==1)up+=w.Emitted;
                    if(c==2)down+=w.Emitted;
                    if(w.Emitted>0)last=i;
                    if(w.Arrivals>0)arrive=i;
                    if(w.RelayPulses>0)relay=i;
                }
                if(i%97==0||i==end+400)closing=series.Read((cut+i)*.001);
            }
            if(!SameFallTotals(counted,result.Additional)||!SameFallTotals(after,result.AfterBoth)||
                up!=result.Rising||down!=result.Falling||result.LastEmissionMs!=last||
                result.LastArrivalMs!=arrive||result.LastRelayMs!=relay||result.CheckedMs<Math.Max(end,Math.Max(arrive,relay))||
                result.CheckedMs>end+PlantarAfferents.FootTail.UnloadedLimitMs||
                counted.Arrivals-counted.Emissions!=before.Signals.Emissions-before.Signals.Arrivals)
                throw new Exception("Pressure or transmitter mismatch");
            double scale=path==FootTransmission.Raw?0:.001;
            var remainder=series.Outstanding((cut+end+400)*.001,2).Value;
            double elapsed=closing.Body.Seconds-before.Body.Seconds;
            var cost=result.Remaining;
            if(!NearToe(cost.InputJ,closing.Body.MetabolicJ.Value-before.Body.MetabolicJ.Value-2*elapsed+remainder.InputJ)||
                !NearToe(cost.HeatJ,closing.Body.StoredJ.Value-before.Body.StoredJ.Value-.75*elapsed+remainder.HeatJ)||
                !NearToe(cost.WaterMg,closing.Body.WaterChangeMg.Value-before.Body.WaterChangeMg.Value+remainder.WaterMg)||
                !NearToe(result.DrawJ,.75*(SkinClosure(closing,96,scale)-SkinClosure(before,96,scale))))
                throw new Exception("Unsettled energy, heat or water");
        }

        static void PressureFallChecks(){
            PadRollChecks();
            var p=new PlantarAfferents(true);var load=new double[24];
            var stream=FallSeries(p,FootTransmission.ActivityRecovery,true);
            var r=new Ramp(2,7);
            SetDigitLoad(load,0,1,.81);
            p.Observe(0,load);p.Observe(.001,load);
            var small=FallSeries(p,FootTransmission.ActivityRecovery,true,0,.012);
            if(!small.Read(.001).Signals.Equals(stream.Read(.001).Signals)||
                small.IfPressureFalls(.001,2,r,r).HasValue||stream.IfPressureFalls(.002,2,r,r).HasValue||
                stream.IfPressureFalls(.001,2,r,default(Ramp)).HasValue)
                throw new Exception("Reserve or opening guard");
            p.Observe(.0015,load);
            if(stream.IfPressureFalls(.0015,2,r,r).HasValue)throw new Exception("Partial tick");
            p.Clear();p.Observe(0,load);
            if(!p.ObserveBins(p.Generation,0,1,new[]{load})||stream.IfPressureFalls(.001,2,r,r).HasValue)
                throw new Exception("Bin mean treated as endpoint");
            p.Clear();
            if(stream.IfPressureFalls(.001,2,r,r).HasValue)throw new Exception("Expired input");
            int invalid=0;
            foreach(int n in new[]{-1,0,int.MaxValue}){
                try{new Ramp(1,n);}catch(ArgumentOutOfRangeException){invalid++;}
            }
            try{new Ramp(-1,1);}catch(ArgumentOutOfRangeException){invalid++;}
            Check(invalid==4,"Ayak basıncı için eksik uç, yarım adım, yetersiz rezerv ve geçersiz süre dışlanıyor");
            int count=0;
            foreach(FootTransmission path in Enum.GetValues(typeof(FootTransmission)))
            foreach(bool coupled in new[]{false,true})foreach(bool all in new[]{false,true})
            foreach(bool swap in new[]{false,true})foreach(int n in new[]{1,17,51}){
                ReplayFall(path,coupled,all,n==1?0:n==17?9:300,n,swap);count++;
            }
            Check(count==72,"İki ayağın farklı anlarda boşalması, son sinyal, enerji, ısı ve su 72 ayrı basınç kaydıyla uyuşuyor");
        }
    }
}
