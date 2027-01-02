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
        readonly double[] tissue=new double[Count],reference=new double[Count];
        bool haveTissue;
        internal readonly GripForecast Forecast=new GripForecast();
        double last=double.NegativeInfinity,start,priorAt,totalHeld,totalNow;
        string support;
        bool away,waiting;
        long sequence;
        double shiftedAt,resultAt;
        internal struct Comparison
        {
            internal double Span,Redistributed,ProfileError;
            internal double? TissueError,ReferenceError;
        }
        Comparison? result;
        internal Comparison? Latest {get;private set;}
        internal double? Error {get{return Latest.HasValue?(double?)Latest.Value.ProfileError:null;}}
        internal Comparison? Across(RoomTravel.RailShiftReading change){
            return sequence==change.Sequence&&shiftedAt==change.At?result:null;
        }
        internal void Clear(){
            Break();Forecast.Clear();sequence=0;shiftedAt=0;result=null;
        }
        void Break(){
            Forecast.Interrupt();
            last=double.NegativeInfinity;waiting=haveTissue=false;Latest=null;support=null;
        }
        static double Difference(double[] a,double[] b){
            double sum=0;
            for(int i=0;i<Count;i++)sum+=Math.Abs(a[i]-b[i]);
            return Math.Min(1,.5*sum);
        }
        Comparison Compare(double span){
            // A changing grip can disagree with its own recent history
            // even if the two endpoint distributions are identical.
            return new Comparison{Span=span,Redistributed=Difference(held,instant),
                ProfileError=Difference(profile,instant),
                TissueError=haveTissue?(double?)Difference(tissue,instant):null,
                ReferenceError=haveTissue?(double?)Difference(reference,instant):null};
        }
        // The sensory circuit may be cleared as soon as the support is
        // obscured. Retain the last completed tissue states by value. These
        // are forecasts of the pressure pattern, never observations of it.
        bool Snapshot(PlantarAfferents units,double now){
            if(units==null||!units.AtAnchor(now)||units.ElapsedMs==0)return false;
            double fast=0,slow=0;
            for(int i=0;i<Count;i++){
                tissue[i]=units.Strain(i);reference[i]=units.Reference(i);
                if(!(tissue[i]>=0&&reference[i]>=0))return false;
                fast+=tissue[i];slow+=reference[i];
            }
            if(!(fast>1e-8&&slow>1e-8&&SensoryTrace.Finite(fast)&&SensoryTrace.Finite(slow)))return false;
            for(int i=0;i<Count;i++){tissue[i]/=fast;reference[i]/=slow;}
            return true;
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
            totalNow=total;
            for(int i=0;i<Count;i++)instant[i]=pads[i]/total;
            return true;
        }
        internal void Observe(Bird b,BirdMotion m,double[] pads,double now,RoomTravel.RailShiftReading? change,
            PlantarAfferents units=null){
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
                sequence=c.Sequence;shiftedAt=c.At;Latest=null;Forecast.Interrupt();
                if(waiting)priorAt=last;
                else Break();
            }
            // The solver can finish before the displayed toes have been
            // resampled. Never use those old toes as an after-measurement.
            if(change.HasValue&&now==shiftedAt)return;
            if(pads==null||!Sample(m,pads)){
                if(now==resultAt)result=null;
                Break();return;
            }
            if(waiting){
                resultAt=now;result=Compare(now-priorAt);
                Break();
            }
            if(double.IsNegativeInfinity(last)){
                Array.Copy(instant,profile,Count);Array.Copy(instant,held,Count);
                totalHeld=totalNow;
                haveTissue=Snapshot(units,now);
                start=last=now;away=b.Room.Abroad;support=b.Room.GripSession;
                return;
            }
            if(dt==0){
                // A revised load can change tissue dynamics even if both
                // feet retain exactly the same shares of that load.
                if(Difference(held,instant)>1e-10||Math.Abs(totalNow-totalHeld)>1e-10){
                    Break();if(now==resultAt)result=null;
                }
                return;
            }
            // Only the preceding pattern was available over this interval.
            // Score the new one before letting it drive the next interval.
            Forecast.Observe(now,units,start,instant);
            double gain=1-Math.Exp(-dt/Horizon);
            for(int i=0;i<Count;i++)profile[i]+=gain*(held[i]-profile[i]);
            if(now-start>=.05-SensoryTrace.TimeTolerance)Latest=Compare(dt);
            Array.Copy(instant,held,Count);
            totalHeld=totalNow;
            haveTissue=Snapshot(units,now);
            last=now;
        }
    }
}
