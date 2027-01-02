using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Fit sign on log pause from individual confirmed forecasts,
        // separately after each preceding state. Sum the products of
        // the resulting residuals with the actual forecast errors.
        // The study can drop either local weighting on the pause grid
        // or slope sharing across states, without changing the episodes.
        static double? BatchResidual(List<IntervalLog> past,SightContinuity.Trial query,double gap,
            bool local,bool pool){
            double signal=query.DistantWord.GetValueOrDefault();
            if(signal==0||past.Count==0)return null;
            double power=0,cross=0,input=0;
            var weights=new double[past.Count];
            for(int part=0;part<(pool?2:1);part++){
                bool previous=part==0?query.Previous.Value:!query.Previous.Value;
                double total=0,time=0,positive=0;
                for(int i=0;i<past.Count;i++){
                    var row=past[i];weights[i]=0;
                    if(row.Previous!=previous)continue;
                    double d=row.Forecast.DistantWord.GetValueOrDefault();
                    if(d==0)continue;
                    double w=Math.Abs(d)*Math.Pow(.5,(past.Count-1-i)/32.0);
                    if(local)w*=PauseSimilarity(row.Gap,gap,past[0].Gap);
                    weights[i]=w;total+=w;time+=w*row.Gap;
                    if(d>0)positive+=w;
                }
                if(positive<1e-8||total-positive<1e-8){
                    if(part==0)return null;
                    continue;
                }
                double mean=time/total,p=positive/total,tt=0,tx=0;
                for(int i=0;i<past.Count;i++){
                    double delta=past[i].Gap-mean;
                    tt+=weights[i]*delta*delta;
                    tx+=weights[i]*delta*((past[i].Forecast.DistantWord>0?1:0)-p);
                }
                double rate=tt>1e-14*total?tx/tt:0;
                double xx=0,xy=0;
                for(int i=0;i<past.Count;i++){
                    var row=past[i];
                    double x=(row.Forecast.DistantWord>0?1:0)-p-rate*(row.Gap-mean);
                    xx+=weights[i]*x*x;
                    xy+=weights[i]*x*((row.Hit?1:0)-row.Forecast.Revised);
                }
                if(part==0){
                    double chance=p+rate*(gap-mean);
                    if(xx<1e-8||chance<=1e-8||chance>=1-1e-8)return null;
                    input=(signal>0?1:0)-chance;
                }
                if(xx>=1e-8){power+=xx;cross+=xy;}
            }
            double limit=Math.Abs(signal);
            return Math.Max(-limit,Math.Min(limit,input*cross/(1+power)));
        }

        static void SightResidualChecks(){
            // Three eligible classes in two windows. The third window
            // has no change model, so neither error mean should move.
            var report=new SightContinuity.Summary();
            var plain=new SightContinuity.Trial{Previous=false,Revised=.9,Calibrated=.9};
            var yes=new SightContinuity.Trial{Previous=true,Revised=.2,Calibrated=.4,LocalError=.2};
            var no=new SightContinuity.Trial{Previous=false,Revised=.6,Calibrated=.5,LocalError=-.1};
            var first=new SightContinuity.Summary();
            first.Include(yes,true);first.Include(no,true);first.Include(plain,false);
            var second=new SightContinuity.Summary();second.Include(no,false);
            var omitted=new SightContinuity.Summary();omitted.Include(plain,false);
            report.AddWindow(first);report.AddWindow(second);report.AddWindow(omitted);
            Check(report.Windows==3&&report.Classes==5&&report.ErrorMatches==2&&
                NearToe(report.BeforeCorrection,(.5*(.64+.16)+.36)/2)&&
                NearToe(report.AfterCorrection,(.5*(.36+.25)+.25)/2),
                "Panelde önceki ve düzeltilmiş tahmin aynı sınıflarda karşılaştırılıyor, her sözcük çifti bir kez sayılıyor");

            // With two narrow pause groups, make sign a deterministic
            // function of time at the new pauses. An alternating word
            // elsewhere must not authorize a local extrapolation.
            int aliases=0,distinct=0;
            for(int mode=0;mode<2;mode++){
                var rng=new Random(518444);
                var word=new bool[320];var hit=new bool[320];var gaps=new int[320];
                bool previous=false;
                for(int i=0;i<320;i++){
                    bool x=rng.Next(2)==0,late=rng.Next(2)==0;
                    if(i>=160&&mode==0)x=late;
                    word[i]=x;
                    gaps[i]=i<160?(12<<rng.Next(3)):late?100:96;
                    hit[i]=previous=rng.NextDouble()<(x==previous?.85:.15);
                }
                IntervalSequence(word,null,hit,gaps,(i,t)=>{
                    if(!t.DistantWord.HasValue)throw new Exception("No reference for pause check");
                    if(mode==0){
                        if(t.LocalError.HasValue||t.Calibrated!=t.Revised)
                            throw new Exception("Timing predicted the entire sign");
                        aliases++;
                    }else if(t.LocalError.HasValue)distinct++;
                });
            }
            Check(aliases==160&&distinct>110,
                "Yakın iki sürede aktarımın yönünü yalnızca süre belirliyorsa hata belleği sözcük düzeltmesi eklemiyor");
        }
    }
}
