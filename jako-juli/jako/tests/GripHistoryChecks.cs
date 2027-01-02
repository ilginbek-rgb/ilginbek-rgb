using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] HistoryShares(Random rng){
            var v=Enumerable.Range(0,8).Select(i=>Math.Pow(rng.NextDouble(),4)).ToArray();
            double norm=v.Sum();
            return v.Select(x=>x/norm).ToArray();
        }
        static double[] HistoryPads(double[] shares){
            var pads=new double[24];
            for(int i=0;i<8;i++)pads[3*i+1]=shares[i];
            return pads;
        }

        // Rebuild every change fit from all previous informative rows
        // using QR, and check the gradient at each vertex of the blend.
        static void HistoryFitChecks(){
            var inputs=new List<double[]>();var steps=new List<double[][]>();
            var past=new List<double[][]>();
            var model=new GripHistory();var rng=new Random(87351);
            int clipped=0;
            inputs.Add(HistoryShares(rng));
            for(int n=0;n<120;n++){
                var current=inputs[n];var baseline=HistoryShares(rng);
                model.Issue(HistoryPads(current),baseline,new int[8*GripPulseProfile.Knots]);
                var next=n%19<4?current:HistoryShares(rng);
                var t=model.Score(HistoryPads(next));
                double a=.01,b=0,c=.01,d=0,e=0;
                for(int j=0;j<steps.Count;j++){
                    double w=Math.Pow(.95,(steps.Count-1-j)*.5);
                    foreach(var row in steps[j])
                        MomentRow(w*row[0],w*row[1],w*row[2],ref a,ref b,ref c,ref d,ref e);
                }
                double first=(d-b*e/c)/a,second=e/c;
                if(t.Prior!=steps.Count||!NearToe(t.Last,first)||!NearToe(t.Previous,second))
                    throw new Exception("Change fit differs from QR");
                var block=new double[8][];var compare=new double[8][];
                var mean=new double[8];var trend=new double[8];
                double mass=0;
                for(int j=0;j<=n;j++){
                    double w=Math.Pow(.95,n-j);
                    mass+=w;
                    for(int i=0;i<8;i++)mean[i]+=w*inputs[j][i];
                }
                for(int i=0;i<8;i++){
                    mean[i]/=mass;
                    double x=n==0?0:current[i]-inputs[n-1][i];
                    double z=n<2?0:inputs[n-1][i]-inputs[n-2][i];
                    trend[i]=Math.Max(0,current[i]+first*x+second*z);
                    block[i]=new[]{x,z,next[i]-current[i]};
                }
                double norm=trend.Sum();
                if(norm>1+1e-8)clipped++;
                double fast=t.Weights.Fast,slow=t.Weights.Slow;
                double df=.0001*fast,ds=.0001*slow;
                for(int j=0;j<past.Count;j++)foreach(var row in past[j]){
                    double residual=Math.Pow(.95,past.Count-1-j)*(fast*row[0]+slow*row[1]-row[2]);
                    df+=residual*row[0];ds+=residual*row[1];
                }
                double bound=Math.Min(0,Math.Min(df,ds))-fast*df-slow*ds;
                if(!(fast>=0&&slow>=0&&fast+slow<=1+1e-12&&bound>=-1e-10))
                    throw new Exception("Combined estimate is outside the constrained optimum");
                double error=0,avg=0,motion=0,foot=0;
                for(int i=0;i<8;i++){
                    double f=trend[i]/norm-baseline[i],s=mean[i]-baseline[i],y=next[i]-baseline[i];
                    compare[i]=new[]{f,s,y};
                    if(i<4)foot+=baseline[i]+fast*f+slow*s;
                    error+=.5*Math.Abs(fast*f+slow*s-y);
                    avg+=.5*Math.Abs(s-y);motion+=.5*Math.Abs(f-y);
                }
                if(!NearToe(foot,t.FirstFoot)||!NearToe(error,t.Error)||!NearToe(avg,t.MeanError)||!NearToe(motion,t.TrendError))
                    throw new Exception("Forecast reconstruction");
                if(n>=2){
                    foreach(var rows in new[]{block,compare})if(rows.Sum(v=>v[0]*v[0]+v[1]*v[1])>1e-12)
                        (rows==block?steps:past).Add(rows);
                }
                inputs.Add(next);
            }
            Check(clipped>0&&steps.Count<118&&steps.Count>80,
                "120 yük dağılımında değişim katsayıları, kırpma ve birleşik tahmin tam geçmişten yeniden hesaplandı");
        }

        // A new support must start cold even when the clock is continuous.
        static void HistoryResetChecks(){
            for(int mode=0;mode<4;mode++){
                var g=new ForecastGrip();
                for(int ms=0;ms<=2250;ms+=50)g.Read(ms,.5+.18*Math.Sin(ms*Math.PI/500));
                if(g.Memory.Latest.Value.History.Value.Prior<2)throw new Exception("No warm history");
                switch(mode){
                    case 0:g.Units.Clear();break;
                    case 1:g.Read(2250,.37);break;
                    case 2:g.Trace.Observe(g.Rig.State,g.Rig.Pose,null,12.26,null);break;
                    case 3:g.Trace.Clear();break;
                }
                GripHistory.Trial? first=null;
                for(int ms=2300;ms<=3500;ms+=50){
                    g.Read(ms,.51+.11*Math.Cos(ms*Math.PI/500),3);
                    var score=g.Memory.Latest;
                    if(score.HasValue&&score.Value.History.HasValue){
                        var q=score.Value.Revision.Value;
                        if(q.Prior!=0||q.FastGain!=0||q.RateGain!=0)
                            throw new Exception("Carried a revision across a break "+mode);
                        first=score.Value.History;break;
                    }
                }
                if(!first.HasValue||first.Value.Prior!=0||first.Value.Weights.Hold!=1||
                    first.Value.Profile.Prior!=0||first.Value.Profile.Weight!=0||
                    first.Value.Last!=0||first.Value.Previous!=0)throw new Exception("Carried a grip across a break "+mode);
            }
            Check(true,"Saat sıfırlaması, aynı anda düzeltme, destek kaybı ve oturum temizliği sonrası eski yük değişimleri yeni tutuşa taşınmıyor");
        }

        static void GripHistoryChecks(){
            ProfileChecks();RevisionChecks();
            HistoryFitChecks();
            HistoryResetChecks();
            HistoryBranchChecks();
            LoadHistoryStudy();
        }
    }
}
