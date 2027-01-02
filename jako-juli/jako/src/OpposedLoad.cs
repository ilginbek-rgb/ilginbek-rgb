using System;
using Step=Tunek.ReliefHistory.EvidenceStep;

namespace Tunek
{
    // Each squared drive can end above, below or at its initial level.
    // Only the endpoints are known. The path between them is unknown.
    internal sealed partial class OpposedLoad
    {
        const int N=6;
        const double Keep=.97;
        internal struct Shift {
            internal double Down,Up;
            internal int? Falling,Rising;
            internal double Offset {get{return Math.Min(Down,Up);}}
        }
        // Name a leading component only if it is distinct at panel
        // precision. Labels never enter a fit or break ties by index.
        static void Leading(int i,double value,ref int largest,ref int? index){
            int size=(int)Math.Round(value*1000);
            if(size>largest){largest=size;index=i;}
            else if(size==largest)index=null;
        }
        internal static Shift? Measure(double[] start,double[] end){
            if(start==null||end==null||start.Length<N||end.Length<N)return null;
            var s=new Shift();int down=0,up=0;
            for(int i=0;i<N;i++){
                double x=start[i],y=end[i];
                if(!(x>=0&&x<=1&&y>=0&&y<=1))return null;
                double change=(x-y)*(x+y);
                if(change>0){
                    s.Down+=change;Leading(i,change,ref down,ref s.Falling);
                }else if(change<0){
                    s.Up-=change;Leading(i,-change,ref up,ref s.Rising);
                }
            }
            return s;
        }

        // For k falling drives, choosing the k largest initial loads
        // maximizes BOTH their room to fall and the others' room to rise.
        // Each split can attain the smaller of those two capacities.
        internal static double Capacity(double[] drives){
            var levels=new double[N];
            for(int i=0;i<N;i++)levels[i]=drives[i]*drives[i];
            Array.Sort(levels);
            double best=0;
            for(int split=1;split<N;split++){
                double up=0,down=0;
                for(int i=0;i<split;i++)up+=1-levels[i];
                for(int i=split;i<N;i++)down+=levels[i];
                best=Math.Max(best,Math.Min(up,down));
            }
            return best;
        }

