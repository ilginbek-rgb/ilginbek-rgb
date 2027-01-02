using System;

namespace Tunek
{
    // Session-local prediction of the next accepted tonal spectrum.
    // No source label, identity score, waveform or action enters the fit.
    internal sealed class CallTransition
    {
        const int Bands=PeerCall.Bands,Parts=PeerCall.Phases,Size=Bands*Parts;
        const double Retain=.95,Span=8;
        internal struct Trial {
            internal long Prior;
            internal double At,OrderShare,MeanError,FlatError,OrderedError,Error;
            internal CallShift.Trial? Shift;
        }
        // Every third has unit mass. A complete preceding call contributes
        // one row of evidence per third, regardless of its frame count.
        readonly double[] mass=new double[Size],total=new double[Size];
        readonly double[] joint=new double[Size*Size];
        readonly double[] input=new double[Size],next=new double[Size];
        readonly double[] flat=new double[Size],ordered=new double[Size];
        double weight,power,cross,share;
        double previousStart,previousEnd,previousLength,issued;
        bool pending,hardware;
        CallShift shifts;
        internal long Triples {get{return shifts==null?0:shifts.Triples;}}
        internal long Timed {get{return shifts==null?0:shifts.Timed;}}
        internal long Pairs {get;private set;}
        internal Trial? Latest {get;private set;}

        internal void Interrupt(){
            pending=false;Latest=null;previousLength=0;
            if(shifts!=null)shifts.Interrupt();
            Array.Clear(input,0,Size);Array.Clear(next,0,Size);
        }
        internal void Clear(){
            Interrupt();Pairs=0;weight=power=cross=share=0;
            if(shifts!=null)shifts.Clear();
            Array.Clear(mass,0,Size);Array.Clear(total,0,Size);
            Array.Clear(joint,0,joint.Length);
            Array.Clear(flat,0,Size);Array.Clear(ordered,0,Size);
        }
        internal Trial? Current(double now){
            if(!Latest.HasValue||!(now>=Latest.Value.At)||!CameraTimeline.WithinGap(now,Latest.Value.At,Span))
                return null;
            return Latest;
        }
        bool Decode(byte[] shape){
            if(shape==null||shape.Length!=Size)return false;
            for(int start=0;start<Size;start+=Bands){
                double sum=0;
                for(int i=start;i<start+Bands;i++)sum+=shape[i];
                if(sum==0)return false;
                for(int i=start;i<start+Bands;i++)next[i]=shape[i]/sum;
            }
            return true;
        }

        // Compare order with the same model after replacing each input
        // third by the average of all three. Both predict the full output
        // and shrink each row toward one observation of its pooled mean.
        void Predict(double[] cue){
            share=Life.Unit(cross/(power+.0001));
            for(int j=0;j<Size;j++){
                double mean=total[j]/weight,withOrder=0,without=0;
                for(int b=0;b<Bands;b++){
                    double exposure=0,observed=0,x=0;
                    for(int i=b;i<Size;i+=Bands){
                        double value=joint[i*Size+j];
                        withOrder+=cue[i]*(value+mean)/(mass[i]+1);
                        x+=cue[i];observed+=value;exposure+=mass[i];
                    }
                    without+=x*(observed+Parts*mean)/(exposure+Parts);
                }
                flat[j]=without/Parts;ordered[j]=withOrder/Parts;
            }
        }

        // The outcome updates the weight of order only after scoring
        // the frozen mixture. Display total variation averaged over thirds.
        void Score(double at){
            var t=new Trial{Prior=Pairs,At=at,OrderShare=share};
            double xx=0,xy=0;
            for(int j=0;j<Size;j++){
                double y=next[j]-flat[j],d=ordered[j]-flat[j];
                t.MeanError+=Math.Abs(next[j]-total[j]/weight)/(2*Parts);
                t.FlatError+=Math.Abs(y)/(2*Parts);
                t.OrderedError+=Math.Abs(y-d)/(2*Parts);
                t.Error+=Math.Abs(y-share*d)/(2*Parts);
                xx+=d*d;xy+=y*d;
            }
            if(shifts!=null)t.Shift=shifts.Complete(input,next);
            Latest=t;
            power=Retain*power+xx;cross=Retain*cross+xy;
        }
        void Learn(){
            weight=Retain*weight+1;
            for(int i=0;i<Size;i++){
                total[i]=Retain*total[i]+next[i];
                mass[i]=Retain*mass[i]+input[i];
                for(int j=0;j<Size;j++){
                    int k=i*Size+j;
                    joint[k]=Retain*joint[k]+input[i]*next[j];
                }
            }
            if(Pairs<long.MaxValue)Pairs++;
        }

        // The decoder can finish after the next clip has started.
        // On the device path require a forecast ready by capture onset,
        // even if both deliveries appear to fit on the simulation clock.
        internal void Observe(PeerListening clip,byte[] shape,double now,Func<double> clock=null){
            bool device=clip.DeviceTime.HasValue;
            double start=clip.Start,end=clip.At;
            if(device&&!clip.DeviceTime.Value.TryClip(out start,out end)||
                !(start>=0&&end>start&&end<=1e12&&now>=0&&now<=1e12)){
                Interrupt();return;
            }
            if(pending&&hardware==device&&end<=previousEnd)return;
            double available=device?(clock==null?SpeakerBinding.Clock:clock()):now;
            if(!(available>=0&&available<=1e12)||!VisualClock.By(end,available)||
                !CameraTimeline.WithinGap(available,end,Span)||!Decode(shape)){Interrupt();return;}
            Latest=null;
            bool connected=pending&&hardware==device&&VisualClock.By(previousEnd,start)&&
                CameraTimeline.WithinGap(start,previousEnd,Span)&&
                (device?clip.DeviceTime.Value.ByStart(issued):VisualClock.By(issued,start));
            if(connected){
                if(Pairs>0)Score(now);
                Learn();
            }else if(shifts!=null)shifts.Interrupt();
            if(Pairs>0)Predict(next);
            // Use capture samples rather than subtracting two large
            // device timestamps or using the decoder's delivery delay.
            double length=device?Math.Round(clip.DeviceTime.Value.Duration*Acoustics.Rate)/Acoustics.Rate:end-start;
            if(connected){
                if(shifts==null)shifts=new CallShift();
                double contrast=(length-previousLength)/(length+previousLength);
                double interval=start-previousStart;
                // Only the earlier clip has a completed onset interval.
                double fraction=interval>0?Life.Unit(previousLength/interval):0;
                shifts.Issue(input,next,flat,ordered,share,interval,contrast,fraction);
            }
            Array.Copy(next,input,Size);
            previousStart=start;previousEnd=end;previousLength=length;hardware=device;pending=true;
            issued=device?(clock==null?SpeakerBinding.Clock:clock()):now;
            if(!(issued>=available&&issued<=1e12))Interrupt();
        }
    }
}
