using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // Predict whether the combination of outline and colour will match at
    // this location. This is not a prediction of which individual is there.
    internal struct ColourPrediction
    {
        internal int Channel;
        internal RevealPrediction Curve;
        internal double[] Durations;
        internal struct Comparison {
            internal double Min,Max;
            internal bool DifferentLevel;
            internal double[] Durations;
        }
        internal List<Comparison> Others;
        internal bool Comparable(double x,bool level=false){
            if(Others==null||!RevealColour.Nearby(Durations,x))return false;
            foreach(var other in Others)
                if(x>=other.Min&&x<=other.Max&&(!level||other.DifferentLevel)&&
                    RevealColour.Nearby(other.Durations,x))return true;
            return false;
        }
        // Channel zero is missing. Alternate strong single responses and
        // adjacent pairs on the existing hue circle. Intensity cancels out.
        internal static int Region(double[] input){
            if(!Appearance.Measured(input,0))return 0;
            const int n=Appearance.Hues;
            double total=0;
            for(int i=0;i<n;i++)total+=input[i];
            for(int i=0;i<n;i++)if(input[i]>=.75*total)return 2*i+1;
            int pair=0;
            for(int i=0;i<n;i++){
                if(input[i]+input[(i+1)%n]<.83*total)continue;
                if(pair!=0)return 0;
                pair=2*i+2;
            }
            return pair;
        }
        internal double? Level(double x){
            if(Curve.Mass<4||x<Curve.Min||x>Curve.Max)return null;
            double d=x-Curve.Time;
            if(d*d>6.25*(Curve.Variance+.0004))return null;
            return (1+Curve.Mass*Curve.Mean)/(2+Curve.Mass);
        }
        internal double? Estimate(double x){
            if(!Comparable(x))return null;
            double? timed=Curve.Supported?Curve.Estimate(x):null;
            return timed??(Comparable(x,true)?Level(x):null);
        }
    }

    public sealed class RevealColour : RevealCurve
    {
        [XmlAttribute] public int Channel;
        // This mass uses the parent clock. The conditional curve advances
        // only on that colour's own independent returns.
        [XmlAttribute] public double Recent;
        // Two ranges can overlap even when neither colour has been seen
        // at the other's durations. Split one return across adjacent points
        // on the existing log clock. Only decayed mass survives, no events.
        const int Steps=32;
        [XmlAttribute] public double[] Durations;
        internal void Discount(double factor){
            Recent*=factor;
            if(Durations!=null)for(int i=0;i<Durations.Length;i++)Durations[i]*=factor;
        }
        internal void Returned(double x){
            Recent++;
            if(Durations==null)Durations=new double[Steps+1];
            double t=Steps*x;
            int lo=Math.Min(Steps-1,(int)t);
            double fraction=t-lo;
            Durations[lo]+=1-fraction;
            Durations[lo+1]+=fraction;
        }
        internal static bool Nearby(double[] weights,double x){
            if(weights==null||!(x>=0&&x<=1))return false;
            double t=Steps*x,sum=0;
            // Flat within one step so an observation exactly at the query
            // always contributes its full mass, even between two points.
            for(int i=Math.Max(0,(int)t-1);i<=Math.Min(Steps,(int)t+2);i++)
                sum+=weights[i]*Life.Unit(2-Math.Abs(t-i));
            return sum>=1.5;
        }
        internal double[] Freeze(){
            return Durations==null?null:(double[])Durations.Clone();
        }
        bool ValidDurations(){
            // Earlier saves contain only the range and the first moments.
            if(Durations==null)return true;
            if(Durations.Length!=Steps+1)return false;
            double sum=0;
            for(int i=0;i<=Steps;i++){
                double w=Durations[i];
                if(!(w>=0)||w>0&&(i<Math.Floor(Min*Steps)||i>Math.Ceiling(Max*Steps)))return false;
                sum+=w;
            }
            return sum<=Recent+1e-9;
        }
        public PairedForecastScore Level=new PairedForecastScore();
        [XmlAttribute] public double Surprise;
        bool DiscountChange(ColourPrediction before,double x,bool matched){
            double? p=before.Estimate(x)??before.Curve.Estimate(x)??before.Level(x);
            Surprise*=.90;
            if(!p.HasValue||before.Curve.Mass<6||!Nearby(before.Durations,x))return false;
            // Accumulate log evidence for uncertainty over the old curve.
            // Clip each term so a single contrary outcome cannot restart it.
            double probability=matched?p.Value:1-p.Value;
            Surprise=Math.Max(0,Surprise+Math.Min(1,Math.Log(.5/probability)));
            if(Surprise<=2)return false;
            Surprise=0;
            Mass*=.08;Discount(.08);
            Earlier=new PairedForecastScore();Later=new PairedForecastScore();Level=new PairedForecastScore();
            return true;
        }
        internal void Compare(ColourPrediction before,RevealPrediction pooled,double x,double general,bool matched){
            // Compare against the pooled curve even in its probation phase.
            // A colour-independent timing effect belongs to that curve.
            double rival=pooled.Estimate(x)??pooled.Mean;
            // Colours seen for disjoint durations are confounded with time.
            // Keep the measurements but earn no advantage from those cases.
            // Evidence against this curve is local. Relearning one colour
            // must not erase the other colour's sequence of prediction errors.
            bool comparable=!DiscountChange(before,x,matched)&&before.Comparable(x);
            double? level=comparable?before.Level(x):null,gain=null;
            if(level.HasValue){
                double y=matched?1:0;
                double a=y-general,b=y-pooled.Mean,c=y-rival,d=y-level.Value;
                gain=Math.Min(a*a,Math.Min(b*b,c*c))-d*d;
            }
            Level.Record(gain);
            if(Level.Checks>0&&Level.Checks<1e-12)Level=new PairedForecastScore();
            Learn(before.Curve,x,general,matched,rival,comparable);
        }
        internal bool ValidContext(RevealTiming parent){
            return Channel>=1&&Channel<=2*Appearance.Hues&&Recent>=0&&Recent<=Mass+1e-9&&
                Surprise>=0&&Surprise<=2&&ValidDurations()&&ValidCurve(parent.Mass)&&Min>=parent.Min&&Max<=parent.Max&&ValidSide(Level,Mass);
        }
    }

    public sealed partial class RevealTiming
    {
        public List<RevealColour> Contexts;
        public bool ShouldSerializeContexts(){return Contexts!=null&&Contexts.Count>0;}
        internal ColourPrediction ForColour(int channel){
            var result=new ColourPrediction{Channel=channel};
            if(Contexts==null)return result;
            var context=Contexts.Find(c=>c.Channel==channel);
            if(context==null)return result;
            result.Curve=context.Snapshot();
            result.Durations=context.Freeze();
            // Separate evidence is needed for variation within a class.
            // A constant colour cannot authorize its own special case.
            if(context.Recent>=2)foreach(var other in Contexts){
                if(other==context||other.Recent<2||other.Mass<4)continue;
                if(result.Others==null)result.Others=new List<ColourPrediction.Comparison>();
                double range=2.5*Math.Sqrt(other.Variance+.0004);
                result.Others.Add(new ColourPrediction.Comparison{
                    Durations=other.Freeze(),
                    Min=Math.Max(other.Min,other.Time-range),Max=Math.Min(other.Max,other.Time+range),
                    DifferentLevel=context.Level.Useful&&other.Level.Useful&&(other.Mean-Mean)*(context.Mean-Mean)<0});
            }
            return result;
        }
        internal void LearnColour(ColourPrediction before,RevealPrediction pooled,double x,double general,bool matched){
            if(Contexts!=null)foreach(var group in Contexts)group.Discount(.95);
            if(before.Channel==0)return;
            if(Contexts==null)Contexts=new List<RevealColour>();
            var context=Contexts.Find(c=>c.Channel==before.Channel);
            if(context==null){
                context=new RevealColour{Channel=before.Channel};
                Contexts.Add(context);
            }
            context.Compare(before,pooled,x,general,matched);
            context.Returned(x);
        }
        bool ValidColours(){
            return Contexts==null||Contexts.Count<=2*Appearance.Hues&&
                Contexts.All(c=>c!=null&&c.ValidContext(this))&&
                Contexts.Select(c=>c.Channel).Distinct().Count()==Contexts.Count&&
                Contexts.Sum(c=>c.Recent)<=Mass+1e-9;
        }
    }

    public sealed partial class ObjectContinuity
    {
        internal ColourPrediction ColourAtCover(int kind,RoomItem earlier,RoomItem before){
            int channel=ColourPrediction.Region(earlier.Attributes);
            if(channel==0||channel!=ColourPrediction.Region(before.Attributes))return new ColourPrediction();
            var record=RevealTimings.Find(c=>c.Kind==kind);
            return record==null?new ColourPrediction{Channel=channel}:record.ForColour(channel);
        }
    }
}
