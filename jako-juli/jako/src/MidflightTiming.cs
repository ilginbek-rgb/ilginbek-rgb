using System;
using System.Windows;
using System.Xml.Serialization;

namespace Tunek
{
    // Not all early delays stretch the rest of the flight. Allow the
    // observations to support an offset or even the opposite relationship.
    public struct FlightRelation
    {
        [XmlAttribute] public double Middle,Arrival,MiddleVariance,ArrivalVariance,Covariance;
        internal double Estimate(double time){
            double dx=time-Middle;
            if(MiddleVariance<1e-6||dx*dx>6.25*MiddleVariance||Covariance==0)return 0;
            double result=Arrival+dx*Covariance/MiddleVariance;
            return result>time&&result<=16?result:0;
        }
        internal void Learn(double time,double observed,double rate){
            double dx=time-Middle,dy=observed-Arrival,keep=1-rate;
            MiddleVariance=keep*(MiddleVariance+rate*dx*dx);
            ArrivalVariance=keep*(ArrivalVariance+rate*dy*dy);
            Covariance=keep*(Covariance+rate*dx*dy);
            Middle+=rate*dx;Arrival+=rate*dy;
        }
        internal bool Valid(){
            return Middle>0&&Middle<Arrival&&Arrival<=16&&MiddleVariance>=0&&ArrivalVariance>=0&&
                MiddleVariance<=Middle*(16-Middle)+1e-9&&ArrivalVariance<=Arrival*(16-Arrival)+1e-9&&
                Covariance*Covariance<=MiddleVariance*ArrivalVariance+1e-8;
        }
    }

    // The projected halfway point is observable from the body alone. Its
    // time relative to entry into the near zone is learned, never obtained
    // from the planned detour, animation phase or scheduled duration.
    public sealed class MidflightTiming
    {
        [XmlAttribute] public double Mass,Fraction;
        public PaceComparison Quality=new PaceComparison(),Alternative=new PaceComparison();
        public FlightRelation Relation;
        public FlightArc Arc;
        double recent;

        internal void Learn(MidflightTrial trial,double seconds,double rate){
            if(trial.Arc.Measured){
                if(Arc==null)Arc=new FlightArc();
                Arc.Learn(trial.Arc,trial.Halfway,trial.ClockEstimate??trial.Initial,seconds,rate);
            }
            if(trial.Candidate>0)Quality.Compare(trial.Initial,trial.Candidate,seconds);
            int sign=Math.Sign(Relation.Covariance);
            if(trial.Alternate>0&&trial.Direction==sign)
                Alternative.Compare(trial.Reference(seconds),trial.Alternate,seconds);
            double added=Math.Min(1,rate);
            double sample=trial.Halfway/seconds;
            double gain=added/(Mass+added);
            Relation.Learn(trial.Halfway,seconds,gain);
            if(sign!=Math.Sign(Relation.Covariance)&&Alternative.Checks>0)Alternative=new PaceComparison();
            if(Mass>=2&&trial.Candidate>0){
                // A single unusual crossing has limited influence. The
                // previous one can accelerate adaptation only after its
                // fraction has predicted a separate completed crossing.
                double error=trial.Candidate-seconds,loss=error*error;
                gain/=Math.Sqrt(1+loss);
                if(recent>0){
                    double miss=Math.Min(16,trial.Halfway/recent)-seconds;
                    double trust=Math.Max(0,(loss-miss*miss)/(1+loss+miss*miss));
                    gain+=trust*(added/(1+added)-gain);
                }
            }
            Fraction+=(sample-Fraction)*gain;
            recent=sample;
            Mass=Math.Min(16,Mass+added);
        }
        internal bool Valid(){
            return Mass>0&&Mass<=16&&Fraction>0&&Fraction<1&&Quality!=null&&Quality.Valid()&&
                (Arc==null||Arc.Valid()&&Math.Min(16,Arc.Moments.Mass)<=Mass+1e-10)&&
                Relation.Valid()&&Alternative!=null&&Alternative.Valid()&&Alternative.Checks<=Quality.Checks+1e-10;
        }
    }

