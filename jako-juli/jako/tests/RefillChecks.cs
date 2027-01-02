using System;
using Refill=Tunek.HeatWaterBalance.SkinSeries.RefillTrial;

namespace Tunek
{
    public static partial class Checks
    {
        static void RefillClosure(Refill.Reading point,double fraction){
            var bill=point.Balance;
            var body=bill.Body;
            var signals=bill.Signals;
            double unpaid=point.LeftDueJ+point.RightDueJ;
            double cost=.001*(signals.Emissions+signals.Arrivals+signals.ReleaseWeight)+.0005*signals.Relays;
            double input=body.MetabolicJ.Value-2*body.Seconds;
            double drawn=bill.LeftDebtJ+bill.RightDebtJ;
            double remaining=unpaid+drawn;
            double later=remaining/.75;
            double breath=bill.PendingBreathMg+.1875*later;
            if(unpaid<0||unpaid>.001*fraction*signals.ReleaseWeight+1e-10||
               !NearToe(cost,.75*input+remaining)||
               !NearToe(body.StoredJ.Value-.75*body.Seconds+later-drawn-2*breath,.625*cost/.75)||
               !NearToe(body.WaterChangeMg.Value+later/8-breath,-.0625*cost/.75))
                throw new Exception("Recovery and eventual heat or water did not close");
        }
        static void SameRefillTraffic(HeatWaterBalance.FootBalance x,HeatWaterBalance.FootBalance y){
            var a=x.Signals;var b=y.Signals;
            if(a.Emissions!=b.Emissions||a.Arrivals!=b.Arrivals||a.Relays!=b.Relays||
                !NearToe(a.ReleaseWeight,b.ReleaseWeight))throw new Exception("Different impulses or release");
        }

