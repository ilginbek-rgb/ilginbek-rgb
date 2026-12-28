using System;

namespace Tunek
{
    // A natural cubic with a fixed lift of zero at the two grips. The active
    // knots lie on lower or upper bounds. Between them the spline minimizes
    // integrated squared second derivative in the horizontal coordinate.
    // The full body's swept geometry must still be checked after retiming.
    internal sealed class ClearanceSpline
    {
        // Bound planning work when the constraints are too dense or conflict.
        // Each iteration inserts or releases at most one interior knot.
        const int Limit=48;
        readonly int[] knot=new int[Limit+2];
        readonly double[] value=new double[Limit+2],second=new double[Limit+2],upperBand=new double[Limit+2];
        int last;

        internal bool Fit(double[] floor,double[] ceiling){
            if(floor==null||ceiling==null||floor.Length<2||floor.Length!=ceiling.Length)return false;
            last=1;
            knot[0]=0;knot[1]=floor.Length-1;
            value[0]=value[1]=0;
            for(int i=0;i<floor.Length;i++){
                if(!(floor[i]<=ceiling[i])||double.IsInfinity(floor[i])||double.IsInfinity(ceiling[i]))return false;
                if((i==0||i==knot[1])&&(floor[i]>0||ceiling[i]<0))return false;
            }
            for(int pass=0;pass<Limit;pass++){
                Solve();
                // A lower support can only push up. An upper one can only
                // push down. The jump of the third derivative gives its load.
                int remove=0;
                double worst=1e-10;
                for(int i=1;i<last;i++){
                    int sample=knot[i];
                    if(floor[sample]==ceiling[sample])continue;
                    double load=(second[i+1]-second[i])/(knot[i+1]-sample)-
                                (second[i]-second[i-1])/(sample-knot[i-1]);
                    double wrong=value[i]==floor[sample]?-load:load;
                    if(wrong>worst){worst=wrong;remove=i;}
                }
                if(remove!=0){
                    for(int i=remove;i<last;i++){knot[i]=knot[i+1];value[i]=value[i+1];}
                    last--;continue;
                }
                // Add only the largest violation, then solve again. Clipping
                // each sample independently would put corners back in the path.
                double error=.001,bound=0;
                int add=0,place=0;
                for(int i=1;i<=last;i++){
                    for(int s=knot[i-1]+1;s<knot[i];s++){
                        double y=Sample(s,i);
                        if(double.IsNaN(y)||double.IsInfinity(y))return false;
                        double edge=Math.Max(floor[s],Math.Min(ceiling[s],y));
                        double difference=Math.Abs(edge-y);
                        if(difference>error){error=difference;add=s;place=i;bound=edge;}
                    }
                }
                if(add==0)return true;
                for(int i=last;i>=place;i--){knot[i+1]=knot[i];value[i+1]=value[i];}
                knot[place]=add;value[place]=bound;last++;
            }
            return false;
        }
        // Tridiagonal system for the curvature at each active knot.
        void Solve(){
            second[0]=second[last]=0;
            for(int i=1;i<last;i++){
                double a=knot[i]-knot[i-1],b=knot[i+1]-knot[i];
                double d=2*(a+b)-a*upperBand[i-1];
                double change=(value[i+1]-value[i])/b-(value[i]-value[i-1])/a;
                upperBand[i]=b/d;
                second[i]=(6*change-a*second[i-1])/d;
            }
            for(int i=last-1;i>0;i--)second[i]-=upperBand[i]*second[i+1];
        }
        internal double At(double x){
            int i=1;
            while(i<last&&x>knot[i])i++;
            return Sample(x,i);
        }
        double Sample(double x,int i){
            double h=knot[i]-knot[i-1],b=(x-knot[i-1])/h,a=1-b;
            return a*value[i-1]+b*value[i]+(a*(a*a-1)*second[i-1]+b*(b*b-1)*second[i])*h*h/6;
        }
    }
}
