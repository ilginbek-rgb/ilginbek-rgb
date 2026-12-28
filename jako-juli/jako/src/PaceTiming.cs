using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // Two distance estimates are already available before takeoff. Neither
    // a planned route around an obstacle nor its final duration is an input.
    internal struct PaceTrial
    {
        internal int Cue;
        internal double Approach,Explore;
        internal double? Alternative;
    }

    public sealed class PaceComparison : PairedForecastScore
    {
        [XmlAttribute] public double Loss;
        internal void Compare(double baseline,double alternate,double observation){
            double a=baseline-observation,b=alternate-observation;
            // Same one-second squared floor as the distance comparison.
            double scale=1+a*a+b*b;
            Record((a*a-b*b)/scale);
            Loss=.95*Loss+b*b/scale;
        }
        internal double Estimate(double baseline,double alternate){
            if(Checks<=2)return baseline;
            double gain=OutcomeCalibration.PairedAdvantage(Checks,WeightSquares,Advantage,GapSecond);
            if(gain<=0)return baseline;
            return baseline+(alternate-baseline)*gain/(gain+Loss+1e-8*Checks);
        }
        internal bool Valid(){
            return ValidScore(20)&&WeightSquares<=Checks*Checks+1e-9&&GapSecond<=Checks&&
                Loss>=0&&Loss<=Checks&&Advantage+Loss>=-1e-9&&Advantage+2*Loss<=Checks+1e-9;
        }
    }

    // An estimate of time to the near zone for a familiar nominal duration.
    // Only completed, measurable crossings can test and update this channel.
    public sealed class PaceTiming
    {
        [XmlAttribute] public int Cue;
        [XmlAttribute] public double Mass,Mean;
        public PaceComparison Approach=new PaceComparison(),Explore=new PaceComparison();
        // A single independent crossing stays in working memory only.
        double? recent;

        internal void Learn(PaceTrial first,double observed,double rate){
            if(first.Alternative.HasValue){
                Approach.Compare(first.Approach,first.Alternative.Value,observed);
                Explore.Compare(first.Explore,first.Alternative.Value,observed);
            }
            double added=Math.Min(1,rate),gain=added/(Mass+added);
            double error=observed-Mean;
            if(Mass>=2){
                // Bound the influence of a single surprise. The last
                // observation can accelerate adaptation only if it predicted
                // this crossing better than the established estimate did.
                double loss=error*error;
                gain/=Math.Sqrt(1+loss);
                if(recent.HasValue){
                    double miss=observed-recent.Value,shortLoss=miss*miss;
                    double advantage=Math.Max(0,(loss-shortLoss)/(1+loss+shortLoss));
                    gain+=advantage*(added/(1+added)-gain);
                }
            }
            Mean+=gain*error;
            recent=observed;
            Mass=Math.Min(12,Mass+added);
        }
        internal bool Valid(){
            return Cue>=2&&Cue<=16&&Mass>0&&Mass<=12&&Mean>0&&Mean<=16&&
                Approach!=null&&Explore!=null&&Approach.Valid()&&Explore.Valid()&&
                Approach.Checks==Explore.Checks&&Approach.WeightSquares==Explore.WeightSquares;
        }
    }

    public sealed partial class FlightTiming
    {
        public List<PaceTiming> Pace=new List<PaceTiming>();
        public bool ShouldSerializePace(){return Pace.Count>0;}
        bool ValidPace(){
            return Pace!=null&&Pace.Count<=15&&Pace.All(p=>p!=null&&p.Valid())&&
                Pace.Select(p=>p.Cue).Distinct().Count()==Pace.Count&&(Pace.Count==0||Evidence.Any(x=>x>0));
        }
        internal PaceTrial BeforeFlight(double span,int cue){
            if(!(span>0)||!SensoryTrace.Finite(span)||cue<2||cue>16)return new PaceTrial();
            var history=Pace.Find(p=>p.Cue==cue);
            return new PaceTrial{Cue=cue,Approach=Estimate(span,FlightPath.Contact*cue),
                Explore=Estimate(span,2),Alternative=history==null?(double?)null:history.Mean};
        }
        internal double RoomEstimate(double span,int cue,bool exploring){
            double baseline=Estimate(span,exploring?2:FlightPath.Contact*cue);
            if(!(span>0)||!SensoryTrace.Finite(span))return baseline;
            var history=Pace.Find(p=>p.Cue==cue);
            if(history==null)return baseline;
            var comparison=exploring?history.Explore:history.Approach;
            return comparison.Estimate(baseline,history.Mean);
        }
        void RecordPace(PaceTrial first,double observed,double rate){
            if(first.Cue<2||first.Cue>16)return;
            var history=Pace.Find(p=>p.Cue==first.Cue);
            if(history==null){history=new PaceTiming{Cue=first.Cue};Pace.Add(history);}
            history.Learn(first,observed,rate);
        }
    }
}
