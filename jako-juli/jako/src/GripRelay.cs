using System;

namespace Tunek
{
    // One shared fit across the eight toes. Each relay receives three
    // pads, so the target must also be aggregated to that resolution.
    internal sealed class GripRelay
    {
        internal const int Toes=PlantarAfferents.Pads/3;
        internal struct Trial {
            internal long Prior;
            internal double CountGain,JointGain,TimingGain;
            internal double HoldError,TissueError,CountError,TimedError;
        }
        internal struct Fit {
            const double Ridge=1,Retain=.95;
            double xx,xz,zz,xy,zy;
            internal long Examples;
            internal void Add(double x,double z,double y){
                xx+=x*x;xz+=x*z;zz+=z*z;xy+=x*y;zy+=z*y;
            }
            internal void Learn(Fit outcome){
                if(outcome.xx+outcome.zz==0)return;
                xx=Retain*xx+outcome.xx;xz=Retain*xz+outcome.xz;zz=Retain*zz+outcome.zz;
                xy=Retain*xy+outcome.xy;zy=Retain*zy+outcome.zy;
                if(Examples<long.MaxValue)Examples++;
            }
            internal Trial Issue(){
                double a=xx+Ridge,b=zz+Ridge,det=a*b-xz*xz;
                return new Trial{Prior=Examples,CountGain=xy/a,
                    JointGain=(xy*b-zy*xz)/det,TimingGain=(zy*a-xy*xz)/det};
            }
        }
        readonly double[] held=new double[Toes],tissue=new double[Toes];
        readonly double[] count=new double[Toes],timing=new double[Toes];
        readonly double[] byCount=new double[Toes],byTime=new double[Toes];
        Trial issued;
        static double Share(double[] pads,int toe){
            int i=3*toe;
            return pads[i]+pads[i+1]+pads[i+2];
        }
        // Centre across toes so a common shift cannot by itself
        // redistribute load. Rectify and restore unit total at issue.
        internal void Issue(GripForecast.Sample x,GripForecast.Mixture mixture,Fit fit){
            issued=fit.Issue();
            double total=0,phase=0;
            for(int i=0;i<Toes;i++){total+=x.Balance[i];phase+=x.Phase[i];}
            double a=0,b=0;
            for(int i=0;i<Toes;i++){
                held[i]=Share(x.Pressure,i);
                tissue[i]=mixture.Hold*held[i]+mixture.Fast*Share(x.Fast,i)+mixture.Slow*Share(x.Slow,i);
                count[i]=x.Balance[i]-total/Toes;
                timing[i]=x.Phase[i]-phase/Toes;
                byCount[i]=Math.Max(0,held[i]+issued.CountGain*count[i]);
                byTime[i]=Math.Max(0,held[i]+issued.JointGain*count[i]+issued.TimingGain*timing[i]);
                a+=byCount[i];b+=byTime[i];
            }
            for(int i=0;i<Toes;i++){byCount[i]/=a;byTime[i]/=b;}
        }
        internal Trial Score(GripForecast.Sample later,ref Fit next){
            var t=issued;var observation=new Fit();
            for(int i=0;i<Toes;i++){
                double y=Share(later.Pressure,i);
                t.HoldError+=.5*Math.Abs(y-held[i]);
                t.TissueError+=.5*Math.Abs(y-tissue[i]);
                t.CountError+=.5*Math.Abs(y-byCount[i]);
                t.TimedError+=.5*Math.Abs(y-byTime[i]);
                observation.Add(count[i],timing[i],y-held[i]);
            }
            next.Learn(observation);
            return t;
        }
    }
}
