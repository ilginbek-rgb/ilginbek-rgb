using System;

namespace Tunek
{
    // Test whether a single signed change of scale accounts for both face
    // regions. This control knows neither the sound nor the suggested lag.
    internal struct FaceContrast
    {
        // Keep only the strongest jump-and-return per half. A pair
        // must have disjoint triplets, including both neighbouring
        // exposures. Each must outweigh all remaining reference changes.
        internal struct Transients
        {
            int early,late;
            double firstPower,secondPower;
            internal double First,Second;
            internal int Count {get;private set;}
            internal void Add(int index,double at,double middle,double power){
                if(at<=middle){
                    if(power>firstPower){firstPower=power;early=index;First=at;}
                }else if(power>secondPower){secondPower=power;late=index;Second=at;}
            }
            internal void Select(double total){
                if(Math.Max(firstPower,secondPower)>.8*total){
                    if(secondPower>firstPower)First=Second;
                    Count=1;Second=double.NaN;
                    return;
                }
                double both=firstPower+secondPower;
                Count=late-early>=3&&both>.8*total&&Math.Min(firstPower,secondPower)>total-both?2:0;
            }
        }

        struct Portion
        {
            double xx,rr,xr,first,last,meanX,meanR,minX,maxX,minR,maxR;
            double meanT,tt,xt,rt;
            int frames;

            // Centred sums compare displacements over the whole portion.
            // Adjacent differences alone amplify quantisation noise and
            // count an intermediate frame at both ends of a difference.
            internal void Add(double at,double x,double r){
                if(frames==0){first=at;minX=maxX=x;minR=maxR=r;}
                last=at;
                minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);
                minR=Math.Min(minR,r);maxR=Math.Max(maxR,r);
                double dx=x-meanX,dr=r-meanR,dt=(at-first)-meanT;
                frames++;
                meanX+=dx/frames;meanR+=dr/frames;meanT+=dt/frames;
                tt+=dt*((at-first)-meanT);xt+=dt*(x-meanX);rt+=dt*(r-meanR);
                xx+=dx*(x-meanX);rr+=dr*(r-meanR);xr+=dx*(r-meanR);
            }

            const double MouthSpan=.035,ReferenceSpan=.010;
            bool Covered {get{return frames>=4&&last-first>=.4-SensoryTrace.TimeTolerance;}}
            internal bool Measured {
                get{return Covered&&maxX-minX>=MouthSpan&&maxR-minR>=ReferenceSpan;}
            }

            // Removing the point farthest from the mean leaves the smallest
            // centred sum of squares. Recentring costs n/(n-1) times its
            // squared deviation. Neither an isolated flash nor a long run
            // of small fluctuations can replace a measured excursion.
            double MaximumLoss(double low,double high,double mean){
                double d=Math.Max(high-mean,mean-low);
                return frames*d*d/(frames-1);
            }
            double Retained(double low,double high,double mean,double sum){
                // The mean of (x-low)*(high-x) vanishes for a signal
                // alternating between two levels, even with many frames.
                // Require at least half the interior variation of a
                // uniform sweep between the observed extrema.
                double inside=(mean-low)*(high-mean)-sum/frames;
                if(12*inside<(high-low)*(high-low))return 0;
                return 1-MaximumLoss(low,high,mean)/sum;
            }
            // Changes of the reference baseline do not contribute any
            // covariance. Each uninterrupted piece has its own mean. The
            // leverage of one exposure is confined to its own piece.
            internal void Include(ref Evidence sums){
                if(frames<2)return;
                sums.Intervals+=frames-1;
                sums.Duration+=last-first;
                sums.Full|=maxX-minX>=MouthSpan&&maxR-minR>=ReferenceSpan;
                sums.XX+=xx;sums.RR+=rr;sums.XR+=xr;
                if(xx>0)sums.LostX=Math.Max(sums.LostX,MaximumLoss(minX,maxX,meanX));
                if(rr>0)sums.LostR=Math.Max(sums.LostR,MaximumLoss(minR,maxR,meanR));
            }

            internal struct Evidence
            {
                internal int Intervals;
                internal bool Full;
                internal double Duration,XX,RR,XR,LostX,LostR;
                // Require variation in both regions even after the
                // least favourable deletion and recentering of its piece.
                internal bool Covered(int required){
                    return Full&&Intervals>=required&&Duration>=.4-SensoryTrace.TimeTolerance&&
                        24*(XX-LostX)>=Intervals*MouthSpan*MouthSpan&&
                        24*(RR-LostR)>=Intervals*ReferenceSpan*ReferenceSpan;
                }
                internal double Error(Evidence other){
                    double gain=other.XR/other.XX;
                    double error=RR-2*gain*XR+gain*gain*XX;
                    double retained=Math.Min(1-LostX/XX,1-LostR/RR);
                    return Math.Sqrt(Math.Max(0,error)/(RR*retained));
                }
            }
            internal double StableFraction {
                get{
                    if(!Covered||frames<6||!(xx>0&&rr>0))return 0;
                    double keep=Math.Min(Retained(minX,maxX,meanX,xx),Retained(minR,maxR,meanR,rr));
                    // Even the least favourable deletion must leave at
                    // least half of each observed variance and half the
                    // variance of a uniform sweep across each nominal span.
                    double remaining=keep*frames/(frames-1);
                    if(remaining<.5||24*remaining*xx<frames*MouthSpan*MouthSpan||
                        24*remaining*rr<frames*ReferenceSpan*ReferenceSpan)return 0;
                    return keep;
                }
            }

