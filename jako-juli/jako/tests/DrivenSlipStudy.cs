using System;
using System.Windows;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Shear=Tunek.HeatWaterBalance.ShearTrace;

namespace Tunek
{
    public static partial class Checks
    {
        static void DrivenReport(double acceleration,int samples,string label,PhaseComparison b){
            Console.WriteLine("    Driven {0} grid {1} {2} n {3} arrivals {4} order {5} flips {6} stock {7} paid {8} quiet {9} mean absolute mJ/kg reserve {10:F6} input {11:F6} heat {12:F6} ng/kg water {13:F6}",
                acceleration,samples,label,b.Total,b.Arrivals,b.Orders,b.Flips,b.Stock,b.Input,b.Later,
                1000*b.Peak/b.Total,1000*b.Paid/b.Total,1000*b.Heat/b.Total,1e6*b.Water/b.Total);
        }

        // All three replays use the same first touch and normal force.
        // Compare a freely translating axle, continued tangential
        // acceleration and the same drive ending at a sustained hold.
        static int[] DrivenStudy(double acceleration,int samples,int[] coarse,ContactSupplyStudy shared=null){
            const double pitch=.00135,radius=64*pitch/(2*Math.PI);
            var results=new int[512];
            var power=new HeatWaterBalance.RefillPower(.25,32,FootTickJ);
            var all=new PhaseComparison();var late=new PhaseComparison();
            var traction=samples==256?new TractionStudy():null;
            var clock=samples==64&&shared!=null?new OnsetStudy():null;
            int reverse=0,held=0,back=0,renewed=0,still=0,agree=0,persist=0;
            double distance=0,maximum=0,loss=0;
            for(int run=0;run<8;run++){
                var history=new Shear.RelayGain();GainHistory(8264+run,history,true);
                var rng=new Random(73122+run);
                for(int i=0;i<64;i++){
                    double speed=.17+.16*rng.NextDouble();
                    double gap=speed*(.004+.003*rng.NextDouble());
                    var offset=new Vector(radius+gap,0);
                    var centre=new Vector(.15,-.05);
                    var toe=centre+new Vector(-speed,.06+.12*rng.NextDouble());
                    double angle=2*Math.PI*rng.NextDouble();
                    var a=acceleration*new Vector(Math.Cos(angle),Math.Sin(angle));
                    double rim=i%2==0?-.06:.06;
                    var hit=Round.First(radius,offset,toe,centre,a,.003,.010,rim);
                    if(hit==null||hit.Time<=.003)throw new Exception("Unmatched entry");
                    double bounce=.25+.75*rng.NextDouble(),mu=.2+.4*rng.NextDouble(),phase=rng.NextDouble();
                    var m=hit.Impact(1,bounce,.01025,mu,.25,2,2);
                    if(shared!=null){
                        var forecast=Round.First(radius,offset,toe,centre,new Vector(),.003,.010,rim);
                        var tangent=new HeatWaterBalance.ObliqueContact(forecast.Closing,forecast.NormalSupport,
                            1,bounce,.01025,hit.Tangent,forecast.TangentSupport,mu,.25,2,2,rim);
                        var normal=new HeatWaterBalance.ObliqueContact(hit.Closing,hit.NormalSupport,
                            1,bounce,.01025,forecast.Tangent,hit.TangentSupport,mu,.25,2,2,rim);
                        var planned=forecast.Impact(1,bounce,.01025,mu,.25,2,2);
                        // Every eighth approach, rotating the offset across
                        // histories to include both directions of rim travel.
                        if(clock!=null&&(i+run)%8==0)clock.Note(64*run+i,planned,m,1000*forecast.Time,
                            1000*hit.Time,phase+forecast.MaterialM/pitch,phase+hit.MaterialM/pitch,
                            samples,history.Value,power);
                        shared.Entry(64*run+i,planned,m,tangent,normal,
                            1000*forecast.Time,phase+forecast.MaterialM/pitch,samples,history.Value);
                    }
                    // The support has already switched from +a to -a.
                    // Keep only the component along the entry tangent.
                    double drive=-Vector.CrossProduct(hit.Outward,a);
                    var path=new Motion(m,drive);var cut=new Motion(m,drive,Motion.DriveLimit.HoldStart);
                    double end=m.Normal.Duration,at=1000*hit.Time,start=phase+hit.MaterialM/pitch;
                    Func<Motion,RecontactReading> read=motion=>RecontactRecord(null,
                        new RecontactLoad(m,at,start,samples:samples,driven:motion),96,at,history.Value,true);
                    var free=read(null);var actual=read(path);
                    all.Add(free,actual,power);
                    if(path.Distance>Math.Abs(path.SlipAt(end))+1e-12)reverse++;
                    if(path.SlipAt(end)*m.SlipAt(end)<0)back++;
                    if(path.Stuck>0)held++;
                    bool changed=false;
                    if(cut.DriveSeconds<end){
                        renewed++;
                        double extra=Math.Abs(path.SlipAt(end)-cut.SlipAt(end));
                        maximum=Math.Max(maximum,extra);distance+=extra;
                        loss+=path.LossJ-cut.LossJ;
                        if(!(path.LossJ+1e-12>=cut.LossJ&&cut.Stuck>0&&cut.SpeedAt(end)==0&&
                            NearToe(path.Distance-cut.Distance,extra)))
                            throw new Exception("Different movement before hold");
                        var pinned=read(cut);
                        var release=new Motion(m,drive,Motion.DriveLimit.HoldEnd);
                        if(shared!=null)shared.Hold(64*run+i,cut,release,at,start,samples,history.Value);
                        if(traction!=null){
                            if(RoundDifference(pinned,read(release)))
                                throw new Exception("Stationary surface changed pressure events");
                            traction.Add(cut,release,path,at);
                        }
                        late.Add(pinned,actual,power);
                        changed=RoundDifference(pinned,actual);
                    }else if(!NearToe(cut.Distance,path.Distance))throw new Exception("Cut without hold");
                    if(!RoundDifference(free,actual))still++;
                    int k=64*run+i;
                    results[k]=(free.Sign+1)*3+actual.Sign+1+(changed?9:0);
                    if(coarse!=null){
                        if(coarse[k]%9==results[k]%9)agree++;
                        if(coarse[k]>=9&&changed)persist++;
                    }
                }
            }
            Console.WriteLine("    Driven {0} grid {1} reverse {2} net back {3} held {4} resumed {5} unchanged {6} added travel mean/max um {7:F6}/{8:F6} extra loss uJ/kg {9:F6} agree {10} persist {11}",
                acceleration,samples,reverse,back,held,renewed,still,1e6*distance/renewed,1e6*maximum,
                1e6*loss/renewed,agree,persist);
            DrivenReport(acceleration,samples,"entry",all);
            DrivenReport(acceleration,samples,"resume",late);
            if(traction!=null)traction.Report(acceleration);
            if(clock!=null)clock.Report(acceleration);
            if(all.Total!=512||still+all.Arrivals!=512||renewed!=held||renewed!=late.Total||
                back>reverse||late.Input>late.Arrivals||late.Orders>late.Arrivals)
                throw new Exception("Inconsistent sliding comparisons");
            if(coarse!=null)Check(agree>460&&reverse>0&&held>0&&loss>0&&distance>0&&all.Stock>0&&
                all.Heat>0&&all.Water>0&&all.Arrivals>late.Arrivals&&late.Arrivals<renewed&&
                (acceleration==4?late.Arrivals==0:persist>0)&&late.Orders==0,
                acceleration+" · Dalın ilk temastan sonraki ivmesi, giriş aynı kalırken yerel basınç ve sinyal maliyetini değiştirebiliyor");
            return results;
        }
        static void DrivenComparisons(){
            foreach(double acceleration in new[]{4.0,16.0}){
                var a=new ContactSupplyStudy();var b=new ContactSupplyStudy();
                var coarse=DrivenStudy(acceleration,64,null,a);
                a.Report(64,null);
                DrivenStudy(acceleration,256,coarse,b);
                b.Report(256,a);
            }
        }
    }
}
