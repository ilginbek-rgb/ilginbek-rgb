using System;
using System.Windows;
using System.Xml.Serialization;

namespace Tunek
{
    // Measure the interval between approaching a perch and the first
    // confirmed alignment of the projected feet. This is not a grip signal.
    public struct TouchdownMoments
    {
        [XmlAttribute] public double Mass,Age,AgeVariance,Delay,Closing,Fraction,ClosingVariance,FractionVariance,Covariance;
        internal static double Duration(double age,double fraction){
            if(!(fraction>0&&fraction<1))return 0;
            double delay=age*fraction/(1-fraction);
            return age+delay<=16?delay:0;
        }
        internal double Estimate(double age,double closing){
            double dx=closing-Closing;
            if(Mass<6||ClosingVariance<1e-7||dx*dx>9*ClosingVariance)return 0;
            return Duration(age,Fraction+dx*Covariance/ClosingVariance);
        }
        internal void Learn(double age,double closing,double delay,double fraction,double weight){
            double rate=weight/(Mass+weight),keep=1-rate;
            double x=closing-Closing,y=fraction-Fraction,t=age-Age;
            AgeVariance=keep*(AgeVariance+rate*t*t);
            Age+=rate*t;
            ClosingVariance=keep*(ClosingVariance+rate*x*x);
            FractionVariance=keep*(FractionVariance+rate*y*y);
            Covariance=keep*(Covariance+rate*x*y);
            Closing+=rate*x;Fraction+=rate*y;Delay+=rate*(delay-Delay);
            Mass=Math.Min(24,Mass+weight);
        }
        internal bool Valid(){
            return Mass>0&&Mass<=24&&Delay>0&&Delay<=16*Fraction+1e-9&&
                Age>0&&Age<=16*(1-Fraction)+1e-9&&AgeVariance>=0&&AgeVariance<=Age*(16-Age)+1e-9&&
                Closing>0&&Closing<1&&Fraction>0&&Fraction<1&&
                ClosingVariance>=0&&ClosingVariance<=Closing*(1-Closing)+1e-10&&
                FractionVariance>=0&&FractionVariance<=Fraction*(1-Fraction)+1e-10&&
                Math.Abs(Covariance)<=Math.Sqrt(ClosingVariance*FractionVariance)+1e-12&&
                Covariance>=-Math.Min(Closing*Fraction,(1-Closing)*(1-Fraction))-1e-10&&
                Covariance<=Math.Min(Closing*(1-Fraction),Fraction*(1-Closing))+1e-10;
        }
    }

