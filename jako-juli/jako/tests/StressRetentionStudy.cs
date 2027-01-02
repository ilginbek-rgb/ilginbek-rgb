using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum RetentionMode { Stable,Lost,Reversal,Brief,Return,Independent,OneChannel,Gradual }
        sealed class RetentionStudy {
            internal int Total,Available,Wins;
            internal double Baseline,Prior,Recent,Equal,Prediction,Opening,Ending,Middle,Unchanged;
            internal int Same;
            internal double Score(StressCourse.TrendForecast p,double target,int step,bool unchanged){
                Func<double,double> error=value=>Math.Pow((target-value)/TrendUnit,2);
                // Keep every trial. When the short history lacks support,
                // all alternatives fall back to the original forecast.
                double old=error(p.Combined),now=old,fast=old,average=old;
                if(p.Retention.HasValue&&p.Retention.Value.Comparable){
                    var r=p.Retention.Value;
                    now=error(r.Prediction);fast=error(r.Recent);
                    average=error((p.Level+p.Combined+r.Recent)/3);
                    Available++;
                }
                Total++;Baseline+=error(p.Level);Prior+=old;Prediction+=now;Recent+=fast;Equal+=average;
                if(step<16)Opening+=now-old;
                if(step>=16&&step<64)Middle+=now-old;
                if(step>=64)Ending+=now-old;
                if(unchanged){Same++;Unchanged+=now-old;}
                return now-old;
            }
        }
        static void RetentionSeries(RetentionMode mode,int runs,int seed){
            var s=new RetentionStudy();
            for(int run=0;run<runs;run++){
                var m=new StressCourse();var rng=new Random(seed+run);
                double excess=0;
                for(int i=0;i<384;i++){
                    int step=i-256,group=rng.Next(4),cue=group/2;
                    double x=.5+(group%2==0?1:-1)*(step<0?.08:.18);
                    double d=TrendUnit*(rng.Next(2)==0?1:-1);
                    double sign=cue==0?1:-1;
                    double slope=mode==RetentionMode.Independent?0:sign;
                    if(step>=0){
                        if(mode==RetentionMode.Lost||mode==RetentionMode.OneChannel&&cue==0)slope=0;
                        if(mode==RetentionMode.Reversal||mode==RetentionMode.Brief&&step<4)slope=-sign;
                        if(mode==RetentionMode.Return&&step<48)slope=0;
                        if(mode==RetentionMode.Gradual)slope=sign*(1-2*step/127.0);
                    }
                    double last=d*slope+TrendUnit*(.2*sign+.8*(x-.5)+.4*(rng.NextDouble()-.5));
                    TrendEpisode(m,cue,8*i,x,d,last,.8);
                    if(step<0)continue;
                    var p=m.Trend.Value.Before.Value;
                    if(!p.Comparable)throw new Exception("Missing original comparison");
                    excess+=s.Score(p,last,step,mode==RetentionMode.OneChannel&&cue==1);
                }
                if(excess<0)s.Wins++;
            }
            double n=s.Total;
            Console.WriteLine("    Retention {0} n {1} matched {2} level {3:F7} long {4:F7} fast {5:F7} equal {6:F7} adaptive {7:F7} wins {8} first {9:F7} middle {10:F7} last {11:F7} stable {12:F7}",
                mode,s.Total,s.Available,s.Baseline/n,s.Prior/n,s.Recent/n,s.Equal/n,s.Prediction/n,s.Wins,
                s.Opening/(16*runs),s.Middle/(48*runs),s.Ending/(64*runs),s.Unchanged/Math.Max(1,s.Same));
            if(n!=128*runs||s.Available!=n)throw new Exception("Incomplete paired comparison");
            if(mode==RetentionMode.Lost||mode==RetentionMode.Reversal||mode==RetentionMode.Return||
                mode==RetentionMode.Gradual||mode==RetentionMode.OneChannel)
                Check(s.Wins>=runs*.8&&s.Prediction<.85*s.Prior&&
                    (mode!=RetentionMode.Lost||s.Prediction>s.Baseline)&&
                    (mode!=RetentionMode.OneChannel||s.Same>0&&s.Unchanged/s.Same<.01),
                    mode+" · Kalıcı değişimde iki geçmişin birleşimi eski tahminin hatasını düşürüyor");
            else Check(s.Prediction>s.Prior&&s.Prediction<1.3*s.Prior,
                mode+" · Sabit veya kısa süreli değişimde hızlı uyumun ek hatası ölçülüyor");
        }

        // Fresh, unevenly spaced evidence in two channels. Keep the
        // initial distribution fixed and vary both strength and size.
        // A missing recent fit must not remove a hard case from the score.
        static void RetentionUneven(){
            var s=new RetentionStudy();int total=0,eligible=0,rare=0,rareReady=0;
            double gain=0,rareGain=0;
            for(int run=0;run<32;run++){
                var rng=new Random(371031+run);var m=new StressCourse();
                for(int i=0;i<384;i++){
                    int cue=rng.Next(4)==0?1:0;double x=.32+.36*rng.NextDouble();
                    double d=TrendUnit*(2*rng.NextDouble()-1);
                    double slope=(cue==0?1:-1)*(i<256?1:-1);
                    double y=slope*d+TrendUnit*(.8*(x-.5)+rng.NextDouble()-.5);
                    TrendEpisode(m,cue,8*i,x,d,y,.25+.75*rng.NextDouble());
                    if(i<256)continue;
                    total++;
                    var f=m.Trend.Value.Before;
                    if(!f.HasValue||!f.Value.Comparable)continue;
                    eligible++;var p=f.Value;
                    double delta=s.Score(p,y,i-256,false);
                    if(cue==1){
                        rare++;rareGain+=delta;
                        if(p.Retention.HasValue&&p.Retention.Value.Comparable)rareReady++;
                    }else gain+=delta;
                }
            }
            Console.WriteLine("    Uneven {0} eligible {1} matched {2} rare {3} ready {4} frequent difference {5:F7} rare difference {6:F7} prior {7:F7} adaptive {8:F7}",
                total,eligible,s.Available,rare,rareReady,gain/(eligible-rare),rareGain/rare,s.Prior/eligible,s.Prediction/eligible);
            Check(total==4096&&eligible==s.Total&&eligible>3500&&s.Available<eligible&&rareReady>0&&rareReady<rare&&
                s.Prediction<s.Prior&&gain<0&&rareGain<0,
                "İki kanal farklı sıklıkta geldiğinde yakın geçmiş eksikse karşılaştırmada eski tahmin korunuyor");
        }
    }
}
