using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    // Locate the flanks of a transition by spectral shape. Its duration
    // can change in either direction. A period never moves a boundary.
    internal struct PitchWindow
    {
        const int Stride=Acoustics.Stride;
        readonly Motif sound;
        readonly int left,right,adjacent;
        readonly double radiusSquared;
        readonly byte[] row;
        int first,after;
        double reference,ratio;

        static double Separation(Motif sound,int a,int b){
            double sum=0;
            for(int k=2;k<Stride;k++){
                double dx=sound.SpectralFeatureAt(a+k)-sound.SpectralFeatureAt(b+k);
                sum+=dx*dx;
            }
            return sum;
        }
        internal PitchWindow(Motif sound,int frame,int adjacent,byte[] row):this(){
            this.sound=sound;this.row=row;this.adjacent=adjacent;
            left=(frame-(adjacent<0?2:1))*Stride;
            right=(frame+(adjacent>0?2:1))*Stride;
            // Use disjoint regions for the middle and its flanks. Require
            // more separation than a single quantization step per channel.
            double gap=double.PositiveInfinity;
            for(int f=left;f<=right;f+=Stride){
                if(sound.SpectralFeatureAt(f+1)<1)return;
                if(f==left||f==right)continue;
                gap=Math.Min(gap,Math.Min(Separation(sound,f,left),Separation(sound,f,right)));
            }
            if(gap>Stride-2)radiusSquared=.25*gap;
        }
        bool Near(byte[] sample,int at,int frame){
            double sum=0;
            for(int k=2;k<Stride;k++){
                double dx=sample[at+k]-sound.SpectralFeatureAt(frame+k);
                sum+=dx*dx;
                if(sum>=radiusSquared)return false;
            }
            return true;
        }
        bool Inside(byte[] sample,int at){
            if(at<0||at+Stride>sample.Length||sample[at+1]==0)return false;
            return Near(sample,at,left+Stride)||(right-left==3*Stride&&Near(sample,at,right-Stride));
        }
        bool Flanks(byte[] sample,int l,int r){
            return l>=0&&r+Stride<=sample.Length&&sample[l+1]!=0&&sample[r+1]!=0&&
                Near(sample,l,left)&&Near(sample,r,right);
        }
        double Bounded(byte[] sample,int l,int r,out double outer){
            outer=0;
            // A single short observation cannot establish an order
            // between two distinct timbres. Only a shared middle can
            // use the two immediately surrounding periods for recognition.
            if(adjacent!=0&&r-l==2*Stride&&Separation(sound,left+Stride,right-Stride)>=radiusSquared)return 0;
            int low=Math.Min(sample[l],sample[r]),high=Math.Max(sample[l],sample[r]);
            bool second=false;
            for(int p=l+Stride;p<r;p+=Stride){
                if(adjacent!=0){
                    // The run must admit the original order. For one
                    // frame both endpoint tests apply to the same spectrum.
                    if(!Near(sample,p,left+Stride))second=true;
                    if(p==l+Stride&&second)return 0;
                    if((second||p==r-Stride)&&!Near(sample,p,right-Stride))return 0;
                }
                low=Math.Min(low,sample[p]);high=Math.Max(high,sample[p]);
            }
            if(!PitchContour.Compatible(low,high))return 0;
            outer=(double)sample[r]/sample[l];
            return PitchContour.Baseline(sample[l],sample[r],adjacent);
        }
        internal double Reference(byte[] sample,int at,out double outer){
            // One alignment row visits the clip in order. Even a very
            // long run is scanned just once. Cache no data in the motif.
            if(sample==row&&at>=first&&at<after){outer=ratio;return reference;}
            if(radiusSquared>0&&Inside(sample,at)){
                int l=at-Stride,r=at+Stride;
                while(Inside(sample,l))l-=Stride;
                while(Inside(sample,r))r+=Stride;
                // A shortened pair must have two identifiable flanks.
                // Without them there is no evidence for a new duration.
                if(adjacent!=0&&r-l==2*Stride&&Flanks(sample,l,r))
                    return Bounded(sample,l,r,out outer);
                if(r-l>right-left){
                    // A fixed offset would now read an interior frame.
                    outer=0;
                    double value=Flanks(sample,l,r)?Bounded(sample,l,r,out outer):0;
                    if(sample==row){first=l+Stride;after=r;reference=value;ratio=outer;}
                    return value;
                }
            }
            return PitchContour.Reference(sample,at,adjacent,out outer);
        }
    }

    // Frozen once per row of the time alignment. The path used for updating
    // the exemplar never receives either of these recognition estimates.
    internal struct PitchPrediction
    {
        readonly double absolute,trust,ratio,contourTrust,basis,transitionTrust,slope;
        readonly PitchContour contour;

        PitchWindow window;
        internal PitchPrediction(Motif sound,PitchEvidence hint,byte[] row=null):this(){
            absolute=hint.Period;trust=hint.Confidence;
            contour=hint.Contour??hint.PairedContour;
            if(contour==null||hint.Frame<1||hint.Frame+1>=sound.Template.Length/Acoustics.Stride)return;
            int adjacent=0;
            if(hint.PairedContour!=null){
                adjacent=PitchContour.PairedSide(sound,hint.Frame);
                if(adjacent==0)return;
            }
            contourTrust=contour.Confidence;
            if(contour.Transition!=null){
                transitionTrust=contour.Transition.Weight(contour.Mean);
                slope=contour.Transition.Slope(adjacent,contour.Mean);
            }
            if(contourTrust>0||transitionTrust>0){
                window=new PitchWindow(sound,hint.Frame,adjacent,row);
                ratio=Math.Pow(2,contour.Offset);
                basis=PitchContour.Baseline(sound.PeriodAt(hint.Frame-(adjacent<0?2:1)),
                    sound.PeriodAt(hint.Frame+(adjacent>0?2:1)),adjacent);
            }
        }
        static double Adjust(double pitch,double periodRatio,double weight){
            double distance=Math.Abs(Math.Log(periodRatio));
            double local=distance<.5*Math.Log(2)?.3*distance:.13;
            return pitch+weight*(local-pitch);
        }
        internal double Cost(double pitch,byte[] sample,int at){
            int measured=sample[at];
            if(measured<Acoustics.MinPeriod||measured>Acoustics.MaxPeriod)return pitch;
            if(trust>0)pitch=Adjust(pitch,absolute/measured,trust);
            if(contourTrust<=0&&transitionTrust<=0)return pitch;
            double outer;
            double reference=window.Reference(sample,at,out outer),expected=reference*ratio;
            if(reference<=0||reference*reference>=2*basis*basis||basis*basis>=2*reference*reference)return pitch;
            double support=contour.Support(reference);
            if(contourTrust>0&&expected>=Acoustics.MinPeriod&&expected<=Acoustics.MaxPeriod)
                pitch=Adjust(pitch,expected/measured,contourTrust*support);
            if(transitionTrust<=0)return pitch;
            var transition=contour.Transition;
            double span=Math.Log(outer,2);
            double offset=transition.Estimate(span,slope);
            if(Math.Abs(offset)>=.5)return pitch;
            double lag=reference*Math.Pow(2,offset);
            if(lag<Acoustics.MinPeriod||lag>Acoustics.MaxPeriod)return pitch;
            return Adjust(pitch,lag/measured,transitionTrust*support*transition.Support(span));
        }
    }

    // At a pitch transition, the missing period can track one flank
    // more closely than the nominal midpoint. Fit the residual in octaves
    // against the signed change between the two measured outer periods.
    public sealed class PitchTransition
    {
        [XmlAttribute] public double Mean,Offset,Variance,Spread,Covariance;
        [XmlAttribute] public double Checks,Gain,GainSecond,Error;
        // Approximate one sample of period resolution in octaves. Short
        // periods provide less precision than long ones for the same lag step.
        static double Resolution(double period){return 1/(period*Math.Log(2));}
        internal double Slope(int adjacent,double period){
            double position=adjacent==0?.5:adjacent>0?1.0/3:2.0/3;
            double step=Resolution(period);
            return Math.Max(-position,Math.Min(1-position,Covariance/(Variance+step*step)));
        }
        internal double Estimate(double span,double slope){return Offset+slope*(span-Mean);}
        internal double Support(double span){
            double dx=span-Mean;
            return dx*dx<=4*Variance?1:4*Variance/(dx*dx);
        }
        internal double Weight(double period){
            if(Checks<=2||Gain<=0||Variance<=0||Error>=.5*Checks)return 0;
            double squares=Checks*(2-(1-PitchEvidence.Keep)*Checks)/(1+PitchEvidence.Keep);
            double benefit=OutcomeCalibration.PairedAdvantage(Checks,squares,Gain,GainSecond);
            return benefit/(benefit+Error+.5*Resolution(period)*Checks);
        }
        internal static PitchTransition Observe(PitchTransition prior,double outer,int adjacent,double offset,double betterFit,double mean){
            if(outer<=0)return prior;
            double span=Math.Log(outer,2);
            if(prior==null)return span!=0&&Math.Abs(offset)<.5?new PitchTransition{Mean=span,Offset=offset}:null;
            // Compare all three estimates on the same exposure, before
            // changing the regression. An unresolved period or an
            // out-of-range estimate cannot earn a positive comparison.
            double estimate=prior.Estimate(span,prior.Slope(adjacent,mean));
            double loss=Math.Abs(offset)>=.5||Math.Abs(estimate)>=.5?1:Math.Min(1,2*Math.Abs(offset-estimate));
            double gain=.5*(1-betterFit)-loss;
            prior.Checks=PitchEvidence.Keep*prior.Checks+1;
            prior.Gain=PitchEvidence.Keep*prior.Gain+gain;
            prior.GainSecond=PitchEvidence.Keep*prior.GainSecond+gain*gain;
            prior.Error=PitchEvidence.Keep*prior.Error+loss;
            if(Math.Abs(offset)<.5){
                const double rate=1.0/8;
                double dx=span-prior.Mean,dy=offset-prior.Offset;
                prior.Mean+=rate*dx;prior.Offset+=rate*dy;
                prior.Variance=(1-rate)*(prior.Variance+rate*dx*dx);
                prior.Spread=(1-rate)*(prior.Spread+rate*dy*dy);
                prior.Covariance=(1-rate)*(prior.Covariance+rate*dx*dy);
            }
            return prior;
        }
        internal bool Valid(double total){
            return Math.Abs(Mean)<.5&&Math.Abs(Offset)<.5&&
                Variance>=0&&Variance+Mean*Mean<=.25+1e-10&&Spread>=0&&Spread+Offset*Offset<=.25+1e-10&&
                Covariance*Covariance<=Variance*Spread+1e-12&&Checks>=0&&Checks<=total+1e-8&&
                (Checks>=1||Checks==0&&Variance==0&&Spread==0&&Covariance==0&&Mean!=0)&&
                Error>=0&&Error<=Checks&&Gain+Error>=-1e-9&&Gain+Error<=Checks+1e-9&&
                Math.Abs(Gain)<=Checks&&GainSecond>=0&&GainSecond<=Checks&&Gain*Gain<=Checks*GainSecond+1e-8;
        }
    }

    // At one or two unresolved frames, the measured outer neighbours can
    // move together between calls. Test a relative period against the
    // absolute estimate on the same later observations.
    public sealed class PitchContour
    {
        [XmlAttribute] public double Offset,Mean,Variance,Checks,Fit,FitSecond,Gain,GainSecond;
        public PitchTransition Transition;
        internal static bool Voiced(Motif sound,int frame){
            if(frame<0||frame>=sound.Template.Length/Acoustics.Stride)return false;
            double lag=sound.PeriodAt(frame);
            return lag>=Acoustics.MinPeriod&&lag<=Acoustics.MaxPeriod&&
                sound.SpectralFeatureAt(frame*Acoustics.Stride+1)>0;
        }
        internal static bool Masked(Motif sound,int frame){
            return frame>=0&&frame<sound.Template.Length/Acoustics.Stride&&sound.PeriodAt(frame)==0&&
                sound.SpectralFeatureAt(frame*Acoustics.Stride+1)>0;
        }
        // Return the direction of the other masked frame only when two
        // measured periods enclose exactly two audible, unresolved frames.
        internal static int PairedSide(Motif sound,int frame){
            if(Voiced(sound,frame-1)&&Masked(sound,frame+1)&&Voiced(sound,frame+2))return 1;
            if(Voiced(sound,frame+1)&&Masked(sound,frame-1)&&Voiced(sound,frame-2))return -1;
            return 0;
        }
        internal static double Baseline(double left,double right,int adjacent){
            if(adjacent==0)return Math.Sqrt(left*right);
            // Linear interpolation in log period, at 1/3 and 2/3. Neither
            // inner period (nor its learned estimate) is a reference.
            double near=adjacent>0?left:right,far=adjacent>0?right:left;
            return near*Math.Pow(far/near,1.0/3);
        }
        internal static bool Compatible(int low,int high){
            return low>=Acoustics.MinPeriod&&high<=Acoustics.MaxPeriod&&high*high<2*low*low;
        }
        internal static double Reference(byte[] sample,int at,int adjacent=0){
            double outer;
            return Reference(sample,at,adjacent,out outer);
        }
        internal static double Reference(byte[] sample,int at,int adjacent,out double outer){
            outer=0;
            // Do not inspect the period being predicted. A silent interval,
            // an open end or a possible octave jump breaks this context.
            int l=at-(adjacent<0?2:1)*Acoustics.Stride,r=at+(adjacent>0?2:1)*Acoustics.Stride;
            if(l<0||r+1>=sample.Length||sample[l+1]==0||sample[r+1]==0)return 0;
            if(adjacent!=0&&sample[at+adjacent*Acoustics.Stride+1]==0)return 0;
            int low=Math.Min(sample[l],sample[r]),high=Math.Max(sample[l],sample[r]);
            if(!Compatible(low,high))return 0;
            outer=(double)sample[r]/sample[l];
            return Baseline(sample[l],sample[r],adjacent);
        }
        internal static PitchContour Observe(PitchContour previous,double reference,double period,double absoluteFit,double outer,int adjacent){
            if(reference<=0)return previous;
            double offset=period>0?Math.Log(period/reference,2):1;
            if(previous==null)return Math.Abs(offset)<.5?new PitchContour{Offset=offset,Mean=reference,
                Transition=PitchTransition.Observe(null,outer,adjacent,offset,0,reference)}:null;
            double fit=1-4*Math.Min(.5,Math.Abs(offset-previous.Offset));
            previous.Transition=PitchTransition.Observe(previous.Transition,outer,adjacent,offset,Math.Max(fit,absoluteFit),previous.Mean);
            double gain=.5*(fit-absoluteFit);
            previous.Checks=PitchEvidence.Keep*previous.Checks+1;
            previous.Fit=PitchEvidence.Keep*previous.Fit+fit;
            previous.FitSecond=PitchEvidence.Keep*previous.FitSecond+fit*fit;
            previous.Gain=PitchEvidence.Keep*previous.Gain+gain;
            previous.GainSecond=PitchEvidence.Keep*previous.GainSecond+gain*gain;
            double change=reference-previous.Mean;
            previous.Mean+=(1-PitchEvidence.Keep)*change;
            previous.Variance=PitchEvidence.Keep*(previous.Variance+(1-PitchEvidence.Keep)*change*change);
            if(Math.Abs(offset)<.5)previous.Offset+=(offset-previous.Offset)/8;
            return previous;
        }
        internal double Confidence {
            get{
                if(Checks<=2||Gain<=0||Fit<=0)return 0;
                double squares=Checks*(2-(1-PitchEvidence.Keep)*Checks)/(1+PitchEvidence.Keep);
                double benefit=OutcomeCalibration.PairedAdvantage(Checks,squares,Gain,GainSecond);
                double support=OutcomeCalibration.PairedAdvantage(Checks,squares,Fit,FitSecond);
                // A fixed register cannot establish transposition. Downweight
                // variation smaller than one sample in the measured lag.
                return Life.Unit(support/(1+Checks)*benefit/(benefit+.5*(Checks-Fit)+.25)*Variance/(Variance+1));
            }
        }
        internal double Support(double reference){
            double delta=reference-Mean;
            return delta*delta<=4*Variance?1:4*Variance/(delta*delta);
        }
        internal bool Valid(Motif sound,int frame,double total,bool paired=false){
            return (paired?PairedSide(sound,frame)!=0:Voiced(sound,frame-1)&&Voiced(sound,frame+1))&&Math.Abs(Offset)<.5&&
                Mean>=Acoustics.MinPeriod&&Mean<=Acoustics.MaxPeriod&&Variance>=0&&
                Variance<=(Mean-Acoustics.MinPeriod)*(Acoustics.MaxPeriod-Mean)+1e-8&&
                Checks>=0&&Checks<=total+1e-8&&(Checks>0||Variance==0)&&
                Math.Abs(Fit)<=Checks&&FitSecond>=0&&FitSecond<=Checks&&Fit*Fit<=Checks*FitSecond+1e-8&&
                Math.Abs(Gain)<=Checks&&GainSecond>=0&&GainSecond<=Checks&&Gain*Gain<=Checks*GainSecond+1e-8&&
                Math.Abs(Fit-2*Gain)<=Checks+1e-8&&(Transition==null||Transition.Valid(Checks));
        }
    }

    // A window can have audible energy but no resolved fundamental on
    // first hearing. A later period is a hypothesis, not a measurement
    // to splice into that first recording or its vocal rendering.
    public sealed class PitchEvidence
    {
        [XmlAttribute] public int Frame;
        [XmlAttribute] public double Period,Last,Checks,Agreement,Second;
        public PitchContour Contour;
        // Separate element so earlier readers can still validate the
        // isolated-frame contour and keep the original absolute estimate.
        public PitchContour PairedContour;
        internal const double Keep=.90;

        internal double Confidence {
            get{
                if(Checks<=2)return 0;
                double squares=Checks*(2-(1-Keep)*Checks)/(1+Keep);
                return Life.Unit(OutcomeCalibration.PairedAdvantage(Checks,squares,Agreement,Second)/(1+Checks));
            }
        }
        void Observe(double period,double now,double reference,double outer,int adjacent){
            // Do not advance the clock on a duplicate or a late delivery.
            if(now-Last<WordExperience.RepeatInterval)return;
            Last=now;
            // Score the previous estimate before updating it. Evidence
            // changes continuously up to the existing half-octave bound.
            double delta=period>0?Math.Abs(Math.Log(period/Period,2)):.5;
            double gain=1-4*Math.Min(.5,delta);
            if(adjacent!=0)PairedContour=PitchContour.Observe(PairedContour,reference,period,gain,outer,adjacent);
            else Contour=PitchContour.Observe(Contour,reference,period,gain,outer,adjacent);
            Checks=Keep*Checks+1;
            Agreement=Keep*Agreement+gain;
            Second=Keep*Second+gain*gain;
            if(delta<.5)Period+=(period-Period)/8;
            else if(period>0&&Agreement<=0)Period=period;
        }
        internal static void Hear(Motif sound,int frame,double period,double now,double reference,double outer,int adjacent){
            if(now<=sound.Last)return;
            var hints=sound.PitchHints;
            int lo=0,hi=hints==null?0:hints.Count;
            while(lo<hi){
                int mid=(lo+hi)/2;
                if(hints[mid].Frame<frame)lo=mid+1;else hi=mid;
            }
            if(hints!=null&&lo<hints.Count&&hints[lo].Frame==frame){
                hints[lo].Observe(period,now,reference,outer,adjacent);
                return;
            }
            if(period<=0||now-sound.First<WordExperience.RepeatInterval)return;
            if(hints==null)sound.PitchHints=hints=new List<PitchEvidence>();
            var hint=new PitchEvidence{Frame=frame,Period=period,Last=now};
            var contour=PitchContour.Observe(null,reference,period,0,outer,adjacent);
            if(adjacent!=0)hint.PairedContour=contour;else hint.Contour=contour;
            hints.Insert(lo,hint);
        }
        internal static bool Valid(Motif sound){
            if(sound.PitchHints==null||sound.PitchHints.Count==0)return true;
            if(sound.Number<0||sound.Heard<2||!Acoustics.ValidTemplate(sound.Template)||
                sound.PitchHints.Count>sound.Template.Length/Acoustics.Stride)return false;
            int previous=-1;
            foreach(var h in sound.PitchHints){
                if(h==null||h.Frame<=previous||h.Frame>=sound.Template.Length/Acoustics.Stride)return false;
                int start=h.Frame*Acoustics.Stride;
                if(h.Contour!=null&&!h.Contour.Valid(sound,h.Frame,h.Checks))return false;
                if(h.PairedContour!=null&&(h.Contour!=null||!h.PairedContour.Valid(sound,h.Frame,h.Checks,true)))return false;
                if(sound.Template[start]!=0||!(sound.SpectralFeatureAt(start+1)>0)||
                    !(h.Period>=Acoustics.MinPeriod&&h.Period<=Acoustics.MaxPeriod&&
                    sound.First>=0&&h.Last<=1e12&&h.Last<=sound.Last&&h.Last-sound.First>=WordExperience.RepeatInterval&&
                    h.Checks>=0&&h.Checks<=Math.Min(10,sound.Heard-2)+1e-8&&
                    (1+h.Checks)*WordExperience.RepeatInterval<=h.Last-sound.First+1e-8&&
                    Math.Abs(h.Agreement)<=h.Checks&&h.Second>=0&&h.Second<=h.Checks&&
                    h.Agreement*h.Agreement<=h.Checks*h.Second+1e-8))return false;
                previous=h.Frame;
            }
            return true;
        }
    }
}
