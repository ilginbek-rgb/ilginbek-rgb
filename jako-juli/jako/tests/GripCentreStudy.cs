using System;
using Window=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        // Each transfer moves pressure between pads of a single toe.
        // Train with one excursion, then use two. In the new pattern
        // even the first response is identical across all eight toes.
        static void CentreInput(ForecastGrip g,int offset,bool other,bool novel,int copies){
            for(int t=0;t<=250;t++){
                for(int d=0;d<8;d++){
                    bool late=(novel?d%4<2:d<4)^other;
                    int start=novel?(late?160:130):(late?34:20);
                    bool high=novel?(t>10&&t<=50||t>start&&t<=start+40):t>start&&t<=start+60;
                    double swing=high?.34:0;
                    g.Pads[3*d]=.5+swing;g.Pads[3*d+1]=.5-swing;g.Pads[3*d+2]=.5;
                }
                double now=10+(offset+t)*.001;
                for(int j=0;j<copies;j++){
                    g.Units.Observe(now,g.Pads,g.Memory.Input);
                    g.Trace.Observe(g.Rig.State,g.Rig.Pose,g.Pads,now,null,g.Units);
                }
            }
            var x=g.Memory.Input;
            for(int d=0;d<8;d++){
                bool late=(novel?d%4<2:d<4)^other;
                double centre=(novel?108.5:64.5)+(late?14:0);
                if(x.Opposed[d]!=2||x.Balance[d]!=0||x.Phase[d]!=0||
                    x.Moment[d]!=0||x.Quadratic[d]!=0||!NearToe(125*(1+x.OpposedTime[d]),centre))
                    throw new Exception("Unmatched timing clue at toe "+d);
                if(novel)for(int c=1;c<=2;c++){
                    var digit=g.Units.DigitAt(10+(offset+250)*.001,d/4,d%4,c).Value;
                    if(digit.Pulses!=2||digit.FirstMs!=45)throw new Exception("First pulse or count differed");
                }
            }
        }

        // Read each half before it leaves the rolling history. Only one
        // physical path is charged regardless of the number of readers.
        static void CentreBill(ForecastGrip g,Window[][] traffic,int through,FootTransmission path){
            for(int t=through-249;t<=through;t++)for(int foot=0;foot<2;foot++)for(int c=0;c<3;c++)
                traffic[foot][t-1].Include(g.Units.FootTick(t,foot,c,path));
        }

        // Score the same first prediction against four future motions.
        // Only a later valid reading confirms each provisional update.
        struct CentreResult {
            internal double Forecast,FixedJ,ActivityJ,At500Mg;
            internal HeatWaterBalance.SignalTotals Totals;
        }
        static CentreResult CentreTransfer(bool slow,bool reverse,int copies){
            var g=new ForecastGrip();var b=g.Rig.State;
            var intent=b.Mind.Intention;var action=b.Action;var goal=b.Target;int seed=b.Seed;
            double predicted=0;
            var traffic=new[]{new Window[500],new Window[500]};
            var recovery=new[]{new Window[500],new Window[500]};
            for(int n=0;n<=32;n++){
                int at=n*650;
                bool novel=n==32,other=n%4==1||n%4==2;
                g.Units.Clear();
                CentreInput(g,at,other,novel,copies);
                if(novel){
                    CentreBill(g,traffic,250,FootTransmission.Raw);
                    CentreBill(g,recovery,250,FootTransmission.ActivityRecovery);
                }
                int sign=(other?-1:1)*(novel&&reverse?-1:1);
                for(int t=251;t<=500;t++){
                    double change=novel?.1*BranchDepth(Life.Unit((t-350)/200.0),1,slow):
                        .08*Life.Unit((t-250)/50.0);
                    g.Read(at+t,.5+sign*change,copies,novel);
                }
                if(g.Memory.Latest.HasValue||g.Memory.OpposedTimeExamples!=n)
                    throw new Exception("Unconfirmed timing learned");
                if(novel){
                    CentreBill(g,traffic,500,FootTransmission.Raw);
                    CentreBill(g,recovery,500,FootTransmission.ActivityRecovery);
                }
                double shift=novel?.1*BranchDepth(.75,1,slow):.08;
                g.Read(at+501,.5+sign*shift,copies,novel);
                var score=g.Memory.Latest.Value;
                var r=score.Relays.Value;var p=r.OpposedTime;
                if(r.HasCount||r.HasMoment||r.HasQuadratic||r.HasPhase||r.Opposition.Distinct||
                    !p.Distinct||p.Prior!=n||g.Memory.OpposedTimeExamples!=n+1||
                    !NearToe(r.Opposition.Error,shift))throw new Exception("Timing comparison lost a control");
                if(novel){
                    predicted=4*7.0/125*(p.SlowGain*p.SlowShare+p.RecentGain*p.RecentShare);
                    if(!NearToe(p.Error,Math.Abs(sign*shift-predicted))||
                        (reverse?p.Error<=shift:p.Error>=shift))throw new Exception("Unexpected timing forecast");
                    var line=CareReading.GripForecastLine(score);
                    if(!line.Contains("ortalama zamanı")||line.Contains("ayırt etmiyor"))
                        throw new Exception("Inconsistent timing display");
                    Console.WriteLine("    Centre slow {0} reversed {1} prediction {2:F9} held {3:F9} timing {4:F9}",
                        slow,reverse,predicted,shift,p.Error);
                }
                g.Trace.Observe(b,g.Rig.Pose,null,10+(at+550)*.001,null);
            }
            if(seed!=b.Seed||action!=b.Action||goal!=b.Target||intent!=b.Mind.Intention||
                g.Memory.OpposedExamples!=0||g.Memory.QuadraticExamples!=0)
                throw new Exception("Timing readout changed the bird or another clue");
            var bill=HeatWaterBalance.TransitBill(traffic[0],SensoryFlux(),traffic[1],8,0);
            double energy=SkinClosure(bill,8,0);
            Console.WriteLine("    Centre work {0:F9} heat {1:F9} water {2:F9} emissions {3} relay {4}",
                energy,energy*.625,-energy*.0625,bill.Signals.Emissions,bill.Signals.Relays);
            var alternative=HeatWaterBalance.TransitBill(recovery[0],SensoryFlux(),recovery[1],8,.001);
            double activity=SkinClosure(alternative,8,.001);
            Console.WriteLine("    Centre active {0:F9} heat {1:F9} water {2:F9} emissions {3} relay {4} at500 {5:F9}",
                activity,activity*.625,-activity*.0625,alternative.Signals.Emissions,alternative.Signals.Relays,
                alternative.Body.WaterChangeMg.Value);
            return new CentreResult{Forecast=predicted,FixedJ=energy,ActivityJ=activity,
                At500Mg=alternative.Body.WaterChangeMg.Value,Totals=alternative.Signals};
        }

        // Only the release amount separates the two speed estimates
        // inside this 500 ms interval. Settle the draw already incurred,
        // never the future arrivals of signals that are still travelling.
        static void CentreCosts(CentreResult a,CentreResult b){
            var x=a.Totals;var y=b.Totals;
            double diff=(x.ReleaseWeight-y.ReleaseWeight)*.001/.75;
            Console.WriteLine("    Centre work difference {0:F9} · in transit {1}",diff,x.Emissions-x.Arrivals);
            if(x.Emissions!=y.Emissions||x.Arrivals!=y.Arrivals||x.Relays!=y.Relays||
                !NearToe(a.FixedJ,b.FixedJ)||!NearToe(a.At500Mg,b.At500Mg)||!(diff>0)||
                !NearToe(a.ActivityJ-b.ActivityJ,diff))throw new Exception("Unmatched physiological comparison");
        }

        static void CentreTransferStudy(){
            var a=CentreTransfer(true,false,1);
            var b=CentreTransfer(false,false,1);
            var c=CentreTransfer(true,true,3);
            var d=CentreTransfer(false,true,3);
            if(!NearToe(a.Forecast,b.Forecast)||!NearToe(a.Forecast,c.Forecast)||!NearToe(a.Forecast,d.Forecast))
                throw new Exception("Future speed leaked");
            CentreCosts(a,b);CentreCosts(c,d);
            Check(a.Forecast>0,"İlk atım ve sayı aynıyken ortalama zaman bilgisi yeni parmaklarda sınandı. Giriş hızı sonradan değişince salım maliyeti değişebiliyor");
        }
    }
}
