using System;
using System.Xml.Serialization;

namespace Tunek
{
    // Pooled across all cues. A different need can already predict a
    // change in this one. Keep centered moments of the squared levels,
    // never a list of episodes or their sounds, faces or choices.
    public abstract class BodyRegression
    {
        const int N=BodyOutcomes.Size;
        readonly int inputs,outputs;
        const double Ridge=1e-10;
        [XmlAttribute] public double Mass;
        public double[] Mean,Covariance;
        internal BodyRegression(bool products,int targets=N){
            inputs=products?N*(N+1)/2:N;
            outputs=targets;
            int width=inputs+outputs;
            Mean=new double[width];Covariance=new double[width*(width+1)/2];
        }

        static int Index(int row,int column){return row*(row+1)/2+column;}
        internal void Learn(double[] before,double[] after,double rate){
            Mass+=rate*(1-Mass);
            double k=rate/Mass;
            var delta=new double[inputs+outputs];
            int target=inputs;
            for(int i=0;i<N;i++){
                delta[i]=before[i]*before[i];
                if(outputs==N)delta[inputs+i]=after[i]*after[i];
                else if(outputs==2*BodyCoupling.Pairs){
                    // The two indicators are mutually exclusive. Both are
                    // zero if either reading stayed at its initial level.
                    for(int j=0;j<i;j++){
                        int sign=Math.Sign(before[i]-after[i])*Math.Sign(before[j]-after[j]);
                        delta[target++]=sign>0?1:0;
                        delta[target++]=sign<0?1:0;
                    }
                }
                else{
                    // Store products of signed changes in [0,1] for the
                    // same moment bounds as a single squared level.
                    double change=delta[i]-after[i]*after[i];
                    for(int j=0;j<i;j++)
                        delta[target++]=.5+.5*change*(delta[j]-after[j]*after[j]);
                }
            }
            if(inputs>N){
                int kPair=N;
                for(int i=1;i<N;i++)for(int j=0;j<i;j++)delta[kPair++]=delta[i]*delta[j];
            }
            for(int i=0;i<delta.Length;i++){
                delta[i]-=Mean[i];
                Mean[i]+=k*delta[i];
                for(int j=0;j<=i;j++){
                    int at=Index(i,j);
                    Covariance[at]=(1-k)*(Covariance[at]+k*delta[i]*delta[j]);
                }
            }
        }

        // A small diagonal term keeps constant and redundant inputs
        // solvable. Never mix the ending values into the predictor matrix.
        double[] Factor(int width){
            var l=new double[width*(width+1)/2];
            for(int i=0;i<width;i++)for(int j=0;j<=i;j++){
                double v=Covariance[Index(i,j)];
                if(i==j)v+=Ridge;
                for(int t=0;t<j;t++)v-=l[Index(i,t)]*l[Index(j,t)];
                if(!SensoryTrace.Finite(v)||i==j&&v<=0)return null;
                l[Index(i,j)]=i==j?Math.Sqrt(v):v/l[Index(j,j)];
            }
            return l;
        }
        internal sealed class Estimate {
            internal readonly double[] Centre,Slopes;
            readonly int inputs;
            internal Estimate(double[] mean,int count){
                inputs=count;Centre=(double[])mean.Clone();Slopes=new double[(mean.Length-count)*count];
            }
            double End(double[] before,int need){
                double end=Centre[inputs+need];
                int offset=need*inputs;
                for(int j=0;j<N;j++)
                    end+=Slopes[offset+j]*(before[j]*before[j]-Centre[j]);
                if(inputs>N){
                    int k=N;
                    for(int i=1;i<N;i++)for(int j=0;j<i;j++,k++){
                        double product=(before[i]*before[i])*(before[j]*before[j]);
                        end+=Slopes[offset+k]*(product-Centre[k]);
                    }
                }
                return Life.Unit(end);
            }
            internal double Change(double[] before,int need){
                return before[need]*before[need]-End(before,need);
            }
            internal double JointChange(double[] before,int pair){
                return 2*End(before,pair)-1;
            }
            internal BodyDirections.Distribution Direction(double[] before,int pair){
                // Fit each indicator separately. Outside the observed
                // range the two bounded estimates may still sum above one.
                double same=End(before,2*pair),opposite=End(before,2*pair+1);
                double scale=Math.Max(1,same+opposite);
                return new BodyDirections.Distribution(same/scale,opposite/scale);
            }
        }
        internal Estimate Freeze(){
            if(Mass<.35)return null;
            var l=Factor(inputs);
            if(l==null)return null;
            var fit=new Estimate(Mean,inputs);
            for(int need=0;need<outputs;need++){
                int offset=need*inputs;
                for(int i=0;i<inputs;i++){
                    double v=Covariance[Index(inputs+need,i)];
                    for(int j=0;j<i;j++)v-=l[Index(i,j)]*fit.Slopes[offset+j];
                    fit.Slopes[offset+i]=v/l[Index(i,i)];
                }
                for(int i=inputs-1;i>=0;i--){
                    double v=fit.Slopes[offset+i];
                    for(int j=i+1;j<inputs;j++)v-=l[Index(j,i)]*fit.Slopes[offset+j];
                    fit.Slopes[offset+i]=v/l[Index(i,i)];
                }
            }
            return fit;
        }
        internal bool Valid(){
            int width=inputs+outputs;
            if(!(Mass>0&&Mass<=1)||Mean==null||Mean.Length!=width||
                Covariance==null||Covariance.Length!=width*(width+1)/2)return false;
            if(inputs>N){
                int k=N;
                for(int i=1;i<N;i++)for(int j=0;j<i;j++)
                    if(Math.Abs(Mean[k++]-Mean[i]*Mean[j]-Covariance[Index(i,j)])>Ridge)return false;
            }
            for(int i=0;i<width;i++){
                if(!(Mean[i]>=0&&Mean[i]<=1))return false;
                if(outputs==2*BodyCoupling.Pairs&&i>=inputs){
                    if(Math.Abs(Covariance[Index(i,i)]-Mean[i]*(1-Mean[i]))>Ridge)return false;
                    if((i-inputs)%2==1&&(Mean[i]+Mean[i-1]>1+Ridge||
                        Math.Abs(Covariance[Index(i,i-1)]+Mean[i]*Mean[i-1])>Ridge))return false;
                }
                for(int j=0;j<=i;j++){
                    double product=Covariance[Index(i,j)]+Mean[i]*Mean[j];
                    if(!(product>=Math.Max(0,Mean[i]+Mean[j]-1)-Ridge&&
                        product<=Math.Min(Mean[i],Mean[j])+Ridge))return false;
                }
            }
            return Factor(width)!=null;
        }
    }
    public sealed class BodyContext : BodyRegression
    {
        public BodyContext():base(false){}
    }

    // The pair moments start together. Never infer them from the older
    // seven-input fit, which lacks the corresponding third and fourth moments.
    public sealed class BodyProducts : BodyRegression
    {
        public BodyProducts():base(true){}
    }

    // Predict the product directly. Two individually unpredictable
    // directions can still have a predictable relationship.
    public sealed class BodyPairContext : BodyRegression
    {
        public BodyPairContext():base(true,BodyCoupling.Pairs){}
        public BodyDirectionContext Frequency;
    }

    // Pooled across cues. Equal initial weight per complete event,
    // independent of the credit used for the magnitude regression.
    public sealed class BodyDirectionContext : BodyRegression
    {
        public BodyDirectionContext():base(true,2*BodyCoupling.Pairs){}
    }
}
