using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Integrate over the original credit intervals, then orthogonalize
        // the two columns in the opposite order to the online calculation.
        // Include all intervening intervals even if their cue differs.
        sealed class FeedbackReplay {
            int predictions,scored,negative,one,missing;
            double worst;
            void Compare(double a,double b){worst=Math.Max(worst,Math.Abs(a-b));}
            internal void CheckBefore(List<OrderExample> history,OrderExample query){
                var p=query.Before.GetValueOrDefault();
                var a=p.Order.GetValueOrDefault();var b=p.Joint.GetValueOrDefault();
                var rows=new List<double[]>();
                double mass=0,squares=0,age=0,total=0;
                double scoredMass=0,scoredSquares=0,priorLoss=0,adjustedLoss=0;
                for(int n=history.Count-1;n>=0;n--){
                    var h=history[n];var q=h.Before.GetValueOrDefault();
                    double end=age+h.Credit;
                    if(h.Cue==query.Cue&&q.Order.HasValue){
                        double w=(Math.Pow(.85,age)-Math.Pow(.85,end))/.15;
                        mass+=w;squares+=(Math.Pow(.85,2*age)-Math.Pow(.85,2*end))/(1-.85*.85);
                        double x=q.Order.Value.Candidate-q.Revised;
                        double y=q.Joint.HasValue?q.Joint.Value.Candidate-q.Order.Value.Combined:0;
                        double z=h.Observed-q.Revised,k=Math.Sqrt(w);
                        total+=w*(x*x+y*y+z*z);
                        rows.Add(new[]{k*x,k*y,k*z});
                        if(q.Feedback.HasValue){
                            double s=(Math.Pow(.97,age)-Math.Pow(.97,end))/.03;
                            scoredMass+=s;scoredSquares+=(Math.Pow(.97,2*age)-Math.Pow(.97,2*end))/(1-.97*.97);
                            var f=q.Feedback.Value;
                            priorLoss+=s*Math.Pow(f.Prior-h.Observed,2);
                            adjustedLoss+=s*Math.Pow(f.Estimate-h.Observed,2);
                        }
                    }
                    age=end;
                }
                bool available=a.Comparable&&mass>=1&&mass*mass>=2*squares;
                if(p.Feedback.HasValue!=available)throw new Exception("Feedback support mismatch");
                if(!available){missing++;return;}
                var saved=p.Feedback.Value;
                predictions++;
                if(!b.Comparable)one++;
                double u=a.Share,v=b.Comparable?b.Share:0;
                Compare(saved.Prior,b.Comparable?b.Combined:a.Combined);
                double extra=Math.Sqrt(2*total*squares)/mass;
                if(extra>0){
                    rows.Add(new[]{extra,0,extra*u});
                    rows.Add(new[]{0,extra,extra*v});
                    double xx=0,xz=0,yy=0,yz=0,yx=0;
                    foreach(var r in rows){yy+=r[1]*r[1];yz+=r[1]*r[2];yx+=r[1]*r[0];}
                    foreach(var r in rows){
                        double x=b.Comparable?r[0]-yx/yy*r[1]:r[0];
                        xx+=x*x;xz+=x*r[2];
                    }
                    u=xz/xx;
                    if(b.Comparable)v=(yz-yx*u)/yy;
                }
                Compare(saved.Gain,u);Compare(saved.Interaction,v);
                if(u<0||v<0)negative++;
                double expected=p.Revised+u*(a.Candidate-p.Revised)+v*(b.Candidate-a.Combined);
                Compare(saved.Estimate,Math.Min(query.Limit,Math.Max(0,expected)));
                if(saved.Comparable!=(scoredMass>=1&&scoredMass*scoredMass>=6*scoredSquares))
                    throw new Exception("Paired scores on a different clock");
                if(saved.Comparable){
                    scored++;
                    Compare(saved.PriorError,Math.Sqrt(priorLoss/scoredMass));
                    Compare(saved.AdjustedError,Math.Sqrt(adjustedLoss/scoredMass));
                }else if(saved.PriorError!=0||saved.AdjustedError!=0)throw new Exception("Early score");
            }
            internal void Report(){
                Console.WriteLine("    Recalibration forecasts {0} scored {1} negative {2} single {3} fallbacks {4} max {5:E6}",
                    predictions,scored,negative,one,missing,worst);
                Check(predictions>100&&negative>0&&scored>50&&one>0&&missing>0&&worst<1e-10,
                    "Yakın geçmişin iki katsayısı ve önceki hatalar, sonuç gelmeden yapılan bağımsız hesapla uyuşuyor");
            }
        }

        // Two interleaved cues. Only the relation for the first cue ever
        // changes. The learner receives neither the block nor the chosen
        // pairs. All trials include a future body measurement.
        static void RecurringOffsets(){
            const int runs=24,train=480,test=1024;
            var unseen=new OpposedLoad.Prediction[runs];
            foreach(int period in new[]{0,8,64,256}){
                var change=new OrderScore();var stable=new OrderScore();var start=new OrderScore();
                var windows=new OrderScore[8];
                for(int i=0;i<windows.Length;i++)windows[i]=new OrderScore();
                int wins=0;
                for(int run=0;run<runs;run++){
                    var rng=new Random(193055+313*run);var m=new OpposedLoad();
                    var row=new OrderScore();
                    var x=new double[6];var y=new double[6];
                    for(int t=-train;t<test;t++){
                        int cue=t&1;
                        // Symmetric squared levels. Every probe has the
                        // same total and zero net change after the cue.
                        double r=.03+.1*rng.NextDouble();
                        double[] levels={r,.15+r,.32+r,.68-r,.85-r,1-r};
                        for(int i=0;i<6;i++){
                            int j=rng.Next(i+1);x[i]=x[j];x[j]=Math.Sqrt(levels[i]);
                        }
                        m.Open(cue,x);
                        if(t==0){
                            if(period==0)unseen[run]=m.Pending.Value;
                            else if(!m.Pending.Value.Equals(unseen[run]))throw new Exception("Change known too soon");
                        }
                        bool large=(x[1]>x[5])==(x[3]>x[0]);
                        if(cue==1)large=!large;
                        else if(t>=0&&period>0&&((t/2/period)&1)==0)large=!large;
                        double fraction=(large?.57:.13)+.04*(rng.NextDouble()-.5);
                        for(int i=0;i<6;i++){
                            double d=x[i]*x[i];
                            y[i]=Math.Sqrt((1-fraction)*d+(d<.5?fraction:0));
                        }
                        var s=OpposedLoad.Measure(x,y).Value;
                        if(!NearToe(s.Down,s.Up))throw new Exception("Unbalanced comparison");
                        if(t>=0){
                            var p=m.Pending.Value;
                            if(cue==0){
                                row.Add(p,s.Offset);change.Add(p,s.Offset);
                                if(period>0&&t/2%period==0)start.Add(p,s.Offset);
                                if(period==256)windows[t/2%256/32].Add(p,s.Offset);
                            }else stable.Add(p,s.Offset);
                        }
                        m.Observe(cue,t+train+1,0,.12+.16*rng.NextDouble(),s);
                    }
                    if(row.Feedback<row.Joint)wins++;
                }
                change.Show("changing "+period+" wins "+wins);
                if(period>0)start.Show("first change "+period);
                stable.Show("other "+period);
                if(period==256)for(int k=0;k<windows.Length;k++)windows[k].Show("after change "+k);
                Check(change.Count==runs*test/2&&stable.Count==change.Count&&stable.Feedback<stable.Joint&&
                    (period==0||start.Count*period==change.Count)&&
                    (period==8?change.Feedback<1.02*change.Joint:change.Feedback<change.Joint&&wins>runs/2),
                    period+" · İkinci ipucunun geçmişi ayrı tutuluyor. Değişen koşulun ilk örneği de hesaba katılıyor");
            }
        }
    }
}
