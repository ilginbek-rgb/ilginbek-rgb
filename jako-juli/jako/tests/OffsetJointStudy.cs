using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ExcludedRankings(){
            var training=new[]{.18,.30,.42,.58,.70,.82};
            const int runs=48;
            var linear=new double[2,4];var joint=new double[2,4];
            var summary=new OrderScore();
            int complete=0,correct=0,earlier=0;
            for(int run=0;run<runs;run++){
                var rng=new Random(371192+173*run);
                var m=new OpposedLoad();
                var x=new double[6];var y=new double[6];var rank=new int[6];
                for(int n=0;n<800;n++){
                    // Exclude every testing permutation and its complete
                    // reversal, which produces exactly the same products.
                    do{
                        for(int i=0;i<6;i++){
                            int j=rng.Next(i+1);rank[i]=rank[j];rank[j]=i;
                        }
                    }while(Math.Abs(rank[1]-rank[4])==5&&Math.Abs(rank[2]-rank[5])==3);
                    for(int i=0;i<6;i++)x[i]=Math.Sqrt(training[rank[i]]);
                    int cue=rng.Next(2);
                    m.Open(cue,x);
                    bool same=(x[1]>x[4])==(x[2]>x[5]);
                    double fraction=same==(cue==0)?.62:.18;
                    for(int i=0;i<6;i++){
                        double d=x[i]*x[i];
                        y[i]=Math.Sqrt(d*(1-fraction)+(d<.5?fraction:0));
                    }
                    m.Observe(cue,n+1,0,.06+.16*rng.NextDouble(),OpposedLoad.Measure(x,y));
                }

                // Both cues see the same four probes. No outcomes or
                // learning between queries. Each drive gets a new level.
                for(int cue=0;cue<2;cue++){
                    bool covered=true;
                    double lo=3,hi=0,oldLo=3,oldHi=0;
                    for(int k=0;k<4;k++){
                        bool a=(k&2)!=0,b=(k&1)!=0,large=(a==b)==(cue==0);
                        double u=a?.95:.05,v=b?.89:.11;
                        var levels=new[]{.21,u,v,.79,1-u,1-v};
                        for(int i=0;i<6;i++)x[i]=Math.Sqrt(levels[i]);
                        m.Open(cue,x);var p=m.Pending.Value;
                        var q=p.Order.GetValueOrDefault();var j=p.Joint.GetValueOrDefault();
                        if(!p.Comparable||!NearToe(OpposedMaximum(x),2.63))
                            throw new Exception("Unmatched transfer");
                        double one=q.Comparable?q.Combined:p.Revised;
                        double both=j.Comparable?j.Combined:one;
                        linear[cue,k]+=one;joint[cue,k]+=both;
                        covered&=j.Comparable;
                        if(large){lo=Math.Min(lo,both);oldLo=Math.Min(oldLo,one);}
                        else{hi=Math.Max(hi,both);oldHi=Math.Max(oldHi,one);}
                        summary.Add(p,2.63*(large?.62:.18));
                        m.Interrupt();
                    }
                    if(covered)complete++;
                    if(lo>hi+1e-10)correct++;
                    if(oldLo>oldHi+1e-10)earlier++;
                }
            }
            summary.Show("excluded");
            for(int c=0;c<2;c++)for(int k=0;k<4;k++)
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Joint cue {0} cell {1} linear={2:F7} joint={3:F7}",c,k,linear[c,k]/runs,joint[c,k]/runs));
            Console.WriteLine("    Joint entire groups {0} prior {1} new {2} total {3}",complete,earlier,correct,2*runs);
            Check(correct>earlier&&summary.Joint<summary.New,
                "Dört yeni sıralamada iki karşıt geçmiş ilk tahminleri ayırıyor. Ara sonuç verilmiyor");
        }

        // One representative of each order and its global reversal.
        static List<int[]> MirrorGroups(Random rng){
            var list=new List<int[]>();
            for(int n=0;n<720;n++){
                int code=n;
                var r=new int[6];
                for(int i=0;i<6;i++){
                    int j=code%(i+1);code/=i+1;
                    r[i]=r[j];r[j]=i;
                }
                if(r[0]<3)list.Add(r);
            }
            if(list.Count!=360||list.Select(x=>string.Join("",x)).Distinct().Count()!=360)
                throw new Exception("Repeated or missing permutations");
            for(int i=list.Count-1;i>0;i--){
                int j=rng.Next(i+1);var t=list[i];list[i]=list[j];list[j]=t;
            }
            return list;
        }

        // Test a full ordering once, in the fold that excludes it and
        // its mirror. The model sees each other ordering once per cue.
        static void AllRankings(){
            var train=new[]{.14,.27,.39,.61,.73,.86};
            var test=new[]{.08,.17,.23,.77,.83,.92};
            var rng=new Random(425087);var groups=MirrorGroups(rng);
            var cells=new[]{new OrderScore(),new OrderScore()};
            var correct=new int[2];var prior=new int[2];
            var left=new double[2];var right=new double[2];
            for(int fold=0;fold<5;fold++){
                var m=new OpposedLoad();
                var examples=new List<int[]>();
                for(int i=0;i<groups.Count;i++)if(i%5!=fold){
                    foreach(bool mirror in new[]{false,true})for(int c=0;c<2;c++){
                        int[] v=groups[i].Select(k=>mirror?5-k:k).Concat(new[]{c}).ToArray();
                        examples.Insert(rng.Next(examples.Count+1),v);
                    }
                }
                int t=0;
                foreach(var r in examples){
                    int cue=r[6];
                    var x=r.Take(6).Select(k=>Math.Sqrt(train[k])).ToArray();
                    m.Open(cue,x);
                    bool high=((r[0]>r[3])==(r[4]>r[2]))==(cue==0);
                    double fraction=high?.62:.18;
                    var y=x.Select(k=>Math.Sqrt(k*k*(1-fraction)+(k*k<.5?fraction:0))).ToArray();
                    m.Observe(cue,++t,0,.1,OpposedLoad.Measure(x,y));
                }
                for(int i=fold;i<groups.Count;i+=5)foreach(bool mirror in new[]{false,true}){
                    var r=groups[i].Select(k=>mirror?5-k:k).ToArray();
                    var x=r.Select(k=>Math.Sqrt(test[k])).ToArray();
                    bool same=(r[0]>r[3])==(r[4]>r[2]);
                    int bucket=Math.Min(Math.Abs(r[0]-r[3]),Math.Abs(r[4]-r[2]))==1?0:1;
                    for(int cue=0;cue<2;cue++){
                        m.Open(cue,x);var p=m.Pending.Value;
                        var q=p.Order.GetValueOrDefault();var j=p.Joint.GetValueOrDefault();
                        left[cue]=q.Comparable?q.Combined:p.Revised;
                        right[cue]=j.Comparable?j.Combined:left[cue];
                        cells[bucket].Add(p,2.52*(same==(cue==0)?.62:.18));
                        m.Interrupt();
                    }
                    int top=same?0:1;
                    if(left[top]>left[1-top]+1e-10)prior[bucket]++;
                    if(right[top]>right[1-top]+1e-10)correct[bucket]++;
                }
            }
            for(int b=0;b<2;b++){
                cells[b].Show("margin "+b);
                Console.WriteLine("    Joint margin {0} baseline {1} correct {2}/{3}",b,prior[b],correct[b],cells[b].Count/2);
            }
            Check(cells.Sum(x=>x.Count)==1440&&cells.All(x=>x.Joint<x.New)&&correct.Sum()>prior.Sum(),
                "720 sıranın her biri ve tam tersi aynı eğitim kümesinden çıkarılıyor. Yakın düzeyler ayrıca ölçülüyor");
        }

        static void RankSymmetry(){
            var m=new OpposedLoad();
            var rising=new[]{.05,.25,.5,.7,.85,.98};
            var falling=rising.Reverse().ToArray();
            for(int n=0;n<160;n++){
                var x=n%2==0?rising:falling;
                m.Open(0,x);
                if(m.Pending.GetValueOrDefault().Joint.HasValue)
                    throw new Exception("Mirrored ranks invented interaction evidence");
                m.Observe(0,n+1,0,.75,OpposedLoad.Measure(x,x));
            }
            Check(m.Latest.Value.Before.Value.Order.Value.Comparable,
                "Bütün sıraların tersine dönmesi tek başına iki düzeyin birlikte etkisi için kanıt sağlamıyor");
        }
    }
}
