using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        // Integrate strain and both rectified currents from their
        // differential equations. No closed-form gains or zero crossing.
        struct ShearState {
            internal double Skin,Plus,Minus;
            internal ShearState Slope(double u,bool rate){
                double v=rate?u-Skin:Skin;
                return new ShearState{Skin=(u-Skin)/12,Plus=(Math.Max(0,v)-Plus)/10,Minus=(Math.Max(0,-v)-Minus)/10};
            }
            internal ShearState Add(ShearState s,double scale){
                return new ShearState{Skin=Skin+s.Skin*scale,Plus=Plus+s.Plus*scale,Minus=Minus+s.Minus*scale};
            }
        }
        static void ShearIntegration(){
            double error=0;int cases=0,crossed=0;
            const double dt=1.0/512;
            double charge=1-Math.Exp(-.1);
            for(int i=-24;i<=24;i++)for(int j=-8;j<=8;j++)foreach(bool rate in new[]{false,true}){
                double x=i/256.0,u=j/8.0;
                var s=new ShearState{Skin=x};
                for(int t=0;t<512;t++){
                    var a=s.Slope(u,rate);
                    var b=s.Add(a,.5*dt).Slope(u,rate);
                    var c=s.Add(b,.5*dt).Slope(u,rate);
                    var d=s.Add(c,dt).Slope(u,rate);
                    s=s.Add(a,dt/6).Add(b,dt/3).Add(c,dt/3).Add(d,dt/6);
                }
                double p,n,end=Shear.Integrate(x,u,rate,out p,out n);
                double l,r,other=Shear.Integrate(x,u,!rate,out l,out r);
                error=Math.Max(error,Math.Max(Math.Abs(p-s.Plus/charge),Math.Abs(n-s.Minus/charge)));
                if(!NearToe(end,s.Skin)||end!=other||!NearToe(p-n+l-r,u)||p<0||n<0)
                    throw new Exception("Strain and scaled rate failed to reconstruct input");
                if(!rate&&x*end<0){
                    if(p==0||n==0)throw new Exception("Lost a polarity inside the tick");
                    crossed++;
                }
                cases++;
            }
            Console.WriteLine("    Shear integration {0} crossed {1} error {2:E8}",cases,crossed,error);
            Check(cases==1666&&crossed==192&&error<2e-8,
                "Doku gerinimi ile değişim hızı iki yönde de bağımsız sayısal integralle uyuşuyor");
        }
        static void ShearLimits(){
            var trace=new Shear(true,24);
            int rejected=0;
            foreach(double bad in new[]{-1.1,1.1,double.NaN,double.NegativeInfinity,double.PositiveInfinity}){
                try{trace.Observe(bad);}catch(ArgumentOutOfRangeException){rejected++;}
            }
            try{new Shear(false,-1);}catch(ArgumentOutOfRangeException){rejected++;}
            try{trace.Read(1,false);}catch(ArgumentOutOfRangeException){rejected++;}
            if(trace.Ticks!=0||ShearBudget(trace,1)!=null)throw new Exception("Invalid load advanced shear");
            for(int i=1;i<=PlantarAfferents.WindowMs;i++){
                trace.Observe(i==1?1:0);
                if(i==1&&ShearBudget(trace,1).Signals.Arrivals!=0)
                    throw new Exception("Premature delivery");
            }
            try{trace.Observe(0);}catch(InvalidOperationException){rejected++;}
            try{trace.Read(0,true);}catch(ArgumentOutOfRangeException){rejected++;}
            try{ShearBudget(trace,2);}catch(ArgumentOutOfRangeException){rejected++;}
            var balance=ShearBudget(trace,1);
            Check(rejected==10&&balance.LeftMinimumJ==0&&balance.RightMinimumJ>0&&trace.Ticks==250,
                "Geçersiz kesme yükü gözlem saatini oynatmıyor, maliyet sadece ölçülen ayağa yazılıyor");
        }

        // Two separate contact pulses with an unloaded gap. Keep each
        // terminal alive through both, compare unweighted with fixed
        // recovery on precisely the same emission and arrival times.
        static void ShearPairs(){
            foreach(int interval in new[]{32,64,128}){
                int pairs=0,different=0,counts=0,lower=0,less=0,peak=0;
                double change=0,heat=0,water=0;
                for(int speed=170;speed<=330;speed+=10)foreach(double e in new[]{.25,.5,1.0})
                foreach(double mu in new[]{.2,.4,.6})foreach(int direction in new[]{-1,1}){
                    var impact=new Impact(speed*.001,-.15,1,e,.01025,.13,-.05,mu,.25,2);
                    var raw=new Shear(true,24);var weighted=new Shear(true,24,true);
                    bool shifted=false,smaller=false;
                    var pending=new int[2];
                    for(int t=0;t<250;t++){
                        double a=(t-32.25)*.001,b=(t-32.25-interval)*.001;
                        double drive=(impact.SampleShear(a,a+.001)+direction*impact.SampleShear(b,b+.001))/40;
                        raw.Observe(drive);weighted.Observe(drive);
                        for(int lane=0;lane<2;lane++){
                            var x=raw.Read(t+1,lane==0);var y=weighted.Read(t+1,lane==0);
                            if(x.Emitted!=y.Emitted||x.Arrivals!=y.Arrivals||x.Sum!=y.Sum)
                                throw new Exception("Recovery altered the input");
                            if(x.Sum<x.Arrivals)smaller=true;
                            // Pair individual events, never infer delay from
                            // the difference between summed timestamps.
                            if(x.RelayPulses>0){
                                if(pending[lane]!=0)throw new Exception("Unpaired raw pulse");
                                pending[lane]=t+1;
                            }
                            if(y.RelayPulses>0){
                                if(pending[lane]==0)throw new Exception("Recovery advanced a relay");
                                peak=Math.Max(peak,t+1-pending[lane]);
                                pending[lane]=0;
                            }
                            if(x.RelayPulses!=y.RelayPulses){
                                if(t<32+interval)throw new Exception("Different first contact");
                                shifted=true;
                            }
                        }
                    }
                    var first=ShearBudget(raw,0);var second=ShearBudget(weighted,0);
                    if(pending[0]!=0||pending[1]!=0)throw new Exception("Missing recovered pulse");
                    if(smaller)lower++;
                    if(shifted)different++;
                    if(first.Signals.Relays!=second.Signals.Relays)counts++;
                    if(first.Signals.Relays>second.Signals.Relays)less++;
                    var tail=HeatWaterBalance.OutstandingCost.From(first.LeftDebtJ,first.PendingBreathMg,
                        shearSupply,shearLag,4,.5,2).Value;
                    var other=HeatWaterBalance.OutstandingCost.From(second.LeftDebtJ,second.PendingBreathMg,
                        shearSupply,shearLag,4,.5,2).Value;
                    double delta=(PadUnits(second.Signals)-PadUnits(first.Signals))*ReserveUnit/.75;
                    double energy=second.Body.MetabolicJ.Value-first.Body.MetabolicJ.Value+other.InputJ-tail.InputJ;
                    double stored=second.Body.StoredJ.Value-first.Body.StoredJ.Value+other.HeatJ-tail.HeatJ;
                    double liquid=second.Body.WaterChangeMg.Value-first.Body.WaterChangeMg.Value+other.WaterMg-tail.WaterMg;
                    if(!NearToe(energy,delta)||!NearToe(stored,.625*delta)||!NearToe(liquid,-.0625*delta))
                        throw new Exception("Recovery budget did not close");
                    change+=delta;heat+=stored;water+=liquid;pairs++;
                }
                Console.WriteLine("    Repeat {0} ms n {1} lower {2} timing {3} count {4} fewer {5}",
                    interval,pairs,lower,different,counts,less);
                Console.WriteLine("    Repeat mean energy {0:E8} heat {1:E8} water {2:E8}",change/pairs,heat/pairs,water/pairs);
                Console.WriteLine("    Repeat max shift {0} ms",peak);
                Check(pairs==306&&lower==(interval==32?112:123)&&different==(interval==32?112:interval==64?123:0)&&
                    counts==0&&peak==(interval==32?1:interval==64?2:0)&&NearToe(change,0)&&NearToe(heat,0)&&NearToe(water,0),
                    interval+" ms arayla iki temasta sinaps yenilenmesi ve enerji hesabı aynı atımlarla denetleniyor");
            }
        }
    }
}
