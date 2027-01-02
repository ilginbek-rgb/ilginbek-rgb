using System;

namespace Tunek
{
    public static partial class Checks
    {
        static HeatWaterBalance.FootBalance SkinBill(PadOnset pads,double now,double tau=40,
            HockAfferents left=null,HockAfferents right=null,double capacity=2,double scaled=0){
            var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
            flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
            return HeatWaterBalance.SkinWindow(pads,now,flux,.5,4,.5,.001,.002-scaled,.0005,
                new HeatWaterBalance.SensoryReserve(capacity,2,.75),
                new HeatWaterBalance.RespiratoryLag(.1875,tau),left,right,scaled);
        }

        static void SkinClockChecks(){
            var pads=new PadOnset();var a=new HockAfferents();var b=new HockAfferents();
            var levels=new double[24];
            var expected=new HeatWaterBalance.SignalTotals[2,250];
            var prior=new HeatWaterBalance.SignalTotals[2];
            // End after a wrap. Use differences of the original 24
            // channel totals without reading any stored tick.
            for(int t=0;t<=317;t++){
                double now=t*.001;
                for(int i=0;i<24;i++)levels[i]=((t+17*i)%83)/83.0;
                a.Observe(now,1);b.Observe(now,1.8);
                pads.Observe(now,levels,0);pads.Observe(now,levels,0);
                for(int side=0;side<2;side++){
                    var sum=new HeatWaterBalance.SignalTotals();
                    for(int i=0;i<12;i++){
                        var c=pads.Read(12*side+i);
                        sum.Emissions+=c.Sent;sum.Arrivals+=c.Received;sum.Relays+=c.Relayed;
                    }
                    if(t>67)expected[side,t-68]=new HeatWaterBalance.SignalTotals{
                        Emissions=sum.Emissions-prior[side].Emissions,
                        Arrivals=sum.Arrivals-prior[side].Arrivals,Relays=sum.Relays-prior[side].Relays};
                    prior[side]=sum;
                }
                if(t==249&&SkinBill(pads,now)!=null)throw new Exception("Short history");
            }
            double end=317*.001;
            for(int side=0;side<2;side++)for(int i=0;i<250;i++){
                var w=pads.Tick(i,side);var target=expected[side,i];
                if(w.Emitted!=target.Emissions||w.Arrivals!=target.Arrivals||w.RelayPulses!=target.Relays||
                    i>=3&&w.Arrivals!=pads.Tick(i-3,side).Emitted)throw new Exception("Shifted skin traffic");
            }
            if(SkinBill(pads,end,40,a,a)!=null||SkinBill(pads,end,40,a)!=null||
                SkinBill(pads,end+.0001)!=null||SkinBill(pads,end,capacity:0)!=null)
                throw new Exception("Duplicate source, missing signal or empty reserve");
            var skin=SkinBill(pads,end);var both=SkinBill(pads,end,40,a,b);
            var left=a.Recent(end).Value;var right=b.Recent(end).Value;
            if(both.Signals.Emissions-skin.Signals.Emissions!=left.Emitted+right.Emitted||
                both.Signals.Arrivals-skin.Signals.Arrivals!=left.Arrived+right.Arrived||
                both.Signals.Relays-skin.Signals.Relays!=left.Relayed+right.Relayed||
                !NearToe(both.Body.Seconds,.25))throw new Exception("Overlapping populations");
            SkinClosure(skin);SkinClosure(both);
            pads.Observe(.3173,levels,0);
            if(SkinBill(pads,.3173)!=null)throw new Exception("Fractional tick");
            Array.Clear(levels,0,24);
            pads.Observe(.5,levels,0);pads.Observe(.625,levels,0);
            if(SkinBill(pads,.625)!=null)throw new Exception("Missing samples treated as quiet");
            pads.Observe(.75,levels,0);
            if(SkinBill(pads,.75).Signals.Emissions!=0||SkinBill(pads,.75,40,a,b)!=null)
                throw new Exception("Stale traffic");
            Check(true,"24 yastığın 250 ms boyunca her iki ayaktaki atımları doğrulanıyor, eklem sinyalleri eklenirken süre ikiye katlanmıyor");
        }

        static long SkinFlightBill(Bird bird){
            var touch=bird.Attention.PadTouch;var hocks=bird.Attention.Hocks;
            double now=bird.ObservationTime;
            var skin=SkinBill(touch,now);
            var all=SkinBill(touch,now,40,hocks[0],hocks[1]);
            var a=hocks[0].Recent(now).Value;var b=hocks[1].Recent(now).Value;
            double draw=.001*(a.Emitted+b.Emitted)+.002*(a.Arrived+b.Arrived)+.0005*(a.Relayed+b.Relayed);
            if(!NearToe(SkinClosure(all)-SkinClosure(skin),draw/.75))
                throw new Exception("Skin and joint cost mismatch");
            return skin.Signals.Emissions;
        }

        // Account only for the events inside the window. After it,
        // settle the local deficits and outstanding evaporation without
        // charging unobserved spikes or another interval of background.
        static double SkinClosure(HeatWaterBalance.FootBalance bill,double capacity=2,double scaled=0){
            double demand=.001*bill.Signals.Emissions+.002*bill.Signals.Arrivals+.0005*bill.Signals.Relays;
            demand+=scaled*(bill.Signals.ReleaseWeight-bill.Signals.Arrivals);
            var body=bill.Body;
            double paid=body.MetabolicJ.Value-2*body.Seconds;
            double debt=bill.LeftDebtJ+bill.RightDebtJ;
            var after=HeatWaterBalance.OutstandingCost.From(debt,bill.PendingBreathMg,
                new HeatWaterBalance.SensoryReserve(capacity,2,.75),new HeatWaterBalance.RespiratoryLag(.1875,40),4,.5,2).Value;
            double energy=demand/.75;
            if(!NearToe(body.UnreplenishedJ,debt)||!NearToe(energy,paid+after.InputJ)||
                !NearToe(body.StoredJ.Value+after.HeatJ-.75*body.Seconds,.625*energy)||
                !NearToe(body.WaterChangeMg.Value+after.WaterMg,-.0625*energy)||
                !NearToe(body.EvaporatedMg.Value+after.EvaporatedMg-.25*body.Seconds,.1875*energy))
                throw new Exception("Skin energy, heat or water did not close");
            return energy;
        }

