using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // One digit at a time carries pressure. The foot's tonic pulse count
        // per millisecond must recover all five coordinates summed over its toes.
        static void ProfileClock(){
            var g=new ForecastGrip();
            var rng=new Random(73109);
            int events=0;
            for(int n=0;n<40;n++){
                int moving=n%8;
                if(n%8==0)g.Units.Clear();
                for(int t=0;t<=250;t++){
                    if(t==0&&n%8!=0)continue;
                    if(t==0||t==1||t%24==4){
                        Array.Clear(g.Pads,0,24);
                        double z=.18+.79*rng.NextDouble();
                        for(int k=0;k<3;k++)g.Pads[3*moving+k]=z;
                    }
                    g.Units.Observe(10+(250*n+t)*.001,g.Pads,g.Memory.Input);
                }
                int end=250*(n%8+1);
                var x=g.Memory.Input;
                if(x.Tick!=end)throw new Exception("Missing tonic observation");
                // The old toe can fire after its load vanishes. Pool toe
                // profiles by foot for this independent clock comparison.
                for(int foot=0;foot<2;foot++){
                    var wanted=new int[5];
                    for(int t=1;t<=250;t++){
                        int spikes=g.Units.RawFoot(end-250+t,foot,0).RelayPulses;
                        events+=spikes;
                        for(int j=0;j<5;j++)
                            wanted[j]+=spikes*Math.Max(0,500-Math.Abs(500*j-(8*t-4)));
                    }
                    for(int j=0;j<5;j++){
                        int actual=0;
                        for(int i=4*foot;i<4*foot+4;i++)actual+=x.Profile[5*i+j];
                        if(actual!=wanted[j])throw new Exception("Tonic pulse assigned to the wrong time");
                    }
                }
            }
            Check(events>0,"40 zaman aralığında iki ayaktaki sürekli basınç atımları bağımsız milisaniye hesabıyla uyuşuyor");
        }

        // Fit each filter from complete past rows with QR. Reconstruct
        // both trust weights separately from saved forecast differences.
        static void ProfileRebuild(){
            var reader=new GripPulseProfile();var rng=new Random(73173);
            var full=new List<double[][]>();var tied=new List<double[][]>();
            var xx=new double[2];var xy=new double[2];double worst=0;
            int clipped=0;
            for(int n=0;n<80;n++){
                var baseline=HistoryShares(rng);var target=HistoryShares(rng);
                var input=new int[40];
                bool common=n%9==1;
                for(int i=0;i<8;i++){
                    if(common){GripPulseProfile.Add(input,i,16);continue;}
                    if(n%7==3){GripPulseProfile.Add(input,i,20*i+1);continue;}
                    for(int t=0;t<250;t+=9)
                        if(rng.Next(4)==0)GripPulseProfile.Add(input,i,t);
                }
                reader.Issue(input,baseline);
                var trial=reader.Score(HistoryPads(target));
                if(trial.Prior!=full.Count||trial.Distinct==common)
                    throw new Exception("Invalid informative window count");
                var rows=new double[8][];var flat=new double[8][];
                for(int i=0;i<8;i++){
                    rows[i]=new double[6];
                    for(int j=0;j<5;j++){
                        double avg=Enumerable.Range(0,8).Average(k=>input[k*5+j]);
                        rows[i][j]=(input[i*5+j]-avg)/500;
                    }
                    flat[i]=new[]{rows[i].Sum()/Math.Sqrt(5),target[i]-baseline[i]};
                    rows[i][5]=flat[i][1];
                }
                bool equalCounts=flat.All(row=>Math.Abs(row[0])<1e-12);
                if(trial.CountDistinct==equalCounts)throw new Exception("Leaked timing into count comparison");
                for(int which=0;which<2;which++){
                    var vectors=which==0?rows:flat;
                    var fit=ToeTimeQr(which==0?full:tied,which==0?5:1,.5);
                    double w=common?0:Math.Max(0,Math.Min(1,xy[which]/(.0001+xx[which])));
                    var raw=new double[8];
                    for(int i=0;i<8;i++){
                        raw[i]=baseline[i]+fit.Select((v,k)=>v*vectors[i][k]).Sum();
                        if(raw[i]<0){raw[i]=0;clipped++;}
                    }
                    double mass=raw.Sum(),error=0,foot=0,unscaled=0,a=0,b=0;
                    for(int i=0;i<8;i++){
                        double predicted=raw[i]/mass,change=predicted-baseline[i];
                        double final=baseline[i]+w*change;
                        if(i<4)foot+=final;
                        error+=.5*Math.Abs(final-target[i]);
                        unscaled+=.5*Math.Abs(predicted-target[i]);
                        a+=change*change;b+=change*(target[i]-baseline[i]);
                    }
                    worst=Math.Max(worst,Math.Abs(error-(which==0?trial.Error:trial.CountError)));
                    if(which==0){
                        worst=Math.Max(worst,Math.Abs(foot-trial.FirstFoot));
                        worst=Math.Max(worst,Math.Abs(unscaled-trial.FilterError));
                        worst=Math.Max(worst,Math.Abs(w-trial.Weight));
                    }
                    if(!common&&a>1e-12){xx[which]=.95*xx[which]+a;xy[which]=.95*xy[which]+b;}
                }
                if(!common)full.Add(rows);
                if(!equalCounts)tied.Add(flat);
            }
            Console.WriteLine("    Profile QR worst {0:E6} clipped {1}",worst,clipped);
            Check(worst<1e-10&&clipped>0,"80 tahminde zaman ve sayı hesabı, kırpma ve öğrenilen ağırlıklar bağımsız QR hesabıyla uyuşuyor");
        }

        // Same count, mean, second moment and number in each half.
        // Train across feet. Rotate the grouping at the first transfer.
        static void ProfileOrder(){
            var a=new[]{20,110,170,200};var b=new[]{50,80,140,230};
            if(a.Sum()!=b.Sum()||a.Sum(t=>t*t)!=b.Sum(t=>t*t)||
                a.Count(t=>t<=125)!=b.Count(t=>t<=125))throw new Exception("Mismatched pulse controls");
            var model=new GripPulseProfile();
            var baseline=Enumerable.Repeat(.125,8).ToArray();
            for(int n=0;n<35;n++){
                bool novel=n>=32;
                var profile=new int[40];var target=new double[8];
                for(int i=0;i<8;i++){
                    bool first=(novel?i%4<2:i<4)^(n%2==1);
                    foreach(int t in first?a:b)GripPulseProfile.Add(profile,i,t-1);
                    if(profile.Skip(5*i).Take(5).Sum()!=2000)throw new Exception("Lost a pulse");
                    target[i]=.125+((first^(n==33))?.025:-.025);
                }
                if(n==34)model.Clear();
                model.Issue(profile,baseline);
                Array.Clear(profile,0,profile.Length);
                var trial=model.Score(HistoryPads(target));
                if(trial.CountDistinct||!NearToe(trial.CountError,.1)||!NearToe(trial.FirstFoot,.5)&&novel)
                    throw new Exception("The count revealed the order");
                if(n>=32)Console.WriteLine("    Profile transfer {0} baseline {1:F6} error {2:F9} weight {3:F6}",
                    n,trial.CountError,trial.Error,trial.Weight);
                if(n==32&&trial.Error>=.05||n==33&&trial.Error<=.1||n==34&&(!NearToe(.1,trial.Error)||trial.Prior!=0))
                    throw new Exception("Unexpected transfer or reset");
            }
            Check(true,"Atım sayısı ve ilk iki zaman momenti eşitken öğrenilen ilişki yeni parmaklara taşınıyor. Tersine dönünce hata artıyor");
        }

        static void ProfileChecks(){
            ProfileClock();ProfileRebuild();ProfileOrder();
        }
    }
}