    public sealed class TouchdownTiming
    {
        public TouchdownMoments Moments;
        public PaceComparison Elapsed=new PaceComparison(),Closing=new PaceComparison();
        public PairedForecastScore Braking;
        [XmlAttribute] public double Surprise;
        void CheckBraking(TouchdownTrial trial){
            // Score the frozen forecast against the observed interval, never
            // against another curve fitted by the same estimator. A wide gap
            // cannot confirm a prediction. One miss offsets three hits.
            double lead=trial.PredictedStop-trial.Near;
            if(lead>0&&trial.Contact-trial.LastFree<=.2*lead){
                if(Braking==null)Braking=new PairedForecastScore();
                bool inside=trial.PredictedStop>trial.LastFree&&trial.PredictedStop<=trial.Contact+1e-10;
                Braking.Record(inside ? .25 : -.75);
            }else if(Braking!=null){
                Braking.Record(null);
                if(Braking.Checks<1e-10)Braking=null;
            }
        }
        internal void Learn(TouchdownTrial trial,double rate){
            double aligned=trial.Alignment;
            double delay=aligned-trial.Near,portion=delay/aligned;
            double added=Math.Min(1,rate);
            int sign=Math.Sign(Moments.Covariance);
            if(trial.ByAge>0&&trial.From(this)){
                // Compare prospective estimates at the same resolution. A bad
                // late estimate must not erase a good earlier flight model.
                double scale=Math.Max(trial.Scale,.5*(trial.Contact-trial.LastFree));
                Elapsed.Compare(trial.Mean/scale,trial.ByAge/scale,delay/scale);
                CheckBraking(trial);
                if(trial.ByClosing>0&&trial.Sign==sign){
                    double reference=Math.Abs(delay-trial.ByAge)<Math.Abs(delay-trial.Mean)?trial.ByAge:trial.Mean;
                    double error=(trial.ByClosing-delay)/scale,other=(reference-delay)/scale;
                    double excess=Math.Log((1+error*error)/(1+other*other));
                    // Weak or untested slopes cannot invalidate the age cue.
                    if(Closing.Useful||Surprise>0)
                        Surprise=Math.Max(0,.9*Surprise+Math.Max(-1,Math.Min(1,excess)));
                    Closing.Compare(reference/scale,trial.ByClosing/scale,delay/scale);
                }
                if(Surprise>2){
                    Moments.Mass*=.08;
                    Closing=new PaceComparison();Elapsed=new PaceComparison();Braking=null;Surprise=0;
                }else{
                    double deviation=Math.Abs(portion-trial.PriorFraction);
                    if(deviation>3*trial.Spread)added*=3*trial.Spread/deviation;
                }
            }
            Moments.Learn(trial.Near,trial.Closing,delay,portion,added);
            if(sign!=Math.Sign(Moments.Covariance)){
                Closing=new PaceComparison();Surprise=0;
            }
        }
        bool ValidBraking(){
            var b=Braking;
            // The score is optional in older memories. For both admissible
            // outcomes x² + x/2 = 3/16, including after recency weighting.
            return b==null||b.ValidScore(20)&&b.Checks>0&&b.Checks<=Elapsed.Checks+1e-10&&
                b.WeightSquares<=Elapsed.WeightSquares+1e-10&&b.WeightSquares<=b.Checks*b.Checks+1e-10&&
                Math.Abs(b.GapSecond+.5*b.Advantage-.1875*b.Checks)<=1e-9;
        }
        internal bool Valid(){
            return Moments.Valid()&&Elapsed!=null&&Elapsed.Valid()&&Closing!=null&&Closing.Valid()&&ValidBraking()&&
                Closing.Checks<=Elapsed.Checks+1e-10&&Surprise>=0&&Surprise<=2&&
                (Moments.Mass>=4||Elapsed.Checks==0)&&(Moments.Mass>=6||Closing.Checks==0&&Surprise==0);
        }
    }

