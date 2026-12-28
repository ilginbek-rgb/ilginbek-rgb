using System;

namespace Tunek
{
    // Transient retinotopic activity. Missing rays never count as black objects.
    // No category, attention target, scene name or motor instruction is an input.
    internal sealed class SpatialVision
    {
        internal const int Columns=40,Rows=23,Count=Columns*Rows;
        internal readonly float[] Light=new float[Count],RedGreen=new float[Count],BlueYellow=new float[Count],
            On=new float[Count],Off=new float[Count],Boundary=new float[Count],Nearness=new float[Count];
        readonly float[] baseline=new float[Count];
        readonly bool[] measured=new bool[Count];
        internal int Active {get;private set;}
        internal SpatialFrame Last {get;private set;}
        internal void Reset(){
            Last=null;Active=0;
            foreach(var a in new[]{Light,RedGreen,BlueYellow,On,Off,Boundary,Nearness,baseline})Array.Clear(a,0,a.Length);
            Array.Clear(measured,0,Count);
        }
        internal bool Receive(SpatialFrame frame,DateTime now){
            if(frame==null||!frame.Current(now)||Last!=null&&frame.At<=Last.At)return false;
            double dt=Last==null?0:(frame.At-Last.At).TotalSeconds;
            bool continuous=dt>0&&dt<.75;
            float adapt=(float)(1-Math.Exp(-dt/.38));
            Active=0;
            for(int i=0;i<Count;i++){
                int x0=(i%Columns)*8,y0=(i/Columns)*8,n=0,r=0,g=0,b=0,near=0;
                double proximity=0;
                for(int y=y0;y<Math.Min(y0+8,SpatialFrame.H);y++)for(int x=x0;x<x0+8;x++){
                    int k=y*SpatialFrame.W+x;
                    if(frame.Source[k]==0)continue;
                    int p=4*k;b+=frame.Bgr[p];g+=frame.Bgr[p+1];r+=frame.Bgr[p+2];n++;
                    if(frame.Distance[k]>0){near++;proximity+=1/(1+frame.Distance[k]);}
                }
                bool previous=continuous&&measured[i];
                measured[i]=n>0;
                if(n==0){
                    Light[i]=RedGreen[i]=BlueYellow[i]=On[i]=Off[i]=Nearness[i]=baseline[i]=0;
                    continue;
                }
                Active++;
                float scale=1/(255f*n);
                // Only the preceding light level was present during the elapsed interval.
                if(previous)baseline[i]+=adapt*(Light[i]-baseline[i]);
                Light[i]=(.299f*r+.587f*g+.114f*b)*scale;
                RedGreen[i]=(r-g)*scale;BlueYellow[i]=(b-.5f*(r+g))*scale;
                Nearness[i]=near>0?(float)(proximity/near):0;
                if(!previous)baseline[i]=Light[i];
                float d=Light[i]-baseline[i];On[i]=Math.Max(0,d);Off[i]=Math.Max(0,-d);
            }
            for(int i=0;i<Count;i++){
                int x=i%Columns,y=i/Columns;
                Boundary[i]=!measured[i]?0:Math.Max(Math.Max(x>0?Contrast(i,i-1):0,x<Columns-1?Contrast(i,i+1):0),
                    Math.Max(y>0?Contrast(i,i-Columns):0,y<Rows-1?Contrast(i,i+Columns):0));
            }
            // Publish precisely the sample just transduced, only after completion.
            Last=frame;return true;
        }
        float Contrast(int i,int j){
            if(!measured[j])return 0;
            return Math.Max(Math.Abs(Light[i]-Light[j]),.5f*Math.Max(Math.Abs(RedGreen[i]-RedGreen[j]),Math.Abs(BlueYellow[i]-BlueYellow[j])));
        }
    }
}
