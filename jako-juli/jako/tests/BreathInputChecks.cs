using System;
using Lag=Tunek.HeatWaterBalance.RespiratoryLag;
using Timing=Tunek.HeatWaterBalance.RespiratoryLag.InputTiming;
using Balance=Tunek.HeatWaterBalance.FootBalance;

namespace Tunek
{
    public static partial class Checks
    {
        static BodyFlux BreathTrialFlux(){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return flux;
        }
        static void BreathInputChecks(){
            var rng=new Random(731955);
            // Integrate an independent constant rate over the whole block.
            // Compare the block shortcut and the one-ms respiratory flux.
            int trials=0;
            foreach(double tau in new[]{.02,.37,1,7,40,50,51,600,3000})for(int i=0;i<64;i++){
                double input=.01*rng.NextDouble(),start=rng.NextDouble();
                int ticks=rng.Next(1,430);
                var lag=new Lag(.1875,tau,Timing.Uniform);
                double pending=start,lost=.02;
                lag.Repeat(ticks,input,ref pending,ref lost);
                double keep=Math.Exp(-ticks/tau);
                double expected=start*keep+.1875*input*tau*(1-keep);
                double previous=start,evaporated=.02;
                for(int t=0;t<ticks;t++){
                    var measured=lag.Step(new BodyFlux{RespiratoryMgPerSec=0},input,ref previous);
                    evaporated+=measured.RespiratoryMgPerSec.Value*.001;
                }
                if(!NearToe(pending,expected)||!NearToe(lost+pending,.02+start+ticks*.1875*input)||
                    !NearToe(evaporated,lost)||!NearToe(previous,expected))
                    throw new Exception("Uniform respiratory input differs from continuous solution");
                trials++;
            }
            Check(trials==576,"Sabit solunum girdisi 576 aralıkta kesintisiz çözüm ve tek adımlarla uyuşuyor");
            double held=0,used=0;
            new Lag(1,1e20,Timing.Uniform).Repeat(1000000000,1e-9,ref held,ref used);
            double quick=0,fastLost=0;
            new Lag(1,1e-12,Timing.Uniform).Repeat(1,1,ref quick,ref fastLost);
            Check(Math.Abs(used-5e-12)<1e-20&&NearToe(held+used,1)&&Math.Abs(quick-1e-12)<1e-24&&
                Math.Abs(fastLost+quick-1)<1e-15,"Yavaş yanıtta buharlaşan, hızlı yanıtta bekleyen küçük pay korunuyor");
            int refused=0;
            try{new Lag(.125,20,(Timing)5);}catch(ArgumentOutOfRangeException){refused++;}
            foreach(Timing mode in Enum.GetValues(typeof(Timing))){
                var lag=new Lag(.25,0,mode);held=.3;used=.4;
                lag.Repeat(3,.8,ref held,ref used);
                if(held!=0||!NearToe(used,1.3))throw new Exception("Instantaneous limit");
                lag=new Lag(.25,20,mode);held=.3;
                var unknown=lag.Step(new BodyFlux(),.8,ref held);
                if(unknown.RespiratoryMgPerSec.HasValue||!(held>0&&held<.5))throw new Exception("Unknown baseline");
                held=.3;used=0;
                lag.Repeat(17,0,ref held,ref used);
                if(!NearToe(used,lag.ReleasedWithoutInput(.3,17))||!NearToe(used+held,.3))
                    throw new Exception("Opening stock aged differently");
            }
            Check(refused==1,"Gecikmesiz sınır, bilinmeyen taban ve önceki solunum yükü üç zamanlamada da korunuyor");
            // Two feet finish on different partial ticks. The opening
            // respiratory stock belongs to the whole body only once.
            int comparisons=0;
            foreach(Timing mode in Enum.GetValues(typeof(Timing))){
                var lag=new Lag(.1875,40,mode);
                var supply=new HeatWaterBalance.SensoryReserve(2,2,.75);
                var account=new HeatWaterBalance.SkinSeries(null,BreathTrialFlux(),.5,4,.5,.001,.001,.0005,supply,lag);
                double a=.0017,b=.0026,p=.0004,l=0,paid=0;
                var start=new Balance(null,new double[2],new[]{a,b},0,pendingBreath:p,response:true);
                var tail=new HeatWaterBalance.SkinSeries.Replenishment(account,start);
                for(int i=0;i<128;i++){
                    var end=tail.At(i);
                    if(!NearToe(p,end.PendingMg)||!NearToe(l,end.EvaporatedMg)||!NearToe(paid,end.InputJ)||
                        !NearToe(end.HeatJ.Value,.25*paid-2*l)||!NearToe(end.WaterMg,.125*paid-l))
                        throw new Exception("Replenishment did not conserve heat and water");
                    double x=Math.Min(.00075,a),y=Math.Min(.00075,b);a-=x;b-=y;
                    double amount=(x+y)/.75;paid+=amount;
                    var tick=lag.Step(new BodyFlux{RespiratoryMgPerSec=0},amount,ref p);
                    l+=.001*tick.RespiratoryMgPerSec.Value;
                    comparisons++;
                }
            }
            Check(comparisons==384,"İki ayakta farklı anda biten yenilenmenin ısı ve su hesabı 384 okumada tek adımlarla uyuşuyor");
        }

