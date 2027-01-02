using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        struct SignalEvent {
            internal double X,Rise,Other,Change,Weight;
            internal StressCourse.Forecast? Prior;
            internal double[] Row(){
                return new[]{1,X,1e4*Math.Abs(Rise),1e4*Other,Rise<0?1:0};
            }
        }

        // Rebuild each channel from its prior rows. Solve the full
        // intercept models at two different ranks. Only the last
        // column of the larger model carries the unit penalty.
        static void SignalReference(){
            var m=new StressCourse();var rng=new Random(138791);
            var history=new[]{new List<SignalEvent>(),new List<SignalEvent>()};
            int compared=0,skips=0;
            double error=0;
            for(int i=0;i<440;i++){
                int t=10*i,cue=rng.Next(2);
                var log=history[cue];
                double x=.24+.37*rng.NextDouble();
                double amount=TrendUnit*(1+2*rng.NextDouble()),other=TrendUnit*(rng.NextDouble()-.5);
                double rise=rng.Next(2)==0?amount:-amount;
                double change=TrendUnit*(rng.NextDouble()-.5+.5*x+Math.Sign(rise)*(cue==0?.7:-.6))+
                    .25*other-.1*amount;
                double w=.2+.8*rng.NextDouble();
                m.Open(cue,t+.25,w);m.Sample(t+1,x);m.Sample(t+2,x+amount+other,rise);
                var frozen=m.PendingSignal;
                m.Sample(t+2,x+amount+other,rise);
                var query=new SignalEvent{X=x,Rise=rise,Other=other,Change=change,Weight=w,Prior=frozen};
                if(log.Count>=64){
                    var normal=new double[6,7];normal[4,4]=1;
                    double a=0,b=0,c=0,d=0,total=0,squares=0,products=0;
                    for(int j=0;j<log.Count;j++){
                        var old=log[j];var v=old.Row();
                        double q=old.Weight*Math.Pow(.97,log.Count-1-j);
                        for(int r=0;r<5;r++){
                            for(int s=0;s<5;s++)normal[r,s]+=q*v[r]*v[s];
                            normal[r,6]+=q*v[r]*old.Change;
                        }
                        if(!old.Prior.HasValue)continue;
                        var p=old.Prior.Value;
                        double z=p.WithCue-p.Start,u=old.Change-p.Start,f=old.Change-p.Adaptive;
                        total+=q;a+=q*z*u;b+=q*z*z;c+=q*u*u;d+=q*f*f;
                        squares+=q*q;products+=q*z*z*u*u;
                    }
                    var result=frozen.Value;
                    double basic=IntervalFit(normal,query.Row(),4),full=IntervalFit(normal,query.Row(),5);
                    double margin=Math.Sqrt(squares*Math.Max(0,products/total-a*a/(total*total)));
                    double gain=Life.Unit((a-margin)/(b+1e-12*total));
                    error=Math.Max(error,Math.Max(Math.Abs(result.Start-basic),Math.Abs(result.WithCue-full)));
                    if(!result.Comparable||Math.Abs(result.Share-gain)>1e-8||
                        !NearToe(result.Adaptive,basic+gain*(full-basic))||
                        !NearToe(result.StartError,Math.Sqrt(c/total))||!NearToe(result.AdaptiveError,Math.Sqrt(d/total)))
                        throw new Exception("Unmatched auditory forecast history");
                    compared++;
                }
                m.Sample(t+3,.3,-rise);
                if(i%11==0){m.Close(cue,t+3.3);skips++;continue;}
                if(i%13==0){m.Sample(t+5,.4);m.Close(cue,t+5);skips++;continue;}
                m.Sample(t+4,.4);m.Sample(t+5,.4+change,rise);
                if(!frozen.Equals(m.PendingSignal))throw new Exception("Future readings entered a forecast");
                if(i%17==0){m.Cancel();skips++;continue;}
                m.Close(cue,t+5.25);
                if(!frozen.Equals(m.Trend.Value.Signal)||m.PendingSignal.HasValue)
                    throw new Exception("Wrong auditory confirmation");
                log.Add(query);
            }
            Console.WriteLine("    Signal matrix {0} skipped {1} error {2:E6}",compared,skips,error);
            Check(compared>245&&error<1e-10,"İşitsel kaynak karşılaştırması iki ayrı kanalın geçmişinden çözülen denklemlerle uyuşuyor");
        }

        static void SignalBoundaries(){
            var window=new StressWindow();
            window.Step(1,0,.01,1,.5);window.Step(2,0,.02,.4,.9);window.Care(2,-.01);
            window.Step(3,0,.03,.9,.9);window.Step(4,0,0,.2,.1);
            if(window.SignedRise(1)!=.01||window.SignedRise(2)!=-.02||window.SignedRise(3)!=0||
                window.SignedRise(4)!=0||window.SignedRise(400)!=0||window.SignedRise(1.5)!=0||
                window.SignedRise(double.NaN)!=0||window.Read(4).Seconds!=4)
                throw new Exception("Source attribution changed the stress window");
            window.Step(61,0,.04,.5,.9);
            if(window.SignedRise(1)!=0||window.SignedRise(61)!=-.04)throw new Exception("Reused old source");
            var m=new StressCourse();
            for(int mode=0;mode<5;mode++){
                m.Clear();
                for(int i=0;i<90;i++){
                    int t=8*i;bool word=i%2==0;
                    double x=mode==0&&word ? .62 : .35;
                    double rise=mode==1&&word ? .0002 : .0001;
                    double other=mode==2&&word ? .00003 : 0;
                    double signed=mode==3?rise:word?-rise:rise;
                    m.Open(SoundCue,t+.1);m.Sample(t+1,x);m.Sample(t+2,x+rise+other,signed);
                    if(mode==4)m.Sample(t+2,x+rise+other,-signed);
                    m.Sample(t+3,x);m.Sample(t+4,x);m.Sample(t+5,x+.0001);m.Close(SoundCue,t+5.1);
                    if(m.Trend.Value.Signal.HasValue)throw new Exception("No independent source contrast "+mode);
                }
            }
            Check(true,"Başlangıç, yükseliş ya da kalan değişim kaynağı belirliyorsa ayrı bir sözcük etkisi çıkarılmıyor");
        }
    }
}