    // Interpolate only inside a witnessed segment. Both corrections vanish
    // at its endpoints. A default value is exactly the original chord.
    internal struct FlightSegment
    {
        Vector second,third;
        double alongSecond,alongThird;
        internal static FlightSegment Fit(Vector bend,Vector change,Vector direction,double advance,double length){
            double a=Vector.Multiply(bend,direction)/advance,b=Vector.Multiply(change,direction)/advance;
            // On [0,1] the derivatives of f(f-1) and f²(f-1) have magnitude
            // at most one. Bound both the forward slope and lateral excursion.
            if(!(Math.Abs(a)+Math.Abs(b)<1&&bend.Length+change.Length<=length))
                return default(FlightSegment);
            return new FlightSegment{second=bend,third=change,alongSecond=a,alongThird=b};
        }
        internal double Fraction(double chord){
            if(!(chord>0&&chord<1)||Math.Abs(alongSecond)+Math.Abs(alongThird)<1e-12)return chord;
            double lo=0,hi=1;
            for(int i=0;i<40;i++){
                double f=(lo+hi)*.5;
                double distance=f+f*(f-1)*(alongSecond+f*alongThird);
                if(distance<chord)lo=f;else hi=f;
            }
            return (lo+hi)*.5;
        }
        internal Vector Correction(double f){return f*(f-1)*(second+f*third);}
    }

    // Backward divided differences on the actual, possibly uneven, clock.
    // Each extra order must agree across adjacent intervals before use.
    // No target path, scheduled duration or sample after the crossing.
    internal struct FlightSamples
    {
        Vector velocity,bend,change;
        double last,previous;
        int intervals;
        bool smooth,steady;
        static bool Consistent(Vector current,Vector prior){
            return (current-prior).LengthSquared<.16*current.LengthSquared;
        }
        internal FlightSegment Observe(Vector step,Vector direction,double advance,double dt,double stamp=0){
            double slack=VisualClock.RoundingAllowance(stamp);
            if(!(advance>0&&dt>0&&dt<=FlightTimingTrace.FineSampleGap+slack)){
                this=default(FlightSamples);return default(FlightSegment);
            }
            // The 3:1 check uses three timestamps with coefficients 1,-4,3.
            // Allow twice the error of one interval, still capped at 0.5 us.
            double tolerance=Math.Min(VisualClock.CaptureSlackLimit,2*slack);
            if(dt>3*last+tolerance||last>3*dt+tolerance)intervals=0;
            Vector v=step/dt;
            Vector q=intervals>=1?(v-velocity)/(last+dt):new Vector();
            Vector j=intervals>=2?(q-bend)/(previous+last+dt):new Vector();
            var segment=default(FlightSegment);
            // A single sharp corner can split its velocity change over
            // two adjacent intervals. Require two successive agreements.
            bool stable=intervals>=2&&Consistent(q,bend);
            bool stableChange=intervals>=3&&Consistent(j,change);
            if(steady&&stableChange)
                segment=FlightSegment.Fit((q+last*j)*(dt*dt),j*(dt*dt*dt),direction,advance,step.Length);
            else if(smooth&&Consistent(bend,q)&&Vector.Multiply(j,q)<0){
                // As acceleration tapers, the same change can be large
                // relative to the newest bend. Require agreement with the
                // preceding bend and its own predecessor. Only carry the
                // part of the trend supported by both divided differences.
                double shared=j.LengthSquared>0?Life.Unit(Vector.Multiply(j,change)/j.LengthSquared):0;
                // Half the fitted acceleration is q+(last+(3f-1)*dt)*trend.
                // Bound it even at f=1 so sparse samples cannot turn the
                // easing into a reversal inside the observed interval.
                double limit=q.Length/(last+2*dt);
                var trend=j.Length*shared>limit?j*(limit/j.Length):j*shared;
                segment=FlightSegment.Fit((q+last*trend)*(dt*dt),trend*(dt*dt*dt),direction,advance,step.Length);
            }
            else if(smooth&&stable)
                segment=FlightSegment.Fit(q*(dt*dt),new Vector(),direction,advance,step.Length);
            smooth=stable;steady=stableChange;
            previous=last;last=dt;
            velocity=v;bend=q;change=j;
            intervals=Math.Min(3,intervals+1);
            return segment;
        }
    }

