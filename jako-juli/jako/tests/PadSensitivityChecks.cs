using System;
using Window=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        static PadConduction SensitiveReceiver(bool quickSupply,int layout=0,double loss=.25){
            var rates=quickSupply?new PadSensitivity(20,80,loss):new PadSensitivity(80,20,loss);
            return new PadConduction(ConductionLayout[layout,0],ConductionLayout[layout,1],
                                     ConductionLayout[layout,2],rates,new RelayThreshold(.25,false));
        }

        // For two arrivals, the two factors commute at every gap. At the
        // third, the terminal has spent the release while the receiver has
        // lost sensitivity in proportion to the attenuated response.
        static double ThirdEffect(int a,int b,double supply,double receptor){
            double x=Math.Exp(-a/supply),y=Math.Exp(-a/receptor);
            double released=1-.25*x,received=released*(1-.25*y);
            return (1-.25*(x+released)*Math.Exp(-b/supply))*
                   (1-.25*(y+received)*Math.Exp(-b/receptor));
        }

        static void SensitivityClockChecks(){
            int bad=0;
            foreach(double x in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,
                                      0,-1,double.Epsilon,double.MaxValue}){
                try{new PadSensitivity(x,20);}catch(ArgumentOutOfRangeException){bad++;}
                try{new PadSensitivity(80,x);}catch(ArgumentOutOfRangeException){bad++;}
            }
            foreach(double x in new[]{double.NaN,-.001,1.001})
                try{new PadSensitivity(20,80,x);}catch(ArgumentOutOfRangeException){bad++;}
            int more=0,less=0,tie=0;
            for(int a=5;a<=100;a++)for(int b=5;b<=100;b++){
                var left=SensitiveReceiver(false);var right=SensitiveReceiver(true);
                for(int t=0;t<=a+b+3;t++){
                    int mask=t==0||t==a||t==a+b?1:0;
                    double f,g;
                    var l=left.Advance(mask,out f);var r=right.Advance(mask,out g);
                    if(t==3){
                        if(f!=1||g!=1||l.Sum!=1||r.Sum!=1)throw new Exception("Rested input");
                    }else if(t==a+3){
                        double slow=1-.25*Math.Exp(-a/80.0),fast=1-.25*Math.Exp(-a/20.0);
                        if(!NearToe(f,slow*fast)||!NearToe(g,f)||!NearToe(l.Sum,slow)||!NearToe(r.Sum,fast)||l.Sum>=r.Sum)
                            throw new Exception("Two pulses should agree only after reception");
                    }else if(t==a+b+3){
                        if(!NearToe(f,ThirdEffect(a,b,80,20))||!NearToe(g,ThirdEffect(a,b,20,80)))
                            throw new Exception("Third response after recovery");
                        if(NearToe(f,g))tie++;else if(f>g)more++;else less++;
                    }else if(f!=0||g!=0||l.Arrivals+r.Arrivals!=0)throw new Exception("Unscheduled arrival");
                    if(t<a+b+3&&l.RelayPulses!=r.RelayPulses)throw new Exception("Paired relay mismatch");
                }
            }
            Console.WriteLine("    Third response · slow supply larger {0} smaller {1} tied {2}",more,less,tie);
            Check(bad==17&&more==4445&&less==4771&&tie==0,
                "İlk iki yanıt eşitken üçüncü yanıt iki yönde ayrışabiliyor. 9.216 aralık çifti doğrudan hesapla uyuşuyor");

            // Recompute each terminal at its indexed arrivals, rather than
            // stepping its supply and receptor deficits every millisecond.
            var random=new Random(109732);
            for(int layout=0;layout<9;layout++)foreach(bool quick in new[]{true,false}){
                var channel=SensitiveReceiver(quick,layout);
                var cell=new PlantarAfferents.Cell();var threshold=new RelayThreshold(.25,false);
                var train=new int[1024];var last=new int[3];
                var pre=new double[3];var post=new double[3];
                double drive=0,mean=0;
                for(int t=0;t<train.Length;t++){
                    train[t]=t<950?random.Next(8):0;
                    int count=0;double amount=0,effect=0;
                    for(int e=0;e<3;e++){
                        int k=t-ConductionLayout[layout,e];
                        if(k<0||(train[k]&(1<<e))==0)continue;
                        double interval=t-last[e];
                        double release=1-pre[e]*Math.Exp(-interval/(quick?20:80));
                        double receptors=1-post[e]*Math.Exp(-interval/(quick?80:20));
                        pre[e]=1-.75*release;post[e]=1-receptors*(1-.25*release);
                        last[e]=t;
                        amount+=release;effect+=release*receptors;count++;
                    }
                    drive=drive*Math.Exp(-1.0/12)+effect;
                    bool fired=threshold.Step(ref cell,drive,ref mean);
                    double response;
                    var step=channel.Advance(train[t],out response);
                    if(step.Arrivals!=count||!NearToe(step.Sum,amount)||!NearToe(response,effect)||
                       response>step.Sum||response<0||step.RelayPulses!=(fired?1:0))
                        throw new Exception("Receptor state shared, missing or applied to release");
                }
            }
            Check(true,"Üç ayrı sinir ucunun salımı, karşı hücreye etkisi ve atım zamanları 18.432 adımda bağımsız hesapla uyuşuyor");

            // Removing the extra loss restores the original response with
            // the 80 ms supply time, even while arrivals are still pending.
            for(int j=0;j<9;j++){
                var legacy=ConductionReceiver(j,false,new RelayThreshold(.25,false));
                var single=SensitiveReceiver(false,j,0);
                for(int t=0;t<512;t++){
                    int mask=t<450?random.Next(8):0;
                    double response;
                    var a=legacy.Advance(mask);var b=single.Advance(mask,out response);
                    if(a.Arrivals!=b.Arrivals||a.Sum!=b.Sum||a.Sum!=response||a.RelayPulses!=b.RelayPulses)
                        throw new Exception("Zero receptor loss changed original relay");
                }
            }
            // A second response need not match if the two losses differ.
            foreach(double loss in new[]{.125,.375})for(int gap=5;gap<=100;gap++){
                var a=SensitiveReceiver(false,0,loss);var b=SensitiveReceiver(true,0,loss);
                double f=0,g=0;
                for(int t=0;t<=gap+3;t++){
                    int mask=t==0||t==gap?1:0;
                    a.Advance(mask,out f);b.Advance(mask,out g);
                }
                double expected=(loss-.25)*(Math.Exp(-gap/80.0)-Math.Exp(-gap/20.0));
                if(!NearToe(f-g,expected)||Math.Sign(f-g)!=Math.Sign(loss-.25))
                    throw new Exception("Unequal fractions should distinguish the pair");
            }
            Check(true,"Duyarlılık kaybı yokken eski yanıt korunuyor. İki kayıp oranı farklı olduğunda ikinci yanıt ayrışıyor");
        }

        sealed class SensitivityTrial {
            readonly int cut;
            readonly Window[][] slow,fast;
            internal int ChangedPads,ChangedTiming;
            internal bool DifferentResponse;
            internal double SlowEffect,FastEffect;
            internal SensitivityTrial(int ticks){
                cut=ticks;
                int n=ticks+PadConduction.QuietMs;
                slow=new[]{new Window[n],new Window[n]};
                fast=new[]{new Window[n],new Window[n]};
            }
            // Each pair starts rested. Both copies see the exact same
            // emissions. Keep the two feet separate through replenishment.
            internal void Pad(int side,double initial,Func<int,double> depth,int layout,double loss=.25){
                var source=new StretchChannel(false,new RelayThreshold(.25,false));
                var a=SensitiveReceiver(false,layout,loss);var b=SensitiveReceiver(true,layout,loss);
                double tissue=initial,baseline=initial;
                int difference=0;
                bool shifted=false;
                for(int t=0;t<slow[side].Length;t++){
                    int mask=0;
                    if(t<cut){
                        PlantarAfferents.Deform(depth(t),ref tissue,ref baseline,true);
                        source.Advance(12*(tissue-baseline),t+1,out mask);
                    }
                    double f,g;
                    var m=a.Advance(mask,out f);var n=b.Advance(mask,out g);
                    if(m.Emitted!=n.Emitted||m.Arrivals!=n.Arrivals)throw new Exception("Different traffic");
                    if(!NearToe(f,g))DifferentResponse=true;
                    SlowEffect+=f;FastEffect+=g;
                    slow[side][t].Include(m);fast[side][t].Include(n);
                    if(m.RelayPulses!=n.RelayPulses)shifted=true;
                    difference+=m.RelayPulses-n.RelayPulses;
                }
                if(difference!=0)ChangedPads++;else if(shifted)ChangedTiming++;
            }
            internal HeatWaterBalance.FootBalance Bill(bool quickSupply,bool fixedPrice){
                var w=quickSupply?fast:slow;
                var bill=HeatWaterBalance.TransitBill(w[0],SensoryFlux(),w[1],8,fixedPrice?0:.001);
                if(bill==null||bill.Signals.Arrivals!=bill.Signals.Emissions)throw new Exception("Incomplete sensory balance");
                // Sum each refill's contribution up to the observation
                // boundary, independently of the respiratory recurrence.
                double paid=0,evaporated=0,debt=0;
                foreach(var foot in w){
                    double due=0;
                    for(int t=0;t<foot.Length;t++){
                        var tick=foot[t];
                        double input=Math.Min(.001,due/.75);
                        paid+=input;
                        evaporated+=input*.1875*(1-Math.Exp((t-foot.Length)/40.0));
                        due-=.75*input;
                        due+=.001*(tick.Emitted+tick.Arrivals+(fixedPrice?tick.Arrivals:tick.Sum)+.5*tick.RelayPulses);
                    }
                    debt+=due;
                }
                if(!NearToe(debt,bill.Body.UnreplenishedJ)||
                   !NearToe(.125*paid-evaporated,bill.Body.WaterChangeMg.Value)||
                   !NearToe(.75*bill.Body.Seconds+paid+debt-2*evaporated,bill.Body.StoredJ.Value))
                    throw new Exception("Thermal or water mismatch before recovery");
                return bill;
            }
        }

        sealed class SensitivitySummary {
            int runs,less,more,timing,pads,shifted,extra,releaseOnly,masked,reverse,open;
            long relaysA,relaysB;
            double release,response,price,flat,heat,water;
            internal double Add(SensitivityTrial comparison){
                var a=comparison.Bill(false,false);var b=comparison.Bill(true,false);
                long delta=a.Signals.Relays-b.Signals.Relays;
                double amount=a.Signals.ReleaseWeight-b.Signals.ReleaseWeight;
                double impact=comparison.SlowEffect-comparison.FastEffect;
                double input=SkinClosure(a,8,.001)-SkinClosure(b,8,.001);
                double fixedCost=SkinClosure(comparison.Bill(false,true),8)-SkinClosure(comparison.Bill(true,true),8);
                if(a.Signals.Arrivals!=b.Signals.Arrivals||!NearToe(.75*fixedCost,delta*.0005)||
                   !NearToe(.75*(input-fixedCost),amount*.001))
                    throw new Exception("Receptor attenuation billed as reduced transmitter release");
                runs++;
                relaysA+=a.Signals.Relays;relaysB+=b.Signals.Relays;
                if(delta>0)more++;else if(delta<0)less++;
                else if(comparison.ChangedPads>0||comparison.ChangedTiming>0)timing++;
                if(delta==0&&!NearToe(amount,0))releaseOnly++;
                if(!comparison.DifferentResponse&&!NearToe(amount,0))masked++;
                if(input< -1e-10)extra++;
                pads+=comparison.ChangedPads;shifted+=comparison.ChangedTiming;
                price+=input;flat+=fixedCost;release+=amount;response+=impact;
                heat+=a.Body.StoredJ.Value-b.Body.StoredJ.Value;
                double early=a.Body.WaterChangeMg.Value-b.Body.WaterChangeMg.Value;
                water+=early;
                if(Math.Abs(early)>1e-10&&Math.Abs(.0625*input)>1e-10&&Math.Sign(early)==Math.Sign(input))reverse++;
                if(a.Body.UnreplenishedJ>1e-10||b.Body.UnreplenishedJ>1e-10)open++;
                return input;
            }
            internal void Reference(int slowCount,int fastCount,int changedTime,int hidden,int equalCount,int flips,double energy){
                if(relaysA!=slowCount||relaysB!=fastCount||timing!=changedTime||masked!=hidden||open!=0||
                   releaseOnly!=equalCount||reverse!=flips||!NearToe(price/runs,energy))
                    throw new Exception("Direct branch convolution or price changed");
            }
            internal void LandingReference(int stride,SensitivitySummary prior,SensitivitySummary held){
                bool expected=stride==1?relaysA==101&&relaysB==105&&releaseOnly==16&&reverse==12:
                    stride==25?relaysA==97&&relaysB==100&&releaseOnly==17&&reverse==17:
                    stride==100&&relaysA==0&&relaysB==0&&releaseOnly==2&&reverse==0;
                if(!expected||more!=0||open!=(stride==100?0:12))
                    throw new Exception("Two-foot sensitivity replay changed");
                if(stride==1){
                    if(prior.relaysA!=101||prior.relaysB!=105||held.relaysA!=101||held.relaysB!=105)
                        throw new Exception("Fine landing boundary");
                }else if(stride==25){
                    if(prior.relaysA!=100||prior.relaysB!=103||held.relaysA!=100||held.relaysB!=107)
                        throw new Exception("Intermediate landing boundary");
                }else if(prior.relaysA!=0||prior.relaysB!=0||held.relaysA!=203||held.relaysB!=203||
                         held.releaseOnly!=20||held.timing!=12)
                    throw new Exception("Coarse landing boundary");
            }
            internal void Report(string name,int expected){
                Console.WriteLine("    Receptors {0} · runs {1} slow {2} fast {3} fewer {4} more {5} equal but shifted {6} equal but cost {7} equal effect but cost {8} fast costs more {9} · sites count {10} time {11}",
                    name,runs,relaysA,relaysB,less,more,timing,releaseOnly,masked,extra,pads,shifted);
                Console.WriteLine("    Recovery {0} · mean slow minus fast · release {1:F8} effect {2:F8} flat {3:E7} scaled {4:E7} heat {5:E7} water {6:E7}",
                    name,release/runs,response/runs,flat/runs,price/runs,heat/runs,water/runs);
                Console.WriteLine("    Recovery {0} · water reverses {1} still refilling {2} · settled heat {3:E7} water {4:E7}",
                    name,reverse,open,.625*price/runs,-.0625*price/runs);
                Check(runs==expected&&NearToe(.75*price,.001*release+.0005*(relaysA-relaysB))&&
                      NearToe(.75*flat,.0005*(relaysA-relaysB)),
                      name+" · aynı iletimle iki toparlanma süresinin yeri değiştiğinde enerji, ısı ve su hesabı kapanıyor");
            }
        }

        static void SensitivityBranches(int layout,bool novel,double loss=.25){
            var stats=new SensitivitySummary();
            int changed=0;
            for(int d=0;d<10;d++)for(int k=0;k<20;k++){
                double depth=(novel?.025:.05)+.05*k;
                int duration=(novel?9:10)+10*d;
                double previous=0;
                foreach(bool slow in new[]{true,false}){
                    var trial=new SensitivityTrial(50);
                    trial.Pad(0,0,t=>BranchDepth(Life.Unit(.5+t/(double)duration),depth,slow),layout,loss);
                    double difference=stats.Add(trial);
                    if(!slow&&!NearToe(previous,difference))changed++;
                    previous=difference;
                }
            }
            Console.WriteLine("    Receptor speed · layout {0} new {1} changed energy gap {2}",layout,novel,changed);
            stats.Report("Dal "+layout+(novel?" ek":"")+" "+loss,400);
            // Independently computed with the tissue step response,
            // direct sums of decaying arrival weights and indexed resets.
            if(changed!=(novel?145:loss==.125?156:loss==.375?158:157))throw new Exception("Entry speed comparison");
            if(novel)stats.Reference(867,883,57,10,343,262,-.001928646375);
            else if(layout!=0)stats.Reference(924,946,52,20,353,288,-.002008077492);
            else if(loss==.125)stats.Reference(999,1117,202,0,257,276,-.002168077492);
            else if(loss==.375)stats.Reference(805,723,218,0,293,279,-.001834744159);
            else stats.Reference(910,924,55,20,361,273,-.001994744159);
        }

        static void SensitivityChecks(){
            SensitivityClockChecks();
            SensitivityBranches(0,false);
            SensitivityBranches(0,true);
            SensitivityBranches(3,false);
            SensitivityBranches(0,false,.125);
            SensitivityBranches(0,false,.375);
        }
    }
}
