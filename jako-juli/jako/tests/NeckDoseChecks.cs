using System;
using System.Windows;
using System.Windows.Media.Media3D;
using Window=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent integration in milliseconds. Use a fine grid to
        // check both signs even when the neck changes direction during
        // release between consecutive millisecond boundaries.
        struct NeckGrid {
            internal double Input,Reference,Plus,Minus;
            NeckGrid Rates(bool held){
                double d=Input-Reference;
                return new NeckGrid{Input=held?0:-Input/50,Reference=d/60,
                    Plus=(Math.Max(0,d)-Plus)/10,Minus=(Math.Max(0,-d)-Minus)/10};
            }
            NeckGrid Add(NeckGrid k,double dt){
                return new NeckGrid{Input=Input+k.Input*dt,Reference=Reference+k.Reference*dt,
                    Plus=Plus+k.Plus*dt,Minus=Minus+k.Minus*dt};
            }
            internal void Advance(bool held,double dt){
                var a=Rates(held);var b=Add(a,dt/2).Rates(held);
                var c=Add(b,dt/2).Rates(held);var d=Add(c,dt).Rates(held);
                this=Add(a,dt/6).Add(b,dt/3).Add(c,dt/3).Add(d,dt/6);
            }
        }

        static void NeckZeroChecks(){
            int count=0;
            foreach(double x in new[]{-.05,.05})for(int j=1;j<32;j++){
                // Choose an initial reference that makes the relaxing
                // input cross it j/32 of the way through this millisecond.
                double start=x*(6*Math.Exp(-j/(32.0*300))-5);
                var grid=new NeckGrid{Input=x,Reference=start};
                for(int k=0;k<1024;k++)grid.Advance(false,1.0/1024);
                double up=0,down=0;
                double final=new NeckAfferents.Slice(.001).Integrate(x,start,false,ref down,ref up);
                if(!(up>0&&down>0&&Math.Abs(final-grid.Reference)<1e-13&&
                    Math.Abs(up-grid.Plus)<1e-14&&Math.Abs(down-grid.Minus)<1e-14))
                    throw new Exception("Sign change in neck relaxation");
                count++;
            }
            Check(count==62,"Gevşeyen boyun bir milisaniye içinde referansını geçince her iki yöndeki katkı korunuyor");
        }

        static void NeckDoseClock(){
            var eye=new Vector3D(0,0,-10);
            var sense=new NeckAfferents();var duplicate=new NeckAfferents();
            var channels=new StretchChannel[4];
            var expected=new Window[500];
            var grid=new NeckGrid[2];
            int reversals=0;
            double scale=64/(1-Math.Exp(-.1));
            sense.Observe(0,"test",eye,new Vector(),false);
            duplicate.Observe(0,"test",eye,new Vector(),false);
            bool held=false;
            for(int t=0;t<500;t++){
                for(int part=0;part<8;part++){
                    int tick=8*t+part;
                    if(tick==82||tick==411||tick==1197||tick==1201||tick==1205||tick==1626||tick==2173||tick==2347){
                        held=tick!=411&&tick!=1205&&tick!=2347;
                        if(held){
                            grid[0].Input=tick==1201||tick==1626?-.041:.057;
                            grid[1].Input=tick==1197||tick==2173 ? .068 : -.053;
                        }
                        double at=tick*.000125;
                        var offset=new Vector(grid[0].Input,grid[1].Input);
                        sense.Observe(at,"test",eye,offset,held);
                        duplicate.Observe(at,"test",eye,-offset,!held);
                        duplicate.Observe(at,"test",eye,offset,held);
                    }
                    for(int i=0;i<2;i++){
                        double old=grid[i].Input-grid[i].Reference;
                        for(int k=0;k<64;k++)grid[i].Advance(held,1.0/512);
                        if(old*(grid[i].Input-grid[i].Reference)<0)reversals++;
                    }
                }
                for(int i=0;i<4;i++){
                    var old=channels[i];var r=grid[i/2];
                    expected[t].Sum+=channels[i].Advance(scale*(i%2==0?r.Minus:r.Plus),t+1);
                    expected[t].Emitted+=(int)(channels[i].Sent-old.Sent);
                    expected[t].Arrivals+=(int)(channels[i].Received-old.Received);
                    expected[t].RelayPulses+=(int)(channels[i].Relayed-old.Relayed);
                }
                for(int i=0;i<2;i++)grid[i].Plus=grid[i].Minus=0;
                // Between changes one observer sees every millisecond,
                // the other receives readings up to 100 ms apart.
                double now=(t+1)*.001;
                var point=new Vector(grid[0].Input,grid[1].Input);
                duplicate.Observe(now,"test",eye,point,held);
                if((t+1)%100==0||(t+1)%250==0)sense.Observe(now,"test",eye,point,held);
                if(t<249)continue;
                if((t+1)%250==0){
                    var w=new Window();
                    for(int i=0;i<250;i++){
                        var row=expected[t-249+i];
                        if(!sense.Tick(i).Equals(row)||!duplicate.Tick(i).Equals(row))
                            throw new Exception("Neck traffic or release mismatch");
                        w.Include(row);
                    }
                    if(!sense.Recent(now).Value.Equals(w)||sense.Recent(now+.00001).HasValue||
                        !CareReading.NeckLine(sense,now).Contains("Son 250 ms")||
                        CareReading.NeckLine(sense,now+.00001)!="")
                        throw new Exception("Neck observation clock");
                    for(int i=0;i<4;i++)SameJointSignal(channels[i],sense.Read(i));
                }
                if(duplicate.ElapsedMs!=t+1||!NearToe(duplicate.Reference.X,grid[0].Reference)||
                    !NearToe(duplicate.Reference.Y,grid[1].Reference))throw new Exception("Neck drift");
            }
            sense.Observe(.68,"test",eye,new Vector(),false);
            Check(reversals>=2&&!sense.Recent(.68).HasValue&&sense.ElapsedMs==0,
                "Gevşerken yön değişimi, dört boyun kanalı ve salım miktarları bağımsız sayısal çözümle uyuşuyor");
        }

        static void BriefNeckDose(){
            var eye=new Vector3D(0,0,-10);
            var sense=new NeckAfferents();var zero=new Vector();var x=new Vector(.05,0);
            sense.Observe(0,"turn",eye,zero,false);
            sense.Observe(.05099,"turn",eye,x,true);
            sense.Observe(.052,"turn",eye,x,true);
            if(sense.Read(1).Sent!=0)throw new Exception("Neck change backdated");
            sense.Observe(.053,"turn",eye,x,true);
            if(sense.Read(1).Sent!=1)throw new Exception("Late neck change");
            sense.Clear();
            sense.Observe(0,"turn",eye,zero,false);
            for(int i=0;i<60;i++){
                sense.Observe(.001*(i+.1),"turn",eye,x,true);
                sense.Observe(.001*(i+.5),"turn",eye,-x,true);
                sense.Observe(.001*(i+.9),"turn",eye,zero,false);
            }
            sense.Observe(.06,"turn",eye,zero,false);
            if(sense.Read(0).Sent!=10||sense.Read(1).Sent!=9||sense.Read(0).Relayed!=2||
                sense.Read(1).Relayed!=2||sense.Read(2).Sent!=0||sense.Read(3).Sent!=0)
                throw new Exception("Missed brief neck changes");
            sense.Observe(.0601,"turn",eye,x,true);sense.Observe(.0609,"turn",eye,-x,true);
            sense.Observe(.0609,"other",eye,zero,false);
            sense.Observe(.18,"other",eye,zero,false);
            Check(sense.Read(0).Sent==0&&sense.Read(1).Sent==0&&sense.Reference==zero,
                "Kısa zıt yönler birbirini silmiyor, yarım adım yeni oturuma geçmiyor");
        }

        // Recreate the prior endpoint sampling on the same poses. For
        // this one-dimensional contact only the two X channels can fire.
        sealed class NeckEndpoint {
            internal readonly Window[] Traffic=new Window[250];
            int tick;
            double at,offset,reference;
            bool held;
            StretchChannel left,right;
            internal void Observe(double ms,double value,bool constrained){
                while(tick+1<=ms){
                    double x=held?offset:offset*Math.Exp((at-tick-1)/50);
                    reference+=(1-Math.Exp(-1.0/60))*(x-reference);
                    double d=64*(x-reference);
                    long sent=left.Sent+right.Sent,got=left.Received+right.Received,fired=left.Relayed+right.Relayed;
                    Traffic[tick].Sum=left.Advance(-d,tick+1)+right.Advance(d,tick+1);
                    Traffic[tick].Emitted=(int)(left.Sent+right.Sent-sent);
                    Traffic[tick].Arrivals=(int)(left.Received+right.Received-got);
                    Traffic[tick].RelayPulses=(int)(left.Relayed+right.Relayed-fired);
                    tick++;
                }
                at=ms;offset=value;held=constrained;
            }
        }

        sealed class NeckComparison {
            int emissions,relays,counts,waterFlip,energyChanges,reversals,margin;
            long oldCount,newCount;
            double energy,absolute,heat,water;
            double[] Pass(HeadContour shape,int duration,double depth,bool slow,int stride,double delay){
                var eye=new Vector3D(0,0,-10);var contact=new NeckContact();
                var early=new NeckEndpoint();var measured=new NeckAfferents();
                measured.Observe(0,"tip",eye,new Vector(),false);
                const double pixels=80;
                for(int t=50;t<=150;t+=stride){
                    double d=BranchDepth(Life.Unit(.5+(t-100.0)/duration),depth,slow);
                    double ms=t+delay;
                    var point=contact.Fit(shape,new Vector(4*d,0),ms*.001,pixels)/pixels;
                    if(!NearToe(point.X,-.05*d)||!NearToe(point.Y,0))
                        throw new Exception("Moving support missed the tangent");
                    early.Observe(ms,point.X,contact.Constrained);
                    measured.Observe(ms*.001,"tip",eye,point,contact.Constrained);
                }
                foreach(double ms in new[]{151+delay,250}){
                    var point=contact.Fit(shape,new Vector(-5,0),ms*.001,pixels)/pixels;
                    if(contact.Constrained||!NearToe(point.X,-.05*depth*Math.Exp((150+delay-ms)/50)))
                        throw new Exception("Passive neck release");
                    early.Observe(ms,point.X,false);
                    measured.Observe(ms*.001,"tip",eye,point,false);
                }
                var history=new Window[250];
                bool emission=false,relay=false;
                for(int i=0;i<250;i++){
                    history[i]=measured.Tick(i);
                    emission|=early.Traffic[i].Emitted!=history[i].Emitted;
                    relay|=early.Traffic[i].RelayPulses!=history[i].RelayPulses;
                }
                if(emission)emissions++;
                if(relay)relays++;
                // Charge a single stream using the existing reserve and
                // breathing model, without introducing any foot traffic.
                var a=HeatWaterBalance.TransitBill(early.Traffic,SensoryFlux(),null,8);
                var b=HeatWaterBalance.TransitBill(history,SensoryFlux(),null,8);
                if(a.Signals.Relays!=b.Signals.Relays)counts++;
                oldCount+=a.Signals.Relays;newCount+=b.Signals.Relays;
                double before=SkinClosure(a,8,.001),after=SkinClosure(b,8,.001);
                double change=after-before,settled=-.0625*change;
                double balance=b.Body.WaterChangeMg.Value-a.Body.WaterChangeMg.Value;
                if(!NearToe(settled,0)&&!NearToe(balance,0)&&Math.Sign(settled)!=Math.Sign(balance))waterFlip++;
                energy+=change;absolute+=Math.Abs(change);
                heat+=b.Body.StoredJ.Value-a.Body.StoredJ.Value;water+=balance;
                return new[]{before,after};
            }
            internal void Compare(HeadContour shape,int stride,double delay){
                for(int d=10;d<=100;d+=10)for(int k=1;k<=20;k++){
                    var slow=Pass(shape,d,.05*k,true,stride,delay);
                    var fast=Pass(shape,d,.05*k,false,stride,delay);
                    double a=fast[0]-slow[0],b=fast[1]-slow[1];
                    if(!NearToe(a,b))energyChanges++;
                    if(!NearToe(a,0)&&!NearToe(b,0)&&Math.Sign(a)!=Math.Sign(b)){
                        reversals++;if(Math.Min(Math.Abs(a),Math.Abs(b))>=.0001)margin++;
                    }
                }
                Console.WriteLine("    Neck dose {0} ms phase {1} · emissions {2} relay {3} count {4} · pulses {5}/{6} · speed {7} reversed {8} margin {9} water {10}",
                    stride,delay,emissions,relays,counts,oldCount,newCount,energyChanges,reversals,margin,waterFlip);
                Console.WriteLine("    Neck dose means · energy {0:E8} absolute {1:E8} heat {2:E8} water {3:E8}",
                    energy/400,absolute/400,heat/400,water/400);
                if(stride==1&&delay==.75)
                    Check(emissions==281&&relays==161&&counts==26&&oldCount==512&&newCount==526&&
                        energyChanges==105&&reversals==20&&margin==1&&waterFlip==60&&
                        NearToe(energy/400,.00028316502441)&&NearToe(absolute/400,.00044765396275)&&
                        NearToe(heat/400,.00019327166250)&&NearToe(water/400,-.00000955105290),
                        "Aynı 400 yaklaşmada 161 aktarım dizisi değişiyor. Enerji sırasının değiştiği 20 çiftten biri iki hesapta da 0,1 mJ/kg farkı aşıyor");
                Check(relays>=counts&&energyChanges>=reversals&&absolute+1e-10>=Math.Abs(energy),
                    stride+" ms · "+delay+" ms gecikme · aynı gaga temasıyla boyun sinyalleri, enerji, ısı ve su birlikte izlendi");
            }
        }

        static void NeckDoseChecks(NeighbourHabitat tip){
            NeckZeroChecks();NeckDoseClock();BriefNeckDose();
            var shape=TestProfile(tip);
            new NeckComparison().Compare(shape,1,0);
            new NeckComparison().Compare(shape,1,.75);
            new NeckComparison().Compare(shape,5,.75);
            new NeckComparison().Compare(shape,25,.75);
        }
    }
}
