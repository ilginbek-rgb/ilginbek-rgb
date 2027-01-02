using System;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        // The default trial has a single pad on one foot. A two-foot
        // replay can vary the release price at fixed full-release cost.
        internal static FootBalance TransitBill(PlantarAfferents.ReleaseWindow[] series,BodyFlux flux,
            PlantarAfferents.ReleaseWindow[] right=null,double capacity=2,double scaled=.001){
            if(right!=null&&right.Length!=series.Length)throw new ArgumentException("Foot clocks differ");
            flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return AdvanceFootEvents(0,series.Length,null,flux,.5,4,.5,.001,.002-scaled,.0005,
                new SensoryReserve(capacity,2,.75),0,null,new RespiratoryLag(.1875,40),scaled,
                (tick,side)=>side==0?series[tick-1]:right==null?default(PlantarAfferents.ReleaseWindow):right[tick-1]);
        }
    }

    public static partial class Checks
    {
        // Read past emission bits by absolute index, without the transit
        // registers. Compute resource recovery between successive arrivals.
        static void ConductionClockChecks(){
            var random=new Random(389814);
            var source=new StretchChannel();
            var cells=new PlantarAfferents.Cell[3];
            int seen=0;
            for(int t=1;t<=4096;t++){
                double input=12*random.NextDouble()-3;
                int expected=0,mask;
                for(int e=0;e<3;e++)
                    if(cells[e].StepCurrent(Math.Max(0,input)*(.5*(1<<e))))expected|=1<<e;
                source.Advance(input,t,out mask);
                if(mask!=expected)throw new Exception("Emission identity lost");
                seen|=1<<mask;
            }
            Check(seen==255,"Üç duyarlılığın sekiz olası atım birleşimi ayrı reseptör kayıtlarıyla uyuşuyor");
            int steps=0;
            foreach(bool activity in new[]{false,true})
            for(int i=3;i<=5;i++)for(int j=3;j<=5;j++)for(int k=3;k<=5;k++){
                var delays=new[]{i,j,k};
                var threshold=new RelayThreshold(.25,false);
                var receiver=new PadConduction(i,j,k,activity,threshold);
                var train=new int[512];
                var previous=new int[3];
                var missing=new double[3];var trace=new double[3];
                var cell=new PlantarAfferents.Cell();
                double mean=0,drive=0;
                for(int t=0;t<train.Length;t++){
                    train[t]=t<500?random.Next(8):0;
                    int sent=0,arrived=0;
                    double release=0;
                    for(int e=0;e<3;e++){
                        if((train[t]&(1<<e))!=0)sent++;
                        int from=t-delays[e];
                        if(from<0||(train[from]&(1<<e))==0)continue;
                        arrived++;
                        double gap=t-previous[e],left=Math.Exp(-gap/40);
                        double elapsed=gap+(activity?10*trace[e]*(1-left):0);
                        double weight=1-missing[e]*Math.Exp(-elapsed/80);
                        release+=weight;
                        previous[e]=t;missing[e]=1-.75*weight;trace[e]=1+trace[e]*left;
                    }
                    drive=drive*Math.Exp(-1.0/12)+release;
                    bool fired=threshold.Step(ref cell,drive,ref mean);
                    var y=receiver.Advance(train[t]);
                    if(y.Emitted!=sent||y.Arrivals!=arrived||!NearToe(y.Sum,release)||y.RelayPulses!=(fired?1:0))
                        throw new Exception("Transit disagrees with indexed arrivals");
                    steps++;
                }
            }
            int caught=0;
            foreach(int bad in new[]{int.MinValue,2,6,int.MaxValue}){
                try{new PadConduction(3,bad,5,false,new RelayThreshold());}
                catch(ArgumentOutOfRangeException){caught++;}
            }
            var p=new PadConduction(3,4,5,false,new RelayThreshold());
            p.Advance(7);var copy=p;
            foreach(int bad in new[]{-1,8,16}){
                try{p.Advance(bad);}
                catch(ArgumentOutOfRangeException){caught++;}
            }
            for(int t=1;t<=PadConduction.QuietMs;t++){
                var a=p.Advance(0);var b=copy.Advance(0);
                if(a.Arrivals!=(t>=3&&t<=5?1:0)||a.Sum!=b.Sum||a.RelayPulses!=b.RelayPulses)
                    throw new Exception("Invalid mask advanced transit");
            }
            Check(caught==7&&steps==27648,"27 gecikme düzeni ve iki toparlanma modelinde 27.648 adım bağımsız varış hesabıyla uyuşuyor");
        }

        // Two copies each of the three common delays match all six
        // permutations exactly at each ending and millisecond in aggregate.
        static readonly int[,] ConductionLayout={
            {3,3,3},{4,4,4},{5,5,5},
            {3,4,5},{3,5,4},{4,3,5},{4,5,3},{5,3,4},{5,4,3}
        };
        static PadConduction ConductionReceiver(int j,bool active,RelayThreshold threshold){
            return new PadConduction(ConductionLayout[j,0],ConductionLayout[j,1],ConductionLayout[j,2],active,threshold);
        }

        sealed class TransitStats {
            internal int Paths,More,Fewer,Equal,TimeOnly,Before,After,Overlap;
            internal int SameEnergyPeak,SameEnergyWater;
            internal long Common,Spread;
            internal double Input,Peak,Heat,Water;
        }

        // The slow path rejoins the fast one exactly at +/- width.
        // For z=t/width, the derivative inside is
        // 1 - .8*(1-z²)²*(1-7*z²). It is .2 at the tangent and
        // positive throughout. The first two derivatives join smoothly.
        static double TransitTime(double t,double width){
            if(Math.Abs(t)>=width)return t;
            double z=t/width,h=1-z*z;
            return t*(1-.8*h*h*h);
        }

        static int ConductionPath(int duration,double depth,bool slow,int stride,bool active,
                                  RelayThreshold threshold,TransitStats stats,int span,int phase){
            const int cut=50;
            int steps=cut+PadConduction.QuietMs;
            var channels=new PadConduction[9];
            var trains=new PlantarAfferents.ReleaseWindow[9][];
            for(int j=0;j<9;j++){
                channels[j]=ConductionReceiver(j,active,threshold);
                trains[j]=new PlantarAfferents.ReleaseWindow[steps];
            }
            var source=new StretchChannel(active,threshold);
            var pad=new PadOnset(active,threshold);
            var levels=new double[24];
            pad.Observe(0,levels,0);
            double tissue=0,baseline=0;
            bool timing=false;
            int during=0,total=0;
            for(int t=0;t<steps;t++){
                double input=0;
                if(t<cut){
                    if(t%stride==phase){
                        double time=slow&&span>0?TransitTime(t,Math.Min(span,.5*duration)):t;
                        levels[0]=BranchDepth(Life.Unit(.5+time/duration),depth,slow&&span==0);
                        pad.Observe(t*.001,levels,0);
                    }
                    PlantarAfferents.Deform(levels[0],ref tissue,ref baseline,true);
                    input=12*(tissue-baseline);
                }
                // Cutting emissions leaves all terminals and relays running.
                int mask;
                long sent=source.Sent,arrivals=source.Received,relays=source.Relayed;
                double amount=source.Advance(input,t+1,out mask);
                if(t>=cut&&mask!=0)throw new Exception("Late emission");
                int unmatched=0,difference=0;
                double residual=0;
                for(int j=0;j<9;j++){
                    var w=trains[j][t]=channels[j].Advance(mask);
                    if(w.Emitted!=source.Sent-sent)throw new Exception("Shared emissions changed");
                    if(j==0&&(w.Arrivals!=source.Received-arrivals||w.RelayPulses!=source.Relayed-relays||w.Sum!=amount))
                        throw new Exception("Uniform 3 ms control");
                    int sign=j<3?-2:1;
                    unmatched+=sign*w.Arrivals;residual+=sign*w.Sum;difference+=sign*w.RelayPulses;
                    if(j<3)stats.Common+=2*w.RelayPulses;else stats.Spread+=w.RelayPulses;
                }
                if(unmatched!=0||!NearToe(residual,0))throw new Exception("Unmatched input at relay");
                if(difference!=0)timing=true;
                total+=difference;
                if(t==cut-1){
                    pad.Observe(.05,levels,1);
                    var original=pad.Read(0);
                    if(original.Sent!=source.Sent||original.Received!=source.Received||original.Relayed!=source.Relayed||
                       original.Conductance!=source.Conductance)throw new Exception("Geometry replay");
                    during=total;
                }
            }
            if(during!=0)stats.Before++;
            if(total!=0)stats.After++;
            if(total!=0&&during!=0)stats.Overlap++;
            if(total>0)stats.More++;else if(total<0)stats.Fewer++;
            else{stats.Equal++;if(timing)stats.TimeOnly++;}
            double inputDelta=0,heat=0,water=0,peak=0;
            for(int j=0;j<9;j++){
                var bill=HeatWaterBalance.TransitBill(trains[j],SensoryFlux());
                if(bill.Signals.Emissions!=source.Sent||bill.Signals.Arrivals!=source.Sent)
                    throw new Exception("Incomplete terminal history");
                int sign=j<3?-2:1;
                inputDelta+=sign*SkinClosure(bill,scaled:.001);
                heat+=sign*bill.Body.StoredJ.Value;
                water+=sign*bill.Body.WaterChangeMg.Value;
                peak+=sign*bill.LeftMinimumJ;
                var copy=channels[j];
                for(int t=0;t<80;t++){
                    var w=copy.Advance(0);
                    if(w.Arrivals!=0||w.RelayPulses!=0)throw new Exception("Short quiet limit");
                }
            }
            if(!NearToe(inputDelta,total*.0005/.75))throw new Exception("Cost outside the relay");
            if(total==0){
                if(!NearToe(peak,0))stats.SameEnergyPeak++;
                if(!NearToe(water,0))stats.SameEnergyWater++;
            }
            stats.Input+=inputDelta;stats.Peak+=peak;stats.Heat+=heat;stats.Water+=water;
            stats.Paths++;
            return total;
        }

        static void ConductionPairs(int stride,bool active,double gain,bool varied,int span=0,int phase=0){
            var stats=new TransitStats();var threshold=new RelayThreshold(gain,false);
            int changed=0,opposite=0,commonChanged=0,spreadChanged=0;
            for(int d=0;d<10;d++)for(int s=0;s<20;s++){
                int length=(varied?9:10)+10*d;
                double depth=(varied?.025:.05)+.05*s;
                long before=stats.Common,other=stats.Spread;
                int a=ConductionPath(length,depth,true,stride,active,threshold,stats,span,phase);
                long middle=stats.Common,x=stats.Spread;
                int b=ConductionPath(length,depth,false,stride,active,threshold,stats,span,phase);
                if(middle-before!=stats.Common-middle)commonChanged++;
                if(x-other!=stats.Spread-x)spreadChanged++;
                if(a!=b)changed++;
                if(a*b<0)opposite++;
            }
            Console.WriteLine("    Window {0} ms · speed changes common {1} spread {2} · tied totals but different peak {3} or water {4} · phase {5}",
                span,commonChanged,spreadChanged,stats.SameEnergyPeak,stats.SameEnergyWater,phase);
            Console.WriteLine("    Transit {0} activity {1} gain {2} new {3} · common {4} spread {5} · fewer {6} equal {7} more {8} time {9} speed {10} opposite {11} · before {12} after {13} overlap {14}",
                stride,active,gain,varied,stats.Common,stats.Spread,stats.Fewer,stats.Equal,stats.More,stats.TimeOnly,
                changed,opposite,stats.Before,stats.After,stats.Overlap);
            double scale=1.0/(6*stats.Paths);
            Console.WriteLine("    Per path · input {0:E7} peak {1:E7} heat {2:E7} water {3:E7}",
                stats.Input*scale,stats.Peak*scale,stats.Heat*scale,stats.Water*scale);
            // Independent calculation via the closed-form tissue response
            // and direct summation of delayed conductances on this grid.
            if(!active&&gain==.25&&!varied&&stride==1&&span==0){
                if(stats.Common!=6696||stats.Spread!=6694||stats.Fewer!=37||stats.More!=32||
                   stats.TimeOnly!=259||stats.SameEnergyPeak!=281||stats.SameEnergyWater!=188||
                   stats.Before!=62||stats.Overlap!=14||changed!=55||commonChanged!=70||spreadChanged!=103)
                    throw new Exception("Transit timing or reserve benchmark changed");
            }
            if(span>0){
                int expected=stride==5?new[]{0,32,31,26,7}[phase]:span==1?0:span==5?21:span==10?38:45;
                if(changed!=expected)throw new Exception("Lost phase or entry-speed contrast");
            }
            bool hidden=span>0&&span<=(phase>0?phase:stride);
            Check(stats.Paths==400&&stats.More+stats.Fewer+stats.Equal==400&&
                  (hidden?changed+spreadChanged+commonChanged==0:phase!=0||changed>0)&&
                  stats.TimeOnly>0&&stats.SameEnergyPeak>0&&stats.SameEnergyWater>0&&
                  NearToe(stats.Input,(stats.Spread-stats.Common)*.0005/.75),
                stride+" ms örnekleme, "+phase+" ms kayma, "+(span==0?"tam yol":span+" ms pencere")+
                ", eşik kazancı "+gain+(active?", etkin toparlanma":"")+(varied?", ek dizi":"")+
                " · aynı uyarılarla enerji, ısı ve su dengesi kapanıyor");
        }

        static void ConductionChecks(){
            ConductionClockChecks();
            ConductionPairs(1,false,0,false);
            ConductionPairs(1,false,.25,false);
            ConductionPairs(1,true,.25,false);
            ConductionPairs(1,false,.25,true);
            ConductionPairs(5,false,.25,false);
            ConductionPairs(25,false,.25,false);
            foreach(int width in new[]{1,5,10,20}){
                if(!NearToe(TransitTime(1e-6,width)/1e-6,.2))throw new Exception("Entry speed ratio");
                for(double t=-width;t<width;t+=.125)
                    if(TransitTime(t,width)>=TransitTime(t+.125,width)||
                       TransitTime(t,width)!=-TransitTime(-t,width))throw new Exception("Invalid moving branch");
                ConductionPairs(1,false,.25,false,width);
            }
            for(int phase=0;phase<5;phase++)ConductionPairs(5,false,.25,false,5,phase);
        }
    }
}
