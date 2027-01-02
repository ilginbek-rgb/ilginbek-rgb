using System;

namespace Tunek
{
    // One prediction per completed stretch of the plantar clock. Only the
    // readout learns. No connection to the motor, food or social policies.
    internal sealed class GripForecast
    {
        const int Pads=PlantarAfferents.Pads,Period=PlantarAfferents.WindowMs;
        // A 250 ms boundary may lie inside a delivered segment. Even in
        // that case the next boundary is beyond the latest available input.
        internal sealed class Sample
        {
            internal readonly double[] Pressure=new double[Pads],Fast=new double[Pads],Slow=new double[Pads];
            internal readonly int[] Balance=new int[GripRelay.Toes],Phase=new int[GripRelay.Toes];
            internal readonly int[] Moment=new int[GripRelay.Toes],Quadratic=new int[GripRelay.Toes];
            internal readonly int[] Profile=new int[GripRelay.Toes*GripPulseProfile.Knots];
            internal readonly int[] Opposed=new int[GripRelay.Toes];
            internal readonly double[] OpposedTime=new double[GripRelay.Toes];
            internal readonly double[] PreviousStrain=new double[GripRelay.Toes];
            internal long Tick;
            internal double Delivered,Delay,StrainAt;
            internal void Capture(long tick,double now,double delay,double[] from,double[] to,double part,
                double[] tissue,double[] reference){
                Tick=0;
                double p=0,f=0,s=0;
                for(int i=0;i<Pads;i++){
                    Pressure[i]=from[i]+part*(to[i]-from[i]);
                    p+=Pressure[i];f+=tissue[i];s+=reference[i];
                }
                if(!(p>1e-8&&f>1e-8&&s>1e-8))return;
                for(int i=0;i<Pads;i++){
                    Pressure[i]/=p;Fast[i]=tissue[i]/f;Slow[i]=reference[i]/s;
                }
                Tick=tick;Delivered=now;Delay=delay>SensoryTrace.TimeTolerance?delay:0;
            }
        }

        internal struct Trial
        {
            internal long Tick;
            internal Mixture Issued;
            internal long Prior;
            internal double Error,EqualError,HoldError,IssueDelay,OutcomeDelay;
            internal GripRelay.Trial? Relays;
            internal GripHistory.Trial? History;
            internal GripRevision.Trial? Revision;
        }
        internal struct Mixture
        {
            internal readonly double Fast,Slow;
            internal double Hold {get{return 1-(Fast+Slow);}}
            internal Mixture(double fast,double slow){Fast=fast;Slow=slow;}
        }
        internal struct Fit
        {
            // Fit a convex combination of the last pressure, tissue and
            // reference. Equal regularisation on all three coefficients
            // becomes a coupled penalty after eliminating the first one.
            const double Ridge=.0001;
            internal const double Retain=.95;
            double ff,fs,ss,fy,sy;
            internal long Examples;
            internal void Include(double f,double s,double y){
                ff+=f*f;ss+=s*s;fs+=f*s;fy+=f*y;sy+=s*y;
            }
            internal void Learn(Fit observation){
                if(observation.ff+observation.ss<=1e-12)return;
                ff=Retain*ff+observation.ff;ss=Retain*ss+observation.ss;fs=Retain*fs+observation.fs;
                fy=Retain*fy+observation.fy;sy=Retain*sy+observation.sy;
                if(Examples<long.MaxValue)Examples++;
            }
            // Changes can reverse direction. Both gains may therefore
            // be negative, unlike shares in the convex combination.
            internal double SingleChange {get{return fy/(ff+Ridge);}}
            internal void SolveChanges(out double last,out double previous){
                double a=ff+Ridge,b=ss+Ridge,det=a*b-fs*fs;
                last=(b*fy-fs*sy)/det;previous=(a*sy-fs*fy)/det;
            }
            // The original tissue fit starts with equal weights. For
            // optional corrections, shrink toward the baseline instead.
            internal Mixture Solve(bool preferBaseline=false){
                double prior=preferBaseline?0:Ridge;
                double a=ff+(Ridge+prior),b=ss+(Ridge+prior),c=fs+prior,u=fy+prior,v=sy+prior;
                double det=a*b-c*c,f=(b*u-c*v)/det,s=(a*v-c*u)/det;
                if(f>=0&&s>=0&&f+s<=1)return new Mixture(f,s);
                // A minimum outside the triangle puts the constrained
                // optimum on one of its three edges, including corners.
                double x=Life.Unit(u/a),y=Life.Unit(v/b),z=Life.Unit((u-v+b-c)/(a+b-2*c));
                double left=x*(a*x-2*u),right=y*(b*y-2*v);
                double edge=z*(a*z-2*u)+(1-z)*(b*(1-z)+2*c*z-2*v);
                if(edge<=Math.Min(left,right))return new Mixture(z,1-z);
                return left<=right?new Mixture(x,0):new Mixture(0,y);
            }
        }

