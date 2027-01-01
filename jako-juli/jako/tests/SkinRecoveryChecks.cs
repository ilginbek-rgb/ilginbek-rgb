using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent, one tick at a time. At each query compare against
        // a fresh evaluation from the original end of the quiet interval.
        sealed class RecoverySum {
            double left,right,pending,paid,lost;
            readonly double allowance,efficiency,keep;
            internal double Water {get{return .125*paid-lost;}}
            internal RecoverySum(HeatWaterBalance.FootBalance start,double rate=1,double eta=.75,double tau=40,
                bool equal=false){
                left=start.LeftDebtJ;right=start.RightDebtJ;pending=start.PendingBreathMg;
                if(equal)left=right=(left+right)*.5;
                allowance=rate*.001;efficiency=eta;keep=tau==0?0:Math.Exp(-1/tau);
            }
            internal void Advance(){
                double a=Math.Min(left,allowance*efficiency),b=Math.Min(right,allowance*efficiency);
                left-=a;right-=b;
                double input=(a+b)/efficiency,available=pending+.1875*input;
                paid+=input;pending=keep*available;lost+=available-pending;
            }
            internal void Verify(HeatWaterBalance.SkinSeries.Replenishment.Change p){
                if(!NearToe(p.LeftDebtJ,left)||!NearToe(p.RightDebtJ,right)||!NearToe(p.PendingMg,pending)||
                    !NearToe(p.InputJ,paid)||!NearToe(p.EvaporatedMg,lost)||!NearToe(p.ProducedMg,.125*paid)||
                    !NearToe(p.WaterMg,.125*paid-lost)||!NearToe(p.HeatJ.Value,(1-efficiency)*paid-2*lost))
                    throw new Exception("Recovery differs from individual ticks");
            }
        }

        static void SkinRecoveryChecks(){
            var flux=SensoryFlux();
            foreach(double tau in new[]{0.0,1.0,40.0,160.0})
            foreach(double rate in new[]{0.0,.625,1.0})
            foreach(double eta in new[]{.75,1.0}){
                var account=new HeatWaterBalance.SkinSeries(null,flux,.5,4,.5,.001,.001,.0005,
                    new HeatWaterBalance.SensoryReserve(2,2*rate,eta),new HeatWaterBalance.RespiratoryLag(.1875,tau));
                var start=new HeatWaterBalance.FootBalance(null,new double[2],new[]{.04147,.011},0,
                    pendingBreath:.013,response:true);
                var tail=new HeatWaterBalance.SkinSeries.Replenishment(account,start);
                var sum=new RecoverySum(start,rate,eta,tau);
                for(int t=0;t<=256;t++){
                    sum.Verify(tail.At(t));
                    sum.Advance();
                }
                var end=tail.At(int.MaxValue);
                if(end.PendingMg!=0||!NearToe(end.EvaporatedMg,.013+.1875*end.InputJ)||
                    !NearToe(end.InputJ,rate==0?0:.05247/eta))throw new Exception("Incomplete recovery");
                new RecoverySum(start,rate,eta,tau).Verify(tail.At(0));
                try{tail.At(-1);throw new Exception("Negative recovery time");}
                catch(ArgumentOutOfRangeException){}
            }
            // A probability smaller than the spacing near one still
            // produces measurable evaporation over a long observation.
            double pending=0,lost=0;
            var slow=new HeatWaterBalance.RespiratoryLag(1,1e20);
            slow.Repeat(1000000000,1e-9,ref pending,ref lost);
            double expected=(1000000000.0+1)/2e20;
            Check(Math.Abs(lost-expected)<1e-20&&NearToe(lost+pending,1),
                "24 yenilenme koşulu tek adımlarla uyuşuyor, çok yavaş buharlaşmada da su kaybı korunuyor");
            flux.LatentJPerMg=null;
            var supply=new HeatWaterBalance.SensoryReserve(2,2,.75);
            foreach(bool delayed in new[]{false,true}){
                var account=new HeatWaterBalance.SkinSeries(null,flux,.5,4,.5,.001,.001,.0005,
                    supply,delayed?new HeatWaterBalance.RespiratoryLag(.1875,40):null);
                var start=new HeatWaterBalance.FootBalance(null,new double[2],new[]{0.0,.003},0,response:delayed);
                var tail=new HeatWaterBalance.SkinSeries.Replenishment(account,start);
                var p=tail.At(4);
                if(!NearToe(p.InputJ,.004)||!NearToe(p.ProducedMg,.0005)||p.HeatJ.HasValue==delayed||
                    tail.At(0).HeatJ!=0||!NearToe(p.PendingMg+p.EvaporatedMg,delayed?.00075:0))
                    throw new Exception("Unknown latent heat or missing respiratory response");
            }
            Check(true,"Buharlaşma ısısı bilinmese de yenilenme ve su üretimi hesaplanabiliyor");
            TerminalRecoveryChecks();
            BranchRecoveryChecks();
        }

        static void BranchRecoveryChecks(){
            var terminals=new TerminalStudy();
            int changed=0,unpaid=0,after16=0,ties=0;
            int earlier=0,later=0,sameInput=0,opposed=0;
            for(int duration=10;duration<=100;duration+=10)for(int scale=1;scale<=20;scale++){
                var balance=new double[2,3];
                var elapsed=new int[2];var energy=new double[2];
                bool open=false;
                for(int j=0;j<2;j++){
                    var series=SkinAccount(MovingSkin(duration,.05*scale,j==0,0),capacity:8,scaled:.001);
                    var start=series.Read(.25);
                    var tail=series.IfEmissionsStop(.25);
                    terminals.Measure(tail,false);
                    var quiet=tail.AtLimit;
                    double water=quiet.Body.WaterChangeMg.Value;
                    double cost=SkinClosure(quiet,8,.001);
                    elapsed[j]=tail.Within(.05).SinceStopMs;
                    energy[j]=cost;
                    var tick=tail.AfterLimit.At(1);
                    var final=tail.AfterLimit.At(2000);
                    if(quiet.LeftDebtJ>0)open=true;
                    if(tick.LeftDebtJ!=0||tick.RightDebtJ!=0||!NearToe(water+final.WaterMg,-.0625*cost)||
                        !NearToe(quiet.Body.StoredJ.Value+final.HeatJ.Value-.75*.298,.625*cost)||
                        start!=series.Read(.25))throw new Exception("Moving section settlement or clock");
                    balance[j,0]=water;balance[j,1]=water+tail.AfterLimit.At(16).WaterMg;
                    balance[j,2]=water+final.WaterMg;
                }
                if(open)unpaid++;
                int shift=elapsed[1]-elapsed[0],price=BalanceSign(energy[1]-energy[0]);
                if(shift<0)earlier++;
                if(shift>0)later++;
                if(price==0&&shift!=0)sameInput++;
                if(price*shift<0)opposed++;
                if(duration==100&&scale==2&&(elapsed[0]!=168||elapsed[1]!=158||price!=0||
                    !NearToe(energy[0],.0113132874423)))throw new Exception("Equal input example");
                int last=BalanceSign(balance[1,2]-balance[0,2]);
                if(last==0)ties++;
                if(last*BalanceSign(balance[1,0]-balance[0,0])<0)changed++;
                if(last*BalanceSign(balance[1,1]-balance[0,1])<0)after16++;
            }
            terminals.Report(false);
            Check(earlier==94&&later==75&&sameInput==32&&opposed==53,
                "Hızlı yaklaşımda son sinir ucu 94 çiftte erken, 75 çiftte geç toparlanıyor. Eşit enerjide 32 süre farkı var");
            Check(unpaid==1&&changed==34&&after16==15&&ties==42,
                "200 dal hız çiftinde bir adımda iki ayak da doluyor, 16 ms sonra 15 çiftin su sırası hâlâ sonucun tersi");
        }

        static int BalanceSign(double value){return Math.Abs(value)<=1e-10?0:Math.Sign(value);}

        sealed class RecoveryStudy {
            readonly TerminalStudy terminals=new TerminalStudy();
            int once,three,firstMin=int.MaxValue,firstMax,fullMin=int.MaxValue,fullMax;
            readonly double[] taus={0,10,40,160,320};
            readonly int[] twice=new int[5];
            // Hold the 48 ms state fixed. Vary only the subsequent lag.
            // The common pending amount cancels between the two copies.
            void VaryLag(HeatWaterBalance.SkinSeries.Continuation copy,double extra){
                for(int i=0;i<taus.Length;i++){
                    var a=new RecoverySum(copy.AtLimit,tau:taus[i]);
                    var b=new RecoverySum(copy.WithoutTransmission,tau:taus[i]);
                    int prior=0,rises=0;
                    for(int k=0;k<6000;k++){
                        a.Advance();b.Advance();
                        int sign=BalanceSign(a.Water-b.Water);
                        if(sign==0)continue;
                        if(sign>0&&sign!=prior)rises++;
                        prior=sign;
                    }
                    // The slowest response can retain a small residue.
                    if(prior!=-1||Math.Abs(a.Water-b.Water+.0625*extra)>1e-9||
                        (taus[i]==0?rises!=0:rises<1||rises>2))throw new Exception("Recovery lag comparison");
                    if(rises==2)twice[i]++;
                }
            }
            internal void Compare(HeatWaterBalance.SkinSeries.Continuation copy,double extra){
                terminals.Measure(copy,true);
                VaryLag(copy,extra);
                int limit=PlantarAfferents.FootTail.QuietLimitMs;
                var direct=new RecoverySum(copy.AtLimit);
                var control=new RecoverySum(copy.WithoutTransmission);
                // Preserve both total deficits and the common pending
                // amount, but divide each deficit equally between feet.
                var evenA=new RecoverySum(copy.AtLimit,equal:true);
                var evenB=new RecoverySum(copy.WithoutTransmission,equal:true);
                int evenSign=0,evenChanges=0;
                int sign=0,changes=0,first=0,full=0;
                string times="";
                double water=0;
                double heat=copy.AtLimit.Body.StoredJ.Value-copy.WithoutTransmission.Body.StoredJ.Value;
                for(int t=0;t<=2400;t++){
                    var a=copy.AfterLimit.At(t);var b=copy.AfterControl.At(t);
                    direct.Verify(a);control.Verify(b);
                    direct.Advance();control.Advance();
                    int equal=BalanceSign(evenA.Water-evenB.Water);
                    if(equal!=0&&evenSign!=0&&equal!=evenSign)evenChanges++;
                    if(equal!=0)evenSign=equal;
                    if(t<2400){evenA.Advance();evenB.Advance();}
                    if(full==0&&a.LeftDebtJ==0&&a.RightDebtJ==0)full=t+limit;
                    // Matched charge and evaporation through the quiet limit.
                    water=a.WaterMg-b.WaterMg;
                    if(!NearToe(heat+a.HeatJ.Value-b.HeatJ.Value-2*water,.75*extra)||
                        a.InputJ<b.InputJ-1e-10)throw new Exception("Heat, water or immediate evaporation control");
                    int next=BalanceSign(water);
                    if(next==0||next==sign)continue;
                    if(sign==0)first=t+limit;
                    else changes++;
                    sign=next;
                    times+=" "+(limit+t);
                }
                if(evenChanges!=1||evenSign!=-1||!NearToe(evenA.Water-evenB.Water,water))
                    throw new Exception("Equal split should remove the second rise without changing the final balance");
                if(once+three==0)Console.WriteLine("    First route, water changes at{0} ms, full at {1} ms",times,full);
                if(first<=limit||full==0||sign!=-1||!NearToe(water,-.0625*extra))
                    throw new Exception("Unsettled comparison");
                if(changes==1)once++;
                else if(changes==3)three++;
                else throw new Exception("Unexpected sign sequence");
                firstMin=Math.Min(firstMin,first);firstMax=Math.Max(firstMax,first);
                fullMin=Math.Min(fullMin,full);fullMax=Math.Max(fullMax,full);
            }
            internal void Report(){
                terminals.Report(true);
                Console.WriteLine("    Recovery first {0}-{1}, full {2}-{3}, single/triple {4}/{5}",
                    firstMin,firstMax,fullMin,fullMax,once,three);
                Check(firstMin==604&&firstMax==1077&&fullMin==907&&fullMax==1084&&once==10&&three==10,
                    "20 uçuşta ilk su farkı 604–1077 ms sonra beliriyor, 10 uçuşta fark üç kez yön değiştiriyor");
                Check(true,"48 ms sonunda iki ayağa eşit açık verilince 20 rotada da ikinci yükseliş kayboluyor, son su farkı korunuyor");
                Check(twice[0]==0&&twice[1]==10&&twice[2]==10&&twice[3]==10&&twice[4]==3,
                    "Buharlaşma anlıksa su farkı pozitif olmuyor, 320 ms zaman sabitinde ikinci yükseliş üç rotada kalıyor");
            }
        }
    }
}