        internal struct Prediction {
            internal double Mean,CueMean,Body,Cue,Scale,Baseline,Specific,Adaptive,Share,BodyError,AdaptiveError;
            internal double Recent,RecentWeight,Revised,RevisedError;
            internal OrderForecast? Order;
            internal bool Comparable;
        }
        internal struct Reading {
            internal double At,Limit;
            internal Shift Change;
            internal Prediction? Before;
        }
        struct Weight {
            internal double Sum,Squares;
            internal bool Ready {get{return Sum>=1&&Sum*Sum>=6*Squares;}}
            internal void Add(Step step){
                Sum=step.Retain*Sum+step.Added;
                Squares=step.Retain*step.Retain*Squares+step.Squared;
            }
        }
        struct Fit {
            Weight mass;
            double sum,xy,xx,xxSquares;
            internal void Add(double cap,double amount,Step step){
                mass.Add(step);
                sum=step.Retain*sum+step.Added*amount;
                double x=cap*cap;
                xx=step.Retain*xx+step.Added*x;
                // Integrate squared weights over the same evidence
                // interval. Squaring the integral rewards subdivision.
                xxSquares=step.Retain*step.Retain*xxSquares+step.Squared*x*x;
                xy=step.Retain*xy+step.Added*cap*amount;
            }
            // A few very large capacities must not stand in for a
            // well-supported proportional fit.
            internal bool Ready {get{return mass.Ready&&xx>1e-10&&xx*xx>=6*xxSquares;}}
            internal double Mean(double cap){return Math.Min(cap,sum/mass.Sum);}
            internal double Proportional(double cap){return cap*Life.Unit(xy/xx);}
            // A short history cannot qualify a cue by itself. Give it
            // one observation of the established forecast at today's
            // capacity. A rarely revisited cue falls back to that value.
            internal double Recent(double cap,double scale,double prior){
                double constant=Math.Min(cap,(sum+prior)/(mass.Sum+1));
                double scaled=cap*Life.Unit((xy+cap*prior)/(xx+cap*cap));
                return constant+scale*(scaled-constant);
            }
        }
        // A constant amount and a constant fraction are different
        // hypotheses. Learn a common scale from past errors before
        // comparing a cue with the pooled forecast on that same scale.
        struct Fraction {
            Weight scores;
            double cross,power;
            internal bool Ready {get{return scores.Ready;}}
            internal double Mass {get{return scores.Sum;}}
            internal double Value {get{return Ready?Life.Unit(cross/(power+.0001*scores.Sum)):0;}}
            internal void Add(double d,double y,Step step){
                scores.Add(step);
                cross=step.Retain*cross+step.Added*d*y;
                power=step.Retain*power+step.Added*d*d;
            }
        }
        struct Calibration {
            Fraction fraction;
            double recentBody,recentSpecific;
            Fit quick;
            double recentAdaptive,recentQuick,recentMass,secondGap;
            double baseLoss,learnedLoss,revisedLoss;
            internal Prediction? Freeze(double cap,Fit pool,Fit local,double scale){
                if(!pool.Ready||!local.Ready)return null;
                double b=pool.Proportional(cap),c=local.Proportional(cap);
                double mean=pool.Mean(cap),own=local.Mean(cap);
                double baseline=mean+scale*(b-mean),specific=own+scale*(c-own);
                double share=fraction.Value;
                // Paired errors from already issued forecasts only. A
                // short loss history can reduce the long fit, never raise it.
                if(recentSpecific>recentBody)share*=recentBody/recentSpecific;
                double established=baseline+share*(specific-baseline);
                double fast=quick.Recent(cap,scale,established);
                // Reward the fraction of recent squared error saved on
                // earlier pairs. Temper it by mean gain / RMS gain, which
                // falls when a few large differences dominate the history.
                double mix=0,gap=recentAdaptive-recentQuick;
                double norm=Math.Sqrt(recentMass*secondGap);
                if(fraction.Ready&&gap>0&&norm>0)
                    mix=(gap/recentAdaptive)*Life.Unit(gap/norm);
                return new Prediction{Mean=mean,CueMean=own,Scale=scale,Baseline=baseline,Specific=specific,
                    Body=b,Cue=c,Share=share,Adaptive=established,Comparable=fraction.Ready,
                    Recent=fast,RecentWeight=mix,Revised=established+mix*(fast-established),
                    RevisedError=fraction.Ready?Math.Sqrt(revisedLoss/fraction.Mass):0,
                    BodyError=fraction.Ready?Math.Sqrt(baseLoss/fraction.Mass):0,
                    AdaptiveError=fraction.Ready?Math.Sqrt(learnedLoss/fraction.Mass):0};
            }
            internal void Add(Prediction? forecast,double cap,double amount,Step step,Step fast){
                quick.Add(cap,amount,fast);
                var p=forecast.GetValueOrDefault();
                if(!forecast.HasValue){step=step.AgeOnly;fast=fast.AgeOnly;}
                double d=p.Specific-p.Baseline,y=amount-p.Baseline,e=amount-p.Adaptive;
                fraction.Add(d,y,step);
                recentBody=fast.Retain*recentBody+fast.Added*y*y;
                recentSpecific=fast.Retain*recentSpecific+fast.Added*(y-d)*(y-d);
                double q=amount-p.Recent,r=amount-p.Revised;
                double gap=e*e-q*q;
                recentMass=fast.Retain*recentMass+fast.Added;
                secondGap=fast.Retain*secondGap+fast.Added*gap*gap;
                recentAdaptive=fast.Retain*recentAdaptive+fast.Added*e*e;
                recentQuick=fast.Retain*recentQuick+fast.Added*q*q;
                revisedLoss=step.Retain*revisedLoss+step.Added*r*r;
                baseLoss=step.Retain*baseLoss+step.Added*y*y;
                learnedLoss=step.Retain*learnedLoss+step.Added*e*e;
            }
        }
        readonly Fit[] fits=new Fit[SensoryCircuit.Channels];
        readonly Calibration[] gains=new Calibration[SensoryCircuit.Channels];
        Fit pooled;
        Fraction scale;
        double limit;
        internal Prediction? Pending {get;private set;}
        internal Reading? Latest {get;private set;}
        internal void Interrupt(){limit=0;Latest=null;Pending=null;openingOrder=null;}
        internal void Clear(){
            Interrupt();pooled=default(Fit);scale=default(Fraction);
            Array.Clear(orders,0,orders.Length);
            Array.Clear(fits,0,fits.Length);Array.Clear(gains,0,gains.Length);
        }
        // ReliefHistory owns cue eligibility, valid starts and the clock.
        internal void Open(int cue,double[] drives){
            limit=Capacity(drives);
            var prior=limit>1e-10?gains[cue].Freeze(limit,pooled,fits[cue],scale.Value):null;
            Pending=IncludeOrder(cue,drives,prior);
        }
        internal void Observe(int cue,double now,double relief,double credit,Shift? change){
            var s=change.GetValueOrDefault();
            if(!change.HasValue||!(s.Up>=0&&s.Down>=0&&s.Offset<=limit+1e-10&&
                Math.Abs(s.Down-s.Up-relief)<=1e-10)){Interrupt();return;}
            Latest=new Reading{At=now,Limit=limit,Change=s,Before=Pending};
            // Every informative episode advances the same decay clock
            // for the pooled and cue fits. No extra updates per frame.
            if(limit>1e-10){
                var p=Pending.GetValueOrDefault();
                var step=new Step(Keep,credit);
                scale.Add(p.Body-p.Mean,s.Offset-p.Mean,Pending.HasValue?step:step.AgeOnly);
                pooled.Add(limit,s.Offset,step);
                var fast=new Step(0.85,credit);
                for(int i=0;i<fits.Length;i++){
                    if(orders[i]!=null){
                        bool update=i==cue&&openingOrder!=null;
                        orders[i].Add(openingOrder,limit,s.Offset,update?p:default(Prediction),update?step:step.AgeOnly);
                    }
                    fits[i].Add(limit,s.Offset,i==cue?step:step.AgeOnly);
                    gains[i].Add(i==cue?Pending:null,limit,s.Offset,step,i==cue?fast:fast.AgeOnly);
                }
            }
            limit=0;Pending=null;openingOrder=null;
        }
    }
}
