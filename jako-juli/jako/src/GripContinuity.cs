using System;

namespace Tunek
{
    // Receptive only. Predict how the two soles share pressure during one
    // uninterrupted grip. A correction by the solver is not a stride and
    // cannot teach this predictor what normal pressure drift looks like.
    internal sealed class GripContinuity
    {
        const int Count=2*GripMemory.Pads;
        const double Horizon=.25; // simulation seconds, not a measured avian constant
        readonly double[] profile=new double[Count],instant=new double[Count],held=new double[Count];
        double last=double.NegativeInfinity,start,priorAt;
        string support;
        bool away,waiting;
        long sequence;
        double shiftedAt;
        internal struct Comparison
        {
            internal double Span,Redistributed;
        }
        Comparison? result;
        internal double? Error {get;private set;}
        internal Comparison? Across(RoomTravel.RailShiftReading change){
            return sequence==change.Sequence&&shiftedAt==change.At?result:null;
        }
        internal void Clear(){
            Break();sequence=0;shiftedAt=0;result=null;
        }
        void Break(){
            last=double.NegativeInfinity;waiting=false;Error=null;support=null;
        }
        static double Difference(double[] a,double[] b){
            double sum=0;
            for(int i=0;i<Count;i++)sum+=Math.Abs(a[i]-b[i]);
            return Math.Min(1,.5*sum);
        }
        bool Sample(BirdMotion motion,double[] pads){
            double total=0;
            for(int i=0;i<2;i++){
                var f=motion.Feet[i];
                if(!(f.Load>=.01&&f.Load<=1&&f.Lift==0&&f.Grip>=.9&&f.Grip<=1))return false;
                for(int group=0;group<2;group++){
                    double sum=0;
                    int from=i*GripMemory.Pads+group*6;
                    for(int j=from;j<from+6;j++){
                        if(!(pads[j]>=0&&SensoryTrace.Finite(pads[j])))return false;
                        sum+=pads[j];
                    }
                    if(!(sum>1e-8))return false;
                    total+=sum;
                }
            }
            if(!SensoryTrace.Finite(total))return false;
            for(int i=0;i<Count;i++)instant[i]=pads[i]/total;
            return true;
        }
        internal void Observe(Bird b,BirdMotion m,double[] pads,double now,RoomTravel.RailShiftReading? change){
            if(!SensoryTrace.Finite(now)||b.Paused||!b.Vitals.Alive||now<last||waiting&&now<shiftedAt){Clear();return;}
            if(b.Moving||b.Room.Travelling||b.Room.Blocked){Break();return;}
            double dt=now-last;
            // The samples on either side may each be up to one sensory
            // interval away. No integration through the missing instant.
            if((waiting?now-shiftedAt:dt)>PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance||
               away!=b.Room.Abroad||support!=b.Room.GripSession)Break();
            if(change.HasValue&&(change.Value.Sequence!=sequence||change.Value.At!=shiftedAt)){
                var c=change.Value;
                result=null;
                // Only one identified discontinuity can be bracketed.
                // Same-time or already stale pre-contact cannot count.
                waiting=!waiting&&last<c.At&&c.At==now&&last-start>=.05-SensoryTrace.TimeTolerance&&
                    now-last<=PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance;
                sequence=c.Sequence;shiftedAt=c.At;Error=null;
                if(waiting)priorAt=last;
                else Break();
            }
            // The solver can finish before the displayed toes have been
            // resampled. Never use those old toes as an after-measurement.
            if(change.HasValue&&now==shiftedAt)return;
            if(pads==null||!Sample(m,pads)){Break();return;}
            if(waiting){
                result=new Comparison{Span=now-priorAt,Redistributed=Difference(profile,instant)};
                Break();
            }
            if(double.IsNegativeInfinity(last)){
                Array.Copy(instant,profile,Count);Array.Copy(instant,held,Count);
                start=last=now;away=b.Room.Abroad;support=b.Room.GripSession;
                return;
            }
            if(dt==0){
                if(Difference(held,instant)>1e-10){Break();result=null;}
                return;
            }
            // Only the preceding pattern was available over this interval.
            // Score the new one before letting it drive the next interval.
            double gain=1-Math.Exp(-dt/Horizon);
            for(int i=0;i<Count;i++)profile[i]+=gain*(held[i]-profile[i]);
            if(now-start>=.05-SensoryTrace.TimeTolerance)Error=Difference(profile,instant);
            Array.Copy(instant,held,Count);
            last=now;
        }
    }
}
