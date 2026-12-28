using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // A cover is one trial. Only its completed return can change memory.
        static void OverlapReturn(ObjectContinuity m,int channel,double seconds,bool match){
            double prior=m.Predict(41);
            var pooled=m.TimingAtCover(41);
            var timing=m.RevealTimings.SingleOrDefault();
            var frozen=timing==null?new ColourPrediction{Channel=channel}:timing.ForColour(channel);
            m.Score(41,match,prior);
            m.LearnTiming(41,pooled,seconds,prior,match,frozen);
        }

        // Two colours alternating at two durations each. In the staggered
        // schedule, time alone is sufficient to explain every outcome.
        static ObjectContinuity OverlapHistory(bool shared,int rotation,bool invert){
            var m=new ObjectContinuity();
            for(int i=0;i<96;i++){
                int cell=(i+rotation)%4;
                bool b=(cell&1)!=0,late=cell>=2;
                double seconds=b&&!shared?(late?4.1:.9):(late?2.4:.4);
                OverlapReturn(m,b?3:1,seconds,b^invert);
            }
            if(!m.Valid())throw new Exception("Örtülme geçmişi geçersiz");
            return m;
        }

        // Read all forecasts from the same frozen history without teaching
        // the model any of the probes. Missing predictions stay missing.
        static double?[] OverlapScan(bool shared,int rotation,bool invert,int channel,double[] seconds){
            var m=OverlapHistory(shared,rotation,invert);
            var trace=m.RevealTimings.Single().ForColour(channel);
            return seconds.Select(s=>trace.Estimate(RevealPrediction.Clock(s))).ToArray();
        }
    }
}