            // Estimate the signed mapping on the other portion only. A
            // change of sign, local movement or an unstable ratio can keep
            // evidence from being mistaken for whole-face motion.
            internal double Loss(Portion other){
                double gain=other.xr/other.xx;
                double error=rr-2*gain*xr+gain*gain*xx;
                return Math.Max(0,error/rr);
            }
            // A slow shift of the reference patch can hide a shared signal.
            // Estimate both coefficients in the opposite portion. On this
            // side the alternative is the best local time trend alone.
            internal double DriftLoss(Portion other){
                if(frames<6||other.frames<6)return 1;
                double motion=other.xx-other.xt*other.xt/other.tt;
                double baseline=rr-rt*rt/tt;
                if(motion<.15*other.xx||baseline<.15*rr)return 1;
                double gain=(other.xr-other.xt*other.rt/other.tt)/motion;
                double rate=(other.rt-gain*other.xt)/other.tt;
                if(Math.Abs(rate)*(other.last-other.first)<.008)return 1;
                double error=rr-2*(gain*xr+rate*rt)+gain*gain*xx+rate*rate*tt+2*gain*rate*xt;
                return Math.Max(0,error/baseline);
            }
        }

        Portion early,late;
        bool seen;
        double lastAt,lastMouth,lastReference;
        internal bool Add(double at,double middle,double mouth,double reference){
            // A repeated delivery or a run of identical contrast readings
            // must not provide the missing support on either side of the cut.
            if(seen&&at<=lastAt)return false;
            lastAt=at;
            if(seen&&lastMouth==mouth&&lastReference==reference)return false;
            seen=true;lastMouth=mouth;lastReference=reference;
            // Never reuse an exposure in both fits, even on the cut itself.
            if(at<=middle)early.Add(at,mouth,reference);
            else late.Add(at,mouth,reference);
            return true;
        }
        static bool Transfers(double a,double b){return a<=.25&&b<=.25&&a+b<=.30;}
        // Keep the slope learned in the other half fixed. No time
        // trend or cross-step contrast enters these stricter comparisons.
        internal static bool SharedAcrossStep(FaceContrast before,FaceContrast during,FaceContrast after){
            var a=new Portion.Evidence();var b=new Portion.Evidence();
            before.early.Include(ref a);during.early.Include(ref a);after.early.Include(ref a);
            before.late.Include(ref b);during.late.Include(ref b);after.late.Include(ref b);
            return a.Covered(5)&&b.Covered(5)&&Transfers(a.Error(b),b.Error(a));
        }
        // Preserve the usual comparison across the two halves of the clip.
        // For a sustained baseline change also check transfer between the
        // inside and the outside. The interval stays intact even if it
        // straddles the midpoint. Neither jump edge is evidence.
        internal struct ShiftInterval
        {
            FaceContrast split;
            Portion continuous;
            internal void Add(double at,double middle,double mouth,double reference){
                if(split.Add(at,middle,mouth,reference))continuous.Add(at,mouth,reference);
            }
            internal bool Shared(FaceContrast before,FaceContrast after,bool brief){
                if(!SharedAcrossStep(before,split,after))return false;
                if(brief)return true;
                var outer=new Portion.Evidence();var inner=new Portion.Evidence();
                before.early.Include(ref outer);before.late.Include(ref outer);
                after.early.Include(ref outer);after.late.Include(ref outer);
                continuous.Include(ref inner);
                // Both time halves already supplied five intervals each.
                // The independent interior check needs at least two changes
                // and enough variation even after losing its strongest sample.
                return outer.Covered(5)&&inner.Covered(2)&&Transfers(inner.Error(outer),outer.Error(inner));
            }
        }
        internal bool SharedAfterTransient {
            get{return SharedAcrossStep(this,new FaceContrast(),new FaceContrast());}
        }
        internal bool Shared {
            get{
                if(!early.Measured||!late.Measured){
                    // One side must still meet both original range tests.
                    // Keep the mapping fixed when holding out any one test
                    // frame. Its residual sum can only decrease, so the
                    // reduced denominator bounds the remaining relative loss.
                    // Apply the same limits to relative RMS error here,
                    // a tighter test than the squared loss for two strong
                    // portions. Do not fit a time trend to a weak signal.
                    if(!early.Measured&&!late.Measured)return false;
                    double left=early.StableFraction,right=late.StableFraction;
                    if(left<=0||right<=0)return false;
                    return Transfers(Math.Sqrt(early.Loss(late)/left),Math.Sqrt(late.Loss(early)/right));
                }
                double a=early.Loss(late),b=late.Loss(early);
                if(Transfers(a,b))return true;
                // Require stronger transfer for a fit with two parameters.
                a=early.DriftLoss(late);b=late.DriftLoss(early);
                return a<=.16&&b<=.16&&a+b<=.20;
            }
        }
    }
}
