using System;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Balance=Tunek.HeatWaterBalance.FootBalance;

namespace Tunek
{
    public static partial class Checks
    {
        // Two separate sets of endings sample the same tangential load.
        // One responds to strain and one to its rate. They share only the
        // supply. Neither knows the speed, the surface phase or the cut.
        sealed class TractionReadout {
            internal readonly Shear Strain,Rate;
            internal readonly Balance Bill;
            internal readonly double[] Cost;
            internal TractionReadout(Motion path,double start,HeatWaterBalance.RefillPower law){
                var delays=new Shear.FibreDelays(2,3,4);
                Strain=new Shear(false,24,FootTransmission.ActivityRecovery,.5,1,delays);
                Rate=new Shear(true,24,FootTransmission.ActivityRecovery,.5,1,delays);
                var w=new Shear.Wave(path.Contact,40,path);
                for(int t=0;t<250;t++){
                    double when=(t-start)*.001;
                    Strain.Observe(w,when);Rate.Observe(w,when);
                }
                Bill=PowerAccount(Strain,Rate,law);
                if(Bill.Signals.Emissions!=Bill.Signals.Arrivals)
                    throw new Exception("Unsettled transmission");
                Cost=PhaseComparison.Cost(Bill);
            }
        }

        // Numerical example for hold-shear.svg. The arrows at the
        // axon terminals mark arrivals, including one after separation.
        static void HoldWaveExample(){
            var m=new HeatWaterBalance.ObliqueContact(.25,-.1,1,1,.01,.04,.12,.4,.25,2,2);
            var first=new Motion(m,-12,Motion.DriveLimit.HoldStart);
            var last=new Motion(m,-12,Motion.DriveLimit.HoldEnd);
            var law=new HeatWaterBalance.RefillPower(.25,32,FootTickJ);
            var a=new TractionReadout(first,0,law);var b=new TractionReadout(last,0,law);
            for(int t=1;t<=250;t++)foreach(bool up in new[]{true,false}){
                int rate=up&&t==10?6:0;
                int strain=up?(t==16||t==28?4:t==20?2:0):0;
                if(a.Strain.ArrivalMask(t,up)!=0||b.Strain.ArrivalMask(t,up)!=strain||
                    a.Rate.ArrivalMask(t,up)!=rate||b.Rate.ArrivalMask(t,up)!=rate)
                    throw new Exception("Traction example changed");
            }
            Check(NearToe(1000*first.DriveSeconds,7.87647235737255)&&
                NearToe(1000*last.DriveSeconds,17.5049024429287)&&NearToe(last.HoldShear,3)&&
                NearToe(first.Distance,last.Distance)&&NearToe(1000*last.Distance,.31505818963403)&&
                NearToe(m.Normal.Duration,.02)&&NearToe(last.ShearLimit,2.5*Math.PI),
                "Aynı kaymada gerinim yolunda 16, 20 ve 28 ms anlarında üç ek varış, değişim yolunda aynı iki varış ölçülüyor");
        }

        sealed class TractionChange {
            int n,arrivals,early,relay,strain,rate,less,more,stock;
            double input,heat,water;
            internal bool DuringHold {get{return early>0&&relay>0&&strain>0&&rate>0&&more>0&&less>0;}}
            static int First(Shear a,Shear b,ref bool different){
                int first=251;
                for(int t=1;t<=250;t++)for(int k=0;k<2;k++){
                    bool up=k==0;
                    if(a.ArrivalMask(t,up)!=b.ArrivalMask(t,up))first=Math.Min(first,t);
                    if(a.Read(t,up).RelayPulses!=b.Read(t,up).RelayPulses)different=true;
                }
                return first;
            }
            internal bool Add(TractionReadout a,TractionReadout b,double from,double until){
                bool changed=false;
                int s=First(a.Strain,b.Strain,ref changed),r=First(a.Rate,b.Rate,ref changed);
                int t=Math.Min(s,r);
                if(t<=from+2)throw new Exception("Difference before conduction");
                if(s<=250)strain++;
                if(r<=250)rate++;
                if(changed)relay++;
                if(t<=250)arrivals++;
                if(t<=until)early++;
                double paid=b.Cost[0]-a.Cost[0],stored=b.Cost[1]-a.Cost[1],delta=b.Cost[2]-a.Cost[2];
                if(paid>1e-10)more++;
                if(paid< -1e-10)less++;
                if(!NearToe(a.Bill.LeftMinimumJ,b.Bill.LeftMinimumJ))stock++;
                if(!NearToe(stored,.625*paid)||!NearToe(delta,-.0625*paid)||
                    t==251&&(changed||Math.Abs(paid)>1e-10))throw new Exception("Unbalanced traction cost");
                input+=Math.Abs(paid);heat+=Math.Abs(stored);water+=Math.Abs(delta);n++;
                return t<=250;
            }
            internal void Show(double drive,string name){
                Console.WriteLine("    Traction {0} {1} n {2} arrivals {3} before end {4} strain {5} rate {6} relay {7} stock {8} lower/higher {9}/{10} mean absolute mJ/kg input {11:F6} heat {12:F6} water ng/kg {13:F6}",
                    drive,name,n,arrivals,early,strain,rate,relay,stock,less,more,1000*input/n,1000*heat/n,1e6*water/n);
                if(early>arrivals||relay>arrivals||less+more>arrivals||stock>arrivals)
                    throw new Exception("Unmatched changes");
            }
        }

        sealed class TractionStudy {
            readonly HeatWaterBalance.RefillPower law=new HeatWaterBalance.RefillPower(.25,32,FootTickJ);
            readonly TractionChange hold=new TractionChange(),tail=new TractionChange();
            int n,all,any,onClock,tailAny,tailAll;
            double duration;
            internal void Add(Motion first,Motion last,Motion full,double at){
                double end=full.Contact.Normal.Duration;
                if(first.Distance!=last.Distance||first.SlipAt(end)!=last.SlipAt(end)||
                    !NearToe(first.LossJ,last.LossJ)||!NearToe(last.DriveSeconds-first.DriveSeconds,full.Stuck)||
                    !NearToe(last.Impulse-first.Impulse,last.HoldShear*full.Stuck))
                    throw new Exception("Mismatched hold control");
                int seen=0,late=0;
                for(int i=0;i<4;i++){
                    double start=128+at+.25*i;
                    var a=new TractionReadout(first,start,law);
                    var b=new TractionReadout(last,start,law);
                    var c=new TractionReadout(full,start,law);
                    double release=start+1000*last.DriveSeconds;
                    if(hold.Add(a,b,start+1000*first.DriveSeconds,release)){
                        if(i==0)onClock++;
                        seen++;
                    }
                    if(tail.Add(b,c,release,start+1000*end))late++;
                }
                if(seen>0)any++;
                if(seen==4)all++;
                if(late>0)tailAny++;
                if(late==4)tailAll++;
                duration+=full.Stuck;n++;
            }
            internal void Report(double drive){
                Console.WriteLine("    Traction {0} n {1} hold ms {2:F6} original {3} any/all {4}/{5} tail any/all {6}/{7}",
                    drive,n,1000*duration/n,onClock,any,all,tailAny,tailAll);
                hold.Show(drive,"hold");tail.Show(drive,"tail");
                Check(n>0&&all>0&&all<=onClock&&onClock<=any&&any<n&&all>tailAll&&hold.DuringHold,
                    drive+" · Aynı yüzey ve kayma altında tutunma kuvveti sinir uçlarına ulaşan atımları değiştirebiliyor");
            }
        }
    }
}
