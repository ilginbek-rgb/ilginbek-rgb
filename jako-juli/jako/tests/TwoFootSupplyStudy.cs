using System;
using System.Windows;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Balance=Tunek.HeatWaterBalance.FootBalance;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Shear=Tunek.HeatWaterBalance.ShearTrace;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent local contacts on imposed supports. Only the time of
        // the second record changes in the spacing comparison. No contact
        // on one support can change the motion of the other support.
        sealed class FootEntry {
            const double pitch=.00135,radius=64*pitch/(2*Math.PI);
            readonly Round forecast,changed;
            readonly double phase,mu,bounce;
            internal FootEntry(Random rng,double time){
                double speed=.17+.16*rng.NextDouble(),along=.06+.12*rng.NextDouble();
                double height=along*time;
                var start=new Vector(Math.Sqrt(radius*radius-height*height)+speed*time,0);
                var centre=new Vector(.15,-.05);
                var toe=centre+new Vector(-speed,along);
                double angle=2*Math.PI*rng.NextDouble();
                var acceleration=4*new Vector(Math.Cos(angle),Math.Sin(angle));
                double rim=rng.Next(2)==0?-.06:.06;
                forecast=Round.First(radius,start,toe,centre,new Vector(),.003,.010,rim);
                changed=Round.First(radius,start,toe,centre,acceleration,.003,.010,rim);
                if(forecast==null||changed==null||!NearToe(forecast.Time,time)||changed.Time<=.003)
                    throw new Exception("Wrong entry");
                phase=rng.NextDouble();mu=.2+.4*rng.NextDouble();bounce=.25+.75*rng.NextDouble();
            }
            internal RecontactReading Sample(int delay,double gain,int update=0,int samples=64){
                var hit=(update&1)==0?forecast:changed;
                double time=delay+1000*((update&2)==0?forecast:changed).Time;
                double start=phase+((update&4)==0?forecast:changed).MaterialM/pitch;
                var load=new RecontactLoad(hit.Impact(1,bounce,.01025,mu,.25,2,2),time,start,samples:samples);
                return RecontactRecord(null,load,96,time,gain,true);
            }
        }

        static Balance BothRecords(RecontactReading x,RecontactReading y,Power power,double share){
            var bill=TwoFootAccount(x.Low,x.High,y.Low,y.High,power,share);
            if(bill.Signals.Emissions!=bill.Signals.Arrivals)
                throw new Exception("Traffic extends beyond cutoff");
            return bill;
        }

        sealed class FootSpacing {
            internal int Total,Less,More,Left,Right,Short,HeatUp,WaterUp,BothUp;
            internal double Peak,Input,Heat,Water,Extra;
            internal readonly QuietDifference Recovery=new QuietDifference();
            internal void Note(Balance before,Balance after){
                SameRefillTraffic(before,after);
                Total++;
                if(!NearToe(before.LeftMinimumJ,after.LeftMinimumJ))Left++;
                if(!NearToe(before.RightMinimumJ,after.RightMinimumJ))Right++;
                double delta=Math.Max(after.LeftMinimumJ,after.RightMinimumJ)-
                    Math.Max(before.LeftMinimumJ,before.RightMinimumJ);
                Peak+=delta;
                if(delta>1e-10)More++;
                if(delta< -1e-10)Less++;
                if(after.QuietRefillMs.Value>0)Short++;
                Extra+=after.QuietRefillMs.Value;
                double difference=after.Body.MetabolicJ.Value-before.Body.MetabolicJ.Value;
                double heat=after.Body.StoredJ.Value-before.Body.StoredJ.Value;
                double water=after.Body.WaterChangeMg.Value-before.Body.WaterChangeMg.Value;
                if(heat>1e-10)HeatUp++;
                if(water>1e-10)WaterUp++;
                if(heat>1e-10&&water>1e-10)BothUp++;
                Heat+=heat;Water+=water;Input+=difference;
                if(!NearToe(heat,2*water))throw new Exception("Inconsistent heat and water");
                var a=Finish(before);var b=Finish(after);
                if(!NearToe(difference,a.InputJ-b.InputJ)||!NearToe(heat,a.HeatJ-b.HeatJ)||
                    !NearToe(water,a.WaterMg-b.WaterMg))
                    throw new Exception("Same traffic changed final costs");
                Recovery.Note(before,after,difference,heat,water);
            }
            static HeatWaterBalance.OutstandingCost Finish(Balance p){
                return HeatWaterBalance.OutstandingCost.From(p.Body.UnreplenishedJ,p.PendingBreathMg,
                    shearSupply,shearLag,4,.5,2).Value;
            }
            internal void Report(int ms){
                Recovery.Report(ms);
                Console.WriteLine("    Foot spacing {0} n {1} less/same/more {2}/{3}/{4} left/right {5}/{6} delta mJ/kg {7:F6} short {8} quiet {9:F5}",
                    ms,Total,Less,Total-Less-More,More,Left,Right,1000*Peak/Total,Short,Extra/Total);
                Console.WriteLine("    Foot flux {0} delta input and heat mJ/kg {1:F6} {2:F6} water ng/kg {3:F6} higher {4}/{5}/{6}",
                    ms,1000*Input/Total,1000*Heat/Total,1e6*Water/Total,HeatUp,WaterUp,BothUp);
            }
        }
        // Compare each millisecond at the original and shifted clocks.
        // Include quiet samples on both sides of the common interval.
        static void ShiftedSite(Shear shifted,Shear original,int delay){
            for(int t=1;t<=250+delay;t++){
                for(int direction=0;direction<2;direction++){
                    bool up=direction==0;
                    var x=t<=250?shifted.Read(t,up):new PlantarAfferents.ReleaseWindow();
                    var y=t>delay?original.Read(t-delay,up):new PlantarAfferents.ReleaseWindow();
                    if(x.Emitted!=y.Emitted||x.Arrivals!=y.Arrivals||x.RelayPulses!=y.RelayPulses||
                        !NearToe(x.Sum,y.Sum))throw new Exception("Traffic changed after clock shift");
                }
            }
        }
        static int PeakSign(double value){return Math.Abs(value)<=1e-10?0:Math.Sign(value);}
        static double LargerStock(Balance b){return Math.Max(b.LeftMinimumJ,b.RightMinimumJ);}
        static void TwoFootStudy(){
            int[] delays={0,1,3,6,17,41};
            var summary=new FootSpacing[delays.Length];
            for(int j=0;j<summary.Length;j++)summary[j]=new FootSpacing();
            int[] left=new int[8],area=new int[8],right=new int[8];
            double[] cost=new double[8],peak=new double[8];
            int saves=0,isolated=0;double help=0;
            int agreement=0,matches=0;
            var fine=new FootSpacing();var lateFine=new FootSpacing();int sameReversal=0;
            var power=new Power(.25,32,FootTickJ);
            for(int run=0;run<8;run++){
                var history=new Shear.RelayGain();GainHistory(8264+run,history,true);
                var rng=new Random(311821+run);
                for(int i=0;i<32;i++){
                    double time=.004+.003*rng.NextDouble(),gain=history.Value;
                    var leading=new FootEntry(rng,time);
                    var first=leading.Sample(0,gain);
                    var other=new FootEntry(rng,time);
                    Balance original=null,independent=null;
                    var initial=other.Sample(0,gain);
                    for(int j=0;j<delays.Length;j++){
                        int ms=delays[j];
                        var second=j==0?initial:other.Sample(ms,gain);
                        ShiftedSite(second.Low,initial.Low,ms);
                        ShiftedSite(second.High,initial.High,ms);
                        var b=BothRecords(first,second,power,.5);
                        var alone=BothRecords(first,second,power,0);
                        if(j==0){original=b;independent=alone;}
                        // Without sharing, changing only a clock offset
                        // cannot change either minimum opening stock.
                        if(!NearToe(alone.RightMinimumJ,independent.RightMinimumJ)||
                            !NearToe(alone.LeftMinimumJ,independent.LeftMinimumJ)||
                            b.LeftMinimumJ>alone.LeftMinimumJ+1e-10||b.RightMinimumJ>alone.RightMinimumJ+1e-10)
                            throw new Exception("Inconsistent independent stores");
                        summary[j].Note(original,b);
                        if(ms==17){
                            int stop=Math.Max(original.QuietRefillMs.Value,b.QuietRefillMs.Value);
                            QuietDifference.Verify(original,first,initial,stop);
                            QuietDifference.Verify(b,first,second,stop);
                            var hi=leading.Sample(0,gain,0,256);
                            var earlyHigh=other.Sample(0,gain,0,256);
                            var lateHigh=other.Sample(ms,gain,0,256);
                            ShiftedSite(lateHigh.Low,earlyHigh.Low,ms);
                            ShiftedSite(lateHigh.High,earlyHigh.High,ms);
                            lateFine.Note(BothRecords(hi,earlyHigh,power,.5),BothRecords(hi,lateHigh,power,.5));
                            if(lateFine.Recovery.LastReversed&&summary[j].Recovery.LastReversed)sameReversal++;
                        }
                        if(ms!=3)continue;
                        var more=leading.Sample(0,gain,0,256);
                        var start=BothRecords(more,other.Sample(0,gain,0,256),power,.5);
                        var later=BothRecords(more,other.Sample(ms,gain,0,256),power,.5);
                        fine.Note(start,later);
                        if(PeakSign(LargerStock(later)-LargerStock(start))==
                            PeakSign(LargerStock(b)-LargerStock(original)))agreement++;
                        double diff=LargerStock(alone)-LargerStock(b);
                        if(diff>1e-10)saves++;
                        help+=diff;
                        // The earlier foot has no mechanical or sensory
                        // change. Can a changed second approach affect it
                        // through the pool of unused input power alone?
                        foreach(int mode in new[]{1,2,4,7}){
                            var updated=other.Sample(ms,gain,mode);
                            var trial=BothRecords(first,updated,power,.5);
                            double change=Math.Abs(trial.LeftMinimumJ-b.LeftMinimumJ);
                            if(change>1e-10)left[mode]++;
                            peak[mode]+=change;
                            if(!NearToe(trial.LeftDebtAreaJs,b.LeftDebtAreaJs))area[mode]++;
                            if(!NearToe(trial.RightMinimumJ,b.RightMinimumJ))right[mode]++;
                            cost[mode]+=Math.Abs(trial.Body.MetabolicJ.Value-b.Body.MetabolicJ.Value);
                            if(mode==7){
                                var next=BothRecords(more,other.Sample(ms,gain,mode,256),power,.5);
                                if(PeakSign(next.LeftMinimumJ-later.LeftMinimumJ)==
                                    PeakSign(trial.LeftMinimumJ-b.LeftMinimumJ))matches++;
                                var control=BothRecords(first,updated,power,0);
                                if(control.LeftMinimumJ!=alone.LeftMinimumJ||control.LeftDebtAreaJs!=alone.LeftDebtAreaJs)
                                    throw new Exception("Change crossed independent supplies");
                                isolated++;
                            }
                        }
                    }
                }
            }
            for(int j=0;j<summary.Length;j++)summary[j].Report(delays[j]);
            Console.WriteLine("    Foot resolution 256 points spacing sign {0} updated sign {1}",agreement,matches);
            fine.Report(3);lateFine.Report(17);
            Console.WriteLine("    Quiet common reversals at 17 ms {0}",sameReversal);
            var end=summary[4].Recovery;
            Check(end.Count==256&&end.InitiallyUp==256&&end.FinallyUp==220&&end.Reversed==36&&
                lateFine.Recovery.Reversed==36&&sameReversal==36&&end.Multiple==19&&lateFine.Recovery.Multiple==17,
                "17 ms gecikmede aynı 36 çiftte iki çözünürlükte de su ve ısı farkının yönü doluma kadar değişiyor");
            Check(summary[0].Recovery.AtFull==0&&summary[2].Recovery.Reversed==0&&
                summary[2].Recovery.Multiple==3&&fine.Recovery.Multiple==2,
                "Uç noktalar aynı yönde kalsa da ara adımlarda fark kısa süreliğine tersine dönebiliyor");
            Console.WriteLine("    Foot savings at 3 ms {0} mean mJ/kg {1:F6} independent {2}",saves,1000*help/256,isolated);
            foreach(int k in new[]{1,2,4,7})
                Console.WriteLine("    Foot update {0} changed stock left {1} right {2} left area {3} mean absolute mJ/kg left {4:F6} input {5:F6}",
                    k,left[k],right[k],area[k],1000*peak[k]/256,1000*cost[k]/256);
            Check(isolated==256&&saves>0&&help>0&&summary[2].Left>0&&summary[2].Right>0,
                "Sinyaller aynı kalırken temas aralığı ortak gücün ne zaman kullanılabildiğini değiştiriyor");
            Check(agreement>220&&matches>220&&fine.Less>0&&fine.More>0&&fine.BothUp>0&&fine.Input<0,
                "Daha sık yüzey örneklemesinde üç milisaniyelik gecikme bazı çiftlerde gereken rezervi azaltıyor, bazılarında artırıyor");
            Check(left[7]>0&&area[7]>0&&right[7]>0,
                "İkinci ayağın hızı ve konumu değişince ilk ayağın rezerv ihtiyacı yalnız ortak kaynak üzerinden değişebiliyor");
        }
        static void TwoFootSupplyChecks(){
            QuietExchangeChecks();
            TwoFootLimits();
            TwoFootReference();
            TwoFootStudy();
        }
    }
}
