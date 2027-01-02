using System;
using Window=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        static void SameJointSignal(StretchChannel a,StretchChannel b){
            if(a.Sent!=b.Sent||a.Received!=b.Received||a.Relayed!=b.Relayed||
                a.Last!=b.Last||a.Conductance!=b.Conductance)
                throw new Exception("Different joint signal");
        }

        // Direct sum of the exponentially weighted, rectified drives.
        // Advance the independent reference through each segment instead
        // of computing a weighted prefix as the observer does.
        static void AngularClockChecks(){
            var random=new Random(32107);
            foreach(bool activity in new[]{false,true}){
                var a=new HockAfferents(activity);var b=new HockAfferents(activity);
                var up=new StretchChannel(activity);var down=new StretchChannel(activity);
                double baseline=.5;
                a.Observe(0,Math.PI*.5);b.Observe(0,Math.PI*.5);
                var traffic=new Window[250];
                for(int t=0;t<250;t++){
                    double opens=0,closes=0,next=baseline;
                    int segments=1+random.Next(8);
                    for(int i=0;i<segments;i++){
                        double x=random.NextDouble(),start=i/(double)segments,end=(i+1.0)/segments;
                        if(t==0&&i==0)baseline=next=x; // final reading at the origin initializes the reference
                        double now=.001*(t+start);
                        a.Observe(now,Math.PI*x);
                        b.Observe(now,0);b.Observe(now,Math.PI*x);
                        b.Observe(.001*(t+.5*(start+end)),Math.PI*x);
                        double weight=(Math.Exp(end/10)-Math.Exp(start/10))/(Math.Exp(.1)-1);
                        double signed=32*(x-baseline)*Math.Exp(-1.0/60);
                        opens+=weight*Math.Max(0,2*x+signed);
                        closes+=weight*Math.Max(0,2*(1-x)-signed);
                        next=x+(next-x)*Math.Exp((start-end)/60);
                    }
                    baseline=next;
                    long sent=up.Sent+down.Sent,got=up.Received+down.Received,fired=up.Relayed+down.Relayed;
                    traffic[t].Sum=up.Advance(opens,t+1)+down.Advance(closes,t+1);
                    traffic[t].Emitted=(int)(up.Sent+down.Sent-sent);
                    traffic[t].Arrivals=(int)(up.Received+down.Received-got);
                    traffic[t].RelayPulses=(int)(up.Relayed+down.Relayed-fired);
                    a.Observe((t+1)*.001,Math.PI*.5);b.Observe((t+1)*.001,Math.PI*.5);
                    SameJointSignal(up,a.Opening);SameJointSignal(down,a.Closing);
                    SameJointSignal(up,b.Opening);SameJointSignal(down,b.Closing);
                    if(a.ElapsedMs!=t+1||b.ElapsedMs!=t+1)throw new Exception("Double counted joint input");
                }
                for(int i=0;i<250;i++)if(!traffic[i].Equals(a.Transmission(i))||!traffic[i].Equals(b.Transmission(i)))
                    throw new Exception("Joint release across fractional readings");
            }
            Check(true,"İki sinaps modelinde 500 milisaniye boyunca eklem açıları, yön ve salım zamanları bağımsız hesapla aynı");

            var leg=new HockAfferents();
            leg.Observe(0,Math.PI*.5);leg.Observe(.01099,Math.PI);
            long prior=leg.Opening.Sent;
            leg.Observe(.011,Math.PI);
            if(leg.Opening.Sent!=prior)throw new Exception("Backdated leg angle");
            leg.Observe(.012,Math.PI);
            if(leg.Opening.Sent!=prior+3)throw new Exception("Delayed leg response");
            leg.Observe(.0123,0);leg.Observe(.0128,Math.PI);
            leg.Observe(.15,Math.PI*.5);
            var fresh=new HockAfferents();
            fresh.Observe(.15,Math.PI*.5);
            foreach(var h in new[]{fresh,leg}){
                h.Observe(.275,Math.PI*.5);h.Observe(.4,Math.PI*.5);
            }
            for(int t=0;t<250;t++)if(!leg.Transmission(t).Equals(fresh.Transmission(t)))
                throw new Exception("Stale partial joint state");
            Check(true,"10,99 ms anındaki değişim 11 ms'de erken atım üretmiyor, kesinti eski açının etkisini temizliyor");

            // Same angle at every integer sample. Only the observer that
            // receives the intervening readings can register reversals.
            foreach(double origin in new[]{0.0,2.1e9}){
                var fast=new HockAfferents();var fixedAngle=new HockAfferents();
                fast.Observe(origin,Math.PI*.5);fixedAngle.Observe(origin,Math.PI*.5);
                for(int t=0;t<50;t++){
                    fast.Observe(origin+.001*(t+.1),Math.PI);
                    fast.Observe(origin+.001*(t+.5),0);
                    fast.Observe(origin+.001*(t+.9),Math.PI*.5);
                }
                fast.Observe(origin+.05,Math.PI*.5);fixedAngle.Observe(origin+.05,Math.PI*.5);
                foreach(var signal in new[]{fast.Opening,fast.Closing})
                    if(signal.Sent!=25||signal.Relayed!=5)throw new Exception("Lost opposite impulses");
                foreach(var signal in new[]{fixedAngle.Opening,fixedAngle.Closing})
                    if(signal.Sent!=4||signal.Relayed!=0)throw new Exception("Unobserved reversal");
            }
            Check(true,"Yalnızca ölçülen hızlı yön değişimleri iki kanalda da sinyal üretiyor, uzun çalışma süresinde sonuç korunuyor");
        }

        // Split a radial excursion equally between local compression
        // and shortening of a two-link leg. This is a geometric control.
        sealed class AngularPass {
            internal readonly HockAfferents Joint=new HockAfferents();
            internal readonly HeatWaterBalance.FootBalance Bill;
            internal readonly double Energy;
            internal AngularPass(int duration,double depth,bool slow,int stride,double delay,bool backdate){
                var pads=new PadOnset();var x=new double[24];
                var right=new HockAfferents();
                var book=SkinAccount(pads,Joint,right,8,.001);
                pads.Observe(0,x,null);Joint.Observe(0,Math.PI*.5);right.Observe(0,Math.PI*.5);
                for(int t=50;t<=150;t+=stride){
                    x[0]=.5*BranchDepth(Life.Unit(.5+(t-100.0)/duration),depth,slow);
                    double span=Math.Sqrt(2)*FootPose.LegLink-FootPose.DigitRadius*x[0];
                    double angle=2*Math.Asin(span/(2*FootPose.LegLink));
                    // Same pad and right leg timing in both calculations.
                    double now=.001*(t+delay);
                    pads.Observe(now,x,null);right.Observe(now,Math.PI*.5);
                    Joint.Observe(backdate ? .001*t : now,angle);
                }
                pads.Observe(.25,x,null);Joint.Observe(.25,Joint.Radians);right.Observe(.25,Math.PI*.5);
                Bill=book.Read(.25);
                var a=new Window[250];var b=new Window[250];
                for(int t=0;t<250;t++){
                    a[t]=pads.Tick(t,0);a[t].Include(Joint.Transmission(t));
                    b[t]=pads.Tick(t,1);b[t].Include(right.Transmission(t));
                }
                SameSkinAccount(Bill,HeatWaterBalance.TransitBill(a,SensoryFlux(),b,8));
                Energy=SkinClosure(Bill,8,.001);
            }
        }

        static void AngularBranches(int stride,double delay){
            int signals=0,relays=0,totals=0,changed=0,reversed=0,thermal=0,liquid=0,flip=0;
            int tenth=0,whole=0;
            double energy=0,absolute=0,heat=0,water=0;
            long oldCount=0,newCount=0;
            for(int d=10;d<=100;d+=10)for(int k=1;k<=20;k++){
                double early=0,timed=0;
                foreach(bool slow in new[]{true,false}){
                    var a=new AngularPass(d,.05*k,slow,stride,delay,true);
                    var b=new AngularPass(d,.05*k,slow,stride,delay,false);
                    bool sent=false,relay=false;
                    for(int i=0;i<250;i++){
                        var x=a.Joint.Tick(i);var y=b.Joint.Tick(i);
                        sent|=x.Emitted!=y.Emitted;relay|=x.Relayed!=y.Relayed;
                        oldCount+=x.Relayed;newCount+=y.Relayed;
                    }
                    if(sent)signals++;
                    if(relay)relays++;
                    if(a.Bill.Signals.Relays!=b.Bill.Signals.Relays)totals++;
                    double dh=b.Bill.Body.StoredJ.Value-a.Bill.Body.StoredJ.Value;
                    double dw=b.Bill.Body.WaterChangeMg.Value-a.Bill.Body.WaterChangeMg.Value;
                    if(!NearToe(dh,0))thermal++;
                    if(!NearToe(dw,0)){
                        liquid++;
                        double settled=-.0625*(b.Energy-a.Energy);
                        if(!NearToe(settled,0)&&Math.Sign(settled)!=Math.Sign(dw))flip++;
                    }
                    energy+=b.Energy-a.Energy;absolute+=Math.Abs(b.Energy-a.Energy);
                    heat+=dh;water+=dw;
                    early=a.Energy-early;timed=b.Energy-timed;
                }
                if(!NearToe(early,timed))changed++;
                if(!NearToe(early,0)&&!NearToe(timed,0)&&Math.Sign(early)!=Math.Sign(timed)){
                    reversed++;
                    double smaller=Math.Min(Math.Abs(early),Math.Abs(timed));
                    if(smaller>=.0001)tenth++;
                    if(smaller>=.001)whole++;
                }
            }
            Console.WriteLine("    Angular {0} ms phase {1} · changed emission {2} relay {3} count {4} · pulses {5}/{6} · speed {7} reversed {8} · heat {9} water {10}",
                stride,delay,signals,relays,totals,oldCount,newCount,changed,reversed,thermal,liquid);
            Console.WriteLine("    Angular means · energy {0:E8} absolute {1:E8} heat {2:E8} water {3:E8}",
                energy/400,absolute/400,heat/400,water/400);
            Console.WriteLine("    Angular speed margins {0}/{1} · water reversed {2}",tenth,whole,flip);
            if(stride==1&&delay==.75){
                Check(signals==343&&relays==117&&totals==8&&oldCount==498&&newCount==498&&
                    changed==189&&reversed==51&&tenth==21&&whole==13&&thermal==343&&liquid==237&&flip==130&&
                    NearToe(energy/400,-.00002532568640)&&NearToe(absolute/400,.00051458533854)&&
                    NearToe(heat/400,-.00002362806696)&&NearToe(water/400,-.00000231690108),
                    "Toplam 498 aktarım korunurken 117 dizide sinyal, 51 çiftte enerji sırası ve 130 kayıtta su farkının yönü değişiyor");
            }
            if(stride==25&&delay==.75&&!(relays==102&&totals==0&&oldCount==472&&newCount==472))
                throw new Exception("Relay timing at equal counts");
            Check(relays>=totals&&absolute+1e-10>=Math.Abs(energy)&&changed>=reversed,
                stride+" ms · "+delay+" ms gecikme · aynı derinliklerle eklem ve deri sinyallerinin enerji, ısı ve su hesabı kapanıyor");
        }
        // Two independent observers get the same geometry, pressure
        // readings and forecast deadlines. Only the control backdates
        // the angle to the preceding tick, as in the older calculation.
        sealed class AngularReturns {
            readonly HockReturn early=new HockReturn(),timed=new HockReturn();
            readonly HockAfferents[] legs={new HockAfferents(),new HockAfferents(),new HockAfferents(),new HockAfferents()};
            int paths,contrast,forecasts;
            double oldLoss,newLoss,meanLoss;
            internal void Sample(int frame,HockAfferents[] measured,double share){
                if(frame==0){
                    early.Interrupt();timed.Interrupt();
                    foreach(var leg in legs)leg.Clear();
                }
                double edge=frame*.025,at=frame==0?0:edge+.00075;
                for(int side=0;side<2;side++){
                    double angle=measured[side].Radians;
                    legs[side].Observe(edge,angle);
                    legs[side].Observe(at,angle);
                    legs[side+2].Observe(at,angle);
                }
                double a=share<0?0:share,b=share<0?0:1-share;
                early.Observe(at,legs[0],legs[1],0,a,b);
                timed.Observe(at,legs[2],legs[3],0,a,b);
            }
            internal void Compare(HockReturn.Trial original){
                var a=early.Latest.Value;var b=timed.Latest.Value;
                if(a.Contrast!=original.Contrast||!NearToe(a.Prediction,original.Prediction)||
                    a.Prior!=paths||b.Prior!=paths||a.At!=b.At||a.Issued!=b.Issued||
                    a.At<=a.Issued||a.Boundary!=b.Boundary||a.Observed!=b.Observed||
                    a.Average!=b.Average||!NearToe(a.Observed,original.Observed))
                    throw new Exception("Inconsistent return comparison");
                if(a.Contrast!=b.Contrast)contrast++;
                if(!NearToe(a.Prediction,b.Prediction))forecasts++;
                oldLoss+=Math.Pow(a.Prediction-a.Observed,2);
                newLoss+=Math.Pow(b.Prediction-b.Observed,2);
                meanLoss+=Math.Pow(a.Average-a.Observed,2);
                paths++;
            }
            internal void Report(int stride){
                Console.WriteLine("    Angular return {0} ms · contrast {1} predictions {2} · error {3:F9} / {4:F9} · mean {5:F9}",
                    stride,contrast,forecasts,oldLoss/paths,newLoss/paths,meanLoss/paths);
                bool result=stride==25?contrast==8&&forecasts==0&&oldLoss==newLoss&&oldLoss==meanLoss:
                    stride==100&&contrast==9&&forecasts==18&&oldLoss<newLoss&&newLoss<meanLoss;
                Check(paths==20&&early.Examples==paths&&timed.Examples==paths&&result,
                    stride+" ms · eklem kayıtlarında 20 tahmin aynı basınç dönüşünden önce verildi");
            }
        }

        static void AngularChecks(){
            AngularClockChecks();
            AngularBranches(1,.25);AngularBranches(1,.75);
            AngularBranches(5,.75);AngularBranches(25,.75);
        }
    }
}
