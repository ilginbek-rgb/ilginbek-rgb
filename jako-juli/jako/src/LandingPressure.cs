using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // Pressure and its change during flexion can separate supports that
    // produce the same four signals at touchdown. Each leading foot has
    // its own estimates. No branch identifier, geometry or destination.
    public sealed class LandingPressure
    {
        public sealed class Pattern : PairedForecastScore
        {
            [XmlAttribute] public long Samples;
            [XmlAttribute] public double Loss;
            [XmlAttribute] public double[] Cue=new double[8],FirstGrip=new double[GripMemory.Pads];
            double[] recent;

            internal double Distance(double[] cue){
                double sum=0;
                for(int d=0;d<4;d++){
                    double level=cue[d]-Cue[d],slope=.35*(cue[4+d]-Cue[4+d]);
                    sum+=level*level+slope*slope;
                }
                return sum/4;
            }
            internal double Weight(){
                if(Checks<4)return 0;
                double gain=OutcomeCalibration.PairedAdvantage(Checks,WeightSquares,Advantage,GapSecond);
                return gain>0?gain/(gain+Loss+.0001*Checks):0;
            }
            internal void Score(double baseline,double candidate){
                // Use the same unit across trials. Normalising each gain by
                // its two losses over-rewards occasional exact matches.
                Record(baseline-candidate);
                Loss=.95*Loss+candidate;
            }
            internal void Add(double[] cue,double[] observed){
                double rate=1.0/(1+Math.Min(15,Samples));
                for(int i=0;i<Cue.Length;i++)Cue[i]+=rate*(cue[i]-Cue[i]);
                if(Samples>=3){
                    // Bound one unexpected load. Only faster adaptation
                    // supported by a separate landing may outweigh the mean.
                    double old=PressureTrial.Error(FirstGrip,observed);
                    rate/=Math.Sqrt(1+100*old*old);
                    if(recent!=null){
                        double last=PressureTrial.Error(recent,observed);
                        double better=Math.Max(0,(old-2*last)/(.025+old+last));
                        rate+=better*(.5-rate);
                    }
                }
                if(recent==null)recent=new double[GripMemory.Pads];
                for(int i=0;i<FirstGrip.Length;i++){
                    recent[i]=observed[i];
                    FirstGrip[i]+=rate*(recent[i]-FirstGrip[i]);
                }
                Samples++;
            }
            internal bool Valid(){
                return Samples>0&&Cue!=null&&Cue.Length==8&&Cue.Take(4).All(x=>x>=0&&x<=1)&&
                    Cue.Skip(4).All(x=>Math.Abs(x)<=1)&&FirstGrip!=null&&FirstGrip.Length==GripMemory.Pads&&
                    FirstGrip.All(x=>x>=0&&x<=1)&&FirstGrip.Sum()>0&&ValidScore(Math.Min(20,Samples-1))&&
                    WeightSquares<=Checks*Checks+1e-10&&GapSecond<=Checks&&Loss>=0&&Loss<=Checks&&
                    Advantage+Loss>=-1e-9&&Advantage+Loss<=Checks+1e-9;
            }
        }

        [XmlAttribute] public long Closures;
        [XmlAttribute] public double[] Mean=new double[GripMemory.Pads];
        public List<Pattern> Patterns=new List<Pattern>();
        public PressureTransfer Transfer;
        internal bool Valid(long total){
            if(Closures<1||Closures>total||Patterns==null||Mean==null||Mean.Length!=GripMemory.Pads||
                Transfer!=null&&(Patterns.Count<2||!Transfer.Valid(Closures))||
                !Mean.All(x=>x>=0&&x<=1)||Mean.Sum()<=0)return false;
            long left=Closures;
            foreach(var p in Patterns){
                if(p==null||p.Samples>left||!p.Valid())return false;
                left-=p.Samples;
            }
            return left==0;
        }
    }

    // Predict the first full closure, which may precede a corrective step.
    // The sample remains provisional until both feet have settled.
    internal sealed class PressureTrial
    {
        const double Merge=.008*.008,Range=.020*.020;
        readonly double[] cue=new double[8],individual=new double[GripMemory.Pads],observed=new double[GripMemory.Pads],
            baseline=new double[GripMemory.Pads],average=new double[GripMemory.Pads],estimate=new double[GripMemory.Pads];
        LandingPressure.Pattern nearest;
        readonly DigitTrial digits=new DigitTrial();
        LandingTouch owner;
        LandingPressure source;
        bool comparable,active,captured,ambiguous;
        int offset;
        internal double? Expected(int pad){return active?(double?)estimate[pad]:null;}
        internal void Clear(){digits.Clear();owner=null;source=null;nearest=null;comparable=active=captured=ambiguous=false;}
        internal static double Error(double[] prediction,double[] observed){
            double error=0;
            for(int i=0;i<GripMemory.Pads;i++)error+=Math.Abs(prediction[i]-observed[i]);
            return error/GripMemory.Pads;
        }
        internal void Begin(LandingTouch map,int lead,double[] initial,double flexion,double[] change,
                            bool matched,double[] expected){
            Clear();
            offset=lead*GripMemory.Pads;
            owner=map;source=map.Pressure;
            // Compare closures at a common flexion using only values
            // observed before the first full grip, regardless of frame rate.
            for(int d=0;d<4;d++){
                cue[d]=Life.Unit(initial[d]+(.5-flexion)*change[d]);
                cue[4+d]=change[d];
            }
            if(map.Pressure==null)return;
            double mass=0;
            var match=new GripMatch<LandingPressure.Pattern>(Merge);
            if(matched)Array.Copy(expected,offset,baseline,0,baseline.Length);
            Array.Clear(estimate,0,estimate.Length);
            foreach(var pattern in map.Pressure.Patterns){
                double distance=pattern.Distance(cue);
                match.Consider(pattern,distance);
                if(!matched||distance>=Range)continue;
                double near=1-distance/Range;
                double weight=near*near*near*Math.Min(8,pattern.Samples);
                mass+=weight;
                // Each pattern earns its own departure from the first-touch
                // forecast. An untested neighbour contributes only that prior.
                // The cubic kernel already suppresses distant patterns.
                // Taper the correction by 1 - (distance / Range)^2 so that
                // a small mismatch near the centre is not penalised twice.
                double trusted=weight*near*(2-near)*pattern.Weight();
                for(int i=0;i<estimate.Length;i++)
                    estimate[i]+=trusted*(pattern.FirstGrip[i]-baseline[i]);
            }
            nearest=match.Unique;
            ambiguous=match.Ambiguous;
            if(!matched)return;
            // Score only the pattern that will receive this observation.
            // Freeze its own prediction before any of the means can change.
            comparable=nearest!=null;
            if(comparable)Array.Copy(nearest.FirstGrip,individual,individual.Length);
            for(int i=0;i<estimate.Length;i++){
                average[i]=map.Pressure.Mean[i];
                estimate[i]=mass>0?Life.Unit(baseline[i]+estimate[i]/mass):baseline[i];
            }
            digits.Begin(map.Pressure,cue,estimate);
            for(int i=0;i<estimate.Length;i++)if(Math.Abs(estimate[i]-baseline[i])>1e-10)active=true;
        }
        internal void Capture(double[] signals,double load){
            if(owner==null||captured)return;
            double sum=0;
            for(int i=0;i<observed.Length;i++){
                double value=signals[offset+i]/load;
                if(!(value>=0&&value<=1+1e-8)){Clear();return;}
                observed[i]=Life.Unit(value);
                sum+=observed[i];
            }
            captured=sum>0;
        }
        internal double? Finish(LandingTouch map,out bool learned,bool eligible=true){
            // A new pattern can be learned before it has any prediction
            // to score. Neither a forecast nor a partial cue proves closure.
            learned=captured&&eligible&&!ambiguous&&owner==map&&map.Pressure==source&&
                (nearest==null||source.Patterns.Contains(nearest))&&map.Contacts<long.MaxValue;
            if(!captured){Clear();return null;}
            double? result=active?(double?)Error(estimate,observed):null;
            if(learned){
                if(map.Pressure==null)map.Pressure=new LandingPressure();
                digits.Finish(map.Pressure,average,observed);
                if(nearest==null){
                    nearest=new LandingPressure.Pattern();
                    map.Pressure.Patterns.Add(nearest);
                }else if(comparable){
                    // A correction to the overall mean alone is not evidence
                    // that the shape of the closure predicted anything.
                    double reference=Math.Min(Error(baseline,observed),Error(average,observed));
                    nearest.Score(reference,Error(individual,observed));
                }
                nearest.Add(cue,observed);
                double rate=1.0/(1+Math.Min(31,map.Pressure.Closures));
                for(int i=0;i<GripMemory.Pads;i++)
                    map.Pressure.Mean[i]+=rate*(observed[i]-map.Pressure.Mean[i]);
                map.Pressure.Closures++;
            }
            Clear();
            return result;
        }
    }
}
