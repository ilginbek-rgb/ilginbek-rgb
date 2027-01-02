using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] MeasuredShares(PlantarAfferents units,bool slow){
            var v=new double[8];
            for(int i=0;i<24;i++)v[i/3]+=slow?units.Reference(i):units.Strain(i);
            double sum=v.Sum();
            return v.Select(x=>x/sum).ToArray();
        }

        // Recreate both fits from the actual past observations. Scaling
        // every design row by 100 gives the .0001 penalty with unit QR.
        static void RevisionQr(){
            var past=new List<double[][]>();
            var g=new ForecastGrip();var rng=new Random(710512);
            double worst=0;
            int clipped=0;
            g.Read(0,.5);
            for(int t=25;t<=250;t+=25)g.Read(t,.5);
            for(int n=0;n<64;n++){
                int start=250+n*250,cut=200+rng.Next(26);
                for(int t=20;t<=180;t+=20)g.Read(start+t,.15+.7*rng.NextDouble());
                for(int t=181;t<cut;t++)g.Read(start+t,.2+.6*rng.NextDouble());
                var previous=MeasuredShares(g.Units,false);
                double hold=.05+.9*rng.NextDouble();
                g.Read(start+cut,hold,3);
                var fast=MeasuredShares(g.Units,false);var slow=MeasuredShares(g.Units,true);
                // A different reading after the cutoff cannot revise again.
                g.Read(start+238,1-hold);
                int delay=rng.Next(15);
                double share=.08+.84*rng.NextDouble();
                g.Read(start+250+delay,share,3);
                if(g.Memory.Latest.HasValue&&g.Memory.Latest.Value.Tick>start)
                    throw new Exception("Unconfirmed score");
                g.Read(start+251+delay,share);
                var s=g.Memory.Latest.Value;
                var r=s.Revision.Value;
                if(r.Prior!=n||s.Tick!=start+250||!NearToe(r.Lead,(250-cut)*.001)||
                    !NearToe(r.Elapsed,(250+delay-cut)*.001)||!NearToe(r.PressureError,Math.Abs(share-hold)))
                    throw new Exception("Wrong issue, confirmation or delivery time");
                var a=ToeTimeQr(past,1);var b=ToeTimeQr(past,2);
                var rows=new double[8][];var joint=new double[8];var single=new double[8];
                for(int i=0;i<8;i++){
                    double x=fast[i]-slow[i],z=25*(fast[i]-previous[i]),y=(i<4?share:1-share)/4;
                    rows[i]=new[]{100*x,100*z,100*(y-fast[i])};
                    joint[i]=Math.Max(0,fast[i]+x*b[0]+z*b[1]);
                    single[i]=Math.Max(0,fast[i]+x*a[0]);
                }
                double first=joint.Take(4).Sum()/joint.Sum();
                if(r.Clipped!=(joint.Sum()>1+1e-10))throw new Exception("Unmarked clipping");
                if(r.Clipped)clipped++;
                double contrast=single.Take(4).Sum()/single.Sum();
                foreach(double delta in new[]{b[0]-r.FastGain,b[1]-r.RateGain,r.FirstFoot-first,
                    r.Error-Math.Abs(first-share),r.ContrastError-Math.Abs(contrast-share),
                    r.StrainError-Math.Abs(fast.Take(4).Sum()-share),
                    r.OriginalError-Math.Abs(s.History.Value.Profile.FirstFoot-share)})
                    worst=Math.Max(worst,Math.Abs(delta));
                past.Add(rows);
            }
            Console.WriteLine("    Revision QR n {0} worst {1:E5} clipped {2}",past.Count,worst,clipped);
            Check(worst<1e-10,"64 farklı teslimde iki tahminin hataları ve öğrenilen katsayılar geçmişin bağımsız QR hesabıyla aynı");
        }

        static void RevisionDeadline(){
            // The interval 450..475 lies inside a single delivery. No
            // reconstructed tick within the packet may issue a forecast.
            var g=new ForecastGrip();
            foreach(int t in new[]{0,125,250,375,449,476,500,501})
                g.Read(t,.46+.1*Math.Sin(t*.01));
            if(g.Memory.Latest.Value.Revision.HasValue)throw new Exception("Backdated update");
            foreach(int t in new[]{601,700,725,746,750,751})g.Read(t,.48+.17*Math.Cos(t*.012));
            var r=g.Memory.Latest.Value.Revision.Value;
            if(r.Prior!=0||r.RateGain!=0||r.FastGain!=0||!NearToe(r.Elapsed,.025)||
                !NearToe(r.Error,r.StrainError))throw new Exception("Learned from an absent update");
            Check(true,"Teslim aradaki süreyi aşarsa geriye dönük tahmin yok. İlk gerçek örnek eski tahminden puan almıyor");
        }

        // A single abrupt sample can drive the linear estimate past
        // the physical range. A later reversal must still be scored.
        static void RevisionLimits(){
            foreach(double high in new[]{.02,.98})foreach(bool reverse in new[]{false,true}){
                var g=new ForecastGrip();
                for(int t=0;t<=3251;t++){
                    double value=t<=3000?.5+BranchShift(t,true,false):
                        t<3225?.5:t==3225||!reverse?high:1-high;
                    g.Read(t,value);
                }
                var score=g.Memory.Latest.Value;
                var q=score.Revision.Value;
                if(!q.Clipped||!NearToe(q.FirstFoot,high<.5?0:1)||!NearToe(q.Error,reverse?.98:.02)||
                    !CareReading.GripForecastLine(score).Contains("negatif pay sıfırlandı"))
                    throw new Exception("Extreme estimate changed after issue");
            }
            Check(true,"Ani basınçta negatif payların sıfırlandığı belirtiliyor. Sonraki ters yük önceki tahmini değiştirmiyor");
        }

        static void RevisionChecks(){
            RevisionDeadline();RevisionQr();RevisionLimits();RevisionStudy();
        }
    }
}