        // Direct sum over individual pre-tick deficits, independent of the
        // change in total deficit used by the energy account.
        static double Restored(StretchChannel c){
            double amount=0;
            for(int i=0;i<3;i++){
                var state=c.State(i);
                double exponent=-1.0/80-.125*state.Activity*(1-Math.Exp(-1.0/40));
                amount+=4*state.Deficit*(1-Math.Exp(exponent));
            }
            return amount;
        }
        static void RefillChecks(){
            int quiet=0;
            foreach(bool activity in new[]{false,true}){
                var p=new PadOnset(activity);var a=new HockAfferents(activity);var b=new HockAfferents(activity);
                var series=SkinAccount(p,a,b,8,.001);
                var control=new Refill(series,0);var half=new Refill(series,.5);var full=new Refill(series,1);
                var levels=new double[24];
                var recovered=new double[2];
                for(int i=0;i<=500;i++){
                    for(int side=0;side<2;side++){
                        var leg=side==0?a:b;
                        recovered[side]+=Restored(leg.Opening)+Restored(leg.Closing);
                        for(int j=0;j<12;j++)recovered[side]+=Restored(p.Read(12*side+j));
                    }
                    double now=i*.001;
                    for(int j=0;j<24;j++)levels[j]=.5+.48*Math.Sin(i*.115+j*.6);
                    p.Observe(now,levels,null);
                    a.Observe(now,1.3+.8*Math.Sin(i*.081));b.Observe(now,2+.71*Math.Cos(i*.044));
                    if(i==0)continue;
                    var x=control.Read(now);var y=half.Read(now);var z=full.Read(now);
                    if(z!=full.Read(now)||z!=full.IfEmissionsStop(now,0))throw new Exception("Duplicate refill");
                    SameRefillTraffic(x.Balance,z.Balance);
                    RefillClosure(x,0);RefillClosure(y,.5);RefillClosure(z,1);
                    if(!NearToe(z.LeftDueJ,2*y.LeftDueJ)||!NearToe(z.RightDueJ,2*y.RightDueJ)||
                        !NearToe(.001*(x.Balance.Signals.ReleaseWeight-recovered[0]-recovered[1]),z.LeftDueJ+z.RightDueJ))
                        throw new Exception("Per-ending restoration mismatch");
                    if(i%250!=0)continue;
                    SameSkinAccount(x.Balance,series.Read(now));
                    var stop=series.IfEmissionsStop(now);
                    SameSkinAccount(control.IfEmissionsStop(now,48).Balance,stop.AtLimit);
                    var after=full.IfEmissionsStop(now,48);
                    SameRefillTraffic(after.Balance,stop.AtLimit);
                    RefillClosure(after,1);
                    for(int side=0;side<2;side++){
                        var skin=stop.Terminals(side,false,48).Value;
                        var joint=stop.Terminals(side,true,48).Value;
                        double expected=.004*(skin.MeanDeficit*36+joint.MeanDeficit*6);
                        if(!NearToe(expected,side==0?after.LeftDueJ:after.RightDueJ))
                            throw new Exception("Wrong pending foot");
                    }
                    var later=full.IfEmissionsStop(now,400);
                    SameRefillTraffic(later.Balance,after.Balance);
                    RefillClosure(later,1);
                    if(later.LeftDueJ+later.RightDueJ>0&&later.LeftDueJ+later.RightDueJ<after.LeftDueJ+after.RightDueJ)
                        quiet++;
                    if(full.Read(now)!=z)throw new Exception("Changed measured history");
                }
            }
            Check(quiet==4,"Sabit ve etkinliğe bağlı toparlanmada sessiz kalan sinir uçları yenileniyor, bekleyen enerji iki kez sayılmıyor");
            var pad=new PadOnset();var zero=new double[24];
            var gap=new Refill(SkinAccount(pad,scaled:.001),1);
            pad.Observe(0,zero,0);
            if(gap.Read(0)!=null)throw new Exception("Invented first tick");
            pad.Observe(.001,zero,0);
            if(gap.Read(.001)==null)throw new Exception("No first tick");
            pad.Observe(.003,zero,0);
            if(gap.Read(.003)!=null||gap.IfEmissionsStop(.003,48)!=null)
                throw new Exception("Missing observations");
            var stale=new Refill(SkinAccount(pad,scaled:.001),1);
            pad.Clear();pad.Observe(0,zero,0);pad.Observe(.001,zero,0);
            if(stale.Read(.001)!=null)throw new Exception("Crossed source reset");
            var empty=new PadOnset();var noStock=new Refill(SkinAccount(empty,capacity:0,scaled:.001),1);
            var load=new double[24];empty.Observe(0,load,0);load[0]=1;
            bool failed=false;
            for(int t=1;t<=300;t++){
                empty.Observe(t*.001,load,null);
                var test=noStock.Read(t*.001);
                if(test==null)failed=true;
                else if(failed)throw new Exception("Restarted after a shortage");
            }
            if(!failed||noStock.IfEmissionsStop(.3,8)!=null)throw new Exception("Hidden stock shortage");
            Check(true,"Eksik bir milisaniye veya kaynak sıfırlaması yeni bir enerji hesabına dönüşmüyor");
        }

