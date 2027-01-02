using System;
using Window=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        // Three identical loading cycles end on an even split. Only
        // after the 3000 ms forecast do the four contact paths diverge.
        struct HistoryBranchResult {
            internal GripHistory.Trial Trial;
            internal double Input;
        }
        static double BranchShift(int t,bool slow,bool reverse){
            return t<=3000?.10*Math.Sin(2*Math.PI*t/1000):
                (reverse?-.10:.10)*BranchDepth(Life.Unit((t-3100)/200.0),1,slow);
        }
        static HistoryBranchResult HistoryBranch(bool slow,bool reverse,int copies){
            const int issue=3000,end=issue+250;
            var g=new ForecastGrip();var unobserved=new PlantarAfferents();
            var traffic=new[]{new Window[end],new Window[end]};
            double shift=0;
            for(int t=0;t<=end;t++){
                shift=BranchShift(t,slow,reverse);
                g.Read(t,.5+shift,copies);
                unobserved.Observe(10+t/1000.0,g.Pads);
                if(t>0&&t%250==0){
                    CentreBill(g,traffic,t,FootTransmission.ActivityRecovery);
                    for(int ms=t-249;ms<=t;ms++)for(int foot=0;foot<2;foot++){
                        var check=new Window();
                        for(int c=0;c<3;c++)
                            check.Include(unobserved.FootTick(ms,foot,c,FootTransmission.ActivityRecovery));
                        if(!check.Equals(traffic[foot][ms-1]))
                            throw new Exception("Reading tonic pulses changed the energy inputs");
                    }
                }
            }
            if(g.Memory.Latest.Value.Tick!=issue)throw new Exception("Unconfirmed score escaped");
            g.Read(end+1,.5+shift,copies);
            var score=g.Memory.Latest.Value;
            var h=score.History.Value;
            if(score.Tick!=end||h.Prior!=9||
                !NearToe(h.TrendError,Math.Abs(shift-.1*(h.Last-h.Previous)))||
                !NearToe(h.Error,Math.Abs(.5+shift-h.FirstFoot)))
                throw new Exception("Inconsistent branch score");
            // Only the recorded impulses enter the energy account.
            // Settle work already drawn in this interval, excluding
            // any future cost of signals still travelling at its end.
            var balance=HeatWaterBalance.TransitBill(traffic[0],SensoryFlux(),traffic[1],96,.001);
            double input=SkinClosure(balance,96,.001);
            Console.WriteLine("    Load history branch slow {0} reversed {1} copies {2} predicted {3:F9} target {4:F9} "+
                "error {5:F9} input {6:F9} heat {7:F9} water {8:F9} travelling {9}",slow,reverse,copies,
                h.FirstFoot,shift+.5,h.Error,input,.625*input,-.0625*input,
                balance.Signals.Emissions-balance.Signals.Arrivals);
            var q=score.Revision.Value;
            if(!NearToe(q.Elapsed,.025)||!NearToe(q.OriginalError,h.Profile.Error)||
                !NearToe(q.Error,Math.Abs(.5+shift-q.FirstFoot)))
                throw new Exception("Different branch reference on second reading");
            Console.WriteLine("    Revision branch slow {0} reversed {1} forecast {2:F9} error {3:F9} pressure {4:F9} contrast {5:F9}",
                slow,reverse,q.FirstFoot,q.Error,q.PressureError,q.ContrastError);
            return new HistoryBranchResult{Trial=h,Input=input};
        }

        static void HistoryBranchChecks(){
            PressureBranchStudy();
            var reference=HistoryBranch(true,false,1);
            foreach(bool slow in new[]{true,false})foreach(bool reverse in new[]{false,true}){
                var r=HistoryBranch(slow,reverse,3);
                var a=r.Trial;var b=reference.Trial;
                var p=a.Profile;
                if(!NearToe(p.FirstFoot,b.Profile.FirstFoot)||p.Weight!=b.Profile.Weight||p.Prior!=11||
                    !NearToe(p.Error,Math.Abs(p.FirstFoot-.5-BranchShift(3250,slow,reverse))))
                    throw new Exception("Branch outcome changed an earlier pulse estimate");
                Console.WriteLine("    Profile branch slow {0} reversed {1} forecast {2:F9} error {3:F9} count {4:F9}",
                    slow,reverse,p.FirstFoot,p.Error,p.CountError);
                if(!NearToe(a.FirstFoot,b.FirstFoot)||!a.Weights.Equals(b.Weights)||
                    a.Last!=b.Last||a.Previous!=b.Previous)throw new Exception("A future speed changed the forecast");
                if(slow&&!reverse&&r.Input!=reference.Input)throw new Exception("Repeated work");
            }
            Check(reference.Trial.FirstFoot>.5,"Üç yük döngüsünden sonraki tahmin, dalın daha sonra değişen giriş hızını ve yükün yönünü önceden görmüyor");
        }
    }
}
