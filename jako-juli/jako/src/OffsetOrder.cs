using System;
using Step=Tunek.ReliefHistory.EvidenceStep;

namespace Tunek
{
    internal sealed partial class OpposedLoad
    {
        internal struct OrderForecast {
            internal double Candidate,Share,Combined,BaseError,CombinedError;
            internal bool Comparable;
        }

        // A state and a permutation of it have the same capacity. Can
        // their relative drive levels explain errors left by the forecast
        // for this cue? Close pairs lose contrast continuously at a tie.
        static double[] OrderOf(double[] drives){
            var rank=new double[N];
            for(int i=0;i<N;i++)for(int j=0;j<i;j++){
                double gap=(drives[i]-drives[j])*(drives[i]+drives[j]);
                double d=Math.Max(-1,Math.Min(1,gap/.04))/(N-1);
                rank[i]+=d;rank[j]-=d;
            }
            return rank;
        }

        sealed class OrderFit {
            readonly int width;
            readonly double[] mean,delta;
            readonly double[,] covariance,work;
            internal OrderFit(int size){
                width=size;
                mean=new double[width+1];delta=new double[width+1];
                covariance=new double[width,width+1];work=new double[width,width+1];
            }
            Weight support,scores;
            double mass,squares,cross,power,baseLoss,combinedLoss;

            internal OrderForecast? Forecast(double[] rank,double cap,double baseline){
                if(!support.Ready||mass<=1e-10||mass*mass<6*squares)return null;
                double trace=0;
                for(int i=0;i<width;i++){
                    trace+=covariance[i,i];
                    delta[i]=rank[i]-mean[i];
                }
                if(trace<=1e-12)return null;
                Array.Copy(covariance,work,work.Length);
                // Eliminate each column from the query and response.
                // Ridge keeps the zero-sum ranks from making a singular fit.
                double change=0,distance=0;
                for(int i=0;i<width;i++){
                    double pivot=work[i,i]+.02;
                    double k=delta[i]/pivot;
                    change+=k*work[i,width];
                    distance+=k*delta[i];
                    for(int j=i+1;j<width;j++){
                        double factor=work[i,j]/pivot;
                        delta[j]-=factor*delta[i];
                        for(int v=j;v<=width;v++)work[j,v]-=factor*work[i,v];
                    }
                }
                if(!(distance>=0&&distance<=25))return null;
                double candidate=Math.Min(cap,Math.Max(0,baseline+cap*change));
                // Score the extra term on the same past episodes as its
                // baseline. Reduce shrinkage as effective support grows.
                double share=scores.Ready&&power>0?
                    Life.Unit(cross/(power+width*baseLoss*scores.Squares/(scores.Sum*scores.Sum))):0;
                return new OrderForecast{Candidate=candidate,Share=share,Comparable=scores.Ready,
                    Combined=baseline+share*(candidate-baseline),
                    BaseError=scores.Ready?Math.Sqrt(baseLoss/scores.Sum):0,
                    CombinedError=scores.Ready?Math.Sqrt(combinedLoss/scores.Sum):0};
            }

            internal void Add(double[] rank,double cap,double actual,double baseline,OrderForecast? frozen,Step step){
                var order=frozen.GetValueOrDefault();
                var scored=frozen.HasValue?step:step.AgeOnly;
                scores.Add(scored);
                double extra=order.Candidate-baseline,error=actual-baseline,updated=actual-order.Combined;
                cross=scored.Retain*cross+scored.Added*error*extra;
                power=scored.Retain*power+scored.Added*extra*extra;
                baseLoss=scored.Retain*baseLoss+scored.Added*error*error;
                combinedLoss=scored.Retain*combinedLoss+scored.Added*updated*updated;

                // Learn the residual as a fraction of feasible change.
                // Capacity squared restores the original error units.
                support.Add(step);
                double size=cap*cap,weight=step.Added*size;
                mass=step.Retain*mass+weight;
                squares=step.Retain*step.Retain*squares+step.Squared*size*size;
                if(weight==0)return;
                double rate=weight/mass;
                for(int i=0;i<=width;i++){
                    delta[i]=(i<width?rank[i]:error/cap)-mean[i];
                    mean[i]+=rate*delta[i];
                }
                for(int i=0;i<width;i++)for(int j=i;j<=width;j++)
                    covariance[i,j]+=rate*((1-rate)*delta[i]*delta[j]-covariance[i,j]);
            }
        }

        // Keep the maximum squared length of both representations equal.
        // For six separated levels, the ranks are -1,-.6,-.2,.2,.6,1.
        // The two symmetric off-diagonal entries share one coordinate.
        const int Products=N*(N+1)/2;
        static readonly double RankNorm=Math.Sqrt(N*(N+1.0)/(3*(N-1)));
        static double[] Interactions(double[] ranks){
            var v=new double[Products];
            int k=0;
            for(int i=0;i<N;i++)for(int j=0;j<=i;j++)
                v[k++]=(i==j?1:Math.Sqrt(2))*ranks[i]*ranks[j]/RankNorm;
            return v;
        }

