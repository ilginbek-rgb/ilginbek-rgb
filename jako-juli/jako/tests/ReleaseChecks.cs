using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] PulseStrengths(int[] sent){
            var cell=new PlantarAfferents.Synapse();
            int emitted=0,arrived=0;
            var weights=new double[sent.Length];
            for(int t=0;t<=sent[sent.Length-1]+PlantarAfferents.DelayMs;t++){
                bool pulse=emitted<sent.Length&&sent[emitted]==t;
                if(pulse)emitted++;
                double w=cell.Advance(pulse);
                if(cell.WeightedConductance<0||cell.WeightedConductance>cell.Conductance+1e-12)
                    throw new Exception("Invalid weighted conductance");
                if(w==0)continue;
                if(t!=sent[arrived]+PlantarAfferents.DelayMs||!(w>0&&w<=1))
                    throw new Exception("Delivery time or weight");
                weights[arrived++]=w;
            }
            if(arrived!=sent.Length)throw new Exception("Lost arrival");
            return weights;
        }
        static double[][] ReleaseRows(){
            var rows=new List<double[]>();
            int group=0;
            foreach(var train in new[]{new[]{0,10,20,30,40,50},new[]{0,40,80,120,160,200},new[]{0,10,20,180,190,200}}){
                int[] sent=new int[7];train.CopyTo(sent,0);
                sent[6]=train[5]+250;
                var weights=PulseStrengths(sent);
                for(int i=0;i<sent.Length;i++)
                    rows.Add(new[]{(double)group,i+1,sent[i]+PlantarAfferents.DelayMs,weights[i]});
                group++;
            }
            return rows.ToArray();
        }
        static double[][] RecoveryRows(){
            var rows=new List<double[]>();
            foreach(int spacing in new[]{5,20}){
                int[] sent=new int[11];
                for(int i=0;i<10;i++)sent[i]=i*spacing;
                foreach(int gap in new[]{10,25,50,75,100,150,250,500}){
                    // Every delay gets a fresh copy. Probes cannot alter later probes.
                    sent[10]=sent[9]+gap;
                    var w=PulseStrengths(sent);
                    var alt=new PlantarAfferents.ActivityRecovery();
                    var control=new PlantarAfferents.ActivityRecovery();
                    double tenth=0,next=0;
                    for(int i=0;i<sent.Length;i++){
                        long at=sent[i]+PlantarAfferents.DelayMs;
                        if(Math.Abs(control.Receive(at,0)-w[i])>1e-12)throw new Exception("Zero gain");
                        next=alt.Receive(at,PlantarAfferents.ActivityRecovery.ExampleGain);
                        if(i==9)tenth=next;
                    }
                    rows.Add(new[]{(double)spacing,gap,w[9],w[10],tenth,next});
                }
            }
            return rows.ToArray();
        }
        // Synthetic inputs per reference kg. No conversion from pet reserves.
        static BodyFlux SensoryFlux(){
            return new BodyFlux{WorkOutW=.25,DryOutW=.5,EvaporationMgPerSec=.25,
                LatentJPerMg=2,OtherLossMgPerSec=0,DrinkingMgPerSec=0,FoodWaterMgPerSec=0};
        }
        static double[][] SensoryBudgetRows(){
            var rows=new List<double[]>();
            foreach(bool together in new[]{true,false}){
                var p=new double[PlantarAfferents.Pads];
                p[0]=p[together?1:3]=.8;
                var pads=new PlantarAfferents();
                var slower=new PlantarAfferents();
                for(int t=0;t<=1000;t+=25){
                    pads.Observe(t*.001,p);
                    pads.Observe(t*.001,p);
                    if(t%50==0)slower.Observe(t*.001,p);
                    if(t==0||t%250!=0)continue;
                    var w=pads.ReleaseAt(t*.001,0,0).Value;
                    var slow=slower.ReleaseAt(t*.001,0,0).Value;
                    if(!slow.Equals(w)||pads.ReleaseAt(t*.001,1,0).Value.Emitted!=0)
                        throw new Exception("Emission sampling");
                    foreach(bool activity in new[]{false,true}){
                        var b=HeatWaterBalance.SensoryWindow(w,activity,SensoryFlux(),.5,4,.5,
                            1.0/4096,2.0/4096,4.0/4096,12.0/4096);
                        rows.Add(new[]{(double)t,together?1:0,activity?1:0,w.Emitted,w.Arrivals,
                            activity?w.ActivitySum:w.Sum,activity?w.ActivityPulses:w.RelayPulses,
                            b.MetabolicJ.Value,b.StoredJ.Value,b.MetabolicWaterMg.Value,b.WaterChangeMg.Value});
                    }
                }
                if(pads.ReleaseAt(1.126,0,0).HasValue)throw new Exception("Stale window");
            }
            return rows.ToArray();
        }
        static HeatWaterBalance.SensorySeries SeriesFor(PlantarAfferents pads,bool activity=false,bool full=false,int foot=0){
            return new HeatWaterBalance.SensorySeries(pads,foot,0,activity,SensoryFlux(),.5,4,.5,
                1.0/4096,2.0/4096,full?4.0/4096:0,full?12.0/4096:0);
        }
        static double[][] OverlapBudgetRows(){
            var rows=new List<double[]>();
            var p=new double[PlantarAfferents.Pads];p[0]=p[1]=.8;
            foreach(bool activity in new[]{false,true})foreach(bool full in new[]{false,true})
            foreach(int spacing in new[]{25,125,250}){
                var pads=new PlantarAfferents();
                var series=SeriesFor(pads,activity,full);
                for(int t=0;t<=1000;t+=25){
                    double at=t*.001;
                    pads.Observe(at,p);
                    if(t<250||t%spacing!=0)continue;
                    var w=pads.ReleaseAt(at,0,0).Value;
                    var b=series.Read(at);
                    if(!Object.ReferenceEquals(b,series.Read(at))||series.Segment!=1||
                        !Near(b.Seconds,at)||series.StartMs!=0)throw new Exception("Duplicate read");
                    rows.Add(new[]{(double)t,spacing,activity?1:0,full?1:0,w.Emitted,w.Arrivals,
                        b.MetabolicJ.Value,b.StoredJ.Value,b.WaterChangeMg.Value,b.HeatAreaJs.Value});
                }
            }
            return rows.ToArray();
        }
        static double[][] PopulationRows(){
            var rows=new List<double[]>();
            var flux=SensoryFlux();flux.OtherLossMgPerSec=1;
            var p=new double[PlantarAfferents.Pads];
            p[0]=p[1]=.8;
            foreach(bool activity in new[]{false,true})foreach(bool full in new[]{false,true})
            foreach(int spacing in new[]{25,125,250}){
                const int sensitive=PlantarAfferents.Sensitive;
                var pads=new PlantarAfferents();
                var x=new HeatWaterBalance.SensorySet().With(0,0);
                var y=new HeatWaterBalance.SensorySet().With(0,sensitive);
                var xy=x.With(0,sensitive);
                var yxx=y.With(0,0).With(0,0).With(1,0); // right foot is quiet
                Func<HeatWaterBalance.SensorySet,HeatWaterBalance.SensorySeries> monitor=set=>
                    new HeatWaterBalance.SensorySeries(pads,set,activity,flux,.5,4,.5,
                        1.0/4096,2.0/4096,full?4.0/4096:0,full?12.0/4096:0);
                var a=monitor(x);var b=monitor(y);var both=monitor(xy);var reverse=monitor(yxx);
                for(int t=0;t<=1000;t+=25){
                    double at=t*.001;
                    pads.Observe(at,p);
                    if(t<250||t%spacing!=0)continue;
                    var first=a.Read(at);var second=b.Read(at);
                    var joint=both.Read(at);var duplicate=reverse.Read(at);
                    if(joint.StoredJ!=duplicate.StoredJ||joint.WaterChangeMg!=duplicate.WaterChangeMg||
                        joint.HeatAreaJs!=duplicate.HeatAreaJs||joint.WaterAreaMgs!=duplicate.WaterAreaMgs||
                        joint!=both.Read(at)||!Near(joint.Seconds,at))
                        throw new Exception("Repeated or reordered input");
                    rows.Add(new[]{(double)t,spacing,activity?1:0,full?1:0,
                        first.StoredJ.Value,second.StoredJ.Value,joint.MetabolicJ.Value,joint.StoredJ.Value,
                        joint.WaterChangeMg.Value,joint.HeatAreaJs.Value,joint.WaterAreaMgs.Value,
                        joint.JointSeconds.Value,joint.JointHeatAreaJs.Value,joint.JointWaterAreaMgs.Value});
                }
            }
            return rows.ToArray();
        }
        const double ReserveUnit=1.0/4096;
        static HeatWaterBalance.SensorySeries ReserveReplay(PlantarAfferents pads,double capacity,int rate,double efficiency=1){
            var input=new HeatWaterBalance.SensorySet().With(0,PlantarAfferents.Sensitive);
            var store=capacity<0?null:new HeatWaterBalance.SensoryReserve(capacity*ReserveUnit,1000*rate*ReserveUnit,efficiency);
            return new HeatWaterBalance.SensorySeries(pads,input,false,SensoryFlux(),.5,4,.5,
                ReserveUnit,2*ReserveUnit,0,0,store);
        }
        static double[][] ReserveRows(){
            var rows=new List<double[]>();
            var p=new double[PlantarAfferents.Pads];p[0]=p[1]=.8;
            var pads=new PlantarAfferents();
            for(int t=0;t<=250;t+=25)pads.Observe(t*.001,p);
            foreach(int rate in new[]{0,1,2,3,4})for(int capacity=0;capacity<=300;capacity++){
                var replay=ReserveReplay(pads,capacity,rate);
                var b=replay.Read(.25);
                if(b!=replay.Read(.25)||(b==null)!=replay.ShortfallMs.HasValue)
                    throw new Exception("Repeated supply check");
                var row=new double[]{capacity,rate,replay.ShortfallMs??0,0,0,0,0,0};
                if(b!=null){
                    row[3]=b.UnreplenishedJ;row[4]=b.MetabolicJ.Value;row[5]=b.StoredJ.Value;
                    row[6]=b.WaterChangeMg.Value;row[7]=b.HeatAreaJs.Value;
                }
                rows.Add(row);
            }
            return rows.ToArray();
        }
        // Fixed gross power of two units per ms, independent of yield.
        static double[][] EfficiencyRows(){
            var rows=new List<double[]>();
            var p=new double[PlantarAfferents.Pads];p[0]=p[1]=.8;
            var pads=new PlantarAfferents();
            for(int t=0;t<=250;t+=25)pads.Observe(t*.001,p);
            foreach(double eta in new[]{.5,.6,.75,1})
            for(int i=0;i<=111;i++){
                double cap=i==111?5.2:i*.5;
                var replay=ReserveReplay(pads,cap,2,eta);
                var b=replay.Read(.25);
                if((b==null)!=replay.ShortfallMs.HasValue)throw new Exception("Missing budget");
                var row=new[]{eta,cap,replay.ShortfallMs??0,0.0,0.0,0.0,0.0,0.0};
                if(b!=null){
                    row[3]=b.UnreplenishedJ/ReserveUnit;
                    row[4]=(b.MetabolicJ.Value-.5)/ReserveUnit;
                    row[5]=b.StoredJ.Value;row[6]=b.WaterChangeMg.Value;row[7]=b.HeatAreaJs.Value;
                }
                rows.Add(row);
            }
            return rows.ToArray();
        }
        static double[][] PadPhaseRows(){
            var rows=new List<double[]>();
            for(int offset=0;offset<=1;offset++){
                var p=new double[PlantarAfferents.Pads];
                p[0]=.8;p[1]=offset==0?.8:.4;
                var pads=new PlantarAfferents();
                pads.Observe(0,p);pads.Observe(.001,p);
                p[1]=.8;pads.Observe(.002,p);
                for(int t=25;t<=250;t+=25)pads.Observe(t*.001,p);
                for(int t=1;t<=250;t++){
                    var tick=pads.ReleaseTick(t,0,PlantarAfferents.Sensitive);
                    int sent=(t%5==1?1:0)+(t%5==1+offset?1:0);
                    int arrived=(t%5==4?1:0)+(t%5==(4+offset)%5?1:0);
                    if(tick.Emitted!=sent||tick.Arrivals!=arrived)
                        throw new Exception("Mismatched train "+offset+" "+t);
                }
                foreach(double eta in new[]{.5,.6,.75,1}){
                    // An adequate store reveals the full trace's requirement
                    // even if the smaller trial store stops at the first deficit.
                    var full=ReserveReplay(pads,300,2,eta).Read(.25);
                    for(int i=0;i<=111;i++){
                        double cap=i==111?5.2:i*.5;
                        var replay=ReserveReplay(pads,cap,2,eta);
                        var b=replay.Read(.25);
                        if((b==null)!=replay.ShortfallMs.HasValue||
                            b!=null&&(b.MinimumReserveJ!=full.MinimumReserveJ||
                            b.PeakDemandSeconds!=full.PeakDemandSeconds||b.StoredJ!=full.StoredJ||
                            b.WaterChangeMg!=full.WaterChangeMg||b.HeatAreaJs!=full.HeatAreaJs))
                            throw new Exception("Reserve changed stimulus");
                        rows.Add(new[]{(double)offset,eta,cap,replay.ShortfallMs??0,
                            full.MinimumReserveJ.Value/ReserveUnit,full.PeakDemandSeconds.Value*1000,
                            full.UnreplenishedJ/ReserveUnit,full.StoredJ.Value,full.WaterChangeMg.Value,
                            full.HeatAreaJs.Value});
                    }
                }
            }
            return rows.ToArray();
        }
        static double[][] TonicTimingRows(){
            var rows=new List<double[]>();
            foreach(int count in new[]{1,2,6})for(int lag=0;lag<=1;lag++)for(int side=0;side<=1;side++){
                var p=new double[PlantarAfferents.Pads];
                for(int i=0;i<count;i++){
                    p[i+side*GripMemory.Pads]=lag==0?.8:.6;
                    p[i+(1-side)*GripMemory.Pads]=.8;
                }
                var pads=new PlantarAfferents();
                var input=new HeatWaterBalance.SensorySet().With(0,0).With(1,0);
                var store=new HeatWaterBalance.SensoryReserve(3000*ReserveUnit,count*2000*ReserveUnit,.75);
                var replay=new HeatWaterBalance.SensorySeries(pads,input,false,SensoryFlux(),.5,4,.5,
                    ReserveUnit,2*ReserveUnit,0,0,store);
                pads.Observe(0,p);pads.Observe(.004,p);
                for(int i=0;i<count;i++)p[i+side*GripMemory.Pads]=.8;
                pads.Observe(.005,p);
                for(int ms=25;ms<=1000;ms+=25){
                    double at=ms*.001;
                    pads.Observe(at,p);
                    var sample=pads.TonicArrivals(at);
                    if(ms<250){
                        if(sample.HasValue)throw new Exception("Short window");
                        continue;
                    }
                    var w=sample.Value;
                    var energy=replay.Read(at);
                    if(!sample.Equals(pads.TonicArrivals(at))||pads.ElapsedMs!=ms||
                        replay.Read(at)!=energy||w.Total!=pads.ReleaseAt(at,0,0).Value.Arrivals+
                        pads.ReleaseAt(at,1,0).Value.Arrivals)throw new Exception("Duplicate read");
                    rows.Add(new[]{(double)count,lag,side,ms,w.Total,w.Peak,w.FirstPeakMs.Value,
                        w.PeakToMean.Value,energy.MinimumReserveJ.Value/ReserveUnit,energy.StoredJ.Value,
                        energy.WaterChangeMg.Value,energy.HeatAreaJs.Value});
                }
            }
            return rows.ToArray();
        }
        static HeatWaterBalance.SensorySeries ArrivalSeries(PlantarAfferents pads,bool spread,double capacity){
            var inputs=new HeatWaterBalance.SensorySet().With(0,0).With(1,0);
            var store=capacity<0?null:new HeatWaterBalance.SensoryReserve(
                capacity*ReserveUnit,2000*ReserveUnit,.75);
            return new HeatWaterBalance.SensorySeries(pads,inputs,false,SensoryFlux(),.5,4,.5,
                ReserveUnit,2*ReserveUnit,0,0,store,spread);
        }
        static double[][] ArrivalCostRows(){
            var rows=new List<double[]>();
            foreach(bool spread in new[]{false,true})for(int lag=0;lag<=1;lag++){
                var pads=new PlantarAfferents();
                var p=new double[PlantarAfferents.Pads];
                p[0]=lag==0?.8:.6;p[GripMemory.Pads]=.8;
                var replay=ArrivalSeries(pads,spread,300);
                var sparse=ArrivalSeries(pads,spread,300);
                var small=ArrivalSeries(pads,spread,2.5);
                pads.Observe(0,p);pads.Observe(.004,p);p[0]=.8;pads.Observe(.005,p);
                pads.Observe(.125,p);
                for(int ms=250;ms<=500;ms++){
                    double now=ms*.001;
                    pads.Observe(now,p);
                    double? due,again;
                    var e=replay.Read(now,out due);
                    if(replay.Read(now,out again)!=e||due!=again||!due.HasValue)
                        throw new Exception("Repeated demand");
                    if(ms%250==0){
                        var other=sparse.Read(now,out again);
                        if(again!=due||other.StoredJ!=e.StoredJ||other.WaterChangeMg!=e.WaterChangeMg||
                            other.HeatAreaJs!=e.HeatAreaJs)throw new Exception("Polling changed a tail");
                    }
                    if(ms==250)small.Read(now);
                    rows.Add(new[]{spread?1.0:0,lag,ms,due.Value/ReserveUnit,e.UnreplenishedJ/ReserveUnit,
                        e.MinimumReserveJ.Value/ReserveUnit,e.PeakDemandSeconds.Value*1000,
                        (e.MetabolicJ.Value-.002*ms)/ReserveUnit,e.StoredJ.Value,e.WaterChangeMg.Value,
                        e.HeatAreaJs.Value,(double)(small.ShortfallMs??0)});
                }
            }
            return rows.ToArray();
        }
        // Difference two uninterrupted balances. The reserve at the left
        // edge need not be full. Its debt and deferred costs are distinct.
        static double[][] RollingDemandRows(){
            var rows=new List<double[]>();
            for(int lag=0;lag<=1;lag++){
                var pads=new PlantarAfferents();
                var loads=new double[PlantarAfferents.Pads];
                loads[0]=lag==0?.8:.6;loads[GripMemory.Pads]=.8;
                var replay=ArrivalSeries(pads,true,300);
                var history=new HeatWaterBalance[751];
                pads.Observe(0,loads);pads.Observe(.004,loads);
                loads[0]=.8;pads.Observe(.005,loads);pads.Observe(.125,loads);
                for(int t=250;t<=750;t++){
                    double now=.001*t;
                    pads.Observe(now,loads);
                    double? due;
                    var end=history[t]=replay.Read(now,out due);
                    var sample=pads.TonicArrivals(now).Value;
                    if(!sample.Equals(pads.TonicArrivals(now).Value)||sample.Deferred!=due/ReserveUnit||
                        sample.Spent!=sample.Nominal+sample.Carried-sample.Deferred)
                        throw new Exception("Carried demand");
                    if(t<500)continue;
                    var start=history[t-250];
                    rows.Add(new[]{(double)lag,t,sample.Nominal,sample.Carried,sample.Deferred,
                        sample.Spent,sample.PeakCost,sample.FirstCostMs.Value,
                        start.UnreplenishedJ/ReserveUnit,end.UnreplenishedJ/ReserveUnit,
                        (end.MetabolicJ.Value-start.MetabolicJ.Value-.5)/ReserveUnit,
                        end.StoredJ.Value-start.StoredJ.Value,end.WaterChangeMg.Value-start.WaterChangeMg.Value});
                }
            }
            return rows.ToArray();
        }
        static double[][] SupplyRows(){
            var rows=new List<double[]>();
            for(int pairs=1;pairs<=2;pairs++)for(int lag=0;lag<=1;lag++){
                var pads=new PlantarAfferents();
                var loads=new double[PlantarAfferents.Pads];
                for(int j=0;j<pairs;j++){
                    loads[j]=lag==0?.8:.6;loads[GripMemory.Pads+j]=.8;
                }
                var series=ArrivalSeries(pads,true,300);
                var history=new HeatWaterBalance[751];
                pads.Observe(0,loads);pads.Observe(.004,loads);
                for(int j=0;j<pairs;j++)loads[j]=.8;
                pads.Observe(.005,loads);pads.Observe(.125,loads);
                for(int ms=250;ms<=750;ms++){
                    double now=.001*ms;
                    pads.Observe(now,loads);
                    var end=history[ms]=series.Read(now);
                    if(ms<500)continue;
                    var start=history[ms-250];
                    var w=pads.TonicArrivals(now).Value;
                    if(w.OpeningDebt!=start.UnreplenishedJ/ReserveUnit||
                        w.ClosingDebt!=end.UnreplenishedJ/ReserveUnit||
                        !w.Equals(pads.TonicArrivals(now).Value))throw new Exception("Carried debt");
                    // Artificially restart only the supply state, leaving
                    // the measured expenditure and pending tail intact.
                    double debt=0,peak=0,restored=0;
                    int first=0;
                    for(int i=1;i<=250;i++){
                        int t=ms-250+i;
                        double q=0;
                        for(int foot=0;foot<2;foot++){
                            int phase=(t-foot*lag)%7;
                            if(phase==3||phase==6)q+=pairs;
                            if(phase==0||phase==1)q+=.5*pairs;
                        }
                        if(debt+q>peak){peak=debt+q;first=i;}
                        double give=Math.Min(1.5,debt);
                        restored+=give;debt+=q-give;
                    }
                    rows.Add(new[]{(double)pairs,lag,ms,w.Spent,w.OpeningDebt,w.ClosingDebt,w.Replenished,
                        w.PeakNeed,w.FirstNeedMs.Value,w.OutstandingTicks,w.LongestRun,restored,peak,first,
                        (end.MetabolicJ.Value-start.MetabolicJ.Value-.5)/ReserveUnit,
                        end.StoredJ.Value-start.StoredJ.Value,end.WaterChangeMg.Value-start.WaterChangeMg.Value});
                }
            }
            return rows.ToArray();
        }
        // An artificial cutoff in tonic emissions, not removal of a
        // physical load. Project from each phase without mutating the replay.
        static double[][] InFlightRows(){
            var rows=new List<double[]>();
            for(int pairs=1;pairs<=2;pairs++)for(int lag=0;lag<=1;lag++){
                var pads=new PlantarAfferents();
                var loads=new double[PlantarAfferents.Pads];
                for(int j=0;j<pairs;j++){
                    loads[j]=lag==0?.8:.6;loads[GripMemory.Pads+j]=.8;
                }
                var series=ArrivalSeries(pads,true,300);
                var sparse=ArrivalSeries(pads,true,300);
                var tight=ArrivalSeries(pads,true,112.5);
                pads.Observe(0,loads);pads.Observe(.004,loads);
                for(int j=0;j<pairs;j++)loads[j]=.8;
                pads.Observe(.005,loads);pads.Observe(.125,loads);
                pads.Observe(.25,loads);
                series.Read(.25);sparse.Read(.25);tight.Read(.25);
                pads.Observe(.375,loads);
                for(int cut=494;cut<=500;cut++){
                    double now=.001*cut;
                    pads.Observe(now,loads);
                    if(series.AfterEmissions(now,5)!=null)throw new Exception("Stale projection");
                    double? due;
                    var actual=series.Read(now,out due);
                    var limited=tight.Read(now);
                    var w=pads.TonicArrivals(now).Value;
                    var projection=series.AfterEmissions(now,90);
                    if(!ReferenceEquals(actual,projection[0])||!ReferenceEquals(actual,series.Read(now))||
                        due!=w.Deferred*ReserveUnit||projection[90].UnreplenishedJ!=0)
                        throw new Exception("Projection altered observation");
                    if(cut==500){
                        var b=sparse.Read(now);
                        if(b.StoredJ!=actual.StoredJ||b.WaterChangeMg!=actual.WaterChangeMg||
                            b.UnreplenishedJ!=actual.UnreplenishedJ)throw new Exception("Extra consumption");
                        if(pairs==2&&lag==0){
                            var test=tight.AfterEmissions(now,90);
                            if(test[4]==null||test[5]!=null||test[90]!=null||tight.ShortfallMs.HasValue||
                                !ReferenceEquals(limited,tight.Read(now)))throw new Exception("Projected capacity");
                        }
                    }
                    for(int i=0;i<projection.Length;i++){
                        var value=projection[i];
                        rows.Add(new[]{(double)pairs,lag,cut,i,w.InTransit,w.Deferred,w.FutureCost,
                            value.UnreplenishedJ/ReserveUnit,value.MinimumReserveJ.Value/ReserveUnit,
                            (value.MetabolicJ.Value-2*value.Seconds)/ReserveUnit,
                            value.StoredJ.Value,value.WaterChangeMg.Value});
                    }
                }
            }
            return rows.ToArray();
        }
        // Two identical emission records. The repeated record is supplied
        // only to a balance projection. Nothing stimulates a simulated bird.
        static double[][] BurstGapRows(){
            var rows=new List<double[]>();
            for(int lag=0;lag<=1;lag++){
                var pads=new PlantarAfferents();
                var loads=new double[PlantarAfferents.Pads];
                for(int j=0;j<2;j++){
                    loads[j]=lag==0?.8:.6;loads[GripMemory.Pads+j]=.8;
                }
                var large=ArrivalSeries(pads,true,300);
                var small=ArrivalSeries(pads,true,113);
                pads.Observe(0,loads);pads.Observe(.004,loads);
                loads[0]=loads[1]=.8;
                pads.Observe(.005,loads);pads.Observe(.125,loads);
                var sent=new int[500];var right=new bool[500];
                for(int block=0;block<2;block++){
                    if(block==1)pads.Observe(.375,loads);
                    double t=.25*(block+1);
                    pads.Observe(t,loads);large.Read(t);small.Read(t);
                    for(int i=250*block;i<250*(block+1);i++){
                        var r=pads.ReleaseTick(i+1,1,0);
                        sent[i]=r.Emitted+pads.ReleaseTick(i+1,0,0).Emitted;
                        if(r.Emitted!=0&&r.Emitted!=2)throw new Exception("Unpaired terminals");
                        right[i]=r.Emitted==2;
                    }
                }
                var actual=large.Read(.5);
                // The earliest new impulse is three ticks into the second
                // record. Respect four refractory ticks after the last.
                for(int gap=2;gap<=100;gap++){
                    var continuation=new int[680];
                    Array.Copy(sent,0,continuation,gap,sent.Length);
                    var full=large.ProjectEmissions(.5,continuation);
                    var limited=small.ProjectEmissions(.5,continuation);
                    int failed=Array.IndexOf(limited,null);
                    int last=full.Length-1;
                    while(last>0&&full[last-1].UnreplenishedJ==0)last--;
                    // Compare the same right-foot terminal under two
                    // release hypotheses. Neither weight drives the costs.
                    var synapse=new PlantarAfferents.Synapse();
                    var activity=new PlantarAfferents.ActivityRecovery();
                    double fixedWeight=0,variableWeight=0;
                    for(int i=0;i<500+gap+6;i++){
                        bool pulse=i<500?right[i]:i>=500+gap&&right[i-500-gap];
                        double weight=synapse.Advance(pulse);
                        if(weight<=0)continue;
                        fixedWeight=weight;
                        variableWeight=activity.Receive(i+1,PlantarAfferents.ActivityRecovery.ExampleGain);
                    }
                    var end=full[680];
                    if(end.UnreplenishedJ!=0||small.ShortfallMs.HasValue||!ReferenceEquals(actual,large.Read(.5)))
                        throw new Exception("Projection changed series");
                    rows.Add(new[]{(double)lag,gap,full[gap].UnreplenishedJ/ReserveUnit,
                        full[gap+2].UnreplenishedJ/ReserveUnit,end.MinimumReserveJ.Value/ReserveUnit,
                        failed<0?0:failed+500,last+500,fixedWeight,variableWeight,
                        (end.MetabolicJ.Value-2*end.Seconds)/ReserveUnit,end.StoredJ.Value,end.WaterChangeMg.Value});
                }
            }
            return rows.ToArray();
        }
        static HeatWaterBalance.SensorySeries WeightedSeries(PlantarAfferents pads,bool activity,double cost){
            var inputs=new HeatWaterBalance.SensorySet().With(0,0).With(1,0);
            var reserve=new HeatWaterBalance.SensoryReserve(300*ReserveUnit,2000*ReserveUnit,.75);
            return new HeatWaterBalance.SensorySeries(pads,inputs,activity,SensoryFlux(),.5,4,.5,
                ReserveUnit,2*ReserveUnit,cost*ReserveUnit,0,reserve,true);
        }
        static double[][] WeightedBurstRows(){
            var rows=new List<double[]>();
            foreach(bool activity in new[]{false,true})for(int lag=0;lag<=1;lag++){
                var pads=new PlantarAfferents();
                var loads=new double[PlantarAfferents.Pads];
                loads[0]=loads[1]=lag==0?.8:.6;
                loads[GripMemory.Pads]=loads[GripMemory.Pads+1]=.8;
                var series=WeightedSeries(pads,activity,.25);
                var control=WeightedSeries(pads,activity,0);
                pads.Observe(0,loads);pads.Observe(.004,loads);
                loads[0]=loads[1]=.8;
                pads.Observe(.005,loads);pads.Observe(.125,loads);
                var record=new int[500];
                for(int block=0;block<2;block++){
                    if(block==1)pads.Observe(.375,loads);
                    double t=.25*(block+1);
                    pads.Observe(t,loads);series.Read(t);control.Read(t);
                    // Both active pads of each foot share the same pressure
                    // history. A count of two identifies them in this fixture.
                    for(int i=250*block;i<250*(block+1);i++)for(int foot=0;foot<2;foot++){
                        int n=pads.ReleaseTick(i+1,foot,0).Emitted;
                        if(n==2)record[i]|=3<<(foot*GripMemory.Pads);
                        else if(n!=0)throw new Exception("Unidentified pad");
                    }
                }
                var original=series.Read(.5);
                for(int gap=2;gap<=100;gap++){
                    var masks=new int[1000];
                    Array.Copy(record,0,masks,gap,record.Length);
                    var path=series.ProjectTerminals(.5,0,masks);
                    int last=path.Length-1;
                    while(last>0&&path[last-1].UnreplenishedJ==0)last--;
                    var end=path[path.Length-1];
                    double gross=(end.MetabolicJ.Value-2*end.Seconds)/ReserveUnit;
                    if(end.UnreplenishedJ!=0||!ReferenceEquals(series.Read(.5),original))
                        throw new Exception("Projection modified balance");
                    rows.Add(new[]{activity?1.0:0,lag,gap,path[gap].UnreplenishedJ/ReserveUnit,
                        path[gap+2].UnreplenishedJ/ReserveUnit,end.MinimumReserveJ.Value/ReserveUnit,
                        last+500,gross,end.StoredJ.Value,end.WaterChangeMg.Value});
                }
                // Compare a further 70 ms of unchanged pressure with an
                // exact continuation projected before those ticks existed.
                var next=new int[70];
                for(int t=501;t<=570;t++)for(int foot=0;foot<2;foot++)
                    if((t-3-(1-foot)*lag)%7==0)next[t-501]|=3<<(foot*GripMemory.Pads);
                var forecast=series.ProjectTerminals(.5,0,next);
                var free=control.ProjectTerminals(.5,0,next);
                var counts=Array.ConvertAll(next,n=>((n&3)==0?0:2)+((n>>GripMemory.Pads)==0?0:2));
                var simple=control.ProjectEmissions(.5,counts);
                for(int i=1;i<=70;i++){
                    double t=(500+i)*.001;
                    pads.Observe(t,loads);
                    var observed=series.Read(t);
                    if(!Near(observed.UnreplenishedJ,forecast[i].UnreplenishedJ)||
                        !Near(observed.StoredJ.Value,forecast[i].StoredJ.Value)||
                        !Near(observed.WaterChangeMg.Value,forecast[i].WaterChangeMg.Value)||
                        free[i].StoredJ!=simple[i].StoredJ||free[i].UnreplenishedJ!=simple[i].UnreplenishedJ)
                        throw new Exception("Detached terminal replay");
                }
            }
            return rows.ToArray();
        }
        static HeatWaterBalance.SensorySeries DigitSeries(PlantarAfferents pads,int channel,bool activity){
            var inputs=new HeatWaterBalance.SensorySet().With(0,channel).With(1,channel);
            return new HeatWaterBalance.SensorySeries(pads,inputs,activity,SensoryFlux(),.5,4,.5,
                ReserveUnit,2*ReserveUnit,.25*ReserveUnit,.5*ReserveUnit);
        }
        // Keep the entire impulse train identical. Either two pads feed
        // the same digit on each foot or each feeds a different digit.
        static double[][] DigitCostRows(){
            var rows=new List<double[]>();
            var pads=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);
            foreach(bool activity in new[]{false,true}){
                var series=DigitSeries(pads,0,activity);
                var before=series.Read(.25);
                if(series.ProjectEmissions(.25,new[]{4})!=null)throw new Exception("Unidentified digits");
                for(int period=5;period<=40;period++)foreach(bool split in new[]{false,true}){
                    var copy=new PlantarAfferents.TerminalCopy(pads,0);
                    var masks=new int[500];
                    int mask=split?9:3,spikes=0,after=0;
                    var sums=new PlantarAfferents.ReleaseWindow();
                    for(int i=0;i<masks.Length;i++){
                        if(i<400&&i%period==0)masks[i]=mask|(mask<<GripMemory.Pads);
                        var w=copy.Advance(masks[i]);sums.Include(w);
                        int n=activity?w.ActivityPulses:w.RelayPulses;
                        spikes+=n;
                        if(i>=400)after+=n;
                    }
                    var end=series.ProjectTerminals(.25,0,masks)[masks.Length];
                    if(!ReferenceEquals(series.Read(.25),before))throw new Exception("Altered observation");
                    double gross=(end.MetabolicJ.Value-2*end.Seconds)/ReserveUnit;
                    rows.Add(new[]{activity?1.0:0,period,split?1:0,sums.Emitted,sums.Arrivals,
                        activity?sums.ActivitySum:sums.Sum,spikes,after,gross,end.StoredJ.Value,end.WaterChangeMg.Value});
                }
            }
            return rows.ToArray();
        }
        static double[][] DigitPhaseRows(){
            var rows=new List<double[]>();
            var pads=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);
            int first=1|(1<<GripMemory.Pads);
            foreach(bool activity in new[]{false,true}){
                var series=DigitSeries(pads,0,activity);
                var original=series.Read(.25);
                for(int period=5;period<=40;period++)for(int lag=0;lag<period;lag++){
                    // Shift a whole train on each foot. Keep its final pulse
                    // even if the offset pushes it past the nominal 400 ms.
                    var masks=new int[500];
                    for(int i=0;i<400;i+=period){
                        masks[i]|=first;
                        masks[i+lag]|=first<<1;
                    }
                    var result=series.SummarizeTerminals(.25,0,masks);
                    var w=result.Totals;var end=result.End;
                    double gross=(end.MetabolicJ.Value-2*end.Seconds)/ReserveUnit;
                    rows.Add(new[]{activity?1.0:0,period,lag,w.Emitted,w.Arrivals,
                        activity?w.ActivitySum:w.Sum,activity?w.ActivityPulses:w.RelayPulses,
                        result.FirstRelayMs??0,result.LastRelayMs??0,gross,end.StoredJ.Value,end.WaterChangeMg.Value});
                    if(lag==period-1){
                        var full=series.ProjectTerminals(.25,0,masks)[masks.Length];
                        if(full.MetabolicJ!=end.MetabolicJ||full.StoredJ!=end.StoredJ||
                            full.WaterChangeMg!=end.WaterChangeMg||!ReferenceEquals(series.Read(.25),original))
                            throw new Exception("Terminal summary lost precision");
                    }
                }
            }
            return rows.ToArray();
        }
        static double PadTriangle(int ms,int period){
            int t=(ms+period)%period;
            return .1+.8*(2*Math.Min(t,period-t)/(double)period);
        }
        // Begin at the equilibrium of the initial sample. Shift the load,
        // not an already generated spike train. Compare only ticks 501–750.
        static double[][] PressurePhaseRows(){return LoadPhaseRows(false);}
        static double[][] FootPhaseRows(){return LoadPhaseRows(true);}
        static double[][] FootTraceRows(){return LoadPhaseRows(true,true);}
        static HeatWaterBalance.SensorySeries FootStore(PlantarAfferents pads,bool activity){
            var input=new HeatWaterBalance.SensorySet().With(0,0).With(1,0);
            var store=new HeatWaterBalance.SensoryReserve(8192*ReserveUnit,
                1000*PlantarAfferents.SupplyPerMs*ReserveUnit,PlantarAfferents.Efficiency);
            return new HeatWaterBalance.SensorySeries(pads,input,activity,SensoryFlux(),.5,4,.5,
                ReserveUnit,2*ReserveUnit,.25*ReserveUnit,.5*ReserveUnit,store,true);
        }
        static double[][] LoadPhaseRows(bool across,bool trace=false){
            var rows=new List<double[]>();
            foreach(int period in new[]{16,32,64,128})for(int lag=0;lag<period;lag++){
                var pads=new PlantarAfferents();
                var load=new double[PlantarAfferents.Pads];
                double input=0;
                var stores=trace?new[]{FootStore(pads,false),FootStore(pads,true)}:null;
                for(int ms=0;ms<=750;ms++){
                    double first=PadTriangle(ms,period),second=PadTriangle(ms-lag,period);
                    load[0]=first;load[GripMemory.Pads+1]=second;
                    load[1]=across?first:second;
                    load[GripMemory.Pads]=across?second:first;
                    if(ms>500)input+=2*(first+second);
                    pads.Observe(ms*.001,load);
                    if(trace&&(ms==250||ms==500))
                        foreach(var store in stores)if(store.Read(ms*.001)==null)
                            throw new Exception("Missing prefix");
                }
                var totals=pads.ReleaseAt(.75,0,0).Value;
                totals.Include(pads.ReleaseAt(.75,1,0).Value);
                var a=pads.TonicArrivals(.75).Value;
                foreach(bool activity in new[]{false,true}){
                    var relay=activity?a.ActivityRelay:a.FixedRelay;
                    var energy=HeatWaterBalance.SensoryWindow(totals,activity,SensoryFlux(),.5,4,.5,
                        ReserveUnit,2*ReserveUnit,.25*ReserveUnit,.5*ReserveUnit);
                    var feet=activity?a.ActivityFeet:a.FixedFeet;
                    int active=0,first=0,last=0,common=0,left=0,right=0;
                    double peak=0,cost=0;
                    for(int i=501;i<=750;i++){
                        var pulse=pads.ReleaseTick(i,0,0);var other=pads.ReleaseTick(i,1,0);
                        int l=activity?pulse.ActivityPulses:pulse.RelayPulses;
                        int r=activity?other.ActivityPulses:other.RelayPulses;
                        left+=l;right+=r;
                        if(Math.Min(l,r)>0)common++;
                        pulse.Include(other);
                        double unit=HeatWaterBalance.SensoryCost(pulse,activity,1,2,.25,.5).Value;
                        peak=Math.Max(peak,unit);cost+=unit;
                        if((activity?pulse.ActivityPulses:pulse.RelayPulses)==0)continue;
                        if(active++==0)first=i-500;
                        last=i-500;
                    }
                    if(!Near(cost,(energy.MetabolicJ.Value-.5)/ReserveUnit)||
                        feet.Left!=left||feet.Right!=right||feet.JointMs!=common||
                        relay.Pulses!=(activity?totals.ActivityPulses:totals.RelayPulses)||
                        relay.FirstMs.GetValueOrDefault()!=first||relay.LastMs.GetValueOrDefault()!=last||
                        relay.ActiveMs!=active||a.Total!=totals.Arrivals||a.Emitted!=totals.Emitted)
                        throw new Exception("Rolling relay read");
                    if(trace){
                        double? due;
                        var end=stores[activity?1:0].Read(.75,out due);
                        if(end==null||!due.HasValue||!end.MinimumReserveJ.HasValue)
                            throw new Exception("Incomplete sensory balance");
                        rows.Add(new[]{(double)period,lag,activity?1:0,feet.Left,feet.Right,feet.JointMs,
                            feet.Similarity??-1,end.MinimumReserveJ.Value/ReserveUnit,end.UnreplenishedJ/ReserveUnit,
                            due.Value/ReserveUnit,(end.MetabolicJ.Value-1.5)/ReserveUnit,
                            end.StoredJ.Value,end.WaterChangeMg.Value});
                        continue;
                    }
                    rows.Add(new[]{(double)period,lag,activity?1:0,input,a.Emitted,a.Total,
                        activity?totals.ActivitySum:totals.Sum,relay.Pulses,active,first,last,
                        (energy.MetabolicJ.Value-.5)/ReserveUnit,energy.StoredJ.Value,energy.WaterChangeMg.Value,
                        (double)feet.Left,feet.Right,feet.JointMs,peak});
                }
            }
            return rows.ToArray();
        }
        static void FootTraceChecks(){
            var rows=FootTraceRows();
            int[] used=new int[2],apart=new int[2];
            double[] score=new double[2];
            foreach(var r in rows){
                int k=(int)r[2];
                if((r[6]<0)!=(r[3]==0||r[4]==0)||r[6]>1||r[7]<r[8]||r[9]<0||
                    !Near(r[11],.5625+(r[10]+r[8])*ReserveUnit)||!Near(r[12],r[10]*ReserveUnit/8))
                    throw new Exception("Bilateral balance "+string.Join(" ",r));
                if(r[6]<0)continue;
                used[k]++;score[k]+=r[6];
                if(r[5]==0)apart[k]++;
                if(r[1]==0&&!Near(r[6],1))throw new Exception("Identical trains");
            }
            Check(rows.Length==480&&used[0]==192&&used[1]==240&&apart[0]==181&&apart[1]==144&&
                Near(score[0],66.03755962785112)&&Near(score[1],194.07018738453945),
                "İki ayağın zaman benzerliği ve 750 ms boyunca enerji, ısı ve su hesabı aynı kayıttan okunuyor");
            var a=new PlantarAfferents.FootTiming();
            a.Add(238,2,0);
            bool absent=!a.Similarity.HasValue&&!CareReading.FootLine(a).Contains("Zaman benzerliği");
            a.Add(250,0,3);
            var b=new PlantarAfferents.FootTiming();
            b.Add(1,0,1);b.Add(13,1,0);
            Check(absent&&Near(a.Similarity.Value,Math.Exp(-1))&&Near(b.Similarity.Value,a.Similarity.Value)&&
                CareReading.FootLine(a).Contains("0,368"),
                "Tek taraf sessizse benzerlik yok, son milisaniyedeki atımın izi kesilmiyor ve taraflar yer değiştirebiliyor");
        }
        static void FootPhaseChecks(){
            FootTraceChecks();
            var rows=FootPhaseRows();
            int[] spikes=new int[2],used=new int[2],joint=new int[2];
            foreach(var r in rows){
                int k=(int)r[2];
                spikes[k]+=(int)r[7];used[k]+=(int)r[8];joint[k]+=(int)r[16];
                // Only one digit per foot is loaded in this fixture.
                if(r[14]+r[15]!=r[7]||r[8]+r[16]!=r[7]||r[17]*250<r[11]||
                    !Near(r[11],r[4]+2*r[5]+.25*r[6]+.5*r[7])||
                    !Near(r[12],.1875+r[11]*ReserveUnit)||!Near(r[13],r[11]*ReserveUnit/8))
                    throw new Exception("Foot timing");
            }
            Check(rows.Length==480&&spikes[0]==1456&&spikes[1]==6751&&used[0]==1437&&used[1]==6509&&
                joint[0]==19&&joint[1]==242,"İki ayakta aynı anda oluşan atımlar 240 bası dizisinde ayrı sayılıyor");
            var sample=new PlantarAfferents.FootTiming();
            bool blank=CareReading.FootLine(sample)=="Atım yok";
            sample.Add(1,2,0);sample.Add(2,0,3);
            bool separate=sample.JointMs==0;
            sample.Add(250,1,2);
            Check(blank&&separate&&sample.Both.ActiveMs==3&&sample.JointMs==1&&
                CareReading.FootLine(sample).Contains("Sol 3 · Sağ 5 · İki ayakta eşzamanlı 1 ms"),
                "Tek ayaktaki çoklu atımlar iki ayağın eşzamanlı uyarılması sayılmıyor");
        }
        static void PressurePhaseChecks(){
            FootPhaseChecks();
            var rows=PressurePhaseRows();
            int silent=0,fixedCount=0,activeCount=0;
            foreach(var r in rows){
                if(r[7]==0)silent++;
                if(r[2]==0)fixedCount+=(int)r[7];else activeCount+=(int)r[7];
                if(!Near(r[11],r[4]+2*r[5]+.25*r[6]+.5*r[7])||!Near(r[12],.1875+r[11]*ReserveUnit)||
                    !Near(r[13],r[11]*ReserveUnit/8))throw new Exception("Load balance");
            }
            Check(rows.Length==480&&silent==100&&fixedCount==692&&activeCount==7124,
                "240 bası dizisinde iki ayak aynı milisaniyede birleşiyor, iki toparlanma modelinin zamanları ayrı kalıyor");
            var quiet=new PlantarAfferents.RelayTiming();
            bool empty=CareReading.RelayLine(quiet)=="Atım yok";
            quiet.Add(17,2);
            string single=CareReading.RelayLine(quiet);
            quiet.Add(250,1);
            Check(empty&&single=="17. ms’de 2 atım"&&CareReading.RelayLine(quiet)=="17. ve 250. ms · 2 ayrı ms içinde 3 atım",
                "Sessizlik, eşzamanlı iki atım ve aralıklı yanıt panelde ayırt ediliyor");
        }
        static void DigitPhaseChecks(){
            PressurePhaseChecks();
            var rows=DigitPhaseRows();double[] sync=null;
            int[] up=new int[2],down=new int[2];
            foreach(var r in rows){
                int kind=(int)r[0];
                if(r[2]==0)sync=r;
                if(r[6]>sync[6])up[kind]++;
                if(r[6]<sync[6])down[kind]++;
                if(r[3]!=4*Math.Ceiling(400/r[1])||r[4]!=r[3]||!Near(r[5],sync[5])||
                    (r[6]==0)!=(r[7]==0&&r[8]==0)||r[8]<r[7]||
                    !Near(r[9]-sync[9],.5*(r[6]-sync[6]))||
                    !Near(r[10],.5625+r[9]*ReserveUnit)||!Near(r[11],r[9]*ReserveUnit/8))
                    throw new Exception("Phase and transfer "+string.Join(" ",r));
            }
            Check(rows.Length==1620&&up[0]==3&&down[0]==76&&up[1]==22&&down[1]==126,
                "1.620 dizide atım sayısı ve salım ağırlığı korunurken gecikme ara nöron yanıtını artırabiliyor veya azaltabiliyor");
            var pads=new PlantarAfferents();var load=new double[PlantarAfferents.Pads];
            var inputs=new HeatWaterBalance.SensorySet().With(0,0).With(1,0);
            var reserve=new HeatWaterBalance.SensoryReserve(ReserveUnit,ReserveUnit,1);
            var s=new HeatWaterBalance.SensorySeries(pads,inputs,false,SensoryFlux(),.5,4,.5,
                ReserveUnit,ReserveUnit,0,ReserveUnit,reserve);
            pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);
            var origin=s.Read(.25);var quiet=s.SummarizeTerminals(.25,0,new int[3]);
            var shortfall=new[]{0,3};
            var path=s.ProjectTerminals(.25,0,shortfall);
            bool ok=quiet!=null&&!quiet.FirstRelayMs.HasValue&&!quiet.LastRelayMs.HasValue&&
                path[1]!=null&&path[2]==null&&s.SummarizeTerminals(.25,0,shortfall)==null&&
                ReferenceEquals(s.Read(.25),origin);
            pads.Clear();
            Check(ok&&s.SummarizeTerminals(.25,0,new int[0])==null,
                "Sessiz rölede zaman yok, rezerv yetmediğinde eksik hesap tam bir gözlem gibi raporlanmıyor");
        }
        static void DigitCostChecks(){
            DigitPhaseChecks();
            var rows=DigitCostRows();
            int[] different=new int[2];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];var group=rows[i-i%2];
                if(r[3]!=4*Math.Ceiling(400/r[1])||r[4]!=r[3]||r[5]!=group[5]||r[6]>group[6]||
                    !Near(r[8],3*r[3]+.25*r[5]+.5*r[6])||!Near(r[9],.5625+r[8]*ReserveUnit)||
                    !Near(r[10],r[8]*ReserveUnit/8))throw new Exception("Digit cost "+string.Join(" ",r));
                if(r[6]<group[6])different[(int)r[0]]++;
                if(r[0]==1&&r[1]==6&&(r[6]!=(r[2]==0?68:4)||r[7]!=(r[2]==0?2:0)))
                    throw new Exception("Delayed digit response");
            }
            Check(rows.Length==144&&different[0]==20&&different[1]==21,
                "Eşit atım ve salımda yastıkların parmaklara dağılımı röle yanıtını ve enerji maliyetini değiştirebiliyor");
            // Resume an active channel at different phases. Compare each
            // tick with the original pressure stream, including quiet ticks.
            int ticks=0;
            foreach(bool activity in new[]{false,true})for(int phase=0;phase<7;phase++){
                var pads=new PlantarAfferents();
                var load=new double[PlantarAfferents.Pads];
                load[0]=load[1]=load[2]=load[GripMemory.Pads]=.8;
                var series=DigitSeries(pads,0,activity);
                pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);
                series.Read(.25);pads.Observe(.375,load);pads.Observe(.5,load);
                series.Read(.5);
                double now=(500+phase)*.001;
                pads.Observe(now,load);series.Read(now);
                int[] masks=new int[70];
                for(int i=0;i<masks.Length;i++)if((501+phase+i-3)%7==0)masks[i]=7|(1<<GripMemory.Pads);
                var predicted=series.ProjectTerminals(now,0,masks);
                for(int j=1;j<=masks.Length;j++){
                    double t=(500+phase+j)*.001;
                    pads.Observe(t,load);
                    var actual=series.Read(t);
                    if(actual.MetabolicJ!=predicted[j].MetabolicJ||actual.StoredJ!=predicted[j].StoredJ||
                        actual.WaterChangeMg!=predicted[j].WaterChangeMg)throw new Exception("Relay continuation");
                    ticks++;
                }
            }
            Check(ticks==980,"İki toparlanma modelinde yedi farklı anda kopyalanan aktif röleler sonraki 980 milisaniye hesabını aynen koruyor");
        }
        static void WeightedBurstChecks(){
            DigitCostChecks();
            var rows=WeightedBurstRows();
            int fit=0;double previous=0;
            foreach(var r in rows){
                if(r[2]==2)previous=0;
                if(r[5]<=150)fit++;
                if(!(r[7]>previous&&r[6]<=1500&&r[7]>(r[1]==0?2304:2288))||
                    !Near(r[8],1.125+r[7]*ReserveUnit)||!Near(r[9],r[7]*ReserveUnit/8))
                    throw new Exception("Release cost balance "+string.Join(" ",r));
                previous=r[7];
            }
            Check(rows.Length==396&&fit==58,
                "396 hesapta sinaps ağırlığının enerji maliyeti ısı ve suya yansıyor, kopya iletim gözlenen akışı değiştirmiyor");
            var pads=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];load[0]=.8;
            var series=WeightedSeries(pads,false,.25);
            pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);
            series.Read(.25);pads.Observe(.375,load);pads.Observe(.5,load);
            var before=series.Read(.5);
            int rejected=0;
            foreach(int mask in new[]{1,-1,1<<PlantarAfferents.Pads}){
                try{series.ProjectTerminals(.5,0,new[]{mask});}catch(ArgumentException){rejected++;}
            }
            var other=series.ProjectTerminals(.5,0,new[]{2});
            bool ok=other[1]!=null&&series.ProjectTerminals(.5,1,new[]{2})==null&&
                series.ProjectEmissions(.5,new[]{1})==null&&ReferenceEquals(series.Read(.5),before);
            pads.Clear();
            Check(ok&&rejected==3&&series.ProjectTerminals(.5,0,new[]{2})==null,
                "Atımın hangi yastıktan geldiği korunuyor, geçersiz dizi ve eski oturum reddediliyor");
        }
        static void BurstGapChecks(){
            WeightedBurstChecks();
            var rows=BurstGapRows();
            int fits=0;
            double prior=0,other=0;
            foreach(var r in rows){
                bool sync=r[0]==0;
                double peak=sync?Math.Max(113,227-1.5*r[1]):Math.Max(110.5,218.5-1.5*r[1]);
                double finish=sync?Math.Max(1156,1080+r[1]):Math.Max(1148,1076+r[1]);
                double gross=sync?2304:2288;
                if(r[4]!=peak||(r[5]==0)!=(peak<=113)||r[6]!=finish||!Near(r[9],gross)||
                    !Near(r[10],.885+gross*ReserveUnit)||!Near(r[11],gross*ReserveUnit/8))
                    throw new Exception("Two records "+string.Join(" ",r));
                if(r[5]==0)fits++;
                if(r[1]==2)prior=other=0;
                if(!(prior<r[7]&&other<r[8]&&r[7]<r[8]&&r[8]<1))
                    throw new Exception("Release after gap");
                prior=r[7];other=r[8];
            }
            Check(rows.Length==198&&fits==55,
                "198 aralıkta ikinci dizinin sığması için ilk enerji açığının tamamen kapanması gerekmiyor");
            var series=ArrivalSeries(new PlantarAfferents(),true,113);
            bool invalid=false;
            try{series.ProjectEmissions(0,new[]{0,-1});}catch(ArgumentOutOfRangeException){invalid=true;}
            Check(invalid&&series.ProjectEmissions(0,new[]{1})==null,
                "Geçersiz atım sayısı veya eksik geçmiş yeni enerji hesabı başlatmıyor");
        }
        static void InFlightChecks(){
            BurstGapChecks();
            var rows=InFlightRows();
            int pulses=0;double spent=0,debt=0,peak=0;
            var costs=new double[600];
            foreach(var r in rows){
                int pairs=(int)r[0],lag=(int)r[1],cut=(int)r[2],i=(int)r[3];
                if(i==0){
                    pulses=0;spent=debt=peak=0;Array.Clear(costs,0,costs.Length);
                    int travelling=0;
                    for(int foot=0;foot<2;foot++)for(int t=3+foot*lag;t<=cut;t+=7){
                        pulses+=pairs;
                        if(t+3>cut)travelling+=pairs;
                        costs[t]+=pairs;costs[t+3]+=pairs;
                        costs[t+4]+=.5*pairs;costs[t+5]+=.5*pairs;
                    }
                    if(r[4]!=travelling||r[6]!=r[5]+2*travelling)throw new Exception("Delay line");
                }
                for(int j=i==0?1:cut+i;j<=cut+i;j++){
                    peak=Math.Max(peak,debt+costs[j]);
                    debt=costs[j]+Math.Max(0,debt-1.5);
                    spent+=costs[j];
                }
                double gross=(spent-debt)/.75;
                if(i==0&&3*pulses!=spent+r[6]||r[7]!=debt||r[8]!=peak||!Near(r[9],gross)||
                    !Near(r[10],.00075*(cut+i)+(gross+debt)*ReserveUnit)||
                    !Near(r[11],gross*ReserveUnit/8))throw new Exception("Delayed cost "+string.Join(" ",r));
            }
            Check(rows.Length==2548,"2.548 hesapta yoldaki atımlar, varış harcaması ve enerji yenilemesi ayrı izleniyor");
            var pads=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];load[0]=.8;
            var unsupported=SeriesFor(pads,false,true);
            var series=ArrivalSeries(pads,false,300);
            pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);
            unsupported.Read(.25);series.Read(.25);
            bool ok=unsupported.AfterEmissions(.25,10)==null&&series.AfterEmissions(.38,10)==null&&
                series.AfterEmissions(.25,10)[10].UnreplenishedJ==0;
            pads.Clear();pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);
            Check(ok&&series.AfterEmissions(.25,10)==null,
                "Gözlem boşluğu veya yeni seri sessizlik sayılmıyor, bilinmeyen sinaps maliyeti uydurulmuyor");
        }
        static void SupplyChecks(){
            InFlightChecks();
            var rows=SupplyRows();
            int peakChanged=0,timeChanged=0,fuelChanged=0;
            foreach(var r in rows){
                double delta=r[5]-r[4];
                if(r[3]!=r[6]+delta||!Near(r[14]*.75,r[6])||
                    !Near(r[15],.1875+(r[14]+delta)*ReserveUnit)||!Near(r[16],r[14]*ReserveUnit/8))
                    throw new Exception("Supply closure");
                if(r[0]==1){
                    bool together=r[1]==0;
                    if(r[7]!=(together?3:2.5)||r[10]!=(together?3:6)||
                        Math.Abs(r[9]-(together?178.5:214.5))!=.5)throw new Exception("Supply phases");
                    if(r[8]!=r[13])timeChanged++;
                    if(r[6]!=r[11])fuelChanged++;
                }else{
                    if(r[7]>r[12])peakChanged++;
                    if(r[10]!=250||r[9]!=250)throw new Exception("Busy trace");
                }
            }
            Check(rows.Length==1004&&timeChanged==108&&fuelChanged==394&&peakChanged==502,
                "1.004 aralıkta dolum gereksinimi pencere açılırken sıfırlanmıyor, ısı ve su kesintisiz hesapla uyuşuyor");
            var pads=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];load[0]=load[GripMemory.Pads]=.8;
            for(int i=0;i<=5;i++)pads.Observe(.1*i,load);
            pads.Observe(.501,load);
            var busy=pads.TonicArrivals(.501).Value;
            pads.Clear();Array.Clear(load,0,load.Length);
            pads.Observe(1,load);pads.Observe(1.125,load);pads.Observe(1.25,load);
            var quiet=pads.TonicArrivals(1.25).Value;
            Check(busy.OpeningDebt==2&&busy.ClosingDebt==.5&&busy.FirstNeedMs==1&&
                quiet.OpeningDebt==0&&quiet.OutstandingTicks==0&&quiet.LongestRun==0&&
                !quiet.FirstNeedMs.HasValue,"Seyrek okuma ilk zirveyi kaybetmiyor, yeni oturum eski yenileme yükünü taşımıyor");
        }
        static void RollingDemandChecks(){
            SupplyChecks();
            var rows=RollingDemandRows();
            int left=0,right=0;
            foreach(var r in rows){
                int lag=(int)r[0],end=(int)r[1],first=0;
                double max=0,paid=0;
                // Direct convolution of the two analytic pulse trains.
                for(int i=end-249;i<=end;i++){
                    double q=0;
                    for(int foot=0;foot<2;foot++){
                        int phase=(i-foot*lag)%7;
                        if(phase==3||phase==6)q++;
                        if(phase==0||phase==1)q+=.5;
                    }
                    if(q>max){max=q;first=i-end+250;}
                    paid+=q;
                }
                double change=r[9]-r[8];
                if(r[3]>0)left++;
                if(r[4]>0)right++;
                if(paid!=r[5]||r[6]!=max||r[7]!=first||!Near(paid,.75*r[10]+change)||
                    !Near(r[11],.1875+(r[10]+change)*ReserveUnit)||!Near(r[12],r[10]*ReserveUnit/8))
                    throw new Exception("Sliding energy balance "+string.Join(" ",r));
            }
            Check(rows.Length==502&&left>0&&right>0&&rows[1][3]==2&&rows[1][4]==0&&rows[1][5]==214,
                "502 kayar aralıkta devreden sinyaller, harcama, rezerv, ısı ve su aynı zaman dilimine ait");
            var pads=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];load[0]=load[GripMemory.Pads]=.8;
            pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);pads.Observe(.256,load);
            var active=pads.TonicArrivals(.256).Value;
            Array.Clear(load,0,load.Length);
            pads.Observe(1,load);pads.Observe(1.125,load);pads.Observe(1.25,load);
            var quiet=pads.TonicArrivals(1.25).Value;
            Check(active.Carried==2&&active.Spent==214&&quiet.Carried==0&&quiet.Spent==0&&
                !quiet.FirstCostMs.HasValue&&!pads.TonicArrivals(1.38).HasValue,
                "Seyrek okumada önceki iki milisaniye korunuyor, kesintiden sonraki sessizliğe taşınmıyor");
        }
        static void ArrivalCostChecks(){
            RollingDemandChecks();
            var rows=ArrivalCostRows();
            foreach(var r in rows){
                int ms=(int)r[2],lag=(int)r[1];
                int nominal=0;
                for(int j=0;j<=1;j++){
                    int shift=j*lag;
                    nominal+=(ms+4-shift)/7+2*((ms+1-shift)/7);
                }
                // Independent count of emissions and arrivals. The portion
                // still in the tail has not used any of the store yet.
                if(!Near(nominal,r[3]+r[4]+.75*r[7])||!Near(r[8],.00075*ms+(r[7]+r[4])*ReserveUnit)||
                    !Near(r[9],r[7]*ReserveUnit/8))throw new Exception("Arrival balance "+string.Join(" ",r));
                if(ms!=250)continue;
                double peak=r[0]==0?4:3-.5*lag;
                if(!Near(r[5],peak)||r[3]!=0||r[4]!=0||!Near(r[7],848.0/3)||
                    r[0]==1&&!Near(r[6],7)||(r[11]==0)!=(peak==2.5))throw new Exception("Arrival peak");
            }
            Check(rows.Length==1004&&Near(rows[502][10]-rows[753][10],.001*129.5*ReserveUnit),
                "1.004 okumada ertelenmiş maliyet, eksik rezerv, ısı ve su ayrı izleniyor");
            for(int i=1;i<=3;i++){
                var row=rows[502+i];
                if(row[3]!=3-i||row[4]!=2.5-.5*i)throw new Exception("Tail versus debt");
            }
            var pads=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];load[0]=load[GripMemory.Pads]=.8;
            var replay=ArrivalSeries(pads,true,-1);
            var late=ArrivalSeries(pads,true,-1);
            pads.Observe(0,load);pads.Observe(.125,load);pads.Observe(.25,load);
            var first=replay.Read(.25);
            pads.Observe(.251,load);
            double? pending;
            var next=replay.Read(.251,out pending);
            if(!Near(next.StoredJ.Value-first.StoredJ.Value,.00075+2*ReserveUnit)||
                pending!=2*ReserveUnit||late.Read(.251,out pending)!=null||pending.HasValue)
                throw new Exception("Left edge or vanished tail");
            pads.Observe(.376,load);pads.Observe(.501,load);pads.Observe(.502,load);
            if(replay.Read(.502,out pending)!=null||pending.HasValue)throw new Exception("Lost history");
            pads.Clear();Array.Clear(load,0,load.Length);
            pads.Observe(1,load);pads.Observe(1.125,load);pads.Observe(1.25,load);
            var quiet=replay.Read(1.25,out pending);
            Check(pending==0&&Near(quiet.StoredJ.Value,.1875)&&Near(quiet.WaterChangeMg.Value,0),
                "Kayıp aralık sessizlik sayılmıyor, yeni ölçümde eski harcama kalmıyor");
        }
        static void TonicTimingChecks(){
            ArrivalCostChecks();
            var rows=TonicTimingRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                int n=(int)r[0],lag=(int)r[1],end=(int)r[3],total=0,peak=0,first=0;
                for(int t=end-249;t<=end;t++){
                    int a=n*((t%7==6?1:0)+(t>=6+lag&&t%7==(6+lag)%7?1:0));
                    total+=a;
                    if(a>peak){peak=a;first=t-end+250;}
                }
                if(r[4]!=total||r[5]!=peak||r[6]!=first||!Near(r[7],250.0*peak/total))
                    throw new Exception("Arrival phase "+string.Join(" ",r));
                if(r[2]==1)for(int j=4;j<r.Length;j++)
                    if(r[j]!=rows[i-31][j])throw new Exception("Swapped feet");
                if(end!=250)continue;
                double gross=n*212*ReserveUnit/.75;
                if(!Near(r[8],4*n)||!Near(r[9],.1875+gross)||!Near(r[10],gross/8)||
                    lag==1&&!Near(rows[i-62][11]-r[11],112*n*ReserveUnit*.001))
                    throw new Exception("Equal work, different timing "+string.Join(" ",r));
            }
            Check(rows.Length==372,"372 kayar pencerede iki ayağın eşzamanlı sinyalleri birleştiriliyor, yoğunluk ile gereken enerji ayrılıyor");
            var quiet=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            quiet.Observe(0,load);quiet.Observe(.125,load);quiet.Observe(.25,load);
            var zero=quiet.TonicArrivals(.25).Value;
            Check(zero.Total==0&&!zero.PeakToMean.HasValue&&!zero.FirstPeakMs.HasValue&&
                !quiet.TonicArrivals(.376).HasValue,"Ölçülmüş sessizlik, eksik bası kaydı ve tanımsız oran ayrı kalıyor");
        }
        static void PadPhaseChecks(){
            TonicTimingChecks();
            var rows=PadPhaseRows();
            int helped=0,hurt=0;
            foreach(var r in rows){
                int[] q=r[0]==0?new[]{20,0,0,40,0}:new[]{10,10,0,20,20};
                int supply=(int)Math.Round(20*r[1]),cap=(int)Math.Round(10*r[2]);
                int debt=0,peak=0,when=0,failed=0;
                for(int i=0;i<250;i++){
                    int need=debt+q[i%5];
                    if(need>peak){peak=need;when=i+1;}
                    if(need>cap&&failed==0)failed=i+1;
                    debt=need-Math.Min(supply,debt);
                }
                if(failed!=r[3]||!Near(peak,r[4]*10)||!Near(when,r[5])||!Near(debt,r[6]*10))
                    throw new Exception("Peak timing "+string.Join(" ",r));
            }
            for(int i=0;i<448;i++){
                var a=rows[i];var b=rows[i+448];
                if(a[3]>0&&b[3]==0)helped++;
                if(a[3]==0&&b[3]>0)hurt++;
                if(!Near(a[7],b[7])||!Near(a[8],b[8])||
                    a[1]==.75&&!Near(a[9]-b[9],(150+1.0/6)*ReserveUnit*.001))
                    throw new Exception("Heat timing");
            }
            Check(rows.Length==896&&helped==6&&hurt==0,
                "448 çiftte aynı toplam harcamaya rağmen bir milisaniyelik ayrım gereken kapasiteyi değiştirebiliyor");
            var p=new double[PlantarAfferents.Pads];
            var pads=new PlantarAfferents();
            var replay=ReserveReplay(pads,8,2,.75);
            for(int i=0;i<=10;i++)pads.Observe(i*.025,p);
            var zero=replay.Read(.25);
            p[0]=p[1]=.8;
            for(int i=11;i<=20;i++)pads.Observe(i*.025,p);
            var active=replay.Read(.5);
            pads.Clear();p[0]=p[1]=0;
            for(int i=0;i<=10;i++)pads.Observe(i*.025,p);
            Check(zero.MinimumReserveJ==0&&!zero.PeakDemandSeconds.HasValue&&active.PeakDemandSeconds>.25&&
                replay.Read(.25).MinimumReserveJ==0&&!replay.Read(.25).PeakDemandSeconds.HasValue,
                "Yüksüz aralıkta tepe zamanı yok, yeni duyusal kayda eski kapasite gereksinimi taşınmıyor");
        }
        static void EfficiencyChecks(){
            PadPhaseChecks();
            var rows=EfficiencyRows();
            int complete=0;
            foreach(var r in rows){
                // Independent integer inventory model. One step costs
                // 20,0,0,40,0 tenths and repays 10,12,15 or 20 tenths.
                int capacity=(int)Math.Round(10*r[1]),stock=capacity,failed=0;
                int refill=(int)Math.Round(20*r[0]);
                double heat=0,area=0;
                for(int t=1;t<=250;t++){
                    int spend=t%5==1?20:t%5==4?40:0;
                    if(stock<spend){failed=t;break;}
                    int gain=Math.Min(capacity-stock,refill);
                    stock+=gain-spend;
                    double delta=.00075+.1*ReserveUnit*(spend+gain*(1/r[0]-1));
                    area+=.001*(heat+.5*delta);heat+=delta;
                }
                if(r[2]!=failed)throw new Exception("Efficiency shortfall");
                if(failed!=0)continue;
                complete++;
                double debt=4-2*r[0]+49*Math.Max(0,6-10*r[0]);
                double gross=(300-debt)/r[0];
                if(!Near(debt,r[3])||!Near(gross,r[4])||gross>498||
                    !Near(.1875+(gross+debt)*ReserveUnit,r[5])||!Near(heat,r[5])||
                    !Near(gross*ReserveUnit/8,r[6])||!Near(area,r[7]))
                    throw new Exception("Net vs gross energy");
            }
            Check(rows.Length==448&&complete>0&&rows[12][2]==14&&rows[2*112+8][2]==6,
                "448 depo ve verim çiftinde yenileme gücü sınırlı kalıyor, kayıp ısı ve oksijene bağlı su yalnızca bir kez sayılıyor");
            int invalid=0;
            foreach(double eta in new[]{0,-1,1.001,double.NaN,double.PositiveInfinity})
                try{new HeatWaterBalance.SensoryReserve(1,1,eta);}catch(ArgumentOutOfRangeException){invalid++;}
            Check(invalid==5,"Sıfır, geçersiz ve birden büyük enerji dönüşüm verimleri reddediliyor");
        }
        static void ReserveChecks(){
            EfficiencyChecks();
            var rows=ReserveRows();
            int valid=0;
            // Each suffix bounds the backlog. A pulse in the first tick of
            // the suffix can be repaid only from the second tick onward.
            int[] cost={2,0,0,4,0};
            double area=.375*.25*.25;
            for(int i=1;i<=250;i++)area+=cost[(i-1)%5]*ReserveUnit*(250.5-i)*.001;
            for(int rate=0;rate<=4;rate++){
                int[] need=new int[251];int debt=0;
                for(int t=1;t<=250;t++){
                    need[t]=debt+cost[(t-1)%5];
                    int sum=0;debt=0;
                    for(int i=t;i>0;i--){
                        sum+=cost[(i-1)%5];
                        debt=Math.Max(debt,sum-rate*(t-i));
                    }
                }
                for(int capacity=0;capacity<=300;capacity++){
                    var row=rows[rate*301+capacity];
                    int first=Array.FindIndex(need,n=>n>capacity);
                    if(row[2]!=Math.Max(0,first))throw new Exception("First shortage");
                    if(first>=0)continue;
                    valid++;
                    double refill=(300-debt)*ReserveUnit;
                    if(!Near(row[3],debt*ReserveUnit)||!Near(row[4],.5+refill)||
                        !Near(row[5],.1875+300*ReserveUnit)||!Near(row[6],refill/8)||!Near(row[7],area)||
                        !Near(row[5]+.3125-row[4],row[3]))throw new Exception("Reserve balance");
                }
            }
            Check(rows.Length==1505&&valid>0&&rows[305][2]==6&&rows[606][3]==2*ReserveUnit&&rows[1208][3]==0,
                "1.505 farklı depoda ilk yetersiz aralık, ısı ve oksijene bağlı su birbirinden bağımsız hesaplarla doğrulanıyor");
            var p=new double[PlantarAfferents.Pads];p[0]=p[1]=.8;
            var pads=new PlantarAfferents();
            var fast=ReserveReplay(pads,4,2);var slow=ReserveReplay(pads,4,2);
            var lost=ReserveReplay(pads,4,2);var broken=ReserveReplay(pads,4,1);
            var direct=ReserveReplay(pads,-1,0);
            for(int t=0;t<=750;t+=25){
                if(t==275)p[0]=p[1]=0;
                double at=t*.001;pads.Observe(at,p);
                if(t<250)continue;
                var b=fast.Read(at);var a=direct.Read(at);
                if(b==null||!Near(b.StoredJ.Value,a.StoredJ.Value)||!Near(b.HeatAreaJs.Value,a.HeatAreaJs.Value)||
                    !Near(a.WaterChangeMg.Value-b.WaterChangeMg.Value,b.UnreplenishedJ/8))
                    throw new Exception("Draw vs repayment");
                if(t%250==0&&slow.Read(at).WaterChangeMg!=b.WaterChangeMg)throw new Exception("Replay drift");
                if(t==250)lost.Read(at);
                if(broken.Read(at)!=null||broken.ShortfallMs!=6)throw new Exception("Forgot shortage");
            }
            Check(fast.Read(.75).UnreplenishedJ==0&&lost.Read(.75)==null&&lost.ShortfallMs==null&&
                ReserveReplay(pads,4,2).Read(.75)==null,
                "Yük kalkınca ölçülen toparlanma tamamlanıyor, kayıp aralık enerji deposunu doldurmuyor");
            pads.Clear();
            for(int i=0;i<=10;i++)pads.Observe(i*.025,p);
            int rejected=0;
            try{new HeatWaterBalance.SensoryReserve(-1,0);}catch(ArgumentOutOfRangeException){rejected++;}
            try{new HeatWaterBalance.SensoryReserve(1,double.NaN);}catch(ArgumentOutOfRangeException){rejected++;}
            Check(rejected==2&&broken.ShortfallMs==null&&broken.Read(.25).UnreplenishedJ==0,
                "Yeni kesintisiz kayıt bağımsız başlıyor, geçersiz kapasite ve yenilenme hızı reddediliyor");
        }
        static void PopulationChecks(){
            ReserveChecks();
            var rows=PopulationRows();
            var reference=new Dictionary<int,double[]>();
            foreach(var r in rows){
                int t=(int)r[0],key=t+2000*(int)r[2]+4000*(int)r[3];
                double dt=t*.001;
                if(r[1]==25)reference.Add(key,r);
                else for(int i=4;i<r.Length;i++)if(reference[key][i]!=r[i])throw new Exception("Population schedule");
                if(!Near(r[4]+r[5]-.75*dt,r[7])||!Near(r[7]+1.25*dt,r[6])||
                    !Near((r[6]-2*dt)/8-dt,r[8]))throw new Exception("Duplicated baseline");
                if(r[3]!=0)continue;
                // Two pads. First crossings at 3 and 1 ms, then periods
                // of 7 and 5 ms. Sum each impulse over its remaining time.
                double q=0,area=0;
                foreach(int first in new[]{3,1})for(int tick=first;tick<=t;tick+=first+4){
                    q+=2;area+=2*(t-tick+.5);
                    if(tick+3<=t){q+=4;area+=4*(t-tick-3+.5);}
                }
                q/=4096;area/=4096000;
                if(!Near(r[7],.75*dt+q)||!Near(r[9],.375*dt*dt+area)||
                    !Near(r[10],.5*dt*dt-area/8)||!Near(r[11],dt)||!Near(r[12],r[9])||!Near(r[13],r[10]))
                    throw new Exception("Heat and water integrals");
            }
            Check(rows.Length==168&&Near(rows[0][7],.3125)&&Near(rows[0][8],-.234375)&&
                Near(rows[0][9],.75*.25*.25/2+64070.0/4096000)&&Near(rows[0][4]+rows[0][5],.5),
                "İki duyu kanalının atımları aynı milisaniyede birleşiyor, temel ısı ve su akışları bir kez sayılıyor");
            var source=new PlantarAfferents();
            var all=new HeatWaterBalance.SensorySet();
            var p=new double[PlantarAfferents.Pads];
            for(int foot=0;foot<2;foot++)for(int c=0;c<PlantarAfferents.Channels;c++)all=all.With(foot,c);
            for(int i=0;i<=10;i++){
                p[0]=i<5?.8:0;p[GripMemory.Pads+3]=i<4?0:.65;
                source.Observe(.025*i,p);
            }
            foreach(bool activity in new[]{false,true}){
                double cost=0;
                for(int foot=0;foot<2;foot++)for(int c=0;c<PlantarAfferents.Channels;c++){
                    var w=source.ReleaseAt(.25,foot,c).Value;
                    cost+=w.Emitted+2*w.Arrivals+4*(activity?w.ActivitySum:w.Sum)+
                        12*(activity?w.ActivityPulses:w.RelayPulses);
                }
                var series=new HeatWaterBalance.SensorySeries(source,all,activity,SensoryFlux(),.5,4,.5,
                    1.0/4096,2.0/4096,4.0/4096,12.0/4096);
                if(!Near(series.Read(.25).StoredJ.Value,.1875+cost/4096))throw new Exception("Two feet");
            }
            int caught=0;
            try{all.With(-1,0);}catch(ArgumentOutOfRangeException){caught++;}
            try{all.With(0,PlantarAfferents.Channels);}catch(ArgumentOutOfRangeException){caught++;}
            try{new HeatWaterBalance.SensorySeries(source,new HeatWaterBalance.SensorySet(),true,SensoryFlux(),.5,4,.5,0,0,0,0);}
            catch(ArgumentException){caught++;}
            Check(caught==3,"İki ayakta on kanalın salım ve çıkış maliyeti bağımsız toplamla aynı, boş seçim ve geçersiz kanallar reddediliyor");
        }
        static void OverlapBudgetChecks(){
            PopulationChecks();
            var rows=OverlapBudgetRows();
            var reference=new Dictionary<int,double[]>();
            int repeat=0;
            foreach(var r in rows){
                int t=(int)r[0],key=t+2000*(int)r[2]+4000*(int)r[3];
                if(r[1]==25)reference.Add(key,r);
                else{
                    for(int i=4;i<=9;i++)if(r[i]!=reference[key][i])throw new Exception("Read schedule");
                    repeat++;
                }
                if(r[3]!=0)continue;
                // Independent sum over all emission and arrival times.
                // Each cost builds linearly during the tick carrying it.
                double q=0,area=.375*Math.Pow(t*.001,2);
                for(int i=3;i<=t;i+=7){
                    q+=2.0/4096;
                    area+=2.0/4096*(t-i+.5)*.001;
                    if(i+3<=t){
                        q+=4.0/4096;
                        area+=4.0/4096*(t-i-3+.5)*.001;
                    }
                }
                if(!Near(r[6],2*t*.001+q)||!Near(r[7],.75*t*.001+q)||!Near(r[8],q/8)||
                    !Near(r[9],area))throw new Exception("Independent tick sum");
            }
            Check(rows.Length==168&&repeat==44,
                "168 okumada zaman aralığı örtüşse de ısı, su ve birikmiş ısı alanı her atımı yalnız bir kez kullanıyor");
            Check(rows[0][4]==72&&rows[0][5]==70&&rows[5][4]==72&&rows[5][5]==70&&
                Near(rows[5][6],.828125)&&Near(rows[5][7],.359375)&&Near(rows[5][8],.009765625),
                "Aynı görünen iki pencerede araya gelen 36 gönderim ve 36 varış fark alınca kaybolmuyor");
            var p=new double[PlantarAfferents.Pads];p[0]=p[1]=.8;
            var pads=new PlantarAfferents();
            var s=SeriesFor(pads);var silent=SeriesFor(pads,false,false,1);
            for(int t=0;t<=250;t+=25)pads.Observe(t*.001,p);
            var first=s.Read(.25);
            var other=silent.Read(.25);
            for(int t=275;t<=500;t+=25)pads.Observe(t*.001,p);
            var joined=s.Read(.5);
            Check(Near(joined.Seconds,.5)&&s.Segment==1&&Near(other.StoredJ.Value,.1875)&&
                other.WaterChangeMg==0&&s.Read(.626)==null&&s.Read(.5)==joined,
                "Bitişik iki pencere birleşiyor, sessiz ayağın taban maliyeti var, eski ölçüm yeniden eklenmiyor");
            for(int t=525;t<=750;t+=25)pads.Observe(t*.001,p);
            pads.Observe(.751,p);
            var fresh=s.Read(.751);
            bool expired=false;
            try{pads.ReleaseTick(501,0,0);}catch(ArgumentOutOfRangeException){expired=true;}
            Check(expired&&s.Segment==2&&s.StartMs==501&&Near(fresh.Seconds,.25)&&
                Near(fresh.StoredJ.Value,HeatWaterBalance.SensoryWindow(pads.ReleaseAt(.751,0,0),
                    false,SensoryFlux(),.5,4,.5,1.0/4096,2.0/4096,0,0).StoredJ.Value),
                "Bir milisaniye bile kayıpsa yalnız ölçülebilen dönemle yeni bilanço başlıyor");
            pads.Clear();
            if(s.Read(0)!=null)throw new Exception("Missing series");
            for(int t=0;t<=750;t+=25)pads.Observe(t*.001,p);
            pads.Observe(.751,p);
            var reset=s.Read(.751);
            Check(s.Segment==3&&s.StartMs==501&&reset!=fresh&&reset.StoredJ==fresh.StoredJ&&
                Near(first.Seconds,.25),"Aynı zamana dönen yeni akış önceki okumayla karışmıyor");
        }
        static void SensoryBalanceChecks(){
            OverlapBudgetChecks();
            var sample=new PlantarAfferents.ReleaseWindow{Emitted=4,Arrivals=3,Sum=2.5,RelayPulses=1};
            var flux=SensoryFlux();
            var b=HeatWaterBalance.SensoryWindow(sample,false,flux,.5,4,.5,1.0/256,2.0/256,4.0/256,12.0/256);
            Check(b.Seconds==.25&&b.MetabolicJ==.625&&b.StoredJ==.3125&&
                b.MetabolicWaterMg==.078125&&b.WaterChangeMg==.015625,
                "Dört ayrı duyusal maliyet aynı oksijen hesabından ısı ve suya bir kez geçiyor");
            var quiet=HeatWaterBalance.SensoryWindow(default(PlantarAfferents.ReleaseWindow),true,flux,.5,4,.5,1,2,4,12);
            var missing=HeatWaterBalance.SensoryWindow(null,true,flux,.5,4,.5,1,2,4,12);
            flux.DrinkingMgPerSec=null;
            var partial=HeatWaterBalance.SensoryWindow(sample,false,flux,.5,4,.5,0,0,0,0);
            Check(quiet.StoredJ==.1875&&quiet.WaterChangeMg==0&&missing==null&&
                partial.StoredJ==quiet.StoredJ&&!partial.WaterChangeMg.HasValue,
                "Sessizlik, eksik pencere ve bilinmeyen su alımı birbirine dönüşmüyor");
            int rejected=0;
            foreach(double bad in new[]{-1.0,double.NaN,double.PositiveInfinity}){
                try{HeatWaterBalance.SensoryWindow(sample,false,flux,.5,4,.5,0,bad,0,0);}
                catch(ArgumentOutOfRangeException){rejected++;}
            }
            flux.MetabolicW=1;
            try{HeatWaterBalance.SensoryWindow(sample,false,flux,.5,4,.5,0,0,0,0);}
            catch(ArgumentException){rejected++;}
            Check(rejected==4,"Negatif veya sonlu olmayan birim maliyet ve ikinci metabolizma kaynağı reddediliyor");
            var rows=SensoryBudgetRows();
            foreach(var r in rows){
                // Voltage first crosses at t=3. Four refractory ticks, then
                // three integration ticks. Count both sides of each delay.
                int sent=0,arrived=0;
                for(int i=3;i<=r[0];i+=7){
                    if(i>r[0]-250)sent+=2;
                    if(i+3>r[0]-250&&i+3<=r[0])arrived+=2;
                }
                double q=(sent+2*arrived+4*r[5]+12*r[6])/4096;
                if(r[3]!=sent||r[4]!=arrived||!Near(r[7],.5+q)||!Near(r[8],.1875+q)||
                    !Near(r[9],.0625+q/8)||!Near(r[10],q/8))throw new Exception("Delayed cost");
            }
            Check(rows.Length==16&&rows[0][3]==72&&rows[0][4]==70&&rows[4][3]==70&&rows[4][4]==72,
                "Dört bitişik pencerede iletim gecikmesi sınırda gönderim ile varışı ayrı sayıyor");
            Check(rows[6][8]==rows[14][8]&&rows[7][5]==rows[15][5]&&rows[7][6]==18&&rows[15][6]==0&&
                Near(rows[7][8]-rows[15][8],216.0/4096)&&Near(rows[7][10]-rows[15][10],27.0/4096),
                "Aynı 72 varışta parmak dağılımının farkı yalnızca ilgili karşılaştırma kolunda kalıyor");
        }
        static void ReleaseChecks(){
            SensoryBalanceChecks();
            var train=ReleaseRows();
            var sums=new double[]{3.852548044,4.836753720,4.676253027};
            var expected=new double[]{.970245596,.980027772,.975908029};
            for(int group=0;group<3;group++){
                double total=0,r=1;int start=group*7;
                for(int i=0;i<=6;i++){
                    var row=train[start+i];
                    if(i>0)r=1-(1-r*.75)*Math.Exp((train[start+i-1][2]-row[2])/80.0);
                    if(!Near(row[3],r))throw new Exception("Tick error");
                    if(i<6)total+=row[3];
                }
                Check(Math.Abs(total-sums[group])<1e-8&&Math.Abs(train[start+6][3]-expected[group])<1e-8,
                    "Altı atım ve 250 ms sonra bağımsız toparlanma hesabı, dizi "+(group+1));
            }
            var curve=RecoveryRows();bool ordered=true;
            for(int i=0;i<8;i++){
                var a=curve[i];var b=curve[i+8];
                ordered&=a[1]==b[1]&&a[2]<b[2]&&a[3]<b[3]&&
                    Near(b[3]-a[3],.75*(b[2]-a[2])*Math.Exp(-a[1]/80));
            }
            Check(ordered,"Tek zaman sabitli hesabın iki toparlanma eğrisi kesişmiyor");
            // Independent reference sums each past arrival, without maintaining an activity state.
            foreach(var row in curve){
                double predicted=1;int spacing=(int)row[0];
                for(int i=1;i<=10;i++){
                    int last=(i-1)*spacing;
                    double interval=i==10?row[1]:spacing,area=0;
                    for(int k=0;k<i;k++){
                        int age=last-k*spacing;
                        area+=40*(Math.Exp(-age/40.0)-Math.Exp(-(age+interval)/40.0));
                    }
                    predicted=1-(1-.75*predicted)*Math.Exp(-(interval+.25*area)/80);
                    if(i>=9&&Math.Abs(predicted-row[i-5])>1e-12)throw new Exception("Integrated history");
                }
            }
            Check(curve[2][5]<curve[10][5]&&curve[3][5]>curve[11][5]&&
                Math.Abs(curve[2][5]-.778211695121)<1e-10&&Math.Abs(curve[3][5]-.853333646655)<1e-10,
                "Örnek kazançta iki sıra 50 ve 75 ms arasında yer değiştiriyor, sıfırda sabit model korunuyor");
            var trace=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            // Drive the same single pad at a constant load. Independently
            // accumulate the last 250 actual arrivals and comparison spikes.
            var source=new PlantarAfferents.Cell();
            var terminal=new PlantarAfferents.Synapse();
            var relay=new PlantarAfferents.Cell();
            var weights=new double[1001];var spikes=new int[1001];
            var altWeights=new double[1001];var recent=new PlantarAfferents.ActivityRecovery();
            var altSpikes=new int[1001];double voltage=0;int ready=0;
            double twinVoltage=0;int twinReady=0,twinCount=0;
            // Direct convolution of all past arrivals, followed by a separate
            // membrane calculation. This does not read the running conductance.
            load[0]=.8;
            trace.Observe(0,load);
            bool exact=true,silent=true;
            for(int t=1;t<=1000;t++){
                weights[t]=terminal.Advance(source.StepCurrent(4.8));
                spikes[t]=relay.StepCurrent(terminal.WeightedConductance)?1:0;
                if(weights[t]>0)altWeights[t]=recent.Receive(t,PlantarAfferents.ActivityRecovery.ExampleGain);
                double drive=0;
                for(int j=1;j<=t;j++)if(altWeights[j]!=0)drive+=altWeights[j]*Math.Exp((j-t)/12.0);
                if(t>=ready){
                    voltage=drive+(voltage-drive)*Math.Exp(-.1);
                    if(voltage>=1){altSpikes[t]=1;voltage=0;ready=t+5;}
                }
                if(t>=twinReady){
                    twinVoltage=2*drive+(twinVoltage-2*drive)*Math.Exp(-.1);
                    if(twinVoltage>=1){if(t>750)twinCount++;twinVoltage=0;twinReady=t+5;}
                }
                if(t%25!=0)continue;
                trace.Observe(t*.001,load);
                var result=trace.ReleaseAt(t*.001,0,0);
                if(t<250){exact&=!result.HasValue;continue;}
                var p=result.Value;int n=0,fired=0,altFired=0;double sum=0,altSum=0;
                for(int i=t-249;i<=t;i++){
                    sum+=weights[i];altSum+=altWeights[i];if(weights[i]>0)n++;fired+=spikes[i];altFired+=altSpikes[i];
                }
                var blank=trace.ReleaseAt(t*.001,1,0).Value;
                exact&=n>0&&Near(p.ActivityMean.Value,altSum/n)&&p.Arrivals==n&&Near(p.Mean.Value,sum/n)&&p.RelayPulses==fired&&p.ActivityPulses==altFired;
                silent&=blank.ActivityMean==null&&blank.Arrivals==0&&blank.Mean==null&&blank.RelayPulses==0&&blank.ActivityPulses==0;
            }
            Check(exact&&silent&&trace.ReleaseAt(1,0,0).Value.RelayPulses!=trace.Pulses(0,0),
                "250 ms halka penceresi her atımı bir kez sayıyor, sessiz ayağın ortalaması yok");
            var twin=new PlantarAfferents();var pair=(double[])load.Clone();pair[1]=.8;
            for(int i=0;i<=40;i++)twin.Observe(i*.025,pair);
            var pairWindow=twin.ReleaseAt(1,0,0).Value;
            var steady=trace.ReleaseAt(1,0,0).Value;
            Console.WriteLine("    Tek yüzey {0} varış, {1} / {2} çıkış. İki yüzey {3} varış, {4} / {5} çıkış.",
                steady.Arrivals,steady.RelayPulses,steady.ActivityPulses,
                pairWindow.Arrivals,pairWindow.RelayPulses,pairWindow.ActivityPulses);
            Check(pairWindow.ActivityPulses==twinCount&&twinCount==18&&pairWindow.RelayPulses==0&&
                steady.RelayPulses==0&&steady.ActivityPulses==0,
                "Aynı parmağın iki girişini alan hücrede etkinliğe bağlı çıkış doğrudan toplamla eşleşiyor");
            var slower=new PlantarAfferents();
            for(int i=0;i<=10;i++)slower.Observe(i*.1,pair);
            var delayed=slower.ReleaseAt(1,0,0).Value;
            Check(delayed.ActivityPulses==pairWindow.ActivityPulses&&delayed.ActivitySum==pairWindow.ActivitySum&&
                delayed.RelayPulses==pairWindow.RelayPulses&&delayed.Arrivals==pairWindow.Arrivals,
                "Sabit yükte iki ayrı toparlanma modeli 10 ve 40 Hz örneklemede aynı sayıları veriyor");
            var separate=new PlantarAfferents();pair[1]=0;pair[3]=.8;
            for(int i=0;i<=10;i++)separate.Observe(i*.1,pair);
            var across=separate.ReleaseAt(1,0,0).Value;
            Check(across.Arrivals==pairWindow.Arrivals&&Near(across.ActivityMean.Value,pairWindow.ActivityMean.Value)&&
                across.ActivityPulses==2*steady.ActivityPulses&&across.RelayPulses==2*steady.RelayPulses,
                "İki parmağa dağılan aynı girişler birbirinin eşiğine eklenmiyor");
            Check(Near(pairWindow.ActivityMean.Value,steady.ActivityMean.Value)&&pairWindow.Arrivals==2*steady.Arrivals&&Near(pairWindow.Mean.Value,steady.Mean.Value),
                "Aynı parmağın iki ayrı yüzeyi eşzamanlı atım gönderdiğinde biri diğerinin iletimini azaltmıyor");
            for(int i=0;i<5;i++)trace.Observe(1,load);
            var repeat=trace.ReleaseAt(1,0,0).Value;
            Check(repeat.Arrivals==steady.Arrivals&&repeat.ActivitySum==steady.ActivitySum&&repeat.ActivityPulses==steady.ActivityPulses&&repeat.Sum==steady.Sum&&repeat.RelayPulses==steady.RelayPulses&&
                !trace.ReleaseAt(1.126,0,0).HasValue,"Tekrarlanan ölçüm sinapsı tüketmiyor, süresi geçen ölçüm görünmüyor");
            trace.Observe(2,load);
            trace.Observe(2.125,load);trace.Observe(2.25,load);
            var first=trace.ReleaseAt(2.25,0,0).Value;
            var other=new PlantarAfferents();
            for(int i=0;i<=10;i++)other.Observe(i*.025,load);
            var rebuilt=other.ReleaseAt(.25,0,0).Value;
            Check(first.ActivitySum==rebuilt.ActivitySum&&first.ActivityPulses==rebuilt.ActivityPulses&&first.Sum==rebuilt.Sum&&first.Arrivals==rebuilt.Arrivals&&first.RelayPulses==rebuilt.RelayPulses,
                "Ölçüm arası açılınca durum temizleniyor ve eşit yükte örnek sıklığı sonucu değiştirmiyor");
        }
    }
}
