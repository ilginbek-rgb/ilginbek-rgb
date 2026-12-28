using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Each row describes a sampling rate. Do not pool the means of
        // these rows, as a slow sampler can miss both intermediate cues.
        static double[,] LandingWidthScan(int side,bool independent,int seed){
            long learned;
            return MeasureLandingWidths(side,independent,seed,out learned);
        }
        static double[,] MeasureLandingWidths(int side,bool independent,int seed,out long learned){
            const int train=230,test=480;
            var r=new ClosingRig(side);var b=r.State;var travel=b.Mind.Travel;var maps=travel.Touchdowns;
            var rng=new Random(seed);
            var results=new double[LandingRates.Length,5];
            learned=0;long contacts=0,closures=0;
            for(int n=0;n<train+test;n++){
                // Train on two widths. All test widths lie between them.
                Func<double> width=()=>n<train?(rng.Next(2)==0?.002:.070):.002+rng.NextDouble()*.068;
                r.Edge(width());double shift=rng.NextDouble();
                int row=n%LandingRates.Length,hz=LandingRates[row];
                results[row,0]=hz;
                b.Attention.Soles.Clear();
                for(int i=0;i<=hz+1;i++){
                    double phase=(i+shift)/hz;if(phase<.74)continue;
                    double a=AviaryGeometry.Smooth(.865,.94,phase);
                    double z=AviaryGeometry.Smooth(.887,.962,phase);
                    // LandingTrace.Firm can settle a frame before z is
                    // exactly one. Switch maps before that same reading.
                    bool closing=z>=1-1e-8;
                    if(closing){
                        // Decouple the closing signal from the final width
                        // in the control. Never train on a scored example.
                        if(independent)r.Edge(width());
                        if(n>=train)travel.Touchdowns=new[]{new LandingTouch(),new LandingTouch()};
                    }
                    try{r.Read(a,z,hz);}
                    finally{travel.Touchdowns=maps;}
                    if(closing)break;
                }
                if(n<train){
                    learned=r.Pairs;contacts=r.Map.Contacts;closures=r.Map.Closures;
                    continue;
                }
                var early=r.Trace.RecentError(r.Now);var updated=r.Trace.RevisedError(r.Now);
                if(!early.HasValue)continue;
                results[row,1]++;
                if(updated.HasValue)results[row,2]++;
                results[row,3]+=early.Value;
                results[row,4]+=updated??early.Value;
            }
            if(learned!=r.Pairs||contacts!=r.Map.Contacts||closures!=r.Map.Closures||!travel.Valid())
                throw new Exception("Test örnekleri belleği değiştirdi");
            return results;
        }
    }
}
