using System;
using Source=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.Source;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Balance=Tunek.HeatWaterBalance.FootBalance;

namespace Tunek
{
    public static partial class Checks
    {
        // Compare changes, never the sum of two whole body budgets.
        // All three readouts use the same opening stock and power limit.
        sealed class ContactComparison {
            internal readonly int[] Signs=new int[512];
            internal int Total,Same,Hidden,Lost,Opposed,Large,Reversed,Changed,Later;
            int overThreshold,example;
            double stock,heat,water,input,largestMinimum;
            Balance[] pair;
            static int Sign(double d){return Math.Abs(d)<1e-10?0:Math.Sign(d);}
            static double[] Delta(Balance a,Balance b){
                if(a.Signals.Emissions!=a.Signals.Arrivals||b.Signals.Emissions!=b.Signals.Arrivals)
                    throw new Exception("Unsettled traffic");
                return new[]{b.LeftMinimumJ-a.LeftMinimumJ,b.Body.MetabolicJ.Value-a.Body.MetabolicJ.Value,
                    b.Body.StoredJ.Value-a.Body.StoredJ.Value,b.Body.WaterChangeMg.Value-a.Body.WaterChangeMg.Value};
            }
            internal void Note(int k,Balance a,Balance b,Balance x,Balance y,bool fixedPressure){
                var old=Delta(a,b);var current=Delta(x,y);
                int p=Sign(old[0]),q=Sign(current[0]);
                // Map the pair of signs to 1..9. Zero marks an absent pair.
                Signs[k]=5+3*p+q;
                Total++;
                if(p==q)Same++;
                if(p==0&&q!=0)Hidden++;
                if(q==0&&p!=0)Lost++;
                if(p*q<0){
                    Opposed++;
                    double magnitude=Math.Min(Math.Abs(old[0]),Math.Abs(current[0]));
                    if(magnitude>=.00001)overThreshold++;
                    if(magnitude>largestMinimum){
                        largestMinimum=magnitude;example=k;pair=new[]{a,b,x,y};
                    }
                }
                if(Math.Abs(current[0]-old[0])>=.0001)Large++;
                if(Sign(current[0]-old[0])!=0)Changed++;
                if(x.QuietRefillMs!=y.QuietRefillMs)Later++;
                var first=PhaseComparison.Cost(a);var second=PhaseComparison.Cost(b);
                var start=PhaseComparison.Cost(x);var end=PhaseComparison.Cost(y);
                if(Sign(end[0]-start[0])*Sign(second[0]-first[0])<0)Reversed++;
                for(int i=0;i<3;i++)
                    if(fixedPressure&&!NearToe(second[i]-first[i],end[i]-start[i]))
                        throw new Exception("Shared power changed the final difference under fixed pressure");
                stock+=Math.Abs(current[0]-old[0]);input+=Math.Abs(current[1]-old[1]);
                heat+=Math.Abs(current[2]-old[2]);water+=Math.Abs(current[3]-old[3]);
            }
            internal void Report(string name,int samples,ContactComparison previous){
                int stable=0,repeated=0;
                if(previous!=null)for(int i=0;i<Signs.Length;i++){
                    if(Signs[i]==0&&previous.Signs[i]==0)continue;
                    if(Signs[i]==previous.Signs[i]){
                        stable++;
                        if(Signs[i]==3||Signs[i]==7)repeated++; // (-,+) or (+,-)
                    }
                }
                Console.WriteLine("    Shared {0} grid {1} n {2} same {3} hidden {4} lost {5} opposed {6} large {7} different {8} settled flips {9} time {10} stable {11} stable flips {12}",
                    name,samples,Total,Same,Hidden,Lost,Opposed,Large,Changed,Reversed,Later,stable,repeated);
                Console.WriteLine("    Shared {0} grid {1} mean absolute difference mJ/kg reserve {2:F7} input {3:F7} heat {4:F7} ng/kg water {5:F7}",
                    name,samples,1000*stock/Total,1000*input/Total,1000*heat/Total,1e6*water/Total);
                if(pair!=null)Console.WriteLine("    Shared {0} grid {1} both at least 0.01 {2} example {3} mJ/kg before {4:F7} to {5:F7} with both {6:F7} to {7:F7}",
                    name,samples,overThreshold,example,1000*pair[0].LeftMinimumJ,1000*pair[1].LeftMinimumJ,
                    1000*pair[2].LeftMinimumJ,1000*pair[3].LeftMinimumJ);
                if(Same+Hidden+Lost+Opposed!=Total||Total==0||previous!=null&&stable<Total*.85)
                    throw new Exception("Unstable contact signal comparison");
            }
        }

