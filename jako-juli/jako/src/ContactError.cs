using System;

namespace Tunek
{
    // Error statistics for a single body site (or the visual motion input).
    // The three components correspond to slow, intermediate and fast input.
    // Only completed encounters contribute, independently for each profile.
    public sealed class ContactError
    {
        public double[] Recent=new double[3],Magnitude=new double[3],Support=new double[3];

        internal double Gain(int band,double active,double residual,double step,double baseline){
            double share=step*active;
            if(share<=0)return baseline;

            // Compare against the previous signed error and the slower
            // absolute error trace before incorporating the new result.
            double previous=Recent[band],usual=Magnitude[band];
            double energy=residual*residual,noise=usual*usual;
            double gain=baseline;
            if(energy>0){
                // Both ratios are scale-free and bounded. A single unusually
                // large miss is weak evidence. Same-direction errors must
                // exceed the local background to increase plasticity.
                double agreement=2*Math.Max(0,residual*previous-noise)/(energy+previous*previous+2*noise);
                double surprise=energy/(energy+noise);
                gain*=1+Support[band]*(3*agreement-.5*surprise);
            }
            Recent[band]+=active*(residual-previous);
            Magnitude[band]+=share*(Math.Abs(residual)-usual);
            Support[band]+=share*(1-Support[band]);
            // With normalized activations, the three updates together can
            // close at most half the prediction error in one encounter.
            return Math.Min(.5,gain);
        }

        internal bool Valid(double slow,double middle,double fast){
            if(Recent==null||Magnitude==null||Support==null||
                Recent.Length!=3||Magnitude.Length!=3||Support.Length!=3)return false;
            for(int i=0;i<3;i++){
                double available=i==0?slow:i==1?middle:fast;
                if(!(Support[i]>=0&&Support[i]<=1&&Support[i]<=available+1e-10&&
                    Math.Abs(Recent[i])<=2+1e-10&&Magnitude[i]>=0&&Magnitude[i]<=2*Support[i]+1e-10))return false;
                if(Support[i]==0&&(Recent[i]!=0||Magnitude[i]!=0))return false;
            }
            return true;
        }
    }
}
