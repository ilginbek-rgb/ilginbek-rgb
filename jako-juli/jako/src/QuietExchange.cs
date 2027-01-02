using System;
using Change=Tunek.HeatWaterBalance.SkinSeries.Replenishment.Change;

namespace Tunek
{
    internal sealed partial class HeatWaterBalance
    {
        internal sealed partial class RefillPower
        {
            internal sealed partial class Replay
            {
                // A fixed snapshot. No new draws, including any from
                // signals still in transit. Each query starts at the same
                // endpoint. Only exchange above background is reported.
                internal sealed class QuietExchange {
                    readonly Replay saved;
                    readonly double early,late,donor,receiver,share,unit,efficiency,energy,water,opening;
                    readonly double? latent;
                    readonly bool leftFirst;
                    readonly int? first;
                    readonly RespiratoryLag lag;
                    internal readonly int? FullMs;

                    internal QuietExchange(Replay source,double leftJ,double rightJ,double share,SensoryReserve supply,
                        RespiratoryLag lag,double opening,double energy,double water,double? latent){
                        if(source==null||supply==null)throw new ArgumentNullException();
                        Validate(energy,"energy");Validate(water,"water");Validate(opening,"opening");Validate(latent,"latent");
                        if(energy==0||latent==0)throw new ArgumentOutOfRangeException();
                        if(lag==null&&opening!=0)throw new ArgumentException("Missing respiratory response");
                        if(!source.Both&&(source.Side==0?rightJ:leftJ)!=0)
                            throw new ArgumentException("Debt on unobserved side");
                        // Treat a single active side as paired with a full
                        // opposite foot. Do not retain a mutable replay.
                        saved=new Replay(source.law){
                            active=source.Side==0?source.active:0,
                            second=source.Both?source.second:source.Side==1?source.active:0};
                        this.lag=lag;this.opening=opening;this.share=share;
                        this.energy=energy;this.water=water;this.latent=latent;
                        efficiency=supply.Efficiency;
                        unit=.5*supply.RechargeW*PlantarAfferents.Step*efficiency;
                        FullMs=saved.QuietBoth(leftJ,rightJ,unit,share,out leftFirst,out first);
                        early=leftFirst?leftJ:rightJ;late=leftFirst?rightJ:leftJ;
                        donor=leftFirst?saved.active:saved.second;
                        receiver=leftFirst?saved.second:saved.active;
                    }
                    // While neither active side fills, the summed input
                    // consists of a steady floor and one geometric series.
                    // Both use the same respiratory clock. Age the opening
                    // stock only once, even when both feet supply input.
                    void Block(ref Change v,int count,double capacity,double activity){
                        if(count==0||lag==null)return;
                        var law=saved.law;
                        double scale=unit/efficiency;
                        lag.Repeat(count,scale*capacity*law.standby,ref v.PendingMg,ref v.EvaporatedMg);
                        double pending=0,lost=0;
                        lag.RepeatFading(count,scale*activity*(1-law.standby),law.rate,ref pending,ref lost);
                        v.PendingMg=Finite(v.PendingMg+pending).Value;
                        v.EvaporatedMg=Finite(v.EvaporatedMg+lost).Value;
                    }
                    void Pay(ref Change v,double paid){
                        if(lag!=null)lag.Repeat(1,paid/efficiency,ref v.PendingMg,ref v.EvaporatedMg);
                    }

                    internal Change At(int ticks){
                        if(ticks<0)throw new ArgumentOutOfRangeException("ticks");
                        var v=new Change{PendingMg=opening};
                        double a=early,b=late;
                        int t=first.HasValue?Math.Min(ticks,Math.Max(0,first.Value-1)):ticks;
                        Block(ref v,t,2,donor+receiver);
                        double x=Math.Min(a,unit*saved.TicksAtFullPower(t,donor));
                        double y=Math.Min(b,unit*saved.TicksAtFullPower(t,receiver));
                        a-=x;b-=y;
                        double paid=x+y;
                        if(t<ticks&&first>0){
                            // Only the unused fraction of the donor's line
                            // can be offered on the first boundary tick.
                            double spare=Life.Unit(1-a/unit/saved.Fraction(donor,t));
                            double partial=FullMs==t+1?b:Math.Min(b,unit*saved.Fraction(receiver,t)*(1+share*spare));
                            Pay(ref v,a+partial);paid+=a+partial;
                            a=0;b-=partial;t++;
                        }
                        if(t<ticks&&b>0){
                            int n=FullMs.HasValue?Math.Min(ticks,FullMs.Value-1)-t:ticks-t;
                            double state=t==0?receiver:receiver*Math.Exp(-t*saved.law.rate);
                            Block(ref v,n,1+share,(1+share)*state);
                            double restored=Math.Min(b,unit*(1+share)*saved.TicksAtFullPower(n,state));
                            paid+=restored;b-=restored;t+=n;
                            if(t<ticks){
                                Pay(ref v,b);paid+=b;b=0;t++;
                            }
                        }
                        if(lag!=null)lag.Repeat(ticks-t,0,ref v.PendingMg,ref v.EvaporatedMg);
                        v.LeftDebtJ=leftFirst?a:b;v.RightDebtJ=leftFirst?b:a;
                        v.InputJ=Finite(paid/efficiency).Value;
                        v.ProducedMg=Finite(v.InputJ/energy*water).Value;
                        v.WaterMg=Finite(v.ProducedMg-v.EvaporatedMg).Value;
                        v.HeatJ=Finite((1-efficiency)*v.InputJ-(v.EvaporatedMg==0?0:latent*v.EvaporatedMg));
                        return v;
                    }
                }
            }
        }
    }
}
