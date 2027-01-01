using System;
using System.Xml.Serialization;

namespace Tunek
{
    // Pooled across all cues. A different need can already predict a
    // change in this one. Keep centered moments of the squared levels,
    // never a list of episodes or their sounds, faces or choices.
    public sealed class BodyContext
    {
        const int N=BodyOutcomes.Size,Width=2*N,Entries=Width*(Width+1)/2;
        const double Ridge=1e-10;
        [XmlAttribute] public double Mass;
        public double[] Mean=new double[Width],Covariance=new double[Entries];

        static int Index(int row,int column){return row*(row+1)/2+column;}
        internal void Learn(double[] before,double[] after,double rate){
            Mass+=rate*(1-Mass);
            double k=rate/Mass;
            var delta=new double[Width];
            for(int i=0;i<Width;i++){
                double level=i<N?before[i]:after[i-N];
                delta[i]=level*level-Mean[i];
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
            internal readonly double[] Centre,Slopes=new double[N*N];
            internal Estimate(double[] mean){Centre=(double[])mean.Clone();}
            internal double Change(double[] before,int need){
                double end=Centre[N+need];
                for(int j=0;j<N;j++)
                    end+=Slopes[need*N+j]*(before[j]*before[j]-Centre[j]);
                return before[need]*before[need]-Life.Unit(end);
            }
        }
        internal Estimate Freeze(){
            if(Mass<.35)return null;
            var l=Factor(N);
            if(l==null)return null;
            var fit=new Estimate(Mean);
            for(int need=0;need<N;need++){
                int offset=need*N;
                for(int i=0;i<N;i++){
                    double v=Covariance[Index(N+need,i)];
                    for(int j=0;j<i;j++)v-=l[Index(i,j)]*fit.Slopes[offset+j];
                    fit.Slopes[offset+i]=v/l[Index(i,i)];
                }
                for(int i=N-1;i>=0;i--){
                    double v=fit.Slopes[offset+i];
                    for(int j=i+1;j<N;j++)v-=l[Index(j,i)]*fit.Slopes[offset+j];
                    fit.Slopes[offset+i]=v/l[Index(i,i)];
                }
            }
            return fit;
        }
        internal bool Valid(){
            if(!(Mass>0&&Mass<=1)||Mean==null||Mean.Length!=Width||
                Covariance==null||Covariance.Length!=Entries)return false;
            for(int i=0;i<Width;i++){
                if(!(Mean[i]>=0&&Mean[i]<=1))return false;
                for(int j=0;j<=i;j++){
                    double product=Covariance[Index(i,j)]+Mean[i]*Mean[j];
                    if(!(product>=Math.Max(0,Mean[i]+Mean[j]-1)-Ridge&&
                        product<=Math.Min(Mean[i],Mean[j])+Ridge))return false;
                }
            }
            return Factor(Width)!=null;
        }
    }
}
