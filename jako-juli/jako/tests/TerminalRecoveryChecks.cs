using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static void TerminalRecoveryChecks(){
            // Independently integrate three membranes and keep all arrival
            // times. Each later arrival multiplies earlier deficits by .75.
            var rng=new Random(92017);
            var channel=new StretchChannel();
            var voltage=new double[3];var ready=new int[3];
            var events=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int t=1;t<=460;t++){
                double drive=t<=270?12*rng.NextDouble():0;
                channel.Advance(drive,t);
                for(int e=0;e<3;e++){
                    if(t>=ready[e]){
                        double input=drive*(.5*(1<<e));
                        voltage[e]=input+(voltage[e]-input)*Math.Exp(-.1);
                        if(voltage[e]>=1){
                            voltage[e]=0;ready[e]=t+5;
                            events[e].Add(t+3);
                        }
                    }
                    double expected=0,weight=.25;
                    for(int i=events[e].Count-1;i>=0;i--){
                        int arrival=events[e][i];
                        if(arrival>t)continue;
                        expected+=weight*Math.Exp((arrival-t)/80.0);
                        weight*=.75;
                    }
                    if(!NearToe(expected,channel.Deficit(e)))throw new Exception("Ending deficit");
                }
            }

            // Start the account late. Terminal state must retain older
            // impulses, including those outside the recorded 250 ms.
            var pads=new PadOnset();var levels=new double[24];
            var legs=new[]{new HockAfferents(),new HockAfferents()};
            var account=SkinAccount(pads,legs[0],legs[1],100,.001);
            HeatWaterBalance.SkinSeries.Continuation copy=null;
            var expectedSum=new double[4];
            for(int t=0;t<=753;t++){
                double now=t*.001;
                for(int i=0;i<24;i++)levels[i]=.5+.47*Math.Sin(t*.15+i*.3);
                pads.Observe(now,levels,0);
                for(int side=0;side<2;side++){
                    var leg=legs[side];
                    leg.Observe(now,1.3+.6*Math.Cos(t*.11+side));
                    if(t>=250){
                        int first=t==250?0:249;
                        for(int k=first;k<250;k++){
                            double factor=.25*Math.Exp((t-249+k-753)/80.0);
                            expectedSum[2*side]+=factor*pads.Tick(k,side).Sum;
                            expectedSum[2*side+1]+=factor*leg.Transmission(k).Sum;
                        }
                    }
                }
                if(t==750){
                    var old=account.Read(now);
                    copy=account.IfEmissionsStop(now);
                    if(copy==null||old!=account.Read(now))throw new Exception("Read modified the account");
                }
            }
            pads.Clear();legs[0].Clear();legs[1].Clear();
            for(int i=0;i<4;i++)foreach(int tick in new[]{3,48,4,125,900,48}){
                var g=copy.Terminals(i/2,i%2==1,tick).Value;
                if(g.Count!=(i%2==0?36:6)||g.PeakDeficit<g.MeanDeficit||expectedSum[i]<=0||
                    !NearToe(g.MeanDeficit*g.Count,expectedSum[i]*Math.Exp((3-tick)/80.0)))
                    throw new Exception("Earlier signals, pending arrivals or grouping lost");
            }
            foreach(double bad in new[]{-1.0,0,1.01,double.NaN,double.PositiveInfinity}){
                try{copy.Within(bad);throw new Exception("Invalid tolerance");}
                catch(ArgumentOutOfRangeException){}
            }
            try{copy.Terminals(0,false,2);throw new Exception("Arrivals still pending");}
            catch(ArgumentOutOfRangeException){}
            try{copy.Terminals(2,false,3);throw new Exception("Unknown foot");}
            catch(ArgumentOutOfRangeException){}
            Check(copy.Within(1).SinceStopMs==48&&copy.Within(.01).SinceStopMs>48,
                "Üç ayrı sinir ucunun açığı varış saatleriyle, dört grubun toplamı önceki pencereler dahil salımlarla uyuşuyor");
        }

        // At each chosen tolerance scan individual ticks independently,
        // starting after the last possible arriving pulse. Verify both
        // the time and the metabolic balance on that particular tick.
        sealed class TerminalStudy {
            readonly int[] first={int.MaxValue,int.MaxValue,int.MaxValue},last=new int[3];
            int flights,branches,loaded,hidden,skinLast,jointLast;
            double lowInput=double.PositiveInfinity,highInput,lowLoss=double.PositiveInfinity,highLoss;
            double lowCooling=double.PositiveInfinity,highCooling,maxHidden,maxMean;
            int earliest=int.MaxValue,latest;
            internal void Measure(HeatWaterBalance.SkinSeries.Continuation copy,bool flight){
                double skin=0,joint=0,average=0;
                for(int foot=0;foot<2;foot++){
                    var s=copy.Terminals(foot,false,3).Value;
                    var j=copy.Terminals(foot,true,3);
                    if(j.HasValue!=flight)throw new Exception("Missing joints represented as measured");
                    skin=Math.Max(skin,s.PeakDeficit);
                    average=Math.Max(average,s.MeanDeficit);
                    if(j.HasValue)joint=Math.Max(joint,j.Value.PeakDeficit);
                }
                double peak=Math.Max(skin,joint);
                int k=0;
                foreach(double epsilon in new[]{.1,.05,.01}){
                    var p=copy.Within(epsilon);
                    int t=48;
                    while(peak*Math.Exp((3-t)/80.0)>epsilon)t++;
                    if(t!=p.SinceStopMs||p.PeakDeficit>epsilon||
                        !NearToe(p.PeakDeficit,peak*Math.Exp((3-t)/80.0)))throw new Exception("Recovery point");
                    var check=new RecoverySum(copy.AtLimit);
                    for(int i=48;i<t;i++)check.Advance();
                    check.Verify(p.Exchange);
                    if(flight){
                        first[k]=Math.Min(first[k],t);
                        last[k]=Math.Max(last[k],t);
                    }
                    k++;
                }
                var at=copy.Within(.05).Exchange;
                double input=(at.LeftDebtJ+at.RightDebtJ)/.75;
                double lost=at.PendingMg+.1875*input,water=lost-.125*input,cooling=2*lost-.25*input;
                var end=copy.AfterLimit.At(2400);
                if(!NearToe(end.InputJ-at.InputJ,input)||!NearToe(at.WaterMg-end.WaterMg,water)||
                    !NearToe(at.HeatJ.Value-end.HeatJ.Value,cooling))throw new Exception("Remaining exchange");
                if(flight){
                    flights++;
                    if(skin>joint)skinLast++;
                    if(joint>skin)jointLast++;
                    lowInput=Math.Min(lowInput,input);highInput=Math.Max(highInput,input);
                    lowLoss=Math.Min(lowLoss,water);highLoss=Math.Max(highLoss,water);
                    lowCooling=Math.Min(lowCooling,cooling);highCooling=Math.Max(highCooling,cooling);
                    if(at.LeftDebtJ<=0||at.RightDebtJ<=0)throw new Exception("Unexpected full store");
                }else{
                    branches++;
                    var p=copy.AfterLimit.At(1);
                    if(p.LeftDebtJ!=0||p.RightDebtJ!=0)throw new Exception("Expected full stores");
                    double fraction=Math.Exp(-46.0/80);
                    if(peak>0)loaded++;
                    if(average*fraction<=.05&&peak*fraction>.05&&p.PendingMg>0)hidden++;
                    if(peak>0){
                        int t=copy.Within(.05).SinceStopMs;
                        earliest=Math.Min(earliest,t);latest=Math.Max(latest,t);
                    }
                    maxHidden=Math.Max(maxHidden,peak*fraction);
                    maxMean=Math.Max(maxMean,average*fraction);
                }
            }
            internal void Report(bool flight){
                if(flight){
                    Console.WriteLine("    Terminal time {0}-{1}, {2}-{3}, {4}-{5} · pad {6} joint {7}",
                        first[0],last[0],first[1],last[1],first[2],last[2],skinLast,jointLast);
                    Console.WriteLine("    Remaining input {0:F8}-{1:F8}, loss {2:F8}-{3:F8}, cooling {4:F8}-{5:F8}",
                        lowInput,highInput,lowLoss,highLoss,lowCooling,highCooling);
                    Check(flights==20&&skinLast==20&&jointLast==0&&first[0]==165&&last[0]==169&&
                        first[1]==221&&last[1]==224&&first[2]==350&&last[2]==353&&
                        Math.Abs(lowInput-1.06628668)<1e-8&&Math.Abs(highInput-1.46943712)<1e-8&&
                        lowLoss>.0814&&highLoss<.1067&&lowCooling>.1629&&highCooling<.2134,
                        "20 rotada sinaps açığı %5 düzeyine indiğinde iki ayağın enerji ihtiyacı ve sonraki ısı ve su kaybı sürüyor");
                }else{
                    Console.WriteLine("    Moving branch {0} active {1} hidden {2} peak {3:F8}",branches,loaded,hidden,maxHidden);
                    Check(branches==400&&loaded==380&&hidden==380&&maxMean<.0365&&maxHidden>.467&&
                        maxHidden<.468&&earliest==158&&latest==228,
                        "400 ayrı dal yaklaşımında enerji depoları dolunca 380 yerel açık ayak ortalamasında gizli kalıyor");
                }
            }
        }
    }
}
