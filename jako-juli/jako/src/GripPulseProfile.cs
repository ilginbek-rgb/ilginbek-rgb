using System;

namespace Tunek
{
    // One short-lived filter per continuous grip, shared by all eight toes.
    // The target is a later measured load. No motor or reward connection.
    internal sealed class GripPulseProfile
    {
        internal const int Knots=5;
        // The reference itself adapts during a grip. Its recent errors
        // change faster than the evidence for trusting the correction.
        const double RetainMiss=.5;
        const int Toes=GripRelay.Toes,Denominator=2*PlantarAfferents.WindowMs;
        internal struct Trial {
            internal bool Distinct,CountDistinct;
            internal long Prior;
            internal double Weight,FirstFoot,Error,FilterError,CountError;
        }

        // Index t denotes the tick from t to t+1 ms. Split a pulse at
        // its centre between two neighbours with exact integer weights.
        internal static void Add(int[] profile,int toe,int t){
            int phase=(2*t+1)*(Knots-1),slot=toe*Knots+phase/Denominator;
            int right=phase%Denominator;
            profile[slot]+=Denominator-right;
            profile[slot+1]+=right;
        }

        readonly double[,] rows=new double[Toes,Knots],gram=new double[Knots,Knots],lower=new double[Knots,Knots];
        readonly double[] rhs=new double[Knots],gain=new double[Knots];
        readonly double[] filtered=new double[Toes],reference=new double[Toes];
        // Tying all five gains gives a matched control that only sees
        // the total count, with a penalty of Knots times gain squared.
        readonly double[] total=new double[Toes],byCount=new double[Toes];
        double xx,xy,countWeight;
        long examples;
        GripForecast.Fit blend,countBlend;
        Trial issued;
        internal void Clear(){
            examples=0;xx=xy=0;blend=countBlend=default(GripForecast.Fit);
            Array.Clear(gram,0,gram.Length);Array.Clear(rhs,0,rhs.Length);Array.Clear(gain,0,gain.Length);
        }

        // The small Gram matrix plus an identity penalty is positive
        // definite, including when some knots have never been active.
        void Solve(){
            for(int i=0;i<Knots;i++){
                for(int j=0;j<=i;j++){
                    double a=gram[i,j];
                    for(int k=0;k<j;k++)a-=lower[i,k]*lower[j,k];
                    lower[i,j]=i==j?Math.Sqrt(a+1):a/lower[j,j];
                }
                double v=rhs[i];
                for(int j=0;j<i;j++)v-=lower[i,j]*gain[j];
                gain[i]=v/lower[i,i];
            }
            for(int i=Knots-1;i>=0;i--){
                for(int j=i+1;j<Knots;j++)gain[i]-=lower[j,i]*gain[j];
                gain[i]/=lower[i,i];
            }
        }

        internal void Issue(int[] profile,double[] baseline){
            issued=new Trial{Prior=examples};
            Array.Clear(total,0,total.Length);
            for(int j=0;j<Knots;j++){
                double sum=0;
                for(int i=0;i<Toes;i++)sum+=profile[i*Knots+j];
                for(int i=0;i<Toes;i++){
                    double x=profile[i*Knots+j]-sum/Toes;
                    total[i]+=x;
                    rows[i,j]=x/Denominator;issued.Distinct|=x!=0;
                }
            }
            if(issued.Distinct){
                Solve();
                issued.Weight=blend.Solve(preferBaseline:true).Fast;
            }
            double mass=0,countMass=0;
            countWeight=countBlend.Solve(preferBaseline:true).Fast;
            for(int i=0;i<Toes;i++){
                // Sum exact fixed-point weights before conversion. Equal
                // counts must leave the count-only clock untouched.
                total[i]/=Denominator;issued.CountDistinct|=total[i]!=0;
                double value=reference[i]=baseline[i];
                for(int j=0;j<Knots;j++)value+=rows[i,j]*gain[j];
                filtered[i]=Math.Max(0,value);mass+=filtered[i];
                byCount[i]=Math.Max(0,reference[i]+total[i]*xy/(xx+Knots));countMass+=byCount[i];
            }
            // Centring gives zero total correction. Clipping can only
            // increase mass. Quiet or common inputs keep the reference.
            for(int i=0;i<Toes;i++){
                filtered[i]=issued.Distinct?filtered[i]/mass:reference[i];
                byCount[i]=issued.CountDistinct?byCount[i]/countMass:reference[i];
                if(i<Toes/2)issued.FirstFoot+=Estimate(i);
            }
        }
        internal double Estimate(int i){
            return reference[i]+issued.Weight*(filtered[i]-reference[i]);
        }

        internal Trial Score(double[] pads){
            var t=issued;
            var comparison=new GripForecast.Fit();var control=new GripForecast.Fit();
            if(t.CountDistinct){xx*=RetainMiss;xy*=RetainMiss;}
            if(t.Distinct){
                for(int i=0;i<Knots;i++){
                    rhs[i]*=RetainMiss;
                    for(int j=0;j<=i;j++)gram[i,j]*=RetainMiss;
                }
            }
            for(int i=0;i<Toes;i++){
                double y=GripRelay.Share(pads,i);
                t.Error+=.5*Math.Abs(y-Estimate(i));
                t.FilterError+=.5*Math.Abs(y-filtered[i]);
                t.CountError+=.5*Math.Abs(y-reference[i]-countWeight*(byCount[i]-reference[i]));
                if(!t.Distinct)continue;
                double miss=y-reference[i];
                if(t.CountDistinct){
                    xx+=total[i]*total[i];xy+=total[i]*miss;
                    control.Include(byCount[i]-reference[i],0,miss);
                }
                for(int j=0;j<Knots;j++){
                    rhs[j]+=rows[i,j]*miss;
                    for(int k=0;k<=j;k++)gram[j,k]+=rows[i,j]*rows[i,k];
                }
                comparison.Include(filtered[i]-reference[i],0,miss);
            }
            if(t.Distinct){
                if(examples<long.MaxValue)examples++;
                blend.Learn(comparison);
                if(t.CountDistinct)countBlend.Learn(control);
            }
            return t;
        }
    }
}
