using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    // Two changes can have vanishing means yet consistently have the
    // same (or opposite) signs. Keep their products within each episode.
    // Old single-channel histories cannot tell us which outcomes coincided.
    public sealed class BodyCoupling
    {
        const int N=BodyOutcomes.Size;
        internal const int Pairs=N*(N-1)/2;
        [XmlAttribute] public int Events;
        [XmlAttribute] public double Mass,Squares;
        public double[] Single=new double[N],Together=new double[Pairs],Second=new double[Pairs];
        public PairedForecastScore[] Scores=new PairedForecastScore[Pairs];
        public BodyDirections Directions;

        internal sealed class Estimate {
            internal readonly double[] Joint=new double[Pairs],Separate=new double[Pairs],Other=new double[Pairs];
            internal int First=-1,Second=-1;
            internal double Strongest;
            internal BodyDirections.Estimate Frequency;
        }

        internal Estimate Freeze(List<BodyPath> paths){
            if(Mass<.35)return null;
            var estimate=new Estimate();
            double rest=0;
            foreach(var path in paths){
                var other=path.Coupling;
                if(other==null||other==this)continue;
                rest+=other.Mass;
                for(int k=0;k<Pairs;k++)estimate.Other[k]+=other.Together[k];
            }
            if(rest<.35)return null;
            if(Directions!=null)estimate.Frequency=Directions.Freeze(paths);
            double n=Mass*Mass/Squares;
            int p=0;
            for(int i=1;i<N;i++)for(int j=0;j<i;j++,p++){
                double mean=Together[p]/Mass;
                estimate.Joint[p]=mean;
                estimate.Separate[p]=(Single[i]/Mass)*(Single[j]/Mass);
                estimate.Other[p]/=rest;
                var score=Scores[p];
                if(n<=2||score==null||!score.Useful)continue;
                double error=Math.Sqrt(Math.Max(0,Second[p]/Mass-mean*mean)/(n-1));
                if(Math.Abs(mean)<=2*error+1e-10||Math.Abs(mean)<=Math.Abs(estimate.Strongest))continue;
                estimate.First=j;estimate.Second=i;estimate.Strongest=mean;
            }
            return estimate;
        }

        static double Loss(double outcome,double prediction){
            double distance=outcome-prediction;
            return distance*distance;
        }

        internal void Learn(BodyPrediction prediction,double[] before,double[] after,double rate,double credit){
            var frozen=prediction==null?null:prediction.Coupling;
            if(Directions==null)Directions=new BodyDirections();
            Directions.Learn(frozen==null?null:frozen.Frequency,before,after);
            var delta=new double[N];
            var baseline=frozen==null?null:new double[N];
            for(int i=0;i<N;i++){
                delta[i]=(before[i]-after[i])*(before[i]+after[i]);
                if(frozen!=null)baseline[i]=prediction.Products.Change(before,i);
            }
            int p=0;
            for(int i=0;i<N;i++){
                for(int j=0;j<i;j++,p++){
                    double pair=delta[i]*delta[j];
                    if(frozen!=null){
                        // Compare on exactly the same outcome, before learning.
                        // Even the best comparator may vary from event to event.
                        double best=Math.Min(pair*pair,Loss(pair,frozen.Other[p]));
                        best=Math.Min(best,Loss(pair,frozen.Separate[p]));
                        best=Math.Min(best,Loss(pair,baseline[i]*baseline[j]));
                        best=Math.Min(best,Loss(pair,prediction.PairContext.JointChange(before,p)));
                        double advantage=(best-Loss(pair,frozen.Joint[p]))/4;
                        if(Scores[p]==null)Scores[p]=new PairedForecastScore();
                        // A tiny ridge in a perfect contextual fit can
                        // otherwise pass as a consistent sensory advantage.
                        double scale=pair*pair+frozen.Joint[p]*frozen.Joint[p];
                        Scores[p].RecordWeighted(Math.Abs(advantage)<=1e-8*scale?0:advantage,credit);
                    }
                    Together[p]+=rate*(pair-Together[p]);
                    Second[p]+=rate*(pair*pair-Second[p]);
                }
                Single[i]+=rate*(delta[i]-Single[i]);
            }
            Mass+=rate*(1-Mass);
            Squares=(1-rate)*(1-rate)*Squares+rate*rate;
            Events=Math.Min(1000000000,Events+1);
        }

        internal bool Valid(BodyPath path){
            const double tolerance=1e-10;
            if(Events<=0||Events>path.Events||!(Mass>0&&Mass<=path.Evidence+tolerance&&Mass<=1&&
                Squares>0&&Squares<=Mass*Mass+tolerance&&Squares*Events+tolerance>=Mass*Mass&&
                Squares<=.35*Mass+tolerance)||Single==null||Single.Length!=N||
                Together==null||Together.Length!=Pairs||Second==null||Second.Length!=Pairs||
                Scores==null||Scores.Length!=Pairs||Directions!=null&&
                (!Directions.Valid(Events)||Directions.Forecasts>0&&Scores[0]==null))return false;
            int p=0;
            for(int i=0;i<N;i++){
                if(!(Math.Abs(Single[i])<=Mass+tolerance))return false;
                for(int j=0;j<i;j++,p++){
                    double product=Together[p];
                    // For x,y in [-1,1], (1 ± x)(1 ± y) is nonnegative.
                    if(!(Second[p]>=0&&Second[p]<=Mass+tolerance&&product*product<=Mass*Second[p]+tolerance&&
                        Math.Abs(Single[i]+Single[j])<=Mass+product+tolerance&&
                        Math.Abs(Single[i]-Single[j])<=Mass-product+tolerance))return false;
                    var score=Scores[p];
                    if((score==null)!=(Scores[0]==null))return false;
                    if(score!=null&&(!score.ValidScore(Math.Min(20,Events-1))||
                        !(Mass>=.35&&score.Checks>0&&score.Checks==Scores[0].Checks&&
                        score.WeightSquares==Scores[0].WeightSquares&&score.GapSecond<=score.Checks+tolerance&&
                        score.WeightSquares<=score.Checks*score.Checks+tolerance&&
                        score.WeightSquares*(Events-1)+tolerance>=score.Checks*score.Checks)))return false;
                }
            }
            return true;
        }
    }
}
