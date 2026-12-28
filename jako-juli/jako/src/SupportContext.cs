using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // Only the two possible observations at the onset of a disappearance.
    // No target, support identity, pose or point survives the encounter.
    internal struct SupportPrediction
    {
        internal bool Known,Outside;
        internal int Interval,Direction;
        internal double General,Pooled,Specific,Value;
    }

    // Keep comparisons for the two possible orderings apart. If the
    // relationship reverses it cannot inherit the old one's successes.
    public sealed class SupportComparison : PairedForecastScore
    {
        [XmlAttribute] public double OutsideChecks,OutsideGain;
        internal bool Supported {get{
            return OutsideChecks>2&&Checks-OutsideChecks>2&&OutsideGain>0&&Advantage-OutsideGain>0&&Useful;
        }}
        internal void Observe(double? gain,bool outside){
            Record(gain);
            OutsideChecks=.95*OutsideChecks+(gain.HasValue&&outside?1:0);
            OutsideGain=.95*OutsideGain+(outside?gain.GetValueOrDefault():0);
            // Avoid denormal weights after prolonged absence of this ordering.
            if(Checks<1e-12)OutsideChecks=OutsideGain=Checks=WeightSquares=Advantage=GapSecond=0;
        }
        internal bool Valid(double total){
            double covered=Checks-OutsideChecks,gain=Advantage-OutsideGain;
            return ValidScore(total)&&OutsideChecks>=0&&OutsideChecks<=Checks&&
                Math.Abs(OutsideGain)<=OutsideChecks&&Math.Abs(gain)<=covered+1e-10&&
                OutsideGain*OutsideGain<=OutsideChecks*GapSecond+1e-10&&gain*gain<=covered*GapSecond+1e-10&&
                GapSecond<=Checks&&WeightSquares<=Checks*Checks+1e-10;
        }
    }

    public sealed class SupportContext
    {
        [XmlAttribute] public int Kind;
        public ReturnHistory Covered,Outside,Pooled;
        public SupportComparison HigherOutside=new SupportComparison(),HigherCovered=new SupportComparison();

        internal SupportPrediction Predict(double general,bool outside){
            double off=Outside==null?.5:Outside.Prediction,near=Covered==null?.5:Covered.Prediction;
            double specific=outside?off:near;
            int direction=Covered==null||Outside==null?0:Math.Sign(off-near);
            bool useful=direction>0?HigherOutside.Supported:direction<0&&HigherCovered.Supported;
            return new SupportPrediction{Known=true,Outside=outside,Interval=Kind,General=general,Direction=direction,
                Pooled=Pooled.Prediction,Specific=specific,Value=useful?specific:general};
        }
        internal void Observe(SupportPrediction forecast,bool match){
            // Old saves only have a duration estimate. A change since that
            // save must not by itself look like evidence for the context.
            double y=match?1:0,global=y-forecast.General,pooled=y-forecast.Pooled,local=y-forecast.Specific;
            double gain=Math.Min(global*global,pooled*pooled)-local*local;
            Pooled=ReturnHistory.Advance(Pooled,y);
            if(forecast.Outside)Outside=ReturnHistory.Advance(Outside,y);
            else Covered=ReturnHistory.Advance(Covered,y);
            HigherOutside.Observe(forecast.Direction>0?(double?)gain:null,forecast.Outside);
            HigherCovered.Observe(forecast.Direction<0?(double?)gain:null,forecast.Outside);
        }
        internal bool Valid(ReappearanceEstimate total){
            if(total==null||Pooled==null||!Pooled.Valid()||Covered!=null&&!Covered.Valid()||Outside!=null&&!Outside.Valid()||
                HigherOutside==null||HigherCovered==null||!HigherOutside.Valid(total.Evidence)||!HigherCovered.Valid(total.Evidence))return false;
            double n=HigherOutside.Checks+HigherCovered.Checks;
            return n<=total.Evidence+1e-9&&(Covered!=null||Outside!=null)&&(n==0||Covered!=null&&Outside!=null);
        }
    }

    public sealed partial class ObjectContinuity
    {
        public List<SupportContext> SupportContexts=new List<SupportContext>();
        public bool ShouldSerializeSupportContexts(){return SupportContexts.Count>0;}
        bool ValidSupportContexts(){
            return SupportContexts!=null&&SupportContexts.Count<=3&&
                SupportContexts.All(c=>c!=null&&c.Valid(Supports.Find(e=>e.Kind==c.Kind)))&&
                SupportContexts.Select(c=>c.Kind).Distinct().Count()==SupportContexts.Count;
        }
        internal SupportPrediction PredictSupport(double seconds,bool outside){
            int kind=Interval(seconds);
            var basis=Supports.Find(e=>e.Kind==kind);
            double general=basis==null?.5:basis.Probability;
            var context=SupportContexts.Find(c=>c.Kind==kind);
            if(context!=null)return context.Predict(general,outside);
            return new SupportPrediction{Known=basis!=null,Outside=outside,Interval=kind,General=general,
                Pooled=.5,Specific=.5,Value=general};
        }
        internal void ScoreSupport(SupportPrediction forecast,bool match){
            int kind=forecast.Interval;
            var context=SupportContexts.Find(c=>c.Kind==kind);
            if(context==null){context=new SupportContext{Kind=kind};SupportContexts.Add(context);}
            context.Observe(forecast,match);
            Update(Supports,kind,match?1:0,forecast.Value,false);
        }
        // A duration-only observation carries no evidence about the manner
        // of disappearance. Both comparisons age by the same step.
        internal void ScoreSupport(double seconds,bool same,double forecast){
            int kind=Interval(seconds);
            var context=SupportContexts.Find(c=>c.Kind==kind);
            if(context!=null){context.HigherCovered.Observe(null,false);context.HigherOutside.Observe(null,false);}
            Update(Supports,kind,same?1:0,forecast,false);
        }
    }
}
