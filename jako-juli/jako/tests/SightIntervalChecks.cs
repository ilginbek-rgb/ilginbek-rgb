using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Batch fit using the original columns, without residualizing.
        // For a full design only the final coefficient gets a penalty.
        // Smaller nested fits use the same outcome column.
        static double IntervalFit(double[,] sums,double[] query,int n){
            var v=(double[,])sums.Clone();
            int rhs=v.GetLength(1)-1;
            if(n==rhs)v[n-1,n-1]+=1;
            for(int i=0;i<n;i++){
                int best=i;
                for(int j=i+1;j<n;j++)if(Math.Abs(v[j,i])>Math.Abs(v[best,i]))best=j;
                for(int k=0;k<=rhs;k++){
                    double tmp=v[i,k];v[i,k]=v[best,k];v[best,k]=tmp;
                }
                double pivot=v[i,i];
                if(Math.Abs(pivot)<1e-10)throw new Exception("Insufficient independent timing data");
                for(int k=0;k<=rhs;k++)v[i,k]/=pivot;
                for(int j=0;j<n;j++)if(i!=j){
                    double amount=v[j,i];
                    for(int k=0;k<=rhs;k++)v[j,k]-=amount*v[i,k];
                }
            }
            double result=0;
            for(int j=0;j<n;j++)result+=query[j]*v[j,rhs];
            return result;
        }
        sealed class IntervalLog {
            internal int Word;
            internal bool Hit,Previous;
            internal double Gap;
            internal SightContinuity.Trial Forecast;
        }
        static void IntervalMatrixChecks(){
            var history=new List<IntervalLog>();var rng=new Random(74526);
            SightContinuity[] streams=null;int compared=0;
            var links=Enumerable.Range(0,4).Select(k=>new SoloContrast{Cue=TrendCue}).ToArray();
            Func<double,double> clip=v=>Math.Max(0,Math.Min(1,v));
            for(int camera=1;camera<=3;camera++){
                history.Clear();bool? previous=null;
                double at=300;
                for(int t=1;t<=220;t++){
                    int id=rng.Next(links.Length);var link=links[id];
                    int seconds=rng.Next(2,81);at+=seconds;double g=Math.Log(seconds);
                    var f=SightContinuity.Freeze(ref streams,TrendCue,camera,at,rng.NextDouble(),link.Binding).Value;
                    if(f.Previous!=previous)throw new Exception("Wrong predecessor");
                    if(previous.HasValue){
                        double a=0,b=1,c=0,d=1,odds=0;
                        double count=0,time=0,square=0,hitSum=0,product=0;
                        var sums=new double[6,7];
                        for(int i=0;i<history.Count;i++){
                            var row=history[i];double weight=Math.Pow(.5,(history.Count-1-i)/32.0);
                            double x=row.Gap,p=row.Previous?1:0,z=row.Word==id?1:0,y=row.Hit?1:0;
                            var design=new[]{1,p,x,p*x,z,p*z,y};
                            for(int j=0;j<6;j++)for(int k=0;k<7;k++)sums[j,k]+=weight*design[j]*design[k];
                            if(row.Previous==previous){
                                count+=weight;time+=weight*x;square+=weight*x*x;
                                hitSum+=weight*y;product+=weight*x*y;
                            }
                            var old=row.Forecast;double u=old.IntervalCorrection,v=old.SeparateWord.GetValueOrDefault();
                            a+=weight*u*(y-old.Adjusted);b+=weight*u*u;
                            c+=weight*v*(y-old.Timed);d+=weight*v*v;
                            odds+=2*weight*(Math.Pow(y-old.Related,2)-Math.Pow(y-old.Separated,2));
                        }
                        double correction=count==0?0:(g-time/count)*(product-time*hitSum/count)/(1+square-time*time/count);
                        correction=Math.Max(-1,Math.Min(1,correction));
                        double timed=clip(f.Adjusted+clip(a/b)*correction);
                        double separate=clip(timed+clip(c/d)*f.SeparateWord.GetValueOrDefault());
                        double combined=(Math.Exp(odds)*separate+f.Related)/(1+Math.Exp(odds));
                        if(!NearToe(f.IntervalCorrection,correction)||!NearToe(f.Timed,timed)||
                            !NearToe(f.Separated,separate)||!NearToe(f.Combined,combined))
                            throw new Exception("Forecast does not match earlier errors");
                        if(history.Count>=64){
                            double r=previous.Value?1:0;var query=new[]{1,r,g,r*g,1,r};
                            double diff=IntervalFit(sums,query,6)-IntervalFit(sums,query,5);
                            if(!f.SeparateWord.HasValue||!NearToe(f.SeparateWord.Value,Math.Max(-1,Math.Min(1,diff))))
                                throw new Exception("Interval-adjusted contrast differs from full regression");
                            compared++;
                        }
                    }
                    if(t%17==0){previous=null;continue;}
                    bool hit=rng.NextDouble()<(previous==(seconds<37)?.78:.22);
                    if(previous.HasValue)history.Add(new IntervalLog{Word=id,Hit=hit,Previous=previous.Value,Gap=g,Forecast=f});
                    SightContinuity.Complete(streams,TrendCue,camera,at,f,hit,link);
                    SightContinuity.Complete(streams,TrendCue,camera,at,f,!hit,link);
                    previous=hit;
                }
            }
            Check(compared>375,"Üç kamera dizisinde geçmişin tamamından hesaplanan zaman etkisi, iki ayrı regresyon ve hata ağırlıkları çevrimiçi tahminlerle uyuşuyor");
        }
        static void SightIntervalClockChecks(){
            var rng=new Random(811321);
            for(int pass=0;pass<2;pass++){
                SightContinuity[] first=null,second=null;
                var a=new[]{new SoloContrast(),new SoloContrast()};var b=new[]{new SoloContrast(),new SoloContrast()};
                double at=10;int used=0;
                for(int i=0;i<190;i++){
                    int id=rng.Next(2);at+=pass==0?8:rng.Next(1,90);
                    double later=10*at+5000,context=rng.NextDouble();
                    var f=SightContinuity.Freeze(ref first,TrendCue,0,at,context,a[id].Binding).Value;
                    var r=SightContinuity.Freeze(ref second,TrendCue,0,later,context,b[id].Binding).Value;
                    if(!NearToe(f.Timed,r.Timed)||!NearToe(f.Separated,r.Separated)||!NearToe(f.Combined,r.Combined)||
                        !NearToe(f.NearTime,r.NearTime)||!NearToe(f.Near,r.Near)||!NearToe(f.Blend,r.Blend)||
                        f.DistantWord.HasValue!=r.DistantWord.HasValue||
                        !NearToe(f.DistantWord.GetValueOrDefault(),r.DistantWord.GetValueOrDefault())||
                        !NearToe(f.Transfer,r.Transfer)||!NearToe(f.Revised,r.Revised)||
                        f.LocalError.HasValue!=r.LocalError.HasValue||!NearToe(f.Calibrated,r.Calibrated))
                        throw new Exception("Forecast depends on choice of time unit or origin");
                    if(pass==0&&(f.Difference.HasValue!=f.SeparateWord.HasValue||
                       !NearToe(f.Difference.GetValueOrDefault(),f.SeparateWord.GetValueOrDefault())||
                       !NearToe(f.Adjusted,f.Timed)||!NearToe(f.Related,f.Separated)||f.DistantWord.HasValue))
                        throw new Exception("Unexpected effect of constant interval");
                    if(f.SeparateWord.HasValue)used++;
                    bool hit=rng.Next(2)==0;
                    SightContinuity.Complete(first,TrendCue,0,at,f,hit,a[id]);
                    SightContinuity.Complete(second,TrendCue,0,later,r,hit,b[id]);
                }
                if(used<145)throw new Exception("Missing contrasts");
            }
            SightContinuity[] streams=null;
            var initial=SightContinuity.Freeze(ref streams,TrendCue,0,-double.MaxValue,.1).Value;
            SightContinuity.Complete(streams,TrendCue,0,-double.MaxValue,initial,true);
            Check(!SightContinuity.Freeze(ref streams,TrendCue,0,double.MaxValue,.1).HasValue&&
                SightContinuity.Freeze(ref streams,TrendCue,0,0,.1).Value.Previous==true,
                "Sabit aralıkta eski model korunuyor. Zaman birimi ve başlangıcı tahmini değiştirmiyor, taşan süre geçmişi bozmuyor");
        }
        static void IntervalPartialOverlap(){
            SightContinuity[] streams=null;
            var links=new[]{new SoloContrast(),new SoloContrast()};
            double at=0;bool previous=false;int count=0;
            for(int i=0;i<160;i++){
                int id=i%2;var link=links[id];
                // After a hit only, the gap identifies the word exactly.
                // After a miss both words occur at both gaps.
                at+=(previous?id==0:i%8<4)?12:48;
                var f=SightContinuity.Freeze(ref streams,TrendCue,0,at,.5,link.Binding).Value;
                if(f.SeparateWord.HasValue||f.NearWord.HasValue||f.DistantWord.HasValue)
                    throw new Exception("Only one group supplied independent evidence");
                if(f.Difference.HasValue)count++;
                bool hit=i%4<2;
                SightContinuity.Complete(streams,TrendCue,0,at,f,hit,link);
                previous=hit;
            }
            Check(count>145,"Süre yalnızca bir grupta sözcüğü tamamen belirlediğinde iki grubun sözcük etkileri karşılaştırılmıyor");
        }
        static void SightIntervalChecks(){
            IntervalMatrixChecks();SightIntervalClockChecks();
            IntervalPartialOverlap();
            NearbyBoundaryChecks();NearbyMatrixChecks();NearbyStudy();
            SightTransferChecks();SightTransferStudy();
            SightResidualChecks();SightResidualStudy();
            foreach(GapPattern p in Enum.GetValues(typeof(GapPattern)))IntervalReplay(p,32,160,640973);
        }
    }
}