        // Change only the approach speed. Each pair crosses the tangent
        // at the same time and has the same depth at the last observation.
        static void RefillBranchChecks(){
            foreach(bool activity in new[]{false,true})foreach(double share in new[]{.5,1.0}){
                int lower=0,higher=0,even=0,water=0,heat=0,reversed=0,wide=0;
                for(int duration=10;duration<=100;duration+=10)for(int scale=1;scale<=20;scale++){
                    var before=new double[2];var after=new double[2];
                    for(int i=0;i<2;i++){
                        Refill trial=null;
                        Refill.Reading now=null;
                        var source=MovingSkin(duration,.05*scale,i==0,0,activity,(p,t)=>{
                            if(t==0)trial=new Refill(SkinAccount(p,capacity:8,scaled:.001),share);
                            else now=trial.Read(t*.001);
                        });
                        var baseline=SkinAccount(source,capacity:8,scaled:.001);
                        var a=baseline.Read(.25);var b=now.Balance;
                        SameRefillTraffic(a,b);RefillClosure(now,share);
                        if(now.RightDueJ!=0||b.RightMinimumJ!=0)
                            throw new Exception("Unloaded foot charged");
                        before[i]=a.LeftMinimumJ;after[i]=b.LeftMinimumJ;
                        if(NearToe(before[i],after[i]))even++;
                        else if(after[i]<before[i])lower++;else higher++;
                        if(b.Body.WaterChangeMg>a.Body.WaterChangeMg+1e-10)water++;
                        if(b.Body.StoredJ>a.Body.StoredJ+1e-10)heat++;
                        var later=trial.IfEmissionsStop(.25,48);
                        var due=baseline.IfEmissionsStop(.25);
                        SameRefillTraffic(later.Balance,due.AtLimit);
                        RefillClosure(later,share);
                        if(duration==100&&scale==9)Console.WriteLine(
                            "    Refill example {0} {1} · reserve {2:F9} {3:F9} due {4:F9} · heat {5:F9} water {6:F9}",
                            activity,i,before[i],after[i],now.LeftDueJ,
                            b.Body.StoredJ-a.Body.StoredJ,b.Body.WaterChangeMg-a.Body.WaterChangeMg);
                    }
                    double first=before[1]-before[0],last=after[1]-after[0];
                    if(first*last<0&&!NearToe(first,0)&&!NearToe(last,0)){
                        reversed++;
                        if(Math.Min(Math.Abs(first),Math.Abs(last))>=.0001)wide++;
                    }
                }
                Console.WriteLine("    Refill branch {0} × {1} · smaller {2} equal {3} larger {4} · warmer {5} water higher {6} reverse {7} wide {8}",
                    activity,share,lower,even,higher,heat,water,reversed,wide);
                bool full=share==1;
                int flips=full?(activity?21:20):(activity?11:9);
                int large=full?(activity?4:3):(activity?1:2);
                int wetter=full?(activity?271:257):(activity?138:125);
                Check(lower==380&&even==20&&higher==0&&reversed==flips&&wide==large&&heat==0&&water==wetter,
                    (activity?"Etkinliğe bağlı":"Sabit")+" toparlanmada %"+(100*share)+
                    " pay ile 200 hız çiftinin "+flips+" tanesinde rezerv sırası değişiyor");
            }
        }

        // Replay measured geometry at the original 25 ms boundaries. Only
        // the observers run between frames. Each input is held forward.
        sealed class RefillFlight {
            readonly PadOnset pads=new PadOnset();
            readonly HockAfferents left=new HockAfferents(),right=new HockAfferents();
            readonly double[] depths=new double[24];
            Refill trial;
            Refill.Reading latest;
            internal void Observe(int frame,double now,PadOnset source,HockAfferents a,HockAfferents b){
                if(frame==0)trial=new Refill(SkinAccount(pads,left,right,8,.001),1);
                for(int t=frame==0?0:25*(frame-1)+1;t<=frame*25;t++){
                    bool changed=t==frame*25;
                    if(changed&&!source.CopyDepths(now,depths))throw new Exception("Missing foot geometry");
                    double at=t*.001;
                    pads.Observe(at,depths,null);
                    left.Observe(at,changed?a.Radians:left.Radians);right.Observe(at,changed?b.Radians:right.Radians);
                    if(t>0)latest=trial.Read(at);
                }
            }
            internal void Compare(int frame,HeatWaterBalance.FootBalance control){
                SameRefillTraffic(latest.Balance,control);
                RefillClosure(latest,1);
                if(frame!=80)return;
                var bill=latest.Balance;
                var after=trial.IfEmissionsStop(2,48);
                RefillClosure(after,1);
                if(!(Math.Max(bill.LeftMinimumJ,bill.RightMinimumJ)<Math.Max(control.LeftMinimumJ,control.RightMinimumJ)&&
                    latest.LeftDueJ+latest.RightDueJ>after.LeftDueJ+after.RightDueJ&&
                    after.LeftDueJ+after.RightDueJ>0&&bill.Body.StoredJ<control.Body.StoredJ&&
                    bill.Body.WaterChangeMg>control.Body.WaterChangeMg))
                    throw new Exception("Unexpected refill comparison on the recorded route");
                Console.WriteLine("    Refill flight · peak {0:F8} {1:F8} due {2:F8} quiet {3:F8} heat {4:F8} water {5:F8}",
                    Math.Max(control.LeftMinimumJ,control.RightMinimumJ),Math.Max(bill.LeftMinimumJ,bill.RightMinimumJ),
                    latest.LeftDueJ+latest.RightDueJ,after.LeftDueJ+after.RightDueJ,
                    bill.Body.StoredJ-control.Body.StoredJ,bill.Body.WaterChangeMg-control.Body.WaterChangeMg);
            }
        }
    }
}
