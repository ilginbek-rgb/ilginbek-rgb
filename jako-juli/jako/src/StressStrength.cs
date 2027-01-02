using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        // Two sites respond to one internal alert. Their triangular
        // weights sum to one. Peaks 0.01 apart cannot activate a common
        // site. Neither sound level nor the identity of a word is stored.
        struct StrengthSites {
            internal const int Count=71;
            internal readonly int Lower;
            internal readonly double UpperWeight;
            internal StrengthSites(double peak){
                double x=200*peak-130;
                // Keep roundoff at a knot from creating a second site.
                double near=Math.Round(x);
                if(Math.Abs(x-near)<1e-12)x=near;
                Lower=(int)Math.Floor(x);
                UpperWeight=x-Lower;
            }
        }

        internal struct DetailForecast {
            internal double Body;
            internal Forecast? Candidate,Correction,Blend;
            internal TrendForecast? Order,Borrowed;
            internal TransferForecast? Revision;
            internal OrderEstimate? Calibrated;
            internal Forecast? Spacing,Interpolated;
            internal double LowerGap,UpperGap;
            // Exactly the forecast available before the gap correction,
            // including the fallback when the order is unidentified.
            internal double WithoutSpacing {
                get {
                    if(Calibrated.HasValue)return Calibrated.Value.Estimate;
                    if(Revision.GetValueOrDefault().Comparable)return Revision.Value.Estimate;
                    var order=(Order??Borrowed).GetValueOrDefault();
                    return order.Comparable?order.Combined:Blend.Value.Adaptive;
                }
            }
            internal double OrderGap;
            internal bool PreviousWord,CurrentWord;
            internal StrengthSupport Nearest;
            internal Forecast? Source {get{return Nearest.Mixed?Candidate:null;}}
            internal double Local {
                get{return Source.HasValue?Source.Value.Adaptive:Correction.HasValue?Correction.Value.Adaptive:Body;}
            }
        }
        // Spacing is a tenth of the old width. Retain the same fraction
        // of a local trace over ten times as many confirmed alerts.
        // Forecast errors still use the shorter clock. The overload
        // permits a matched comparison at the original rate.
        readonly double detailKeep;
        internal StressCourse():this(Math.Pow(Keep,.1)){}
        internal StressCourse(double detailRetention){
            if(!(detailRetention>0&&detailRetention<1))throw new ArgumentOutOfRangeException("detailRetention");
            detailKeep=detailRetention;
        }
        readonly SignalFit[] details=new SignalFit[SensoryCircuit.Channels];
        readonly Errors[] detailScores=new Errors[SensoryCircuit.Channels];
        readonly Errors[] residualScores=new Errors[SensoryCircuit.Channels];

        static Forecast MixPeaks(Errors e,double start,double next){
            bool ready=Ready(e.Mass,e.Squares);
            double ridge=1e-12*e.Mass;
            double share=ready?Life.Unit((e.Cross+.5*ridge)/(e.Power+ridge)):.5;
            return new Forecast{Start=start,WithCue=next,Share=share,
                Adaptive=start+share*(next-start),Comparable=ready,
                StartError=ready?Math.Sqrt(e.Base/e.Mass):0,
                AdaptiveError=ready?Math.Sqrt(e.Learned/e.Mass):0};
        }

        DetailForecast? PredictDetail(PeakForecast broad){
            var fit=details[cue];
            if(fit==null)return null;
            var at=new StrengthSites(signalPeak);
            double coverage=0,mixed=0,body=0,extra=0;
            Forecast source=new Forecast();
            for(int j=0;j<2;j++){
                double w=j==0?1-at.UpperWeight:at.UpperWeight;
                if(w==0)continue;
                var p=fit.Predict(at.Lower+j,initial,firstChange,signedRise,signalPeak);
                if(!p.HasValue)continue;
                coverage+=w;body+=w*p.Value.Body;
                if(!p.Value.Source.HasValue)continue;
                // Both inputs must be represented at the SAME site.
                // All sites use one gain from earlier paired errors.
                source=p.Value.Source.Value;
                mixed+=w;extra+=w*(source.WithCue-source.Start);
            }
            // Never extend a weak fringe to the whole query. A site
            // without a source comparison contributes only its baseline.
            if(coverage<.5)return null;
            var result=new DetailForecast{Body=body/coverage};
            // A nonlinear ordering of peaks can identify the source
            // even after the curved fit. Check the nearest exposures
            // before crediting or validating a source correction.
            result.Nearest=neighbours[cue].Read(signalPeak);
            if(mixed>=.5&&broad.Source.HasValue){
                source.Start=result.Body;
                source.WithCue=BoundChange(result.Body+extra/coverage);
                source.Adaptive=source.Start+source.Share*(source.WithCue-source.Start);
                result.Candidate=source;
            }
            // Strength may remain informative when the source cannot be
            // isolated. Validate that correction on its own earlier errors.
            if(!result.Source.HasValue&&result.Nearest.Bias.HasValue)
                result.Correction=MixPeaks(residualScores[cue],result.Body,BoundChange(result.Body+result.Nearest.Bias.Value));
            if(broad.Blend.HasValue&&broad.Blend.Value.Comparable)
                result.Blend=MixPeaks(detailScores[cue],broad.Blend.Value.Adaptive,result.Local);
            if(result.Blend.HasValue&&result.Blend.Value.Comparable)
                PredictOrder(result.Blend.Value.Adaptive,ref result);
            if(result.Order.HasValue||result.Borrowed.HasValue||result.Spacing.HasValue||result.Interpolated.HasValue){
                result.OrderGap=tick-priorAlert.At;
                result.PreviousWord=priorAlert.Word;
                result.CurrentWord=signedRise<0;
            }
            return result;
        }

        void ConfirmDetail(double change){
            var detail=PendingPeak.GetValueOrDefault().Detail;
            var frozen=detail.GetValueOrDefault();
            ConfirmOrder(frozen,change);
            detailScores[cue].Add(frozen.Blend,change,weight);
            residualScores[cue].Add(frozen.Correction,change,weight);
            if(details[cue]==null){
                details[cue]=new SignalFit(StrengthSites.Count,detailKeep);
                neighbours[cue]=new StrengthNeighbours(detailKeep);
            }
            neighbours[cue].Record(signalPeak,signedRise<0,weight,detail.HasValue?(double?)(change-frozen.Body):null);
            var at=new StrengthSites(signalPeak);
            details[cue].Add(at.Lower,initial,firstChange,signedRise,change,weight,frozen.Source,
                at.UpperWeight,signalPeak);
        }
    }
}
