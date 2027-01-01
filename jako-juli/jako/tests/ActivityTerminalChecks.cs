using System;
using System.Collections.Generic;
using Tail=Tunek.HeatWaterBalance.SkinSeries.Continuation;

namespace Tunek
{
    public static partial class Checks
    {
        // Expand each release separately. A later arrival consumes 1/4 of
        // the remaining supply. Integrate every pulse's activity over its
        // overlap with the recovery interval, without using the recurrence.
        static double ResidualFromPulses(List<int> arrivals,int now){
            double sum=0;
            for(int i=0;i<arrivals.Count;i++){
                int start=arrivals[i];
                double exposure=0;
                foreach(int t in arrivals)
                    exposure+=Math.Exp(-Math.Max(0,start-t)/40.0)-Math.Exp((t-now)/40.0);
                sum+=.25*Math.Pow(.75,arrivals.Count-1-i)*Math.Exp((start-now)/80.0-.125*exposure);
            }
            return sum;
        }

        static void ActivityTerminalChecks(){
            var channel=new StretchChannel(true);
            var fixedRate=new StretchChannel();
            var history=new[]{new List<int>(),new List<int>(),new List<int>()};
            var input=new double[3];var ready=new int[3];
            var pending=new bool[524,3];
            var rng=new Random(83657);
            double drive=0,voltage=0;int next=0,pulses=0;
            for(int t=1;t<=520;t++){
                double level=t<340?rng.NextDouble()*11:0;
                double release=0;
                for(int e=0;e<3;e++){
                    if(t>=ready[e]){
                        double v=level*(1<<e)/2;
                        input[e]=v+(input[e]-v)*Math.Exp(-.1);
                        if(input[e]>=1){
                            input[e]=0;ready[e]=t+5;pending[t+3,e]=true;
                        }
                    }
                    if(!pending[t,e])continue;
                    release+=1-ResidualFromPulses(history[e],t);
                    history[e].Add(t);
                }
                drive=drive*Math.Exp(-1.0/12)+release;
                if(t>=next){
                    voltage=drive+(voltage-drive)*Math.Exp(-.1);
                    if(voltage>=1){pulses++;voltage=0;next=t+5;}
                }
                fixedRate.Advance(level,t);
                if(!NearToe(channel.Advance(level,t),release)||!NearToe(channel.Conductance,drive)||
                    channel.Relayed!=pulses||channel.Sent!=fixedRate.Sent||channel.Received!=fixedRate.Received)
                    throw new Exception("Activity changed an axon or a relay differed from pulse history");
                for(int e=0;e<3;e++){
                    if(!NearToe(channel.Deficit(e),ResidualFromPulses(history[e],t))||
                        !NearToe(channel.State(e).After(189),ResidualFromPulses(history[e],t+189)))
                        throw new Exception("Recovery after irregular activity");
                }
            }
            Check(pulses>0&&channel.Received>pulses,
                "Üç ayrı ucun açığı, yeni salımı ve sonraki hücrenin atımları tek tek varışlardan hesaplanabiliyor");

            // A late first read, then clear the source. Compare the saved
            // group with the same endings advanced one millisecond at a time.
            var pad=new PadOnset(true);var leg=new HockAfferents(true);var other=new HockAfferents(true);
            var depths=new double[24];
            var account=SkinAccount(pad,leg,other,100,.001);
            for(int i=0;i<=751;i++){
                for(int j=0;j<24;j++)depths[j]=.5+.47*Math.Sin(i*.15+j*.3);
                pad.Observe(i*.001,depths,0);
                leg.Observe(i*.001,1.3+.6*Math.Cos(i*.11));other.Observe(i*.001,1.3);
            }
            var channels=new StretchChannel[28];
            for(int i=0;i<24;i++)channels[i]=pad.Read(i);
            channels[24]=leg.Opening;channels[25]=leg.Closing;
            channels[26]=other.Opening;channels[27]=other.Closing;
            var saved=account.Read(.751);
            var copy=account.IfEmissionsStop(.751);
            if(saved==null||copy==null||account.Read(.751)!=saved||pad.CopyDepths(.750,depths))
                throw new Exception("Active account timing");
            pad.Clear();leg.Clear();other.Clear();
            if(pad.CopyDepths(.751,depths))throw new Exception("Stale depths after reset");
            int first=0;double peak=0;
            for(int t=1;t<=400;t++){
                for(int i=0;i<28;i++)channels[i].Advance(0,751+t);
                if(t<3)continue;
                double max=0;
                for(int k=0;k<4;k++){
                    bool joint=k>=2;int side=k%2,count=joint?2:12,start=joint?24+side*2:side*12;
                    var group=copy.Terminals(side,joint,t).Value;
                    double sum=0,high=0;
                    for(int i=start;i<start+count;i++)for(int e=0;e<3;e++){
                        double d=channels[i].Deficit(e);
                        sum+=d;high=Math.Max(high,d);
                    }
                    if(!NearToe(high,group.PeakDeficit)||!NearToe(sum/(3*count),group.MeanDeficit))
                        throw new Exception("Activity histories pooled before recovery");
                    max=Math.Max(max,high);
                }
                if(t>=48&&max<=.05&&first==0){first=t;peak=max;}
            }
            var p=copy.Within(.05);
            var reference=new RecoverySum(copy.AtLimit);
            for(int i=48;i<first;i++)reference.Advance();
            reference.Verify(p.Exchange);
            pad.Observe(1,depths,0);leg.Observe(1,1.3);
            Check(first>48&&first==p.SinceStopMs&&NearToe(peak,p.PeakDeficit)&&
                pad.Read(0).ActivityDependent&&leg.Opening.ActivityDependent&&leg.Opening.Received==0&&
                pad.Read(0).Deficit(0)==0&&leg.Opening.State(1).Activity==0,
                "Geç başlayan hesapta 84 ucun toparlanması tek adımlarla uyuşuyor. Kaynak sıfırlanınca önceki iz taşınmıyor");
            ActivityBranchChecks();
        }

