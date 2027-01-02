using System;

namespace Tunek
{
    // Each squared drive can end above, below or at its initial level.
    // Only the endpoints are known. The path between them is unknown.
    internal sealed class OpposedLoad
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
            internal void Add(double w){Sum=Keep*Sum+w;Squares=Keep*Keep*Squares+w*w;}
        }
        struct Fit {
            Weight mass;
            double sum,xy,xx,xxSquares;
            internal void Add(double cap,double amount,double w){
                mass.Add(w);sum=Keep*sum+w*amount;
                double x=w*cap*cap;
                xx=Keep*xx+x;xxSquares=Keep*Keep*xxSquares+x*x;
                xy=Keep*xy+w*cap*amount;
            }
            // A few very large capacities must not stand in for a
            // well-supported proportional fit.
            internal bool Ready {get{return mass.Ready&&xx>1e-10&&xx*xx>=6*xxSquares;}}
            internal double Mean(double cap){return Math.Min(cap,sum/mass.Sum);}
            internal double Proportional(double cap){return cap*Life.Unit(xy/xx);}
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
            internal void Add(double d,double y,double w){
                scores.Add(w);
                cross=Keep*cross+w*d*y;power=Keep*power+w*d*d;
            }
        }
        struct Calibration {
            Fraction fraction;
            double baseLoss,learnedLoss;
            internal Prediction? Freeze(double cap,Fit pool,Fit local,double scale){
                if(!pool.Ready||!local.Ready)return null;
                double b=pool.Proportional(cap),c=local.Proportional(cap);
                double mean=pool.Mean(cap),own=local.Mean(cap);
                double baseline=mean+scale*(b-mean),specific=own+scale*(c-own);
                double share=fraction.Value;
                return new Prediction{Mean=mean,CueMean=own,Scale=scale,Baseline=baseline,Specific=specific,
                    Body=b,Cue=c,Share=share,Adaptive=baseline+share*(specific-baseline),Comparable=fraction.Ready,
                    BodyError=fraction.Ready?Math.Sqrt(baseLoss/fraction.Mass):0,
                    AdaptiveError=fraction.Ready?Math.Sqrt(learnedLoss/fraction.Mass):0};
            }
            internal void Add(Prediction? forecast,double amount,double credit){
                var p=forecast.GetValueOrDefault();
                double w=forecast.HasValue?credit:0;
                double d=p.Specific-p.Baseline,y=amount-p.Baseline,e=amount-p.Adaptive;
                fraction.Add(d,y,w);
                baseLoss=Keep*baseLoss+w*y*y;learnedLoss=Keep*learnedLoss+w*e*e;
            }
        }
        readonly Fit[] fits=new Fit[SensoryCircuit.Channels];
        readonly Calibration[] gains=new Calibration[SensoryCircuit.Channels];
        Fit pooled;
        Fraction scale;
        double limit;
        internal Prediction? Pending {get;private set;}
        internal Reading? Latest {get;private set;}
        internal void Interrupt(){limit=0;Latest=null;Pending=null;}
        internal void Clear(){
            Interrupt();pooled=default(Fit);scale=default(Fraction);
            Array.Clear(fits,0,fits.Length);Array.Clear(gains,0,gains.Length);
        }
        // ReliefHistory owns cue eligibility, valid starts and the clock.
        internal void Open(int cue,double[] drives){
            limit=Capacity(drives);
            Pending=limit>1e-10?gains[cue].Freeze(limit,pooled,fits[cue],scale.Value):null;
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
                scale.Add(p.Body-p.Mean,s.Offset-p.Mean,Pending.HasValue?credit:0);
                pooled.Add(limit,s.Offset,credit);
                for(int i=0;i<fits.Length;i++){
                    fits[i].Add(limit,s.Offset,i==cue?credit:0);
                    gains[i].Add(i==cue?Pending:null,s.Offset,credit);
                }
            }
            limit=0;Pending=null;
        }
    }
}
