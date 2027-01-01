using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // One digit with three identical pads. Reconstruct the deficit
        // from the history of earlier releases. Integrate the decaying
        // activity contributed by each arrival over the same period.
        static double[] ReleaseSeries(List<int> times,bool active){
            var weights=new double[times.Count];
            for(int i=0;i<times.Count;i++){
                double deficit=0;
                for(int j=0;j<i;j++){
                    double area=0;
                    if(active)for(int k=0;k<i;k++){
                        int start=Math.Max(times[k],times[j]);
                        area+=40*(Math.Exp((times[k]-start)/40.0)-Math.Exp((times[k]-times[i])/40.0));
                    }
                    deficit+=.25*weights[j]*Math.Exp(-(times[i]-times[j]+.25*area)/80);
                }
                weights[i]=1-deficit;
            }
            return weights;
        }
        // Rebuild voltage from all releases, integrating their remaining
        // drive since the last refractory interval. The decay ratio is
        // exp(-1/10 + 1/12). No copied membrane or cutoff test is used.
        static int FutureRelays(List<int> times,double[] weights,int cut,ref int last,ref int late){
            int count=0,next=1;
            for(int t=1;t<=cut+96;t++){
                if(t<next)continue;
                double voltage=0;
                for(int j=0;j<times.Count&&times[j]<=t;j++){
                    int width=t-Math.Max(times[j],next)+1;
                    double series=(1-Math.Exp(-width/60.0))/(1-Math.Exp(-1.0/60));
                    voltage+=3*weights[j]*(1-Math.Exp(-.1))*Math.Exp(-(t-times[j])/12.0)*series;
                }
                if(voltage<1)continue;
                next=t+5;
                if(t<=cut)continue;
                count++;last=Math.Max(last,t-cut);
                if(t>cut+3)late++;
            }
            return count;
        }
        static HeatWaterBalance.QuietTransmission CheckQuietCopy(PlantarAfferents pads,FootTransmission path){
            var stream=TransmissionSeries(pads,path);
            double at=pads.ElapsedMs*.001;
            var first=stream.Read(at);var result=stream.IfEmissionsStop(at,2).Value;
            bool active=path==FootTransmission.ActivityRecovery;
            int last=0,end=0,late=0,arrivals=0,count=0,cut=(int)pads.ElapsedMs;
            double weight=0;
            for(int c=0;c<5;c++){
                var times=new List<int>();
                for(int t=1;t<=cut;t++){
                    int sent=pads.ReleaseTick(t,0,c).Emitted;
                    if(sent!=0&&sent!=3)throw new Exception("Asymmetric pads in reference input");
                    if(sent!=0)times.Add(t+3);
                }
                var weights=ReleaseSeries(times,active);
                for(int j=0;j<times.Count;j++)if(times[j]>cut){
                    last=Math.Max(last,times[j]-cut);arrivals+=3;weight+=3*weights[j];
                }
                count+=FutureRelays(times,weights,cut,ref end,ref late);
            }
            double charge=ReserveUnit*(2*arrivals+4*weight+12*count);
            var extra=result.Additional;
            if(extra.Emissions!=0||extra.Arrivals!=arrivals||extra.Relays!=count||
                !NearToe(extra.ReleaseWeight,weight)||result.AfterDelay!=late||
                result.LastArrivalMs!=last||result.LastRelayMs!=end||
                result.CheckedMs<Math.Max(3,end)||result.CheckedMs>48||!NearToe(result.DrawJ,charge))
                throw new Exception("Delayed signal mismatch");
            var remaining=result.Remaining;
            var baseCost=stream.Outstanding(at,2).Value;
            double expected=charge/.75;
            if(!NearToe(remaining.InputJ-baseCost.InputJ,expected)||
                !NearToe(remaining.HeatJ-baseCost.HeatJ,.625*expected)||
                !NearToe(remaining.WaterMg-baseCost.WaterMg,-.0625*expected)||
                !NearToe(remaining.ProducedMg-baseCost.ProducedMg,.125*expected)||
                !NearToe(remaining.EvaporatedMg-baseCost.EvaporatedMg,.1875*expected)||
                first!=stream.Read(at)||pads.ElapsedMs!=result.ThroughMs||
                !stream.IfEmissionsStop(at,2).Value.Equals(result))
                throw new Exception("Tail cost or state mismatch");
            return result;
        }

        static void QuietSupplyChecks(){
            var p=new PlantarAfferents(true);
            var load=new double[PlantarAfferents.Pads];SetDigitLoad(load,0,1,1);
            p.Observe(0,load);p.Observe(.005,load);
            var example=CheckQuietCopy(p,FootTransmission.ActivityRecovery);
            Console.WriteLine("    Empty queue · last {0} ms · {1} late · {2:R} units",example.LastRelayMs,
                example.AfterDelay,example.DrawJ/ReserveUnit);
            Check(example.Additional.Arrivals==0&&example.AfterDelay==2&&example.LastRelayMs==5&&
                example.DrawJ==24*ReserveUnit,"İletim kuyruğu boşken iki ara nöron atımı ve yeniden dolum maliyeti kalıyor");
            // Only later relay events carry a price. The reading at the
            // cut is affordable even when one foot cannot pay the next tick.
            foreach(int mode in new[]{0,1,2}){
                var supply=new HeatWaterBalance.SensoryReserve(mode==0?1:10,mode==1?0:100,1);
                var series=new HeatWaterBalance.FootSeries(p,SensoryFlux(),.5,4,.5,0,0,1,supply,1,true,
                    t=>{if(t>5)throw new Exception("Used a future flux");return SensoryFlux();},null,true,
                    FootTransmission.ActivityRecovery);
                var start=series.Read(.005);
                if(start==null||start.Body.UnreplenishedJ!=0||series.IfEmissionsStop(.005,2).HasValue!=(mode==2))
                    throw new Exception("Unaffordable or unrecoverable later cost");
            }
            int cases=0,unpaid=0;
            double highDebt=0;
            foreach(bool coupled in new[]{false,true})foreach(bool all in new[]{false,true})
            foreach(int cut in new[]{57,281})foreach(int delay in new[]{0,40})
            foreach(var path in new[]{FootTransmission.Raw,FootTransmission.FixedRecovery,FootTransmission.ActivityRecovery}){
                if(path!=FootTransmission.Raw&&(!all||delay!=40))continue;
                var pads=new PlantarAfferents(coupled);
                var stream=path==FootTransmission.Raw?BreathingFeet(pads,delay,all):TransmissionSeries(pads,path);
                var input=new double[PlantarAfferents.Pads];
                SetDigitLoad(input,0,0,.7);SetDigitLoad(input,1,1,.8);
                pads.Observe(0,input);
                if(stream.IfEmissionsStop(0,2).HasValue)throw new Exception("No tick");
                for(int i=90;i<cut;i+=90){pads.Observe(.001*i,input);stream.Read(.001*i);}
                double at=cut*.001;pads.Observe(at,input);
                var before=stream.Read(at);var forecast=stream.IfEmissionsStop(at,2).Value;
                var middle=stream.ProjectQuiet(at,2000);
                if(middle.Body.UnreplenishedJ>0)unpaid++;
                highDebt=Math.Max(highDebt,middle.Body.UnreplenishedJ);
                var after=stream.ProjectQuiet(at,6000);
                if(after.Signals.Relays-before.Signals.Relays!=forecast.Additional.Relays||
                    after.Signals.Arrivals-before.Signals.Arrivals!=forecast.Additional.Arrivals||
                    !NearToe(after.Body.UnreplenishedJ,0)||!NearToe(after.PendingBreathMg,0)||
                    !NearToe(middle.Body.MetabolicJ.Value-before.Body.MetabolicJ.Value-4+
                        middle.Body.UnreplenishedJ/.75,forecast.Remaining.InputJ)||
                    !NearToe(after.Body.MetabolicJ.Value-before.Body.MetabolicJ.Value-12,forecast.Remaining.InputJ)||
                    !NearToe(after.Body.StoredJ.Value-before.Body.StoredJ.Value-4.5,forecast.Remaining.HeatJ)||
                    !NearToe(after.Body.WaterChangeMg.Value-before.Body.WaterChangeMg.Value,forecast.Remaining.WaterMg)||
                    stream.IfEmissionsStop(at+.2,2).HasValue)throw new Exception("Settlement mismatch");
                pads.Clear();
                if(stream.IfEmissionsStop(at,2).HasValue)throw new Exception("Expired stream");
                cases++;
            }
            Check(cases==24&&unpaid==4&&NearToe(highDebt,.52504600014515923),
                "İki saniyede dört açık rezerv kalıyor, altı saniyede 24 enerji, ısı ve su hesabı adımlı çözümle eşleşiyor");
        }

        static void QuietTransmissionChecks(){
            QuietSupplyChecks();
            foreach(int cut in new[]{9,15,22}){
                var prior=EntryPrefix(cut,null,0,true);
                var x=CheckQuietCopy(prior,FootTransmission.FixedRecovery);
                var y=CheckQuietCopy(prior,FootTransmission.ActivityRecovery);
                if(x.AfterDelay!=y.AfterDelay||x.AfterDelay!=(cut==15?1:0))
                    throw new Exception("Isolated preload");
            }
            QuietEntryChecks(false);
            QuietEntryChecks(true);
        }
        static PlantarAfferents EntryPrefix(int cut,double[] entry,double e,bool prior){
            var pads=new PlantarAfferents(true);
            var input=new double[PlantarAfferents.Pads];var bin=new[]{input};
            var impact=new HeatWaterBalance.YieldingContact(entry==null?0:entry[1]*.001,-.15,1,e,.01025,.25,2);
            pads.Observe(0,input);
            for(int t=-48;t<cut;t++){
                double level=prior&&t>=-44&&t< -24?.83:0;
                if(entry!=null&&t>=0){
                    double begin=(t-entry[0])*.001;
                    level=impact.SampleLoad(begin,begin+.001)/40;
                }
                SetDigitLoad(input,0,0,level);
                if(!pads.ObserveBins(pads.Generation,t+48,1,bin))throw new Exception("Pressure gap");
            }
            return pads;
        }
        static void QuietEntryChecks(bool prior){
            int cases=0,fixedLate=0,activeLate=0,empty=0,changed=0,maxLast=0,checkedMs=0;
            double high=0;int more=0,fewer=0;
            foreach(int speed in new[]{160,220,280,340})foreach(double nominal in new[]{5.5,7.5})
            foreach(double e in new[]{.25,.55,.85})foreach(int cut in new[]{9,15,22}){
                int reference=0;
                foreach(int change in new[]{0,-450,450}){
                    var entry=SwitchedEntry(speed*nominal*.001,speed,0,change,.004);
                    if(entry[0]<0)throw new Exception("No contact");
                    var pads=EntryPrefix(cut,entry,e,prior);
                    var x=CheckQuietCopy(pads,FootTransmission.FixedRecovery);
                    var y=CheckQuietCopy(pads,FootTransmission.ActivityRecovery);
                    if(x.AfterDelay>0)fixedLate++;
                    if(y.AfterDelay>0)activeLate++;
                    if(y.Additional.Arrivals==0&&y.AfterDelay>0)empty++;
                    if(y.AfterDelay>x.AfterDelay)more++;
                    if(y.AfterDelay<x.AfterDelay)fewer++;
                    if(change==0)reference=y.AfterDelay;
                    else if(y.AfterDelay!=reference)changed++;
                    maxLast=Math.Max(maxLast,y.LastRelayMs);
                    checkedMs=Math.Max(checkedMs,y.CheckedMs);
                    high=Math.Max(high,y.AfterDelay*12*ReserveUnit/.75);
                    cases++;
                }
            }
            Console.WriteLine("    Quiet {0} · fixed {1} · active {2} · empty {3} · different {4} · changed {5} · last {6} · checked {7} · late input {8:R} · prior {9}",
                cases,fixedLate,activeLate,empty,more+fewer,changed,maxLast,checkedMs,high,prior);
            Console.WriteLine("    Active late counts higher {0} lower {1}",more,fewer);
            Check(cases==216&&changed==1&&fixedLate==(prior?32:104)&&activeLate==(prior?123:104)&&
                empty==(prior?10:15)&&more==(prior?122:0)&&fewer==0&&maxLast==(prior?13:12)&&
                checkedMs==(prior?17:21)&&NearToe(high,(prior?2:3)*12*ReserveUnit/.75),
                "Hareketli dalda kalan atımlar bağımsız kanal hesabıyla eşleşiyor · "+(prior?"ön yükle":"ön yük olmadan"));
        }
    }
}