        static void ActivityBranchChecks(){
            int higher=0,more=0,earlier=0,reversed=0,changedCost=0;
            for(int duration=10;duration<=100;duration+=10)for(int scale=1;scale<=20;scale++){
                var marks=new int[2,2];var price=new double[2,2];
                for(int s=0;s<2;s++){
                    var before=new HeatWaterBalance.SignalTotals();
                    for(int a=0;a<2;a++){
                        var pads=MovingSkin(duration,.05*scale,s==0,0,a==1);
                        var series=SkinAccount(pads,capacity:8,scaled:.001);
                        series.Read(.25);
                        var copy=series.IfEmissionsStop(.25);
                        marks[s,a]=copy.Within(.05).SinceStopMs;
                        price[s,a]=SkinClosure(copy.AtLimit,8,.001);
                        var signals=copy.AtLimit.Signals;
                        if(a==0){before=signals;continue;}
                        if(signals.Emissions!=before.Emissions||signals.Arrivals!=before.Arrivals)
                            throw new Exception("Branch or emissions changed");
                        if(signals.ReleaseWeight>before.ReleaseWeight+1e-10)higher++;
                        if(signals.Relays>before.Relays)more++;
                        if(marks[s,1]<marks[s,0])earlier++;
                    }
                }
                if((marks[0,0]-marks[1,0])*(marks[0,1]-marks[1,1])<0)reversed++;
                if(BalanceSign(price[0,0]-price[1,0])*BalanceSign(price[0,1]-price[1,1])<0)changedCost++;
                if(duration==10&&scale==10)Console.WriteLine("    10 ms, half radius, slow and fast · fixed {0} {1} · active {2} {3}",
                    marks[0,0],marks[1,0],marks[0,1],marks[1,1]);
            }
            Console.WriteLine("    Moving branch · higher {0} more relays {1} earlier {2} reversed time {3} cost {4}",
                higher,more,earlier,reversed,changedCost);
            Check(higher==380&&earlier==380&&more==215&&reversed==64&&changedCost==1,
                "200 dal çifti içinde 64 kez toparlanma süresinin, bir kez enerji maliyetinin sırası değişiyor");
        }

