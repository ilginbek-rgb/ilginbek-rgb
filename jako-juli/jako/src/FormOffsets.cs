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
        const int Q=FormSpread.Width;
        readonly double[][] second={new double[Q],new double[Q],new double[Q],new double[Q]};
        readonly double[] position=new double[3];
        internal readonly double[] Spread=new double[Q];
        internal double[] Contrast {get;private set;}
        internal double[] Outline {get;private set;}
        internal double[] CrossBands {get;private set;}
        internal double[] Detail {get;private set;}
        double[] contrastDelta;
        internal double ContrastChange(int direction,int index){
            return contrastDelta[direction*FormContrast.Width+index];
        }
        internal double Reach {get;private set;}
        internal void Observe(Color c,double[] graded,double u,double v){
            double x=2*u-1,y=2*v-1;
            position[0]+=x*x;position[1]+=y*y;position[2]+=x*y;
            FormSignal.AddColour(c,graded,u,v,Spread);
        }
        internal void Boundary(int direction,Color c,double x,double y){
            var v=edge[direction];
            FormSignal.AddColour(c,v,x,y,second[direction]);
            v[N]+=c.R/255.0;v[N+1]+=c.G/255.0;v[N+2]+=c.B/255.0;
        }
        static int Mean(int channel){return channel<B?channel:N+channel-B;}
        internal double Change(int direction,int index){return edge[direction][index];}
        internal double SpreadChange(int direction,int index){return second[direction][index];}

        // For each surviving pixel, (x+d)²-x² = 2dx+d² and
        // (x+d)y-xy = dy. The entering edge stays in place. Only
        // the first moments of the departing edge must be subtracted.
        void ShiftSpread(FormSignal view,int count,int axis,int i,double step,double meanX,
            double mean,double left,double right){
            var a=second[2*axis];var b=second[2*axis+1];
            for(int j=0;j<3;j++){
                int k=j*C+i;
                double diff=(a[k]-b[k])/count-position[j]*(left-right);
                a[k]=-diff;b[k]=diff;
                if(j!=axis&&j!=2)continue;
                int other=j==2?1-axis:axis;
                int m=B+other*C+i;
                double first=view.Graded[m]-.5+(2*(other==0?meanX:view.Raw[15])-1)*mean;
                double scale=2.0/count/(i<B?1:255);
                double low=first-(scale*edge[2*axis][m]-left);
                double high=first-(scale*edge[2*axis+1][m]-right);
                a[k]+=j==2?-step*low:step*(step*(mean-left)-2*low);
                b[k]+=j==2?step*high:step*(step*(mean-right)+2*high);
            }
        }

        // For each step remove the points that would leave the mask,
        // displace the surviving ones and keep the exposed edge in place.
        // Holes and disjoint patches have their own entering/leaving edges.
        internal void Finish(FormSignal view,int count,int width,int height,double meanX,FormContrast local){
            double[] cross,detail;
            Outline=local.Outline(out cross,out detail);CrossBands=cross;Detail=detail;
            Contrast=local.Finish(out contrastDelta);
            for(int j=0;j<3;j++){
                position[j]/=count;
                for(int i=0;i<C;i++){
                    int k=j*C+i;
                    double mean=i<B?view.Graded[i]:view.Raw[i];
                    Spread[k]=Life.Unit(.5+Spread[k]/count-position[j]*mean);
                }
            }
            for(int axis=0;axis<2;axis++){
                var low=edge[2*axis];var high=edge[2*axis+1];
                for(int i=0;i<C;i++){
                    int m=Mean(i);
                    double mean=i<B?view.Graded[i]:view.Raw[i];
                    double left=low[m]/count,right=high[m]/count;
                    double diff=left-right;
                    ShiftSpread(view,count,axis,i,2.0/(axis==0?width:height),meanX,mean,left,right);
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
            for(int direction=0;direction<4;direction++){
                var delta=edge[direction];var extra=second[direction];
                double length=0;
                for(int i=0;i<delta.Length;i++)
                    length+=(i>=B&&i<N?3:1)*delta[i]*delta[i];
                for(int i=0;i<Q;i++)length+=FormSpread.Weight(i)*extra[i]*extra[i];
                // Counting shared channel changes in full here keeps
                // this pruning bound conservative.
                if(Contrast!=null)for(int i=0;i<FormContrast.Width;i++){
                    double d=ContrastChange(direction,i);
                    length+=FormContrast.Weight*d*d;
                }
                Reach=Math.Max(Reach,Math.Sqrt(length));
            }
        }

        // Fit one fraction of a pixel to the differences of means,
        // another to the differences of positions. Each must improve
        // the evidence it did not fit. A neutral or unmeasured axis
        // cannot confirm a translation on its own.
        struct Fit {
            double power,cross,square;
            internal void Add(double difference,double step,double weight=1){
                power+=weight*step*step;cross+=weight*difference*step;square+=weight*difference*difference;
            }
            internal double Fraction {get{return power>1e-16?Life.Unit(cross/power):0;}}
            internal double Residual(double fraction){
                return Math.Max(0,square-fraction*(2*cross-fraction*power));
            }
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
            for(int direction=0;direction<4;direction++){
                var delta=edge[direction];
                var colour=new Fit();var position=new Fit();
                for(int i=0;i<B;i++)colour.Add(known.Graded[i]-current.Graded[i],delta[i]);
                for(int i=B;i<C;i++)colour.Add(known.Raw[i]-current.Raw[i],delta[Mean(i)]);
                for(int i=B;i<N;i++)position.Add(known.Graded[i]-current.Graded[i],delta[i]);
                double a=colour.Fraction,b=position.Fraction;
                double loss=shape+colour.Test(b)+3*position.Test(a);
                if(loss<best&&known.Spread!=null&&current.Spread!=null){
                    // This independent check never chooses a shift.
                    // Both fitted amounts must explain the spread.
                    var spread=new Fit();
                    for(int i=0;i<Q;i++)spread.Add(known.Spread[i]-current.Spread[i],
                        second[direction][i],FormSpread.Weight(i));
                    loss=Math.Max(loss,Math.Max(spread.Residual(a),spread.Residual(b)));
                }
                if(loss<best&&Contrast!=null&&known.Contrast!=null&&current.Contrast!=null){
                    int start=direction*FormContrast.Width;
                    loss=Math.Max(loss,Math.Max(
                        FormContrast.Squared(known.Contrast,current.Contrast,contrastDelta,start,a),
                        FormContrast.Squared(known.Contrast,current.Contrast,contrastDelta,start,b)));
                }
                best=Math.Min(best,loss);
            }
            // Translating pigments within a fixed mask cannot repair a
            // mismatch in the shape of the mask itself.
            return Math.Sqrt(Math.Max(best,known.ShapeSquared(current)));
        }
    }
}
