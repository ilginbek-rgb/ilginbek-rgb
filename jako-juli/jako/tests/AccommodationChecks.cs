using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void RelayStepChecks(){
            var rule=new RelayThreshold(.25,false);
            var held=new RelayThreshold(.25,true);
            var cell=new PlantarAfferents.Cell();
            double a=0;
            // Apply one constant input, below threshold, for 60 ms.
            for(int t=1;t<=60;t++){
                double x=t*.1;
                if(rule.Step(ref cell,.95,ref a)||!NearToe(cell.Voltage,.95*(1-Math.Exp(-x)))||
                    !NearToe(a,.95*(1-(1+x)*Math.Exp(-x))))throw new Exception("Step response");
            }
            if(!rule.Step(ref cell,20,ref a)||cell.Voltage!=0)throw new Exception("Relay reset");
            double atReset=a;
            for(int i=1;i<=4;i++)if(rule.Step(ref cell,20,ref a)||cell.Voltage!=0||
                !NearToe(a,atReset*Math.Exp(-.1*i)))throw new Exception("Threshold carry");
            // Numerically integrate the two differential equations instead
            // of using the production transition. Hold reset for four ticks.
            var random=new Random(624315);
            int spikes=0;
            for(int version=0;version<3;version++){
                var test=version==0?new RelayThreshold():version==1?rule:held;
                cell=new PlantarAfferents.Cell();a=0;
                double v=0,m=0;
                int rest=0;
                for(int t=0;t<4000;t++){
                    double input=t%137>93?0:4*random.NextDouble();
                    bool spike=false;
                    const double h=.1/256;
                    for(int i=0;i<256;i++){
                        double dv=rest>0?0:input-v,da=v-m;
                        m+=h*(da+.5*h*(dv-da));
                        v+=h*dv*(1-.5*h);
                    }
                    if(rest>0)rest--;
                    else if(v>=(version==0?1:version==1?1+.25*m:4.0/3)){
                        v=0;rest=4;spike=true;spikes++;
                    }
                    if(test.Step(ref cell,input,ref a)!=spike||Math.Abs(cell.Voltage-v)>1e-6||
                       version==1&&Math.Abs(a-m)>1e-6||cell.Remaining!=rest)
                        throw new Exception("Independent relay integration");
                }
            }
            Check(spikes>0,"12.000 sinir adımı bağımsız sayısal çözümle uyuşuyor. Atım sonrasında gerilim sıfırlanırken eşik belleği sönüyor");
        }

        sealed class RelayTrial {
            internal long First,During,Total;
            internal double Input,Heat,Water,Reserve;
        }
        // Only the relay changes. No joint signals. The other foot supplies
        // a load reading on the final tick, with no preceding stimulation.
        static RelayTrial[] RelayPath(int duration,double depth,bool slow,int stride,double gain,bool active){
            var paths=new[]{new PadOnset(active),new PadOnset(active,new RelayThreshold(gain,false)),
                            new PadOnset(active,new RelayThreshold(gain,true))};
            var input=new double[24];
            for(int t=0;t<=250;t+=stride){
                double u=Life.Unit(.5+(t-200)/(double)duration);
                input[0]=BranchDepth(u,depth,slow);
                if(t==250)input[12]=.01;
                foreach(var path in paths)path.Observe(t*.001,input,t==250?3:0);
            }
            var results=new RelayTrial[3];
            var source=paths[0].Read(0);
            for(int k=0;k<3;k++){
                var p=paths[k];
                var onset=p.Latest.Value.Left;
                if(onset.Ticks!=50-stride||onset.ClearRelays!=0)throw new Exception("Speed comparison window");
                var book=SkinAccount(p,scaled:.001);
                var state=book.Read(.25);
                var stop=book.IfEmissionsStop(.25);
                var end=stop.AtLimit;
                var copy=p.Read(0);
                if(copy.Sent!=source.Sent||copy.Received!=source.Received||copy.Conductance!=source.Conductance||
                   onset.Relays!=copy.Relayed)throw new Exception("Upstream changed");
                // Run beyond the quiet bound. Check that the copied voltage
                // history travels with the channel and later spikes stop.
                for(int t=1;t<=180;t++)copy.Advance(0,250+t);
                if(copy.Relayed!=end.Signals.Relays||copy.Received!=end.Signals.Arrivals||
                   p.Read(0).Relayed!=onset.Relays)throw new Exception("Late pulse or shared state");
                var trial=results[k]=new RelayTrial{First=onset.FirstRelay,During=onset.Relays,
                    Total=copy.Relayed,Input=SkinClosure(end,scaled:.001),Reserve=state.LeftMinimumJ,
                    Heat=state.Body.StoredJ.Value,Water=state.Body.WaterChangeMg.Value};
                if(!NearToe(trial.Input-results[0].Input,(trial.Total-results[0].Total)*.0005/.75))
                    throw new Exception("Price beyond the relay");
            }
            return results;
        }

        static void RelayBranchSet(int stride,double gain,bool active){
            var count=new int[3];var fastOnly=new int[3];var slowOnly=new int[3];
            var both=new int[3];var faster=new int[3];var all=new long[3];
            int later=0,earlier=0,equal=0,earlyStatic=0,delayed=0,less=0,tie=0,extra=0;
            int shifted=0,shiftHeat=0,shiftWater=0,shiftReserve=0;
            double lowHeat=0,highHeat=0,lowWater=0,highWater=0;
            for(int duration=10;duration<=100;duration+=10)for(int scale=1;scale<=20;scale++){
                var slow=RelayPath(duration,.05*scale,true,stride,gain,active);
                var fast=RelayPath(duration,.05*scale,false,stride,gain,active);
                for(int j=0;j<3;j++){
                    var a=slow[j];var b=fast[j];
                    if(a.First>0)count[j]++;
                    if(b.First>0)count[j]++;
                    if(a.First==0&&b.First>0)fastOnly[j]++;
                    if(a.First>0&&b.First==0)slowOnly[j]++;
                    if(a.First>0&&b.First>0){both[j]++;if(b.First<a.First)faster[j]++;}
                    all[j]+=a.Total+b.Total;
                }
                foreach(var path in new[]{slow,fast}){
                    var f=path[0];var a=path[1];var s=path[2];
                    if(a.First>0&&f.First==0||a.First>0&&a.First<f.First)
                        throw new Exception("Lower threshold responded later");
                    if(a.First>0&&a.First>f.First)later++;
                    if(a.First>0&&a.First==f.First)equal++;
                    if(a.First>0&&s.First==0)earlier++;
                    if(a.First>0&&s.First>0&&a.First<s.First)earlyStatic++;
                    if(s.First>0&&(a.First==0||a.First>s.First))delayed++;
                    if(a.Total<f.Total)less++;else if(a.Total==f.Total)tie++;else extra++;
                    if(a.First>f.First&&a.Total==f.Total&&a.During==f.During){
                        shifted++;
                        if(!NearToe(a.Heat,f.Heat))shiftHeat++;
                        if(!NearToe(a.Water,f.Water))shiftWater++;
                        if(!NearToe(a.Reserve,f.Reserve))shiftReserve++;
                        lowHeat=Math.Min(lowHeat,a.Heat-f.Heat);highHeat=Math.Max(highHeat,a.Heat-f.Heat);
                        lowWater=Math.Min(lowWater,a.Water-f.Water);highWater=Math.Max(highWater,a.Water-f.Water);
                    }
                }
            }
            Console.WriteLine("    Threshold {0} {1} {2} · response {3} · fast only {4} slow only {5} · both {6} faster {7} · total {8}",
                stride,gain,active,string.Join("/",count),string.Join("/",fastOnly),string.Join("/",slowOnly),
                string.Join("/",both),string.Join("/",faster),string.Join("/",all));
            Console.WriteLine("    Differences · unit later {0} equal {1} · static silent {2} earlier {3} later {4} · lower {5} tie {6} extra {7}",
                later,equal,earlier,earlyStatic,delayed,less,tie,extra);
            Console.WriteLine("    Timing · same {0} heat {1} water {2} reserve {3} heat {4:G8} .. {5:G8} water {6:G8} .. {7:G8}",
                shifted,shiftHeat,shiftWater,shiftReserve,lowHeat,highHeat,lowWater,highWater);
            if(delayed>0||earlier==0||later==0||extra!=0||less==0||tie==0||faster[1]==0||
               count[0]<count[1]||count[1]<count[2])throw new Exception("Threshold controls");
            if(stride==1&&gain==.25&&!active)
                Check(count[0]==352&&count[1]==346&&count[2]==327&&faster[1]==168&&both[1]==170&&
                    shifted==85&&shiftReserve==17&&shiftHeat==24&&shiftWater==24&&lowWater<0&&highWater>0,
                    "Hızları farklı 200 çiftte ilk atım ve toplam ayrılıyor. 24 örnekte eşit sayılar farklı ısı ve su hesabı veriyor");
        }

        // Fit a constant comparison using only total pulse counts.
        // Freeze it before looking at other durations, depths or routes.
        sealed class RelayTrain {
            readonly double[] signal=new double[50+PlantarAfferents.FootTail.QuietLimitMs];
            internal readonly int Target,First;
            internal RelayTrain(int duration,double depth,bool slow){
                var p=new PadOnset(false,new RelayThreshold(.25,false));
                var x=new double[24];
                p.Observe(.1,x,null);
                for(int t=150;t<=250;t++){
                    x[0]=BranchDepth(Life.Unit(.5+(t-200)/(double)duration),depth,slow);
                    p.Observe(.001*t,x,null);
                    if(t>200)signal[t-201]=p.Read(0).Conductance;
                    if(First==0&&p.Read(0).Relayed>0)First=t-200;
                }
                var channel=p.Read(0);
                for(int t=50;t<signal.Length;t++){
                    channel.Advance(0,t+201);signal[t]=channel.Conductance;
                }
                Target=(int)channel.Relayed;
                int first;
                if(Replay(new RelayThreshold(.25,false),out first)!=Target||first!=First)
                    throw new Exception("Isolated conductance replay");
            }
            // Diagnostic only. With the recorded drive held constant over
            // each ms, find the first continuous crossing before any reset.
            // Voltage minus threshold is c+(d+e*x)*exp(-x), x in units of
            // 10 ms. Check an interior maximum as well as the right edge.
            internal double Crossing(double gain,double boundary){
                double v=0,a=0;
                for(int t=0;t<50;t++){
                    double i=signal[t],dv=v-i,da=a-i;
                    double c=(1-gain)*i-boundary,d=dv-gain*da,e=-gain*dv;
                    double end=.1;
                    if(e>0){
                        double peak=(e-d)/e;
                        if(peak>0&&peak<end)end=peak;
                    }
                    if(c+(d+e*end)*Math.Exp(-end)>=0){
                        double low=0;
                        for(int step=0;step<40;step++){
                            double x=(low+end)/2;
                            if(c+(d+e*x)*Math.Exp(-x)>=0)end=x;else low=x;
                        }
                        return t+10*end;
                    }
                    a=i+(da+.1*dv)*Math.Exp(-.1);
                    v=i+dv*Math.Exp(-.1);
                }
                return 0;
            }
            internal int Replay(RelayThreshold rule,out int first){
                var cell=new PlantarAfferents.Cell();
                double memory=0;
                first=0;int count=0;
                for(int t=0;t<signal.Length;t++)if(rule.Step(ref cell,signal[t],ref memory)){
                    if(t<50&&first==0)first=t+1;
                    count++;
                }
                return count;
            }
        }
        static void RelayTransfer(){
            var training=new RelayTrain[200];
            int target=0,n=0;
            for(int d=10;d<=90;d+=20)for(int scale=1;scale<=20;scale++)for(int s=0;s<2;s++){
                var a=new RelayTrain(d,.05*scale,s==0);
                training[n++]=a;target+=a.Target;
            }
            int error=int.MaxValue,firstFit=-1,lastFit=-1,matches=0,best=0;
            for(int index=0;index<=500;index++){
                int sum=0;
                var fixedRule=new RelayThreshold(index/2000.0,true);
                foreach(var trace in training){
                    int first;
                    sum+=trace.Replay(fixedRule,out first);
                }
                int delta=Math.Abs(target-sum);
                if(delta>error)continue;
                if(delta<error){firstFit=index;matches=0;error=delta;best=sum;}
                matches++;lastFit=index;
            }
            Console.WriteLine("    Fitted · target {0} difference {1} low {2} high {3} count {4}",target,error,firstFit,lastFit,matches);
            Check(target==570&&best==571&&firstFit==RelayFit&&matches==1,
                "501 sabit eşik arasında ilk 200 yaklaşmada en yakın toplam 570 yerine 571 atım");
            var rule=new RelayThreshold(firstFit/2000.0,true);
            int active=0,constant=0,same=0,changed=0,slow=0,fast=0,early=0,late=0,onlyA=0,onlyC=0;
            int missing=0,hidden=0;
            double low=double.PositiveInfinity,high=double.NegativeInfinity;
            for(int d=12;d<=92;d+=10)for(int scale=0;scale<20;scale++)for(int s=0;s<2;s++){
                var a=new RelayTrain(d,.025+.05*scale,s==0);
                int first;
                int count=a.Replay(rule,out first);
                active+=a.Target;constant+=count;
                double x=a.Crossing(.25,1),y=a.Crossing(0,1/(1-firstFit/2000.0));
                if(Math.Ceiling(x)!=a.First||Math.Ceiling(y)!=first)missing++;
                if(a.First==0&&first>0)onlyC++;
                if(a.First>0&&first==0)onlyA++;
                if(a.First==0||first==0)continue;
                if(a.First<first)early++;
                if(a.First>first)late++;
                if(a.Target!=count)continue;
                same++;
                if(a.First==first){if(Math.Abs(x-y)>.1)hidden++;continue;}
                changed++;
                if(s==0)slow++;else fast++;
                low=Math.Min(low,x-y);high=Math.Max(high,x-y);
                if(Math.Abs(a.First-first)!=1)throw new Exception("Timing spread changed");
            }
            Console.WriteLine("    Transfer · totals {0} {1} same {2} changed {3} early {4} late {5} only {6} {7}",
                active,constant,same,changed,early,late,onlyA,onlyC);
            Console.WriteLine("    Within tick · slow {0} fast {1} range {2:F8} .. {3:F8} hidden {4} missed {5}",
                slow,fast,low,high,hidden,missing);
            Check(active==981&&constant==984&&same==289&&changed==78&&slow==36&&fast==42&&onlyA+onlyC==0,
                "360 yeni yaklaşmada 289 kez aynı sayıda atım görüldü. Bunların 78’inde ilk atımlar farklı adımlara düştü");
            Check(missing==0&&hidden==156&&low<-.35&&high>1.08,
                "İlk eşik geçişleri doğru milisaniyede. Aynı adıma düşen 211 çiftin 156’sında hesaplanan fark 0,1 ms’yi aşıyor");
        }

        // The fitted value is checked independently in RelayTransfer. Do
        // not refit on the 20 flight geometries or change the joint paths.
        const int RelayFit=235;
        sealed class RelayFlights {
            readonly PadOnset adaptive=new PadOnset(false,new RelayThreshold(.25,false));
            readonly PadOnset fitted=new PadOnset(false,new RelayThreshold(RelayFit/2000.0,true));
            readonly double[] depths=new double[24];
            HeatWaterBalance.SkinSeries a,b;
            int routes,aligned,fewer;
            internal void Observe(int frame,double now,PadOnset source,HockAfferents left,HockAfferents right){
                if(frame==0){
                    adaptive.Clear();fitted.Clear();
                    a=SkinAccount(adaptive,left,right,8,.001);
                    b=SkinAccount(fitted,left,right,8,.001);
                }
                if(!source.CopyDepths(now,depths))throw new Exception("No measured geometry");
                adaptive.Observe(now,depths,null);
                fitted.Observe(now,depths,null);
            }
            static void Upstream(HeatWaterBalance.FootBalance x,HeatWaterBalance.FootBalance y){
                if(x.Signals.Emissions!=y.Signals.Emissions||x.Signals.Arrivals!=y.Signals.Arrivals||
                   x.Signals.ReleaseWeight!=y.Signals.ReleaseWeight)throw new Exception("Upstream changed");
            }
            internal void Compare(int frame,double now,HeatWaterBalance.FootBalance original){
                var x=a.Read(now);var y=b.Read(now);
                Upstream(x,original);Upstream(y,original);aligned++;
                if(frame!=80)return;
                double peak=Math.Max(x.LeftMinimumJ,x.RightMinimumJ)-Math.Max(y.LeftMinimumJ,y.RightMinimumJ);
                var first=a.IfEmissionsStop(now);var second=b.IfEmissionsStop(now);
                var u=first.AtLimit;var v=second.AtLimit;
                Upstream(u,v);
                long count=u.Signals.Relays-v.Signals.Relays;
                double energy=SkinClosure(u,8,.001)-SkinClosure(v,8,.001);
                var p=first.AfterLimit.At(3000);var q=second.AfterLimit.At(3000);
                double heat=u.Body.StoredJ.Value+p.HeatJ.Value-v.Body.StoredJ.Value-q.HeatJ.Value;
                double water=u.Body.WaterChangeMg.Value+p.WaterMg-v.Body.WaterChangeMg.Value-q.WaterMg;
                if(!NearToe(energy,.0005*count/.75)||!NearToe(heat,.625*energy)||!NearToe(water,-.0625*energy))
                    throw new Exception("Neural and physical balance disagree");
                if(count<0)fewer++;
                Console.WriteLine("    Relay route {0} · gap {1} input {2:F8} heat {3:F8} water {4:F8} peak {5:F8}",
                    ++routes,count,energy,heat,water,peak);
            }
            internal void Report(){
                Console.WriteLine("    Relay routes {0} aligned {1} fewer {2}",routes,aligned,fewer);
                Check(routes==20&&aligned==1420&&fewer==20,"20 geometride değişen eşik yalnızca deri aktarma hücrelerinde. Enerji, ısı ve su hesabı kapanıyor");
            }
        }

        // Compare first pulses strictly within measured contact-to-load
        // intervals. No elapsed tick means no timing comparison.
        sealed class RelayLanding {
            readonly ConductionLanding conduction=new ConductionLanding();
            readonly PadOnset adaptive=new PadOnset(false,new RelayThreshold(.25,false));
            readonly PadOnset fitted=new PadOnset(false,new RelayThreshold(RelayFit/2000.0,true));
            int pairs,adaptiveBoth,fittedBoth,feet,both,earlier,later,onlyA,onlyC;
            internal void Observe(double now,double[] depth,int bearing){
                conduction.Observe(now,depth);
                adaptive.Observe(now,depth,bearing);fitted.Observe(now,depth,bearing);
            }
            void Compare(PadOnset.Onset original,PadOnset.Onset a,PadOnset.Onset b){
                if(original.Emissions!=a.Emissions||a.Emissions!=b.Emissions||
                   original.Arrivals!=a.Arrivals||a.Arrivals!=b.Arrivals||
                   original.Ticks!=a.Ticks||a.Ticks!=b.Ticks)throw new Exception("Different pad drives");
                if(original.Ticks==0)return;
                feet++;
                if(a.FirstRelay==0){if(b.FirstRelay>0)onlyC++;return;}
                if(b.FirstRelay==0){onlyA++;return;}
                both++;
                if(a.FirstRelay<b.FirstRelay)earlier++;
                if(a.FirstRelay>b.FirstRelay)later++;
            }
            internal void Add(PadOnset.Pair original){
                var a=adaptive.Latest.Value;var b=fitted.Latest.Value;
                conduction.Add(a);
                Compare(original.Left,a.Left,b.Left);
                Compare(original.Right,a.Right,b.Right);
                if(a.Left.Ticks>0&&a.Right.Ticks>0)pairs++;
                if(a.Left.Relays>0&&a.Right.Relays>0)adaptiveBoth++;
                if(b.Left.Relays>0&&b.Right.Relays>0)fittedBoth++;
                adaptive.Clear();fitted.Clear();
            }
            internal void Report(int stride){
                conduction.Report(stride);
                Console.WriteLine("    Relay landing "+stride+" ms · complete {0} both feet {1} {2} · feet {3} matched {4} earlier {5} later {6} only {7} {8}",
                    pairs,adaptiveBoth,fittedBoth,feet,both,earlier,later,onlyA,onlyC);
                bool expected=stride==1?pairs==20&&feet==40&&both==20&&adaptiveBoth==6&&later==4&&onlyC==1:
                    stride==25?pairs==20&&feet==40&&both==16&&adaptiveBoth==4&&later==1&&onlyC==0:
                    stride==100&&pairs==0&&feet==7&&both==1&&adaptiveBoth==0&&later==1&&onlyC==1;
                Check(expected&&adaptiveBoth==fittedBoth&&earlier==0&&onlyA==0,
                    stride+" ms örneklemede iki ayağın temas ve yük aralıkları eşik kıyasından önce doğrulandı");
            }
        }

        static void AccommodationChecks(){
            RelayStepChecks();
            RelayTransfer();
            foreach(double gain in new[]{.125,.25,.375})RelayBranchSet(1,gain,false);
            RelayBranchSet(5,.25,false);
            RelayBranchSet(1,.25,true);
        }
    }
}
