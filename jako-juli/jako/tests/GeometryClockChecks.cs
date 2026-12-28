using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void GeometryClockChecks(){
            string[] names={"yer","boyut","dış hat"};
            int[] order={0,1,1,0,1,0,0,1,0,1,1,0};
            for(int cue=0;cue<names.Length;cue++){
                foreach(string schedule in new[]{"middle","interleaved","matched","jitter","constant"}){
                    int correct=0;
                    bool timing=schedule=="middle"||schedule=="interleaved";
                    for(int phase=0;phase<12;phase++)foreach(bool invert in new[]{false,true}){
                        var forecasts=GeometryClockScan(cue,schedule,phase,invert);
                        for(int i=0;i<forecasts.Length;i++){
                            bool hit=(order[(i+phase)%order.Length]==1)^invert;
                            double? p=forecasts[i];
                            bool ok=timing?!p.HasValue:(hit?p>.9:p<.1);
                            if(ok)correct++;
                        }
                    }
                    Check(correct==576,"Örtü süresi ve "+names[cue]+" · "+schedule+" · 576 karşılaştırma");
                }
            }
            GeometryClockRecovery();
        }

        static void GeometryClockRecovery(){
            // The common site occurs twice as often. Both sites nevertheless
            // have the same proportions of short, medium and long covers.
            foreach(bool swapped in new[]{false,true}){
                var a=CoverItem(41,0,1,25);var b=CoverItem(41,0,1,76);
                int channel=ColourPrediction.Region(a.Attributes);
                var memory=new RevealPlace();memory.Grid(144,96,CameraEpoch);
                double clock=RevealPrediction.Clock(.65);
                var counts=new int[2];
                int correct=0;
                RevealPlace.Trial held=null;
                for(int i=0;i<192;i++){
                    if(i==96)counts=new int[2];
                    bool rare=i<96?i%2==1:i%3==1;
                    int visit=counts[rare?1:0]++;
                    double t=clock;
                    if(i<96)t+=(rare?-.015:-.045)+(visit%2==0?0:.06);
                    else t+=(visit%3-1)*.035;
                    var item=(rare^swapped)?b:a;
                    var trial=memory.Start(item,item,channel,CameraEpoch.AddSeconds(3*i));
                    var p=trial.Estimate(t);
                    if(i==93)held=trial; // The earlier of the two delays at this site.
                    if(i>=72&&i<96&&p.HasValue)throw new Exception("Süre dizisi yer kanıtına dönüştü");
                    if(i>=168&&(rare?p>.9:p<.1))correct++;
                    trial.Finish(t,i<96?!rare:rare,.5,null);
                }
                Check(correct==24&&!held.Estimate(clock-.015).HasValue,
                    "Yeni gözlemlerle 2:1 sıklıkta konum ayrımı öğreniliyor, eski tahmin korunuyor · "+swapped);
            }
        }
    }
}
