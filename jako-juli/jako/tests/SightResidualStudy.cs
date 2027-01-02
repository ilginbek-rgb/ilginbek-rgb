using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        enum ResidualPattern { Same, Opposite, ByPause, ByState, Missing, Random, Timing }

        // Two previously unused ranges are now interleaved at random.
        // The closest new pause (88 s) is more than two log-grid steps
        // from the longest original one (52 s). The pooled control
        // also sees errors at the old pauses. No reset at the switch.
        static void ResidualReplay(ResidualPattern pattern){
            const int runs=32,half=160;
            double prior=0,local=0,global=0,one=0,error=0;
            int better=0,eligible=0,against=0,with=0,used=0;
            for(int j=0;j<runs;j++){
                var rng=new Random(582975+j);
                var word=new bool[2*half];var hit=new bool[2*half];var gaps=new int[2*half];
                bool previous=rng.Next(2)==0;
                for(int i=0;i<word.Length;i++){
                    bool x=rng.Next(2)==0,longer=rng.Next(2)==0;
                    int first=(12+rng.Next(-1,2))*(1<<rng.Next(3));
                    int next=(96+rng.Next(-8,9))*(longer?2:1);
                    word[i]=x;gaps[i]=i<half?first:next;
                    double p=x==previous?.8:.2;
                    if(i>=half){
                        if(pattern==ResidualPattern.Opposite||pattern==ResidualPattern.ByPause&&longer||
                            pattern==ResidualPattern.ByState&&previous)p=1-p;
                        if(pattern==ResidualPattern.Missing)p=.5;
                        if(pattern==ResidualPattern.Timing)p=longer==previous?.8:.2;
                    }
                    if(pattern==ResidualPattern.Random)p=.5;
                    hit[i]=previous=rng.NextDouble()<p;
                }
                var past=new List<IntervalLog>();
                double delta=0;
                Action<int,SightContinuity.Trial> remember=(i,t)=>past.Add(new IntervalLog{
                    Gap=Math.Log(gaps[i]),Forecast=t,Previous=t.Previous.Value,Hit=hit[i]});
                IntervalSequence(word,null,hit,gaps,(i,t)=>{
                    double gap=Math.Log(gaps[i]);
                    double? check=BatchResidual(past,t,gap,true,true);
                    if(check.HasValue!=t.LocalError.HasValue)throw new Exception("Different local comparison");
                    error=Math.Max(error,Math.Abs(check.GetValueOrDefault()-t.LocalError.GetValueOrDefault()));
                    double pooled=BatchResidual(past,t,gap,false,true).GetValueOrDefault();
                    double separate=BatchResidual(past,t,gap,true,false).GetValueOrDefault();
                    double a=PairedSight.Loss(t.Revised,hit[i]),b=PairedSight.Loss(t.Calibrated,hit[i]);
                    prior+=a;local+=b;delta+=a-b;used++;
                    global+=PairedSight.Loss(Life.Unit(t.Revised+pooled),hit[i]);
                    one+=PairedSight.Loss(Life.Unit(t.Revised+separate),hit[i]);
                    if(t.LocalError.HasValue){
                        eligible++;
                        if(t.LocalError.Value*t.DistantWord.Value<0)against++;
                        if(t.LocalError.Value*t.DistantWord.Value>0)with++;
                    }
                    remember(i,t);
                },remember);
                if(delta>0)better++;
            }
            Console.WriteLine("    Interleaved {0} baseline {1:F7} global {2:F7} separate {3:F7} local {4:F7} wins {5} support {6} along {7} against {8} n {9} diff {10:E5}",
                pattern,prior/used,global/used,one/used,local/used,better,eligible,with,against,used,error);
            if(used!=runs*half||eligible<used/2||error>=1e-8||against==0||with==0)
                throw new Exception("Incorrect interleaved comparison");
            if(pattern==ResidualPattern.Same||pattern==ResidualPattern.Opposite||pattern==ResidualPattern.ByPause)
                Check(local<prior&&local<one&&better>=.8*runs,
                    pattern+" · Yeni süreler iç içe geçtiğinde önceki görülme durumlarına ortak ağırlıkla geçmiş hatalardan öğrenilebiliyor");
            else Check(Math.Abs(local-prior)<.002*used,
                pattern+" · İlişki yoksa veya tek bir yönde geçerliyse ek düzeltmenin hata maliyeti sınırlı kalıyor");
        }
        static void SightResidualStudy(){
            foreach(ResidualPattern p in Enum.GetValues(typeof(ResidualPattern)))ResidualReplay(p);
        }
    }
}
