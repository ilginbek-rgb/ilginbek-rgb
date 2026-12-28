using System;

namespace Tunek
{
    // The encoder measures level before pre-emphasis. A noise source with
    // fixed variance can put far more energy through a resonant filter than
    // was heard. Compare the reconstructed pressure with the remembered RMS
    // before applying the output limiter or the onset and release envelopes.
    internal sealed class VocalLevel
    {
        const double Peak=14500;
        struct Interval {
            internal int End;
            internal bool Unvoiced;
            internal double Target,Produced,Scale;
        }
        readonly Interval[] windows;
        readonly double[] drive;
        readonly short[] samples;

        internal VocalLevel(Motif m,short[] samples){
            this.samples=samples;
            int count=m.Template.Length/Acoustics.Stride;
            windows=new Interval[count];
            int start=0;
            bool mixed=false;
            for(int i=0;i<count;i++){
                int end=(int)(((long)(i+1)*samples.Length+count-1)/count);
                double level=m.SpectralFeatureAt(i*Acoustics.Stride+1);
                double rms=32768.0/Peak/Acoustics.LevelScale*Math.Pow(level/255,2);
                windows[i].End=end;
                windows[i].Target=rms*rms*(end-start);
                windows[i].Unvoiced=level>0&&m.PeriodAt(i)==0;
                mixed|=windows[i].Unvoiced;
                start=end;
            }
            if(mixed)drive=new double[samples.Length];
        }

        internal int End(int i){return windows[i].End;}
        internal bool Unvoiced(int i){return windows[i].Unvoiced;}

        void Write(int p,double value){
            double fade=Math.Min(1,Math.Min(p,samples.Length-1-p)/160.0);
            samples[p]=(short)(Peak*Math.Tanh(value)*fade);
        }

        internal void Add(int frame,int p,double value){
            if(drive==null){Write(p,value);return;}
            drive[p]=value;
            windows[frame].Produced+=value*value;
        }

        double ScaleAt(int frame){
            // Triangular weighting on the actual synthesized lengths. Never
            // carry gain across a measured pause. A faint unvoiced interval
            // has correspondingly little influence on a neighbouring vowel.
            double target=0,produced=0,unvoiced=0;
            const int radius=2;
            for(int side=-1;side<=1;side+=2){
                for(int d=side<0?0:1;d<=radius;d++){
                    int i=frame+side*d;
                    if(i<0||i>=windows.Length||windows[i].Target==0)break;
                    double weight=radius+1-d;
                    target+=weight*windows[i].Target;
                    produced+=weight*windows[i].Produced;
                    if(windows[i].Unvoiced)unvoiced+=weight*windows[i].Target;
                }
            }
            if(unvoiced==0||produced<=target)return 1;
            // Undo only the excess, in proportion to the aperiodic evidence.
            // Fully voiced windows pass unchanged. No weak sound is boosted.
            return 1/Math.Sqrt(1+(unvoiced/target)*(produced/target-1));
        }

        internal void Finish(){
            if(drive==null)return;
            for(int i=0;i<windows.Length;i++)windows[i].Scale=ScaleAt(i);
            for(int i=0;i<windows.Length;i++){
                if(windows[i].Target==0)continue;
                int start=i==0?0:End(i-1),end=End(i);
                double scale=windows[i].Scale;
                double left=i==0||windows[i-1].Target==0?scale:.5*(windows[i-1].Scale+scale);
                double right=i+1==windows.Length||windows[i+1].Target==0?scale:.5*(windows[i+1].Scale+scale);
                for(int p=start;p<end;p++){
                    double t=(p-start+.5)/(end-start);
                    Write(p,drive[p]*(left+(right-left)*t));
                }
            }
        }
    }
}
