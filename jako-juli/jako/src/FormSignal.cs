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
        internal readonly double[] Raw,Graded,Spread,Contrast,Outline,CrossBands,Detail,Axis;
        internal FormSignal(double[] raw,double[] graded,double[] spread=null,double[] contrast=null,
            double[] outline=null,double[] crossBands=null,double[] detail=null,double[] axis=null){
            Raw=raw;Graded=graded;Spread=spread;Contrast=contrast;Outline=outline;
            CrossBands=outline==null?null:crossBands;
            Detail=CrossBands==null?null:detail;
            Axis=Detail==null?null:axis;
        }
        internal double ShapeSquared(FormSignal other){
            return Math.Max(GridSquared(other),FormAxis.Squared(Axis,other.Axis));
        }
        internal double GridSquared(FormSignal other){
            return FormOutline.Squared(Outline,other.Outline,CrossBands,other.CrossBands,Detail,other.Detail);
        }
        static void Vote(double[] bins,int channel,double weight,double u,double v,double[] spread){
            bins[channel]+=weight;
            bins[Bins+channel]+=u*weight;
            bins[Bins+Channels+channel]+=v*weight;
            if(spread!=null)FormSpread.Add(spread,channel,weight,u,v);
        }
        internal static void AddColour(Color c,double[] bins,double u,double v,double[] spread=null){
            if(spread!=null){
                FormSpread.Add(spread,Bins,c.R/255.0,u,v);
                FormSpread.Add(spread,Bins+1,c.G/255.0,u,v);
                FormSpread.Add(spread,Bins+2,c.B/255.0,u,v);
            }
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
                Vote(bins,lower,1-hueWeight-right,u,v,spread);
                if(lower<3)Vote(bins,lower+1,right,u,v,spread);
            }
            if(hueWeight>0){
                double hue=c.GetHue()/60.0-.5;
                if(hue<0)hue+=6;
                int left=(int)hue;
                double right=hueWeight*(hue-left);
                Vote(bins,4+left,hueWeight-right,u,v,spread);
                Vote(bins,4+(left+1)%6,right,u,v,spread);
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
                other.Graded!=null&&Graded.SequenceEqual(other.Graded))&&
                (Spread==null?other.Spread==null:other.Spread!=null&&Spread.SequenceEqual(other.Spread))&&
                (Contrast==null?other.Contrast==null:other.Contrast!=null&&Contrast.SequenceEqual(other.Contrast))&&
                (Outline==null?other.Outline==null:other.Outline!=null&&Outline.SequenceEqual(other.Outline))&&
                (CrossBands==null?other.CrossBands==null:other.CrossBands!=null&&CrossBands.SequenceEqual(other.CrossBands))&&
                (Detail==null?other.Detail==null:other.Detail!=null&&Detail.SequenceEqual(other.Detail))&&
                (Axis==null?other.Axis==null:other.Axis!=null&&Axis.SequenceEqual(other.Axis));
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
            // Both measurements use the same pixels. Require agreement
            // in each without charging twice for a small displacement.
            if(Spread!=null&&other.Spread!=null){
                double extra=0;
                for(int i=0;i<Spread.Length;i++){
                    double d=Spread[i]-other.Spread[i];
                    extra+=FormSpread.Weight(i)*d*d;
                }
                sum=Math.Max(sum,extra);
            }
            if(Contrast!=null&&other.Contrast!=null)
                sum=Math.Max(sum,FormContrast.Squared(Contrast,other.Contrast));
            return Math.Sqrt(Math.Max(sum,ShapeSquared(other)));
        }
        // Never reconstruct a graded histogram from a stored average.
        // Old observations contribute to the old profile only.
        internal static FormSignal Average(IList<FormSignal> views){
            var raw=new double[18];var graded=new double[Width];
            var spread=new double[FormSpread.Width];
            var contrast=new double[FormContrast.Width];
            var outline=new double[FormOutline.Width];
            var cross=new double[FormOutline.CrossWidth];
            var detail=new double[FormOutline.DetailWidth];var axis=new double[2];
            foreach(var view in views){
                for(int i=0;i<18;i++)raw[i]+=view.Raw[i];
                if(view.Graded==null)graded=null;
                if(graded!=null)for(int i=0;i<Width;i++)graded[i]+=view.Graded[i];
                if(view.Spread==null)spread=null;
                if(spread!=null)for(int i=0;i<spread.Length;i++)spread[i]+=view.Spread[i];
                if(view.Contrast==null)contrast=null;
                if(contrast!=null)for(int i=0;i<contrast.Length;i++)contrast[i]+=view.Contrast[i];
                if(view.Axis==null)axis=null;
                if(axis!=null){axis[0]+=view.Axis[0];axis[1]+=view.Axis[1];}
                if(view.Detail==null)detail=null;
                if(detail!=null)for(int i=0;i<detail.Length;i++)detail[i]+=view.Detail[i];
                if(view.CrossBands==null)cross=null;
                if(cross!=null)for(int i=0;i<cross.Length;i++)cross[i]+=view.CrossBands[i];
                if(view.Outline==null)outline=null;
                if(outline!=null)for(int i=0;i<outline.Length;i++)outline[i]+=view.Outline[i];
            }
            for(int i=0;i<18;i++)raw[i]/=views.Count;
            if(graded!=null)for(int i=0;i<Width;i++)graded[i]/=views.Count;
            if(spread!=null)for(int i=0;i<spread.Length;i++)spread[i]/=views.Count;
            if(contrast!=null)for(int i=0;i<contrast.Length;i++)contrast[i]/=views.Count;
            if(outline!=null)for(int i=0;i<outline.Length;i++)outline[i]/=views.Count;
            if(cross!=null)for(int i=0;i<cross.Length;i++)cross[i]/=views.Count;
            if(detail!=null)for(int i=0;i<detail.Length;i++)detail[i]/=views.Count;
            if(axis!=null){axis[0]/=views.Count;axis[1]/=views.Count;}
            return new FormSignal(raw,graded,spread,contrast,outline,cross,detail,axis);
        }
    }
}
