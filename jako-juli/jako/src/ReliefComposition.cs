using System;

namespace Tunek
{
    internal sealed partial class ReliefHistory
    {
        internal struct MixForecast {
            internal double Baseline,Candidate,Regression,Share,Combined;
            internal bool Comparable;
            internal double BaseError,CombinedError;
            internal double Recent,RecentShare,Revised,RevisedError;
        }

        // A per-cue comparison in this session only. A high total load
        // does not say which of the six drives contributed most of it.
        // Remove the part of their distribution explained by the total
        // and previous relief before fitting the remaining differences.
        sealed class Composition {
            const int First=5,Result=First+6,N=Result+1;
            readonly double[] mean=new double[N],delta=new double[N];
            readonly double[,] moments=new double[N,N],work=new double[N,N];
            const double ScoreKeep=.85,Prior=.125;
            double evidence=Prior,smallerLoss;
            readonly RecentFit recent=new RecentFit();
            double recentCross,recentPower,revisedLoss;
            double mass,squares,cross,power,baseLoss,combinedLoss;

            internal static double[] Capture(double[] drives,double load,double previous){
                // The tail holds the six residuals from the opening
                // observation. It is discarded with the pending episode.
                var row=new double[N+6];
                row[0]=load;row[1]=previous;
                row[2]=load*load;row[3]=previous*previous;row[4]=load*previous;
                for(int i=0;i<6;i++)row[First+i]=drives[i]*drives[i]-load/6;
                return row;
            }
            // Eliminate a single predictor from every remaining column
            // and the new point. Only the upper triangle is maintained.
            void Remove(int i,double pivot){
                for(int j=i+1;j<=Result;j++){
                    double ratio=work[i,j]/pivot;
                    if(j<Result)delta[j]-=ratio*delta[i];
                    for(int k=j;k<=Result;k++)work[j,k]-=ratio*work[i,k];
                }
            }
            internal MixForecast? Predict(double[] row,double baseline){
                Array.Copy(moments,work,work.Length);
                for(int i=0;i<Result;i++)delta[i]=row[i]-mean[i];
                for(int i=0;i<First;i++){
                    if(work[i,i]>1e-14)Remove(i,work[i,i]);
                    else if(Math.Abs(delta[i])>1e-6)return null;
                }
                // A fixed split, even one that varies quadratically with
                // the starting conditions, cannot establish a contribution.
                double variation=0;
                for(int i=First;i<Result;i++)variation+=work[i,i];
                if(variation<=1e-12)return null;
                // Save the residuals before eliminating any of the drives.
                // Neither the fit nor the comparison sees the outcome yet.
                Array.Copy(delta,First,row,N,6);
                double correction=recent.Read(row,N);
                double change=0,distance=0;
                for(int i=First;i<Result;i++){
                    double pivot=work[i,i]+Ridge;
                    double coefficient=delta[i]/pivot;
                    change+=coefficient*work[i,Result];
                    distance+=coefficient*delta[i];
                    Remove(i,pivot);
                }
                if(!(distance>=0&&distance<=25))return null;

                // Both estimates have the same physical bounds. The six
                // final squared drives can sum to anything from 0 to 6.
                double low=Math.Tanh(row[0]-6),high=Math.Tanh(row[0]);
                double start=Math.Max(low,Math.Min(high,baseline));
                double next=Math.Max(low,Math.Min(high,start+change));
                bool ready=mass>=1&&squares>0&&mass*mass>=6*squares;
                // Minimise past paired squared error with a linear cost
                // for a positive share. The cost scales with baseline
                // error and falls with the effective number of pairs.
                bool supported=ready&&power>1e-16*mass;
                double regression=supported?
                    Life.Unit((cross-2*baseLoss*squares/(mass*mass))/power):0;
                // Use the midpoint of the fitted fraction and full
                // correction, scaled by support above the starting level.
                double support=Life.Unit((evidence-Prior)/(1-Prior));
                double share=supported?support*(1+regression)*.5:0;
                double combined=start+share*(next-start);
                double fast=Math.Max(low,Math.Min(high,start+correction));
                // Shrink the extra weight using only previously scored
                // pairs. The factor three limits false shifts under noise.
                double penalty=ready?3*combinedLoss*squares/(mass*mass):0;
                double blend=ready&&recentPower>1e-16*mass?
                    Life.Unit((recentCross-penalty)/recentPower):0;
                return new MixForecast{Baseline=start,Candidate=next,Regression=regression,Share=share,
                    Combined=combined,Comparable=ready,Recent=fast,RecentShare=blend,
                    Revised=combined+blend*(fast-combined),RevisedError=ready?Math.Sqrt(revisedLoss/mass):0,
                    BaseError=ready?Math.Sqrt(baseLoss/mass):0,
                    CombinedError=ready?Math.Sqrt(combinedLoss/mass):0};
            }
            internal void Add(double[] row,double value,double rate,double weight,MixForecast? before){
                // First score the frozen estimates. Unsupported cases age
                // the paired scores without inventing a comparison.
                bool history=mass>0;
                double scale=history?smallerLoss/mass:0;
                var step=new EvidenceStep(ScoreKeep,weight);
                double retention=step.Retain;
                smallerLoss*=retention;
                mass*=retention;squares*=retention*retention;
                cross*=retention;power*=retention;
                baseLoss*=retention;combinedLoss*=retention;
                recentCross*=retention;recentPower*=retention;revisedLoss*=retention;
                if(before.HasValue){
                    var p=before.Value;
                    double x=p.Candidate-p.Baseline,y=value-p.Baseline,e=value-p.Combined;
                    double miss=value-p.Candidate;
                    double a=y*y,b=miss*miss;
                    // Score both alternatives against the same outcome.
                    // Keep the scale from earlier pairs, with a conservative
                    // first pair and bounded log odds per observation.
                    double reference=history?scale:Math.Max(a,b);
                    double score=Math.Max(-4,Math.Min(4,.5*(a-b)/(reference+1e-16)));
                    evidence/=evidence+(1-evidence)*Math.Exp(-weight*score);
                    smallerLoss+=step.Added*Math.Min(a,b);
                    mass+=step.Added;squares+=step.Squared;
                    cross+=step.Added*x*y;power+=step.Added*x*x;
                    baseLoss+=step.Added*y*y;combinedLoss+=step.Added*e*e;

                    // Score both estimates before adapting any coefficient.
                    double gap=p.Recent-p.Combined,err=value-p.Revised;
                    recentCross+=step.Added*gap*e;
                    recentPower+=step.Added*gap*gap;
                    revisedLoss+=step.Added*err*err;
                    recent.Update(row,N,y,weight);
                }else recent.Update(null,0,0,weight);
                // Retain a path back after a reversal or a long gap in
                // comparable observations. The underlying fit is separate.
                evidence+=(1-Math.Pow(.98,weight))*(Prior-evidence);
                row[Result]=value;
                for(int i=0;i<N;i++){
                    double d=row[i]-mean[i];
                    for(int j=i;j<N;j++)
                        moments[i,j]+=rate*((1-rate)*d*(row[j]-mean[j])-moments[i,j]);
                    mean[i]+=rate*d;
                }
            }
        }
    }
}