    // One prospective comparison per completed crossing. A disrupted
    // halfway measurement need not spoil an otherwise usable arrival.
    internal struct MidflightTrial
    {
        internal double Initial,Halfway,Candidate,Alternate;
        internal ArcTrial Arc;
        double fraction,weight,alternateWeight;
        FlightRelation relation;
        internal int Direction {get{return Math.Sign(relation.Covariance);}}
        double Pooled {get{return Initial+weight*(Candidate-Initial);}}
        internal double Reference(double actual){
            // Both references were available before the arrival. An improved
            // mean alone must not count as evidence for a new slope.
            return Math.Abs(relation.Arrival-actual)<Math.Abs(Pooled-actual)?relation.Arrival:Pooled;
        }
        Vector direction;
        Point origin;
        double alongError;
        FlightSamples samples;
        bool lost;
        internal MidflightTrial(Point from,Point to,double initial,MidflightTiming history):this(){
            origin=from;
            var delta=to-from;
            double length=delta.Length;
            alongError=FlightTimingTrace.ProjectionError(from,to,length)/length;
            direction=delta/delta.LengthSquared;
            Initial=initial;
            Arc=new ArcTrial(history==null?null:history.Arc);
            if(history==null)return;
            fraction=history.Fraction;
            weight=history.Quality.Estimate(0,1);
            if(history.Mass>=3){
                relation=history.Relation;
                alternateWeight=history.Alternative.Estimate(0,1);
            }
        }
        internal void Interrupt(){lost=true;}
        double Landmark(double value){
            // The quarter and halfway windows end on eighths of the
            // projected span. An exact endpoint belongs to the first
            // crossing, even if the next frame lies beyond that window.
            double edge=Math.Round(8*value)/8;
            return edge>0&&edge<=.75&&edge!=.625&&Math.Abs(value-edge)<=alongError?edge:value;
        }
        internal void Observe(Point before,Point after,double t0,double t1,double stamp=0){
            if(lost||Initial<=0)return;
            double measured=Vector.Multiply(after-origin,direction),end=Landmark(measured);
            if(!SensoryTrace.Finite(end)){lost=true;return;}
            if(Halfway>0){
                if(end<.5-1e-9)lost=true;
                return;
            }
            double prior=Vector.Multiply(before-origin,direction),start=Landmark(prior);
            var segment=samples.Observe(after-before,direction,measured-prior,t1-t0,stamp);
            Arc.Observe(before-origin,after-origin,direction,start,end,segment);
            if(end<.5)return;
            // Both sides must be measured near the midpoint. Never
            // reconstruct a missed midpoint from a sample near arrival.
            if(!(start>=.25&&start<.5&&end<=.75)){lost=true;return;}
            double f=segment.Fraction((.5-start)/(end-start));
            Halfway=t0+(t1-t0)*f;
            Arc.Complete(before-origin,after-origin,direction,f,Halfway,segment);
            if(fraction>0)Candidate=Math.Min(16,Halfway/fraction);
            Alternate=relation.Estimate(Halfway);
        }
        internal bool Confirmed(double seconds){
            return !lost&&Halfway>0&&Halfway<seconds&&Initial>0;
        }
        internal double? ClockEstimate {
            get{
                bool alternative=Alternate>0&&alternateWeight>0;
                if(lost||Candidate<=0||weight<=0&&!alternative)return null;
                double estimate=alternative?Pooled+alternateWeight*(Alternate-Pooled):Pooled;
                return estimate>Halfway?(double?)estimate:null;
            }
        }
        internal double? Revised {
            get{
                if(lost||Halfway<=0)return null;
                var estimate=Arc.Revise(ClockEstimate,Initial);
                return estimate>Halfway?estimate:null;
            }
        }
    }
}
