using System;
using System.Windows;
using System.Xml.Serialization;

namespace Tunek
{
    // A bend encountered early and one still ahead can give the same
    // halfway time. Learn both offsets together, in units of grip separation.
    // The response is the observed fraction of approach time at halfway.
    public struct ArcMoments
    {
        [XmlAttribute] public double Mass,Early,Middle,Fraction;
        [XmlAttribute] public double EarlyVariance,MiddleVariance,FractionVariance;
        [XmlAttribute] public double Between,EarlyEffect,MiddleEffect;

        internal void Learn(double early,double middle,double fraction,double rate){
            double added=Math.Min(1,rate),gain=added/(Mass+added),keep=1-gain;
            double x=early-Early,y=middle-Middle,z=fraction-Fraction;
            EarlyVariance=keep*(EarlyVariance+gain*x*x);
            MiddleVariance=keep*(MiddleVariance+gain*y*y);
            FractionVariance=keep*(FractionVariance+gain*z*z);
            Between=keep*(Between+gain*x*y);
            EarlyEffect=keep*(EarlyEffect+gain*x*z);
            MiddleEffect=keep*(MiddleEffect+gain*y*z);
            Early+=gain*x;Middle+=gain*y;Fraction+=gain*z;
            Mass=Math.Min(24,Mass+added);
        }

        internal double Estimate(double early,double middle,double halfway){
            double prediction=EstimateFraction(early,middle);
            return prediction>0&&prediction>=halfway/16?halfway/prediction:0;
        }

        // The fit is dimensionless. Converting its result to a duration
        // belongs to the individual sensory circuit.
        internal double EstimateFraction(double early,double middle){
            double spread=EarlyVariance+MiddleVariance;
            if(Mass<6||spread<1e-8)return 0;
            // Regularize the two correlated inputs. With only one degree of
            // variation a new, orthogonal bend has no supporting experience.
            double ridge=1e-9+.0001*spread,a=EarlyVariance+ridge,b=MiddleVariance+ridge;
            double det=a*b-Between*Between;
            double x=early-Early,y=middle-Middle;
            double u=(b*x-Between*y)/det,v=(a*y-Between*x)/det;
            if(!(u*x+v*y<=9))return 0;
            double prediction=Fraction+u*EarlyEffect+v*MiddleEffect;
            return prediction>0&&prediction<1?prediction:0;
        }

        static bool Moment(double mean,double variance){
            return mean>=0&&mean<=1&&variance>=0&&variance<=mean*(1-mean)+1e-12;
        }
        internal bool Valid(){
            // Pairwise validity alone cannot guarantee a realizable joint
            // distribution. Factor the covariance instead of expanding its
            // determinant, which loses precision after just two flights.
            double a=EarlyVariance+1e-12,b=MiddleVariance+1e-12,c=FractionVariance+1e-12;
            double residualB=b-Between*Between/a,residualC=c-EarlyEffect*EarlyEffect/a;
            double shared=MiddleEffect-Between*EarlyEffect/a;
            return Mass>0&&Mass<=24&&Fraction>0&&Fraction<1&&
                Moment(Early,EarlyVariance)&&Moment(Middle,MiddleVariance)&&Moment(Fraction,FractionVariance)&&
                residualB>=0&&residualC>=0&&shared*shared<=residualB*residualC;
        }
    }

    public sealed class FlightArc
    {
        public ArcMoments Moments;
        public PaceComparison Quality=new PaceComparison();
        [XmlAttribute] public double Surprise;

        internal void Learn(ArcTrial trial,double halfway,double baseline,double seconds,double rate){
            double fraction=halfway/seconds;
            if(trial.Prediction>0){
                // Require a benefit beyond both the current timing model and
                // the same history with the two offsets withheld.
                double mean=trial.Unconditional;
                double reference=Math.Abs(mean-seconds)<Math.Abs(baseline-seconds)?mean:baseline;
                double scale=trial.Scale;
                double error=Math.Abs(trial.Prediction-seconds)/scale;
                double ordinary=Math.Abs(mean-seconds)/scale;
                // Only repeated losses against the unconditioned estimate
                // can discount the old relation. An isolated long delay
                // should not turn into a large change of slope.
                double contrast=Math.Log((.25+error*error)/(.25+ordinary*ordinary));
                Surprise=Math.Max(0,.90*Surprise+Math.Max(-1,Math.Min(1,contrast)));
                if(Surprise>2){
                    Moments.Mass*=.05;
                    Quality=new PaceComparison();
                    Surprise=0;
                }else{
                    Quality.Compare(reference/scale,trial.Prediction/scale,seconds/scale);
                    if(error>3)rate=Math.Min(1,rate)*3/error;
                }
            }
            Moments.Learn(trial.Early,trial.Middle,fraction,rate);
        }
        internal bool Valid(){
            return Moments.Valid()&&Quality!=null&&Quality.Valid()&&Surprise>=0&&Surprise<=2&&
                (Moments.Mass>=6||Quality.Checks==0&&Surprise==0);
        }
    }

    // A value snapshot taken at departure. Each location is measured once,
    // by interpolation across its first forward crossing. A poor early
    // sample disables only this channel, not the existing halfway clock.
    internal struct ArcTrial
    {
        ArcMoments prior;
        double weight;
        bool seen,lost;
        internal double Early,Middle,Prediction,Unconditional,Scale;
        internal bool Measured {get{return seen&&!lost;}}
        internal ArcTrial(FlightArc history):this(){
            if(history==null)return;
            prior=history.Moments;
            weight=history.Quality.Estimate(0,1);
        }
        static double Offset(Vector a,Vector b,Vector direction,double f,FlightSegment segment){
            double side=Vector.CrossProduct(a+(b-a)*f+segment.Correction(f),direction);
            double squared=side*side;
            return squared/(1+squared);
        }
        internal void Observe(Vector a,Vector b,Vector direction,double start,double end,
                              FlightSegment segment=default(FlightSegment)){
            if(lost)return;
            if(seen){
                if(end<.25-1e-9)lost=true;
                return;
            }
            if(end<.25)return;
            if(!(start>=.125&&start<.25&&end<=.375)){lost=true;return;}
            double f=segment.Fraction((.25-start)/(end-start));
            Early=Offset(a,b,direction,f,segment);
            seen=SensoryTrace.Finite(Early);
            lost=!seen;
        }
        internal void Complete(Vector a,Vector b,Vector direction,double f,double halfway,
                               FlightSegment segment=default(FlightSegment)){
            if(!Measured)return;
            Middle=Offset(a,b,direction,f,segment);
            if(!SensoryTrace.Finite(Middle)){lost=true;return;}
            Prediction=prior.Estimate(Early,Middle,halfway);
            if(Prediction>0){
                Unconditional=Math.Min(16,halfway/prior.Fraction);
                // Convert the previously observed spread of the halfway
                // fraction into seconds. Keep a floor for timing noise.
                Scale=Math.Min(16,Math.Max(.01,Unconditional*Math.Sqrt(prior.FractionVariance)/prior.Fraction));
            }
        }
        internal double? Revise(double? baseline,double initial){
            if(Prediction<=0||weight<=0)return baseline;
            double current=baseline??initial;
            return current+weight*(Prediction-current);
        }
    }
}
