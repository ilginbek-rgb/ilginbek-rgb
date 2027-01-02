using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Traffic=Tunek.PlantarAfferents.ReleaseWindow;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent, history-based reference. Integrate every current
        // since the last reset instead of updating a voltage register.
        static bool[] PopulationPulses(double[] drive,double gain){
            var fired=new bool[drive.Length];
            int begin=0;
            for(int t=0;t<drive.Length;t++){
                double v=0;
                for(int i=begin;i<=t;i++)v+=Math.Exp((i-t)/10.0)*drive[i];
                if(v*gain*(1-Math.Exp(-.1))<1)continue;
                fired[t]=true;begin=t+5;
            }
            return fired;
        }
        static Traffic[] PopulationReference(double[] current,double gain,double spread,bool weighted,int[] delays=null,
            bool activity=false,int[] masks=null){
            int ticks=current.Length;
            var expected=new Traffic[ticks];
            var drive=new double[ticks];
            int fibre=0;
            foreach(double scale in new[]{1-spread,1.0,1+spread}){
                int slot=fibre++;
                int delay=delays==null?3:delays[slot];
                var fired=PopulationPulses(current,gain*scale);
                var release=new double[ticks];
                var elapsed=new double[ticks];
                for(int t=0;t<ticks;t++){
                    if(fired[t])expected[t].Emitted++;
                    if(t<delay||!fired[t-delay])continue;
                    expected[t].Arrivals++;
                    if(masks!=null)masks[t]|=1<<slot;
                    // Integrate every earlier arrival's contribution
                    // directly from time zero. Difference these clocks
                    // to recover a particular deficit, including the
                    // effect of activity preceding that deficit.
                    elapsed[t]=t;
                    if(activity)for(int i=delay;i<t;i++)if(fired[i-delay])
                        elapsed[t]+=10*(1-Math.Exp((i-t)/40.0));
                    // Every past release removed one quarter of that
                    // amount from this ending alone. Recover each loss
                    // from its own arrival time.
                    double available=1;
                    for(int i=0;i<t;i++)if(release[i]!=0)
                        available-=.25*release[i]*Math.Exp((elapsed[i]-elapsed[t])/80.0);
                    release[t]=available;expected[t].Sum+=available;
                    for(int j=t;j<ticks;j++)drive[j]+=(weighted?available:1)*Math.Exp((t-j)/12.0);
                }
            }
            var output=PopulationPulses(drive,1);
            for(int t=0;t<ticks;t++)expected[t].RelayPulses=output[t]?1:0;
            return expected;
        }

        static void PopulationCells(){
            int compared=0,partial=0,staggered=0;
            double error=0;
            var random=new Random(271019);
            foreach(double spread in new[]{0,.25,.5,.975})foreach(bool weighted in new[]{true,false})
            foreach(bool rate in new[]{true,false})foreach(double gain in new[]{7.25,24,33.75}){
                var model=new Shear(rate,gain,weighted,spread);
                var pos=new double[250];var neg=new double[250];
                double x=0;
                for(int t=0;t<250;t++){
                    double value=t>=75&&t<122?0:random.NextDouble()*2-1;
                    model.Observe(value);
                    x=Shear.Integrate(x,value,rate,out pos[t],out neg[t]);
                }
                foreach(bool positive in new[]{true,false}){
                    var batch=PopulationReference(positive?pos:neg,gain,spread,weighted);
                    for(int i=0;i<batch.Length;i++){
                        var a=model.Read(i+1,positive);var b=batch[i];
                        if(a.Emitted!=b.Emitted||a.Arrivals!=b.Arrivals||a.RelayPulses!=b.RelayPulses)
                            throw new Exception("Population pulse or delay mismatch");
                        error=Math.Max(error,Math.Abs(a.Sum-b.Sum));
                        if(a.Emitted==1||a.Emitted==2){
                            if(spread==0)throw new Exception("Synchronous endings split");
                            partial++;
                        }
                        if(a.Arrivals>0&&a.Sum<a.Arrivals-.001)staggered++;
                        compared++;
                    }
                }
            }
            Console.WriteLine("    Population cells {0} partial {1} depleted {2} max {3:E6}",compared,partial,staggered,error);
            Check(compared==24000&&partial>0&&staggered>0&&error<1e-10,
                "Her sinir ucunun kendi geçmişinden hesaplanan salım, gecikme ve ortak aktarım her adımda uyuşuyor");
        }

        static void PopulationOrder(){
            int bad=0;
            foreach(double v in new[]{-1,1,1.1,double.NaN,double.NegativeInfinity,double.PositiveInfinity})
                try{new Shear(true,24,true,v);}catch(ArgumentOutOfRangeException){bad++;}
            try{new Shear(false,double.MaxValue*.4,false,.5);}catch(OverflowException){bad++;}
            var a=new Shear(true,24,true,.5);var b=new Shear(true,24,true,.5);
            var pair=new Shear.RelayOrder(a,b,.003);
            var history=new double[251];
            double reference=0,error=0;
            int different=0;
            var random=new Random(52791);
            for(int t=1;t<=250;t++){
                a.Observe(random.NextDouble()*2-1);b.Observe(random.NextDouble()*2-1);
                pair.Advance(t);pair.Advance(t);
                history[t]=pair.Emitted;
                if(pair.Arrived!=history[Math.Max(0,t-3)])throw new Exception("Future event in delay line");
                for(int i=1;i<t;i++){
                    double x=b.Read(i,true).Sum-b.Read(i,false).Sum,y=a.Read(i,true).Sum-a.Read(i,false).Sum;
                    double u=b.Read(t,true).Sum-b.Read(t,false).Sum,v=a.Read(t,true).Sum-a.Read(t,false).Sum;
                    reference+=(x*v-y*u)*Math.Exp((i-t)/3.0);
                }
                error=Math.Max(error,Math.Abs(pair.Released-reference));
                if(OrderSign(pair.Released)!=OrderSign(pair.Arrived))different++;
            }
            Check(bad==7&&error<1e-10&&different>0,
                "İletim süreyi üç adım kaydırıyor. Salım miktarıyla ağırlıklandırılan sıra geçmiş darbelerin doğrudan toplamıyla uyumlu");
        }

        static void PopulationGainLimits(){
            var history=new Shear.RelayGain();
            var a=new Shear(true,24,true);var b=new Shear(true,24,true);
            var c=new Shear(true,24,true,.5);var d=new Shear(true,24,true,.5);
            var muted=new Shear(true,24,true);var raw=new Shear(true,24);
            int bad=0;
            foreach(double g in new[]{.49,2.1,double.NaN,double.NegativeInfinity,double.PositiveInfinity})
                try{new Shear(true,24,true,0,g);}catch(ArgumentOutOfRangeException){bad++;}
            if(history.Observe(1,a,b))throw new Exception("Incomplete window accepted");
            for(int t=0;t<250;t++){
                double f=t<140?.5*Math.Sin(.22*t):0;
                a.Observe(f);b.Observe(-f);c.Observe(f);d.Observe(-f);
                muted.Observe(0);raw.Observe(f);
            }
            if(bad!=5||history.Observe(1,null,a)||history.Observe(1,a,a)||history.Observe(1,c,a)||
                history.Observe(1,a,raw)||history.Observe(1,new Shear(true,24,true),a)||
                history.Observe(1,muted,muted))throw new Exception("Invalid gain reference");
            var s=new HeatWaterBalance.SignalTotals();var q=new HeatWaterBalance.SignalTotals();
            for(int t=1;t<=250;t++)foreach(bool sign in new[]{true,false}){
                s.Add(a.Read(t,sign));s.Add(b.Read(t,sign));q.Add(c.Read(t,sign));q.Add(d.Read(t,sign));
            }
            // Repeat identical complete windows with separate serials.
            for(int n=1;n<=64;n++)
                if(!history.Observe(n,a,b)||history.Observe(n,a,b))throw new Exception("Gain clock");
            double target=s.Relays/s.ReleaseWeight;
            if(!NearToe(history.Reference,target)||history.Observe(2,b,a))throw new Exception("Gain baseline");
            var quiet=new Shear(true,24,true);
            for(int t=0;t<250;t++)quiet.Observe(0);
            if(history.Observe(65,quiet,muted))throw new Exception("Quiet windows added evidence");
            for(int n=66;n<82;n++){
                if(history.Value!=1||!history.Observe(n,c,d))throw new Exception("Wrong calibration interval");
            }
            double predicted=target*q.ReleaseWeight;
            double expected=Math.Exp(.25*(predicted-q.Relays)/(predicted+q.Relays));
            Check(!NearToe(expected,1)&&NearToe(history.Value,expected)&&!history.Observe(82,c,d),
                "Kazanç yalnız tamamlanmış ölçümlerde güncelleniyor. Sessizlik, eski kazanç ve yinelenen okumalar yeni veri sayılmıyor");
        }
    }
}
