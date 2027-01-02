using System;

namespace Tunek
{
    // Each fit is shared across the eight toes. Each relay receives three
    // pads, so the target must also be aggregated to that resolution.
    internal sealed class GripRelay
    {
        internal const int Toes=PlantarAfferents.Pads/3;
        // The linear clock and the two half-windows have equal mean
        // square over a uniform set of single impulses. This keeps the
        // ridge penalty comparable without fitting a time scale.
        const int Window=PlantarAfferents.WindowMs;
        static readonly double Scale=Math.Sqrt(3.0/(Window*Window-1));
        // For k=2*t+1-Window, the weights 1, k and 3*k^2-(Window^2-1)
        // are orthogonal on this clock. Scale all three to unit RMS.
        internal static readonly double QuadraticScale=Math.Sqrt(1.25/(Window*Window-1)/(Window*Window-4));
        internal struct Trial {
            internal long Prior,MomentPrior;
            internal bool HasCount,HasPhase,HasMoment;
            internal double CountGain,JointGain,TimingGain,LevelGain,MomentGain;
            internal double HoldError,TissueError,CountError,TimedError,MomentError;
            internal long QuadraticPrior;
            internal bool HasQuadratic;
            internal double MatchedLevel,MatchedTime,FullLevel,FullTime,QuadraticGain;
            internal double MatchedError,QuadraticError;
            internal GripOpposition.Trial Opposition,OpposedTime;
        }
        struct Regression {
            internal const double Ridge=1,Retain=.95;
            double xx,xz,zz,xy,zy;
            internal long Examples;
            internal void Add(double x,double z,double y){
                xx+=x*x;xz+=x*z;zz+=z*z;xy+=x*y;zy+=z*y;
            }
            internal bool Learn(Regression outcome,bool includeEmpty=false){
                if(!includeEmpty&&outcome.xx+outcome.zz==0)return false;
                xx=Retain*xx+outcome.xx;xz=Retain*xz+outcome.xz;zz=Retain*zz+outcome.zz;
                xy=Retain*xy+outcome.xy;zy=Retain*zy+outcome.zy;
                if(Examples<long.MaxValue)Examples++;
                return true;
            }
            internal void Project(double u,double v,out double level,out double timing){
                double a=xx+Ridge,b=zz+Ridge,det=a*b-xz*xz;
                level=(u*b-v*xz)/det;timing=(v*a-u*xz)/det;
            }
            internal double Solve(out double level,out double timing){
                Project(xy,zy,out level,out timing);
                return xy/(xx+Ridge);
            }
        }
        // Compare both fits on the same history, including windows in
        // which only the second temporal moment differs across toes.
        struct QuadraticFit {
            Regression pair;
            double xc,mc,cc,cy;
            internal long Examples {get{return pair.Examples;}}
            internal void Add(double x,double m,double c,double y){
                pair.Add(x,m,y);xc+=x*c;mc+=m*c;cc+=c*c;cy+=c*y;
            }
            internal void Learn(QuadraticFit outcome){
                if(!pair.Learn(outcome.pair,outcome.cc>0))return;
                xc=Regression.Retain*xc+outcome.xc;mc=Regression.Retain*mc+outcome.mc;
                cc=Regression.Retain*cc+outcome.cc;cy=Regression.Retain*cy+outcome.cy;
            }
            internal void Issue(ref Trial trial){
                trial.QuadraticPrior=Examples;
                pair.Solve(out trial.MatchedLevel,out trial.MatchedTime);
                // Solve the third coefficient on the residual, then
                // back-substitute to recover the joint prediction.
                double a,b;
                pair.Project(xc,mc,out a,out b);
                trial.QuadraticGain=(cy-xc*trial.MatchedLevel-mc*trial.MatchedTime)/
                    (Regression.Ridge+cc-xc*a-mc*b);
                trial.FullLevel=trial.MatchedLevel-a*trial.QuadraticGain;
                trial.FullTime=trial.MatchedTime-b*trial.QuadraticGain;
            }
        }
        internal struct Fit {
            Regression halves,linear;
            QuadraticFit extended;
            internal GripOpposition.Fit Opposition,OpposedTime;
            internal long Examples {get{return halves.Examples;}}
            internal long MomentExamples {get{return linear.Examples;}}
            internal long QuadraticExamples {get{return extended.Examples;}}
            internal void Add(double x,double z,double m,double y,double quadratic=0){
                halves.Add(x,z,y);linear.Add(x,m,y);extended.Add(x,m,quadratic,y);
            }
            internal void Learn(Fit outcome){
                halves.Learn(outcome.halves);linear.Learn(outcome.linear);
                extended.Learn(outcome.extended);
            }
            internal Trial Issue(){
                var t=new Trial{Prior=halves.Examples,MomentPrior=linear.Examples};
                t.CountGain=halves.Solve(out t.JointGain,out t.TimingGain);
                linear.Solve(out t.LevelGain,out t.MomentGain);
                extended.Issue(ref t);
                return t;
            }
        }
        readonly double[] held=new double[Toes],tissue=new double[Toes];
        readonly double[] count=new double[Toes],timing=new double[Toes];
        readonly double[] byCount=new double[Toes],byTime=new double[Toes];
        readonly double[] moment=new double[Toes],byMoment=new double[Toes];
        readonly double[] quadratic=new double[Toes],byPair=new double[Toes],byThree=new double[Toes];
        readonly GripOpposition opposition=new GripOpposition(),opposedTime=new GripOpposition();
        internal double[] Estimate {get{return opposedTime.Forecast;}}
        Trial issued;
        internal static double Share(double[] pads,int toe){
            int i=3*toe;
            return pads[i]+pads[i+1]+pads[i+2];
        }
        // Centre across toes so a common shift cannot by itself
        // redistribute load. Rectify and restore unit total at issue.
        internal void Issue(GripForecast.Sample x,GripForecast.Mixture mixture,Fit fit){
            issued=fit.Issue();
            double total=0,phase=0,centre=0,squared=0;
            for(int i=0;i<Toes;i++){
                total+=x.Balance[i];phase+=x.Phase[i];centre+=x.Moment[i];squared+=x.Quadratic[i];
            }
            double a=0,b=0,c=0,d=0,e=0;
            for(int i=0;i<Toes;i++){
                held[i]=Share(x.Pressure,i);
                tissue[i]=mixture.Hold*held[i]+mixture.Fast*Share(x.Fast,i)+mixture.Slow*Share(x.Slow,i);
                count[i]=x.Balance[i]-total/Toes;
                timing[i]=x.Phase[i]-phase/Toes;
                moment[i]=Scale*(x.Moment[i]-centre/Toes);
                quadratic[i]=QuadraticScale*(x.Quadratic[i]-squared/Toes);
                issued.HasCount|=count[i]!=0;
                issued.HasPhase|=timing[i]!=0;
                issued.HasMoment|=moment[i]!=0;
                issued.HasQuadratic|=quadratic[i]!=0;
                byCount[i]=Math.Max(0,held[i]+issued.CountGain*count[i]);
                byTime[i]=Math.Max(0,held[i]+issued.JointGain*count[i]+issued.TimingGain*timing[i]);
                byMoment[i]=Math.Max(0,held[i]+issued.LevelGain*count[i]+issued.MomentGain*moment[i]);
                byPair[i]=Math.Max(0,held[i]+issued.MatchedLevel*count[i]+issued.MatchedTime*moment[i]);
                byThree[i]=Math.Max(0,held[i]+issued.FullLevel*count[i]+issued.FullTime*moment[i]+
                    issued.QuadraticGain*quadratic[i]);
                a+=byCount[i];b+=byTime[i];c+=byMoment[i];d+=byPair[i];e+=byThree[i];
            }
            for(int i=0;i<Toes;i++){
                byCount[i]/=a;byTime[i]/=b;byMoment[i]/=c;byPair[i]/=d;byThree[i]/=e;
            }
            opposition.Issue(x.Opposed,byThree,fit.Opposition);
            opposedTime.IssueTiming(x.Opposed,x.OpposedTime,opposition.Forecast,fit.OpposedTime);
        }
        internal Trial Score(GripForecast.Sample later,ref Fit next){
            var t=issued;var observation=new Fit();
            for(int i=0;i<Toes;i++){
                double y=Share(later.Pressure,i);
                t.HoldError+=.5*Math.Abs(y-held[i]);
                t.TissueError+=.5*Math.Abs(y-tissue[i]);
                t.CountError+=.5*Math.Abs(y-byCount[i]);
                t.TimedError+=.5*Math.Abs(y-byTime[i]);
                t.MomentError+=.5*Math.Abs(y-byMoment[i]);
                t.MatchedError+=.5*Math.Abs(y-byPair[i]);
                t.QuadraticError+=.5*Math.Abs(y-byThree[i]);
                observation.Add(count[i],timing[i],moment[i],y-held[i],quadratic[i]);
            }
            t.Opposition=opposition.Score(later.Pressure,byThree,t.QuadraticError,ref next.Opposition);
            t.OpposedTime=opposedTime.Score(later.Pressure,opposition.Forecast,t.Opposition.Error,
                ref next.OpposedTime);
            next.Learn(observation);
            return t;
        }
    }
}
