using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Batch reference. Fit a straight line to the word indicator
        // separately for each band and previous outcome, then score each
        // raw observation against that line. No online cells or merges.
        static double? BatchDistant(List<IntervalLog> past,int id,double gap,bool previous){
            if(past.Count==0)return null;
            double first=past[0].Gap,step=Math.Log(1.25),pos=(gap-first)/step;
            double cross=0,penalty=1;
            var weights=new double[past.Count];
            // The input range in this check is 11 to 104 seconds.
            for(int bin=-12;bin<=12;bin++){
                if(Math.Abs(pos-bin)<=2+1e-10)continue;
                double[] power=new double[2],sum=new double[2];
                for(int state=0;state<2;state++){
                    double mass=0,time=0,word=0;
                    for(int i=0;i<past.Count;i++){
                        var r=past[i];weights[i]=0;
                        if(r.Previous!=(state==1))continue;
                        double q=Math.Abs((r.Gap-first)/step-bin);
                        if(q>=1)continue;
                        double w=Math.Pow(.5,(past.Count-1-i)/32.0)*(1-q)*(1-q)/((1-q)*(1-q)+q*q);
                        weights[i]=w;mass+=w;time+=w*r.Gap;
                        if(r.Word==id)word+=w;
                    }
                    if(mass==0)continue;
                    double xx=0,xz=0;
                    for(int i=0;i<past.Count;i++){
                        double x=past[i].Gap-time/mass,z=(past[i].Word==id?1:0)-word/mass;
                        xx+=weights[i]*x*x;xz+=weights[i]*x*z;
                    }
                    double slope=xx>1e-14*mass?xz/xx:0;
                    for(int i=0;i<past.Count;i++){
                        double residual=(past[i].Word==id?1:0)-word/mass-slope*(past[i].Gap-time/mass);
                        power[state]+=weights[i]*residual*residual;
                        if(past[i].Hit)sum[state]+=weights[i]*residual;
                    }
                }
                if(power[0]<1e-8||power[1]<1e-8)continue;
                double information=1/(1/power[0]+1/power[1]);
                cross+=information*(sum[1]/power[1]-sum[0]/power[0]);
                penalty+=information;
            }
            if(penalty==1)return null;
            double value=(previous ? .25 : -.25)*cross/penalty;
            return Math.Min(1,Math.Max(-1,value));
        }

        static void SightTransferChecks(){
            var random=new Random(412749);
            SightContinuity[] streams=null;
            var links=new[]{new SoloContrast(),new SoloContrast(),new SoloContrast()};
            int compared=0,open=0,skips=0,adjusted=0;
            double error=0;
            for(int camera=1;camera<=3;camera++){
                var past=new List<IntervalLog>();double at=300;
                bool? previous=null;
                for(int k=1;k<=240;k++){
                    int id=random.Next(links.Length),seconds=random.Next(11,14)*(1<<random.Next(4));
                    double gap=Math.Log(seconds);at+=seconds;
                    var t=SightContinuity.Freeze(ref streams,TrendCue,camera,at,random.NextDouble(),links[id].Binding).Value;
                    if(t.Previous!=previous)throw new Exception("Stale predecessor");
                    if(previous.HasValue){
                        double? d=BatchDistant(past,id,gap,previous.Value);
                        if(t.DistantWord.HasValue!=d.HasValue)throw new Exception("Different transfer support");
                        if(d.HasValue)compared++;
                        double a=0,b=1,time=0,transfer=0;
                        for(int i=0;i<past.Count;i++){
                            var r=past[i];var old=r.Forecast;
                            double y=r.Hit?1:0,w=Math.Pow(.5,(past.Count-1-i)/32.0);
                            double x=old.DistantWord.GetValueOrDefault();
                            a+=w*x*(y-old.NearTime);b+=w*x*x;
                            if(old.NearWord.HasValue||!old.DistantWord.HasValue)continue;
                            double decay=2*w*PauseSimilarity(r.Gap,gap,past[0].Gap);
                            double original=Math.Pow(y-old.Blend,2);
                            time+=decay*(original-Math.Pow(y-old.NearTime,2));
                            transfer+=decay*(original-Math.Pow(y-old.Transfer,2));
                        }
                        double predicted=Life.Unit(t.NearTime+Life.Unit(a/b)*d.GetValueOrDefault());
                        double revised=t.Blend;
                        if(d.HasValue&&!t.NearWord.HasValue){
                            open++;
                            revised=(t.Blend+Math.Exp(time)*t.NearTime+Math.Exp(transfer)*predicted)/
                                (1+Math.Exp(time)+Math.Exp(transfer));
                        }
                        error=Math.Max(error,Math.Abs(d.GetValueOrDefault()-t.DistantWord.GetValueOrDefault()));
                        error=Math.Max(error,Math.Max(Math.Abs(predicted-t.Transfer),Math.Abs(revised-t.Revised)));
                        double? shift=BatchResidual(past,t,gap,true,true);
                        if(shift.HasValue!=t.LocalError.HasValue)throw new Exception("Different evidence for correction");
                        if(shift.HasValue)adjusted++;
                        error=Math.Max(error,Math.Abs(shift.GetValueOrDefault()-t.LocalError.GetValueOrDefault()));
                        error=Math.Max(error,Math.Abs(Life.Unit(revised+shift.GetValueOrDefault())-t.Calibrated));
                    }
                    if(k%17==0){previous=null;skips++;continue;}
                    bool hit=random.NextDouble()<(previous==(id==0) ? .8 : .2);
                    if(previous.HasValue)past.Add(new IntervalLog{Previous=previous.Value,Word=id,Hit=hit,Gap=gap,Forecast=t});
                    SightContinuity.Complete(streams,TrendCue,camera,at,t,hit,links[id]);
                    SightContinuity.Complete(streams,TrendCue,camera,at,t,!hit,links[id]);
                    previous=hit;
                }
            }
            Console.WriteLine("    Transfer batch {0} open {1} skipped {2} error {3:E7}",compared,open,skips,error);
            Console.WriteLine("    Calibrated batch {0} adjustments",adjusted);
            Check(compared>520&&open>30&&adjusted>400&&skips==42&&error<1e-9,
                "Üç kamera dizisinde süreler arası aktarım, eski gözlemlerden tek tek hesaplanan artıklar ve tahmin hatalarıyla uyuşuyor");
            DisjointTransferChecks();
        }

        static void DisjointTransferChecks(){
            SightContinuity[] streams=null;
            var links=new[]{new SoloContrast(),new SoloContrast()};
            bool prior=false;double at=300;
            for(int i=0;i<128;i++){
                // Both words occur after both states but previous hits
                // and misses occupy completely different pause bands.
                at+=prior?12:48;
                var link=links[i%2];
                var t=SightContinuity.Freeze(ref streams,TrendCue,0,at,.5,link.Binding).Value;
                if(t.DistantWord.HasValue)throw new Exception("Pooled unrelated bands");
                prior=i%4<2;
                SightContinuity.Complete(streams,TrendCue,0,at,t,prior,link);
            }
            var far=SightContinuity.Freeze(ref streams,TrendCue,0,at+96,.5,links[0].Binding).Value;
            Check(far.SeparateWord.HasValue&&!far.DistantWord.HasValue&&far.Blend==far.Revised,
                "Önceki görüntünün varlığı ve yokluğu ayrı sürelerde karşılaştırılabiliyorsa ortak sözcük etkisi taşınmıyor");
        }
    }
}