    // One prospective estimate, frozen at entry into the five-percent zone.
    // Neither the scheduled flight duration nor the animation phase is read.
    internal sealed class TouchdownTrial
    {
        readonly TouchdownMoments prior;
        readonly TouchdownTiming history;
        readonly bool useAge,brakingTested,useBraking;
        readonly double closingWeight;
        BrakingSense braking;
        BrakeDistances approach;
        internal double PredictedStop {get;private set;}
        internal double Alignment {get;private set;}
        double outer,estimate;
        bool lost,confirmed;
        internal double Near,Contact,LastFree,Closing,ByAge,ByClosing,Scale,Spread;
        internal int Sign {get{return Math.Sign(prior.Covariance);}}
        internal double Mean {get{return prior.Delay;}}
        internal double PriorFraction {get{return prior.Fraction;}}
        internal bool From(TouchdownTiming record){return record==history;}
        internal TouchdownTrial(TouchdownTiming memory){
            if(memory==null)return;
            history=memory;
            prior=memory.Moments;
            // A constant approach time can favour a different intercept
            // by chance, but provides no evidence about time scaling.
            useAge=prior.AgeVariance>1e-6&&memory.Elapsed.Checks>=4&&memory.Elapsed.Useful;
            brakingTested=memory.Braking!=null&&memory.Braking.Checks>=6;
            useBraking=brakingTested&&memory.Braking.Useful;
            // A gain from an earlier slope cannot authorize a now nearly
            // flat relationship following a change of approach.
            if(memory.Closing.Checks>=4&&prior.Mass*prior.Covariance*prior.Covariance>
                4*prior.ClosingVariance*prior.FractionVariance)
                closingWeight=memory.Closing.Estimate(0,1);
        }
        void Predict(){
            Closing=(Near-outer)/Near;
            if(prior.Mass<4)return;
            ByAge=TouchdownMoments.Duration(Near,prior.Fraction);
            if(ByAge<=0)return;
            Spread=Math.Max(.004,Math.Sqrt(prior.FractionVariance));
            Scale=Math.Max(.02,Near*Spread);
            ByClosing=prior.Estimate(Near,Closing);
            PredictedStop=approach.Forecast(outer);
            // An age ratio learned on one shape need not carry over to a
            // different approach. Preserve supported closing regressions.
            // Outside their range, a tested but unreliable cue stays silent.
            if(useAge&&brakingTested&&ByClosing==0){
                double dx=Closing-prior.Closing;
                bool outside=dx*dx>9*Math.Max(1e-7,prior.ClosingVariance);
                bool conflict=useBraking&&PredictedStop>0&&Math.Abs(PredictedStop-Near-ByAge)>3*Scale;
                if(outside||conflict){
                    if(useBraking)estimate=PredictedStop;
                    return;
                }
            }
            double expected=useAge?ByAge:Mean;
            if(ByClosing>0&&closingWeight>0)expected+=closingWeight*(ByClosing-expected);
            else if(!useAge)return;
            if(Near+expected<=16)estimate=Near+expected;
        }
        internal void Invalidate(){lost=true;}
        internal void Observe(double previous,double radius,double start,double end,double crossed,bool aligned,
            Vector? offset=null,Vector? motion=null,double? outerEntry=null,double stamp=0){
            if(lost)return;
            double slack=VisualClock.RoundingAllowance(stamp);
            if(end-start>FlightTimingTrace.FineSampleGap+slack||end>16){lost=true;return;}
            if(Near==0){
                braking.Segment(previous,radius,end-start,motion,offset);
                // A pause or outward step between the spaced observations
                // must not disappear merely because both ends still fit.
                if(previous<=.35&&radius>=previous)approach=default(BrakeDistances);
                else if(!aligned)approach.Approach(end,radius);
            }
            // At sparse frame rates the approach can enter the near circle
            // with fewer than four free readings left before alignment.
            if(!aligned)braking.Free(end,radius);
            if(outer==0){
                if(radius>.20){if(aligned)lost=true;return;}
                if(previous<=.20||previous>.35||radius<.10||aligned){lost=true;return;}
                double linear=outerEntry??(start+(end-start)*(previous-.20)/(previous-radius));
                outer=braking.Crossing(start,previous,.20,linear);
            }else if(radius>.20+1e-9){lost=true;return;}
            if(Near==0){
                if(crossed<=0){if(aligned)lost=true;return;}
                if(crossed<=outer||previous>.10||radius>.05+1e-9||aligned){lost=true;return;}
                Near=braking.Crossing(start,previous,.05,crossed);Predict();
            }
            if(radius>.05+1e-9||!aligned&&Contact>0){lost=true;return;}
            if(aligned){
                // The change occurred between the last free measurement
                // and this one. Do not learn a full frame of camera latency.
                if(Contact==0){
                    LastFree=start;Contact=end;
                    Alignment=braking.Alignment(start,end,radius);
                }
                else if(end-Contact>=.04-slack)confirmed=true;
            }
        }
        internal double? Remaining(double elapsed){
            return !lost&&Contact==0&&estimate>elapsed?(double?)(estimate-elapsed):null;
        }
        // The corrected entry was measured on approach, before alignment.
        // A subsequent loss of support invalidates it for both memories.
        internal double? ConfirmedNear {
            get{return !lost&&confirmed&&Contact>Near&&Near>outer&&outer>0?(double?)Near:null;}
        }
        internal void Finish(FlightTiming memory,double rate){
            if(!ConfirmedNear.HasValue||!(rate>0)||!SensoryTrace.Finite(rate))return;
            lost=true;
            if(memory.Touchdown==null)memory.Touchdown=new TouchdownTiming();
            memory.Touchdown.Learn(this,rate);
        }
    }
}
