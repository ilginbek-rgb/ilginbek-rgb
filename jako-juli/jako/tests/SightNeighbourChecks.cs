using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Compute similarity directly between two observations, without
        // using cells, their accumulated weights or incremental covariance.
        static double PauseSimilarity(double a,double b,double first){
            double step=Math.Log(1.25);
            a=(a-first)/step;b=(b-first)/step;
            if(Math.Abs(a-b)>=2)return 0;
            double dot=0,left=0,right=0;
            for(int i=(int)Math.Floor(Math.Min(a,b));i<=Math.Ceiling(Math.Max(a,b));i++){
                double x=Math.Max(0,1-Math.Abs(a-i)),y=Math.Max(0,1-Math.Abs(b-i));
                dot+=x*y;left+=x*x;right+=y*y;
            }
            return dot/Math.Sqrt(left*right);
        }

        static void NearbyMatrixChecks(){
            var random=new Random(71083);
            SightContinuity[] streams=null;
            var links=new[]{new SoloContrast(),new SoloContrast(),new SoloContrast()};
            int compared=0,skips=0;
            double maxError=0;
            for(int camera=1;camera<=3;camera++){
                var past=new List<IntervalLog>();
                bool? previous=null;
                double at=300;
                for(int t=1;t<=260;t++){
                    int id=random.Next(3),seconds=random.Next(18,23)*(random.Next(2)+1);
                    double gap=Math.Log(seconds);at+=seconds;
                    var trial=SightContinuity.Freeze(ref streams,TrendCue,camera,at,random.NextDouble(),links[id].Binding).Value;
                    if(trial.Previous!=previous)throw new Exception("Stale preceding sight");
                    if(previous.HasValue){
                        double local=0,lh=0,total=0,th=0;
                        double a=0,b=1,c=0,d=1,odds=0;
                        var sums=new double[6,7];
                        for(int i=0;i<past.Count;i++){
                            var old=past[i];var saved=old.Forecast;
                            double y=old.Hit?1:0,w=Math.Pow(.5,(past.Count-1-i)/32.0);
                            double k=w*PauseSimilarity(old.Gap,gap,past[0].Gap);
                            if(old.Previous==previous){
                                total+=w;th+=w*y;local+=k;lh+=k*y;
                            }
                            double x=old.Gap-gap,p=old.Previous?1:0,z=old.Word==id?1:0;
                            var design=new[]{1,p,x,p*x,z,p*z,y};
                            for(int r=0;r<6;r++)for(int s=0;s<7;s++)sums[r,s]+=k*design[r]*design[s];
                            double u=saved.NearShift,v=saved.NearWord.GetValueOrDefault();
                            a+=w*u*(y-saved.Adjusted);b+=w*u*u;
                            c+=w*v*(y-saved.NearTime);d+=w*v*v;
                            odds+=2*w*(Math.Pow(y-saved.Combined,2)-Math.Pow(y-saved.Near,2));
                        }
                        double shift=total==0?0:(lh-local*th/total)/(1+local);
                        double timed=Life.Unit(trial.Adjusted+Life.Unit(a/b)*shift);
                        double near=Life.Unit(timed+Life.Unit(c/d)*trial.NearWord.GetValueOrDefault());
                        double blend=(trial.Combined+near*Math.Exp(odds))/(1+Math.Exp(odds));
                        if(!NearToe(shift,trial.NearShift)||!NearToe(timed,trial.NearTime)||
                            !NearToe(near,trial.Near)||!NearToe(blend,trial.Blend))
                            throw new Exception("Nearby correction or odds use a different clock");
                        if(past.Count>=130){
                            double r=previous.Value?1:0;
                            var query=new[]{1,r,0,0,1,r};
                            double diff=IntervalFit(sums,query,6)-IntervalFit(sums,query,5);
                            double expected=Math.Max(-1,Math.Min(1,diff));
                            if(!trial.NearWord.HasValue)throw new Exception("Missing local contrast");
                            maxError=Math.Max(maxError,Math.Abs(trial.NearWord.Value-expected));compared++;
                        }
                    }
                    if(t%19==0){previous=null;skips++;continue;}
                    bool hit=random.NextDouble()<(previous==(id==0) ? .7 : .3);
                    if(previous.HasValue)past.Add(new IntervalLog{Previous=previous.Value,Gap=gap,Word=id,Hit=hit,Forecast=trial});
                    SightContinuity.Complete(streams,TrendCue,camera,at,trial,hit,links[id]);
                    SightContinuity.Complete(streams,TrendCue,camera,at,trial,!hit,links[id]);
                    previous=hit;
                }
            }
            Console.WriteLine("    Nearby matrix {0} skipped {1} error {2:E8}",compared,skips,maxError);
            Check(compared>290&&maxError<1e-9&&skips==39,
                "Üç kamera dizisinde yakın bekleme süreleriyle öğrenilen katkı geçmişten kurulan bağımsız matrislerle uyuşuyor");
        }

        static void NearbyBoundaryChecks(){
            SightContinuity[] streams=null;
            var links=new[]{new SoloContrast(),new SoloContrast()};
            double at=800;
            for(int i=0;i<130;i++){
                var link=links[i%2];
                // Even inside one neighbourhood, fitting a line removes
                // the entire word effect if the two gaps encode the word.
                at+=i%2==0?20:21;
                var t=SightContinuity.Freeze(ref streams,TrendCue,0,at,.5,link.Binding).Value;
                if(t.NearWord.HasValue)throw new Exception("A perfectly confounded local interval");
                SightContinuity.Complete(streams,TrendCue,0,at,t,i%4<2,link);
            }
            var far=SightContinuity.Freeze(ref streams,TrendCue,0,at+60,.5,links[0].Binding).Value;
            if(far.NearWord.HasValue||far.DistantWord.HasValue||far.NearShift!=0||far.Near!=far.Adjusted)
                throw new Exception("Extrapolated a local word contribution");
            var fresh=SightContinuity.Freeze(ref streams,TrendCue,1,100,.3,links[0].Binding).Value;
            SightContinuity.Complete(streams,TrendCue,0,at+60,far,true,links[0]);
            SightContinuity.Complete(streams,TrendCue,1,100,fresh,false,links[0]);
            var again=SightContinuity.Freeze(ref streams,TrendCue,1,120,.5,links[0].Binding).Value;
            Check(!fresh.Previous.HasValue&&again.Previous==false&&!again.NearWord.HasValue&&
                !again.DistantWord.HasValue&&again.Near==.5&&again.Blend==.5&&again.Revised==.5,
                "Uzak süre, gecikmiş yanıt ve eski kamera dizisi yeni yerel karşılaştırmaya kanıt eklemiyor");
        }
    }
}
