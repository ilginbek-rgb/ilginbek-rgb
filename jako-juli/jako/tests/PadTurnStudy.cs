using System;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        // Equal translating masses. Moving one unit of rotational response
        // from the wood to the pad leaves the contact inverse mass unchanged.
        // Sliding, force and loss then agree throughout the entire pulse.
        sealed class PadTurnStudy {
            readonly PhaseComparison split=new PhaseComparison(),free=new PhaseComparison(),speed=new PhaseComparison();
            int moving,loss,moved,flipped,loose,looseFlip,updated,updatedFlip;
            double gap,distance,dissipated;
            internal void Geometry(Impact locked,Impact matched,Impact turning){
                if(locked.Stop!=matched.Stop)throw new Exception("Stop time changed");
                for(int i=0;i<=32;i++){
                    double t=locked.Normal.Duration*i/32;
                    var a=locked.At(t);var b=matched.At(t);
                    if(a.SlipM!=b.SlipM||a.ShearPerKg!=b.ShearPerKg||a.RelativeMps!=b.RelativeMps||
                        a.Loss.EnergyJ!=b.Loss.EnergyJ||!NearToe(a.BodyMps,b.BodyMps)||a.SupportMps!=b.SupportMps||
                        !NearToe(locked.FootprintAt(t)-matched.FootprintAt(t),b.PadTravelM))
                        throw new Exception("Unmatched transfer of rotational response");
                }
                gap+=Math.Abs(matched.FootprintAt(1)-locked.FootprintAt(1));
                if(matched.Stop.HasValue&&Math.Abs(matched.FootprintAt(1)-matched.FootprintAt(matched.Stop.Value))>1e-10)
                    moving++;
                double delta=locked.At(1).Loss.EnergyJ-turning.At(1).Loss.EnergyJ;
                if(delta>1e-12)loss++;
                if(delta< -1e-12)throw new Exception("Extra rotation raised sliding loss at rest");
                dissipated+=delta;
                distance+=Math.Abs(locked.SlipAt(1)-turning.SlipAt(1));
            }
            internal void Read(int bit,ref ToeClockComparison result,HeatWaterBalance.RefillPower law,
                RecontactReading locked,RecontactReading matched,RecontactReading turning,RecontactReading steady){
                var a=PowerAccount(locked.Low,locked.High,law);
                var b=PowerAccount(turning.Low,turning.High,law);
                split.Add(locked,matched,a,PowerAccount(matched.Low,matched.High,law));
                free.Add(locked,turning,a,b);
                speed.Add(steady,turning,PowerAccount(steady.Low,steady.High,law),b);
                result.Split.Note(bit,locked.Sign,matched.Sign);
                result.Free.Note(bit,locked.Sign,turning.Sign);
                result.TurningSpeed.Note(bit,steady.Sign,turning.Sign);
            }
            internal void Compare(ToeClockComparison a,ToeClockComparison b){
                if((a.Split.Different&b.Split.Different)==255)moved++;
                if(a.Split.SameFlip(b.Split))flipped++;
                if((a.Free.Different&b.Free.Different)==255)loose++;
                if(a.Free.SameFlip(b.Free))looseFlip++;
                if((a.TurningSpeed.Different&b.TurningSpeed.Different)==255)updated++;
                if(a.TurningSpeed.SameFlip(b.TurningSpeed))updatedFlip++;
            }
            internal void Summary(int paths,int samples,bool refined){
                Console.WriteLine("    Pad turn {0} rolling {1} separation um {2:F6} loss drops {3} mJ/kg {4:F7} slip um {5:F6}",
                    samples,moving,1e6*gap/paths,loss,1000*dissipated/paths,1e6*distance/paths);
                foreach(var p in new[]{split,free,speed}){
                    Console.WriteLine("    Pad turn {0} {1} pairs {2} arrivals {3} changed {4} mJ/kg {5:F7} heat {6:F7} ng/kg {7:F7}",
                        samples,p==split?"split":p==free?"free":"speed",p.Total,p.Arrivals,p.Orders,
                        1000*p.Paid/p.Total,1000*p.Heat/p.Total,1e6*p.Water/p.Total);
                    if(p.Total!=paths*8||p.Arrivals==0||p.Paid<=0||p.Heat<=0||p.Water<=0)
                        throw new Exception("Incomplete rolling comparison");
                }
                if(!refined)return;
                Console.WriteLine("    Pad turn split {0}/{1} free {2}/{3} speed {4}/{5}",
                    moved,flipped,loose,looseFlip,updated,updatedFlip);
                Check(moving>0&&gap>0&&moved>0&&flipped>0&&loss>0&&distance>0&&loose>0&&updated>0,
                    "Kayma ve mekanik kayıp aynı kalsa bile dönüşün iki yüzeye dağılımı duyu sinyalini ve enerji maliyetini değiştirebiliyor");
            }
        }
    }
}
