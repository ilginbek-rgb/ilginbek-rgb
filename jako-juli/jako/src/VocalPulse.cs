using System;

namespace Tunek
{
    // One voiced run in the short-time predictor. Adjacent measured cycles
    // share a transition, without changing the remembered periods.
    internal struct VocalPulse
    {
        double phase,next,tail,last;
        double left,step,right,speed;
        int first,end,span;

        static double RateAt(Motif m,int frame,double speed){
            int index=frame*Acoustics.Stride;
            if(index<0||index>m.Template.Length-Acoustics.Stride||m.SpectralFeatureAt(index+1)==0)return 0;
            double period=m.PeriodAt(frame);
            return period>0?speed/period:0;
        }

        internal void Interval(Motif m,int frame,int begin,int limit,int width){
            first=begin;end=limit;
            // Width is shared by the two sides even when integer sample
            // allocation gives them different lengths. Keep a steady core.
            span=Math.Min(Acoustics.Rate/200,width/3);
            speed=1.2+.65*(1-m.Skill);
            step=RateAt(m,frame,speed);
            // No pulse tail or pitch interpolation in an unvoiced interval.
            if(step==0){next=tail=last=0;return;}
            left=RateAt(m,frame-1,speed);
            right=RateAt(m,frame+1,speed);
        }

        internal double Increment(int sample){
            // Mirrored weights about a boundary conserve total phase.
            int distance=Math.Min(sample-first,end-1-sample);
            if(distance>=span||step==0)return step;
            double other=sample-first<span?left:right;
            if(other==0||other==step)return step;
            double u=(span-distance-.5)/(2*span);
            return step+(other-step)*u*u*(3-2*u);
        }

        internal double Sample(int sample,double noise){
            if(step==0)return noise;
            double advance=Increment(sample);
            double result=next+.04*noise;
            next=tail;tail=last;last=0;
            phase+=advance;
            if(phase<1)return result;
            phase-=1;
            // The crossing lies t samples before this sample. Distribute its
            // area over four samples of a raised cosine. Opposite weights
            // cancel in pairs, so area is independent of the crossing time.
            double t=Math.Min(1,phase/advance);
            double weight=.15*Math.Sqrt(speed/advance);
            double a=t*(Math.PI/2),x=Math.Cos(a),y=Math.Sin(a);
            next+=weight*(1+y);
            tail+=weight*(1+x);
            last=weight*(1-y);
            return result+weight*(1-x);
        }
    }
}
