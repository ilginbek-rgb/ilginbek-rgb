using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Read the forecast before the outcome and leave enough uninterrupted
        // frames to distinguish a late pulse from an expired observation.
        static double TimedJointEvent(SensoryCircuit c,int n,int target,double delay){
            var s=JointWindow(c,n);
            double when=.5+delay;
            for(double t=1;t<when;t+=.2)s.Sample(c,t,0,1);
            double prediction=s.Prediction(target,when);
            s.Sample(c,when,1<<target,1);
            s.Sample(c,when+.15,0,1);
            return prediction;
        }

        static void JointTimingChecks(){
            var lags=new[]{.5,1.05,1.24,1.25,1.26,1.45,2};
            var nets=lags.Select(lag=>new SensoryCircuit()).ToArray();
            double maxDifference=0,total=0;
            var cases=new Random(9442);
            for(int i=0;i<800;i++){
                int n=cases.Next(4),target=JointTarget(n);
                double sharp=TimedJointEvent(nets[0],n,target,lags[0]);
                for(int j=1;j<lags.Length;j++){
                    double score=TimedJointEvent(nets[j],n,target,lags[j]);
                    if(i>=600)maxDifference=Math.Max(maxDifference,Math.Abs(sharp-score));
                }
                if(i>=600)total+=sharp;
            }
            Check(nets.All(c=>c.Valid()&&c.Paths.Count==0)&&total/200>.88&&maxDifference<1e-6,
                "Aynı örüntünün yedi sabit gecikmede sonraki duyuma verdiği puan, iki zaman kanalının ortasında da korunuyor");

            var conflict=new SensoryCircuit();var predictable=new SensoryCircuit();
            var uncertain=new SensoryCircuit();var mixed=new SensoryCircuit();
            for(int i=0;i<400;i++){
                int n=i%4;
                bool odd=(i/4)%2==1;
                TimedJointEvent(conflict,n,odd?HeadCue:BeakCue,1.25);
                TimedJointEvent(predictable,n,HeadCue,JointTarget(n)==HeadCue?.6:2);
                TimedJointEvent(uncertain,n,HeadCue,odd?.6:2);
                TimedJointEvent(mixed,n,JointTarget(n),1.25);
            }
            Check(conflict.Valid()&&conflict.Joint.Paths.All(p=>p.DestinationDispersion()>.49&&p.Influence<.01)&&
                mixed.Joint.Paths.All(p=>p.DestinationDispersion()<1e-6&&p.Influence>.85),
                "İki bölge arasındaki gerçek belirsizlik, aynı duyumun iki zaman kanalına dağılmasından ayrılıyor");
            Check(predictable.Valid()&&uncertain.Valid()&&predictable.Joint.Paths.All(p=>p.Influence>.85)&&
                uncertain.Joint.Paths.All(p=>p.Influence<.01&&p.DestinationDispersion()<1e-6),
                "Hedef hep aynı olduğunda yalnızca önceki birleşimle öngörülebilen gecikme güven kazanıyor");

            double gain=0,randomScore=0,orderedScore=0,changedScore=0;
            int count=0;
            for(int seed=1;seed<=12;seed++){
                var cues=new Random(seed*4483);var outcomes=new Random(seed*5107);var jitter=new Random(seed*7163);
                var shuffled=new SensoryCircuit();var regular=new SensoryCircuit();var changed=new SensoryCircuit();
                for(int i=0;i<640;i++){
                    int n=cues.Next(4);
                    double predicted=TimedJointEvent(shuffled,n,JointTarget(outcomes.Next(4)),1.25);
                    double stable=TimedJointEvent(regular,n,JointTarget(n),1.25+.2*(jitter.NextDouble()-.5));
                    double reversed=TimedJointEvent(changed,n,JointTarget(i<320?n:n^1),1.25);
                    if(i<480)continue;
                    gain+=shuffled.Joint.Find(JointBits(n)).Influence;
                    randomScore+=predicted;orderedScore+=stable;changedScore+=reversed;count++;
                }
                if(!shuffled.Valid()||!regular.Valid()||!changed.Valid())throw new Exception("Geçersiz gecikme kaydı");
            }
            Console.WriteLine("    Ortak zaman · {0} karşılaşma, karışık {1:F5}, ek ağırlık {2:F6}, zaman sapması {3:F5}, tersine dönüş {4:F5}",
                count,randomScore/count,gain/count,orderedScore/count,changedScore/count);
            Check(Math.Abs(randomScore/count-.5)<.04&&gain/count<.001&&orderedScore/count>.80&&changedScore/count>.88,
                "Gecikme sapması ve tersine dönen ilişkiler öğrenilirken rastgele sonuçlar ortalamada ek ağırlık kazanmıyor");

            var path=mixed.Joint.Paths[0];
            path.WeightSquares=path.Evidence*path.Evidence;
            Check(path.Influence==0&&mixed.Valid(),"Tek etkili karşılaştırma, çok sayıda tekrarda bile zaman güveni üretmiyor");
        }
    }
}
