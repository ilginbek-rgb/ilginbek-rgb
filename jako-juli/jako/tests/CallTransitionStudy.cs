using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class SequenceLoss {
            internal double Flat,Ordered,Mixed,Share;
            internal int Count;
            internal void Add(CallTransition.Trial t){
                Flat+=t.FlatError;Ordered+=t.OrderedError;Mixed+=t.Error;Share+=t.OrderShare;Count++;
            }
            internal void Report(string name){
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    Call transition {0} n={1} pooled={2:F6} ordered={3:F6} mixed={4:F6} orderWeight={5:F6}",
                    name,Count,Flat/Count,Ordered/Count,Mixed/Count,Share/Count));
            }
        }
        static void CallTransitionStudy(){
            var unseen=new SequenceLoss();var stable=new SequenceLoss();
            var reversal=new SequenceLoss[6];
            for(int i=0;i<reversal.Length;i++)reversal[i]=new SequenceLoss();
            var random=new SequenceLoss();
            var cues=new byte[2,3][];
            for(int i=0;i<3;i++){
                cues[0,i]=SequenceShape(2,i+3,6);cues[1,i]=SequenceShape(6,i+3,2);
            }
            var ends=new[]{SequenceShape(8,8,8),SequenceShape(10,10,10)};
            // Same inputs across conditions. A new middle band first occurs
            // at pair 65. The mapping changes there in the reversal arm.
            for(int run=0;run<64;run++)for(int scenario=0;scenario<3;scenario++){
                var model=new CallTransition();
                var rng=new Random(10417+run);
                for(int n=0;n<112;n++){
                    int side=rng.Next(2),middle=n<64?rng.Next(2):2,noise=rng.Next(2);
                    int label=scenario==2?noise:scenario==1&&n>=64?1-side:side;
                    var trial=SequencePair(model,n,cues[side,middle],ends[label]);
                    if(n<64)continue;
                    var t=trial.Value;
                    if(t.Prior!=n)throw new Exception("Dizi geçmişi");
                    if(scenario==0){
                        if(n==64)unseen.Add(t);
                        stable.Add(t);
                    }else if(scenario==2)random.Add(t);
                    else reversal[(n-64)/8].Add(t);
                }
            }
            unseen.Report("first");stable.Report("stable");random.Report("independent");
            for(int i=0;i<reversal.Length;i++)reversal[i].Report("reverse-"+(1+8*i)+"-"+(8+8*i));
            var early=reversal[0];var late=reversal[5];
            Check(unseen.Count==64&&unseen.Mixed<unseen.Flat*.65&&stable.Mixed<stable.Flat*.65&&
                early.Mixed>early.Flat&&late.Mixed<late.Flat&&late.Mixed<early.Mixed*.6&&
                random.Share<random.Count*.35&&stable.Share>stable.Count*.95&&
                Math.Abs(random.Mixed-random.Flat)<random.Count*.02,
                "Sıra yeni orta bantta yararlı, bağ ters dönünce önce maliyetli, bağımsız sonda belirgin kazanç yok");
        }
    }
}
