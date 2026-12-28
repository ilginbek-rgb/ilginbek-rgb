using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // Frozen at the onset of a cover. The only new input to this estimate
    // is the interval for which full occlusion was actually observed.
    internal struct RevealPrediction
    {
        internal double Mass,Time,Variance,Mean,Covariance,Min,Max;
        internal bool Supported;
        internal static double Clock(double seconds){return Math.Log(1+seconds)/Math.Log(13);}
        internal double? Estimate(double x){
            const double ridge=.0004;
            if(Mass<4||Variance<=ridge||Covariance==0||x<Min||x>Max)return null;
            double offset=x-Time;
            if(offset*offset>6.25*Variance)return null;
            double local=Mean+Covariance*offset/(Variance+ridge);
            // Fewer independent observations support the extremes. Smooth
            // the two binary outcomes even for a run without a single miss.
            double count=Mass/(1+offset*offset/(Variance+ridge));
            return (1+count*Math.Max(0,Math.Min(1,local)))/(2+count);
        }
    }

    public abstract class RevealCurve
    {
        [XmlAttribute] public double Mass,Time,Variance,Mean,Covariance,Min,Max;
        public PairedForecastScore Earlier=new PairedForecastScore(),Later=new PairedForecastScore();
        internal RevealPrediction Snapshot(){
            return new RevealPrediction{Mass=Mass,Time=Time,Variance=Variance,Mean=Mean,
                Covariance=Covariance,Min=Min,Max=Max,Supported=Earlier.Useful&&Later.Useful};
        }
        internal void Learn(RevealPrediction prior,double x,double general,bool matched,double? competitor=null,
            bool comparable=true){
            double y=matched?1:0;
            var local=comparable?prior.Estimate(x):null;
            double? gain=null;
            int sign=Math.Sign(Covariance);
            // The public class estimate also includes untimed returns. A
            // timing cue must beat that estimate AND the timed subset's mean.
            if(local.HasValue&&Math.Sign(prior.Covariance)==sign){
                double a=y-general,b=y-prior.Mean,c=y-local.Value;
                double loss=Math.Min(a*a,b*b);
                if(competitor.HasValue){
                    double d=y-competitor.Value;
                    loss=Math.Min(loss,d*d);
                }
                gain=loss-c*c;
            }
            Earlier.Record(x<prior.Time?gain:null);
            Later.Record(x>prior.Time?gain:null);
            double dx=x-Time,dy=y-Mean;
            Min=Mass==0?x:Math.Min(x,Min);
            Max=Math.Max(x,Max);
            Mass=.95*Mass+1;
            double rate=1/Mass,keep=1-rate;
            Variance=keep*(Variance+rate*dx*dx);
            Covariance=keep*(Covariance+rate*dx*dy);
            Time+=rate*dx;Mean+=rate*dy;
            // Reversed relationships must earn their own evidence on both
            // sides of the mean. Retire vanishingly small weights too.
            bool reversed=Math.Sign(Covariance)!=sign;
            if(Earlier.Checks>0&&(reversed||Earlier.Checks<1e-12))Earlier=new PairedForecastScore();
            if(Later.Checks>0&&(reversed||Later.Checks<1e-12))Later=new PairedForecastScore();
        }
        internal static bool ValidSide(PairedForecastScore side,double total){
            return side!=null&&side.ValidScore(total)&&Math.Abs(side.Advantage)<=side.Checks+1e-10&&
                side.GapSecond<=side.Checks+1e-10&&side.WeightSquares<=side.Checks*side.Checks+1e-10;
        }
        internal bool ValidCurve(double total){
            return Mass>=1&&Mass<=total+1e-9&&Min>0&&Max<=1&&Min<=Max&&
                Min<=Time+1e-12&&Time<=Max+1e-12&&Mean>=0&&Mean<=1&&
                Variance>=0&&Variance<=(Time-Min)*(Max-Time)+1e-10&&
                Math.Abs(Covariance)<=Math.Sqrt(Variance*Mean*(1-Mean))+1e-10&&
                ValidSide(Earlier,Mass)&&ValidSide(Later,Mass)&&Earlier.Checks+Later.Checks<=Mass+1e-9;
        }
    }

    public sealed partial class RevealTiming : RevealCurve
    {
        [XmlAttribute] public int Kind;
        internal bool Valid(ReappearanceEstimate all){
            return all!=null&&ValidCurve(all.Evidence)&&ValidColours();
        }
    }

    public sealed partial class ObjectContinuity
    {
        public List<RevealTiming> RevealTimings=new List<RevealTiming>();
        public bool ShouldSerializeRevealTimings(){return RevealTimings.Count>0;}
        internal RevealPrediction TimingAtCover(int kind){
            var timing=RevealTimings.Find(e=>e.Kind==kind);
            return timing==null?new RevealPrediction():timing.Snapshot();
        }
        internal void LearnTiming(int kind,RevealPrediction prior,double seconds,double general,bool matched,
            ColourPrediction colour=default(ColourPrediction)){
            if(!(seconds>0&&seconds<=12))return;
            var entry=RevealTimings.Find(e=>e.Kind==kind);
            if(entry==null){entry=new RevealTiming{Kind=kind};RevealTimings.Add(entry);}
            double x=RevealPrediction.Clock(seconds);
            entry.LearnColour(colour,prior,x,general,matched);
            entry.Learn(prior,x,general,matched);
        }
        bool ValidTimings(){
            return RevealTimings!=null&&RevealTimings.Count<80&&
                RevealTimings.All(e=>e!=null&&e.Valid(Classes.Find(c=>c.Kind==e.Kind)))&&
                RevealTimings.Select(e=>e.Kind).Distinct().Count()==RevealTimings.Count;
        }
    }
}