        // One radial section translates relative to a fixed pad. Two
        // excursions start from rest after the same forecast. In normalized
        // time the derivative is u²(1-u)²[30 + k(14u(1-u)-3)], k=-48 or 0.
        // Both pass through the tangent halfway, at speeds in ratio 1:5.
        static double BranchDepth(double u,double depth,bool slow){
            double h=u*u*u*(10-15*u+6*u*u-(slow?48:0)*Math.Pow(1-u,3)*(2*u-1));
            var centre=PerchSurface.Surface(.31,.3,.024*(1+depth*(1-2*h)));
            double level=PadOnset.Depth(centre,0);
            if(!NearToe(level,Math.Max(0,depth*(2*h-1))))throw new Exception("Radial depth");
            return level;
        }
        static PadOnset MovingSkin(int duration,double depth,bool slow,int samples,bool activityDependent=false,
                                    Action<PadOnset,int> observe=null){
            var pad=new PadOnset(activityDependent);var levels=new double[24];
            for(int t=0;t<=250;t++){
                double u=Math.Max(0,Math.Min(1,1+(t-200)/(double)duration));
                if(samples>0&&u>0&&u<1&&u!=.5&&(samples==3||t!=200-duration/4))continue;
                levels[0]=BranchDepth(u,depth,slow);
                pad.Observe(t*.001,levels,0);
                if(observe!=null)observe(pad,t);
            }
            return pad;
        }
        static void SkinBalanceChecks(){
            SkinClockChecks();
            SkinSeriesChecks();
            SkinReleaseChecks();
            SkinContinuationChecks();
            SkinRecoveryChecks();
            ActivityTerminalChecks();
            RefillChecks();
            RefillBranchChecks();
            int more=0,less=0,tied=0,below=0,opposite=0,better=0,worse=0,same=0;
            int immediate=0,shared=0;
            double coarse=0,extra=0;
            for(int duration=10;duration<=100;duration+=10)for(int scale=1;scale<=20;scale++){
                double depth=.05*scale;
                double common=SkinClosure(SkinBill(MovingSkin(duration,depth,false,3),.25));
                var input=new double[2];var water=new double[2];var noLag=new double[2];
                for(int j=0;j<2;j++){
                    var touch=MovingSkin(duration,depth,j==0,0);
                    var bill=SkinBill(touch,.25);
                    input[j]=SkinClosure(bill);water[j]=bill.Body.WaterChangeMg.Value;
                    // Same replenishment schedule. Let the extra water
                    // evaporate in the tick where the input was supplied.
                    var instant=SkinBill(touch,.25,0);
                    noLag[j]=instant.Body.WaterChangeMg.Value;
                    if(!NearToe(SkinClosure(instant),input[j])||instant.PendingBreathMg!=0||
                        !NearToe(instant.Body.UnreplenishedJ,bill.Body.UnreplenishedJ))
                        throw new Exception("Changing lag changed the energy bill");
                    if(bill.RightMinimumJ!=0||bill.Signals.Emissions!=touch.Read(0).Sent||
                        bill.Signals.Arrivals!=touch.Read(0).Received||bill.Signals.Relays!=touch.Read(0).Relayed)
                        throw new Exception("Extra pad cost");
                    double fourth=SkinClosure(SkinBill(MovingSkin(duration,depth,j==0,4),.25));
                    double e3=Math.Abs(common-input[j]),e4=Math.Abs(fourth-input[j]);
                    coarse+=e3;extra+=e4;
                    if(NearToe(e3,e4))same++;else if(e3>e4)better++;else worse++;
                }
                double diff=input[1]-input[0];
                if(NearToe(diff,0))tied++;else if(diff>0)more++;else less++;
                if(common<Math.Min(input[0],input[1])-1e-10)below++;
                // Settled extra water is negative and proportional to input.
                bool late=diff*(water[1]-water[0])>1e-14;
                if(late)opposite++;
                if(diff*(noLag[1]-noLag[0])>1e-14){immediate++;if(late)shared++;}
            }
            Console.WriteLine("    Skin · faster +{0} ={1} -{2} · water reversals {3} · under both {4} · fourth {5}/{6}/{7} · MAE {8:G9} / {9:G9}",
                more,tied,less,opposite,below,better,same,worse,coarse/400,extra/400);
            Check(more==159&&tied==38&&less==3&&below==186&&opposite==7,
                "Aynı teğet zamanı ve son derinlikte 200 hız çifti incelendi, 7 su farkı gecikmeli kayıp tamamlanınca yön değiştirdi");
            Check(immediate==1&&shared==1,"Ek buharlaşma anlık olduğunda enerji açığı kapanırken aynı yedi çiftten birinde su farkı yön değiştiriyor");
            Check(better==355&&same==44&&worse==1&&NearToe(coarse/400,.0194516666666667)&&NearToe(extra/400,.00748666666666667),
                "Son çeyrekteki ek örnek ortalama enerji hatasını azaltıyor, bir yaklaşmada artırıyor");
        }
    }
}