        internal readonly Sample Input=new Sample();
        readonly double[] held=new double[Pads],slow=new double[Pads],fast=new double[Pads];
        long startTick,generation;
        Mixture issued;
        double issueDelay;
        Fit learned,next;
        readonly GripRelay relays=new GripRelay();
        readonly GripHistory history=new GripHistory();
        readonly GripRevision revision=new GripRevision();
        GripRelay.Fit relayLearned,relayNext;
        bool relayIssued;
        internal long RelayExamples {get{return relayLearned.Examples;}}
        internal long MomentExamples {get{return relayLearned.MomentExamples;}}
        internal long QuadraticExamples {get{return relayLearned.QuadraticExamples;}}
        internal long OpposedExamples {get{return relayLearned.Opposition.Examples;}}
        internal long OpposedTimeExamples {get{return relayLearned.OpposedTime.Examples;}}
        Trial? pending;
        internal Trial? Latest {get;private set;}
        internal long Examples {get{return learned.Examples;}}
        internal Mixture Weights {get{return learned.Solve();}}

        void ClearHistory(){history.Clear();revision.Clear();}
        internal void Interrupt(){
            startTick=0;Input.Tick=0;pending=Latest=null;relayIssued=false;ClearHistory();
        }
        internal void Clear(){Interrupt();learned=default(Fit);relayLearned=default(GripRelay.Fit);}

        // Called only for a later, valid two-foot observation. Wait for
        // this confirmation to exclude same-instant pose replacements.
        internal void Observe(double now,PlantarAfferents units,double gripStart,double[] instant){
            if(units==null||!units.AtAnchor(now)){Interrupt();return;}
            if(generation!=units.Generation){
                startTick=0;pending=Latest=null;generation=units.Generation;relayIssued=false;ClearHistory();
            }
            if(pending.HasValue){learned=next;relayLearned=relayNext;Latest=pending;pending=null;}
            var x=Input;
            if(x.Tick==0||x.Delivered!=now){
                if(relayIssued&&x.StrainAt==now)revision.Observe(now,units,x.PreviousStrain,instant);
                return;
            }
            if(startTick!=0&&x.Tick==startTick+Period){
                var score=new Trial{Tick=x.Tick,Issued=issued,Prior=learned.Examples,IssueDelay=issueDelay,OutcomeDelay=x.Delay};
                var observation=new Fit();
                for(int i=0;i<Pads;i++){
                    double y=x.Pressure[i]-held[i],f=fast[i],s=slow[i];
                    score.Error+=.5*Math.Abs(y-issued.Fast*f-issued.Slow*s);
                    score.EqualError+=.5*Math.Abs(y-(f+s)/3);
                    score.HoldError+=.5*Math.Abs(y);
                    observation.Include(f,s,y);
                }
                relayNext=relayLearned;
                if(relayIssued){
                    score.Relays=relays.Score(x,ref relayNext);
                    score.History=history.Score(x.Pressure);
                    score.Revision=revision.Score(now,instant);
                }
                pending=score;next=learned;next.Learn(observation);
            }else ClearHistory();
            // Freeze the forecast at delivery. The subsequent input cannot
            // change its weight. An interruption discards it and any pending fit.
            startTick=x.Tick;issueDelay=x.Delay;
            issued=pending.HasValue?next.Solve():learned.Solve();
            // A correction may interrupt the grip while the sensory clock
            // keeps running. Require a whole input window on this support.
            relayIssued=now-x.Delay-gripStart>=Period*PlantarAfferents.Step-SensoryTrace.TimeTolerance;
            if(relayIssued){
                relays.Issue(x,issued,pending.HasValue?relayNext:relayLearned);
                history.Issue(x.Pressure,relays.Estimate,x.Profile);
                revision.Begin(now-x.Delay+Period*PlantarAfferents.Step,history);
            }else ClearHistory();
            for(int i=0;i<Pads;i++){
                held[i]=x.Pressure[i];slow[i]=x.Slow[i]-held[i];fast[i]=x.Fast[i]-held[i];
            }
        }
    }
}
