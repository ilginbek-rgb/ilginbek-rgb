using System;
using System.Xml.Serialization;

namespace Tunek
{
    // One word, position and detector. The four possible pairs of recent
    // results have 16 possible binary labelings. No labeling is preferred.
    // These are hypotheses about a detector. No motor output reads them.
    public sealed class SightPatterns
    {
        const int Baseline=33;
        [XmlAttribute] public long Updates;
        [XmlAttribute] public double[] Weights;

        static double Prior(int i){return i==Baseline?.8:i==0?.04:.005;}
        static double Retain(long gap){return Math.Pow(.5,gap/16.0);}
        static double Probability(int i,SightTriples.Trial t){
            if(i==Baseline)return t.Calibrated;
            if(i==0)return .5;
            // Each pair of entries represents one labeling at two noise
            // levels. The row contains only the two previous detections.
            int mask=(i-1)/2;
            double noise=(i&1)==1?.0625:.25;
            return (mask&(1<<(t.Row/2)))!=0?1-noise:noise;
        }
        static double Before(SightPatterns history,int i,double retain){
            double prior=Prior(i);
            return history==null?prior:prior+retain*(history.Weights[i]-prior);
        }
        internal static double Predict(SightPatterns history,SightTriples.Trial t,long gap){
            double retain=Retain(gap),sum=0;
            for(int i=0;i<=Baseline;i++)sum+=Before(history,i,retain)*Probability(i,t);
            return Life.Unit(sum);
        }
        internal void Learn(SightTriples.Trial t,bool hit,long elapsed){
            // This filter is ordered. A late observation still contributes
            // its frozen error to the comparison, but cannot follow a more
            // recent outcome in the sequence. No retrospective replay.
            if(elapsed<=0)return;
            if(Updates==0)Weights=new double[Baseline+1];
            double retain=Retain(elapsed),mass=0;
            for(int i=0;i<=Baseline;i++){
                double p=Probability(i,t);
                double w=Updates==0?Prior(i):Before(this,i,retain);
                Weights[i]=w*(hit?p:1-p);
                mass+=Weights[i];
            }
            // The equal-odds component and the strictly positive switching
            // rate keep the normalizer positive even after a certain miss.
            for(int i=0;i<=Baseline;i++)Weights[i]/=mass;
            Updates++;
        }
        internal bool Valid(long evaluated){
            if(Updates<=0||Updates>evaluated||Weights==null||Weights.Length!=Baseline+1)return false;
            double sum=0;
            double reset=Updates==1?1:1-Retain(1);
            for(int i=0;i<Weights.Length;i++){
                // At least one hearing separates successive updates.
                double min=reset*Prior(i)*(i==Baseline?0:i==0?.5:(i&1)==1?.0625:.25);
                if(!(Weights[i]>=min-1e-14&&Weights[i]>=0&&Weights[i]<=1))return false;
                sum+=Weights[i];
            }
            return Math.Abs(1-sum)<1e-10;
        }
    }
}
