using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Rebuild the recent regression from the full record, walking
        // backwards so each event ages by exactly the later encounters.
        static double? RecentEstimate(List<TrendEvent> log,int cue,double x,double first){
            double age=1,m=0,q=0,sx=0,sd=0,sy=0,xx=0,dd=0,xd=0,xy=0,dy=0;
            for(int i=log.Count-1;i>=0;i--){
                var r=log[i];
                if(r.Cue!=cue){age*=.97;continue;}
                double w=r.Weight*age,z=r.Start-.5,d=r.First/TrendUnit,y=r.Last/TrendUnit;
                age*=.80;
                m+=w;q+=w*w;sx+=w*z;sd+=w*d;sy+=w*y;
                xx+=w*z*z;dd+=w*d*d;xd+=w*z*d;xy+=w*z*y;dy+=w*d*y;
            }
            if(m<1||m*m<6*q)return null;
            // Direct solution with intercept, initial level and change.
            double det=m*(xx*dd-xd*xd)-sx*(sx*dd-xd*sd)+sd*(sx*xd-xx*sd);
            if(det<1e-8)throw new Exception("Test design singular");
            double intercept=sy*(xx*dd-xd*xd)-sx*(xy*dd-xd*dy)+sd*(xy*xd-xx*dy);
            double b=m*(xy*dd-xd*dy)-sy*(sx*dd-xd*sd)+sd*(sx*dy-xy*sd);
            double c=m*(xx*dy-xy*xd)-sx*(sx*dy-xy*sd)+sy*(sx*xd-xx*sd);
            double value=(intercept+b*(x-.5)+c*first/TrendUnit)*TrendUnit/det;
            return Math.Max(-1,Math.Min(1,value));
        }

        // Replay the earlier comparisons as log weights. Only a
        // supported triplet belongs in the matched error history.
        static void RetentionHistory(List<TrendEvent> log,int cue,StressCourse.RetentionForecast now){
            double mass=0,q=0;
            var weights=new[]{1.0/3,1.0/3,1.0/3};
            var losses=new double[3];
            for(int i=0;i<log.Count;i++){
                var row=log[i];
                if(row.Cue==cue&&row.Before.HasValue&&row.Before.Value.Retention.HasValue){
                    var p=row.Before.Value;var r=p.Retention.Value;
                    double w=row.Weight*Math.Pow(.97,log.Count-1-i);
                    mass+=w;q+=w*w;
                    var values=new[]{p.Level,p.Combined,r.Recent};
                    var sq=new double[3];
                    for(int j=0;j<3;j++)sq[j]=Math.Pow(values[j]-row.Last,2);
                    losses[0]+=w*sq[0];losses[1]+=w*sq[1];losses[2]+=w*Math.Pow(r.Prediction-row.Last,2);
                    for(int j=0;j<3;j++){
                        double logWeight=Math.Log(weights[j]);
                        for(int k=0;k<3;k++)if(j!=k&&sq[j]+sq[k]>1e-28)
                            logWeight+=row.Weight*(1-2*sq[j]/(sq[j]+sq[k]));
                        weights[j]=Math.Exp(logWeight);
                    }
                }
                double total=weights[0]+weights[1]+weights[2];
                for(int j=0;j<3;j++)weights[j]=.01+.97*weights[j]/total;
            }
            if(!NearToe(weights[0],now.LevelShare)||!NearToe(weights[1],now.LongShare)||
               !NearToe(weights[2],now.RecentShare)||now.Comparable!=(mass>=1&&mass*mass>=6*q))
                throw new Exception("Different evidence or weight history");
            if(now.Comparable&&(!NearToe(now.LevelError,Math.Sqrt(losses[0]/mass))||
                !NearToe(now.LongError,Math.Sqrt(losses[1]/mass))||
                !NearToe(now.PredictionError,Math.Sqrt(losses[2]/mass))))
                throw new Exception("Inconsistent report denominator");
        }

        static void RetentionBatch(){
            var m=new StressCourse();var log=new List<TrendEvent>();
            var rng=new Random(94823);int ready=0,partial=0,fallback=0;
            for(int i=0;i<480;i++){
                int t=20*i,cue=rng.Next(3);
                double x=.3+.4*rng.NextDouble();
                double d=TrendUnit*(rng.NextDouble()-.5+.5*(x-.5));
                double last=d*(cue-1)+TrendUnit*(rng.NextDouble()-.5);
                double strength=.35+.6*rng.NextDouble();
                m.Open(cue,t+.25,strength);m.Sample(t+1,x);m.Sample(t+2,x+d);
                var before=m.PendingTrend;
                if(before.HasValue&&before.Value.Comparable){
                    var p=before.Value;
                    var recent=RecentEstimate(log,cue,x,d);
                    if(recent.HasValue!=p.Retention.HasValue)throw new Exception("Eligibility changed");
                    if(!recent.HasValue)fallback++;
                    else{
                        var r=p.Retention.Value;
                        RetentionHistory(log,cue,r);
                        if(!NearToe(r.Recent,recent.Value)||!NearToe(r.Prediction,
                            r.LevelShare*p.Level+r.LongShare*p.Combined+r.RecentShare*r.Recent))
                            throw new Exception("Recent estimate differs from independent fit");
                        if(r.Comparable)ready++;else partial++;
                    }
                }else if(before.HasValue&&before.Value.Retention.HasValue)throw new Exception("Missing older support");
                m.Sample(t+3,x);
                if(i%11==0){m.Close(cue,t+3.5);continue;}
                if(i%13==0){m.Sample(t+5,x);m.Close(cue,t+5);continue;}
                m.Sample(t+4,.4);m.Sample(t+5,.4+last);
                if(i%17==0){m.Cancel();continue;}
                if(!before.Equals(m.PendingTrend))throw new Exception("Scores used a later reading");
                m.Close(cue,t+5+(i%2)*12);
                log.Add(new TrendEvent{Cue=cue,Start=x,First=x+d-x,Last=.4+last-.4,Weight=strength,Before=before});
            }
            m.Clear();
            for(int n=0;n<16;n++)TrendEpisode(m,0,8*n,.4,n%2==0?.001:-.001,.001,1);
            Console.WriteLine("    Retention batch ready {0} partial {1} skipped {2}",ready,partial,fallback);
            Check(ready>140&&partial>=6&&fallback>0&&!m.Trend.Value.Before.HasValue,
                "Farklı güven düzeylerinde yakın geçmiş, ağırlıklar ve ortak hata hesabı tüm kayıtla uyuşuyor. Eksik sonuçlar eklenmiyor");
        }

        static void RetentionAging(){
            var m=new StressCourse();
            for(int i=0;i<192;i++){
                double d=i%4<2?TrendUnit:-TrendUnit;
                TrendEpisode(m,i%2,8*i,.5,d,i%2==0?d:-d,.8);
            }
            m.Open(0,1600);m.Sample(1601,.5);m.Sample(1602,.5+TrendUnit);
            var prior=m.PendingTrend.Value.Retention.Value;
            if(!prior.Comparable||prior.LevelShare>=.3)throw new Exception("No preference to age");
            m.Sample(1603,.5);m.Close(0,1603.25);
            for(int i=0;i<22;i++){
                m.Open(0,1620+8*i);m.Sample(1621+8*i,.5);m.Sample(1622+8*i,.5+TrendUnit);
                var aged=m.PendingTrend.Value.Retention.Value;
                double expected=1.0/3+Math.Pow(.97,i)*(prior.LevelShare-1.0/3);
                if(!NearToe(aged.LevelShare,expected)||!NearToe(aged.Recent,prior.Recent)||
                   !NearToe(aged.PredictionError,prior.PredictionError))throw new Exception("Other cue trained this channel");
                m.Cancel();
                double d=i%2==0?TrendUnit:-TrendUnit;
                TrendEpisode(m,1,1622+8*i,.5,d,-d,.8);
            }
            m.Clear();
            for(int i=0;i<96;i++){
                double d=i%4<2?TrendUnit:-TrendUnit;
                TrendEpisode(m,i%2,8*i,.5,d,0,.8);
            }
            var fresh=m.Trend.Value.Before.Value.Retention.Value;
            Check(NearToe(fresh.LevelShare,1.0/3)&&NearToe(fresh.LongShare,1.0/3)&&
                NearToe(fresh.RecentShare,1.0/3)&&fresh.PredictionError==0,
                "Diğer kanal eski tercihi zayıflatıyor, sonuç eklemiyor. Oturum silinince eşit tahminler eşit ağırlıkla başlıyor");
        }

        static void StressRetentionChecks(){
            RetentionBatch();RetentionAging();RetentionUneven();
            foreach(RetentionMode mode in Enum.GetValues(typeof(RetentionMode)))RetentionSeries(mode,32,880619);
        }
    }
}
