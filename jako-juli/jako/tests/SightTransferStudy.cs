using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum TransferPattern { Stable, Reversed, Lost, Timing, Skewed, Linked, Noise }

        // Every companion is new. Change the word position AND move
        // beyond the range of all previous pauses at the same instant.
        static void TransferReplay(TransferPattern pattern,int runs,int half,int seed){
            double time=0,old=0,transfer=0,revised=0,total=0,totalOld=0,control=0;
            int wins=0,matches=0,open=0;
            int corrections=0,firstWins=0,wholeWins=0;
            double calibrated=0,early=0;
            for(int j=0;j<runs;j++){
                var rng=new Random(seed+j);
                var word=new bool[2*half];var outcome=new bool[2*half];var gaps=new int[2*half];
                bool prior=rng.Next(2)==0;
                for(int i=0;i<word.Length;i++){
                    int band=rng.Next(4);
                    bool middle=band==1||band==2;
                    gaps[i]=i<half?(12+rng.Next(-1,2))*(middle?2:band==0?1:4):96;
                    bool x=rng.Next(2)==0;
                    if(i<half&&pattern==TransferPattern.Linked)x=middle;
                    if(i<half&&pattern==TransferPattern.Skewed&&rng.Next(5)!=0)x=middle;
                    word[i]=x;
                    double p=x==prior ? .8 : .2;
                    if(pattern==TransferPattern.Timing||pattern==TransferPattern.Skewed||pattern==TransferPattern.Linked)
                        p=i>=half ? .5 : middle==prior ? .8 : .2;
                    if(i>=half&&pattern==TransferPattern.Reversed)p=1-p;
                    if(pattern==TransferPattern.Noise||i>=half&&pattern==TransferPattern.Lost)p=.5;
                    outcome[i]=prior=rng.NextDouble()<p;
                }
                // Omit the transfer alternative but keep the same eligible
                // cases. Every pause in this half is identical, and none
                // of the earlier cases contributes a local score here.
                double odds=0;
                double recent=0,all=0;
                var s=IntervalSequence(word,null,outcome,gaps,(i,t)=>{
                    double loss=PairedSight.Loss(t.Calibrated,outcome[i]);
                    all+=loss;
                    if(i<half+16)recent+=loss;
                    if(t.LocalError.HasValue)corrections++;
                    double forecast=t.Blend;
                    if(t.DistantWord.HasValue&&!t.NearWord.HasValue){
                        forecast+=(t.NearTime-t.Blend)/(1+Math.Exp(-odds));
                        odds=odds*Math.Pow(.5,1.0/32)+2*(PairedSight.Loss(t.Blend,outcome[i])-
                            PairedSight.Loss(t.NearTime,outcome[i]));
                    }else odds*=Math.Pow(.5,1.0/32);
                    if(i<half+16)control+=PairedSight.Loss(forecast,outcome[i]);
                });
                if(s.First.NearWord.HasValue||s.First.NearShift!=0||
                    pattern!=TransferPattern.Skewed&&s.First.DistantWord.HasValue!=(pattern!=TransferPattern.Linked))
                    throw new Exception("Unexpected evidence at first new pause");
                time+=s.EarlyTime;old+=s.EarlyBlend;transfer+=s.EarlyTransfer;revised+=s.EarlyRevised;
                total+=s.Revised;totalOld+=s.Adaptive;matches+=s.Transfers;open+=s.Open;
                if(s.EarlyRevised<s.EarlyBlend)wins++;
                if(recent<s.EarlyRevised)firstWins++;
                if(all<s.Revised)wholeWins++;
                early+=recent;calibrated+=all;
            }
            double n=runs*16,m=runs*half;
            Console.WriteLine("    Calibration {0} early {1:F7}/{2:F7} better {3} full {4:F7}/{5:F7} better {6} used {7}/{8}",
                pattern,revised/n,early/n,firstWins,total/m,calibrated/m,wholeWins,corrections,m);
            if(pattern==TransferPattern.Linked){
                if(corrections!=0||total!=calibrated)throw new Exception("Unjustified transfer");
            }else if(pattern==TransferPattern.Reversed||pattern==TransferPattern.Stable){
                if(corrections<.8*m||wholeWins<.8*runs||calibrated>=total||
                    pattern==TransferPattern.Reversed&&early>=control)throw new Exception("Missing transfer adaptation");
            }else if(Math.Abs(total-calibrated)>.003*m)throw new Exception("Unstable transfer control");
            Console.WriteLine("    Transfer {0} time {1:F7} old {2:F7} distant {3:F7} revised {4:F7} wins {5} all {6:F7} / {7:F7} matches {8} open {9} omit {10:F7}",
                pattern,time/n,old/n,transfer/n,revised/n,wins,totalOld/m,total/m,matches,open,control/n);
            if(pattern==TransferPattern.Linked)
                Check(matches==0&&open==0&&old==revised&&total==totalOld,
                    "Eski süreler sözcüğü tamamen belirliyorsa yeni sürede aktarım yapılmıyor");
            else if(pattern==TransferPattern.Stable)
                Check(matches==m&&open>0&&transfer<time-.03*n&&revised>old,
                    "Yeni sürede ilişki sürerse aktarım zaman tahmininden iyi, yeni birleşim önceki tahminden daha zayıf");
            else if(pattern==TransferPattern.Reversed||pattern==TransferPattern.Lost)
                Check(matches==m&&open>0&&revised<old&&transfer>revised&&total<totalOld,
                    pattern+" · Eski bağ değiştiğinde yakın sürelerdeki hataları kullanan birleşim doğrudan aktarımdan daha az yanılıyor");
            else Check(Math.Abs(revised-old)<.005*n&&Math.Abs(total-totalOld)<.001*m,
                pattern+" · Sözcük tek başına bilgi taşımadığında ortalama hata farkı küçük kalıyor");
        }
        static void SightTransferStudy(){
            foreach(TransferPattern p in Enum.GetValues(typeof(TransferPattern)))TransferReplay(p,48,160,227682);
        }
    }
}
