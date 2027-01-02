using System;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Round=Tunek.HeatWaterBalance.RoundEntry;
using Balance=Tunek.HeatWaterBalance.FootBalance;

namespace Tunek
{
    public static partial class Checks
    {
        // Cut the external force at the start or end of static traction.
        // Match normal load, first contact, sliding and mechanical loss
        // within each pair. The two cuts differ in angular impulse.
        sealed class RollingCuts {
            internal readonly Motion Early,Late;
            internal readonly double Shift;
            internal RollingCuts(Impact hit,double drive){
                Early=new Motion(hit,drive,Motion.DriveLimit.HoldStart);
                Late=new Motion(hit,drive,Motion.DriveLimit.HoldEnd);
                var a=new Motion.FootprintPath(Early);
                var b=new Motion.FootprintPath(Late);
                double end=hit.Normal.Duration,u=Early.DriveSeconds,v=Late.DriveSeconds;
                if(!NearToe(Early.Distance,Late.Distance)||!NearToe(Early.LossJ,Late.LossJ))
                    throw new Exception("Unmatched cuts");
                // These fixtures have equal masses, wood factor two and
                // toe factor one. During a hold the footprint accelerates
                // by one fifth of the reversed drive. It coasts afterwards.
                for(int i=0;i<=64;i++){
                    double t=i*end/64,stop=Math.Max(u,Math.Min(v,t));
                    double extra=-.2*drive*(stop-u)*(t-.5*(stop+u));
                    if(!NearToe(Early.SlipAt(t),Late.SlipAt(t))||!NearToe(Early.LossAt(t),Late.LossAt(t))||
                        !NearToe(b.At(t)-a.At(t),extra))throw new Exception("Unmatched rolling path");
                }
                Shift=b.At(end)-a.At(end);
            }
        }

        sealed class CutHistory {
            readonly PhaseComparison pair=new PhaseComparison();
            int held,every,flip;
            double shift,peak;
            internal double[] Read(Round hit,Impact contact,double drive,double phase,int samples,double gain,
                HeatWaterBalance.RefillPower law,ref RimMasks masks){
                var cuts=new RollingCuts(contact,drive);
                shift+=Math.Abs(cuts.Shift);peak=Math.Max(peak,Math.Abs(cuts.Shift));
                if(cuts.Early.DriveSeconds<contact.Normal.Duration)held++;
                double centre=hit.SurfacePhase(64,phase);
                var costs=new double[8];
                for(int i=0;i<8;i++){
                    double at=1000*hit.Time+(i+.5)/8-.5;
                    Func<Motion,RecontactReading> read=motion=>RecontactRecord(null,
                        new RecontactLoad(contact,at,centre,samples:samples,driven:motion),96,at,gain,true);
                    var a=read(cuts.Early);
                    Balance x=PowerAccount(a.Low,a.High,law);
                    // No hold means identical motion. Include the zeros.
                    bool same=cuts.Early.DriveSeconds==contact.Normal.Duration;
                    var b=same?a:read(cuts.Late);
                    var y=same?x:PowerAccount(b.Low,b.High,law);
                    costs[i]=pair.Add(a,b,x,y);
                    masks.Note(1<<i,a.Sign,b.Sign);
                }
                return costs;
            }
            internal void Compare(RimMasks coarse,RimMasks fine){
                if((coarse.Different&fine.Different)==255)every++;
                if(coarse.SameFlip(fine))flip++;
            }
            internal void Report(string key,int samples){
                Console.WriteLine("    Pivot {0} grid {1} held {2} shift mean/max um {3:F6}/{4:F6} arrivals {5} order {6} every {7} flip {8}",
                    key,samples,held,1e6*shift/128,1e6*peak,pair.Arrivals,pair.Orders,every,flip);
                Console.WriteLine("    Pivot {0} grid {1} n {2} paid mJ/kg {3:F7} heat {4:F7} water ng/kg {5:F7}",
                    key,samples,pair.Total,1000*pair.Paid/pair.Total,1000*pair.Heat/pair.Total,1e6*pair.Water/pair.Total);
                if(pair.Total!=1024||held==0||pair.Arrivals==0||pair.Paid==0||pair.Water==0||pair.Heat==0)
                    throw new Exception("Unobserved rolling cut");
            }
        }
        sealed class DrivenPadStudy {
            readonly CutHistory steady=new CutHistory(),changing=new CutHistory();
            int opposite;
            internal void Read(Round old,Impact a,Round updated,Impact b,double drive,double phase,
                int samples,double gain,HeatWaterBalance.RefillPower law,ref ToeClockComparison masks){
                var x=steady.Read(old,a,drive,phase,samples,gain,law,ref masks.CutSteady);
                var y=changing.Read(updated,b,drive,phase,samples,gain,law,ref masks.CutChanging);
                for(int i=0;i<x.Length;i++)
                    if(x[i]*y[i]<0&&Math.Min(Math.Abs(x[i]),Math.Abs(y[i]))>=.0001)opposite++;
            }
            internal void Compare(ToeClockComparison coarse,ToeClockComparison fine){
                steady.Compare(coarse.CutSteady,fine.CutSteady);
                changing.Compare(coarse.CutChanging,fine.CutChanging);
            }
            internal void Report(int samples){
                steady.Report("steady",samples);changing.Report("changing",samples);
                Console.WriteLine("    Pivot {0} opposite {1}",samples,opposite);
                Check(opposite>0,"Aynı teğetsel ivmede giriş hızı, tutunma sırasında uygulanan kuvvetin sinyal maliyetine etkisini değiştirebiliyor");
            }
        }
    }
}