        // Up to two drafts exist at the start of an episode. Either
        // can be wrong even after the fit has accumulated good evidence.
        // On a shorter clock, learn their signed contributions to the
        // remaining error. Never adjust the drafts that supply the inputs.
        internal struct FeedbackForecast {
            internal double Prior,Gain,Interaction,Estimate,PriorError,AdjustedError;
            internal bool Comparable;
        }
        struct Feedback {
            Weight mass,scores;
            double aa,ab,bb,ay,by,yy,priorLoss,adjustedLoss;
            internal FeedbackForecast? Freeze(Prediction p,double cap){
                var order=p.Order.GetValueOrDefault();
                if(!order.Comparable||mass.Sum<1||mass.Sum*mass.Sum<2*mass.Squares)return null;
                var joint=p.Joint.GetValueOrDefault();
                double prior=joint.Comparable?joint.Combined:order.Combined;
                double u=order.Share,v=joint.Comparable?joint.Share:0;
                // Ridge towards the two established gains. Two columns,
                // divided by effective support. Scaling every error and
                // draft by the same factor leaves the gains unchanged.
                double ridge=2*(aa+bb+yy)*mass.Squares/(mass.Sum*mass.Sum);
                if(ridge>0){
                    double l=aa+ridge,x=ay+ridge*u;
                    if(joint.Comparable)v=(by+ridge*v-(ab/l)*x)/(bb+ridge-(ab/l)*ab);
                    u=(x-ab*v)/l;
                }
                double value=p.Revised+u*(order.Candidate-p.Revised)+v*(joint.Candidate-order.Combined);
                return new FeedbackForecast{Prior=prior,Gain=u,Interaction=v,Comparable=scores.Ready,
                    Estimate=Math.Max(0,Math.Min(cap,value)),
                    PriorError=scores.Ready?Math.Sqrt(priorLoss/scores.Sum):0,
                    AdjustedError=scores.Ready?Math.Sqrt(adjustedLoss/scores.Sum):0};
            }
            internal void Add(Prediction p,double actual,Step fast,Step slow){
                var a=p.Order.GetValueOrDefault();var b=p.Joint.GetValueOrDefault();
                if(!p.Order.HasValue)fast=fast.AgeOnly;
                // An absent interaction contributes no second feature.
                // When present, it builds on the issued linear forecast.
                double d=a.Candidate-p.Revised,e=p.Joint.HasValue?b.Candidate-a.Combined:0,y=actual-p.Revised;
                mass.Add(fast);
                aa=fast.Retain*aa+fast.Added*d*d;
                ab=fast.Retain*ab+fast.Added*d*e;
                bb=fast.Retain*bb+fast.Added*e*e;
                ay=fast.Retain*ay+fast.Added*d*y;
                by=fast.Retain*by+fast.Added*e*y;
                yy=fast.Retain*yy+fast.Added*y*y;
                // The two errors on display cover exactly the same
                // completed episodes, with the original history clock.
                if(!p.Feedback.HasValue)slow=slow.AgeOnly;
                var f=p.Feedback.GetValueOrDefault();
                scores.Add(slow);
                priorLoss=slow.Retain*priorLoss+slow.Added*(actual-f.Prior)*(actual-f.Prior);
                adjustedLoss=slow.Retain*adjustedLoss+slow.Added*(actual-f.Estimate)*(actual-f.Estimate);
            }
        }

        sealed class OrderMemory {
            internal Feedback Recent;
            internal readonly OrderFit Linear=new OrderFit(N),Joint=new OrderFit(Products);
        }
        readonly OrderMemory[] orders=new OrderMemory[SensoryCircuit.Channels];
        double[] openingOrder,openingProducts;
        Prediction? IncludeOrder(int cue,double[] drives,Prediction? earlier){
            openingOrder=openingProducts=null;
            if(!earlier.HasValue||!earlier.Value.Comparable)return earlier;
            var p=earlier.Value;
            openingOrder=OrderOf(drives);
            openingProducts=Interactions(openingOrder);
            if(orders[cue]==null)orders[cue]=new OrderMemory();
            var m=orders[cue];
            p.Order=m.Linear.Forecast(openingOrder,limit,p.Revised);
            // An unsupported rank pattern cannot be rescued by products.
            // Opposite rankings would otherwise look identical.
            if(p.Order.HasValue)p.Joint=m.Joint.Forecast(openingProducts,limit,p.Order.Value.Combined);
            p.Feedback=m.Recent.Freeze(p,limit);
            return p;
        }

        void LearnOrder(int i,int cue,double amount,Prediction p,Step step,Step recent){
            var m=orders[i];
            if(m==null)return;
            bool update=i==cue&&openingOrder!=null;
            var evidence=update?step:step.AgeOnly;
            m.Recent.Add(p,amount,update?recent:recent.AgeOnly,evidence);
            // Learn both on the same clock. Until the linear correction
            // is supported it contributes zero to the frozen baseline.
            double baseline=p.Order.HasValue?p.Order.Value.Combined:p.Revised;
            m.Linear.Add(openingOrder,limit,amount,p.Revised,update?p.Order:null,evidence);
            m.Joint.Add(openingProducts,limit,amount,baseline,update?p.Joint:null,evidence);
        }
    }
}
