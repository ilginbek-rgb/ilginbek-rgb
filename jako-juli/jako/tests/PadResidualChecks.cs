using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Recreate both trains from time zero without using the observer's
        // copy. Identical total counts do not imply matching pad identities.
        sealed class PadControl {
            internal readonly PadOnset Observed,Absent;
            readonly long[] last=new long[24],other=new long[24];
            internal long Arrivals,Without,Relays,ClearRelays,Matches;
            internal int First,ClearFirst;
            internal PadControl(bool active,bool integrate=false){
                Observed=integrate?PadOnset.Integrated(active):new PadOnset(active);
                Absent=integrate?PadOnset.Integrated(active):new PadOnset(active);
            }
            internal void Step(int t,int onset,int limit,int first,double[] input,double[] prior){
                Observed.Observe(.001*t,input,null);
                Absent.Observe(.001*t,prior,null);
                if(t<onset||t>limit)return;
                for(int i=first;i<first+12;i++){
                    var a=Observed.Read(i);var b=Absent.Read(i);
                    if(t==onset){Arrivals-=a.Received;Without-=b.Received;}
                    if(t==limit){Arrivals+=a.Received;Without+=b.Received;}
                    if(t>onset){
                        bool x=a.Relayed>last[i],y=b.Relayed>other[i];
                        if(x){Relays++;if(First==0)First=t-onset;}
                        if(y){ClearRelays++;if(ClearFirst==0)ClearFirst=t-onset;}
                        if(x&&y)Matches++;
                    }
                    last[i]=a.Relayed;other[i]=b.Relayed;
                }
            }
            internal void Verify(PadOnset.Onset record,int ticks){
                if(record.Ticks!=ticks||record.Arrivals!=Arrivals||record.ClearArrivals!=Without||
                   record.Relays!=Relays||record.ClearRelays!=ClearRelays||record.Coincident!=Matches||
                   record.FirstRelay!=First||record.FirstClearRelay!=ClearFirst)
                    throw new Exception("Skin comparison disagrees with continuous replays");
            }
        }

        static void ResidualClockChecks(){
            var random=new Random(940372);
            int residual=0,cases=0;
            foreach(bool activity in new[]{false,true})for(int run=0;run<96;run++){
                var p=new PadOnset(activity);
                var a=new PadControl(activity);var b=new PadControl(activity);
                var x=new double[24];var blank=new double[24];var height=new double[24];
                for(int i=0;i<x.Length;i++)height[i]=random.NextDouble();
                int left=41+random.Next(10),right=41+random.Next(10);
                int l=left+1+random.Next(35),r=right+1+random.Next(35);
                for(int t=0;t<=100;t++){
                    bool update=t==0||t==19||t==39||t==left||t==right||t==l||t==r||t==100;
                    for(int i=0;i<24;i++){
                        blank[i]=t>=19&&t<39?height[23-i]:0;
                        x[i]=t>=(i<12?left:right)?height[i]:blank[i];
                    }
                    a.Step(t,left,l,0,x,blank);
                    b.Step(t,right,r,12,x,blank);
                    if(!update)continue;
                    // Revisions can provisionally close one interval,
                    // withdraw both contacts or report unknown pressure.
                    double now=.001*t;
                    p.Observe(now,x,3);p.Observe(now,blank,0);p.Observe(now,x,null);
                    int bearing=(t>=l?1:0)+(t>=r?2:0);
                    p.Observe(now,x,bearing);p.Observe(now,x,bearing);
                    if(p.Latest.HasValue!=(t>=Math.Max(l,r)))throw new Exception("Premature skin comparison");
                }
                var pair=p.Latest.Value;
                a.Verify(pair.Left,l-left);b.Verify(pair.Right,r-right);
                var line=CareReading.PadOnsetLine(p,.1);
                if(line.Contains("Sol ayakta yeni")!=(a.ClearRelays+a.Without>0)||
                   line.Contains("Sağ ayakta yeni")!=(b.ClearRelays+b.Without>0)||
                   line!=CareReading.PadOnsetLine(p,.1))throw new Exception("Residual readout");
                if(a.Matches+b.Matches>0)residual++;
                cases++;
            }
            Check(residual>0&&cases==192,
                "192 iki ayaklı ölçümde süre, eski uyarı ve aynı bölgeye denk gelen atımlar ayrı kayıtlardan doğrulandı");
            var pads=new PadOnset();var input=new double[24];
            pads.Observe(0,input,0);input[0]=input[12]=.4;
            pads.Observe(.0011,input,0);pads.Observe(.0012,input,3);
            if(!CareReading.PadOnsetLine(pads,.002).Contains("sinir adımı tamamlanmadı"))
                throw new Exception("Subtick interval reported as silence");
            pads.Clear();Array.Clear(input,0,24);
            pads.Observe(0,input,0);input[0]=.8;pads.Observe(.01,input,0);
            pads.Observe(.02,input,null);input[12]=.5;pads.Observe(.025,input,3);
            if(pads.Latest.HasValue)throw new Exception("Spanned unknown loading");
            Array.Clear(input,0,24);pads.Observe(.03,input,0);
            input[0]=input[12]=.7;pads.Observe(.04,input,0);pads.Observe(.2,input,3);
            Check(!pads.Latest.HasValue&&CareReading.PadOnsetLine(pads,.2)=="",
                "Tamamlanmayan sinir adımı sessizlik sayılmıyor, basınç boşluğu veya süre kesintisi önceki karşılaştırmayı bitiriyor");
        }

        // Stop new emissions in a copy. Let pending impulses arrive and
        // settle the two reserves and the remaining evaporative loss.
        static double ResidualInput(PadOnset pads,out long laterPulses){
            var account=SkinAccount(pads,scaled:.001);
            var start=account.Read(.25);
            var tail=account.IfEmissionsStop(.25);
            var quiet=tail.AtLimit;
            laterPulses=quiet.Signals.Relays-start.Signals.Relays;
            double input=SkinClosure(quiet,scaled:.001);
            var final=tail.AfterLimit.At(2000);
            if(!NearToe(quiet.Body.WaterChangeMg.Value+final.WaterMg,-.0625*input)||
               !NearToe(quiet.Body.StoredJ.Value+final.HeatJ.Value-.75*.298,.625*input)||
               account.Read(.25)!=start)throw new Exception("Skin copy changed balance or clock");
            return input;
        }

        // Change the preceding contact as well as the new approach.
        // Replay the same draw at both speeds and with both recovery laws.
        static void ResidualVariationChecks(){
            foreach(bool activity in new[]{false,true}){
                var rng=new Random(499527);
                int silent=0,same=0,shifted=0,more=0,less=0;
                for(int n=0;n<200;n++){
                    int gap=rng.Next(2,20),duration=rng.Next(8,50)*2,pre=rng.Next(7,29);
                    double height=.20+.75*rng.NextDouble(),depth=.085+.885*rng.NextDouble();
                    for(int speed=0;speed<2;speed++){
                        var pads=new PadOnset(activity);var input=new double[24];
                        const int tangent=233;
                        for(int t=120;t<=250;t++){
                            double u=Life.Unit(.5+(t-tangent)/(double)duration);
                            input[0]=t>=tangent-gap-pre&&t<tangent-gap?height:BranchDepth(u,depth,speed==0);
                            if(t==250)input[12]=.01;
                            pads.Observe(.001*t,input,t==250?3:0);
                        }
                        var a=pads.Latest.Value.Left;
                        if(a.Relays>a.ClearRelays)more++;
                        else if(a.Relays<a.ClearRelays)less++;
                        else if(a.Coincident!=a.Relays)shifted++;
                        else if(a.Relays==0)silent++;
                        else same++;
                    }
                }
                Console.WriteLine("    Changing prior touch {0} · silent {1} same {2} shifted {3} more {4} less {5}",
                    activity,silent,same,shifted,more,less);
                Check(silent+same+shifted+more+less==400&&shifted==9&&less==0&&
                    (activity?silent==179&&more==50:silent==182&&more==46),
                    (activity?"Etkinliğe bağlı":"Sabit")+" toparlanmada ilk temas değişince sayıların örttüğü zamanlama farkı değişiyor");
            }
        }

        static void ResidualBranchChecks(){
            foreach(bool activity in new[]{false,true}){
                int same=0,shifted=0,more=0,slowChanged=0,fastChanged=0,flips=0;
                double min=double.PositiveInfinity,max=double.NegativeInfinity;
                double leastHeat=min,mostHeat=max,leastWater=min,mostWater=max;
                int early=100,late=0;
                int sameLater=0;
                for(int duration=10;duration<=100;duration+=10)for(int scale=1;scale<=20;scale++){
                    bool firstChanged=false;
                    for(int speed=0;speed<2;speed++){
                        var pads=new PadOnset(activity);var control=new PadControl(activity);
                        var input=new double[24];var blank=new double[24];
                        const int tangent=233,onset=tangent+1,limit=onset+16;
                        for(int t=0;t<=limit;t++){
                            // A previous 16 ms contact ends 8 ms before the
                            // tangent. The same section then approaches at
                            // either speed. No contact command enters motion.
                            double u=Life.Unit(1+(t-tangent-duration/2)/(double)duration);
                            blank[0]=t>=tangent-24&&t<tangent-8?.65:0;
                            input[0]=t<=tangent?blank[0]:BranchDepth(u,.05*scale,speed==0);
                            // The other foot supplies a simultaneous load
                            // sample but no earlier contact or relay signal.
                            input[12]=blank[12]=t==limit?.01:0;
                            control.Step(t,onset,limit,0,input,blank);
                            pads.Observe(.001*t,input,t==limit?3:0);
                        }
                        var sample=pads.Latest.Value;
                        control.Verify(sample.Left,16);
                        if(control.ClearRelays!=(activity?1:0)||activity&&control.Relays!=1)
                            throw new Exception("Unexpected relay count for the fixed prior touch");
                        if(sample.Right.Ticks!=0||sample.Right.ClearRelays!=0)throw new Exception("Invented second interval");
                        var measured=SkinBill(pads,.25,scaled:.001);
                        SameSkinAccount(measured,SkinBill(control.Observed,.25,scaled:.001));
                        SkinClosure(measured,scaled:.001);
                        bool changed=control.Relays!=control.Matches||control.ClearRelays!=control.Matches;
                        if(speed==0){firstChanged=changed;if(changed)slowChanged++;}
                        else{if(changed)fastChanged++;if(changed!=firstChanged)flips++;}
                        if(!changed)same++;
                        else if(control.Relays==control.ClearRelays){
                            shifted++;
                            int lead=control.ClearFirst-control.First;
                            if(!CareReading.PadOnsetLine(pads,.25).Contains(lead+" ms daha erken"))
                                throw new Exception("Missed relay timing on the panel");
                            early=Math.Min(early,lead);late=Math.Max(late,lead);
                            var absent=SkinBill(control.Absent,.25,scaled:.001);
                            long observedLater,absentLater;
                            double difference=ResidualInput(pads,out observedLater)-ResidualInput(control.Absent,out absentLater);
                            min=Math.Min(min,difference);max=Math.Max(max,difference);
                            if(observedLater==absentLater)sameLater++;
                            double heat=measured.Body.StoredJ.Value-absent.Body.StoredJ.Value;
                            double water=measured.Body.WaterChangeMg.Value-absent.Body.WaterChangeMg.Value;
                            leastHeat=Math.Min(leastHeat,heat);mostHeat=Math.Max(mostHeat,heat);
                            leastWater=Math.Min(leastWater,water);mostWater=Math.Max(mostWater,water);
                        }else if(control.Relays>control.ClearRelays)more++;
                    }
                }
                Console.WriteLine("    Skin residual {0} · same {1} shifted {2} more {3} · slow {4} fast {5} split {6}",
                    activity,same,shifted,more,slowChanged,fastChanged,flips);
                if(shifted>0)Console.WriteLine("    Matched totals · lead {0} to {1} · input {2:F9} to {3:F9} same later {4} · heat {5:F9} to {6:F9} · water {7:F10} to {8:F10}",
                    early,late,min,max,sameLater,leastHeat,mostHeat,leastWater,mostWater);
                Check(same+shifted+more==400&&(activity?shifted==108&&more==0&&flips==46&&early==1&&late==4&&
                    slowChanged==31&&fastChanged==77&&sameLater==30&&leastHeat>0&&leastWater>0&&min>0:
                    shifted==0&&more==187&&flips==71&&slowChanged==58&&fastChanged==129),
                    (activity?"Etkinliğe bağlı":"Sabit")+" toparlanmada 400 temas bağımsız sinir izleriyle uyuşuyor. Karşılaştırma ısı ve su hesabını değiştirmiyor");
            }
        }
    }
}
