using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    // One surface, two ways to pool the same lit pixels. The original
    // histogram is required for memories without the second measurement.
    // The last eight entries always use the original RGB and shape cues.
    internal struct FormSignal
    {
        // Ten colour responses and the horizontal and vertical moments
        // of those ten responses and the three original colour channels.
        internal const int Bins=10,Channels=Bins+3,Width=Bins+2*Channels;
        internal readonly double[] Raw,Graded;
        internal FormSignal(double[] raw,double[] graded){
            Raw=raw;Graded=graded;
        }
        static void Vote(double[] bins,int channel,double weight,double u,double v){
            bins[channel]+=weight;
            bins[Bins+channel]+=u*weight;
            bins[Bins+Channels+channel]+=v*weight;
        }
        internal static void AddColour(Color c,double[] bins,double u,double v){
            bins[2*Bins]+=u*c.R;bins[2*Bins+1]+=u*c.G;bins[2*Bins+2]+=u*c.B;
            bins[2*Bins+Channels]+=v*c.R;bins[2*Bins+Channels+1]+=v*c.G;bins[2*Bins+Channels+2]+=v*c.B;
            int hi=Math.Max(c.R,Math.Max(c.G,c.B)),lo=Math.Min(c.R,Math.Min(c.G,c.B));
            // Crossfade around the old 28/29 chroma boundary. The widths
            // are in 8-bit RGB units and are not receptor measurements.
            double hueWeight=Life.Unit((hi-lo-16.5)/24);
            if(hueWeight<1){
                double light=Math.Max(0,Math.Min(3,(c.R+c.G+c.B)/192.0-.5));
                int lower=(int)light;
                double right=(1-hueWeight)*(light-lower);
                Vote(bins,lower,1-hueWeight-right,u,v);
                if(lower<3)Vote(bins,lower+1,right,u,v);
            }
            if(hueWeight>0){
                double hue=c.GetHue()/60.0-.5;
                if(hue<0)hue+=6;
                int left=(int)hue;
                double right=hueWeight*(hue-left);
                Vote(bins,4+left,hueWeight-right,u,v);
                Vote(bins,4+(left+1)%6,right,u,v);
            }
        }
        // Centre on the observed footprint. A uniform additive cast
        // cancels out of the three RGB moments even for a partial view.
        internal static void Finish(double[] bins,double[] raw,int n,double meanX){
            for(int i=0;i<Bins;i++)bins[i]/=n;
            for(int j=0;j<2;j++){
                double location=j==0?meanX:raw[15];
                for(int i=0;i<Channels;i++){
                    int k=Bins+j*Channels+i;
                    double mean=i<Bins?bins[i]:raw[i];
                    double covariance=bins[k]/(i<Bins?n:255.0*n)-location*mean;
                    bins[k]=Life.Unit(.5+2*covariance);
                }
            }
        }
        internal bool Same(FormSignal other){
            return Raw.SequenceEqual(other.Raw)&&(Graded==null?other.Graded==null:
                other.Graded!=null&&Graded.SequenceEqual(other.Graded));
        }
        internal double Distance(FormSignal other){
            if(Graded==null||other.Graded==null)return VisualUnit.Distance(Raw,other.Raw);
            double sum=0;
            for(int i=0;i<10;i++){double d=Graded[i]-other.Graded[i];sum+=d*d;}
            // A uniform unit square has coordinate variance 1/12.
            // Squared contrast in its two linear modes is 12 times
            // squared covariance. Stored values are .5 + 2*covariance.
            for(int i=Bins;i<Width;i++){double d=Graded[i]-other.Graded[i];sum+=3*d*d;}
            for(int i=10;i<18;i++){double d=Raw[i]-other.Raw[i];sum+=d*d;}
            return Math.Sqrt(sum);
        }
        // Never reconstruct a graded histogram from a stored average.
        // Old observations contribute to the old profile only.
        internal static FormSignal Average(IList<FormSignal> views){
            var raw=new double[18];var graded=new double[Width];
            foreach(var view in views){
                for(int i=0;i<18;i++)raw[i]+=view.Raw[i];
                if(view.Graded==null)graded=null;
                if(graded!=null)for(int i=0;i<Width;i++)graded[i]+=view.Graded[i];
            }
            for(int i=0;i<18;i++)raw[i]/=views.Count;
            if(graded!=null)for(int i=0;i<Width;i++)graded[i]/=views.Count;
            return new FormSignal(raw,graded);
        }
    }
}
