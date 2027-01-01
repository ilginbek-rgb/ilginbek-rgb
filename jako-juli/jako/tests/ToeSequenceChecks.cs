using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static void QuietTicks(ToeSequence memory,int ticks){
            for(int i=0;i<ticks;i++)memory.Tick(0);
        }
        static void ToeEvent(ToeSequence memory,int lead,int hits,int delay){
            QuietTicks(memory,250);
            memory.Tick(lead);
            for(int i=1;i<=125;i++)memory.Tick(i==delay?hits:0);
        }
        static double?[][] ToeSequenceRows(){
            var rows=new List<double?[]>();
            for(int series=0;series<3;series++){
                var memory=new ToeSequence();
                for(int i=0;i<40;i++){
                    int lead=1<<(i%2);
                    bool flip=series==1?i>=20:series==2&&(i/2)%2==1;
                    int hits=((lead==1)^flip)?4:8;
                    ToeEvent(memory,lead,hits,100);
                    var score=memory.Last;
                    rows.Add(new double?[]{series,i+1,lead,hits,score.HasValue?score.Value.Pooled:(double?)null,
                        score.HasValue?score.Value.ByLead:(double?)null,score.HasValue?score.Value.Recent:(double?)null});
                }
                if(memory.Completed!=40||memory.Scored!=38)throw new Exception("Unexpected evidence count");
            }
            return rows.ToArray();
        }
        static bool NearToe(double actual,double expected){return Math.Abs(actual-expected)<1e-10;}
        // Test the whole chain from pressure ramps to relay cells and scores.
        static PlantarAfferents ToeRamps(int step,int repeat){
            var a=new PlantarAfferents();
            var loads=new double[PlantarAfferents.Pads];
            for(int ms=0;ms<=4000;ms+=step){
                int phase=ms%1000;
                SetDigitLoad(loads,0,0,.72*Math.Max(0,1-Math.Abs(phase-300)/50.0));
                SetDigitLoad(loads,0,2,.72*Math.Max(0,1-Math.Abs(phase-400)/50.0));
                for(int i=0;i<repeat;i++)a.Observe(ms/1000.0,loads);
            }
            return a;
        }
        // Same follower in every event. Only its first delay changes.
        static double?[][] ToeTimingRows(){
            var rows=new List<double?[]>();
            for(int series=0;series<3;series++){
                var m=new ToeSequence();
                for(int i=0;i<40;i++){
                    int lead=1<<(i%2);
                    bool flip=series==1?i>=20:series==2&&(i/2)%2==1;
                    int delay=((lead==1)^flip)?25:100;
                    ToeEvent(m,lead,4,delay);
                    var a=m.Last;var b=m.LastTiming;
                    if(a.HasValue!=(i>=2)||b.HasValue!=a.HasValue||m.LastFollowers!=4)
                        throw new Exception("Timing sample differs from endpoint sample");
                    var r=new double?[]{series,i+1,lead,delay,null,null,null,null,null,null};
                    if(a.HasValue){
                        r[4]=a.Value.Pooled;r[5]=a.Value.ByLead;r[6]=a.Value.Recent;
                        r[7]=b.Value.Pooled;r[8]=b.Value.ByLead;r[9]=b.Value.Recent;
                    }
                    rows.Add(r);
                }
            }
            return rows.ToArray();
        }
        static void ToeTimingChecks(){
            var rows=ToeTimingRows();
            double[] local={.004039862363271,.100996559081776,.056352826229390};
            double[] recent={.016889280565607,.067555359742265,.070751033462912};
            for(int j=0;j<3;j++){
                double[] mean=new double[6];
                for(int i=20;i<40;i++)
                    for(int k=0;k<6;k++)mean[k]+=rows[40*j+i][4+k].Value/20;
                Check(NearToe(mean[0],.002093555100937)&&NearToe(mean[1],.004039862363271)&&
                    NearToe(mean[2],.016889280565607)&&NearToe(mean[3],.053512442067446)&&
                    NearToe(mean[4],local[j])&&NearToe(mean[5],recent[j]),
                    "Sonuç aynı kaldığında ilk atımın zamanı ayrıca öğreniliyor, dizi "+(j+1));
            }
            var m=new ToeSequence();
            ToeEvent(m,7,8,1);
            QuietTicks(m,250);m.Tick(7);QuietTicks(m,124);m.Tick(8);
            Check(m.Scored==1&&NearToe(m.Last.Value.ByLead,1.0/9)&&
                NearToe(m.LastTiming.Value.ByLead,(124*4+1)/(125.0*9)),
                "Birinci ve son milisaniyedeki iki atımın sonuçları aynı, zaman hataları farklı");
            QuietTicks(m,250);m.Tick(7);m.Tick(8);QuietTicks(m,123);m.Interrupt();
            Check(m.Completed==2&&!m.LastTiming.HasValue&&m.MeanTiming.HasValue,
                "Kesilen zaman tahmini öğrenilmiyor ve önceki ortalama korunuyor");
            ToeEvent(m,7,0,1);
            Check(NearToe(m.LastTiming.Value.ByLead,(124*.25+9.0/16)/125),
                "İlk atım yoksa bütün süre boyunca olumsuz sonuç kullanılıyor");
            var first=new ToeSequence();var repeat=new ToeSequence();
            for(int i=0;i<8;i++){
                QuietTicks(first,250);QuietTicks(repeat,250);
                first.Tick(7);repeat.Tick(7);
                int delay=i%3==0?0:10*i;
                for(int t=1;t<=125;t++){
                    first.Tick(t==delay?8:0);
                    repeat.Tick(delay>0&&t>=delay?15:7);
                }
            }
            Check(first.Scored==7&&first.Scored==repeat.Scored&&
                NearToe(first.MeanTiming.Value.Recent,repeat.MeanTiming.Value.Recent)&&
                NearToe(first.MeanTiming.Value.Pooled,repeat.MeanTiming.Value.Pooled),
                "Aynı parmağın sonraki atımları ilk atımın zamanını ve ağırlığını değiştirmiyor");
            var grouped=new ToeSequence();
            for(int i=0;i<2;i++){
                QuietTicks(grouped,250);grouped.Tick(1,false);grouped.Tick(2,false);grouped.Tick(4);
                grouped.Tick(8);QuietTicks(grouped,124);
            }
            Check(grouped.LastLead==7&&grouped.LastFollowers==8&&
                NearToe(grouped.MeanTiming.Value.ByLead,1.0/9),
                "Zaman ölçümü aynı basınç örneğindeki tüm öncülerden sonra başlıyor");
        }
        static double[][] DigitPairRows(){
            var rows=new List<double[]>();
            for(int i=0;i<3;i++)for(int j=i+1;j<4;j++){
                int x=1<<i,y=1<<j,lead=15-x-y;
                foreach(bool same in new[]{true,false})foreach(bool reverse in new[]{true,false})
                foreach(int probe in new[]{0,x,y,x|y})foreach(bool spaced in new[]{false,true}){
                    var m=new ToeSequence();
                    for(int t=0;t<4;t++){
                        bool phase=(t%2==0)^reverse;
                        ToeEvent(m,lead,same?(phase?x|y:0):(phase?x:y),50);
                    }
                    QuietTicks(m,250);m.Tick(lead);
                    for(int t=1;t<=125;t++){
                        int mask=spaced?((t==1?x:0)|(t==125?y:0)):(t==62?x|y:0);
                        m.Tick((probe&mask)|lead);
                    }
                    var loss=m.LastPair.Value;
                    if(loss.Pairs!=1||m.LastFollowers!=probe||m.PairScored!=4||!NearToe(m.Last.Value.ByLead,.25))
                        throw new Exception("Unmatched toes");
                    bool matches=same==(probe==0||probe==(x|y));
                    rows.Add(new[]{(double)lead,same?1:0,reverse?1:0,probe,spaced?1:0,
                        matches?1:0,loss.Independent,loss.Joint});
                }
            }
            return rows.ToArray();
        }
        static void DigitPairChecks(){
            var rows=DigitPairRows();
            int same=0;
            foreach(var r in rows){
                if(!NearToe(r[6],.75)||!NearToe(r[7],r[5]==1?19.0/36:43.0/36))
                    throw new Exception("Joint mask loss");
                if(r[5]==1)same++;
            }
            Check(rows.Length==192&&same==96,
                "192 dizide aynı tekil olasılıklar farklı ikili örüntüler taşıyor, tersine dönüşte ortak tahmin de yanılabiliyor");
            var all=new ToeSequence();
            for(int trial=0;trial<2;trial++)for(int lead=1;lead<15;lead++)
                ToeEvent(all,lead,trial==0?0:15,10);
            Check(all.Completed==28&&all.Scored==14&&all.PairScored==10&&all.MeanPair.Value.Pairs==18&&
                !all.LastPair.HasValue&&NearToe(all.MeanPair.Value.Joint,1.0),
                "İlk grupta üç parmak varsa ikili sonuç yok, üç çift görülen olay yine tek ağırlık taşıyor");
            var m=new ToeSequence();
            for(int i=0;i<4;i++)ToeEvent(m,3,i%2==0?0:12,60);
            QuietTicks(m,250);m.Tick(3);m.Tick(4);QuietTicks(m,123);m.Interrupt();
            bool gap=m.PairScored==3&&!m.LastPair.HasValue;
            QuietTicks(m,250);m.Tick(3);
            for(int i=1;i<=125;i++)m.Tick(4);
            m.Tick(8);
            Check(gap&&m.PairScored==4&&m.LastFollowers==4&&NearToe(m.LastPair.Value.Joint,43.0/36),
                "Kesilen çift öğrenilmiyor, 125 tekrar tek parmak ve 126. ms sonraki ölçüm olarak kalıyor");
            double? baseline=null;
            foreach(int step in new[]{1,10,25,50})foreach(int repeat in new[]{1,5}){
                var pads=ToeRamps(step,repeat);
                var stream=pads.Sequence(0);
                if(stream.PairScored!=3||stream.MeanPair.Value.Pairs!=9||pads.Sequence(1).MeanPair.HasValue||
                    baseline.HasValue&&!NearToe(baseline.Value,stream.MeanPair.Value.Joint))
                    throw new Exception("Pressure to pair");
                baseline=stream.MeanPair.Value.Joint;
            }
            Check(baseline.HasValue,"Basınçtan ikili ilişkiye dört örnek aralığında ve tekrarlanan karelerde aynı hata kalıyor");
        }
        static double RiseLoad(int ms){
            return .9*Math.Max(0,Math.Min(20,Math.Min(ms-300,400-ms)))/20;
        }
        static double[][] AcrossFeetRows(){return AcrossSchedule(false);}
        static double[][] AcrossTimingRows(){return AcrossSchedule(true);}
        static double[][] AcrossDigitRows(){return AcrossSchedule(true,true);}
        static double[][] AcrossOrderRows(){return AcrossSchedule(true,true,true);}
        static double[][] AcrossSchedule(bool timing,bool digits=false,bool order=false){
            var rows=new List<double[]>();
            for(int series=0;series<3;series++){
                var pads=new PlantarAfferents();
                var input=new double[PlantarAfferents.Pads];
                for(int i=0;i<160;i++){
                    int side=i/2%2,digit=i%2;
                    bool swap=series==1?i>=80:series==2&&i/4%2==1;
                    bool answer=(digit==side)!=swap;
                    int delay=order?20:digits?60:timing?(answer?20:80):(answer?60:0);
                    int follower=digits&&!answer?3:2;
                    pads.Clear();
                    Array.Clear(input,0,input.Length);
                    for(int t=0;t<=500;t++){
                        for(int k=0;k<3;k++){
                            input[side*GripMemory.Pads+3*digit+k]=RiseLoad(t);
                            input[(1-side)*GripMemory.Pads+3*follower+k]=delay>0?RiseLoad(t-delay):0;
                            if(order)input[(1-side)*GripMemory.Pads+3*(5-follower)+k]=RiseLoad(t-80);
                        }
                        pads.Observe(t*.001,input);
                    }
                    var m=pads.Opposite;
                    var loss=m.Last;
                    var balance=HeatWaterBalance.RisingWindow(pads,.5,SensoryFlux(),.5,4,.5,
                        ReserveUnit,2*ReserveUnit,.5*ReserveUnit);
                    int left=pads.Pulses(0,1),right=pads.Pulses(1,1);
                    if(m.Completed!=i+1||m.Bilateral!=0||loss.HasValue!=(i>=4)||
                        m.LastDelay!=delay||m.Scored!=Math.Max(0,i-3)||
                        (side==0?left:right)!=13||(side==0?right:left)!=(order?26:delay>0?13:0))
                        throw new Exception("Cross-foot episode "+series+"/"+i);
                    if(timing){
                        var tLoss=m.LastTiming;
                        var store=HeatWaterBalance.RisingReserveWindow(pads,.5,SensoryFlux(),.5,4,.5,
                            ReserveUnit,2*ReserveUnit,.5*ReserveUnit,
                            new HeatWaterBalance.SensoryReserve(512*ReserveUnit,2000*ReserveUnit,.75));
                        if(i==0&&HeatWaterBalance.RisingReserveWindow(pads,.5,SensoryFlux(),.5,4,.5,
                            ReserveUnit,2*ReserveUnit,.5*ReserveUnit,
                            new HeatWaterBalance.SensoryReserve(ReserveUnit,2000*ReserveUnit,.75))!=null)
                            throw new Exception("Insufficient reserve");
                        if(tLoss.HasValue!=loss.HasValue)throw new Exception("Missing timing");
                        var sample=new[]{(double)series,i+1,side,digit+1,m.LastDelay,left,right,
                            loss.HasValue?loss.Value.Pooled:-1,loss.HasValue?loss.Value.ByLead:-1,
                            loss.HasValue?loss.Value.Recent:-1,tLoss.HasValue?tLoss.Value.Pooled:-1,
                            tLoss.HasValue?tLoss.Value.ByLead:-1,tLoss.HasValue?tLoss.Value.Recent:-1,
                            store.MinimumReserveJ.Value/ReserveUnit,store.UnreplenishedJ/ReserveUnit,
                            (store.MetabolicJ.Value-.5)/ReserveUnit,store.StoredJ.Value,
                            store.WaterChangeMg.Value,(balance.MetabolicJ.Value-.5)/ReserveUnit};
                        if(digits||i<2){
                            var split=HeatWaterBalance.SplitRisingWindow(pads,.5,SensoryFlux(),.5,4,.5,
                                ReserveUnit,2*ReserveUnit,.5*ReserveUnit,
                                new HeatWaterBalance.SensoryReserve(512*ReserveUnit,2000*ReserveUnit,.75));
                            var body=split.Body;
                            double debt=order?103.75:delay==20?0:delay==60?19.25:34.25;
                            double gross=((order?343.5:229)-debt)/.75;
                            if(!Near(split.LeftMinimumJ/ReserveUnit,order&&side==1?127.5:58)||
                                !Near(split.RightMinimumJ/ReserveUnit,order&&side==0?127.5:58)||
                                !Near((side==0?split.RightDebtJ:split.LeftDebtJ)/ReserveUnit,debt)||
                                !Near(body.UnreplenishedJ/ReserveUnit,debt)||!Near(body.StoredJ.Value,.1875+(gross+debt)*ReserveUnit)||
                                !Near(body.WaterChangeMg.Value,gross*ReserveUnit/8)||!Near(body.MetabolicJ.Value,.5+gross*ReserveUnit))
                                throw new Exception("Local recharge "+delay);
                            if(i==0&&HeatWaterBalance.SplitRisingWindow(pads,.5,SensoryFlux(),.5,4,.5,
                                ReserveUnit,2*ReserveUnit,.5*ReserveUnit,
                                new HeatWaterBalance.SensoryReserve(115*ReserveUnit,2000*ReserveUnit,.75))!=null)
                                throw new Exception("Shared capacity leaked");
                            if(digits){
                                var d=m.LastDigitLoss;
                                if(m.LastDigits!=(order?12:1<<follower)||d.HasValue!=loss.HasValue)throw new Exception("Other digits");
                                Array.Resize(ref sample,31);
                                sample[19]=m.LastDigits;
                                sample[20]=d.HasValue?d.Value.Pooled:-1;
                                sample[21]=d.HasValue?d.Value.ByLead:-1;
                                sample[22]=d.HasValue?d.Value.Recent:-1;
                                sample[23]=split.LeftMinimumJ/ReserveUnit;sample[24]=split.RightMinimumJ/ReserveUnit;
                                sample[25]=split.LeftDebtJ/ReserveUnit;sample[26]=split.RightDebtJ/ReserveUnit;
                                sample[27]=(body.MetabolicJ.Value-.5)/ReserveUnit;
                                sample[28]=body.StoredJ.Value;sample[29]=body.WaterChangeMg.Value;
                                sample[30]=body.UnreplenishedJ/ReserveUnit;
                                if(order){
                                    if(m.FirstDigits!=(1<<follower)||m.LastFirstLoss.HasValue!=loss.HasValue)
                                        throw new Exception("First pressure group");
                                    AppendRecovery(ref sample,m,store,split,i==0);
                                }
                            }
                        }
                        rows.Add(sample);
                        continue;
                    }
                    rows.Add(new[]{(double)series,i+1,side,digit+1,m.LastDelay,left,right,
                        loss.HasValue?loss.Value.Pooled:-1,loss.HasValue?loss.Value.ByLead:-1,
                        loss.HasValue?loss.Value.Recent:-1,(balance.MetabolicJ.Value-.5)/ReserveUnit,
                        balance.StoredJ.Value,balance.WaterChangeMg.Value});
                }
            }
            return rows.ToArray();
        }
        static void AppendRecovery(ref double[] sample,ToeSequence.AcrossFeet m,
            HeatWaterBalance store,HeatWaterBalance.FootBalance split,bool check){
            var supply=new HeatWaterBalance.SensoryReserve(512*ReserveUnit,2000*ReserveUnit,.75);
            var shared=new HeatWaterBalance.Recovery(store,supply);
            var divided=new HeatWaterBalance.Recovery(split.Body,supply,split);
            var a=shared.At(.15,SensoryFlux(),.5,4,.5);
            var b=divided.At(.15,SensoryFlux(),.5,4,.5);
            if(check){
                var idle=new HeatWaterBalance.Recovery(store,new HeatWaterBalance.SensoryReserve(512*ReserveUnit,0));
                if(idle.FullAfter.HasValue||!Near(idle.At(.15,SensoryFlux(),.5,4,.5).UnreplenishedJ,store.UnreplenishedJ)||
                    divided.At(0,SensoryFlux(),.5,4,.5)!=split.Body||
                    !Near(divided.At(.138,SensoryFlux(),.5,4,.5).UnreplenishedJ/ReserveUnit,.25)||
                    divided.At(divided.FullAfter.Value,SensoryFlux(),.5,4,.5).UnreplenishedJ!=0)
                    throw new Exception("Premature recovery");
            }
            Array.Resize(ref sample,45);
            var loss=m.LastFirstLoss;
            sample[31]=m.FirstDigits.Value;
            sample[32]=loss.HasValue?loss.Value.Pooled:-1;
            sample[33]=loss.HasValue?loss.Value.ByLead:-1;
            sample[34]=loss.HasValue?loss.Value.Recent:-1;
            sample[35]=1000*shared.FullAfter.Value;sample[36]=1000*divided.FullAfter.Value;
            sample[37]=a.MetabolicJ.Value;sample[38]=b.MetabolicJ.Value;
            sample[39]=a.StoredJ.Value;sample[40]=b.StoredJ.Value;
            sample[41]=a.WaterChangeMg.Value;sample[42]=b.WaterChangeMg.Value;
            sample[43]=a.HeatAreaJs.Value;sample[44]=b.HeatAreaJs.Value;
        }
        static void SupportedRises(PlantarAfferents pads,int side,int toe,int prior,int first,int step){
            pads.Clear();
            var load=new double[PlantarAfferents.Pads];
            for(int t=0;t<=500;t+=step){
                for(int k=0;k<3;k++){
                    // Establish a steady load on an unused digit before any
                    // ramp. It activates tonic relays without another rise.
                    load[prior*GripMemory.Pads+(side==prior?9:0)+k]=.4;
                    load[side*GripMemory.Pads+3*toe+k]=RiseLoad(t);
                    load[(1-side)*GripMemory.Pads+3*first+k]=RiseLoad(t-20);
                    load[(1-side)*GripMemory.Pads+3*(5-first)+k]=RiseLoad(t-80);
                }
                pads.Observe(t*.001,load);
            }
        }
        static double[][] SupportContextRows(){
            var rows=new List<double[]>();
            var total=new HeatWaterBalance.SensoryReserve(512*ReserveUnit,2000*ReserveUnit,.75);
            for(int series=0;series<3;series++){
                var pads=new PlantarAfferents();
                for(int i=0;i<160;i++){
                    int side=i/2%2,toe=i%2,prior=i/4%2;
                    bool reverse=series==1?i>=80:series==2&&i/8%2==1;
                    int first=((toe==side)^(prior==1)^reverse)?2:3;
                    SupportedRises(pads,side,toe,prior,first,1);
                    var m=pads.Opposite;
                    if(m.Completed!=i+1||m.LastContext!=(1<<prior)||m.FirstDigits!=(1<<first)||
                        m.LastDigits!=12||m.LastDelay!=20||m.ContextScored!=Math.Max(0,i-7))
                        throw new Exception("Prior tonic evidence "+i+" "+m.LastContext);
                    var loss=m.LastContextLoss;
                    // Independent of the response schedule. Each share is
                    // observed with both orientations of the same three pulses.
                    double share=(i%5)*.25;
                    var feet=HeatWaterBalance.SplitRisingWindow(pads,.5,SensoryFlux(),.5,4,.5,
                        ReserveUnit,2*ReserveUnit,.5*ReserveUnit,total,share);
                    var body=feet.Body;
                    var recovery=new HeatWaterBalance.Recovery(body,total,feet);
                    var final=recovery.At(.15,SensoryFlux(),.5,4,.5);
                    rows.Add(new[]{(double)series,i+1,side,toe+1,m.LastContext,m.FirstDigits.Value,
                        loss.HasValue?loss.Value.Pooled:-1,loss.HasValue?loss.Value.ByLead:-1,
                        loss.HasValue?loss.Value.Recent:-1,share,feet.LeftMinimumJ/ReserveUnit,feet.RightMinimumJ/ReserveUnit,
                        feet.LeftDebtJ/ReserveUnit,feet.RightDebtJ/ReserveUnit,(body.MetabolicJ.Value-.5)/ReserveUnit,
                        body.StoredJ.Value,body.WaterChangeMg.Value,1000*recovery.FullAfter.Value,
                        final.MetabolicJ.Value,final.StoredJ.Value,final.WaterChangeMg.Value,final.HeatAreaJs.Value});
                }
            }
            return rows.ToArray();
        }
        static void AcrossExample(ToeSequence.AcrossFeet memory,int start,int mask,int load,int response){
            for(int t=0;t<250;t++)memory.Tick(0,0);
            memory.Tick(start==0?mask:0,start==1?mask:0,true,load);
            for(int t=1;t<=125;t++){
                int bits=t==20?response:0;
                memory.Tick(start==1?bits:0,start==0?bits:0);
            }
        }
        // Each (opening mask, prior load) appears on the second side
        // for the first time. No repeated test example trains this score.
        static double[][] AcrossTransferRows(){return TransferSeries(false);}
        static double[][] TransferWeightRows(){return TransferSeries(true);}
        static double[][] RecentTransferRows(){return TransferSeries(true,true);}
        static double[][] TransferSeries(bool compare,bool discounted=false){
            var rows=new List<double[]>();
            for(int mode=0;mode<(compare?4:3);mode++)for(int from=0;from<2;from++){
                var m=new ToeSequence.AcrossFeet();
                for(int mask=1;mask<=15;mask++)for(int load=0;load<4;load++){
                    int source=(mask+load)%4;
                    int shift=mode==0?0:mode==1?1:mode==2?mask:mask<=8?0:1;
                    int target=(source+shift)%4;
                    int paired=load==1?2:load==2?1:load;
                    for(int i=0;i<4;i++)AcrossExample(m,from,mask,load,1<<source);
                    AcrossExample(m,1-from,mask,paired,1<<target);
                    if(!m.LastTransfer.HasValue||m.Transfers!=4*(mask-1)+load+1)
                        throw new Exception("Missing transfer");
                    var loss=m.LastTransfer.Value;
                    var weights=m.LastWeights.Value;
                    var row=new[]{(double)mode,from,m.Transfers,mask,load,source+1,target+1,
                        loss.Side,loss.Mirror,loss.Learned,loss.Combined,weights.Side,weights.Mirror,weights.Learned};
                    if(discounted){
                        var recent=m.LastRecentWeights.Value;
                        Array.Resize(ref row,18);
                        row[14]=loss.Discounted;row[15]=recent.Side;row[16]=recent.Mirror;row[17]=recent.Learned;
                    }
                    if(!compare)Array.Resize(ref row,10);
                    rows.Add(row);
                }
            }
            return rows.ToArray();
        }
        static double[][] LoadedReserveRows(){
            var rows=new List<double[]>();
            var total=new HeatWaterBalance.SensoryReserve(1200*ReserveUnit,2000*ReserveUnit,.75);
            for(int side=0;side<2;side++)for(int prior=0;prior<2;prior++){
                var pads=new PlantarAfferents();
                SupportedRises(pads,side,0,prior,2,1);
                var tonic=new PlantarAfferents.ReleaseWindow();
                for(int tick=251;tick<=500;tick++)for(int foot=0;foot<2;foot++)
                    tonic.Include(pads.RawFoot(tick,foot,0));
                for(int i=0;i<=4;i++){
                    var feet=HeatWaterBalance.SplitRisingWindow(pads,.5,SensoryFlux(),.5,4,.5,
                        ReserveUnit,2*ReserveUnit,.5*ReserveUnit,total,i*.25,true);
                    var body=feet.Body;
                    var recovery=new HeatWaterBalance.Recovery(body,total,feet);
                    var final=recovery.At(.75,SensoryFlux(),.5,4,.5);
                    rows.Add(new[]{(double)side,prior,i*.25,tonic.Emitted,tonic.Arrivals,tonic.RelayPulses,
                        feet.LeftMinimumJ/ReserveUnit,feet.RightMinimumJ/ReserveUnit,
                        feet.LeftDebtJ/ReserveUnit,feet.RightDebtJ/ReserveUnit,(body.MetabolicJ.Value-.5)/ReserveUnit,
                        recovery.FullAfter.Value*1000,final.MetabolicJ.Value,final.StoredJ.Value,
                        final.WaterChangeMg.Value,final.HeatAreaJs.Value});
                }
            }
            return rows.ToArray();
        }
        static HeatWaterBalance.FootSeries OngoingFeet(PlantarAfferents pads,double capacity,double share,bool falling=false){
            var total=new HeatWaterBalance.SensoryReserve(capacity*ReserveUnit,2000*ReserveUnit,.75);
            return new HeatWaterBalance.FootSeries(pads,SensoryFlux(),.5,4,.5,
                ReserveUnit,2*ReserveUnit,.5*ReserveUnit,total,share,falling);
        }
        static void SteadyFootInput(PlantarAfferents pads,int side,int prior,int t,double[] input,bool release=false,int repeat=0){
            for(int k=0;k<3;k++){
                input[prior*GripMemory.Pads+(side==prior?9:0)+k]=release&&t>=400 ? 0 : .4;
                input[side*GripMemory.Pads+k]=RiseLoad(t);
                input[(1-side)*GripMemory.Pads+6+k]=RiseLoad(t-20);
                input[(1-side)*GripMemory.Pads+9+k]=RiseLoad(t-80);
                if(repeat>0){
                    input[side*GripMemory.Pads+k]+=RiseLoad(t-repeat);
                    input[(1-side)*GripMemory.Pads+6+k]+=RiseLoad(t-20-repeat);
                    input[(1-side)*GripMemory.Pads+9+k]+=RiseLoad(t-80-repeat);
                }
            }
            pads.Observe(t*.001,input);
        }
        static double[][] SteadyFootRows(){return OngoingFootRows(false);}
        static double[][] UnloadingRows(){return OngoingFootRows(true);}
        static double[][] ReleasedFootRows(){return OngoingFootRows(true,true);}
        static double[][] OngoingFootRows(bool falling,bool release=false){
            var rows=new List<double[]>();
            for(int side=0;side<2;side++)for(int prior=0;prior<2;prior++)for(int i=0;i<5;i++){
                var pads=new PlantarAfferents();
                var series=OngoingFeet(pads,release?4096:falling?2048:1600,i*.25,falling);
                var drops=new PlantarAfferents.ReleaseWindow();
                var input=new double[PlantarAfferents.Pads];
                for(int t=0;t<=(release?1500:1250);t++){
                    SteadyFootInput(pads,side,prior,t,input,release);
                    if(falling&&t>0)for(int foot=0;foot<2;foot++)drops.Include(pads.RawFoot(t,foot,2));
                    if(t==0||t%25!=0)continue;
                    var feet=series.Read(t*.001);
                    if(feet==null||feet!=series.Read(t*.001))throw new Exception("Repeated observation");
                    var body=feet.Body;
                    double spent=(body.MetabolicJ.Value-2*t*.001)/ReserveUnit;
                    var row=new[]{(double)side,prior,i*.25,t,feet.LeftMinimumJ/ReserveUnit,feet.RightMinimumJ/ReserveUnit,
                        feet.LeftDebtJ/ReserveUnit,feet.RightDebtJ/ReserveUnit,spent,
                        body.MetabolicJ.Value,body.StoredJ.Value,body.WaterChangeMg.Value,body.HeatAreaJs.Value,
                        drops.Emitted,drops.Arrivals,drops.RelayPulses};
                    if(release){
                        Array.Resize(ref row,18);
                        row[16]=feet.LastDrawMs??-1;row[17]=feet.FullAgainMs??-1;
                    }
                    if(!falling)Array.Resize(ref row,13);
                    rows.Add(row);
                }
            }
            return rows.ToArray();
        }
        static double[][] RepeatFootRows(){return RepeatedPressures(false);}
        static double[][] CloseFootRows(){return RepeatedPressures(true);}
        static double[][] RepeatedPressures(bool close){
            var rows=new List<double[]>();
            int[] spacings=close?new[]{100,125,150,200,300,600}:new[]{600,800,1000,1200,1400};
            for(int side=0;side<2;side++)for(int prior=0;prior<2;prior++)foreach(int gap in spacings){
                var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                var series=OngoingFeet(pads,4096,.5,true);
                for(int t=0;t<=3000;t++){
                    SteadyFootInput(pads,side,prior,t,input,true,gap);
                    if(t==0||t%25!=0)continue;
                    var feet=series.Read(t*.001);var body=feet.Body;
                    var row=new[]{(double)side,prior,gap,t,feet.LeftMinimumJ/ReserveUnit,feet.RightMinimumJ/ReserveUnit,
                        feet.LeftDebtJ/ReserveUnit,feet.RightDebtJ/ReserveUnit,
                        (body.MetabolicJ.Value-2*t*.001)/ReserveUnit,body.MetabolicJ.Value,body.StoredJ.Value,
                        body.WaterChangeMg.Value,body.HeatAreaJs.Value,feet.LastDrawMs??-1,feet.FullAgainMs??-1,
                        feet.LeftDebtAreaJs/ReserveUnit,feet.RightDebtAreaJs/ReserveUnit,
                        feet.Signals.Emissions,feet.Signals.Arrivals,feet.Signals.Relays};
                    if(!close)Array.Resize(ref row,17);
                    rows.Add(row);
                }
            }
            return rows.ToArray();
        }
        static HeatWaterBalance.FootSeries FluxFeet(PlantarAfferents pads,int phase){
            var total=new HeatWaterBalance.SensoryReserve(4096*ReserveUnit,2000*ReserveUnit,.75);
            return new HeatWaterBalance.FootSeries(pads,SensoryFlux(),.5,4,.5,
                ReserveUnit,2*ReserveUnit,.5*ReserveUnit,total,.5,true,tick=>{
                    var flux=SensoryFlux();
                    if((tick-1)/1000==phase)flux.EvaporationMgPerSec=.3125;
                    return flux;
                });
        }
        static double[][] TimedFluxRows(){
            var rows=new List<double[]>();
            for(int side=0;side<2;side++)for(int load=0;load<2;load++)foreach(int gap in new[]{100,200,600}){
                var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                var streams=new[]{FluxFeet(pads,0),FluxFeet(pads,1),FluxFeet(pads,2)};
                var sparse=FluxFeet(pads,0);
                for(int t=0;t<=3000;t++){
                    SteadyFootInput(pads,side,load,t,input,true,gap);
                    if(t==0)continue;
                    double now=t*.001;
                    if(t%211==0||t==3000)sparse.Read(now);
                    if(t%50!=0)continue;
                    for(int j=0;j<3;j++){
                        var feet=streams[j].Read(now);var b=feet.Body;
                        rows.Add(new[]{(double)side,load,gap,j,t,b.EvaporatedMg.Value,b.MetabolicJ.Value,
                            b.StoredJ.Value,b.WaterChangeMg.Value,b.LowWaterMg.Value,b.HeatAreaJs.Value,
                            b.WaterAreaMgs.Value,b.JointSeconds.Value,b.JointHeatAreaJs.Value,
                            (feet.LeftDebtJ+feet.RightDebtJ)/ReserveUnit});
                        if(t==3000&&j==0){
                            var c=sparse.Read(now).Body;
                            if(c.JointSeconds!=b.JointSeconds||c.HeatAreaJs!=b.HeatAreaJs||
                                c.WaterAreaMgs!=b.WaterAreaMgs)throw new Exception("Time-varying flux partition");
                        }
                    }
                }
            }
            return rows.ToArray();
        }
        static HeatWaterBalance.FootSeries BreathingFeet(PlantarAfferents pads,double tau,bool allChannels=false){
            var total=new HeatWaterBalance.SensoryReserve(4096*ReserveUnit,2000*ReserveUnit,.75);
            var baseline=SensoryFlux();baseline.EvaporationMgPerSec=null;
            baseline.SkinMgPerSec=baseline.RespiratoryMgPerSec=.125;
            var response=new HeatWaterBalance.RespiratoryLag(.1875,tau);
            return new HeatWaterBalance.FootSeries(pads,baseline,.5,4,.5,
                ReserveUnit,2*ReserveUnit,.5*ReserveUnit,total,.5,true,null,response,allChannels);
        }
        static double[][] BreathingRows(){
            var rows=new List<double[]>();int[] times={0,50,250,600};
            for(int side=0;side<2;side++)for(int load=0;load<2;load++)foreach(int gap in new[]{100,200,600}){
                var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                var streams=Array.ConvertAll(times,tau=>BreathingFeet(pads,tau));
                var sparse=BreathingFeet(pads,600);
                for(int t=0;t<=3000;t++){
                    SteadyFootInput(pads,side,load,t,input,true,gap);
                    if(t==0)continue;
                    double now=t*.001;
                    if(t%211==0||t==3000)sparse.Read(now);
                    if(t%50!=0)continue;
                    double heat=0,water=0;
                    for(int j=0;j<times.Length;j++){
                        var feet=streams[j].Read(now);var b=feet.Body;
                        double pending=feet.PendingBreathMg;
                        if(j==0){heat=b.StoredJ.Value;water=b.WaterChangeMg.Value;}
                        if(!NearToe(b.RespiratoryMg.Value+pending,.125*now+.1875*(b.MetabolicJ.Value-2*now))||
                            !NearToe(b.StoredJ.Value,heat+2*pending)||!NearToe(b.WaterChangeMg.Value,water+pending))
                            throw new Exception("Water and heat timing");
                        rows.Add(new[]{(double)side,load,gap,times[j],t,b.SkinMg.Value,b.RespiratoryMg.Value,
                            pending,b.MetabolicJ.Value,b.StoredJ.Value,b.WaterChangeMg.Value,
                            b.HeatAreaJs.Value,b.WaterAreaMgs.Value,b.JointSeconds.Value,b.JointHeatAreaJs.Value,
                            (feet.LeftDebtJ+feet.RightDebtJ)/ReserveUnit});
                        if(t==3000&&j==3){
                            var c=sparse.Read(now);
                            if(c.PendingBreathMg!=pending||c.Body.WaterChangeMg!=b.WaterChangeMg||
                                c.Body.JointSeconds!=b.JointSeconds||c.Body.HeatAreaJs!=b.HeatAreaJs)
                                throw new Exception("Breath sampling");
                        }
                    }
                }
            }
            return rows.ToArray();
        }
        static double[][] QuietTailRows(){
            var rows=new List<double[]>();
            for(int side=0;side<2;side++)for(int load=0;load<2;load++)foreach(int gap in new[]{100,200,600})
            foreach(int tau in new[]{0,600}){
                var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                var stream=BreathingFeet(pads,tau);var uninterrupted=BreathingFeet(pads,tau);
                int start=rows.Count;
                for(int t=0;t<=3000;t++){
                    SteadyFootInput(pads,side,load,t,input,true,gap);
                    if(t==0||t%100!=0)continue;
                    double now=t*.001;
                    var cut=stream.Read(now);var actual=uninterrupted.Read(now);
                    if(t==3000){
                        if(cut.PendingBreathMg!=actual.PendingBreathMg||cut.Body.JointSeconds!=actual.Body.JointSeconds||
                            cut.Body.StoredJ!=actual.Body.StoredJ||cut.Signals.Relays!=actual.Signals.Relays)
                            throw new Exception("Projection changed observation");
                        for(int i=start;i<rows.Count;i++){
                            rows[i][19]=actual.Body.WaterChangeMg.Value;
                            rows[i][20]=actual.Body.StoredJ.Value;
                        }
                    }
                    if(t!=400&&t!=900&&t!=1300)continue;
                    foreach(bool tail in new[]{false,true}){
                        var end=stream.ProjectQuiet(now,3000-t,tail);
                        int full=(int)end.FullAgainMs.Value;
                        var topped=stream.ProjectQuiet(now,full-t,tail);
                        if(stream.Read(now)!=cut||stream.ProjectQuiet(now,0,tail)!=cut||
                            end.Signals.Emissions!=cut.Signals.Emissions||
                            end.LeftDebtJ!=0||end.RightDebtJ!=0||topped.LeftDebtJ!=0||topped.RightDebtJ!=0)
                            throw new Exception("Projection state");
                        rows.Add(new[]{(double)side,load,gap,tau,t,tail?1:0,cut.LeftDebtJ/ReserveUnit,
                            cut.RightDebtJ/ReserveUnit,cut.PendingBreathMg,end.Signals.Arrivals-cut.Signals.Arrivals,
                            end.Signals.Relays-cut.Signals.Relays,end.LastDrawMs.Value,full,topped.PendingBreathMg,
                            end.PendingBreathMg,end.Body.MetabolicJ.Value,end.Body.StoredJ.Value,
                            end.Body.WaterChangeMg.Value,end.Body.JointSeconds.Value,0,0});
                    }
                }
            }
            return rows.ToArray();
        }
        static double[][] PressureReleaseRows(){
            var rows=new List<double[]>();
            for(int side=0;side<2;side++)for(int load=0;load<2;load++)foreach(int cut in new[]{350,400,470})
            foreach(int duration in new[]{1,10,25,100}){
                var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                var stream=BreathingFeet(pads,600);
                for(int t=0;t<=cut;t++){
                    SteadyFootInput(pads,side,load,t,input,true,600);
                    if(t>0&&t%100==0)stream.Read(t*.001);
                }
                double now=cut*.001;
                var opening=stream.Read(now);
                if(stream.ProjectRelease(now+.001,1,duration)!=null)throw new Exception("Stale pressure");
                var end=stream.ProjectRelease(now,3000-cut,duration);
                var quiet=stream.ProjectQuiet(now,3000-cut);
                if(stream.Read(now)!=opening)throw new Exception("Projection advanced observation");
                // Replay the mechanical release through the ordinary tissue
                // and membrane path without writing to the projected copy.
                var sample=new double[input.Length];
                for(int t=cut+1;t<=3000;t++){
                    double scale=Math.Max(0,1-(double)(t-cut)/duration);
                    for(int i=0;i<sample.Length;i++)sample[i]=input[i]*scale;
                    pads.Observe(t*.001,sample);
                    if(t%100==0)stream.Read(t*.001);
                }
                var actual=stream.Read(3);var b=end.Body;
                if(actual.Signals.Emissions!=end.Signals.Emissions||actual.Signals.Arrivals!=end.Signals.Arrivals||
                    actual.Signals.Relays!=end.Signals.Relays||actual.FullAgainMs!=end.FullAgainMs||
                    actual.Body.HeatAreaJs!=b.HeatAreaJs||actual.Body.WaterChangeMg!=b.WaterChangeMg||
                    actual.PendingBreathMg!=end.PendingBreathMg)throw new Exception("Release replay mismatch");
                rows.Add(new[]{(double)side,load,cut,duration,end.Signals.Emissions-opening.Signals.Emissions,
                    end.Signals.Arrivals-opening.Signals.Arrivals,end.Signals.Relays-opening.Signals.Relays,
                    end.LastDrawMs.Value,end.FullAgainMs.Value,end.PendingBreathMg,
                    end.Signals.Emissions+2*end.Signals.Arrivals+.5*end.Signals.Relays,
                    b.StoredJ.Value,b.WaterChangeMg.Value,b.HeatAreaJs.Value,b.JointSeconds.Value,
                    quiet.FullAgainMs.Value,quiet.Signals.Emissions+2*quiet.Signals.Arrivals+.5*quiet.Signals.Relays});
            }
            return rows.ToArray();
        }
        static double[][] PressureShiftRows(){
            var rows=new List<double[]>();
            for(int side=0;side<2;side++)foreach(double amount in new[]{0,.25,.5,.75})
            foreach(int duration in new[]{1,25,100}){
                var pads=new PlantarAfferents();var series=BreathingFeet(pads,600);
                var input=new double[PlantarAfferents.Pads];var target=new double[input.Length];
                for(int i=0;i<3;i++){
                    int a=side*GripMemory.Pads+i,b=(1-side)*GripMemory.Pads+i;
                    input[a]=.75;input[b]=.25;
                    target[a]=input[a]-amount;target[b]=input[b]+amount;
                }
                for(int t=0;t<=400;t++){
                    pads.Observe(t*.001,input);
                    if(t>0&&t%100==0)series.Read(t*.001);
                }
                var start=series.Read(.4);
                if(series.ProjectPressure(.4,600,duration,null)!=null||series.ProjectPressure(.401,600,duration,target)!=null)
                    throw new Exception("Missing input");
                var end=series.ProjectPressure(.4,600,duration,target);
                if(series.Read(.4)!=start)throw new Exception("Advanced pressure");
                // Independently replay the same redistribution, retaining
                // the observed rising and falling channels on each side.
                var sample=new double[input.Length];int rise=0,fall=0;
                for(int t=401;t<=1000;t++){
                    double part=Math.Min(1,(t-400.0)/duration);
                    for(int i=0;i<sample.Length;i++)sample[i]=input[i]+part*(target[i]-input[i]);
                    pads.Observe(t*.001,sample);
                    rise+=pads.RawFoot(t,1-side,1).Emitted;fall+=pads.RawFoot(t,side,2).Emitted;
                    if(t%100==0)series.Read(t*.001);
                }
                var measured=series.Read(1);var bdy=end.Body;
                if(measured.Signals.Emissions!=end.Signals.Emissions||measured.Signals.Arrivals!=end.Signals.Arrivals||
                    measured.Signals.Relays!=end.Signals.Relays||measured.Body.HeatAreaJs!=bdy.HeatAreaJs||
                    measured.Body.WaterChangeMg!=bdy.WaterChangeMg||measured.LeftDebtJ!=end.LeftDebtJ||
                    measured.RightDebtJ!=end.RightDebtJ||measured.PendingBreathMg!=end.PendingBreathMg)
                    throw new Exception("Pressure shift mismatch");
                rows.Add(new[]{(double)side,amount,duration,rise,fall,
                    end.Signals.Emissions-start.Signals.Emissions,end.Signals.Arrivals-start.Signals.Arrivals,
                    end.Signals.Relays-start.Signals.Relays,end.Signals.Emissions+2*end.Signals.Arrivals+.5*end.Signals.Relays,
                    (side==0?end.LeftDebtJ:end.RightDebtJ)/ReserveUnit,(side==0?end.RightDebtJ:end.LeftDebtJ)/ReserveUnit,
                    bdy.MetabolicJ.Value,bdy.StoredJ.Value,bdy.WaterChangeMg.Value,end.PendingBreathMg,bdy.HeatAreaJs.Value});
            }
            return rows.ToArray();
        }
        static double[][] SignedDemandRows(){
            var rows=new List<double[]>();
            foreach(int step in new[]{1,5,25})foreach(bool repeat in new[]{false,true})
            foreach(bool change in new[]{false,true}){
                var pads=new PlantarAfferents();var memory=pads.Changes;
                for(int block=0;block<4;block++)for(int side=0;side<2;side++)for(int mode=0;mode<4;mode++){
                    pads.Clear();long stamp=pads.Generation;
                    var series=BreathingFeet(pads,600);var input=new double[PlantarAfferents.Pads];
                    long before=memory.Completed;int opening=0;
                    ToeSequence.ChangeForecast.Estimate? frozen=null;
                    // Audit at 500 ms, while the 125 ms interval is in the ring.
                    var left=new HeatWaterBalance.FootDemand();var right=left;
                    for(int t=0;t<=600;t+=step){
                        double a=mode<2?.75:mode==2?.25:.5;
                        double b=mode==0?.75:.5;
                        double ramp=Life.Unit((t-300)/25.0);
                        // After two blocks, exchange the two held loads
                        // or undo the initial change. The opening is identical.
                        double finish=mode==0?.5:mode==3?.75:a;
                        double late=change&&block>=2?Life.Unit((t-375)/25.0):0;
                        for(int k=0;k<3;k++){
                            input[k+side*GripMemory.Pads]=a+(b-a)*ramp+(finish-b)*late;
                            input[k+(1-side)*GripMemory.Pads]=.25+.25*ramp;
                        }
                        double now=.001*t;
                        pads.Observe(now,input);
                        if(repeat)pads.Observe(now,input);
                        if(opening==0&&memory.Pending.HasValue){
                            frozen=memory.Pending;opening=t;
                            if(HeatWaterBalance.ForecastDemand(pads,stamp,opening,side).HasValue)
                                throw new Exception("Premature demand");
                        }
                        if(t>0&&t%100==0)series.Read(now);
                        if(t==500){
                            left=HeatWaterBalance.ForecastDemand(pads,stamp,opening,0).Value;
                            right=HeatWaterBalance.ForecastDemand(pads,stamp,opening,1).Value;
                        }
                    }
                    if(!frozen.HasValue||memory.Completed!=before+1||!memory.Last.Equals(frozen))
                        throw new Exception("Forecast clock");
                    var p=frozen.Value;var actual=memory.Observed;
                    var end=series.Read(.6);var body=end.Body;
                    if(HeatWaterBalance.ForecastDemand(pads,stamp-1,opening,0).HasValue||
                        HeatWaterBalance.ForecastDemand(pads,stamp,349,0).HasValue)
                        throw new Exception("Expired demand");
                    foreach(var q in new[]{left,right})if(q.Arrived+q.InTransit!=q.Emitted+q.CarriedIn)
                        throw new Exception("Carry mismatch");
                    if(actual.Left!=left.Emitted||actual.Right!=right.Emitted)throw new Exception("Forecast interval");
                    rows.Add(new[]{(double)step,repeat?1:0,change?1:0,block,side,mode,opening,p.Mask,p.Known?1:0,
                        p.Active.Left,p.Active.Right,p.Rising.Left,p.Rising.Right,p.Signed.Left,p.Signed.Right,
                        actual.Left,actual.Right,left.Cost(1,2,.5),right.Cost(1,2,.5),
                        left.CarriedIn,right.CarriedIn,left.InTransit,right.InTransit,
                        memory.Scored,memory.ActiveError,memory.RisingError,memory.SignedError,
                        end.Signals.Emissions+2*end.Signals.Arrivals+.5*end.Signals.Relays,
                        body.MetabolicJ.Value,body.StoredJ.Value,body.WaterChangeMg.Value,end.PendingBreathMg,
                        end.LeftDebtJ/ReserveUnit,end.RightDebtJ/ReserveUnit,p.Prior.Left,p.Prior.Right,
                        p.Adjusted.Left,p.Adjusted.Right,memory.AdjustedError});
                }
            }
            return rows.ToArray();
        }
        // The forecast sees only sensor activity, never the schedule.
        // Train on each completed event after scoring the original pair.
        static double[][] PairedDemandRows(){return DemandHistory(false);}
        static double[][] RecentDemandRows(){return DemandHistory(true);}
        static double[][] CombinedDemandRows(){return DemandHistory(true,true);}
        static double[][] ExpectedDemandRows(){return DemandHistory(true,true,true);}
        static double[][] MarginDemandRows(){return DemandHistory(true,true,true,true);}
        static double[][] DemandHistory(bool recovery,bool compare=false,bool estimate=false,bool margin=false){
            var lag=new HeatWaterBalance.RespiratoryLag(.1875,600);
            var rows=new List<double[]>();
            foreach(int step in new[]{1,25})foreach(bool repeat in new[]{false,true})
            for(int side=0;side<2;side++)for(int schedule=0;schedule<4;schedule++){
                var pads=new PlantarAfferents();var m=pads.Changes;
                for(int i=0;i<32;i++){
                    pads.Clear();
                    if(pads.LastDemand.HasValue||CareReading.DemandLine(pads)!="")throw new Exception("Stale bill");
                    int pair=(i%4)^(i/4%4);
                    bool high=pair>=2,raised=(pair&1)!=0;
                    bool increase=schedule==3?raised:high^(schedule==1&&i>=16||schedule==2&&i/4%2==1);
                    double held=high?.75:.50,initial=raised?.40:.25,finish=increase?.90:.10;
                    var series=BreathingFeet(pads,600);var input=new double[PlantarAfferents.Pads];
                    var frozen=default(ToeSequence.ChangeForecast.Estimate?);
                    var work=default(HeatWaterBalance.DemandMemory.Estimate?);
                    for(int t=0;t<=600;t+=step){
                        for(int k=0;k<3;k++){
                            input[k+side*GripMemory.Pads]=held;
                            input[k+(1-side)*GripMemory.Pads]=initial+.25*Life.Unit((t-300)/25.0)+
                                (finish-initial-.25)*Life.Unit((t-375)/25.0);
                        }
                        double now=t*.001;
                        pads.Observe(now,input);
                        if(repeat)pads.Observe(now,input);
                        if(t==350){frozen=m.Pending;work=pads.Work.Pending;}
                        if(t>0&&t%100==0)series.Read(now);
                    }
                    var end=series.Read(.60);var body=end.Body;
                    var p=frozen.Value;var bill=pads.LastDemand.Value;
                    var a=side==0?bill.Left:bill.Right;var b=side==0?bill.Right:bill.Left;
                    if(!m.Last.Equals(frozen)||m.Completed!=i+1||m.Scored!=i||p.Mask!=(2>>side)||
                        bill.EndMs!=(step==1?460:475)||m.Observed.Left!=bill.Left.Emitted||
                        m.Observed.Right!=bill.Right.Emitted||CareReading.DemandLine(pads).Length==0)
                        throw new Exception("Pair chronology");
                    var row=new[]{(double)step,repeat?1:0,side,schedule,i+1,held,initial,finish,bill.EndMs,
                        side==0?p.Prior.Left:p.Prior.Right,side==0?p.Prior.Right:p.Prior.Left,
                        side==0?p.Adjusted.Left:p.Adjusted.Right,side==0?p.Adjusted.Right:p.Adjusted.Left,
                        side==0?p.Paired.Left:p.Paired.Right,side==0?p.Paired.Right:p.Paired.Left,
                        a.Emitted,b.Emitted,a.Cost(1,2,.5),b.Cost(1,2,.5),b.CarriedIn,b.InTransit,
                        m.AdjustedError,m.PairedError,end.Signals.Emissions+2*end.Signals.Arrivals+.5*end.Signals.Relays,
                        body.MetabolicJ.Value,body.StoredJ.Value,body.WaterChangeMg.Value,end.PendingBreathMg,
                        (end.LeftDebtJ+end.RightDebtJ)/ReserveUnit};
                    if(!recovery){rows.Add(row);continue;}
                    // Both continuations start at the identical observed state.
                    // The first cuts all costs, the second keeps pending signals.
                    var quiet=series.ProjectQuiet(.60,600,false);var tail=series.ProjectQuiet(.60,600);
                    if(series.Read(.60)!=end||m.Completed!=i+1||!m.Last.Equals(frozen)||
                        quiet.LeftDebtJ!=0||quiet.RightDebtJ!=0||tail.LeftDebtJ!=0||tail.RightDebtJ!=0)
                        throw new Exception("Recovery touched the input or ended too early");
                    Array.Resize(ref row,45);
                    row[29]=side==0?p.Recent.Left:p.Recent.Right;
                    row[30]=side==0?p.Recent.Right:p.Recent.Left;
                    row[31]=m.RecentError;
                    row[32]=(side==0?end.LeftDebtJ:end.RightDebtJ)/ReserveUnit;
                    row[33]=(side==0?end.RightDebtJ:end.LeftDebtJ)/ReserveUnit;
                    row[34]=quiet.FullAgainMs.Value;row[35]=quiet.Body.MetabolicJ.Value;
                    row[36]=quiet.Body.StoredJ.Value;row[37]=quiet.Body.WaterChangeMg.Value;
                    row[38]=quiet.PendingBreathMg;row[39]=tail.FullAgainMs.Value;
                    row[40]=tail.Body.MetabolicJ.Value;row[41]=tail.Body.StoredJ.Value;
                    row[42]=tail.Body.WaterChangeMg.Value;row[43]=tail.PendingBreathMg;
                    row[44]=tail.Signals.Emissions+2*tail.Signals.Arrivals+.5*tail.Signals.Relays;
                    if(compare){
                        Array.Resize(ref row,55);
                        row[45]=p.RecentWeight;
                        row[46]=side==0?p.Combined.Left:p.Combined.Right;
                        row[47]=side==0?p.Combined.Right:p.Combined.Left;
                        row[48]=m.CombinedError;
                        // No new emissions. Count the last incoming impulses,
                        // then start the decay clock when both stores are full.
                        int full=(int)tail.FullAgainMs.Value;
                        var topped=series.ProjectQuiet(.60,full-600);
                        double start=topped.PendingBreathMg;
                        double released=lag.ReleasedWithoutInput(start,1200-full);
                        row[49]=start;row[50]=released;
                        row[51]=topped.Body.WaterChangeMg.Value;
                        row[52]=topped.Body.StoredJ.Value;
                        row[53]=start-lag.ReleasedWithoutInput(start,831);
                        row[54]=start-lag.ReleasedWithoutInput(start,832);
                        if(series.Read(.60)!=end||topped.LeftDebtJ!=0||topped.RightDebtJ!=0||
                            !NearToe(tail.PendingBreathMg,start-released)||
                            !NearToe(row[42],row[51]-released)||
                            !NearToe(row[41],row[52]+.00075*(1200-full)-2*released))
                            throw new Exception("Recovery after top up");
                    }
                    if(estimate){
                        var fixedCost=work.Value;
                        var u=side==0?fixedCost.Left:fixedCost.Right;
                        var v=side==0?fixedCost.Right:fixedCost.Left;
                        if(!pads.Work.Last.Equals(work)||pads.Work.Pending.HasValue||fixedCost.Mask!=p.Mask||
                            fixedCost.Start+125!=bill.EndMs||fixedCost.Generation!=pads.Generation||
                            u.Incoming!=a.CarriedIn||v.Incoming!=b.CarriedIn||fixedCost.Known!=(i>0)||
                            CareReading.DemandLine(pads).Contains("beklenen maliyet")!=(i>0))
                            throw new Exception("Expected work chronology");
                        Array.Resize(ref row,67);
                        row[55]=u.Incoming;row[56]=a.InTransit;row[57]=a.Relayed;row[58]=b.Relayed;
                        row[59]=u.Baseline;row[60]=v.Baseline;
                        row[61]=u.EmissionOnly;row[62]=v.EmissionOnly;
                        row[63]=u.WithIncoming;row[64]=v.WithIncoming;
                        row[65]=u.Expected;row[66]=v.Expected;
                        if(margin){
                            Array.Resize(ref row,73);
                            row[67]=fixedCost.EarlierErrors;
                            row[68]=fixedCost.Allowance??-1;
                            row[69]=fixedCost.Known?fixedCost.Shortfall(bill):-1;
                            row[70]=row[68]<0?-1:row[69]>row[68]?1:0;
                            row[71]=row[68]<0?-1:u.Expected+row[68];
                            row[72]=row[68]<0?-1:v.Expected+row[68];
                            if(CareReading.DemandLine(pads).Contains("hata payı")!=fixedCost.Allowance.HasValue)
                                throw new Exception("Unavailable history");
                        }
                    }
                    rows.Add(row);
                }
            }
            return rows.ToArray();
        }
        static void MarginDemandChecks(){
            var rows=MarginDemandRows();int[] misses=new int[4];double[] mean=new double[4];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int begin=i-i%32;
                var list=new List<double>();
                for(int j=begin+1;j<i;j++){
                    var a=rows[j];
                    list.Add(Math.Max(0,Math.Max(a[17]-a[65],a[18]-a[66])));
                }
                list.Sort();
                int index=(int)Math.Ceiling(.8*(list.Count+1))-1;
                double extra=index<list.Count?Math.Ceiling(2*list[index])*.5:-1;
                if(r[67]!=list.Count||r[68]!=extra||(r[69]<0)!=(i==begin)||
                    (r[70]<0)!=(i-begin<5))throw new Exception("Order statistic");
                for(int j=67;j<r.Length;j++)if(!NearToe(r[j],rows[i%128+i/512*512][j]))
                    throw new Exception("Paired margin symmetry");
                if(extra<0)continue;
                if(r[70]!=(r[17]>r[71]||r[18]>r[72]?1:0))
                    throw new Exception("Cancellation across feet");
                if(i<128&&i-begin>=16){
                    int schedule=i/32;
                    misses[schedule]+=(int)r[70];mean[schedule]+=extra/16;
                }
            }
            Check(rows.Length==1024&&rows[4][68]<0&&rows[5][67]==4&&rows[5][68]>=0,
                "Hata payı dört eski karşılaştırma tamamlanınca açılıyor, yeni sonuca bakmadan hesaplanıyor");
            Check(misses[0]==1&&misses[1]==4&&misses[2]==0&&misses[3]==0&&
                mean[0]==20.09375&&mean[1]==50.4375&&mean[2]==79.625&&mean[3]==3.5,
                "İlişki tersine döndüğünde iki ayaktan en az birinde eski hata payı aşılabiliyor");
            var p=new HeatWaterBalance.DemandMemory.Estimate{
                Left=new HeatWaterBalance.DemandMemory.FootEstimate{Expected=100},
                Right=new HeatWaterBalance.DemandMemory.FootEstimate{Expected=10}};
            Check(p.Shortfall(new HeatWaterBalance.ChangeDemand{
                Left=new HeatWaterBalance.FootDemand{Emitted=60},
                Right=new HeatWaterBalance.FootDemand{Emitted=15}})==5,
                "Bir taraftaki fazla tahmin öteki taraftaki eksiği kapatmıyor");
        }
        static void ExpectedDemandChecks(){
            MarginDemandChecks();
            var rows=ExpectedDemandRows();int carry=0,depart=0;double missing=0,known=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int begin=i-i%32;
                for(int f=0;f<2;f++){
                    double incoming=r[f==0?55:19],outgoing=r[f==0?56:20];
                    if(!NearToe(3*r[15+f]+2*(incoming-outgoing)+.5*r[57+f],r[17+f]))
                        throw new Exception("Charge identity");
                    if(incoming>0)carry++;
                    if(outgoing>0)depart++;
                    if(i==begin)continue;
                    double prior=0,extra=0;
                    for(int j=begin;j<i;j++){
                        var a=rows[j];
                        prior+=a[17+f];
                        extra+=a[17+f]-3*a[15+f]-2*a[f==0?55:19];
                    }
                    if(!NearToe(r[59+f],prior/(i-begin))||!NearToe(r[61+f],3*r[46+f])||
                        !NearToe(r[63+f],r[61+f]+2*incoming)||
                        !NearToe(r[65+f],Math.Max(2*incoming,r[63+f]+extra/(i-begin))))
                        throw new Exception("Future cost leak");
                }
                for(int j=55;j<67;j++)if(!NearToe(r[j],rows[i%128+i/512*512][j]))
                    throw new Exception("Cost symmetry");
                if(i>=112&&i<128){
                    missing+=Math.Abs(r[62]-r[18]);known+=Math.Abs(r[66]-r[18]);
                }
            }
            Check(rows.Length==1024&&carry>0&&depart>0&&rows[512][19]==3&&rows[0][19]==0,
                "Ölçüm kapanırken yoldaki sinyallerin sonraki maliyeti, gelecek basıncı okumadan ayrılıyor");
            Check(Math.Abs(missing/16-9.750236435)<1e-8&&Math.Abs(known/16-.613459721)<1e-8,
                "Aynı örüntünün eski iletim ve ara nöron hataları yalnızca bir sonraki tahmine katılıyor");
            var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
            for(int t=0;t<=420;t++){
                input[0]=input[1]=input[2]=.25+.25*Life.Unit((t-300)/25.0);
                pads.Observe(t*.001,input);
            }
            if(!pads.Work.Pending.HasValue)throw new Exception("No cost prediction");
            pads.Clear();
            Check(!pads.Work.Pending.HasValue&&!pads.Work.Last.HasValue&&pads.Changes.Completed==0,
                "Kesilen tahmin son maliyet olarak saklanmıyor");
        }
        static void CombinedDemandChecks(){
            ExpectedDemandChecks();
            var rows=CombinedDemandRows();
            int different=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int begin=i-i%32;
                // Batch fit using only predictions from earlier events.
                double top=.5,bottom=1;
                for(int j=begin+1;j<i;j++)for(int k=0;k<2;k++){
                    var earlier=rows[j];double delta=earlier[29+k]-earlier[13+k];
                    top+=delta*(earlier[15+k]-earlier[13+k]);bottom+=delta*delta;
                }
                double weight=Math.Max(0,Math.Min(1,top/bottom));
                if(!NearToe(r[45],weight)||!NearToe(r[46],(1-weight)*r[13]+weight*r[29])||
                    !NearToe(r[47],(1-weight)*r[14]+weight*r[30]))throw new Exception("Prediction leaked");
                for(int j=45;j<r.Length;j++)if(!NearToe(r[j],rows[i%128+i/512*512][j]))
                    throw new Exception("Frame or side altered estimate");
                if(r[53]<=.25*r[49]||r[54]>.25*r[49])throw new Exception("Residual water");
                if(r[34]!=600+Math.Ceiling((4*Math.Min(r[32],r[33])+8*Math.Max(r[32],r[33]))/9))
                    throw new Exception("Time to full");
                if(r[39]>r[34])different++;
            }
            Check(rows.Length==1024&&rows[31][45]==0&&rows[63][45]==1&&rows[95][45]==0&&
                NearToe(rows[127][45],.341189911302),
                "İki tahminin payı tamamlanmış eski hatalardan öğreniliyor, sonucun kendisi payını belirlemiyor");
            Check(different==1024&&rows[1][39]==821&&rows[68][39]==1008&&rows[1][49]>0,
                "Sinyaller depoların dolmasını geciktiriyor, depolar dolduğunda solunum etkisi sürebiliyor");
            var instant=new HeatWaterBalance.RespiratoryLag(.1875,0);
            var slow=new HeatWaterBalance.RespiratoryLag(.1875,1e18);
            Check(instant.ReleasedWithoutInput(2,0)==0&&instant.ReleasedWithoutInput(2,1)==2&&
                NearToe(slow.ReleasedWithoutInput(1e9,1000000000),.9999999995),
                "Solunum gecikmesi yokken ilk adımda tüm miktar çıkıyor, çok uzun gecikmede küçük akış korunuyor");
        }
        static void RecentDemandChecks(){
            CombinedDemandChecks();
            var rows=RecentDemandRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int origin=i%128+i/512*512;
                for(int j=3;j<r.Length;j++)if(!NearToe(r[j],rows[origin][j]))throw new Exception("Recent symmetry");
                if(!NearToe(r[32]+r[33],r[28])||!NearToe(r[25]-2*r[26]-.45,r[23]/4096)||
                    !NearToe(r[36]-2*r[37]-.90,r[23]/4096)||!NearToe(r[41]-2*r[42]-.90,r[44]/4096)||
                    !NearToe(r[35]-2.4,r[23]/3072)||!NearToe(r[40]-2.4,r[44]/3072)||
                    !NearToe(r[37],r[38]-(r[35]-2.4)/16)||!NearToe(r[42],r[43]-(r[40]-2.4)/16)||
                    r[44]<r[23]||r[39]<r[34])throw new Exception("Recovery closure");
            }
            Check(rows.Length==1024&&rows[1][5]==rows[68][5]&&rows[1][6]==rows[68][6]&&
                rows[1][7]==.1&&rows[68][7]==.9&&rows[1][34]==815&&rows[68][34]==998&&NearToe(rows[1][26],rows[68][26])&&
                NearToe(rows[1][37],-.0036025020061764)&&NearToe(rows[68][37],.0003915759392567),
                "Aynı ilk su dengesi farklı enerji açıklarını saklayabiliyor, iki ayrı devamda ısı ve su hesabı kapanıyor");
            int tested=0;
            foreach(bool duplicate in new[]{false,true}){
                var memory=new ToeSequence.ChangeForecast();
                for(int i=0;i<=12;i++){
                    int x=(i&2),z=duplicate?3*x+7:(i&1)*2;
                    var prior=new ToeSequence.ChangeForecast.Pair{Left=x,Right=z};
                    if(i>0&&i%4==0){
                        var probe=new ToeSequence.ChangeForecast.Pair{Left=2,Right=duplicate?13:2};
                        for(int k=0;k<250;k++)memory.Tick(0,true,0,0);
                        memory.Tick(1,true,0,0,probe);
                        var before=memory.Pending.Value;
                        for(int k=0;k<124;k++)memory.Tick(0,true,99,99);
                        memory.Interrupt();
                        for(int k=0;k<250;k++)memory.Tick(0,true,0,0);
                        memory.Tick(8,true,0,0,probe);
                        for(int k=0;k<125;k++)memory.Tick(0,true,0,4);
                        for(int k=0;k<250;k++)memory.Tick(0,true,0,0);
                        memory.Tick(1,true,0,0,probe);
                        if(!memory.Pending.Value.Equals(before))throw new Exception("Unrelated pattern aged a trace");
                        var p=before.Recent.Left;
                        if(!duplicate&&!NearToe(p,new[]{3.556424679284,1.440584753601,.773504533998}[i/4-1])||
                            duplicate&&i==8&&!NearToe(p,1.432395275775))throw new Exception("Weighted moments");
                        tested++;memory.Interrupt();
                        if(i==12)break;
                    }
                    for(int k=0;k<250;k++)memory.Tick(0,true,0,0);
                    memory.Tick(1,true,0,0,prior);
                    int y=2*(duplicate?x:z);
                    for(int k=0;k<125;k++)memory.Tick(0,true,k==0?(i<4?y:4-y):0,0);
                }
            }
            Check(tested==6,"Yarım kalan pencere ve başka bir basınç örüntüsü eşleşen deneyimlerin ağırlığını azaltmıyor");
            Check(rows[63][31]<rows[63][22]&&rows[575][31]<rows[575][22]&&rows[31][31]>rows[31][22],
                "Yeni deneyimi öne almak tersine dönen ilişkide hatayı düşürürken sabit ilişkide artırabiliyor");
        }
        static void PairedDemandChecks(){
            RecentDemandChecks();
            var rows=PairedDemandRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                int origin=i%128+i/512*512;
                for(int j=3;j<r.Length;j++)if(!NearToe(r[j],rows[origin][j]))throw new Exception("Pair symmetry");
                if(!NearToe((r[23]-r[28])/.75/4096+1.2,r[24]))throw new Exception("Pair reserve");
            }
            Check(rows.Length==1024&&rows[31][22]<rows[31][21]&&rows[63][22]>rows[31][22]&&
                rows[543][22]<rows[543][21]&&rows[31][4]==32,
                "Sabit ilişkide karşı ayak ek bilgi veriyor, ilişki tersine döndüğünde hata artıyor");
            Check(rows[2][16]==84&&rows[3][16]==84&&rows[2][18]==268&&rows[3][18]==261&&
                NearToe(rows[1][26],.016366706492)&&NearToe(rows[3][25],.875197824892),
                "Aynı sayıda yeni atım farklı varış ve ara nöron maliyetleriyle eşleşebiliyor");
            int controls=0;
            for(int test=0;test<3;test++){
                var m=new ToeSequence.ChangeForecast();
                int n=test<2?2:4;
                for(int i=0;i<=n;i++){
                    int x=(i==n||i%2==1)?2:0,z=test==0?x:test==1?9:i>=2?2:0;
                    var prior=new ToeSequence.ChangeForecast.Pair{Left=x+1000,Right=z+2000};
                    for(int k=0;k<250;k++)m.Tick(0,true,0,0);
                    m.Tick(1,true,0,0,prior);
                    if(i==n)break;
                    for(int k=0;k<125;k++)m.Tick(0,true,k==0?2*z:0,0);
                }
                var p=m.Pending.Value;
                if(test<2&&p.Adjusted.Left!=p.Paired.Left||test==0&&!NearToe(p.Paired.Left,10.0/3)||
                    test==2&&(!NearToe(p.Adjusted.Left,2)||!NearToe(p.Paired.Left,3.6)))
                    throw new Exception("Redundant opposite signal");
                controls++;
            }
            Check(controls==3,"Diğer ayaktaki sabit veya yinelenen bilgi aynı sinyalin ikinci kez öğrenilmesine yol açmıyor");
        }
        static void SignedDemandChecks(){
            PairedDemandChecks();
            var rows=SignedDemandRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(r[1]==1)for(int j=2;j<r.Length;j++)if(!NearToe(r[j],rows[i-64][j]))
                    throw new Exception("Duplicate packet");
                if(r[3]<2&&r[2]==1)for(int j=3;j<r.Length;j++)if(!NearToe(r[j],rows[i-32][j]))
                    throw new Exception("Late change");
                if(!NearToe((r[27]-r[32]-r[33])/.75/4096+1.2,r[28]))throw new Exception("Reserve balance");
            }
            Check(rows.Length==384&&rows[0][6]==335&&rows[1][6]==335&&rows[0][17]==164.5&&rows[1][17]==170&&
                rows[256][6]==350&&rows[256][17]==171&&rows[257][17]==154,
                "Ölçüm sınırı ileri kayınca sonraki 125 ms içindeki duyu maliyetlerinin sırası değişebiliyor");
            Check(rows[0][27]==1350.5&&rows[1][27]==1313.5&&NearToe(rows[0][29],.812165818261483)&&
                NearToe(rows[1][29],.803132615136483)&&NearToe(rows[0][30],.016226952099492)&&
                NearToe(rows[0][30],rows[1][30])&&NearToe(rows[0][32]-rows[1][32],37),
                "Aynı metabolik girdi ve su değişiminde farklı duyu maliyeti yerel enerji açığında kalabiliyor");
            Check(rows[31][23]==27&&NearToe(rows[31][26],1.92804232804233)&&
                NearToe(rows[31][38],.455658804485588)&&NearToe(rows[287][38],rows[31][38])&&
                rows[3][36]==54&&rows[3][15]==42&&rows[63][38]>rows[31][38],
                "Önceki tonik atımlar yalnız geçmiş verilerle öğreniliyor, sonradan değişen yük tahmini zorlaştırıyor");
            var trace=new PlantarAfferents();var load=new double[PlantarAfferents.Pads];
            for(int i=0;i<3;i++){load[i]=.75;load[GripMemory.Pads+i]=.25;}
            foreach(double t in new[]{0,.1,.2,.2999994})trace.Observe(t,load);
            int prior=0;
            for(int t=175;t<=299;t++)prior+=trace.ReleaseTick(t,1,0).Emitted;
            for(int i=0;i<3;i++)load[GripMemory.Pads+i]=1;
            trace.Observe(.4249996,load);
            Check(trace.ElapsedMs==425&&trace.Changes.Pending.HasValue&&prior>0&&
                trace.Changes.Pending.Value.Prior.Right==prior,
                "Saat toleransıyla 126 adım süren ilk ölçüm önceki tonik sayımı değiştirmiyor");
            var m=new ToeSequence.ChangeForecast();
            for(int i=0;i<3;i++){
                m.Interrupt();
                for(int k=0;k<250;k++)m.Tick(0,true,0,0);
                m.Tick(1,false,17,20);m.Tick(8,true,11,11);
                if(!m.Pending.HasValue||m.Pending.Value.Mask!=9||m.Pending.Value.Known!=(i==2))
                    throw new Exception("Opening group");
                for(int k=1;k<=124;k++)m.Tick(0,false,k==1?3:0,0);
                if(i==0)continue;
                m.Tick(0,false,0,2);m.Tick(0,true,90,90);
            }
            Check(m.Completed==2&&m.Scored==1&&m.Observed.Left==3&&m.Observed.Right==2&&
                m.SignedError==0&&CareReading.ChangeLine(m).Length>0,
                "Kesilen tahmin öğrenilmiyor, açılış ölçümü ve 126. ms dışarıda kalıyor, iki ayak birlikte değerlendiriliyor");
        }
        static void PressureShiftChecks(){
            SignedDemandChecks();
            var rows=PressureShiftRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];double input=(r[8]-r[9]-r[10])/.75;
                if(r[3]!=r[4]||!NearToe(r[11],2+input/4096)||!NearToe(r[13],r[14]-input/65536)||
                    !NearToe(r[12],.75+(.625*input+r[9]+r[10])/4096+2*r[14]))throw new Exception("Flux conservation");
                for(int j=1;j<16;j++)if(!NearToe(r[j],rows[i%12][j]))throw new Exception("Left-right symmetry");
            }
            Check(rows.Length==24&&rows[0][3]==0&&rows[3][3]==15&&rows[5][3]==9&&rows[3][5]==435&&
                rows[5][7]==168&&rows[3][8]==2179&&rows[5][8]==2138&&rows[6][8]==2216&&rows[8][8]==2249,
                "Toplam basınç sabitken daha yavaş yük aktarımı küçük değişimde maliyeti azaltıp büyük değişimde artırabiliyor");
            Check(rows[9][8]==rows[10][8]&&rows[9][10]==619.1875&&rows[10][10]==614.4375&&
                NearToe(rows[9][12],1.27999443828)&&NearToe(rows[10][13],.013266917307),
                "İki ayağın toplam tüketimi aynı olsa bile yerel enerji açığı, ısı ve su değişimi farklı olabiliyor");
        }
        static void PressureReleaseChecks(){
            PressureShiftChecks();
            var rows=PressureReleaseRows();
            for(int i=0;i<24;i++)for(int j=2;j<17;j++)
                if(!NearToe(rows[i][j],rows[i<12?i+36:i+12][j]))throw new Exception("Pressure reflection");
            var a=rows[4];var b=rows[16];
            Check(rows.Length==48&&a[4]==111&&a[5]==114&&a[6]==55&&a[7]==520&&
                a[8]==945&&b[8]==950&&a[15]==694&&b[15]==690&&a[10]-a[16]==355&&
                NearToe(a[11],2.494266463877)&&NearToe(b[12],-.022951518587),
                "Basıncın kalkması yeni sinyal üretiyor, tüm atımların sustuğu varsayımından farklı bir toparlanma veriyor");
            Check(rows[8][7]==596&&rows[9][7]==599&&rows[8][10]==rows[9][10]&&
                NearToe(rows[8][13]-rows[9][13],.0000911865234375),
                "Aynı enerji maliyetinde bile basıncın çözülme süresi ısı integralini etkileyebiliyor");
        }
        static void QuietTailChecks(){
            PressureReleaseChecks();
            var rows=QuietTailRows();int extra=0,matched=0;
            foreach(var r in rows){
                if(r[4]==400&&r[5]==1){
                    bool same=r[0]==r[1];
                    if(r[9]!=3||r[10]!=11||r[11]!=419||r[12]!=(same?694:690))
                        throw new Exception("Residual impulses");
                    extra++;
                }else if(r[9]!=0||r[10]!=0)throw new Exception("Unobserved arrivals");
                if(NearToe(r[17],r[19])&&NearToe(r[16],r[20]))matched++;
                if(r[3]>0&&!NearToe(r[13]*Math.Exp((r[12]-3000)/r[3]),r[14]))
                    throw new Exception("Lost breathing tail");
            }
            Check(rows.Length==144&&extra==24&&matched==80&&NearToe(rows[7][13],.03151202475041)&&
                NearToe(rows[7][16],2.42092611504767)&&NearToe(rows[7][18],1.934208034800),
                "Yeni sinyal çıkmasa da üç atım ulaşıyor ve on bir röle atımı daha oluşuyor");
            Check(rows[6][12]==688&&rows[7][12]==694&&rows[42][12]==680&&rows[43][12]==690&&
                rows[7][14]>0&&rows[7][14]<rows[7][13],
                "Ayak depoları dolduğunda bekleyen solunum kaybı sürüyor, öngörüler gözlem akışını değiştirmiyor");
        }
        static void BreathingChecks(){
            QuietTailChecks();
            var rows=BreathingRows();var a=rows[719];var b=rows[1439];
            Check(rows.Length==2880&&NearToe(b[7],.008705244230261)&&NearToe(b[9],2.794957688981)&&
                NearToe(b[10],-.044049475822)&&NearToe(b[13],1.315318364463)&&
                b[13]>a[13]&&b[12]<a[12]&&NearToe(rows[1436][13],2.994),
                "Aynı basınç aralığında su açığı daha uzun sürerken zaman boyunca toplam açık küçülebiliyor");
            var response=new HeatWaterBalance.RespiratoryLag(.1875,600);
            double pending=0;var f=SensoryFlux();int refused=0;
            try{response.Step(f,.5,ref pending);}catch(ArgumentException){refused++;}
            try{new HeatWaterBalance.RespiratoryLag(.1,double.NaN);}catch(ArgumentException){refused++;}
            f.EvaporationMgPerSec=null;f.SkinMgPerSec=.1;
            var unknown=response.Step(f,.5,ref pending);
            Check(refused==2&&pending>0&&pending<.09375&&!unknown.RespiratoryMgPerSec.HasValue,
                "Bilinmeyen solunum kaybı sıfır sayılmıyor, aynı kayıp toplam ve bileşen olarak eklenmiyor");
        }
        static void TimedFluxChecks(){
            BreathingChecks();
            var rows=TimedFluxRows();
            for(int i=177;i<rows.Length;i+=180){
                var a=rows[i];
                for(int j=0;j<3;j++){
                    var b=rows[i+j];
                    if(!NearToe(a[7],b[7])||!NearToe(a[8],b[8])||!NearToe(b[5],.8125)||
                        !NearToe(b[10]-a[10],.125*j)||b[14]!=0||j>0&&b[12]>1e-9)
                        throw new Exception("Flux timing");
                }
            }
            var p=rows[717];var q=rows[897];
            Check(rows.Length==2160&&NearToe(p[9],q[9])&&NearToe(p[12],1.15605555555556)&&
                NearToe(q[12],1.13975)&&NearToe(q[11],.007323760350545)&&NearToe(p[13],.882897206250226),
                "Aynı su kaybı ve aynı en düşük su dengesi, ısı artışıyla çakışan sürenin aynı olmasını gerektirmiyor");
        }
        static void CloseFootChecks(){
            TimedFluxChecks();
            var rows=CloseFootRows();
            var costs=new[]{2222.5,2333.5,2392,2536,2593,2593};
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];double charged=r[17]+2*r[18]+.5*r[19];
                if(!(Math.Abs(charged-r[6]-r[7]-.75*r[8])<1e-7))throw new Exception("Signal accounting");
                if(r[3]==3000&&(charged!=costs[i/120%6]||r[14]<=r[13]||
                    !NearToe(r[10],2.25+charged/3072)||!NearToe(r[11],charged/24576)))
                    throw new Exception("Reserve conversion");
            }
            var shortGap=rows[1199];var longer=rows[1319];
            Check(rows.Length==2880&&shortGap[5]==1197.5&&longer[5]==1156.25&&
                NearToe(shortGap[16],1116.553875)&&NearToe(longer[16],1107.4834375)&&
                shortGap[13]==796&&longer[13]==898&&rows[1439][13]==1199,
                "Daha az toplam enerji harcayan 200 ms aralıklı dizi, 300 ms aralıklı diziden daha büyük yerel rezerv gerektiriyor");
            var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
            var single=OngoingFeet(pads,4096,.5,true);var blocks=OngoingFeet(pads,4096,.5,true);
            HeatWaterBalance.FootBalance first=null;
            for(int t=0;t<=1000;t++){
                SteadyFootInput(pads,0,1,t,input,true,100);
                if(t==0)continue;
                var state=single.Read(.001*t);
                if(t%250!=0)continue;
                var block=blocks.Read(.001*t);
                if(t==250)first=block;
                if(block!=blocks.Read(.001*t)||block.Signals.Emissions!=state.Signals.Emissions||
                    block.Signals.Arrivals!=state.Signals.Arrivals||block.Signals.Relays!=state.Signals.Relays)
                    throw new Exception("Signal totals changed on read");
            }
            Check(first.Signals.Emissions==rows[9][17]&&blocks.Read(1).Signals.Emissions==696&&
                blocks.Read(1).Signals.Relays==269,"Eski aralıkların sinyal sayıları sık veya seyrek okumada değişmiyor");
        }
        static void RepeatFootChecks(){
            CloseFootChecks();
            var rows=RepeatFootRows();int complete=0;
            for(int i=0;i<rows.Length/2;i++){
                var a=rows[i];int opposite=(1-(int)a[1])*600+1200+i%600;
                var b=rows[opposite];
                if(!NearToe(a[15],b[16])||!NearToe(a[16],b[15])||a[14]!=b[14]||
                    !NearToe(a[12],b[12]))throw new Exception("Mirrored debt");
                if(a[3]!=3000)continue;
                if(a[13]!=a[2]+599||a[14]<a[13]||a[6]+a[7]!=0||
                    !NearToe(a[10],3.09407552083333)||!NearToe(a[11],.105509440104167))
                    throw new Exception("Repeated signal budget");
                complete++;
            }
            Check(rows.Length==2400&&complete==10&&rows[119][14]==1973&&rows[239][14]==1973&&
                NearToe(rows[119][16],691.09325)&&NearToe(rows[239][16],531.31125)&&
                NearToe(rows[719][16],872.822125)&&NearToe(rows[719][5],882.9375),
                "İki yük dizisinde toplam tüketim ve son dolum aynı kalırken yerel enerji açığının zaman integrali değişebiliyor");
        }
        static void ReleasedFootChecks(){
            RepeatFootChecks();
            var rows=ReleasedFootRows();
            var left=rows[169];var right=rows[469];
            Check(rows.Length==1200&&left[16]==599&&right[16]==599&&left[17]==1187&&
                right[17]==-1&&rows[470][17]==1256&&NearToe(right[7],5.8125)&&
                NearToe(left[12],.993936075846355)&&NearToe(right[12],.992250419616700)&&
                NearToe(left[11],.062357584635)&&NearToe(right[9],2.996968587240),
                "Son bası 480 ms, son gider 599 ms, tam dolum yükün tarafına göre 1187 veya 1256 ms");
            var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
            var everyTick=OngoingFeet(pads,4096,.5,true);var blocks=OngoingFeet(pads,4096,.5,true);
            for(int t=0;t<=1750;t++){
                if(t<=1500)SteadyFootInput(pads,0,1,t,input,true);
                else{
                    input[GripMemory.Pads]=.4;
                    pads.Observe(t*.001,input);
                }
                if(t==0)continue;
                var state=everyTick.Read(.001*t);
                if(t%250!=0)continue;
                var block=blocks.Read(.001*t);
                if(block.LeftDebtAreaJs!=state.LeftDebtAreaJs||block.RightDebtAreaJs!=state.RightDebtAreaJs||
                    block.FullAgainMs!=state.FullAgainMs||block.LastDrawMs!=state.LastDrawMs||
                    block.Body.StoredJ!=state.Body.StoredJ||block.Body.HeatAreaJs!=state.Body.HeatAreaJs||
                    block.Body.WaterChangeMg!=state.Body.WaterChangeMg)throw new Exception("Recharge partition");
                if(t==1500&&block.FullAgainMs!=1256)throw new Exception("Recovery not carried");
            }
            var end=blocks.Read(1.75);
            Check(end.LastDrawMs>1500&&!end.FullAgainMs.HasValue,
                "Seyrek ve sık okuma aynı dolum anını veriyor, yeni tüketim önceki dolum anını geçersiz kılıyor");
        }
        static void UnloadingChecks(){
            ReleasedFootChecks();
            var rows=UnloadingRows();
            var previous=SteadyFootRows();
            var minimum=new double[5];
            for(int i=0;i<rows.Length;i++){
                var a=rows[i];var b=previous[i];
                double extra=a[13]+2*a[14]+.5*a[15];
                double cost=a[6]+a[7]+.75*a[8];
                if(!NearToe(cost-extra,b[6]+b[7]+.75*b[8])||
                    (a[3]==1250&&!(Math.Abs(cost-2263)<1e-8)))throw new Exception("Unloading cost");
                int k=(int)(4*a[2]);minimum[k]=Math.Max(minimum[k],2*Math.Max(a[4],a[5]));
            }
            var left=rows[149];var right=rows[399];
            Check(rows.Length==1000&&left[13]==117&&left[14]==117&&left[15]==45&&
                NearToe(left[12],1.062281239827472)&&NearToe(right[12],1.059526359558105)&&
                NearToe(right[11],.062121073405)&&NearToe(left[10],1.627848307292),
                "Bası azalmasının duyusal maliyeti yük kalktıktan sonra da enerji, ısı ve su hesabına giriyor");
            var expected=new[]{1956.0,1667,1626.125,1625,1625};
            for(int k=0;k<5;k++)if(!NearToe(minimum[k],expected[k]))throw new Exception("Unloading minimum");
            var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
            var exact=OngoingFeet(pads,1956,0,true);var small=OngoingFeet(pads,1955.5,0,true);
            for(int t=0;t<=1250;t++){
                SteadyFootInput(pads,0,1,t,input);
                if(t%250!=0||t==0)continue;
                if(exact.Read(.001*t)==null||(small.Read(.001*t)!=null)!=(t<1250))throw new Exception("Inventory boundary");
            }
            Check(small.Read(1.25)==null&&exact.Read(1.25)!=null,"Üç duyu kanalının aynı andaki tüketimi yerel kapasite tam sınırında doğrulanıyor");
        }
        static void ContinuingLoadChecks(){
            UnloadingChecks();
            var rows=SteadyFootRows();
            var a=rows[149];var b=rows[399];
            Check(rows.Length==1000&&NearToe(a[6],310.375)&&NearToe(b[7],425.0625)&&
                NearToe(a[12],.991144210815431)&&NearToe(b[12],.987040875752767)&&
                NearToe(a[9],3.014038085938)&&NearToe(b[11],.059588114421),
                "Sürekli bası önceki enerji açığıyla sürüyor, iki ayağın ısı ve su geçmişi korunuyor");
            var pads=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
            var frequent=OngoingFeet(pads,1600,.5);var sparse=OngoingFeet(pads,1600,.5);
            var missed=OngoingFeet(pads,1600,.5);var small=OngoingFeet(pads,1024,.5);
            HeatWaterBalance.FootBalance before=null;
            for(int t=0;t<=1250;t++){
                SteadyFootInput(pads,0,1,t,input);
                double now=t*.001;
                if(t==0)continue;
                var current=frequent.Read(now);
                if(t%250==0){
                    var block=sparse.Read(now);
                    if(block.Body.HeatAreaJs!=current.Body.HeatAreaJs||block.RightDebtJ!=current.RightDebtJ)
                        throw new Exception("Polling changed load");
                }
                if(t==500)before=current;
                if((small.Read(now)==null)!=(t>=539))throw new Exception("Reserve limit "+t);
                if(t>250&&missed.Read(now)!=null)throw new Exception("Missing samples");
            }
            if(!NearToe(before.RightDebtJ/ReserveUnit,502.5)||frequent.Read(2)!=null)
                throw new Exception("Expired or modified history");
            pads.Clear();
            if(sparse.Read(1.25)!=null)throw new Exception("Stale after reset");
            for(int t=0;t<=100;t++)SteadyFootInput(pads,0,1,t,input);
            Check(NearToe(sparse.Read(.1).Body.Seconds,.1)&&small.Read(.1)!=null&&missed.Read(.1)!=null,
                "Sayaç tekrarları, atlanan örnekler ve kapasite kaybı geçmişe sahte toparlanma eklemiyor");
        }
        static double[][] ResponseRows(){return Responses(false);}
        static double[][] SharedLoadRows(){return Responses(true);}
        static double[][] CueHistoryRows(){return Responses(true,true);}
        static double[][] Responses(bool shared,bool cues=false){
            var rows=new List<double[]>();
            for(int mode=0;mode<(cues?5:shared?4:3);mode++)for(int side=0;side<2;side++){
                var m=new ToeSequence.AcrossFeet();
                for(int pass=0;pass<12;pass++)for(int mask=1;mask<=15;mask++)for(int j=0;j<4;j++){
                    int load=(j+pass)%4;
                    bool present=(mode==3||(mode==4&&pass>=6)) ? mask%2==1 : mode==0||((load==0||load==3)^(mode==2&&pass>=6));
                    int bits=present?1<<((mask+load)%4):0;
                    AcrossExample(m,side,mask,load,bits);
                    var e=m.LastResponse.Value;
                    var row=new[]{(double)mode,side,pass+1,mask,load,bits,e.Any,e.LoadedAny,
                        e.Joint,e.LoadedJoint,e.Conditional,m.KnownWindows,m.QuietWindows,
                        e.LongProbability,e.ShortProbability,e.ShortWeight,e.MixedProbability,
                        e.LongLoss,e.ShortLoss,e.MixedLoss,e.MixedJoint};
                    if(cues){
                        Array.Resize(ref row,28);
                        row[21]=e.MaskWeight;row[22]=e.BothWeight;
                        row[23]=e.LoadWeight;row[24]=e.RecentWeight;
                        row[25]=e.CueProbability;row[26]=e.CueLoss;row[27]=e.CueJoint;
                    }
                    if(!shared)Array.Resize(ref row,13);
                    rows.Add(row);
                }
            }
            return rows.ToArray();
        }
        static void CueHistoryChecks(){
            var rows=CueHistoryRows();var means=new double[5,7];
            foreach(var r in rows){
                if(!NearToe(r[21]+r[22]+r[23]+r[24],1)||!NearToe(r[26],Math.Pow(r[25]-(r[5]==0?0:1),2)))
                    throw new Exception("Cue history score");
                for(int d=0;d<4;d++)if(!(r[21+d]>=1.0/256))throw new Exception("Lost cue");
                if(r[2]>6)for(int j=0;j<7;j++)means[(int)r[0],j]+=r[21+j]/720;
            }
            Check(rows.Length==7200&&Math.Abs(means[2,5]-.048093828)<1e-8&&
                Math.Abs(means[3,5]-.001527860)<1e-8&&Math.Abs(means[4,6]-.052895707)<1e-8&&
                means[1,2]>.9&&means[2,3]>.88&&means[4,0]>.92,
                "Önceki hatalara göre baskın ipucu yük, yakın yük veya parmak grubu olabiliyor");
            var m=new ToeSequence.AcrossFeet();
            AcrossExample(m,0,1,1,1);
            AcrossExample(m,0,2,1,1);
            var prior=m.LastResponse.Value;
            AcrossExample(m,0,2,-1,0);m.Interrupt();
            AcrossExample(m,1,2,1,1);
            var other=m.LastResponse.Value;
            AcrossExample(m,0,3,1,0);
            double expected=(63.0/64)*(2.0/7)+1.0/256;
            Check(NearToe(prior.MaskWeight,.25)&&NearToe(prior.CueProbability,7.0/12)&&
                NearToe(other.LoadWeight,.25)&&NearToe(m.LastResponse.Value.LoadWeight,expected)&&
                m.KnownWindows==4,"Güven yalnız tamamlanmış gözlemden sonra değişiyor ve başlangıç tarafları ayrı kalıyor");
        }
        static void SharedLoadChecks(){
            CueHistoryChecks();
            var rows=SharedLoadRows();var sums=new double[4,4];
            foreach(var r in rows){
                if(r[2]>6)for(int j=0;j<4;j++)sums[(int)r[0],j]+=r[j+17]/720;
                if(!NearToe(r[16],(1-r[15])*r[13]+r[15]*r[14])||
                    !NearToe(r[19],Math.Pow(r[16]-(r[5]==0?0:1),2)))throw new Exception("Incidence mixture");
            }
            Check(rows.Length==5760&&Math.Abs(sums[2,2]-.055584100)<1e-8&&
                Math.Abs(sums[2,3]-.045888624)<1e-8&&Math.Abs(sums[3,2]-.26318438)<1e-8&&
                sums[0,0]<sums[0,2]&&sums[2,1]<sums[2,2],
                "Yalnız yük ortaksa parmak grupları arası aktarım yararlı, yalnız parmaklar belirleyiciyse hata artıyor");
            var m=new ToeSequence.AcrossFeet();
            AcrossExample(m,0,1,1,1);
            AcrossExample(m,0,2,1,0);
            var prior=m.LastResponse.Value;
            AcrossExample(m,1,2,1,4);
            var side=m.LastResponse.Value;
            AcrossExample(m,0,2,3,1);
            var load=m.LastResponse.Value;
            AcrossExample(m,0,1,-1,2);m.Interrupt();
            AcrossExample(m,0,4,1,4);
            Check(NearToe(prior.LongProbability,2.0/3)&&NearToe(prior.ShortWeight,.5)&&
                NearToe(side.MixedProbability,.5)&&NearToe(load.MixedProbability,.5)&&
                NearToe(m.LastResponse.Value.LongProbability,.5)&&m.KnownWindows==5,
                "Yalnız aynı taraf ve yükteki tamamlanmış gözlemler ortak olasılığı güncelliyor");
        }
        static void ResponseChecks(){
            SharedLoadChecks();
            var rows=ResponseRows();
            var sums=new double[3,5];
            foreach(var r in rows)if(r[2]>6)for(int j=0;j<5;j++)sums[(int)r[0],j]+=r[j+6]/720;
            Check(rows.Length==4320&&Math.Abs(sums[0,3]-.014798712)<1e-8&&
                Math.Abs(sums[1,3]-.008630538)<1e-8&&Math.Abs(sums[1,4]-.129924729)<1e-8&&
                Math.Abs(sums[2,1]-.482623426)<1e-8&&sums[2,1]>sums[2,0],
                "Artışsız aralıklar sessiz kalma olasılığını öğretir, ilişki tersine dönünce yük tahmini de yanılabilir");
            var m=new ToeSequence.AcrossFeet();
            AcrossExample(m,0,1,1,0);
            AcrossExample(m,0,1,1,3);
            var e=m.LastResponse.Value;
            Check(m.KnownWindows==2&&m.QuietWindows==1&&m.FirstScored==0&&
                NearToe(e.LoadedAny,4.0/9)&&NearToe(e.LoadedJoint,13.0/36)&&NearToe(e.Conditional,.25),
                "İlk iki parmak tek yanıt sayılıyor, sessiz örnek hangi parmağın önce geldiğini öğretmiyor");
            AcrossExample(m,0,1,-1,0);
            for(int cut=0;cut<3;cut++){
                for(int t=0;t<250;t++)m.Tick(0,0);
                m.Tick(1,0,true,1);
                for(int t=1;t<=125;t++){
                    if(cut==0&&t==80){m.Interrupt();break;}
                    m.Tick(0,cut==0&&t==1||cut==1&&t==125?4:0,t<125);
                }
                if(m.LastResponse.HasValue||m.KnownWindows!=2)throw new Exception("Incomplete paired response");
            }
            AcrossExample(m,0,1,1,0);
            Check(m.KnownWindows==3&&m.QuietWindows==2&&NearToe(m.LastResponse.Value.LoadedAny,.25)&&
                m.MeanResponse.HasValue&&CareReading.AcrossLine(m).Contains("3 pencere, 2 artışsız"),
                "Ölçüm kesintisi, açık kalan ilk grup ve bilinmeyen yük yeni sessizlik sayılmıyor");
        }
        static void RecentTransferChecks(){
            ResponseChecks();
            var rows=RecentTransferRows();
            double[] cumulative=new double[4],discounted=new double[4];
            var errors=new double[3];
            foreach(var r in rows){
                if(r[2]==1)Array.Clear(errors,0,3);
                double denominator=0;
                for(int d=0;d<3;d++)denominator+=Math.Exp(-2*errors[d]);
                for(int d=0;d<3;d++){
                    if(!NearToe(r[15+d],Math.Exp(-2*errors[d])/denominator))throw new Exception("Discount timing");
                    errors[d]=errors[d]/Math.Pow(2,.25)+r[7+d];
                }
                if(r[2]<=32)continue;
                cumulative[(int)r[0]]+=r[10]/56;
                discounted[(int)r[0]]+=r[14]/56;
            }
            Check(rows.Length==480&&Math.Abs(discounted[3]-.226086161)<1e-8&&discounted[3]<cumulative[3]&&
                discounted[1]>cumulative[1]&&discounted[2]>cumulative[2],
                "Yakın tahmin hatalarının ağırlığı ilişki değişince ve sabit kalınca ayrı ölçülüyor");
            var m=new ToeSequence.AcrossFeet();
            AcrossExample(m,0,1,1,1);AcrossExample(m,1,1,2,2);
            var prior=m.MeanTransfer.Value;
            for(int i=0;i<80;i++)AcrossExample(m,1,1,2,2);
            m.Interrupt();
            AcrossExample(m,0,2,1,1);AcrossExample(m,1,2,2,2);
            var w=m.LastRecentWeights.Value;
            Check(m.Transfers==2&&NearToe(w.Side/w.Mirror,Math.Exp(2*(prior.Mirror-prior.Side)))&&
                NearToe(w.Side/w.Learned,Math.Exp(2*(prior.Learned-prior.Side))),
                "Tekrarlı örnekler ve ölçüm kesintisi aktarım hatalarının yaşını ilerletmiyor");
        }
        static void TransferWeightChecks(){
            RecentTransferChecks();
            var rows=TransferWeightRows();
            var costs=new double[3];
            foreach(var r in rows){
                if(r[2]==1)Array.Clear(costs,0,3);
                double sum=0;
                for(int k=0;k<3;k++)sum+=Math.Exp(-2*costs[k]);
                double bound=0;
                for(int k=0;k<3;k++){
                    if(!NearToe(r[11+k],Math.Exp(-2*costs[k])/sum))throw new Exception("Self credit");
                    bound+=r[11+k]*r[7+k];costs[k]+=r[7+k];
                }
                if(r[10]>bound+1e-12||r[10]<0)throw new Exception("Mixture loss");
            }
            Check(rows.Length==480&&rows[119][12]>rows[119][11]&&rows[239][13]>rows[239][12]&&
                rows[359][11]>rows[359][13],"Aktarımın güveni yalnız önceki ilk denemelerdeki hata ile değişiyor");
            var m=new ToeSequence.AcrossFeet();
            AcrossExample(m,0,1,1,1);AcrossExample(m,1,1,2,2);
            AcrossExample(m,1,1,2,4);AcrossExample(m,1,2,1,1);AcrossExample(m,0,2,2,2);
            Check(m.Transfers==2&&NearToe(m.LastWeights.Value.Side,1.0/3)&&NearToe(m.LastWeights.Value.Learned,1.0/3),
                "Ters yöndeki ilk tahmin ve aynı örneğin tekrarı öteki yönün güvenini devralmıyor");
        }
        static void AcrossTransferChecks(){
            TransferWeightChecks();
            ContinuingLoadChecks();
            var rows=AcrossTransferRows();
            foreach(var r in rows){
                double error=r[5]==r[6]?1.0/36:13.0/36;
                if(!NearToe(r[8],error)||r[2]<=4&&!NearToe(r[9],.25)||
                    r[0]<2&&!NearToe(r[9],1/Math.Pow(2+Math.Floor((r[2]-1)/4),2)))
                    throw new Exception("Transfer before learning");
            }
            Check(rows.Length==360,"Yeni taraftaki ilk yanıt, o örnek öğrenilmeden önce iki yönde de ölçülüyor");
            var m=new ToeSequence.AcrossFeet();
            Action<int,int,int> give=(side,load,bits)=>AcrossExample(m,side,3,load,bits);
            give(0,1,1);give(1,1,2);give(1,-1,2);give(1,2,0);
            if(m.Transfers!=0)throw new Exception("Wrong side, missing load or silence");
            for(int i=0;i<250;i++)m.Tick(0,0);
            m.Tick(0,3,true,2);m.Tick(1,0);m.Interrupt();
            if(m.Transfers!=0)throw new Exception("Interrupted transfer");
            give(1,2,3);
            var first=m.LastTransfer.Value;
            string panel=CareReading.AcrossLine(m);
            if(m.Transfers!=1||!NearToe(first.Learned,.25)||panel!=CareReading.AcrossLine(m))throw new Exception("First transfer");
            give(1,2,4);
            give(0,3,3);give(1,3,8);
            Check(m.Transfers==1&&!m.LastTransfer.HasValue&&m.MeanTransfer.HasValue,
                "Eksik geçmiş, yarım yanıt, eşit adaylar ve tekrarlar yeni aktarım kanıtı sayılmıyor");
            var loaded=LoadedReserveRows();
            foreach(var r in loaded){
                if(r[3]!=183||r[4]!=183||r[5]!=70||!NearToe(r[8]+r[9]+.75*r[10],927.5)||
                    !NearToe(r[12],2+927.5/3072)||!NearToe(r[13],r[12]-1.25)||
                    !NearToe(r[14],r[12]*.125-.25)||r[11]>750)
                    throw new Exception("Sustained load "+string.Join(" ",r));
            }
            Check(loaded.Length==20&&NearToe(loaded[2][6],267.25)&&NearToe(loaded[2][7],347.75)&&
                NearToe(loaded[7][6],163.625)&&NearToe(loaded[7][7],504)&&
                NearToe(loaded[2][15],.620751472755716)&&NearToe(loaded[7][15],.619587345829717),
                "Sürekli bası ile artış aynı depoyu kullanıyor, önceki yükün tarafı ısı geçmişini değiştiriyor");
        }
        static void PriorTonicChecks(){
            AcrossTransferChecks();
            var rows=SupportContextRows();
            var sums=new double[3,3];
            double[] expected={103.75,96.375,87.3125,76.703125,65.5};
            double[] elapsed={415.0/3,102.8,77.6111111111111,58.4404761904762,131.0/3};
            foreach(var r in rows){
                int k=(int)(4*r[9]);
                if(!NearToe(r[12]+r[13],expected[k])||!NearToe(.75*r[14]+expected[k],343.5)||
                    !NearToe(r[17],elapsed[k])||!NearToe(r[18],.91181640625)||!NearToe(r[19],.41181640625)||
                    !NearToe(r[20],.01397705078125))throw new Exception("Unused recharge "+string.Join(" ",r));
                if(r[1]>80)for(int j=0;j<3;j++)sums[(int)r[0],j]+=r[6+j]/80;
            }
            Check(rows.Length==480&&NearToe(sums[0,0],.129667618886044)&&NearToe(sums[0,1],.004039862363271)&&
                NearToe(sums[1,2],.143554478507253)&&NearToe(sums[2,2],.151543662808870),
                "İlk yanıt için aynı gözlemlerde önceki sürekli basının sağladığı bilgi ayrı ölçülüyor");
            Check(NearToe(rows[2][21],.0882740332991989)&&NearToe(rows[4][11],117.5),
                "Kullanılmayan geri kazanım payı aktarılabiliyor, depolama kapasitesi yerel kalıyor");
            foreach(int step in new[]{1,5,10,20}){
                var pads=new PlantarAfferents();
                for(int i=0;i<4;i++)SupportedRises(pads,0,0,i%2,i%2+2,step);
                var m=pads.Opposite;
                string reading=CareReading.AcrossLine(m);
                if(m.ContextScored!=2||!NearToe(m.MeanContextLoss.Value.ByLead,1.0/9)||
                    reading!=CareReading.AcrossLine(m)||m.ContextScored!=2)throw new Exception("Context sampling");
            }
            var direct=new ToeSequence.AcrossFeet();
            Action<int> quiet=count=>{for(int i=0;i<count;i++)direct.Tick(0,0);};
            foreach(int prior in new[]{0,3,-1,0,3}){
                quiet(250);direct.Tick(1,0,false,prior);direct.Tick(0,0,true,1);
                direct.Tick(0,4);quiet(124);
                if(direct.LastContext!=prior)throw new Exception("Context replaced");
            }
            Check(direct.ContextScored==2&&direct.Scored==4,
                "Ölçümsüz dönem sessizlikten ayrılıyor, aynı örnekten gelen bağlam ve panel okumaları kanıt eklemiyor");
        }
        static void AcrossOrderChecks(){
            PriorTonicChecks();
            var rows=AcrossOrderRows();
            var sums=new double[3,3];
            foreach(var r in rows){
                for(int k=7;k<=12;k++)if(r[k]!=rows[(int)r[1]-1][k])throw new Exception("Timing changed");
                for(int k=19;k<=22;k++)if(r[k]!=rows[(int)r[1]-1][k])throw new Exception("Participants changed");
                if(r[1]>80)for(int k=0;k<3;k++)sums[(int)r[0],k]+=r[32+k]/80;
                if(!Near(r[13],119)||!Near(r[14],65.5)||!Near(r[30],103.75)||!Near(r[18],343.5)||
                    !Near(r[35],131.0/3)||!Near(r[36],415.0/3)||!Near(r[37],r[38])||!Near(r[39],r[40])||
                    !Near(r[41],r[42])||!Near(r[43],.0885394015842014)||!Near(r[44],.0878567165798611))
                    throw new Exception("Recovery "+string.Join(" ",r));
            }
            Check(rows.Length==480&&Near(sums[0,0],.127256521763)&&Near(sums[0,1],.001120401470)&&
                Near(sums[1,2],.090201696014)&&Near(sums[2,2],.149432677209),
                "Aynı iki parmak aynı sürelerde yanıt verse bile ilk örneğe katılan parmaklar ayrı öğreniliyor");
            Check(Near(rows[0][37],.91181640625)&&Near(rows[0][39],.41181640625)&&Near(rows[0][41],.01397705078125),
                "Toparlanma tamamlanınca enerji, ısı ve su eşitleniyor, ısının zaman integrali farklı kalıyor");
            var m=new ToeSequence.AcrossFeet();
            Action<int> quiet=count=>{for(int i=0;i<count;i++)m.Tick(0,0);};
            quiet(250);m.Tick(1,0);m.Tick(0,4,false);m.Tick(0,8);quiet(123);
            bool tied=m.FirstDigits==12&&!m.LastFirstLoss.HasValue;
            quiet(250);m.Tick(1,0);quiet(125);
            bool silent=!m.FirstDigits.HasValue&&m.LastDigitLoss.HasValue;
            quiet(250);m.Tick(1,0);quiet(124);m.Tick(0,1,false);
            bool cut=!m.FirstDigits.HasValue&&!m.LastFirstLoss.HasValue;
            quiet(250);m.Tick(1,0);m.Tick(0,4);m.Interrupt();
            quiet(250);m.Tick(1,0);quiet(124);m.Tick(0,12);
            Check(tied&&cut&&silent&&m.FirstScored==1&&Near(m.LastFirstLoss.Value.ByLead,1.0/9)&&
                Near(m.MeanFirstLoss.Value.Recent,1.0/9)&&CareReading.AcrossLine(m).Length>0&&m.FirstScored==1,
                "Aynı basınç örneğindeki atımlar sıralanmıyor, sessizlik veya kesinti ilk yanıt sayılmıyor");
        }
        static void AcrossDigitChecks(){
            AcrossOrderChecks();
            var rows=AcrossDigitRows();
            var sums=new double[3,3];
            foreach(var r in rows){
                for(int k=7;k<=12;k++)if(r[k]!=rows[(int)r[1]-1][k])throw new Exception("Presence or delay changed");
                if(r[1]>80)for(int k=0;k<3;k++)sums[(int)r[0],k]+=r[20+k]/80;
                if(!Near(r[13],34.5)||!Near(r[14],0)||!Near(r[30],19.25))throw new Exception("Reserve mismatch");
            }
            Check(rows.Length==480&&Near(sums[0,0],.127256521763)&&Near(sums[0,1],.001120401470)&&
                Near(sums[1,2],.090201696014)&&Near(sums[2,2],.149432677209),
                "İlk yanıt zamanı değişmeden diğer ayakta hangi parmakların katıldığı ayrı öğreniliyor");
            var m=new ToeSequence.AcrossFeet();
            Action<int> quiet=count=>{for(int i=0;i<count;i++)m.Tick(0,0);};
            quiet(250);m.Tick(1,0);m.Tick(0,3);m.Tick(0,2);quiet(122);m.Tick(0,4);
            bool once=m.LastDigits==7&&!m.LastDigitLoss.HasValue;
            quiet(250);m.Tick(1,0);m.Tick(0,15);m.Interrupt();
            quiet(250);m.Tick(1,0);quiet(125);
            Check(once&&m.Scored==1&&m.LastDigits==0&&Near(m.LastDigitLoss.Value.ByLead,13.0/36)&&
                Near(m.MeanDigitLoss.Value.Recent,13.0/36),
                "Birden fazla parmak birer kez sayılıyor, kesinti kanıt eklemiyor ve tam sessizlik ayırt ediliyor");
            var p=new PlantarAfferents();
            Check(HeatWaterBalance.SplitRisingWindow(p,0,SensoryFlux(),.5,4,.5,1,2,.5,
                new HeatWaterBalance.SensoryReserve(1,2))==null,
                "Ölçüm tamamlanmadan ayak başına rezerv ve gövde dengesi çıkarılmıyor");
        }
        static void AcrossTimingChecks(){
            AcrossDigitChecks();
            var rows=AcrossTimingRows();
            var sums=new double[3,3];
            double shortPeak=0,longPeak=0;
            foreach(var r in rows){
                if(!Near(r[18],229)||!Near(r[16],.1875+(r[15]+r[14])*ReserveUnit)||
                    !Near(r[17],r[15]*ReserveUnit/8)||!Near(r[15]*.75+r[14],229))
                    throw new Exception("Rising reserve "+string.Join(" ",r));
                if(r[4]==20)shortPeak=r[13];else longPeak=r[13];
                if(r[1]>80)for(int k=0;k<3;k++)sums[(int)r[0],k]+=r[10+k]/80;
                for(int k=7;k<=9;k++)if(r[k]!=rows[(int)r[1]-1][k])throw new Exception("Binary mismatch");
            }
            Check(rows.Length==480&&shortPeak>longPeak&&longPeak>0,
                "Eşit toplam maliyette kısa aralıklı yanıtın gerektirdiği başlangıç rezervi daha büyük");
            Check(Near(sums[0,0],.122178086328)&&Near(sums[0,1],.001120401470)&&
                Near(sums[1,2],.087184920855)&&Near(sums[2,2],.144046662803),
                "İki ayakta yanıt sıklığı aynı kalsa da ilk yanıt süresi geçmişe göre ayrı puanlanıyor");
            var m=new ToeSequence.AcrossFeet();
            Action<int> quiet=count=>{for(int i=0;i<count;i++)m.Tick(0,0);};
            quiet(250);m.Tick(1,0);m.Tick(0,1);quiet(250);m.Tick(1,0);quiet(124);m.Tick(0,1);
            bool once=Near(m.LastTiming.Value.ByLead,(124*4+1)/(125.0*9))&&Near(m.Last.Value.ByLead,1.0/9);
            m.Interrupt();
            Check(once&&!m.LastTiming.HasValue&&m.Scored==1&&Near(m.MeanTiming.Value.ByLead,497.0/1125),
                "Birinci ve son milisaniye ayrılıyor, kesinti tamamlanmış zaman puanını silmiyor");
        }
        static void AcrossFeetChecks(){
            AcrossTimingChecks();
            var rows=AcrossFeetRows();
            var first=new ToeSequence.Loss();
            foreach(var r in rows){
                double cost=r[4]>0?229:114.5;
                if(!Near(r[10],cost)||!Near(r[11],.1875+cost*ReserveUnit)||
                    !Near(r[12],cost*ReserveUnit/8))throw new Exception("Rising balance");
                if(r[0]==0&&r[1]>4&&r[1]<=80){
                    first.Pooled+=r[7];first.ByLead+=r[8];first.Recent+=r[9];
                }
            }
            Check(rows.Length==480&&Near(first.Pooled/76,.26613254714988466)&&
                Near(first.ByLead/76,.018338464084693074)&&Near(first.Recent/76,.02945530352707634),
                "480 basınç olayında diğer ayağın ilk yanıtı öğrenmeden önce puanlanıyor, enerji aynı yükseliş kanalından geliyor");
            var m=new ToeSequence.AcrossFeet();
            Action<int> quiet=count=>{for(int i=0;i<count;i++)m.Tick(0,0);};
            quiet(249);m.Tick(1,0);quiet(250);
            m.Tick(1,0,false);m.Tick(0,2,false);m.Tick(0,0);
            quiet(250);m.Tick(15,0);m.Tick(0,1);quiet(123);m.Interrupt();
            Check(m.Bilateral==1&&m.Completed==0&&!m.Mean.HasValue,
                "Aynı örnekte iki ayak birlikte açılıyorsa veya aralık kesilirse tek taraflı kanıt eklenmiyor");
            quiet(250);m.Tick(15,0);quiet(124);m.Tick(0,3);
            bool once=m.LastDelay==125&&!m.Last.HasValue;
            quiet(250);m.Tick(15,0);for(int i=0;i<125;i++)m.Tick(15,15);
            string before=CareReading.AcrossLine(m);
            Check(once&&m.LastDelay==1&&m.Completed==2&&m.Scored==1&&Near(m.Last.Value.ByLead,1.0/9)&&
                before.Length>0&&before==CareReading.AcrossLine(m)&&m.Scored==1,
                "İlk ve son milisaniye geçerli, iki ayaktaki tekrarlar ve panel okumaları yeni olay oluşturmuyor");
            quiet(250);m.Tick(0,15);quiet(125);m.Tick(2,0);
            Check(m.Completed==3&&m.LastDelay==0&&!m.Last.HasValue&&m.Scored==1,
                "Ters yönde kayıt sıfırdan başlıyor, süre sonrasındaki atım sonucu değiştirmiyor");
            var p=new PlantarAfferents();
            Check(HeatWaterBalance.RisingWindow(p,0,SensoryFlux(),.5,4,.5,1,2,.5)==null,
                "Kesintisiz ölçüm yoksa iki ayağın yükseliş maliyeti bilinmiyor");
        }
        static void ToeSequenceChecks(){
            AcrossFeetChecks();
            DigitPairChecks();
            ToeTimingChecks();
            var a=new ToeSequence();
            QuietTicks(a,249);a.Tick(1);QuietTicks(a,125);
            Check(a.Completed==0&&!a.Mean.HasValue,"Yetersiz sessizlik ilk olayı ve ölçülmeyen puanı üretmiyor");
            a.Interrupt();QuietTicks(a,250);a.Tick(3);QuietTicks(a,124);
            bool before=a.Completed==0;
            a.Tick(4);
            Check(before&&a.Completed==1&&!a.Last.HasValue&&a.Scored==0,
                "İlk eşzamanlı parmak grubu 125 ms tamamlanmadan öğrenilmiyor ve kendini puanlamıyor");
            QuietTicks(a,250);a.Tick(3);
            for(int i=1;i<=125;i++)a.Tick(7);
            Check(a.Scored==1&&NearToe(a.Last.Value.ByLead,1.0/9)&&NearToe(a.Last.Value.Pooled,1.0/9),
                "İlk atımdan 125 ms sonraki sinyal geçerli, yinelemeler ve öncülerin tekrarları tek örneğe dönüşüyor");
            ToeEvent(a,15,0,50);
            Check(a.Completed==2&&a.Scored==1,"Dört parmak aynı anda başlayınca izlenecek başka parmak kalmıyor");
            ToeEvent(a,5,0,1);
            Check(a.Completed==3&&a.Scored==1&&!a.Last.HasValue,
                "Farklı öncü grubu önceki tek parmağın veya eşzamanlı grubun puanını devralmıyor");
            var b=new ToeSequence();
            ToeEvent(b,7,0,10);b.Tick(8);
            ToeEvent(b,7,8,1);
            Check(b.Scored==1&&NearToe(b.Last.Value.ByLead,4.0/9),
                "126. milisaniyedeki atım dışarıda kalıyor, ilk milisaniyedeki atım içeride");
            QuietTicks(b,250);b.Tick(7);b.Tick(8);QuietTicks(b,123);b.Interrupt();
            QuietTicks(b,250);b.Tick(7);QuietTicks(b,125);
            Check(b.Completed==3&&b.Scored==2&&NearToe(b.Last.Value.ByLead,.25),
                "Kesilen tahmin sayılmıyor, daha önce tamamlanan iki örneğin bilgisi kalıyor");
            var rows=ToeSequenceRows();
            var means=new double[3,3];
            bool complete=rows.Length==120;
            foreach(var r in rows){
                for(int k=0;k<3;k++){
                    complete&=r[4+k].HasValue==(r[1]>2);
                    if(r[4+k].HasValue)means[(int)r[0].Value,k]+=r[4+k].Value/38;
                }
            }
            Check(complete&&NearToe(means[0,0],.183534519461488)&&NearToe(means[0,1],.0183384640846931)&&
                NearToe(means[0,2],.0294553035270763),"Kararlı sırada öncüye göre tahminlerin hatası ayak ortalamasından düşük");
            Check(NearToe(means[1,0],means[0,0])&&NearToe(means[1,1],.188437932011895)&&
                NearToe(means[1,2],.118343161731741),"Sıra tersine döndüğünde yakın örnekler daha hızlı uyum sağlıyor");
            Check(NearToe(means[2,0],means[0,0])&&NearToe(means[2,1],.195347365575378)&&
                NearToe(means[2,2],.209833651757556),"Dengeli karşı örnekte ilk parmağa göre ayırmak hata payını artırabiliyor");
            bool ramps=true;double? priorTiming=null;
            foreach(int step in new[]{1,10,25,50})foreach(int repeat in new[]{1,5}){
                var pads=ToeRamps(step,repeat);
                var stream=pads.Sequence(0);
                var timing=stream.MeanTiming;
                ramps&=timing.HasValue&&!pads.Sequence(1).MeanTiming.HasValue&&
                    (!priorTiming.HasValue||repeat==1||NearToe(priorTiming.Value,timing.Value.ByLead));
                priorTiming=timing.Value.ByLead;
                ramps&=stream.Completed==4&&stream.Scored==3&&pads.Sequence(1).Completed==0&&
                    stream.Mean.HasValue&&NearToe(stream.Mean.Value.ByLead,(1.0/9+1.0/16+1.0/25)/3);
            }
            Check(ramps,"Basınçtan atıma dört örnekleme aralığı ve aynı kareyi beş kez okuma üç tahmini değiştirmiyor");
            var g=ToeRamps(50,1);
            var input=new double[PlantarAfferents.Pads];
            g.Observe(4.1,input);g.Observe(4.2,input);
            SetDigitLoad(input,0,0,.72);
            g.Observe(4.25,input);
            g.Observe(4.5,input);
            g.Observe(4.6,input);g.Observe(4.7,input);g.Observe(4.8,input);
            Check(g.Sequence(0).Completed==4&&g.Sequence(0).Scored==3&&!g.Sequence(0).Last.HasValue&&
                !g.Sequence(0).LastTiming.HasValue&&g.Sequence(0).MeanTiming.HasValue,
                "Gerçek aktarım dizisindeki ölçüm boşluğu yarım olayı ve anlık puanı temizliyor");
        }
    }
}