        sealed class ContactSupplyStudy {
            readonly Power law=new Power(.25,32,FootTickJ);
            readonly Power fixedPower=new Power(1,0,FootTickJ);
            readonly ContactComparison fixedHold=new ContactComparison();
            readonly ContactComparison entry=new ContactComparison(),hold=new ContactComparison();
            readonly SlidingHeatStudy sliding=new SlidingHeatStudy();
            readonly ImpactHeatStudy impact=new ImpactHeatStudy();
            readonly ContactRefillStudy terminals=new ContactRefillStudy();
            readonly ContactLimitStudy limits=new ContactLimitStudy();
            internal void Entry(int k,Impact planned,Impact observed,Impact tangent,Impact normal,
                double time,double phase,int samples,double gain){
                // Substitute entry velocities only. The original acquisition
                // time and patch are fixed. No drive after first touch.
                var before=new Motion(planned,0);var after=new Motion(observed,0);
                var x=ContactSample(before,128+time,phase,samples,gain);
                var y=ContactSample(after,128+time,phase,samples,gain);
                var original=ContactBill(x,Source.Combined,law);
                if((k/64+k%64)%8==0)limits.Note(k,planned,observed,tangent,normal,time,phase,samples,gain,law);
                terminals.Note(k,x,y,law);
                terminals.Shift(k,before,after,128+time,phase,samples,gain,law);
                entry.Note(k,ContactBill(x,Source.Pressure,law),ContactBill(y,Source.Pressure,law),
                    original,ContactBill(y,Source.Combined,law),false);
                var along=ContactSample(new Motion(tangent,0),128+time,phase,samples,gain);
                sliding.Note(k,x,along,law,original);
                impact.Note(k,x,ContactSample(new Motion(normal,0),128+time,phase,samples,gain),along,y,law);
                impact.Shift(k,planned,normal,tangent,observed,128+time,phase,samples,gain,law);
            }
            internal void Hold(int k,Motion first,Motion last,double time,double phase,int samples,double gain){
                var x=ContactSample(first,128+time,phase,samples,gain);
                var y=ContactSample(last,128+time,phase,samples,gain);
                for(int t=1;t<=250;t++)
                    if(!SameContactTick(x.Read(t,Source.Pressure),y.Read(t,Source.Pressure)))
                        throw new Exception("Hold changed pressure traffic");
                hold.Note(k,ContactBill(x,Source.Traction,law),ContactBill(y,Source.Traction,law),
                    ContactBill(x,Source.Combined,law),ContactBill(y,Source.Combined,law),true);
                // Keep the same maximum available power but remove the
                // activity response. The stock still refills over time.
                fixedHold.Note(k,ContactBill(x,Source.Traction,fixedPower),ContactBill(y,Source.Traction,fixedPower),
                    ContactBill(x,Source.Combined,fixedPower),ContactBill(y,Source.Combined,fixedPower),true);
            }
            internal void Report(int samples,ContactSupplyStudy coarse){
                entry.Report("speed",samples,coarse==null?null:coarse.entry);
                sliding.Report(samples,coarse==null?null:coarse.sliding);
                impact.Report(samples,coarse==null?null:coarse.impact);
                terminals.Report(samples,coarse==null?null:coarse.terminals);
                limits.Report(samples,coarse==null?null:coarse.limits);
                hold.Report("hold",samples,coarse==null?null:coarse.hold);
                fixedHold.Report("full",samples,coarse==null?null:coarse.fixedHold);
                if(coarse!=null){
                    Check(entry.Total==512&&entry.Opposed>0&&entry.Hidden>0&&entry.Reversed>0,
                        "Giriş hızları değişince basınç tek başına aynı ayağın rezerv değişiminin yönünü her zaman öngöremiyor");
                    Check(hold.Opposed>0&&hold.Later>0&&hold.Reversed==0&&fixedHold.Reversed==0&&
                        hold.Total==fixedHold.Total&&hold.Changed>0,
                        "Aynı basınç geçmişi tutunma sırasında gereken ilk rezervi etkiliyor. Tam toparlanmada iki koşulun maliyet farkı korunuyor");
                }
            }
        }
    }
}
