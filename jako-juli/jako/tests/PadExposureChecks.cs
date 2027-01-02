using System;
using Window=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        // One replay with a separate direct calculation. For each change
        // in depth add the continuous step response to future sample times.
        // No tissue recurrence, interpolated pose or rounded age here.
        sealed class ExposureTrace {
            readonly int ticks;
            readonly PadOnset sensor=new PadOnset();
            readonly HeatWaterBalance.SkinSeries account;
            readonly double[][] drive=new double[24][];
            readonly double[] held=new double[24];
            readonly Window[][] traffic;
            int saved;
            double prior;
            internal HeatWaterBalance.FootBalance Bill;
            internal double Energy;

            internal ExposureTrace(int ticks,double[] start){
                this.ticks=ticks;
                Array.Copy(start,held,24);
                sensor.Observe(0,held,null);
                account=SkinAccount(sensor,capacity:8,scaled:.001);
                traffic=new[]{new Window[ticks],new Window[ticks]};
            }
            void Sample(double ms,int i,double level){
                if(held[i]==level)return;
                double change=level-held[i];
                held[i]=level;
                if(drive[i]==null)drive[i]=new double[ticks];
                for(int t=(int)ms+1;t<=ticks;t++){
                    double age=t-ms;
                    drive[i][t-1]+=15*change*(Math.Exp(-age/60)-Math.Exp(-age/12));
                }
            }
            internal void Observe(double ms,double[] input){
                if(ms<prior||ms-prior>125||ms>ticks)throw new Exception("Invalid exposure schedule");
                if(saved==0&&ms>250)Save(250);
                for(int i=0;i<24;i++)Sample(ms,i,input[i]);
                sensor.Observe(ms*.001,held,null);
                prior=ms;
            }
            void Save(int end){
                double at=end*.001;
                sensor.Observe(at,held,null);
                if(sensor.ElapsedMs!=end)throw new Exception("Wrong skin clock");
                Bill=account.Read(at);
                if(Bill==null||Bill!=account.Read(at))throw new Exception("Repeated or incomplete balance");
                for(int side=0;side<2;side++)for(int t=saved;t<end;t++)
                    traffic[side][t]=sensor.Tick(250-end+t,side);
                saved=end;
            }
            internal void Finish(){
                Save(ticks);
                for(int side=0;side<2;side++){
                    var reference=new Window[ticks];
                    for(int pad=side*12;pad<side*12+12;pad++){
                        if(drive[pad]==null)continue;
                        var source=new StretchChannel();
                        for(int t=0;t<ticks;t++){
                            long sent=source.Sent,got=source.Received,fired=source.Relayed;
                            reference[t].Sum+=source.Advance(drive[pad][t],t+1);
                            reference[t].Emitted+=(int)(source.Sent-sent);
                            reference[t].Arrivals+=(int)(source.Received-got);
                            reference[t].RelayPulses+=(int)(source.Relayed-fired);
                        }
                        var measured=sensor.Read(pad);
                        if(source.Sent!=measured.Sent||source.Received!=measured.Received||
                           source.Relayed!=measured.Relayed||source.Last!=measured.Last||
                           source.Conductance!=measured.Conductance)throw new Exception("Terminal timing");
                    }
                    for(int t=0;t<ticks;t++){
                        var a=reference[t];var b=traffic[side][t];
                        if(a.Emitted!=b.Emitted||a.Arrivals!=b.Arrivals||a.RelayPulses!=b.RelayPulses||a.Sum!=b.Sum)
                            throw new Exception("Skin clock disagrees with direct sum at "+t);
                    }
                }
                SameSkinAccount(Bill,HeatWaterBalance.TransitBill(traffic[0],SensoryFlux(),traffic[1],8));
                Energy=SkinClosure(Bill,8,.001);
            }
            internal bool SameEvents(ExposureTrace other,bool relay){
                for(int side=0;side<2;side++)for(int t=0;t<ticks;t++){
                    var a=traffic[side][t];var b=other.traffic[side][t];
                    if(relay?a.RelayPulses!=b.RelayPulses:a.Emitted!=b.Emitted)return false;
                }
                return true;
            }
        }

        // Earlier versions let the last reading before a clock edge
        // supply the entire millisecond. With no change in the opening
        // tick this equals moving each reading back to the preceding edge.
        sealed class ExposureTotals {
            int paths,sensors,relays,emissions,counts,cheaper,costlier,waterChanged,waterReversed;
            long oldCount,newCount,oldRelay,newRelay;
            double energy,absolute,heat,water;
            internal void Compare(ExposureTrace previous,ExposureTrace current){
                var a=previous.Bill;var b=current.Bill;
                double input=current.Energy-previous.Energy;
                double difference=b.Body.WaterChangeMg.Value-a.Body.WaterChangeMg.Value;
                paths++;
                if(!previous.SameEvents(current,false))sensors++;
                if(!previous.SameEvents(current,true))relays++;
                if(a.Signals.Emissions!=b.Signals.Emissions)emissions++;
                if(a.Signals.Relays!=b.Signals.Relays)counts++;
                if(!NearToe(input,0)){if(input>0)costlier++;else cheaper++;}
                if(!NearToe(difference,0)){
                    waterChanged++;
                    if(Math.Abs(.0625*input)>1e-10&&Math.Sign(difference)==Math.Sign(input))waterReversed++;
                }
                oldCount+=a.Signals.Emissions;newCount+=b.Signals.Emissions;
                oldRelay+=a.Signals.Relays;newRelay+=b.Signals.Relays;
                energy+=input;absolute+=Math.Abs(input);
                heat+=b.Body.StoredJ.Value-a.Body.StoredJ.Value;
                water+=difference;
            }
            internal void Report(string name,int total){
                Console.WriteLine("    Exposure {0} · emissions {1}/{2} changed ticks {3} count {4} · relay {5}/{6} changed ticks {7} count {8} · lower {9} higher {10} water {11} reversed {12}",
                    name,oldCount,newCount,sensors,emissions,oldRelay,newRelay,relays,counts,cheaper,costlier,waterChanged,waterReversed);
                Console.WriteLine("    Exposure mean {0} · energy {1:E7} absolute {2:E7} retained heat {3:E7} water {4:E7}",
                    name,energy/paths,absolute/paths,heat/paths,water/paths);
                Check(paths==total&&sensors>=emissions&&relays>=counts&&absolute+1e-10>=Math.Abs(energy),
                    name+" · deri tepkisi basamakların doğrudan toplamıyla, ısı ve su dengesi kesintisiz hesapla uyuşuyor");
            }
            // Cross-checked by summing depth changes, releases and decay
            // directly. Stored heat includes energy drawn but not yet refilled.
            internal void BranchReference(int gaps,int reversals){
                Check(oldCount==12691&&newCount==12674&&oldRelay==2289&&newRelay==2289&&
                    sensors==379&&emissions==75&&relays==340&&counts==28&&gaps==170&&reversals==34&&
                    cheaper==153&&costlier==133&&waterChanged==351&&waterReversed==144&&
                    NearToe(energy/paths,-.00016694514979)&&NearToe(absolute/paths,.00061400315801)&&
                    NearToe(heat/paths,-.00003587430196)&&NearToe(water/paths,.00004466728019),
                    "Toplam 2289 atım sabit kalsa da 340 izde atım dizisi, 34 çiftte enerji sırası değişiyor");
            }
            internal void LandingReference(int period){
                bool expected=period==1?oldRelay==323&&newRelay==327&&counts==3:
                    period==25?oldRelay==331&&newRelay==329&&counts==4:
                    period==100&&oldRelay==328&&newRelay==329&&counts==3;
                Check(expected&&relays==20,period+" ms örneklemede 20 inişin hepsinde atım dizisi değişiyor");
            }
        }

        static ExposureTrace ExposureBranch(int duration,double depth,bool slow,int stride,double delay){
            var input=new double[24];
            var trace=new ExposureTrace(250,input);
            // The common forecast precedes branch motion. Both versions
            // meet the pad at 100 ms. Vary only the reporting delay.
            for(int t=0;t<=100;t+=stride){
                input[0]=BranchDepth(Life.Unit(.5+(t-50.0)/duration),depth,slow);
                trace.Observe(50+t+delay,input);
            }
            trace.Finish();
            return trace;
        }
        static void ExposureBranches(int stride,double delay){
            var totals=new ExposureTotals();
            int gaps=0,reversals=0;
            for(int d=10;d<=100;d+=10)for(int k=1;k<=20;k++){
                double oldGap=0,newGap=0;
                foreach(bool slow in new[]{true,false}){
                    var a=ExposureBranch(d,k*.05,slow,stride,0);
                    var b=ExposureBranch(d,k*.05,slow,stride,delay);
                    totals.Compare(a,b);
                    oldGap=a.Energy-oldGap;newGap=b.Energy-newGap;
                }
                if(!NearToe(oldGap,newGap))gaps++;
                if(!NearToe(oldGap,0)&&!NearToe(newGap,0)&&Math.Sign(oldGap)!=Math.Sign(newGap))reversals++;
            }
            string name="Dal "+stride+" ms + "+delay;
            Console.WriteLine("    Exposure speed {0} · changed {1} reversed {2}",name,gaps,reversals);
            totals.Report(name,400);
            if(stride==1&&delay==.75)totals.BranchReference(gaps,reversals);
        }

        static int FirstExposure(double ms){
            var p=new PadOnset();var x=new double[24];
            p.Observe(0,x,null);
            x[0]=1;p.Observe(ms*.001,x,null);
            for(int t=11;t<=20;t++){
                p.Observe(t*.001,x,null);
                if(p.Read(0).Sent>0)return t;
            }
            return 0;
        }
        static ExposureTrace BriefExposures(bool split){
            var x=new double[24];var trace=new ExposureTrace(250,x);
            // Each pulse begins and ends between two consecutive ticks.
            for(int i=10;i<70;i++){
                x[0]=1;trace.Observe(i+.1,x);
                if(split){
                    trace.Observe(i+.4,x);
                    x[0]=0;trace.Observe(i+.5,x);
                    x[0]=1;trace.Observe(i+.5,x);
                }
                x[0]=0;trace.Observe(i+.9,x);
                if(split)trace.Observe(i+.95,x);
            }
            trace.Observe(150,x);trace.Finish();
            return trace;
        }
        static void ExposureContinuations(bool integrate=false){
            var random=new Random(27517);
            long residual=0,relayed=0;
            foreach(bool activity in new[]{true,false})for(int run=0;run<32;run++){
                var p=integrate?PadOnset.Integrated(activity):new PadOnset(activity);
                var left=new PadControl(activity,integrate);var right=new PadControl(activity,integrate);
                var blank=new double[24];var x=new double[24];var history=new double[24];
                for(int pad=0;pad<24;pad++){
                    x[pad]=random.NextDouble();history[pad]=random.NextDouble();
                }
                int end=42+random.Next(30);
                double phase=.05+.85*random.NextDouble();
                for(int t=0;t<=end;t++){
                    var absent=t>=19&&t<39?history:blank;
                    var actual=t<=41?absent:x;
                    left.Step(t,41,end,0,actual,absent);right.Step(t,41,end,12,actual,absent);
                    if(t==0||t==19||t==39)p.Observe(.001*t,actual,0);
                    if(t==41){
                        double start=.001*(41+phase);
                        foreach(var control in new[]{left,right}){
                            control.Observed.Observe(start,x,null);
                            control.Absent.Observe(start,blank,null);
                        }
                        p.Observe(start,x,3);p.Observe(start,blank,0);p.Observe(start,x,0);
                    }
                    // Only the paired observer gets these extra readings.
                    // Both tissue trajectories must still span the full time.
                    if(t>=41)p.Observe(.001*(t+.95),x,t==end?3:0);
                }
                var pair=p.Latest.Value;
                left.Verify(pair.Left,end-41);right.Verify(pair.Right,end-41);
                residual+=left.ClearRelays+right.ClearRelays;
                relayed+=left.Relays+right.Relays;
            }
            Check(residual>0&&relayed>0,(integrate?"Zaman boyunca hesaplanan akım":"Adım sonu akımı")+
                " · iki ayakta da önceki yükün izi kesintisiz karşılaştırmayla uyuşuyor");
        }
        static void ExposureChecks(){
            Check(FirstExposure(10)==14&&FirstExposure(10.99)==15,
                "10,99 ms anındaki temasa önceki 0,99 ms eklenmiyor");
            var a=BriefExposures(false);var b=BriefExposures(true);
            SameSkinAccount(a.Bill,b.Bill);
            Check(a.Energy>0&&a.Bill.Signals.Relays>0&&a.SameEvents(b,false)&&a.SameEvents(b,true),
                "Bir milisaniyeden kısa yükler kaybolmuyor, ek örnekler ve aynı anın düzeltmeleri atımları değiştirmiyor");
            var p=new PadOnset();var x=new double[24];
            p.Observe(0,x,null);x[0]=1;p.Observe(.0101,x,null);p.Observe(.0109,x,null);
            p.Observe(.14,x,null);p.Observe(.15,x,null);
            Check(p.ElapsedMs==10&&p.Read(0).Sent==0,"Ölçüm kesilince kesirli süre ve eski doku izi yeni aralığa taşınmıyor");
            ExposureContinuations();
            ExposureBranches(1,.25);
            ExposureBranches(1,.75);
            ExposureBranches(5,.75);
            ExposureBranches(25,.75);
        }
    }
}
