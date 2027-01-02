using System;
using Record=Tunek.HeatWaterBalance.ShearTrace.ContactTrace;
using Account=Tunek.HeatWaterBalance.ShearTrace.ContactTrace.RecoveryAccount;
using Power=Tunek.HeatWaterBalance.RefillPower;
using Motion=Tunek.HeatWaterBalance.ObliqueContact.DrivenSlip;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class ContactLimitStudy {
            // Compare a forecast with three revisions at exactly the
            // original time and surface location. No post-impact drive.
            // Find a retrospective cut beyond all contact and arrivals
            // for the four versions together, including any late firing.
            static int Last(Record r,Motion m,double onset){
                int end=(int)Math.Ceiling(onset+1000*m.Contact.Normal.Duration);
                for(int t=250;t>end;t--)if(r.Read(t,Record.Source.Combined).Arrivals!=0)return t;
                return end;
            }
            static readonly int[] later={0,32,128,512};
            static readonly string[] variants={"normal","tangent","both"};
            readonly int[,] changed=new int[3,4],ties=new int[3,4];
            readonly int[] ready=new int[4];
            readonly int[] instant=new int[3],instantTies=new int[3],switched=new int[3];
            int count,again,more;
            double worst;
            readonly int[,,] signs=new int[512,3,4];

            static int Sign(double d){return Math.Abs(d)<=1e-10?0:Math.Sign(d);}
            static double Water(Account a){return a.Balance.Body.WaterChangeMg.Value;}
            // Same cost, different time. Replay a zero-lag response
            // rather than subtracting pending water from the observation.
            static Account Immediate(Record r,Power power){
                var flux=SensoryFlux();flux.EvaporationMgPerSec=null;
                flux.SkinMgPerSec=flux.RespiratoryMgPerSec=.125;
                return r.Account(Record.Source.Combined,0,flux,.5,4,.5,ReserveUnit,ReserveUnit,
                    .5*ReserveUnit,ReserveUnit,shearSupply,new HeatWaterBalance.RespiratoryLag(.1875,0),
                    power,1,.25,true,32,true);
            }
            internal void Note(int k,Impact planned,Impact observed,Impact tangent,Impact normal,
                double onset,double phase,int samples,double gain,Power power){
                var paths=new[]{new Motion(planned,0),new Motion(normal,0),new Motion(tangent,0),new Motion(observed,0)};
                var initial=new Record[4];
                int end=0;
                for(int i=0;i<4;i++){
                    initial[i]=ContactSample(paths[i],onset,phase,samples,gain);
                    end=Math.Max(end,Last(initial[i],paths[i],onset));
                }
                if(end>=250)throw new Exception("Incomplete arrival window in group "+k);
                var reference=new double[4];
                double baseline=0,fastWater=0;
                for(int i=0;i<4;i++){
                    var r=ContactSample(paths[i],onset+(250-end),phase,samples,gain);
                    var readings=new Account[later.Length];
                    for(int t=0;t<later.Length;t++){
                        readings[t]=RecoveryBill(r,power,1,mechanical:true,afterInputMs:later[t],checkLimit:true);
                        if(readings[t].Limit.HasValue)ready[t]++;
                    }
                    var cut=readings[0];var finish=readings[3];
                    if(cut.InTransit!=0||!finish.Limit.HasValue||
                        !finish.Balance.Signals.Equals(RecoveryBill(initial[i],power,1).Balance.Signals))
                        throw new Exception("Contact did not settle on the shared clock");
                    if(finish.Balance.Signals.Relays>cut.Balance.Signals.Relays){
                        again++;
                        if(cut.Limit.HasValue)throw new Exception("Premature certification");
                    }
                    if(finish.Balance.LeftMinimumJ>cut.Balance.LeftMinimumJ+1e-10)more++;
                    double limit=Water(finish)+finish.Limit.Value.Cost.WaterMg;
                    var s=finish.Balance.Signals;
                    // Independent endpoint from the entire signal count,
                    // regardless of power scheduling or the respiratory lag.
                    double input=ReserveUnit*(s.Emissions+s.Arrivals+s.ReleaseWeight+.5*s.Relays)/.75;
                    worst=Math.Max(worst,Math.Abs(limit+input/16));
                    if(i==0)baseline=limit;
                    int outcome=Sign(limit-baseline);
                    var fast=Immediate(r,power);var lag=readings[1];
                    double vapor=lag.Balance.PendingBreathMg;
                    if(!fast.Limit.HasValue||!lag.Limit.HasValue||fast.Balance.PendingBreathMg!=0||
                        fast.Balance.LeftMinimumJ!=lag.Balance.LeftMinimumJ||
                        fast.Balance.Body.MetabolicJ!=lag.Balance.Body.MetabolicJ)
                        throw new Exception("Unmatched respiration control");
                    worst=Math.Max(worst,Math.Abs(Water(fast)+fast.Limit.Value.Cost.WaterMg-limit));
                    worst=Math.Max(worst,Math.Abs(Water(lag)-Water(fast)-vapor));
                    worst=Math.Max(worst,Math.Abs(lag.Balance.Body.StoredJ.Value-
                        fast.Balance.Body.StoredJ.Value-2*vapor));
                    if(i==0)fastWater=Water(fast);
                    int immediate=Sign(Water(fast)-fastWater)*outcome;
                    if(i>0){
                        if(immediate<0)instant[i-1]++;
                        if(immediate==0)instantTies[i-1]++;
                    }
                    for(int t=0;t<later.Length;t++){
                        var a=readings[t];
                        if(a.Limit.HasValue){
                            var c=a.Limit.Value;
                            worst=Math.Max(worst,Math.Abs(Water(a)+c.Cost.WaterMg-limit));
                            if(c.MinimumHighJ<finish.Balance.LeftMinimumJ-1e-10||
                                c.MinimumLowJ>finish.Balance.LeftMinimumJ+1e-10)
                                throw new Exception("Reserve outside bounds");
                        }
                        if(i==0){reference[t]=Water(a);continue;}
                        int at=Sign(Water(a)-reference[t]);
                        int flag=at*outcome;
                        if(flag<0)changed[i-1,t]++;
                        if(flag==0)ties[i-1,t]++;
                        signs[k,i-1,t]=flag;
                        if(t==1&&flag<0&&immediate>0)switched[i-1]++;
                    }
                }
                count++;
            }

            internal void Report(int samples,ContactLimitStudy coarse){
                Console.WriteLine("    Quiet limit grid {0} groups {1} ready {2} late relay {3} higher minimum {4} worst {5:E4}",
                    samples,count,string.Join("/",ready),again,more,worst);
                for(int i=0;i<3;i++){
                    var summary=new string[4];
                    for(int j=0;j<4;j++){
                        int different=0;
                        if(coarse!=null)for(int k=0;k<512;k++)if(signs[k,i,j]!=coarse.signs[k,i,j])different++;
                        summary[j]=changed[i,j]+"/"+ties[i,j]+"/"+different;
                    }
                    Console.WriteLine("    Quiet limit {0} reversed/tied/grid change {1} immediate at 32 ms {2}/{3} switched {4}",
                        variants[i],string.Join(" ",summary),instant[i],instantTies[i],switched[i]);
                }
                Check(count==64&&ready[3]==256&&again>0&&worst<1e-10&&switched[2]>0&&changed[2,1]>instant[2],
                    samples+" · Kuyruk boşalınca iletim hâlâ sürebiliyor, toparlanma sonrası su hesabı tüm sinyallerle tutarlı");
            }
        }
    }
}
