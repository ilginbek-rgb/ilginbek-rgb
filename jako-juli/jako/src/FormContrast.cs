using System;
using System.Drawing;

namespace Tunek
{
    // Signed change in horizontal colour contrast from the upper to
    // the lower half of each quadrant (the mixed Haar coefficient).
    // Only the 12 responses can survive a confirmed encounter.
    internal sealed class FormContrast {
        internal const int Width=12;
        // Average four quadrants, then give this high-frequency
        // comparison one fifth the squared weight of that average.
        internal const double Weight=.05;
        readonly int w,h;
        internal FormAxis Axis;
        readonly int[] area=new int[16];
        readonly int[] rgb=new int[5*48];
        internal FormContrast(int width,int height){w=width;h=height;}
        // Empty cells are evidence about the visible shape even when
        // they provide too little light to measure a colour contrast.
        internal double[] Outline(out double[] cross,out double[] detail){
            return FormOutline.Project(area,w*h,out cross,out detail);
        }
        internal void AddArea(int[] extra,int x,int y){
            Pool(0,x,y,default(Color),extra);
        }
        internal double[] OutlineWith(int[] extra,out double[] cross,out double[] detail){
            for(int k=0;k<16;k++)extra[k]+=area[k];
            return FormOutline.Project(extra,w*h,out cross,out detail);
        }

        // In units of a quarter pixel the four equal bins have integer
        // edges. Cells receive the exact overlap, including on odd grids.
        void Pool(int part,int x,int y,Color c,int[] extra=null){
            int x0=4*x,y0=4*y;
            for(int j=y0/h;j*h<y0+4;j++){
                int dy=Math.Min(y0+4,(j+1)*h)-Math.Max(y0,j*h);
                for(int i=x0/w;i*w<x0+4;i++){
                    int dx=Math.Min(x0+4,(i+1)*w)-Math.Max(x0,i*w);
                    int k=4*j+i,n=dx*dy;
                    if(extra!=null){extra[k]+=n;continue;}
                    if(part==0)area[k]+=n;
                    int p=48*part+3*k;
                    rgb[p]+=n*c.R;rgb[p+1]+=n*c.G;rgb[p+2]+=n*c.B;
                }
            }
        }
        // Each visible pixel sends colour to an adjacent visible cell.
        // On a missing neighbour it instead fills the exposed edge of
        // the opposite translation. Never read a hidden colour.
        internal void Add(int x,int y,Color c,bool left,bool right,bool up,bool down){
            Axis.Add(x,y);
            Pool(0,x,y,c);
            if(left)Pool(1,x-1,y,c);else Pool(2,x,y,c);
            if(right)Pool(2,x+1,y,c);else Pool(1,x,y,c);
            if(up)Pool(3,x,y-1,c);else Pool(4,x,y,c);
            if(down)Pool(4,x,y+1,c);else Pool(3,x,y,c);
        }
        // Use the same visible footprint for every translation. A
        // sparsely observed cell cannot speak for its whole quadrant.
        internal double[] Finish(out double[] changes){
            changes=null;
            for(int i=0;i<16;i++)if(2*area[i]<w*h)return null;
            var value=new double[Width];changes=new double[4*Width];
            for(int part=0;part<5;part++)for(int q=0;q<4;q++){
                int cell=2*(q%2)+8*(q/2);
                for(int i=0;i<3;i++){
                    int p=48*part+3*cell+i,k=3*q+i;
                    double contrast=(rgb[p]/(double)area[cell]-rgb[p+3]/(double)area[cell+1]
                        -rgb[p+12]/(double)area[cell+4]+rgb[p+15]/(double)area[cell+5])/(4*255);
                    // A signed response in [-.5,.5]. Its slope falls
                    // as contrast increases. The endpoints stay fixed.
                    double v=.5+contrast/(.5+Math.Abs(contrast));
                    if(part==0)value[k]=v;
                    else changes[(part-1)*Width+k]=v-value[k];
                }
            }
            return value;
        }
        // Count a shift common to all channels once, plus the squared
        // deviations from their mean. Use the same metric after a shift
        // estimated independently from colour and position.
        internal static double Squared(double[] known,double[] current,double[] changes=null,
            int offset=0,double fraction=0){
            double total=0;
            for(int i=0;i<Width;i+=3){
                double sum=0,square=0;
                for(int j=i;j<i+3;j++){
                    double d=known[j]-current[j];
                    if(changes!=null)d-=fraction*changes[offset+j];
                    sum+=d;square+=d*d;
                }
                total+=square-2*sum*sum/9;
            }
            return Weight*total;
        }
        internal static bool Valid(double[] values){
            if(values==null||values.Length!=Width)return false;
            foreach(double x in values)if(!(x>=0&&x<=1))return false;
            return true;
        }
    }
}
