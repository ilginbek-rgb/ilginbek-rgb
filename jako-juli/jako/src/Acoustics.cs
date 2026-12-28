using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tunek
{
    public sealed class Motif
    {
        public int Number,Heard,Sessions,Attempts,Rewards;
        public double First,Last,Skill,LastAttempt=-1000,LastReward=-1001;
        public string Session="";
        public double FoodExpectation,WaterExpectation,Habituation;
        public NeuralCue Association;
        public byte[] Template=new byte[0],Envelope=new byte[0];
        // Signed fractions of one feature byte, stored in 1/256 units.
        // Older recordings start with an exact integer exemplar.
        public byte[] TemplateResidual;
        // Separate so earlier readers can still load the spectral residual.
        public byte[] PeriodResidual;
        public List<PitchEvidence> PitchHints;
        public bool ShouldSerializePitchHints(){return PitchHints!=null&&PitchHints.Count>0;}
        public int[] Locations=new int[5];
        public List<Note> Trials=new List<Note>(),Reinforcements=new List<Note>();
        internal double PeriodAt(int frame){
            int period=Template[frame*Acoustics.Stride];
            return period==0||PeriodResidual==null?period:period+unchecked((sbyte)PeriodResidual[frame])/256.0;
        }
        internal double SpectralFeatureAt(int index){
            return TemplateResidual==null?Template[index]:Template[index]+unchecked((sbyte)TemplateResidual[index])/256.0;
        }
        internal bool ValidResidual(){
            if(PeriodResidual!=null){
                if(Template==null||Template.Length%Acoustics.Stride!=0||PeriodResidual.Length!=Template.Length/Acoustics.Stride)return false;
                for(int i=0;i<PeriodResidual.Length;i++){
                    int fraction=unchecked((sbyte)PeriodResidual[i]);
                    int value=256*Template[i*Acoustics.Stride]+fraction;
                    if(fraction!=0&&(value<Acoustics.MinPeriod*256||value>Acoustics.MaxPeriod*256))return false;
                }
            }
            if(TemplateResidual==null)return PitchEvidence.Valid(this);
            if(Template==null||TemplateResidual.Length!=Template.Length)return false;
            for(int i=0;i<Template.Length;i++){
                int fraction=unchecked((sbyte)TemplateResidual[i]);
                int value=256*Template[i]+fraction;
                if(value<0||value>255*256||i%Acoustics.Stride==0&&fraction!=0)return false;
            }
            return PitchEvidence.Valid(this);
        }
        public bool Ready(double t){return Heard>=3&&t-First>=90&&t-LastAttempt>=90;}
        public override string ToString(){return Number<0?"Öğrendiği sözcük "+(-Number):"Ses "+Number;}
    }

    // 20 ms frames, one pitch, one energy and ten reflection coefficients per frame.
    // The excitation waveform and microphone samples are never retained in memory records.
    public static class Acoustics
    {
        public const int Stride=12, Rate=16000, Hop=320;
        internal const double LevelScale=3.5;
        const double PreEmphasis=.90,MaxReflection=.96;
        const int MinimumFrames=9;
        internal const int MinimumSamples=MinimumFrames*Hop;
        internal const int MinPeriod=30,MaxPeriod=180;
        internal const int MinimumWordSamples=Rate*75/1000;
        const double MinimumRms=.008;
        internal const int MaxFrames=Hearing.MaximumClip/Hop;
        // A 100 ms baseline time constant preserves changes within the
        // 20 ms feature window. The filter continues across window edges.
        static readonly double DcPole=Math.Exp(-1.0/(.1*Rate));
        internal struct BaselineFilter
        {
            double previousInput;
            internal double Value {get; private set;}

            internal BaselineFilter(short[] clip) : this(){
                int count=Math.Min(Hop,clip.Length);
                for(int i=0;i<count;i++)previousInput+=clip[i];
                if(count>0)previousInput/=count;
            }

            internal double Next(short input){
                Value=DcPole*Value+(input-previousInput);
                previousInput=input;
                return Value;
            }
            internal bool SettleIfConstant(short[] audio,int begin,int length=Hop){
                if(begin+length>audio.Length)return false;
                short level=audio[begin];
                // A step on the frame boundary belongs to this new frame.
                if(begin>0&&audio[begin-1]!=level)return false;
                for(int i=begin+1;i<begin+length;i++)if(audio[i]!=level)return false;
                previousInput=level;Value=0;return true;
            }
        }
        internal static bool ValidTemplate(byte[] code){
            return code!=null&&code.Length>=MinimumFrames*Stride&&code.Length<=MaxFrames*Stride&&code.Length%Stride==0;
        }
        static byte Byte(double n){return (byte)Math.Max(0,Math.Min(255,Math.Round(n)));}
        public static byte[] Encode(short[] audio){return Encode(audio,false);}
        internal static byte[] EncodeWord(short[] audio){return Encode(audio,true);}
        internal static bool HasWordSignal(short[] audio,int start,int end){
            return CentredRms(audio,start,end)>=MinimumRms;
        }
        static double CentredRms(short[] audio,int start,int end){
            int count=end-start;
            if(count<=0)return 0;
            long sum=0,squares=0;
            for(int i=start;i<end;i++){
                int sample=audio[i];sum+=sample;squares+=(long)sample*sample;
            }
            double centred=count*(double)squares-(double)sum*sum;
            return Math.Sqrt(Math.Max(0,centred))/(32768.0*count);
        }
        // A smooth isolated pulse can correlate with its own slope. To
        // measure recurrence, the window must contain two peaks or two
        // troughs. Scale the reversal margin with the measured excursion
        // so small fluctuations around a single peak cannot supply cycles.
        static bool HasRepeatedTurn(short[] audio,int begin,int length,int range){
            int low=audio[begin],high=low,direction=0,turns=0;
            double margin=Math.Max(1,range/128.0);
            for(int i=begin+1;i<begin+length;i++){
                int sample=audio[i];
                if(direction>=0&&high-sample>margin){
                    if(direction>0&&++turns==3)return true;
                    direction=-1;low=sample;
                }else if(direction<=0&&sample-low>margin){
                    if(direction<0&&++turns==3)return true;
                    direction=1;high=sample;
                }
                low=Math.Min(low,sample);high=Math.Max(high,sample);
            }
            return false;
        }
        // Slow ramps also correlate with a shifted copy. Test the direction
        // of travel at both ends of each proposed cycle on the same pairs.
        // Leave at least one sample between increments so the same noise
        // sample cannot fake a reversal at their common midpoint.
        // A strong second harmonic can hide a reversal near half a
        // cycle. Drop a lag only if both spans show continued motion.
        static bool ContinuesThroughLag(short[] audio,int begin,int length,int lag){
            int half=(lag-1)/2,third=lag/3;
            long wide=0,narrow=0;
            for(int i=begin;i<begin+length-lag;i++){
                int j=i+lag;
                wide+=(long)(audio[i+half]-audio[i])*(audio[j]-audio[j-half]);
                narrow+=(long)(audio[i+third]-audio[i])*(audio[j]-audio[j-third]);
            }
            return wide>0&&narrow>0;
        }
        const double LagCost=.00025,MinCorrelation=.54;
        static double Correlation(short[] audio,int begin,int length,double[] energy,double[] levels,int lag){
            // Use both PCM phases. Sampling only the even indices
            // makes a one-sample timing shift change the pitch vote.
            double ac=0;
            for(int n=lag;n<length;n++)ac+=(double)audio[begin+n]*audio[begin+n-lag];
            // A fixed microphone offset is not a periodic excitation.
            // Centre each of the two overlapping spans independently.
            int paired=length-lag;
            double sumA=levels[length]-levels[lag],sumB=levels[paired];
            double current=paired*(energy[length]-energy[lag])-sumA*sumA;
            double earlier=paired*energy[paired]-sumB*sumB;
            if(current<=0||earlier<=0)return 0;
            return Math.Min(1,(paired*ac-sumA*sumB)/Math.Sqrt(current*earlier));
        }
        // Interpolate around the peak. With several harmonics the curve
        // between samples need not be parabolic. Normalise each windowed
        // sinc so a constant trace is unchanged.
        const int PeakRadius=20,PeakResolution=64;
        static readonly double[][] PeakWeights=PeakKernels();
        static double[][] PeakKernels(){
            var result=new double[PeakResolution/2+1][];
            for(int phase=1;phase<result.Length;phase++){
                var weights=result[phase]=new double[2*PeakRadius];double sum=0;
                for(int i=0;i<weights.Length;i++){
                    double x=Math.PI*(i+1-PeakRadius-phase/(double)PeakResolution),w=x/PeakRadius;
                    weights[i]=Math.Sin(x)/x*(.42+.5*Math.Cos(w)+.08*Math.Cos(2*w));
                    sum+=weights[i];
                }
                for(int i=0;i<weights.Length;i++)weights[i]/=sum;
            }
            return result;
        }
        static double LocalPeak(double[] corr,int lag,int last){
            double best=corr[lag];
            if(lag+PeakRadius>last)return best;
            // Refine within half a sample. Negative lags mirror positive
            // ones because autocorrelation is even.
            int position=0;
            for(int step=PeakResolution/2;step>0&&best<1;step/=2){
                int origin=position;
                for(int phase=origin-step;phase<=origin+step;phase+=2*step){
                    if(phase==0||Math.Abs(phase)>PeakResolution/2)continue;
                    int sign=phase<0?-1:1;
                    var weights=PeakWeights[Math.Abs(phase)];double value=0;
                    for(int i=0;i<weights.Length;i++)
                        value+=weights[i]*corr[Math.Abs(lag+sign*(i+1-PeakRadius))];
                    if(value>best){best=value;position=phase;}
                }
            }
            return Math.Min(1,best);
        }
        // Subtract a shifted copy to cancel the dominant overtone. Any
        // fundamental underneath it has the longer period in the residual
        // too. Fit both halves independently with a common phase origin.
        static bool CoherentComponent(short[] audio,int begin,int length,int lag,double delta,int cycles,double variance,double[] levels){
            int half=length/2,span=half-lag-1;
            int next=delta>0?1:-1;double fraction=Math.Abs(delta);
            double period=cycles*(lag+delta);
            double step=2*Math.PI/period;
            double cs=Math.Cos(step),sn=Math.Sin(step);
            // Estimate drift over a whole period, then scale it back
            // to the shift used for the difference.
            int full=(int)Math.Round(period);
            double baseline=(levels[length-full]+levels[full]-levels[length])/(cycles*(length-full));
            double a=0,b=0,c=0,d=0,total=0,adjacent=0;
            double fitted=0,sumXX=0,sumXY=0;
            for(int part=0;part<2;part++){
                int start=part*(length-half);
                double x=Math.Cos(step*start),y=Math.Sin(step*start),previous=0;
                double u=0,v=0,xx=0,xy=0;
                for(int n=0;n<span;n++){
                    int i=begin+start+n,j=i+lag;
                    double diff=audio[i]-audio[j]-fraction*(audio[j+next]-audio[j])-baseline;
                    total+=diff*diff;adjacent+=diff*previous;previous=diff;
                    u+=diff*x;v+=diff*y;xx+=x*x;xy+=x*y;
                    double z=x*cs-y*sn;y=x*sn+y*cs;x=z;
                }
                // The window can contain a fraction of a cycle. Solve for
                // both quadratures together since they need not be orthogonal.
                double yy=span-xx,det=xx*yy-xy*xy;
                if(det<=0)return false;
                double ax=(yy*u-xy*v)/det,ay=(xx*v-xy*u)/det;
                fitted+=u*ax+v*ay;sumXX+=xx;sumXY+=xy;
                if(part==0){a=ax;b=ay;}else{c=ax;d=ay;}
            }
            // Cross-power penalises phase drift and one-sided evidence.
            // At equal phase, a twofold amplitude imbalance already gives
            // only 80% agreement. Also guard against correlated background
            // and the noise floor of the finite measurement.
            double shared=.5*(a*c+b*d),average=.25*(a*a+b*b+c*c+d*d);
            double power=total/(2*span),neighbour=adjacent/(2*span);
            // More candidate periods also give noise more chances to fit.
            // Predict each half with the coefficients from the other half.
            // By least squares, the loss from swapping fits is the squared
            // difference of their predictions over both sample ranges.
            if(cycles>2){
                double dx=a-c,dy=b-d;
                double miss=sumXX*dx*dx+2*sumXY*dx*dy+(2*span-sumXX)*dy*dy;
                double explained=(fitted-miss)/(2*span);
                // Demand a majority of the power and most of its
                // correlated part, even in a smooth background.
                if(explained<=.5*power||explained<=.9*neighbour)return false;
            }
            return shared>.8*average&&shared>2*neighbour/3&&shared>variance/(4*length)+10*power/span;
        }
        static double PeakHeight(double[] corr,int lag){
            double left=corr[lag-1],centre=corr[lag],right=corr[lag+1];
            double slope=right-left;
            return centre+.125*slope*slope/(2*centre-left-right);
        }
        static int CheckHarmonics(short[] audio,int begin,int length,double[] energy,double[] levels,int lastLag,int last,int lag,double[] corr){
            if(lag>lastLag/2||length/2-lag<3||corr[lag]>=1-LagCost)return lag;
            double left=corr[lag-1],centre=corr[lag],right=corr[lag+1];
            // The lag penalty can favour the integer just before a
            // half-sample peak. Keep the fit inside the measured bracket.
            if(2*centre<=left+right)return lag;
            double delta=.5*(right-left)/(2*centre-left-right);
            if(Math.Abs(delta)>1)return lag;
            double mean=levels[length]/length,variance=energy[length]/length-mean*mean;
            double required=PeakHeight(corr,lag)+LagCost;
            int missing=last+1;
            for(int cycles=2;;cycles++){
                // Round only after accumulating the fractional cycles.
                int target=(int)Math.Round(cycles*(lag+delta));
                if(target>lastLag)break;
                if(target<MinPeriod)continue;
                // The first search can stop early. Missing correlations
                // past 'last' might still contain data from a prior frame.
                for(int i=Math.Max(missing,target-2);i<=Math.Min(lastLag,target+2);i++)
                    corr[i]=Correlation(audio,begin,length,energy,levels,i);
                missing=Math.Max(missing,target+3);
                int longer=target;
                if(corr[target-1]>corr[longer])longer--;
                if(target<lastLag&&corr[target+1]>corr[longer])longer=target+1;
                if(longer<MinPeriod||(longer==lastLag&&lastLag<MaxPeriod))continue;
                if(corr[longer]-LagCost*longer<=MinCorrelation||corr[longer]<=corr[longer-1]||
                    (longer<lastLag&&corr[longer]<corr[longer+1]))continue;
                double height=longer==lastLag?corr[longer]:PeakHeight(corr,longer);
                if(height<required||!CoherentComponent(audio,begin,length,lag,delta,cycles,variance,levels))continue;
                if(!ContinuesThroughLag(audio,begin,length,longer))return longer;
            }
            return lag;
        }
        static int MeasurePeriod(short[] audio,int begin,int length,double[] energy,double[] levels,int lastLag,double[] corr){
            if(lastLag<MinPeriod)return 0;
            double best=MinCorrelation;int pitch=0,last=0;
            for(int lag=MinPeriod;lag<=lastLag;lag++){
                // Include odd periods. Stop once even a perfect match cannot win.
                if(1-LagCost*lag<=best)break;
                corr[lag]=Correlation(audio,begin,length,energy,levels,lag);
                last=lag;
                double score=corr[lag]-LagCost*lag;
                if(score>best){best=score;pitch=lag;}
            }
            // An open peak at the end of a short frame is not a period.
            if(pitch==0||(pitch==lastLag&&lastLag<MaxPeriod))return 0;
            if(ContinuesThroughLag(audio,begin,length,pitch))return 0;

            // Multiple cycles can fit the integer grid better than one.
            // Compare earlier returns after a reversal, including those
            // faster than our representation. Fill only missing samples.
            for(int lag=1;lag<MinPeriod;lag++)corr[lag]=Correlation(audio,begin,length,energy,levels,lag);
            corr[0]=1;
            int edge=Math.Min(lastLag,pitch+PeakRadius);
            double full=0;
            int cycle=pitch;
            int limit=Math.Max(MinPeriod-1,(pitch+1)/2);
            bool reversed=false;
            for(int lag=2;lag<=limit;lag++){
                if(corr[lag-1]<0)reversed=true;
                if(!reversed||corr[lag]-LagCost*lag<=MinCorrelation)continue;
                if(corr[lag]<=corr[lag-1]||corr[lag]<corr[lag+1])continue;
                // Compare without the lag penalty so a strong upper harmonic
                // cannot win just by being closer. Allow half a sample's
                // weight for finite windows, capped by the original bias.
                if(full==0){
                    for(int i=last+1;i<=edge;i++)corr[i]=Correlation(audio,begin,length,energy,levels,i);
                    last=Math.Max(last,edge);
                    full=LocalPeak(corr,pitch,edge);
                }
                double tolerance=Math.Min(.5/length,LagCost*(pitch-lag));
                if(LocalPeak(corr,lag,edge)+tolerance<full)continue;
                if(lag<MinPeriod){cycle=lag;break;}
                // Only replace an encoded period with a divisor within
                // half a sample of rounding error for each cycle and total.
                int cycles=(pitch+lag/2)/lag;
                if(2*Math.Abs(pitch-cycles*lag)<=cycles+1&&!ContinuesThroughLag(audio,begin,length,lag)){cycle=lag;break;}
            }
            // An early stop at the current maximum leaves no right
            // neighbour and no headroom for a better peak.
            if(cycle==last)return pitch;
            int measured=CheckHarmonics(audio,begin,length,energy,levels,lastLag,last,cycle,corr);
            return measured<MinPeriod?0:measured;
        }
        static byte[] Encode(short[] audio,bool word)
        {
            if(audio.Length<(word?MinimumWordSamples:MinimumSamples))return null;
            // Spoken words have a separate, finer spectrum for a partial
            // ending. Other sounds had no representation of those samples.
            // Round their duration to the nearest stored frame, keeping the
            // existing size limit. Only the last analysis window can vary.
            int measured=Math.Min(audio.Length,Hearing.MaximumClip);
            int count=Math.Min(MaxFrames,(measured+(word?0:Hop/2))/Hop);
            int last=word?Hop:measured-(count-1)*Hop;
            int capacity=Math.Max(Hop,last);
            var code=new byte[count*Stride];double power=0;
            var x=new double[capacity];var energy=new double[capacity+1];var levels=new double[capacity+1];
            var baseline=new BaselineFilter(audio);
            var correlations=new double[MaxPeriod+1];
            for(int f=0;f<count;f++){
                int begin=f*Hop,j=f*Stride,length=f==count-1?last:Hop;
                if(baseline.SettleIfConstant(audio,begin,length)){
                    // A measured plateau cannot supply pitch, energy or
                    // reflection coefficients from the previous sound.
                    for(int k=2;k<Stride;k++)code[j+k]=128;
                    continue;
                }
                var r=new double[11];double acousticEnergy=0,suffixEnergy=0;
                // A short extension must not revive the filter decay of a
                // preceding constant frame, or leak it into a silent suffix.
                bool quietStart=length>Hop&&baseline.SettleIfConstant(audio,begin);
                bool quietEnd=false;
                int lowest=audio[begin],highest=lowest;
                for(int n=0;n<length;n++){
                    short sample=audio[begin+n];
                    if(sample<lowest)lowest=sample;
                    if(sample>highest)highest=sample;
                    if(n==Hop)quietEnd=baseline.SettleIfConstant(audio,begin+Hop,length-Hop);
                    double pcm=sample,previous=baseline.Value;
                    double filtered=(n<Hop?quietStart:quietEnd)?0:baseline.Next(sample);
                    acousticEnergy+=filtered*filtered;
                    if(n>=Hop)suffixEnergy+=filtered*filtered;
                    x[n]=(filtered-PreEmphasis*previous)/32768.0*(.54-.46*Math.Cos(2*Math.PI*n/(length-1)));
                    energy[n+1]=energy[n]+pcm*pcm;
                    levels[n+1]=levels[n]+pcm;
                }
                double rms=Math.Sqrt(acousticEnergy/length)/32768.0;
                // Keep the detection threshold on the original sample grid
                // when a short ending shares a stored frame with its prefix.
                if(length>Hop){
                    int extra=length-Hop;
                    power+=Math.Sqrt(Math.Max(0,acousticEnergy-suffixEnergy)/Hop)/32768.0;
                    power+=Math.Sqrt(suffixEnergy/extra)/32768.0*(extra/(double)Hop);
                }else power+=rms*(length/(double)Hop);
                code[j+1]=Byte(255*Math.Sqrt(Math.Min(1,rms*LevelScale)));
                // Keep at least the same number of measured pairs as the
                // longest supported lag of a normal frame. Never zero-pad.
                int extent=length;
                if(length!=Hop){
                    int first=begin,lastSample=begin+length-1;
                    while(first<lastSample&&audio[first]==audio[first+1])first++;
                    while(lastSample>first&&audio[lastSample]==audio[lastSample-1])lastSample--;
                    extent=lastSample-first+1;
                }
                int lastLag=HasRepeatedTurn(audio,begin,length,highest-lowest)?
                    Math.Min(MaxPeriod,extent-(Hop-MaxPeriod)):0;
                code[j]=(byte)MeasurePeriod(audio,begin,length,energy,levels,lastLag,correlations);
                for(int k=0;k<=10;k++)for(int n=k;n<length;n++)r[k]+=x[n]*x[n-k];
                double error=r[0]+1e-8;var coeff=new double[11];
                for(int k=1;k<=10;k++){
                    double cross=r[k];for(int l=1;l<k;l++)cross+=coeff[l]*r[k-l];
                    double reflection=Math.Max(-MaxReflection,Math.Min(MaxReflection,-cross/error));
                    var old=(double[])coeff.Clone();for(int l=1;l<k;l++)coeff[l]=old[l]+reflection*old[k-l];
                    coeff[k]=reflection;error=Math.Max(1e-9,error*(1-reflection*reflection));
                    code[j+k+1]=Byte(128+126*reflection);
                }
            }
            if(!word)return power>=measured/(double)Hop*MinimumRms?code:null;
            int used=count*Hop,tail=audio.Length-used;
            if(tail==0||tail>=Hop)return power>=count*MinimumRms?code:null;
            // Only the word spectrum represents this final partial interval.
            // Both sound and silence occupy time in the measured clip.
            double tailRms=CentredRms(audio,used,audio.Length);
            return power*Hop+tailRms*tail>=MinimumRms*audio.Length?code:null;
        }
        static double Difference(double[] frame,byte[] b,int j,ref PitchPrediction prediction)
        {
            j*=Stride;double score=0;
            double level=Math.Abs(frame[1]-b[j+1])/1500.0;
            // A silent interval measures timing and energy. Its stored
            // coefficients cannot identify a spectral shape or pitch.
            // A learned residual smaller than one envelope step has only
            // that fraction of a full step of support for its spectrum.
            double support=Math.Min(1,frame[1]);
            level+=.13*Math.Abs(support-(b[j+1]==0?0:1));
            if(support==0||b[j+1]==0)return level;
            for(int k=2;k<Stride;k++)score+=Math.Abs(frame[k]-b[j+k])/(255.0*(k<6?1:2));
            double pitch=frame[0]==0||b[j]==0?(frame[0]==b[j]?0:.13):Math.Min(.16,.3*Math.Abs(Math.Log(frame[0]/b[j])));
            // An unpitched observation remains possible. Only a compatible
            // voiced observation can benefit from a previously tested lag.
            if(frame[0]==0&&b[j]>0)pitch=prediction.Cost(pitch,b,j);
            return support*(score/6+pitch)+level;
        }
        public static double Distance(byte[] a,byte[] b)
        {
            return Alignment(a,b,null);
        }
        enum Step:byte { Both, Template, Sample }
        // Most comparisons need only two cost rows. Recover the alignment only
        // for the exemplar that actually receives a learning update.
        static double Alignment(byte[] a,byte[] b,Step[] steps,double limit=double.PositiveInfinity,Motif learned=null)
        {
            int m=a.Length/Stride,n=b.Length/Stride;
            if(m==0||n==0||m>n*1.9||n>m*1.9)return 1;
            double durationCost=.065*Math.Abs(Math.Log((double)m/n));
            if(durationCost>=limit)return limit;
            var prev=Enumerable.Repeat(1e5,n+1).ToArray();var row=new double[n+1];prev[0]=0;
            var frame=new double[Stride];
            // The recognition estimate must not choose its own teaching
            // samples. Recover training paths using measured features only.
            var hints=steps==null&&learned!=null?learned.PitchHints:null;
            int next=0;
            for(int i=1;i<=m;i++){
                // Decode each learned interval once for the whole cost row.
                // Small changes already in memory can distinguish two traces
                // even before their nearest feature bytes diverge.
                int start=(i-1)*Stride;
                frame[0]=learned==null?a[start]:learned.PeriodAt(i-1);
                var prediction=new PitchPrediction();
                if(hints!=null&&next<hints.Count&&hints[next].Frame==i-1){
                    prediction=new PitchPrediction(learned,hints[next++],b);
                }
                for(int k=1;k<Stride;k++)frame[k]=learned==null?a[start+k]:learned.SpectralFeatureAt(start+k);
                row[0]=1e5;
                double least=double.PositiveInfinity;
                for(int j=1;j<=n;j++){
                    double repeat=.025+Math.Min(prev[j],row[j-1]);
                    row[j]=Difference(frame,b,j-1,ref prediction)+Math.Min(prev[j-1],repeat);
                    if(row[j]<least)least=row[j];
                    if(steps!=null){
                        Step step=Step.Both;
                        if(prev[j-1]>repeat)step=prev[j]<=row[j-1]?Step.Template:Step.Sample;
                        steps[(i-1)*n+j-1]=step;
                    }
                }
                // Every path through later frames includes this row and all
                // additional costs are nonnegative. Preserve strict ties.
                if(least/Math.Max(m,n)+durationCost>=limit)return limit;
                var scratch=prev;prev=row;row=scratch;
            }
            return prev[n]/Math.Max(m,n)+durationCost;
        }
        internal static double MatchDistance(byte[] a,byte[] b,double limit){return Alignment(a,b,null,limit);}
        internal static double MatchDistance(Motif learned,byte[] sample,double limit){
            return Alignment(learned.Template,sample,null,limit,learned);
        }
        internal static Motif Closest(List<Motif> bank,byte[] sample,out List<Motif> tied){
            const double radius=.116,roundoff=1e-14;
            Motif winner=null;
            double best=radius,second=double.PositiveInfinity;
            tied=null;
            foreach(var sound in bank){
                // Alignment may return the cutoff without finishing. Leave
                // enough headroom to distinguish an actual tie from that value.
                double cutoff=Math.Min(radius,best+2*roundoff);
                double distance=MatchDistance(sound,sample,cutoff);
                if(distance>=cutoff)continue;
                if(distance<best){
                    if(winner!=null)second=best;
                    best=distance;winner=sound;
                }else second=Math.Min(second,distance);
            }
            if(second-best>roundoff)return winner;
            double bound=Math.Min(radius,best+2*roundoff);
            tied=new List<Motif>();
            foreach(var sound in bank){
                double distance=MatchDistance(sound,sample,bound);
                if(distance<bound&&distance-best<=roundoff)tied.Add(sound);
            }
            return null;
        }
        static void AdjustFeature(byte[] code,int index,byte[] residual,int slot,int observation,bool first=false){
            int updated=observation;
            if(!first){
                int previous=code[index]*256+unchecked((sbyte)residual[slot]);
                int error=observation-previous;
                updated=previous+Math.Sign(error)*((Math.Abs(error)+4)/8);
            }
            int rounded=(updated+128)/256;
            code[index]=(byte)rounded;
            residual[slot]=unchecked((byte)(updated-256*rounded));
        }
        static void Adapt(Motif motif,byte[] sample,double captured)
        {
            var template=motif.Template;
            bool identical=template.SequenceEqual(sample);
            if(motif.TemplateResidual==null&&motif.PeriodResidual==null&&identical&&!motif.ShouldSerializePitchHints())return;
            int frames=template.Length/Stride,columns=sample.Length/Stride;
            Step[] steps=null;
            if(!identical){steps=new Step[frames*columns];Alignment(template,sample,steps,double.PositiveInfinity,motif);}
            if(motif.TemplateResidual==null)motif.TemplateResidual=new byte[template.Length];
            int column=columns-1;var sum=new int[Stride];
            bool nextVoiced=false;Step following=Step.Template;
            bool nextSingle=false;
            double earlierReference=0,earlierOuter=0;
            for(int frame=frames-1;frame>=0;frame--){
                double pairedReference=earlierReference,outer=earlierOuter;
                int adjacent=pairedReference>0?1:0;
                earlierReference=earlierOuter=0;
                Array.Clear(sum,0,Stride);
                // Zero energy is an observation of silence, but the other
                // bytes in that interval have no acoustic support. Check the
                // full precision level before updating it for this exposure.
                bool silent=motif.SpectralFeatureAt(frame*Stride+1)==0;
                double period=motif.PeriodAt(frame);
                bool missing=!silent&&period==0;
                double shortest=silent||missing?double.PositiveInfinity:period,longest=silent?0:period;
                int count=0,sounding=0;Step step;
                do{
                    int source=column*Stride;
                    int level=sample[source+1];
                    sum[1]+=level;
                    if(level>0){
                        int heard=sample[source];
                        shortest=Math.Min(shortest,heard);longest=Math.Max(longest,heard);
                        sum[0]+=heard;
                        sounding++;
                        for(int k=2;k<Stride;k++)sum[k]+=sample[source+k];
                    }
                    count++;step=identical?Step.Both:steps[frame*columns+column];
                    if(step!=Step.Template)column--;
                }while(step==Step.Sample);
                // Each utterance contributes once per template frame, even when
                // several measured frames belong to the same sustained interval.
                // Include every audible observation and any measured prior.
                // Two lags near opposite sides of the prior can belong to
                // different harmonics even if each alone would pass.
                bool pitched=shortest>=MinPeriod&&longest<=MaxPeriod&&longest*longest<2*shortest*shortest;
                if(sounding>0&&missing){
                    // Both neighbouring template frames must have been voiced
                    // before this update. Reused columns or prolonged frames
                    // cannot act as independent flanks of the target.
                    double reference=0;
                    if(count==1&&step==Step.Both&&following==Step.Both&&
                        nextVoiced&&PitchContour.Voiced(motif,frame-1)){
                        reference=PitchContour.Reference(sample,(column+1)*Stride,0,out outer);
                        // Keep the original estimate, but don't infer the
                        // transition's timing from a stretched flank.
                        if(!nextSingle||column<0||!identical&&steps[(frame-1)*columns+column]!=Step.Both)outer=0;
                    }
                    // We walk backwards. At the later of two unresolved
                    // frames both earlier template rows are still untouched.
                    // Require distinct, one-to-one samples for the complete
                    // four-frame span, including both voiced outer rows.
                    // Identical codes have an implicit diagonal alignment.
                    // An audible but unpitched repeat must still test the fit.
                    if(count==1&&step==Step.Both&&following==Step.Both&&nextSingle&&nextVoiced&&
                        frame>=2&&column>=1&&PitchContour.Masked(motif,frame-1)&&PitchContour.Voiced(motif,frame-2)&&
                        (identical||steps[(frame-1)*columns+column]==Step.Both&&steps[(frame-2)*columns+column-1]==Step.Both)){
                        pairedReference=PitchContour.Reference(sample,(column+1)*Stride,-1,out outer);
                        earlierReference=PitchContour.Reference(sample,column*Stride,1,out earlierOuter);
                        if(pairedReference>0)adjacent=-1;
                    }
                    PitchEvidence.Hear(motif,frame,pitched?sum[0]/(double)sounding:0,captured,
                        pairedReference>0?pairedReference:reference,outer,adjacent);
                }else if(sounding>0&&(silent||pitched)){
                    // Clear any old padding even when the first audible
                    // observation has no unambiguous period of its own.
                    int observed=pitched?(sum[0]*256+sounding/2)/sounding:0;
                    if(motif.PeriodResidual==null&&silent&&observed%256==0)
                        template[frame*Stride]=(byte)(observed/256);
                    else if(silent||observed!=period*256){
                        if(motif.PeriodResidual==null)motif.PeriodResidual=new byte[frames];
                        AdjustFeature(template,frame*Stride,motif.PeriodResidual,frame,observed,silent);
                    }
                }
                nextSingle=count==1&&(frame==frames-1||following==Step.Both);
                following=step;
                nextVoiced=!silent&&period>=MinPeriod&&period<=MaxPeriod;
                for(int k=1;k<Stride;k++){
                    int measured=k==1?count:sounding;
                    if(measured==0)break;
                    int p=frame*Stride+k;
                    int observation=(sum[k]*256+measured/2)/measured;
                    AdjustFeature(template,p,motif.TemplateResidual,p,observation,silent&&k>=2);
                }
            }
        }
        public static Motif Hear(Bird s,byte[] code,string session)
        {
            Motif sound;
            TryHear(s,code,session,s.VisiblePerson,s.ObservationTime,s.Station,out sound);
            return sound;
        }
        internal static bool TryHear(Bird s,byte[] code,string session,Person partner,double captured,Place station,out Motif best)
        {
            best=null;
            if(s.Paused||s.Action==Act.Uyuyor||!(captured>=0&&captured<=s.ObservationTime)||
                !ValidTemplate(code))return false;
            List<Motif> tied;
            best=Closest(s.Sounds,code,out tied);
            if(best==null&&tied==null){
                if(s.Sounds.Count>=64)best=s.Attention.Candidate(captured,code,out tied);
                else{
                    best=new Motif{Number=NextNumber(s),First=captured,Template=(byte[])code.Clone()};
                    s.Sounds.Add(best);Life.Log(s,"Yeni bir ses örüntüsü duydu · "+best);
                }
            }
            if(tied!=null){
                s.Attention.HearUnresolved(s,tied,captured);
                return true;
            }
            if(best.Heard>0)Adapt(best,code,captured);
            s.Attention.Hear(s,best,captured);
            best.Heard++;best.Last=Math.Max(best.Last,captured);best.Locations[(int)station]++;
            if(best.Session!=session){best.Sessions++;best.Session=session;}
            if(best.Number==0&&best.Heard>=3&&captured-best.First>=14)Promote(s,best);
            if(best.Number>0){SocialLearning.Hear(s,partner,best,captured);Life.Care(s,"Sesini dinledi · "+best);}
            return true;
        }
        static int NextNumber(Bird s)
        {
            int largest=s.Sounds.Count==0?0:s.Sounds.Max(m=>m.Number);
            if(largest<Int32.MaxValue)return largest+1;
            return Enumerable.Range(1,65).First(id=>s.Sounds.All(m=>m.Number!=id));
        }
        static void Promote(Bird s,Motif candidate)
        {
            Motif replace=null;double least=Double.PositiveInfinity;
            foreach(var sound in s.Sounds){
                double age=s.Time-sound.Last;
                if(age<180 || (s.Action==Act.Sesleniyor&&s.VocalMotif==sound.Number))continue;
                double social=0;
                foreach(var person in s.People){
                    var link=person.SoundLinks.FirstOrDefault(x=>x.Number==sound.Number);
                    if(link!=null)social=Math.Max(social,link.Evidence(s));
                }
                double value=2*Math.Exp(-age/(7200*s.Traits.Retention))
                    +Math.Log(1+sound.Heard)*.45+Math.Min(6,sound.Sessions)*.19+sound.Skill
                    +Math.Min(5,sound.Rewards)*.3+2*social+1.6*Math.Max(sound.FoodExpectation,sound.WaterExpectation);
                if(value<least){replace=sound;least=value;}
            }
            if(replace==null)return;
            int number=NextNumber(s);
            s.Sounds.Remove(replace);
            foreach(var p in s.People)p.SoundLinks.RemoveAll(x=>x.Number==replace.Number);
            if(s.VocalMotif==replace.Number)s.VocalMotif=0;
            candidate.Number=number;s.Sounds.Add(candidate);s.Attention.Promoted(candidate);
            Life.Log(s,"Tekrarlanan yeni bir sesi hatırlıyor · "+candidate);
        }
        public static Motif Rehearse(Bird s)
        {
            var spoken=s.Mind.Language.Choose(s,s.Sounds.Any(m=>m.Ready(s.Time)),false);
            if(spoken!=null)return Practice(s,spoken);
            var motifs=s.Sounds.Where(a=>a.Ready(s.Time)).ToArray();
            if(motifs.Length==0)return null;
            var vocal=MotorPool.Alternatives(s,motifs.Length);
            for(int i=0;i<motifs.Length;i++){
                var m=motifs[i];
                double visits=m.Locations[(int)s.Station];
                vocal.Project(i,visits/(visits+1));
                vocal.Project(i,m.Rewards/(1.0+m.Rewards));
                vocal.Project(i,SocialLearning.Affinity(s,m.Number));
            }
            int fired=vocal.Recruit(s);
            return fired<0?null:Practice(s,motifs[fired]);
        }
        internal static Motif Practice(Bird s,Motif chosen)
        {
            double ceiling=Math.Min(.96,.12+.03*Math.Min(16,chosen.Heard)+.07*Math.Min(4,chosen.Sessions)+.02*Math.Min(4,chosen.Rewards));
            chosen.Skill+=.15*s.Traits.LearningRate*Math.Max(0,ceiling-chosen.Skill);chosen.Attempts++;chosen.LastAttempt=s.Time;
            Life.AddNote(chosen.Trials,s.Time,"Üretim düzeyi %"+Math.Round(100*chosen.Skill),32);
            s.VocalMotif=chosen.Number;s.LastPractice=s.Time;Life.Log(s,"Kendiliğinden taklit denedi · "+chosen);
            return chosen;
        }
        public static Motif CurrentVoice(Bird s)
        {
            return s.VocalMotif<0?s.Mind.Language.Find(s.VocalMotif):s.Sounds.FirstOrDefault(x=>x.Number==s.VocalMotif);
        }
        public static bool Reward(Bird s)
        {
            var m=CurrentVoice(s);
            if(m==null||m.Attempts==0||s.Time-m.LastAttempt>120||m.LastReward>=m.LastAttempt)return false;
            m.Rewards++;m.LastReward=m.LastAttempt;Life.AddNote(m.Reinforcements,s.Time,"Olumlu karşılık",32);
            Life.Care(s,"Taklidine karşılık verildi · "+m);return true;
        }
        public static byte[] Render(Motif m)
        {
            if(m.Number<0&&m.Envelope!=null&&m.Envelope.Length>=WordVoice.Width)return WordVoice.Render(m);
            int intervals=m.Template.Length/Stride;
            int frames=Math.Max(1,(int)(intervals*(.40+.60*m.Skill)));
            var samples=new short[frames*Hop];var history=new double[10];var rng=new Random(m.Number*157+m.Attempts);
            var voice=new VocalPulse();
            var pressure=new VocalLevel(m,samples);
            double deemphasis=0;
            // Timing belongs to the whole heard pattern. An abbreviated
            // production still draws on the middle and end of that pattern.
            int firstSample=0;
            for(int source=0;source<intervals;source++){
                int endSample=pressure.End(source);
                int j=source*Stride;
                double level=m.SpectralFeatureAt(j+1);
                if(level==0){
                    // This interval supplied no excitation. Its placeholder
                    // coefficients must not ring or move the next pulse.
                    Array.Clear(history,0,history.Length);
                    voice=default(VocalPulse);deemphasis=0;firstSample=endSample;
                    continue;
                }
                double gain=Math.Pow(level/255.0,2)*.65;
                voice.Interval(m,source,firstSample,endSample,samples.Length/intervals);
                // In the absence of a pitch it is the measured spectral
                // envelope that distinguishes one noise from another.
                bool unvoiced=pressure.Unvoiced(source);
                double pole=unvoiced?PreEmphasis:.74;
                var a=new double[11];double residual=1;
                for(int k=1;k<=10;k++){
                    double measured=(m.SpectralFeatureAt(j+1+k)-128)/126.0;
                    double r=unvoiced?Math.Max(-MaxReflection,Math.Min(MaxReflection,measured)):
                        measured*(.58+.39*m.Skill);
                    var old=(double[])a.Clone();for(int l=1;l<k;l++)a[l]=old[l]+r*old[k-l];a[k]=r;residual*=1-r*r;
                }
                for(int p=firstSample;p<endSample;p++){
                    double excitation=voice.Sample(p,rng.NextDouble()*2-1);
                    double v=excitation*gain*Math.Sqrt(Math.Max(.01,residual));
                    for(int k=1;k<=10;k++)v-=a[k]*history[k-1];
                    Array.Copy(history,0,history,1,9);history[0]=v;
                    deemphasis=pole*deemphasis+v;
                    pressure.Add(source,p,deemphasis*4);
                }
                firstSample=endSample;
            }
            pressure.Finish();
            return Wav(samples);
        }
        public static byte[] Wav(short[] samples)
        {
            using(var output=new MemoryStream())using(var w=new BinaryWriter(output)){
                var ascii=System.Text.Encoding.ASCII;w.Write(ascii.GetBytes("RIFF"));w.Write(36+samples.Length*2);
                w.Write(ascii.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(Rate);w.Write(Rate*2);w.Write((short)2);w.Write((short)16);
                w.Write(ascii.GetBytes("data"));w.Write(samples.Length*2);foreach(short x in samples)w.Write(x);w.Flush();return output.ToArray();
            }
        }
    }
}
