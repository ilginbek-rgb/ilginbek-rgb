using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class TransferRow {
            internal bool Same;
            internal double Weight,Observed,Departure;
            internal StressCourse.TrendForecast? Prior;
            internal StressCourse.TransferForecast? Revision;
        }

        // Recreate both clocks from individual observations in reverse.
        // Centre the inputs in two passes and fit the mixture against
        // earlier frozen errors. The query has not been appended yet.
        static double RevisionBatch(List<TransferRow> log,TransferRow current){
            var weights=new double[log.Count];
            double clock=1,score=1,yes=0,no=0,sq=0,sx=0,sy=0;
            double n=0,squares=0,old=0,revised=0,numerator=0,denominator=0;
            for(int i=log.Count-1;i>=0;i--){
                var r=log[i];
                bool eligible=r.Prior.GetValueOrDefault().Comparable;
                if(eligible){
                    double w=weights[i]=r.Weight*clock;
                    if(r.Same)yes+=w;else no+=w;
                    sq+=w*w;sx+=w*r.Departure;sy+=w*(r.Observed-r.Prior.Value.Level);
                }
                if(r.Revision.HasValue){
                    double w=r.Weight*score;
                    var f=r.Revision.Value;
                    double error=r.Observed-r.Prior.Value.Combined;
                    double step=f.Recent-r.Prior.Value.Combined;
                    n+=w;squares+=w*w;old+=w*error*error;
                    revised+=w*Math.Pow(r.Observed-f.Estimate,2);
                    numerator+=w*error*step;denominator+=w*step*step;
                }
                clock*=eligible?.8:.97;score*=.97;
            }
            double total=yes+no;
            bool available=current.Prior.GetValueOrDefault().Comparable&&total>=1&&
                total*total>=6*sq&&Math.Min(yes,no)>=sq/(2*total);
            double xx=0,xy=0;
            if(available){
                for(int i=0;i<log.Count;i++)if(weights[i]>0){
                    var r=log[i];
                    double z=r.Departure-sx/total;
                    xx+=weights[i]*z*z;
                    xy+=weights[i]*z*(r.Observed-r.Prior.Value.Level-sy/total);
                }
            }
            available&=xx>1e-10*total;
            if(current.Revision.HasValue!=available)throw new Exception("Wrong recent order support");
            if(!available)return 0;
            var p=current.Revision.Value;var b=current.Prior.Value;
            bool ready=n>=1&&n*n>=6*squares;
            if(p.Comparable!=ready)throw new Exception("Wrong paired error coverage");
            double gain=xy/(xx+.25);
            double local=Math.Max(-1,Math.Min(1,b.Level+gain*(current.Departure-sx/total)));
            double share=ready?Math.Min(1,Math.Max(0,numerator/(denominator+6*old/n+1e-20))):0;
            double result=(1-share)*b.Combined+share*local;
            double worst=Math.Max(Math.Abs(p.Gain-gain),Math.Abs(p.Recent-local));
            worst=Math.Max(worst,Math.Max(Math.Abs(p.Share-share),Math.Abs(p.Estimate-result)));
            worst=Math.Max(worst,Math.Abs(p.PriorError-(ready?Math.Sqrt(old/n):0)));
            return Math.Max(worst,Math.Abs(p.EstimateError-(ready?Math.Sqrt(revised/n):0)));
        }

        static void TransferRevisionContinuity(){
            var m=new StressCourse();int t=0,confirmed=0,cancelled=0;
            var rng=new Random(746551);
            // After a cancellation the next cue has no predecessor.
            // Querying the panel or repeating a sample never confirms it.
            for(int i=0;i<850;i++){
                t+=rng.Next(8,33);
                bool word=rng.Next(2)==0;
                double x=.33+.08*rng.NextDouble(),peak=.82+.001*rng.Next(4);
                double second=SignalStep(x,peak);
                double rise=.003*(peak-.65)*(1-x)*(word?-1:1);
                m.Open(SoundCue,t+.1,.9);
                m.Sample(t+1,x);m.Sample(t+2,second,rise,peak);
                var frozen=m.PendingPeak.GetValueOrDefault().Detail.GetValueOrDefault();
                for(int j=0;j<4;j++)m.Sample(t+2,second,rise,peak);
                m.Sample(t+3,.31);m.Sample(t+4,.3);m.Sample(t+5,word?.3004:.2999);
                if(!frozen.Equals(m.PendingPeak.GetValueOrDefault().Detail.GetValueOrDefault()))
                    throw new Exception("Unconfirmed outcome revised a forecast");
                if(i%11==0){
                    if(frozen.Revision.HasValue)cancelled++;
                    m.Cancel();continue;
                }
                m.Close(SoundCue,t+5.25);
                if(i%11==1&&frozen.Revision.HasValue)throw new Exception("Crossed a cancellation");
                if(!frozen.Revision.GetValueOrDefault().Comparable)continue;
                var text=CareReading.CourseReport(m,t+5.25);
                if(!text.Contains("Yakın geçmişin payı")||text!=CareReading.CourseReport(m,t+5.25)||
                    !frozen.Equals(m.Trend.Value.Peak.Value.Detail.Value))
                    throw new Exception("Panel changed a frozen comparison");
                confirmed++;
            }
            Console.WriteLine("    Revision continuity confirmed {0} cancelled {1}",confirmed,cancelled);
            Check(confirmed>0&&cancelled>0,
                "Süreler arası tahmin ikinci ölçümde sabitleniyor. Kesinti, tekrar ve panel okumaları yeni bir sonuç üretmiyor");
        }
    }
}
