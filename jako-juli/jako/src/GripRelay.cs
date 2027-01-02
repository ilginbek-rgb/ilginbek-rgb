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
        internal struct Trial {
            internal long Prior,MomentPrior;
            internal bool HasCount,HasPhase,HasMoment;
            internal double CountGain,JointGain,TimingGain,LevelGain,MomentGain;
            internal double HoldError,TissueError,CountError,TimedError,MomentError;
        }
        struct Regression {
            const double Ridge=1,Retain=.95;
            double xx,xz,zz,xy,zy;
            internal long Examples;
            internal void Add(double x,double z,double y){
                xx+=x*x;xz+=x*z;zz+=z*z;xy+=x*y;zy+=z*y;
            }
            internal void Learn(Regression outcome){
                if(outcome.xx+outcome.zz==0)return;
                xx=Retain*xx+outcome.xx;xz=Retain*xz+outcome.xz;zz=Retain*zz+outcome.zz;
                xy=Retain*xy+outcome.xy;zy=Retain*zy+outcome.zy;
                if(Examples<long.MaxValue)Examples++;
            }
            internal double Solve(out double level,out double timing){
                double a=xx+Ridge,b=zz+Ridge,det=a*b-xz*xz;
                level=(xy*b-zy*xz)/det;timing=(zy*a-xy*xz)/det;
                return xy/a;
            }
        }
        internal struct Fit {
            Regression halves,linear;
            internal long Examples {get{return halves.Examples;}}
            internal long MomentExamples {get{return linear.Examples;}}
            internal void Add(double x,double z,double m,double y){
                halves.Add(x,z,y);linear.Add(x,m,y);
            }
            internal void Learn(Fit outcome){
                halves.Learn(outcome.halves);linear.Learn(outcome.linear);
            }
            internal Trial Issue(){
                var t=new Trial{Prior=halves.Examples,MomentPrior=linear.Examples};
                t.CountGain=halves.Solve(out t.JointGain,out t.TimingGain);
                linear.Solve(out t.LevelGain,out t.MomentGain);
                return t;
            }
        }
        readonly double[] held=new double[Toes],tissue=new double[Toes];
        readonly double[] count=new double[Toes],timing=new double[Toes];
        readonly double[] byCount=new double[Toes],byTime=new double[Toes];
        readonly double[] moment=new double[Toes],byMoment=new double[Toes];
        Trial issued;
        static double Share(double[] pads,int toe){
            int i=3*toe;
            return pads[i]+pads[i+1]+pads[i+2];
        }
        // Centre across toes so a common shift cannot by itself
        // redistribute load. Rectify and restore unit total at issue.
        internal void Issue(GripForecast.Sample x,GripForecast.Mixture mixture,Fit fit){
            issued=fit.Issue();
            double total=0,phase=0,centre=0;
            for(int i=0;i<Toes;i++){total+=x.Balance[i];phase+=x.Phase[i];centre+=x.Moment[i];}
            double a=0,b=0,c=0;
            for(int i=0;i<Toes;i++){
                held[i]=Share(x.Pressure,i);
                tissue[i]=mixture.Hold*held[i]+mixture.Fast*Share(x.Fast,i)+mixture.Slow*Share(x.Slow,i);
                count[i]=x.Balance[i]-total/Toes;
                timing[i]=x.Phase[i]-phase/Toes;
                moment[i]=Scale*(x.Moment[i]-centre/Toes);
                issued.HasCount|=count[i]!=0;
                issued.HasPhase|=timing[i]!=0;
                issued.HasMoment|=moment[i]!=0;
                byCount[i]=Math.Max(0,held[i]+issued.CountGain*count[i]);
                byTime[i]=Math.Max(0,held[i]+issued.JointGain*count[i]+issued.TimingGain*timing[i]);
                byMoment[i]=Math.Max(0,held[i]+issued.LevelGain*count[i]+issued.MomentGain*moment[i]);
                a+=byCount[i];b+=byTime[i];c+=byMoment[i];
            }
            for(int i=0;i<Toes;i++){byCount[i]/=a;byTime[i]/=b;byMoment[i]/=c;}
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
                observation.Add(count[i],timing[i],moment[i],y-held[i]);
            }
            next.Learn(observation);
            return t;
        }
    }
}