        // All three replays use identical millisecond totals and emissions.
        // Compare both a common shift of timing and independent placements
        // within each tick. The second gives a conservative interval.
        sealed class BreathInputStudy {
            readonly Lag uniform=new Lag(.1875,40,Timing.Uniform),closing=new Lag(.1875,40,Timing.Closing);
            Balance[] first;
            int pairs,waterCross,heatCross,waterOverlap,heatOverlap,waterRate,heatRate,net;
            double width,offset,largest;
            int example;double[] contrast;
            static int Sign(double x){return Math.Abs(x)<1e-12?0:Math.Sign(x);}
            static Balance Read(RecontactReading r,HeatWaterBalance.RefillPower law,Lag lag){
                return r.Low.Balance(0,BreathTrialFlux(),.5,4,.5,ReserveUnit,ReserveUnit,.5*ReserveUnit,
                    shearSupply,lag,ReserveUnit,r.High,law);
            }
            internal void Add(int arm,RecontactReading r,HeatWaterBalance.RefillPower law,Balance early){
                var mid=Read(r,law,uniform);var late=Read(r,law,closing);
                if(!NearToe(early.Body.Seconds,.250)||!(early.PendingBreathMg>0)||
                    !NearToe(early.PendingBreathMg*Math.Exp(.025),late.PendingBreathMg)||
                    !NearToe(40*(late.PendingBreathMg-early.PendingBreathMg),mid.PendingBreathMg))
                    throw new Exception("Unexpected phase of pulse train");
                var end=PhaseComparison.Cost(early);
                foreach(var b in new[]{mid,late}){
                    double gap=b.PendingBreathMg-early.PendingBreathMg;
                    var final=PhaseComparison.Cost(b);
                    if(gap<=0||b.Body.MetabolicJ!=early.Body.MetabolicJ||b.LeftDebtJ!=early.LeftDebtJ||
                        !NearToe(b.Body.StoredJ.Value-early.Body.StoredJ.Value,2*gap)||
                        !NearToe(b.Body.WaterChangeMg.Value-early.Body.WaterChangeMg.Value,gap)||
                        !NearToe(final[0],end[0])||!NearToe(final[1],end[1])||!NearToe(final[2],end[2]))
                        throw new Exception("Response timing changed the settled cost");
                }
                width+=late.PendingBreathMg-early.PendingBreathMg;
                offset+=mid.PendingBreathMg-early.PendingBreathMg;
                if(early.Body.WaterChangeMg<0&&late.Body.WaterChangeMg>0)net++;
                var current=new[]{early,mid,late};
                if(arm==0){first=current;return;}
                pairs++;
                Compare(first,current,b=>b.Body.WaterChangeMg.Value,ref waterCross,ref waterOverlap,ref waterRate);
                Compare(first,current,b=>b.Body.StoredJ.Value,ref heatCross,ref heatOverlap,ref heatRate);
                // Keep the sign reversal whose smaller side is largest.
                double open=early.Body.WaterChangeMg.Value-first[0].Body.WaterChangeMg.Value;
                double rate=mid.Body.WaterChangeMg.Value-first[1].Body.WaterChangeMg.Value;
                double margin=Math.Min(Math.Abs(open),Math.Abs(rate));
                if(open*rate<0&&margin>largest){
                    largest=margin;example=pairs;
                    double close=late.Body.WaterChangeMg.Value-first[2].Body.WaterChangeMg.Value;
                    double final=end[2]-PhaseComparison.Cost(first[0])[2];
                    contrast=new[]{open,rate,close,final};
                }
            }
            static void Compare(Balance[] a,Balance[] b,Func<Balance,double> value,ref int cross,ref int overlap,ref int rateChanges){
                int open=Sign(value(b[0])-value(a[0])),close=Sign(value(b[2])-value(a[2]));
                int rate=Sign(value(b[1])-value(a[1]));
                int low=Sign(value(b[0])-value(a[2])),high=Sign(value(b[2])-value(a[0]));
                if(low>open||low>close||high<open||high<close||rate<Math.Min(open,close)||rate>Math.Max(open,close))
                    throw new Exception("Timing bounds lost");
                if(open*close<0)cross++;
                if(low*high<0)overlap++;
                if(open*rate<0)rateChanges++;
            }
            internal void Finish(){
                Console.WriteLine("    Respiratory timing {0} pairs, water {1}/{2}/{3} heat {4}/{5}/{6} net {7} mean ng/kg offset {8:F8} width {9:F8}",
                    pairs,waterRate,waterCross,waterOverlap,heatRate,heatCross,heatOverlap,net,5e5*offset/pairs,5e5*width/pairs);
                Check(pairs==768&&width>offset&&offset>0&&waterOverlap==63&&waterCross==7&&waterRate==4&&
                    heatOverlap==20&&heatCross==0&&heatRate==0&&net==0&&largest>1e-12,
                    "Solunum girdisinin zamanlaması geçici ısı ve su hesabını değiştiriyor, son enerji ve su dengesi korunuyor");
                Console.WriteLine("    Respiratory example pair {0} ng/kg initial {1:F8} uniform {2:F8} late {3:F8} settled {4:F8}",
                    example,1e6*contrast[0],1e6*contrast[1],1e6*contrast[2],1e6*contrast[3]);
            }
        }
    }
}
