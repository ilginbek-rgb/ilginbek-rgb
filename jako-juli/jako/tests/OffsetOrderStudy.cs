using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        enum OrderTask { Same, Reversed, Independent, TwoPairs, Noisy, Tiny, PairsReversed }
        sealed class OrderScore {
            internal double Old,New,Share,Joint,Influence;
            internal int Paired,Adjusted;
            internal double Feedback;
            internal int Count,Compared;
            internal void Add(OpposedLoad.Prediction p,double amount){
                var q=p.Order.GetValueOrDefault();
                if(q.Comparable)Compared++;
                double x=p.Revised-amount,y=q.Comparable?q.Combined-amount:x;
                var joint=p.Joint.GetValueOrDefault();
                if(joint.Comparable)Paired++;
                double z=joint.Comparable?joint.Combined-amount:y;
                Joint+=z*z;Influence+=joint.Share;
                var f=p.Feedback.GetValueOrDefault();
                double adjusted=p.Feedback.HasValue?f.Estimate-amount:z;
                if(p.Feedback.HasValue)Adjusted++;
                Feedback+=adjusted*adjusted;
                Old+=x*x;New+=y*y;Share+=q.Share;Count++;
            }
            internal void Show(string name){
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Feedback {0} n={1} adjusted={2} prior={3:F8} recent={4:F8}",
                    name,Count,Adjusted,Joint/Count,Feedback/Count));
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Drive order {0} n={1} compared={2} old={3:F8} new={4:F8} share={5:F6}",
                    name,Count,Compared,Old/Count,New/Count,Share/Count));
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Order products {0} n={1} paired={2} linear={3:F8} joint={4:F8} share={5:F6}",
                    name,Count,Paired,New/Count,Joint/Count,Influence/Count));
            }
        }

        // Query four previously unseen combinations *without* learning
        // from any of them. A and B have opposite training associations.
        static void OrderContrast(){
            const int runs=48;
            var familiar=new[]{.18,.30,.42,.58,.70,.82};
            double[,] old=new double[2,2],updated=new double[2,2];
            int hits=0;
            for(int run=0;run<runs;run++){
                var rng=new Random(173919+run*461);
                var model=new OpposedLoad();
                var x=new double[6];var y=new double[6];
                for(int n=0;n<600;n++){
                    int cue=rng.Next(2);
                    for(int i=0;i<6;i++){
                        int j=rng.Next(i+1);
                        x[i]=x[j];x[j]=Math.Sqrt(familiar[i]);
                    }
                    model.Open(cue,x);
                    double fraction=(x[2]>x[5])==(cue==0) ? .62 : .18;
                    for(int i=0;i<6;i++){
                        double d=x[i]*x[i];y[i]=Math.Sqrt(d*(1-fraction)+(d<.5?fraction:0));
                    }
                    model.Observe(cue,n+1,0,.06+.16*rng.NextDouble(),OpposedLoad.Measure(x,y));
                }
                for(int cue=0;cue<2;cue++){
                    double previous=0,start=0;
                    for(int k=0;k<2;k++){
                        var levels=new[]{.05,.21,k==0 ? .89 : .11,.79,.95,k==0 ? .11 : .89};
                        for(int i=0;i<6;i++)x[i]=Math.Sqrt(levels[i]);
                        model.Open(cue,x);var p=model.Pending.Value;
                        var q=p.Order.Value;
                        if(!q.Comparable||k==1&&!NearToe(previous,p.Revised))
                            throw new Exception("Unmatched order contrast");
                        if(k==0){previous=p.Revised;start=q.Combined;}
                        else if(cue==0?start>q.Combined:start<q.Combined)hits++;
                        old[cue,k]+=p.Revised;updated[cue,k]+=q.Combined;
                        model.Interrupt();
                    }
                }
            }
            for(int c=0;c<2;c++)Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "    Drive pair {0} baseline={1:F6}/{2:F6} with order={3:F6}/{4:F6} signed matches={5}",
                c,old[c,0]/runs,old[c,1]/runs,updated[c,0]/runs,updated[c,1]/runs,hits));
            Check(hits>=90,"İki ipucu, iki karşıt geçmiş ve dört yeni durumda ilk tahminler geri bildirim almadan ayrışıyor");
        }

        // Every permutation has the same total, capacity and net change
        // within its phase. The observer never gets the chosen pair.
        static void OffsetOrderStudy(){
            OrderContrast();
            const int runs=48,train=600,test=288;
            var familiar=new[]{.18,.30,.42,.58,.70,.82};
            var novel=new[]{.05,.11,.21,.79,.89,.95};
            int[] first={2,0,3},second={5,1,4};
            foreach(OrderTask arm in Enum.GetValues(typeof(OrderTask))){
                var all=new OrderScore();var immediate=new OrderScore();
                var blocks=new OrderScore[6];int wins=0,jointWins=0;
                for(int i=0;i<blocks.Length;i++)blocks[i]=new OrderScore();
                for(int run=0;run<runs;run++){
                    var rng=new Random(98765+run*479);
                    var observer=new OpposedLoad();var score=new OrderScore();
                    var x=new double[6];var y=new double[6];
                    for(int n=0;n<train+test;n++){
                        int cue=rng.Next(3);
                        var levels=n<train?familiar:novel;
                        for(int i=0;i<6;i++){
                            int j=rng.Next(i+1);
                            x[i]=x[j];x[j]=Math.Sqrt(levels[i]);
                        }
                        double credit=.06+.16*rng.NextDouble();
                        observer.Open(cue,x);
                        var frozen=observer.Pending;
                        int sign=x[first[cue]]>x[second[cue]]?1:-1;
                        int other=(cue+1)%3;
                        double r=rng.NextDouble();
                        if(arm==OrderTask.Reversed&&n>=train||arm==OrderTask.Noisy&&r<.2)sign=-sign;
                        if(arm==OrderTask.Independent)sign=r<.5?-1:1;
                        if((arm==OrderTask.TwoPairs||arm==OrderTask.PairsReversed)&&x[first[other]]<x[second[other]])sign=-sign;
                        if(arm==OrderTask.PairsReversed&&n>=train)sign=-sign;
                        double fraction=(.4+.22*sign+.06*(rng.NextDouble()-.5))*(arm==OrderTask.Tiny ? .001:1);
                        for(int i=0;i<6;i++){
                            double d=x[i]*x[i];
                            y[i]=Math.Sqrt(d>.5?d*(1-fraction):d+(1-d)*fraction);
                        }
                        var s=OpposedLoad.Measure(x,y).Value;
                        if(!NearToe(s.Down,s.Up)||!NearToe(s.Offset,(n<train?2.10:2.63)*fraction))
                            throw new Exception("Unmatched order outcome");
                        if(n>=train){
                            var p=frozen.Value;
                            if(!p.Comparable)throw new Exception("Missing base forecast");
                            score.Add(p,s.Offset);all.Add(p,s.Offset);
                            if(n==train)immediate.Add(p,s.Offset);
                            blocks[(n-train)/48].Add(p,s.Offset);
                        }
                        observer.Observe(cue,n+1,0,credit,s);
                    }
                    if(score.New<score.Old)wins++;
                    if(score.Joint<score.New)jointWins++;
                }
                all.Show(arm+" wins="+wins+" extra="+jointWins);immediate.Show(arm+" first");
                if(arm==OrderTask.Reversed)for(int k=0;k<6;k++)blocks[k].Show("reversed "+k);
                bool ok=arm==OrderTask.Reversed?blocks[0].New>blocks[0].Old&&blocks[5].New<blocks[5].Old:
                    arm==OrderTask.Independent||arm==OrderTask.TwoPairs?all.New<1.05*all.Old:
                    all.New<all.Old&&wins>runs/2;
                if(arm==OrderTask.PairsReversed){
                    for(int k=0;k<6;k++)blocks[k].Show("pair reversal "+k);
                    ok=blocks[0].Joint>blocks[0].New&&blocks[5].Joint<blocks[5].New;
                }else if(arm==OrderTask.TwoPairs)
                    ok&=all.Joint<.85*all.New&&immediate.Joint<immediate.New&&jointWins>runs/2;
                else ok&=all.Joint<=1.02*all.New;
                if(arm==OrderTask.PairsReversed||arm==OrderTask.Reversed)
                    ok&=all.Feedback<all.Joint&&blocks[5].Feedback<blocks[5].Joint;
                else if(arm==OrderTask.Independent)ok&=all.Feedback<1.01*all.Joint;
                else ok&=all.Feedback<all.Joint;
                Check(all.Count==runs*test&&all.Adjusted>runs*test/2&&ok,arm+" · Aynı toplam ve aynı net değişimle yeni düzeylerde 13.824 tahmin");
            }
        }
    }
}
