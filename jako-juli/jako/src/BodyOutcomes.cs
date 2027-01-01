using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    // Pressure and relief have separate traces. No channel names an action,
    // individual, detected word or object. All quantities are model units.
    public sealed class BodyPath
    {
        [XmlAttribute] public int Cue,Events;
        [XmlAttribute] public double Evidence,WeightSquares;
        public double[] Easing=new double[BodyOutcomes.Size],Rising=new double[BodyOutcomes.Size];
        public double[] Second=new double[BodyOutcomes.Size];
        public PairedForecastScore[] Scores=new PairedForecastScore[BodyOutcomes.Size];
        public PairedForecastScore[] ByCredit=new PairedForecastScore[BodyOutcomes.Size];
        public PairedForecastScore[] AgainstStart=new PairedForecastScore[BodyOutcomes.Size];
        public PairedForecastScore[] AgainstContext=new PairedForecastScore[BodyOutcomes.Size];
        public PairedForecastScore[] AgainstProducts=new PairedForecastScore[BodyOutcomes.Size];
        public BodyCoupling Coupling;

        bool ValidPair(PairedForecastScore s){
            return s==null||(s.ValidScore(Math.Min(20,Events-1))&&s.GapSecond<=s.Checks+1e-10&&
                s.WeightSquares<=s.Checks*s.Checks+1e-10);
        }
        internal bool Valid(){
            if(Coupling!=null&&!Coupling.Valid(this))return false;
            if(Cue<0||Cue>=SensoryCircuit.Channels||Events<=0||Events>1000000000||!(Evidence>0&&Evidence<=1)||
                !(WeightSquares>0&&WeightSquares<=Evidence*Evidence+1e-10&&
                    WeightSquares*Events+1e-10>=Evidence*Evidence&&WeightSquares<=.35*Evidence+1e-10)||
                Second==null||Second.Length!=BodyOutcomes.Size||
                Easing==null||Rising==null||Scores==null||Easing.Length!=BodyOutcomes.Size||
                Rising.Length!=BodyOutcomes.Size||Scores.Length!=BodyOutcomes.Size||
                ByCredit==null||ByCredit.Length!=BodyOutcomes.Size||
                AgainstStart==null||AgainstStart.Length!=BodyOutcomes.Size||
                AgainstContext==null||AgainstContext.Length!=BodyOutcomes.Size||
                AgainstProducts==null||AgainstProducts.Length!=BodyOutcomes.Size)return false;
            for(int i=0;i<BodyOutcomes.Size;i++){
                double magnitude=Easing[i]+Rising[i];
                if(!(Easing[i]>=0&&Rising[i]>=0&&magnitude<=Evidence+1e-10&&
                    Second[i]>=0&&Second[i]<=magnitude+1e-10&&magnitude*magnitude<=Evidence*Second[i]+1e-10))return false;
                if(!ValidPair(Scores[i])||!ValidPair(AgainstStart[i])||!ValidPair(AgainstContext[i]))return false;
                var weighted=ByCredit[i];
                if(weighted!=null&&(!ValidPair(weighted)||Scores[i]==null||weighted.Checks<=0||
                    weighted.Checks>Scores[i].Checks+1e-10||weighted.WeightSquares>Scores[i].WeightSquares+1e-10||
                    weighted.WeightSquares*(Events-1)+1e-10<weighted.Checks*weighted.Checks))return false;
                if(AgainstStart[i]!=null&&(Scores[i]==null||AgainstStart[i].Checks>Scores[i].Checks+1e-10))return false;
                if(AgainstContext[i]!=null&&(AgainstStart[i]==null||AgainstContext[i].Checks>AgainstStart[i].Checks+1e-10))return false;
                if(!ValidPair(AgainstProducts[i])||AgainstProducts[i]!=null&&
                    (AgainstContext[i]==null||AgainstProducts[i].Checks>AgainstContext[i].Checks+1e-10))return false;
            }
            return true;
        }
    }

    // Predict final squared need from initial squared need, pooling all cues.
    // Only normalized moments survive. No action or sensory label enters the fit.
    public struct BodyStartEstimate
    {
        [XmlAttribute] public double Mass,X,Y,XX,XY,YY;
        internal void Learn(double x,double y,double rate){
            Mass+=rate*(1-Mass);
            double k=rate/Mass;
            X+=k*(x-X);Y+=k*(y-Y);
            XX+=k*(x*x-XX);XY+=k*(x*y-XY);YY+=k*(y*y-YY);
        }
        internal double? Change(double x){
            if(Mass<.35)return null;
            double variance=XX-X*X;
            double end=variance<=1e-10?Y:Y+(XY-X*Y)*(x-X)/variance;
            return x-Life.Unit(end);
        }
        internal bool Valid(){
            if(Mass==0)return X==0&&Y==0&&XX==0&&XY==0&&YY==0;
            const double tolerance=1e-10;
            double cov=XY-X*Y;
            return Mass>0&&Mass<=1&&X>=0&&X<=1&&Y>=0&&Y<=1&&
                XX>=X*X-tolerance&&XX<=X+tolerance&&YY>=Y*Y-tolerance&&YY<=Y+tolerance&&
                XY>=Math.Max(0,X+Y-1)-tolerance&&XY<=Math.Min(X,Y)+tolerance&&
                cov*cov<=Math.Max(0,XX-X*X)*Math.Max(0,YY-Y*Y)+tolerance;
        }
    }

    // Only the trace of the current episode keeps a frozen prediction.
    internal sealed class BodyPrediction
    {
        internal int Cue,Trusted,CueOnly,OwnStart,Joint,CreditTested,CreditSupported;
        internal BodyStartEstimate[] Start;
        internal BodyRegression.Estimate Context,Products,PairContext;
        internal BodyCoupling.Estimate Coupling;
        internal BodyOrder.Forecast Order;
        internal readonly double[] Specific=new double[BodyOutcomes.Size],Other=new double[BodyOutcomes.Size];
    }

    public sealed class BodyOutcomes
    {
        internal const int Size=7;
        [XmlElement("Path")] public List<BodyPath> Paths=new List<BodyPath>();
        public BodyStartEstimate[] Start=new BodyStartEstimate[Size];
        public BodyContext Context;
        public BodyProducts Products;
        public BodyPairContext PairContext;
        internal static double[] Read(Bird bird){
            if(bird==null||bird.Paused||!bird.Vitals.Alive)return null;
            return new[]{bird.Hunger,bird.Thirst,bird.Fatigue,bird.SleepNeed,bird.Social,bird.Stress,bird.Mind.Feathers.Sensation};
        }
        // Weighted uncertainty of the mean. This is a conservative display
        // filter, not an independence claim about real sensory episodes.
        static double Uncertainty(double mass,double squares,double second,double mean){
            double n=mass*mass/squares;
            return n<=2?double.PositiveInfinity:Math.Max(0,second/mass-mean*mean)/(n-1);
        }
        internal BodyPrediction Predict(int cue){
            var path=Paths.Find(p=>p.Cue==cue);
            if(path==null||path.Evidence<.35)return null;
            var prediction=new BodyPrediction{Cue=cue};
            double support=0,squares=0;
            var second=new double[Size];
            foreach(var p in Paths)if(p!=path){
                support+=p.Evidence;squares+=p.WeightSquares;
                for(int i=0;i<Size;i++){
                    prediction.Other[i]+=p.Easing[i]-p.Rising[i];second[i]+=p.Second[i];
                }
            }
            if(support<.35)return null;
            prediction.Start=(BodyStartEstimate[])Start.Clone();
            if(Context!=null)prediction.Context=Context.Freeze();
            if(Products!=null)prediction.Products=Products.Freeze();
            if(prediction.Products!=null&&path.Coupling!=null&&PairContext!=null){
                prediction.PairContext=PairContext.Freeze();
                if(prediction.PairContext!=null)prediction.Coupling=path.Coupling.Freeze(Paths);
                if(prediction.Coupling!=null&&prediction.Coupling.Frequency!=null&&PairContext.Frequency!=null)
                    prediction.Coupling.Frequency.Initial=PairContext.Frequency.Freeze();
            }
            for(int i=0;i<Size;i++){
                prediction.Other[i]/=support;
                prediction.Specific[i]=(path.Easing[i]-path.Rising[i])/path.Evidence;
                var score=path.Scores[i];
                double own=Uncertainty(path.Evidence,path.WeightSquares,path.Second[i],prediction.Specific[i]);
                double rest=Uncertainty(support,squares,second[i],prediction.Other[i]);
                if(score!=null&&score.Useful&&Math.Abs(prediction.Specific[i])>2*Math.Sqrt(own)+1e-8&&
                    Math.Abs(prediction.Specific[i]-prediction.Other[i])>2*Math.Sqrt(own+rest)+1e-8){
                    prediction.CueOnly|=1<<i;
                    var comparison=path.AgainstStart[i];
                    if(comparison!=null&&comparison.Useful){
                        prediction.OwnStart|=1<<i;
                        var joint=path.AgainstContext[i];
                        if(prediction.Context!=null&&joint!=null&&joint.Useful){
                            prediction.Joint|=1<<i;
                            var pair=path.AgainstProducts[i];
                            if(prediction.Products!=null&&pair!=null&&pair.Useful){
                                prediction.Trusted|=1<<i;
                                // At onset the delay until a future outcome is
                                // unknown. Keep this sensitivity check separate
                                // from the forecast for an ordinary encounter.
                                var weighted=path.ByCredit[i];
                                if(weighted!=null&&weighted.WeightSquares>0&&
                                    weighted.Checks*weighted.Checks>2*weighted.WeightSquares){
                                    prediction.CreditTested|=1<<i;
                                    if(OutcomeCalibration.PairedAdvantage(weighted.Checks,weighted.WeightSquares,
                                        weighted.Advantage,weighted.GapSecond)>0)prediction.CreditSupported|=1<<i;
                                }
                            }
                        }
                    }
                }
            }
            return prediction;
        }
        internal static bool Measured(double[] values){
            if(values==null||values.Length!=Size)return false;
            foreach(double x in values)if(!(x>=0&&x<=1))return false;
            return true;
        }
        internal static void Record(AffectiveMemory memory,int cue,BodyPrediction trial,
            double[] before,double[] after,double rate,double credit=1){
            if(cue<0||cue>=SensoryCircuit.Channels||!(rate>0&&rate<=.35)||
                !(credit>0&&credit<=1)||!Measured(before)||!Measured(after))return;
            if(memory.Body==null)memory.Body=new BodyOutcomes();
            var paths=memory.Body.Paths;
            var path=paths.Find(p=>p.Cue==cue);
            if(path==null){path=new BodyPath{Cue=cue};paths.Add(path);}
            if(path.Coupling==null)path.Coupling=new BodyCoupling();
            path.Coupling.Learn(trial!=null&&trial.Cue==cue?trial:null,before,after,rate,credit);
            if(memory.Body.PairContext==null)memory.Body.PairContext=new BodyPairContext();
            memory.Body.PairContext.Learn(before,after,rate);
            if(memory.Body.PairContext.Frequency==null)memory.Body.PairContext.Frequency=new BodyDirectionContext();
            memory.Body.PairContext.Frequency.Learn(before,after,1-BodyDirections.Keep);
            for(int i=0;i<Size;i++){
                double value=(before[i]-after[i])*(before[i]+after[i]);
                if(trial!=null&&trial.Cue==cue&&path.Events>0){
                    // Outperform both a no-change prediction and the pooled
                    // forecast of all other cues on the SAME later outcome.
                    double specific=value-trial.Specific[i],other=value-trial.Other[i];
                    if(path.Scores[i]==null)path.Scores[i]=new PairedForecastScore();
                    double advantage=(Math.Min(value*value,other*other)-specific*specific)/4;
                    path.Scores[i].Record(advantage);
                    // Same frozen forecasts and same competing errors as above.
                    // Only the relative credit changes, never the plasticity rate.
                    if(path.ByCredit[i]==null)path.ByCredit[i]=new PairedForecastScore();
                    path.ByCredit[i].RecordWeighted(advantage,credit);
                    // Coefficients frozen at onset, initial load measured at
                    // choice. Score first, before either fit sees this outcome.
                    double? expected=trial.Start[i].Change(before[i]*before[i]);
                    if(expected.HasValue){
                        double error=value-expected.Value;
                        double gap=(error*error-specific*specific)/4;
                        if(path.AgainstStart[i]==null)path.AgainstStart[i]=new PairedForecastScore();
                        path.AgainstStart[i].Record(Math.Abs(gap)<1e-12?0:gap);
                        if(trial.Context!=null){
                            double jointError=value-trial.Context.Change(before,i);
                            double jointGap=(jointError*jointError-specific*specific)/4;
                            if(path.AgainstContext[i]==null)path.AgainstContext[i]=new PairedForecastScore();
                            path.AgainstContext[i].Record(Math.Abs(jointGap)<1e-12?0:jointGap);
                            if(trial.Products!=null){
                                double errorPair=value-trial.Products.Change(before,i);
                                double gain=(errorPair*errorPair-specific*specific)/4;
                                if(path.AgainstProducts[i]==null)path.AgainstProducts[i]=new PairedForecastScore();
                                path.AgainstProducts[i].Record(Math.Abs(gain)<1e-12?0:gain);
                            }
                        }
                    }
                }
                memory.Body.Start[i].Learn(before[i]*before[i],after[i]*after[i],rate);
                path.Easing[i]+=rate*(Math.Max(0,value)-path.Easing[i]);
                path.Rising[i]+=rate*(Math.Max(0,-value)-path.Rising[i]);
                path.Second[i]+=rate*(value*value-path.Second[i]);
            }
            if(memory.Body.Context==null)memory.Body.Context=new BodyContext();
            memory.Body.Context.Learn(before,after,rate);
            if(memory.Body.Products==null)memory.Body.Products=new BodyProducts();
            memory.Body.Products.Learn(before,after,rate);
            path.Evidence+=rate*(1-path.Evidence);
            path.WeightSquares=(1-rate)*(1-rate)*path.WeightSquares+rate*rate;
            path.Events=Math.Min(1000000000,path.Events+1);
        }
        internal bool Valid(int episodes){
            if(Paths==null||Paths.Count==0||Paths.Count>SensoryCircuit.Channels||Start==null||Start.Length!=Size)return false;
            foreach(var fit in Start)if(!fit.Valid()||fit.Mass!=Start[0].Mass)return false;
            if(Context!=null&&(!Context.Valid()||Context.Mass>Start[0].Mass+1e-10))return false;
            if(Products!=null&&(Context==null||!Products.Valid()||Products.Mass>Context.Mass+1e-10))return false;
            if(PairContext!=null&&(Products==null||!PairContext.Valid()||PairContext.Mass>Products.Mass+1e-10))return false;
            var frequency=PairContext==null?null:PairContext.Frequency;
            if(frequency!=null&&!frequency.Valid())return false;
            long votes=0;
            double pairedMass=0;
            int directionPaths=0;bool scoredDirection=false;
            int seen=0;long sum=0;
            foreach(var p in Paths){
                if(p==null||!p.Valid()||(seen&(1<<p.Cue))!=0)return false;
                if(p.Coupling!=null&&(PairContext==null||p.Coupling.Mass>PairContext.Mass+1e-10))return false;
                if(p.Coupling!=null)pairedMass+=p.Coupling.Mass;
                if(p.Coupling!=null&&p.Coupling.Directions!=null){
                    directionPaths++;
                    scoredDirection|=p.Coupling.Directions.Forecasts>0;
                    votes+=p.Coupling.Directions.Events;
                    if(p.Coupling.Directions.ContextChecks>0&&(frequency==null||frequency.Mass<.35))return false;
                }
                if(Start[0].Mass<.35)foreach(var score in p.AgainstStart)if(score!=null)return false;
                if(Context==null||Context.Mass<.35)foreach(var score in p.AgainstContext)if(score!=null)return false;
                if(Products==null||Products.Mass<.35)foreach(var score in p.AgainstProducts)if(score!=null)return false;
                seen|=1<<p.Cue;sum+=p.Events;
            }
            if(PairContext!=null){
                if(pairedMass==0||PairContext.Mass>pairedMass+1e-10)return false;
                foreach(var p in Paths)if(p.Coupling!=null&&p.Coupling.Scores[0]!=null&&
                    pairedMass-p.Coupling.Mass<.35-1e-10)return false;
            }
            if(frequency!=null&&frequency.Mass>1-Math.Pow(BodyDirections.Keep,votes)+1e-10)return false;
            return (!scoredDirection||directionPaths>1)&&Math.Min(sum,1000000000L)<=episodes;
        }
    }
}