        // Replay only the current pad depths and leg angles at each frame.
        // No repeated pose evaluation and no second motor or decision step.
        sealed class ActivityFlights {
            readonly PadOnset pads=new PadOnset(true);
            readonly HockAfferents left=new HockAfferents(true),right=new HockAfferents(true);
            readonly double[] depths=new double[24];
            HeatWaterBalance.SkinSeries account,skinOnly,jointsOnly;
            Tail prior;
            int n,checkedFrames,latestJoint,latestSkin,changedGroup,jointCostDominates;
            internal void Observe(int frame,double now,PadOnset source,HockAfferents a,HockAfferents b){
                if(frame==0){
                    pads.Clear();left.Clear();right.Clear();prior=null;
                    account=SkinAccount(pads,left,right,8,.001);
                    skinOnly=SkinAccount(pads,a,b,8,.001);
                    jointsOnly=SkinAccount(source,left,right,8,.001);
                }
                if(!source.CopyDepths(now,depths)||!a.AtAnchor(now)||!b.AtAnchor(now))
                    throw new Exception("Unavailable geometry");
                pads.Observe(now,depths,null);
                left.Observe(now,a.Radians);right.Observe(now,b.Radians);
            }
            static int Filled(Tail tail){
                for(int t=0;t<=2400;t++){
                    var p=tail.AfterLimit.At(t);
                    if(p.LeftDebtJ==0&&p.RightDebtJ==0)return 48+t;
                }
                throw new Exception("No full reserve");
            }
            internal void Compare(int frame,double now,HeatWaterBalance.FootBalance observed,Tail fixedCopy){
                var current=account.Read(now);
                if(current==null||skinOnly.Read(now)==null||jointsOnly.Read(now)==null||
                    current.Signals.Emissions!=observed.Signals.Emissions||
                    current.Signals.Arrivals!=observed.Signals.Arrivals)
                    throw new Exception("Alternative changed incoming impulses");
                if(prior!=null){
                    for(int t=1;t<=3;t++)for(int foot=0;foot<2;foot++){
                        var due=prior.Queued(foot,t);
                        var actual=pads.Tick(224+t,foot);
                        actual.Include((foot==0?left:right).Transmission(224+t));
                        if(due.Arrivals!=actual.Arrivals||due.RelayPulses!=actual.RelayPulses||!NearToe(due.Release,actual.Sum))
                            throw new Exception("Activity lost across frames");
                    }
                    checkedFrames++;
                }
                prior=account.IfEmissionsStop(now);
                if(frame!=80)return;
                var x=fixedCopy.AtLimit;var y=prior.AtLimit;
                double extra=SkinClosure(y,8,.001)-SkinClosure(x,8,.001);
                double release=y.Signals.ReleaseWeight-x.Signals.ReleaseWeight;
                long pulses=y.Signals.Relays-x.Signals.Relays;
                int t1=fixedCopy.Within(.05).SinceStopMs,t2=prior.Within(.05).SinceStopMs;
                int full1=Filled(fixedCopy),full2=Filled(prior);
                // Changing just one source must leave the other source
                // intact. Costs add, but the latest ending sets the time.
                var s=skinOnly.IfEmissionsStop(now);var j=jointsOnly.IfEmissionsStop(now);
                int ts=s.Within(.05).SinceStopMs,tj=j.Within(.05).SinceStopMs;
                double ds=SkinClosure(s.AtLimit,8,.001)-SkinClosure(x,8,.001);
                double dj=SkinClosure(j.AtLimit,8,.001)-SkinClosure(x,8,.001);
                if(!NearToe(ds+dj,extra)||Math.Max(ts,tj)!=Math.Max(t1,t2))
                    throw new Exception("Skin and joint contributions do not match separate histories");
                if(tj==t1&&ts<t1&&ts>t2&&dj>ds&&ds>0)jointCostDominates++;
                Console.WriteLine("    One source {0} · ms {1} {2} · extra input {3:F8} {4:F8}",
                    n+1,ts,tj,ds,dj);
                double skin=0,joint=0,skinStart=0,jointStart=0;
                for(int side=0;side<2;side++){
                    skinStart=Math.Max(skinStart,prior.Terminals(side,false,3).Value.PeakDeficit);
                    jointStart=Math.Max(jointStart,prior.Terminals(side,true,3).Value.PeakDeficit);
                    skin=Math.Max(skin,prior.Terminals(side,false,t2-1).Value.PeakDeficit);
                    joint=Math.Max(joint,prior.Terminals(side,true,t2-1).Value.PeakDeficit);
                }
                if(joint>.05)latestJoint++;
                if(skin>.05)latestSkin++;
                if((skinStart-jointStart)*(skin-joint)<0)changedGroup++;
                var r=fixedCopy.AfterLimit.At(3000);var q=prior.AfterLimit.At(3000);
                double heat=y.Body.StoredJ.Value+q.HeatJ.Value-x.Body.StoredJ.Value-r.HeatJ.Value;
                double water=y.Body.WaterChangeMg.Value+q.WaterMg-x.Body.WaterChangeMg.Value-r.WaterMg;
                if(x.Signals.Emissions!=y.Signals.Emissions||x.Signals.Arrivals!=y.Signals.Arrivals||
                    !NearToe(extra,(.001*release+.0005*pulses)/.75)||!NearToe(heat,.625*extra)||
                    !NearToe(water,-.0625*extra)||Math.Max(skin,joint)<=.05||t2>=t1||full2<=full1||extra<=0)
                    throw new Exception("Neural and metabolic recovery comparison");
                Console.WriteLine("    Active route {0} · ms {1} {2} · full {3} {4} · release {5:F6} relays {6} · energy {7:F8} heat {8:F8} water {9:F8}",
                    ++n,t1,t2,full1,full2,release,pulses,extra,heat,water);
            }
            internal void Report(){
                Console.WriteLine("    Above 5% one tick before recovery · joint {0} skin {1} · changed leader {2}",
                    latestJoint,latestSkin,changedGroup);
                Check(n==20&&checkedFrames==1400&&latestJoint==7&&latestSkin==15&&changedGroup==7,
                    "20 uçuşta aynı duyu atımlarıyla sinir uçları daha erken, enerji depoları daha geç toparlanıyor. Isı ve su hesabı kapanıyor");
                Check(jointCostDominates==20,
                    "Yalnız eklem hesabını değiştirmek ek enerjinin çoğunu açıklıyor ama tüm uçların toparlanma anı aynı kalıyor");
            }
        }
    }
}
