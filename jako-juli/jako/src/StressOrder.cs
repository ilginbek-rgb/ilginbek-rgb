using System;
using System.Collections.Generic;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        // This is the stronger of two internal auditory pathways at tick
        // two, never a word, speaker, waveform or selected action.
        struct PreviousAlert {
            internal bool Valid,Word;
            internal int Cue,Band;
            internal double At,Confirmed,Weight,Peak;
        }
        PreviousAlert priorAlert;

        // Separate histories for the current channel, stronger input
        // and peak band. Both peaks must fall in the same band. Compare
        // a repeat with a switch only within the SAME elapsed interval.
        sealed partial class AlertOrder {
            // Weighted centred products of the previous and current
            // strengths, repeat indicator and earlier forecast error.
            // These are updated only after the fifth reading is confirmed.
            const int Repeat=5,Error=6,N=7;
            sealed partial class Fit {
                double yes,no,yy,nn;
                readonly double[] mean=new double[N];
                readonly double[,] sums=new double[N,N];
                internal double Mass {get{return yes+no;}}
                internal void Add(double[] row,bool same,double w,double keep){
                    double old=keep*Mass,q=w==0?0:w/(old+w),k=old*q;
                    for(int i=0;i<N;i++){
                        double d=row[i]-mean[i];
                        for(int j=i;j<N;j++)
                            sums[i,j]=keep*sums[i,j]+k*d*(row[j]-mean[j]);
                        mean[i]+=q*d;
                    }
                    yes=keep*yes+(same?w:0);no=keep*no+(same?0:w);
                    yy=keep*keep*yy+(same?w*w:0);nn=keep*keep*nn+(same?0:w*w);
                }
                // Remove both strengths, their squares and interaction
                // from order and forecast error. Do not extrapolate in
                // directions that the recorded strengths do not span.
                bool Project(double[] row,double[] delta,double[,] work){
                    Array.Copy(sums,work,sums.Length);
                    for(int i=0;i<N;i++)delta[i]=row[i]-mean[i];
                    for(int i=0;i<Repeat;i++){
                        double floor=1e-18*Mass+1e-10*sums[i,i];
                        if(work[i,i]<=floor){
                            if(delta[i]*delta[i]*Mass>64*floor)return false;
                            continue;
                        }
                        for(int j=i+1;j<N;j++){
                            double slope=work[i,j]/work[i,i];
                            delta[j]-=slope*delta[i];
                            for(int k=j;k<N;k++)work[j,k]-=slope*work[i,k];
                        }
                    }
                    return work[Repeat,Repeat]>1e-10*Mass&&Math.Abs(delta[Repeat])<=1+1e-10;
                }
                internal double? Correction(double[] row,double age,double[] delta,double[,] work){
                    if(!Ready(yes*age,yy*age*age)||!Ready(no*age,nn*age*age))return null;
                    if(!Project(row,delta,work))return null;
                    return delta[Repeat]*age*work[Repeat,Error]/(1+age*work[Repeat,Repeat]);
                }
            }

            sealed class Interval {
                internal long At;
                internal GapResidual Residual,Repeats,Switches;
                internal readonly Fit Long=new Fit(),Short=new Fit();
            }
            readonly Dictionary<double,Interval> times=new Dictionary<double,Interval>();
            readonly double[] row=new double[N],delta=new double[N];
            readonly double[,] work=new double[N,N];
            readonly double retention;
            long confirmed;
            TrendScores scores;
            internal TransferHistory History;
            internal AlertOrder(double keep){retention=keep;}
            void Input(double x,double y,bool same,double error){
                double origin=.65+PeakIndex(y)*.05;
                x=20*(x-origin);y=20*(y-origin);
                row[0]=x;row[1]=y;row[2]=x*x;row[3]=y*y;row[4]=x*y;
                row[Repeat]=same?1:0;row[Error]=error;
            }
            internal TrendForecast? Predict(double gap,double x,double y,bool same,double start){
                Interval t;
                if(!times.TryGetValue(gap,out t))return null;
                Input(x,y,same,0);
                long elapsed=confirmed-t.At;
                var slow=t.Long.Correction(row,Math.Pow(retention,elapsed),delta,work);
                if(!slow.HasValue)return null;
                var fast=t.Short.Correction(row,Math.Pow(Keep,elapsed),delta,work);
                // Both clocks compete with the same earlier forecast.
                // When recent support is missing they agree by design.
                var result=new TrendForecast{Level=start,
                    Common=BoundChange(start+slow.Value),
                    Local=BoundChange(start+(fast??slow.Value))};
                scores.Apply(ref result);
                return result;
            }

            internal void Add(double gap,double x,double y,bool same,double w,DetailForecast frozen,double observed){
                Interval t;
                if(!times.TryGetValue(gap,out t))times[gap]=t=new Interval();
                Input(x,y,same,observed-frozen.Blend.Value.Adaptive);
                long elapsed=++confirmed-t.At;
                t.Long.Add(row,same,w,Math.Pow(retention,elapsed));
                double decay=Math.Pow(Keep,elapsed);
                t.Short.Add(row,same,w,decay);
                RecordGap(t,decay,same,frozen,observed,w);
                t.At=confirmed;
                scores.Add(frozen.Order,observed,w);
                transferScores.Add(frozen.Borrowed,observed,w);
                History.Add(frozen.Borrowed,frozen.Revision,same,observed,w);
                if(confirmed%256==0){
                    var stale=new List<double>();
                    foreach(var pair in times){
                        var item=pair.Value;
                        long age=confirmed-item.At;
                        if(item.Long.Mass*Math.Pow(retention,age)<1e-12&&item.Short.Mass*Math.Pow(Keep,age)<1e-12)
                            stale.Add(pair.Key);
                    }
                    foreach(double key in stale)times.Remove(key);
                }
            }
        }

        readonly AlertOrder[,] orders=new AlertOrder[SensoryCircuit.Channels,14];

        // Gap between the two second readings, in whole body ticks.
        // Confirmation can lag the fifth reading. It never sets the gap.
        bool PairIndex(double second,out int index,out double gap,out bool same){
            int band=PeakIndex(signalPeak);
            index=2*band+(signedRise<0?1:0);
            gap=second-priorAlert.At;same=priorAlert.Word==(signedRise<0);
            return priorAlert.Valid&&priorAlert.Cue==cue&&priorAlert.Band==band&&
                gap>0&&SensoryTrace.Finite(gap);
        }
        void PredictOrder(double start,ref DetailForecast result){
            int index;double gap;bool same;
            if(!PairIndex(tick,out index,out gap,out same))return;
            var fit=orders[cue,index];
            if(fit==null)return;
            result.Order=fit.Predict(gap,priorAlert.Peak,signalPeak,same,start);
            if(!result.Order.HasValue)result.Borrowed=fit.Transfer(gap,priorAlert.Peak,signalPeak,same,start);
            result.Revision=fit.History.Predict(result.Borrowed);
            result.Calibrated=scales[cue,index].Predict(start,result.Revision,scales[cue,index^1]);
            result.Spacing=fit.AtGap(gap,result.WithoutSpacing);
            fit.BetweenGaps(gap,same,ref result);
        }
        void ConfirmOrder(DetailForecast frozen,double observed){
            if(!frozen.Blend.HasValue||!frozen.Blend.Value.Comparable)return;
            int index;double gap;bool same;
            if(!PairIndex(tick-3,out index,out gap,out same))return;
            if(orders[cue,index]==null)orders[cue,index]=new AlertOrder(detailKeep);
            double paired=weight*priorAlert.Weight;
            scales[cue,index].Add(frozen.Blend.Value.Adaptive,frozen.Revision,frozen.Calibrated,observed,paired);
            scales[cue,index^1].Age();
            orders[cue,index].Add(gap,priorAlert.Peak,signalPeak,same,paired,frozen,observed);
        }
    }
}
