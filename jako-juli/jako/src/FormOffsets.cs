using System;
using System.Drawing;

namespace Tunek
{
    // One possible displacement of pigment inside a fixed visible mask.
    // These are temporary differences of aggregate signals. No shifted
    // image, pixel coordinates or registration results go into memory.
    internal sealed class FormOffsets
    {
        const int B=FormSignal.Bins,C=FormSignal.Channels,N=FormSignal.Width;
        // Opposite edges are paired (-x, +x, -y, +y). Reuse the edge
        // arrays for the four responses after the surface is complete.
        readonly double[][] edge={new double[N+3],new double[N+3],new double[N+3],new double[N+3]};
        internal double Reach {get;private set;}
        internal void Boundary(int direction,Color c,double x,double y){
            var v=edge[direction];
            FormSignal.AddColour(c,v,x,y);
            v[N]+=c.R/255.0;v[N+1]+=c.G/255.0;v[N+2]+=c.B/255.0;
        }
        static int Mean(int channel){return channel<B?channel:N+channel-B;}
        internal double Change(int direction,int index){return edge[direction][index];}

        // For each step remove the points that would leave the mask,
        // displace the surviving ones and keep the exposed edge in place.
        // Holes and disjoint patches have their own entering/leaving edges.
        internal void Finish(FormSignal view,int count,int width,int height,double meanX){
            for(int axis=0;axis<2;axis++){
                var low=edge[2*axis];var high=edge[2*axis+1];
                for(int i=0;i<C;i++){
                    int m=Mean(i);
                    double mean=i<B?view.Graded[i]:view.Raw[i];
                    double left=low[m]/count,right=high[m]/count;
                    double diff=left-right;
                    for(int j=0;j<2;j++){
                        int k=B+j*C+i;
                        double step=j!=axis?0:1.0/(j==0?width:height);
                        double origin=j==0?meanX:view.Raw[15];
                        double delta=(low[k]-high[k])/(i<B?count:255.0*count)-origin*diff;
                        // Stored moments are twice the covariance plus .5.
                        low[k]=-2*(delta+step*(mean-left));
                        high[k]=2*(delta+step*(mean-right));
                    }
                    low[m]=-diff;high[m]=diff;
                }
            }
            // The two fitted fractions are bounded by one. No candidate
            // can improve its distance by more than this full step.
            foreach(var delta in edge){
                double length=0;
                for(int i=0;i<delta.Length;i++)
                    length+=(i>=B&&i<N?3:1)*delta[i]*delta[i];
                Reach=Math.Max(Reach,Math.Sqrt(length));
            }
        }

        // Fit one fraction of a pixel to the differences of means,
        // another to the differences of positions. Each must improve
        // the evidence it did not fit. A neutral or unmeasured axis
        // cannot confirm a translation on its own.
        struct Fit {
            double power,cross,square;
            internal void Add(double difference,double step){
                power+=step*step;cross+=difference*step;square+=difference*difference;
            }
            internal double Fraction {get{return power>1e-16?Life.Unit(cross/power):0;}}
            internal double Test(double fraction){
                double gain=fraction*(2*cross-fraction*power);
                return gain>1e-16?Math.Max(0,square-gain):double.PositiveInfinity;
            }
        }
        internal double Distance(FormSignal known,FormSignal current){
            if(known.Graded==null||current.Graded==null)return double.PositiveInfinity;
            double shape=0;
            for(int i=C;i<18;i++){
                double d=known.Raw[i]-current.Raw[i];shape+=d*d;
            }
            double best=double.PositiveInfinity;
            foreach(var delta in edge){
                var colour=new Fit();var position=new Fit();
                for(int i=0;i<B;i++)colour.Add(known.Graded[i]-current.Graded[i],delta[i]);
                for(int i=B;i<C;i++)colour.Add(known.Raw[i]-current.Raw[i],delta[Mean(i)]);
                for(int i=B;i<N;i++)position.Add(known.Graded[i]-current.Graded[i],delta[i]);
                double loss=colour.Test(position.Fraction)+3*position.Test(colour.Fraction);
                best=Math.Min(best,loss);
            }
            return Math.Sqrt(shape+best);
        }
    }
}
