using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    // Magnitude and frequency answer different questions. A small
    // completed episode gets the same initial vote here as a large one.
    // Discount once per outcome for this cue, never per camera frame.
    public sealed class BodyDirections
    {
        const int Pairs=BodyCoupling.Pairs;
        internal const double Keep=.95;
        [XmlAttribute] public int Events,Forecasts,ContextChecks;
        public double[] Same=new double[Pairs],Opposite=new double[Pairs];
        public double[] Advantage=new double[Pairs],Second=new double[Pairs];
        public double[] ContextAdvantage=new double[Pairs],ContextSecond=new double[Pairs];

        static double Mass(int n){return (1-Math.Pow(Keep,n))/(1-Keep);}
        static double Squares(int n){return (1-Math.Pow(Keep*Keep,n))/(1-Keep*Keep);}
        internal static int Index(int high,int low){return high*(high-1)/2+low;}

        internal struct Distribution {
            internal readonly double Same,Opposite,Still;
            internal Distribution(double same,double opposite){
                Same=same;Opposite=opposite;Still=Math.Max(0,1-same-opposite);
            }
            internal Distribution(double same,double opposite,double total){
                Same=(same+.5)/(total+1.5);
                Opposite=(opposite+.5)/(total+1.5);
                Still=(Math.Max(0,total-same-opposite)+.5)/(total+1.5);
            }
            // Half the squared distance to the observed class, in [0,1].
            internal double Loss(int sign){
                double a=Same-(sign>0?1:0),b=Opposite-(sign<0?1:0),c=Still-(sign==0?1:0);
                return .5*(a*a+b*b+c*c);
            }
        }
        internal sealed class Estimate {
            internal readonly Distribution[] Cue=new Distribution[Pairs],Pooled=new Distribution[Pairs];
            internal int Supported,BeyondStart;
            internal BodyRegression.Estimate Initial;
            internal int? Majority(int pair){
                if((Supported&(1<<pair))==0)return null;
                var p=Cue[pair];
                if(p.Same>.5)return 1;
                if(p.Opposite>.5)return -1;
                return p.Still>.5?(int?)0:null;
            }
        }

        internal Estimate Freeze(List<BodyPath> paths){
            double own=Mass(Events),total=0;
            var same=new double[Pairs];var opposite=new double[Pairs];
            foreach(var path in paths){
                var row=path.Coupling==null?null:path.Coupling.Directions;
                if(row==null)continue;
                total+=Mass(row.Events);
                for(int p=0;p<Pairs;p++){
                    same[p]+=row.Same[p];opposite[p]+=row.Opposite[p];
                }
            }
            if(total<=own)return null;
            var f=new Estimate();
            double checks=Mass(Forecasts),squares=Squares(Forecasts);
            double contexts=Mass(ContextChecks),weights=Squares(ContextChecks);
            double effective=own*own/Squares(Events);
            for(int p=0;p<Pairs;p++){
                f.Cue[p]=new Distribution(Same[p],Opposite[p],own);
                f.Pooled[p]=new Distribution(same[p],opposite[p],total);
                // A small lead over half may be unstable even if the
                // distribution as a whole predicted better than the pool.
                double share=Life.Unit(Math.Max(own-Same[p]-Opposite[p],Math.Max(Same[p],Opposite[p]))/own);
                if(checks>2&&effective>2&&share>.5+2*Math.Sqrt(share*(1-share)/(effective-1))&&
                    OutcomeCalibration.PairedAdvantage(checks,squares,Advantage[p],Second[p])>1e-10)
                    f.Supported|=1<<p;
                if(contexts>2&&OutcomeCalibration.PairedAdvantage(contexts,weights,
                    ContextAdvantage[p],ContextSecond[p])>1e-10)f.BeyondStart|=1<<p;
            }
            return f;
        }

        internal void Learn(Estimate prior,double[] before,double[] after){
            int p=0;
            for(int i=1;i<before.Length;i++)for(int j=0;j<i;j++,p++){
                // Compare signs separately. A tiny product can underflow.
                int sign=Math.Sign(before[i]-after[i])*Math.Sign(before[j]-after[j]);
                if(prior!=null){
                    // A uniform three-way forecast loses 1/3 on every trial.
                    double gap=Math.Min(1.0/3,prior.Pooled[p].Loss(sign))-prior.Cue[p].Loss(sign);
                    Advantage[p]=Keep*Advantage[p]+gap;
                    Second[p]=Keep*Second[p]+gap*gap;
                    if(prior.Initial!=null){
                        // Coefficients were frozen at onset. Only the
                        // pre-outcome body sample can enter the prediction.
                        double difference=prior.Initial.Direction(before,p).Loss(sign)-prior.Cue[p].Loss(sign);
                        ContextAdvantage[p]=Keep*ContextAdvantage[p]+difference;
                        ContextSecond[p]=Keep*ContextSecond[p]+difference*difference;
                    }
                }
                Same[p]=Keep*Same[p]+(sign>0?1:0);
                Opposite[p]=Keep*Opposite[p]+(sign<0?1:0);
            }
            Events=Math.Min(1000000000,Events+1);
            if(prior!=null)Forecasts=Math.Min(999999999,Forecasts+1);
            if(prior!=null&&prior.Initial!=null)ContextChecks=Math.Min(999999999,ContextChecks+1);
        }

        internal bool Valid(int events){
            const double tolerance=1e-10;
            if(Events<=0||Events>events||Forecasts<0||Forecasts>=Events||
                ContextChecks<0||ContextChecks>Forecasts||ContextAdvantage==null||ContextSecond==null||
                ContextAdvantage.Length!=Pairs||ContextSecond.Length!=Pairs||
                Same==null||Opposite==null||Advantage==null||Second==null||
                Same.Length!=Pairs||Opposite.Length!=Pairs||Advantage.Length!=Pairs||Second.Length!=Pairs)
                return false;
            double total=Mass(Events),checks=Mass(Forecasts),contexts=Mass(ContextChecks);
            for(int p=0;p<Pairs;p++){
                double gap=Advantage[p],s=Second[p];
                if(!(Same[p]>=0&&Opposite[p]>=0&&Same[p]+Opposite[p]<=total+tolerance&&
                    gap>=-checks-tolerance&&gap<=checks/3+tolerance&&s>=0&&s<=checks+tolerance&&
                    gap*gap<=checks*s+tolerance&&s<=(checks-2*gap)/3+tolerance))return false;
                if(Forecasts==0&&(gap!=0||s!=0))return false;
                double d=ContextAdvantage[p],q=ContextSecond[p];
                if(!(Math.Abs(d)<=contexts+tolerance&&q>=0&&q<=contexts+tolerance&&d*d<=contexts*q+tolerance)||
                    ContextChecks==0&&(d!=0||q!=0))return false;
            }
            // The pairs share seven signed changes. If two agree with
            // the third, they cannot disagree with each other. These
            // bounds also hold when any of the three changes is zero.
            for(int i=2;i<BodyOutcomes.Size;i++)for(int j=1;j<i;j++)for(int k=0;k<j;k++){
                int x=Index(i,j),y=Index(i,k),z=Index(j,k);
                double a=Same[x]-Opposite[x],b=Same[y]-Opposite[y],c=Same[z]-Opposite[z];
                if(Math.Abs(a+b)>total+c+tolerance||Math.Abs(a-b)>total-c+tolerance)return false;
            }
            return true;
        }
    }
}
