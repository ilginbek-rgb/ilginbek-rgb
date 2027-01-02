using System;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Power=Tunek.HeatWaterBalance.RefillPower;

namespace Tunek
{
    public static partial class Checks
    {
        // Four versions of one entry. Estimate the joint change by adding
        // changes from each axis alone, then compare with the actual pair.
        // Sum differences, never complete budgets with duplicated baseline.
        sealed class ImpactHeatStudy {
            struct Reading {
                internal double Heat,Normal,Sliding,Settled,Input,Water,Pressure,Traction;
                // Total signalling energy after full refill, calculated
                // directly from individual events before the shared account.
                static double Fuel(Record r,Source source){
                    double charge=0;
                    for(int t=1;t<=250;t++){
                        var p=r.Read(t,source);
                        charge+=p.Emitted+p.Arrivals+p.Sum+.5*p.RelayPulses;
                    }
                    return charge*ReserveUnit/.75;
                }
                internal Reading(Record r,Power power){
                    var bill=ContactBill(r,Source.Combined,power,heatShare:.25,includeImpactHeat:true);
                    if(bill.Signals.Emissions!=bill.Signals.Arrivals)
                        throw new Exception("Traffic outside the observation window");
                    var later=PhaseComparison.Cost(bill);
                    Heat=bill.Body.StoredJ.Value;
                    Normal=r.ImpactHeat(250);Sliding=.25*r.SlidingLoss(250);
                    Pressure=Fuel(r,Source.Pressure);Traction=Fuel(r,Source.Traction);
                    Input=later[0];Settled=later[1];Water=later[2];
                }
            }
            static int Sign(double d){return Math.Abs(d)<1e-10?0:Math.Sign(d);}
            static int Opposite(double x,double y){return Sign(x)*Sign(y)<0?Sign(y):0;}
            static double Residual(double before,double normal,double tangent,double after){
                return (after-before)-((normal-before)+(tangent-before));
            }
            readonly int[] reversal=new int[512],interaction=new int[512];
            int total,flipped,large,settled,opposed,opposedLarge,afterward,waterOpposed;
            double normalMean,slideMean,nerveMean,waterMean,wholeMean;
            int example,pressureCount,tractionCount,checkedOffsets,consistent;
            readonly int[] repeat=new int[512];
            double strongest;
            double[] values;

