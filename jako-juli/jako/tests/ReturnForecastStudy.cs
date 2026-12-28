using System;

namespace Tunek
{
    public static partial class Checks
    {
        static double ReturnProbability(string mode,int j){
            switch(mode){
                case "fair":return .5;
                case "stable":return .8;
                case "rare":return .05;
                case "streak":return j>=0&&j<3?1:.5;
                case "up":return j<0?.2:.8;
                case "mild":return j<0?.6:.4;
                case "narrow":return j<0?.95:.05;
                case "back":return j<0||j>=20?.8:.2;
                case "late":return j<0||j>=48?.8:.2;
                case "repeat":return j<0||j/12%2==1?.8:.2;
                case "one":return j==0?.2:.8;
                default:return j<0?.8:.2;
            }
        }
        static void ReturnForecastStudy(){
            // Paired schedules held out from the exploratory parameter sweep.
            // The reference retains the previous bounded log-likelihood update.
            const int count=512;
            foreach(string mode in new[]{"down","up","back","late","repeat","mild","narrow","fair","rare","stable","streak","one"}){
                int begin=mode=="back"?20:mode=="late"?48:0,oldAlarms=0,alarms=0;
                double before=0,after=0,earlyBefore=0,earlyAfter=0,squares=0,earlySquares=0;
                for(int k=0;k<count;k++){
                    var rng=new Random(52173373+k*7907);int warmup=80+rng.Next(311);
                    var pool=new ReceptiveMemory();var link=new ReceptiveSynapse{Cue=TrendCue};var unit=new ReceptiveNeuron();
                    double oldOdds=-5,rate=0,gain=0,earlyGain=0;bool started=false;
                    for(int i=0;i<warmup+80;i++){
                        int j=i-warmup;bool present=rng.NextDouble()<ReturnProbability(mode,j);
                        // The same number of background windows, with a cue on alternate trials.
                        unit.Trials[2]=i;pool.Windows[2]=2*i;pool.Present[TrendCue]=link.Hits+i/2;
                        double lifetime=i==0?0:(double)link.Hits/i;
                        if(j>=0){
                            double baseline=(double)pool.Present[TrendCue]/(2*i);
                            double estimate=started?lifetime+(rate-lifetime)/(1+Math.Exp(-oldOdds)):lifetime;
                            double old=link.Hits==0?baseline:baseline+(estimate-baseline)*i/(i+8.0);
                            double next=link.Hits==0?baseline:link.Forecast(pool,unit);
                            double y=present?1:0,a=(y-old)*(y-old),b=(y-next)*(y-next);
                            before+=a;after+=b;gain+=a-b;
                            if(j>=begin&&j<begin+20){earlyBefore+=a;earlyAfter+=b;earlyGain+=a-b;}
                            if(j>=3&&Math.Abs(old-.5)>=.2)oldAlarms++;
                            if(j>=3&&Math.Abs(next-.5)>=.2)alarms++;
                        }
                        if(link.Hits==0){if(present)link.Hits=1;continue;}
                        if(i>=8){
                            if(!started){started=true;rate=lifetime;}
                            double s=present?rate:1-rate,l=present?lifetime:1-lifetime;
                            oldOdds=Math.Max(-5,Math.Min(2,oldOdds+Math.Log((s+.02)/(l+.02))));
                            rate+=((present?1:0)-rate)/8;
                        }
                        link.Update(pool,unit,present);
                    }
                    squares+=Math.Pow(gain/80,2);earlySquares+=Math.Pow(earlyGain/20,2);
                }
                before/=count*80;after/=count*80;earlyBefore/=count*20;earlyAfter/=count*20;
                double se=Math.Sqrt(Math.Max(0,squares/count-Math.Pow(before-after,2))/(count-1));
                double earlySe=Math.Sqrt(Math.Max(0,earlySquares/count-Math.Pow(earlyBefore-earlyAfter,2))/(count-1));
                Console.WriteLine("    Bağlam dönüşü · {0} · 80 olay {1:F6} → {2:F6}, SH {3:F6} · ilk 20 {4:F6} → {5:F6}, SH {6:F6}",
                    mode,before,after,se,earlyBefore,earlyAfter,earlySe);
                bool noise=mode=="fair"||mode=="streak";
                if(noise)Console.WriteLine("    Uç tahmin · {0} · {1} → {2} / {3}",mode,oldAlarms,alarms,count*77);
                bool stationary=noise||mode=="stable"||mode=="rare"||mode=="one";
                bool ok=stationary?after<before+.0006&&(!noise||alarms<count*77*.005):
                    after+2*se<before&&earlyAfter+2*earlySe<earlyBefore;
                Check(ok,"Geçmiş oranı korunurken karşılaşma öncesi hata, 512 bağımsız dizi · "+mode);
            }
        }
    }
}