            internal void Note(int k,Record plan,Record normal,Record tangent,Record joint,Power power){
                var a=new Reading(plan,power);var b=new Reading(normal,power);
                var c=new Reading(tangent,power);var d=new Reading(joint,power);
                if(a.Normal!=c.Normal||b.Normal!=d.Normal)
                    throw new Exception("Tangential update changed normal dissipation");
                double impact=d.Normal-a.Normal,change=d.Heat-a.Heat,paid=d.Settled-a.Settled;
                double predicted=(b.Heat-a.Heat)+(c.Heat-a.Heat);
                double inferred=(b.Settled-a.Settled)+(c.Settled-a.Settled);
                double extra=Residual(a.Input,b.Input,c.Input,d.Input);
                double water=Residual(a.Water,b.Water,c.Water,d.Water);
                double slide=Residual(a.Sliding,b.Sliding,c.Sliding,d.Sliding);
                double pressure=Residual(a.Pressure,b.Pressure,c.Pressure,d.Pressure);
                double traction=Residual(a.Traction,b.Traction,c.Traction,d.Traction);
                if(!NearToe(extra,pressure+traction))throw new Exception("Pathway charges disagree with refill");
                if(Sign(pressure)!=0)pressureCount++;
                if(Sign(traction)!=0)tractionCount++;
                // Normal heat cancels exactly in the interaction. The rest
                // is sliding plus the cost of the changed sensory events.
                if(!NearToe(paid-inferred,slide+.625*extra)||!NearToe(water,-.0625*extra))
                    throw new Exception("Missing work or water in combined entry");
                total++;
                normalMean+=Math.Abs(impact);
                slideMean+=Math.Abs(slide);nerveMean+=Math.Abs(.625*extra);
                waterMean+=Math.Abs(water);wholeMean+=Math.Abs(paid-inferred);
                reversal[k]=Opposite(change-impact,change);
                if(reversal[k]!=0){
                    flipped++;
                    if(Math.Min(Math.Abs(change-impact),Math.Abs(change))>=.00001)large++;
                }
                if(Opposite(paid-impact,paid)!=0)settled++;
                interaction[k]=Opposite(predicted,change);
                if(interaction[k]!=0){
                    opposed++;
                    double strength=Math.Min(Math.Abs(predicted),Math.Abs(change));
                    if(strength>=.00001)opposedLarge++;
                    if(strength>strongest){
                        example=k;strongest=strength;
                        values=new[]{1e6*(b.Heat-a.Heat),1e6*(c.Heat-a.Heat),1e6*predicted,1e6*change,
                            1e6*impact,1e6*inferred,1e6*paid,1e6*water,
                            1e6*pressure,1e6*traction,1e6*slide};
                    }
                }
                if(Opposite(inferred,paid)!=0)afterward++;
                if(Opposite((b.Water-a.Water)+(c.Water-a.Water),d.Water-a.Water)!=0)waterOpposed++;
            }
            // Only a reversal at the original phase can persist across
            // all four phases. Re-run those cases on the finer grid.
            internal void Shift(int k,Impact planned,Impact normal,Impact tangent,Impact joint,
                double onset,double phase,int samples,double gain,Power power){
                if(samples!=256||interaction[k]==0)return;
                checkedOffsets++;
                for(int j=1;j<=3;j++){
                    double at=onset+.25*j;
                    Func<Impact,double> heat=m=>ContactBill(
                        ContactSample(new Motion(m,0),at,phase,samples,gain),Source.Combined,power,
                        heatShare:.25,includeImpactHeat:true).Body.StoredJ.Value;
                    double a=heat(planned),b=heat(normal),c=heat(tangent),d=heat(joint);
                    if(Opposite((b-a)+(c-a),d-a)==interaction[k])repeat[k]++;
                }
                if(repeat[k]==3)consistent++;
            }
            internal void Report(int samples,ImpactHeatStudy coarse){
                int stable=0,repeated=0;
                if(coarse!=null)for(int k=0;k<total;k++){
                    if(reversal[k]!=0&&reversal[k]==coarse.reversal[k])stable++;
                    if(interaction[k]!=0&&interaction[k]==coarse.interaction[k])repeated++;
                }
                Console.WriteLine("    Impact grid {0} n {1} flips {2} large {3} stable {4} settled {5} opposed {6} large {7} repeated {8} settled {9} water {10}",
                    samples,total,flipped,large,stable,settled,opposed,opposedLarge,repeated,afterward,waterOpposed);
                Console.WriteLine("    Impact grid {0} mean absolute normal uJ/kg {1:F6} residuals sliding {2:F6} sensory {3:F6} total {4:F6} water ng/kg {5:F6}",
                    samples,1e6*normalMean/total,1e6*slideMean/total,1e6*nerveMean/total,
                    1e6*wholeMean/total,1e6*waterMean/total);
                Console.WriteLine("    Impact grid {0} nonadditive pressure {1} traction {2} checked {3} all phases {4} example phases {5}",
                    samples,pressureCount,tractionCount,checkedOffsets,consistent,repeat[example]+1);
                if(values!=null)Console.WriteLine("    Impact grid {0} pair {1} N T sum joint impact settledSum settledJoint waterResidual pressureFuel tractionFuel sliding {2}",
                    samples,example,string.Join(" ",values));
                if(coarse!=null)Check(total==512&&stable>0&&repeated>0&&waterMean>0&&slideMean>0&&
                    checkedOffsets==opposed&&pressureCount+tractionCount>0,
                    "Giriş hızının iki bileşeni birlikte değişince ısı farkının yönü ayrı değişimlerin toplamından farklı olabiliyor");
            }
        }
    }
}
