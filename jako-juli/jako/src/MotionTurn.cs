using System;
using System.Collections.Generic;
using System.Windows;
using System.Xml.Serialization;

namespace Tunek
{
    // Alongside the difference of two headings, learn their sum. If
    // the initial heading changes by +a and the later one by -a, only
    // the sum stays stable. No surface normal or trajectory is supplied.
    public sealed class ReflectedFlow
    {
        const double Keep=MotionMemory.Keep;
        [XmlAttribute] public double Evidence,Cosine,Sine,Advantage,Second;
        public FlowComparison Fixed,Relative;
        double Checks {get{return (Evidence-1)/Keep;}}

        public sealed class FlowComparison
        {
            [XmlAttribute] public double Gap,GapSecond,Distance;
            internal double Weight(double n){
                if(Distance<=1e-12)return 0;
                double gain=MotionTurn.LowerGain(n,Gap,GapSecond);
                return gain<=1e-12?0:Life.Unit(gain/Distance);
            }
            internal void Score(double gain,Vector finish,Vector candidate,Vector rival,double mass,double pairs){
                double delta=gain-MotionTurn.Improvement(rival,finish);
                if(delta>0&&mass>pairs+1e-12){
                    // An older map may include a prefix of weight mass-pairs.
                    // Subtracting it places the comparable estimate within
                    // this disk. Credit only savings which survive its removal.
                    Vector centre=rival*((1+mass)/(1+pairs));
                    double radius=(mass-pairs)/(1+pairs);
                    double loss=Math.Max(0,(centre-finish).Length-radius);
                    delta=Math.Max(0,Math.Min(delta,loss*loss-(candidate-finish).LengthSquared));
                }
                Gap=Keep*Gap+delta;GapSecond=Keep*GapSecond+delta*delta;
                Distance=Keep*Distance+(candidate-rival).LengthSquared;
            }
            internal bool Valid(double n,double gain){
                double rival=gain-Gap;
                return rival>=-3*n-1e-8&&rival<=n+1e-8&&GapSecond>=0&&GapSecond<=16*n+1e-8&&
                    Distance>=0&&Distance<=4*n+1e-8&&GapSecond<=16*Distance+1e-8&&
                    Gap*Gap<=n*GapSecond+1e-8&&(n>0||Gap==0&&GapSecond==0&&Distance==0);
            }
        }
        internal Vector Candidate(Vector start){
            // Multiply the learned moment by the conjugate of the input.
            return new Vector(Cosine*start.X+Sine*start.Y,Sine*start.X-Cosine*start.Y)/(1+Evidence);
        }
        internal Vector Combine(Vector ordinary,Vector candidate){
            double support=MotionTurn.Support(Checks,Advantage,Second);
            if(support==0)return ordinary;
            // Both comparisons describe the same measured pair. A match
            // against one alone cannot establish that the sum generalizes.
            double weight=Math.Min(Fixed.Weight(Checks),Relative.Weight(Checks));
            return ordinary+weight*(support*candidate-ordinary);
        }
        internal void Learn(Vector start,Vector finish,Vector candidate,Vector world,Vector relative,double worldMass,double relativeMass){
            if(Evidence==0){Fixed=new FlowComparison();Relative=new FlowComparison();}
            else{
                double gain=MotionTurn.Improvement(candidate,finish);
                Advantage=Keep*Advantage+gain;Second=Keep*Second+gain*gain;
                Fixed.Score(gain,finish,candidate,world,worldMass,Evidence);
                Relative.Score(gain,finish,candidate,relative,relativeMass,Evidence);
            }
            Cosine=Keep*Cosine+(start.X*finish.X-start.Y*finish.Y);
            Sine=Keep*Sine+(start.X*finish.Y+start.Y*finish.X);
            Evidence=Keep*Evidence+1;
        }
        internal bool Valid(double pairs){
            double n=Checks,energy=Cosine*Cosine+Sine*Sine;
            return Evidence>=1&&Evidence<=pairs+1e-8&&energy<=Evidence*Evidence+1e-8&&
                (n>0||energy>=1-1e-8)&&MotionTurn.ValidSupport(n,Advantage,Second)&&
                Fixed!=null&&Relative!=null&&Fixed.Valid(n,Advantage)&&Relative.Valid(n,Advantage);
        }
    }

    // Use doubled angles for lines of motion. A reversal has the same
    // axis, but it must not count as evidence for either signed heading.
    // Only completed pairs enter these sums, never the independent
    // first-sighting history or an inferred outcome from an older save.
    public sealed class TurnAxis
    {
        const double Keep=MotionMemory.Keep;
        [XmlAttribute] public double Evidence,X,Y,Cosine,Sine;
        [XmlAttribute] public double FixedGain,FixedSecond,RelativeGain,RelativeSecond,Gain;
        public ReflectedFlow Reflection;
        double Checks {get{return (Evidence-1)/Keep;}}

        internal Vector Combine(Vector world,Vector relative){
            double a=MotionTurn.Support(Checks,FixedGain,FixedSecond);
            double b=MotionTurn.Support(Checks,RelativeGain,RelativeSecond);
            // Both forecasts concern the same sample. Agreement should not
            // double confidence. Opposite vectors represent orthogonal axes.
            if(a+b==0)return new Vector();
            return (a*world+b*relative)*(Math.Max(a,b)/(a+b));
        }
        internal void Learn(PendingTurn trial,Vector finish){
            Vector start=MotionForecast.DoubleAngle(trial.Start),end=MotionForecast.DoubleAngle(finish);
            if(Reflection==null)Reflection=new ReflectedFlow();
            Reflection.Learn(start,end,trial.ReflectedAxis,trial.FixedAxis,trial.RelativeAxis,Evidence,Evidence);
            if(Evidence>0){
                double a=MotionTurn.Improvement(trial.FixedAxis,end);
                double b=MotionTurn.Improvement(trial.RelativeAxis,end);
                FixedGain=Keep*FixedGain+a;FixedSecond=Keep*FixedSecond+a*a;
                RelativeGain=Keep*RelativeGain+b;RelativeSecond=Keep*RelativeSecond+b*b;
                Gain=Keep*Gain+MotionTurn.Improvement(trial.AxisPrediction,end);
            }
            X=Keep*X+end.X;Y=Keep*Y+end.Y;
            Cosine=Keep*Cosine+start*end;
            Sine=Keep*Sine+Vector.CrossProduct(start,end);
            Evidence=Keep*Evidence+1;
        }
        internal static bool Compatible(Vector signed,double mass,Vector axis,double pairs){
            // For a unit complex turn z, |E(z²)-E(z)²| <= 1-|E(z)|².
            // Either moment may be newer. Allow the unmatched prefix
            // without treating the missing measurements as evidence.
            var difference=MotionForecast.DoubleAngle(signed)-mass*axis;
            double allowance=mass*mass-signed.LengthSquared+mass*Math.Abs(mass-pairs);
            return difference.Length<=allowance+1e-7;
        }
        internal bool Valid(MotionTurn turn){
            double n=Checks,pairs=turn.Evidence;
            return Evidence>=1&&Evidence<=pairs+1e-8&&
                (Reflection==null||Reflection.Valid(Evidence))&&
                Compatible(new Vector(turn.Cosine,turn.Sine),pairs,new Vector(Cosine,Sine),Evidence)&&
                X*X+Y*Y<=Evidence*Evidence+1e-8&&
                Cosine*Cosine+Sine*Sine<=Evidence*Evidence+1e-8&&
                (n>0||X*X+Y*Y>=1-1e-8&&Cosine*Cosine+Sine*Sine>=1-1e-8)&&
                MotionTurn.ValidSupport(n,FixedGain,FixedSecond)&&MotionTurn.ValidSupport(n,RelativeGain,RelativeSecond)&&
                Gain>=-3*n-1e-8&&Gain<=n+1e-8&&(n>0||Gain==0);
        }
    }

    // The second flow may point the same way across very different
    // initial headings. Keep its signed direction apart from the first
    // sighting histogram and the unsigned axis. Only completed pairs count.
    public sealed class FinishHeading
    {
        const double Keep=MotionMemory.Keep;
        [XmlAttribute] public double Evidence,X,Y,Advantage,Second,Gap,GapSecond,Distance;
        public ReflectedFlow Reflection;
        double Checks {get{return (Evidence-1)/Keep;}}
        internal Vector Candidate {get{return new Vector(X,Y)/(1+Evidence);}}
        internal Vector Combine(Vector world,Vector relative,double turnWeight){
            double fixedWeight=MotionTurn.Support(Checks,Advantage,Second);
            if(fixedWeight==0)return turnWeight*relative;
            if(turnWeight==0)return fixedWeight*world;
            // On shared outcomes, the least squares weight of the fixed
            // forecast is (1 + Gap/Distance)/2. Tilt the two support
            // weights using only the reliable part of this error gap.
            // Agreement never counts the same observed motion twice.
            double strength=Math.Max(fixedWeight,turnWeight);
            double gain=MotionTurn.LowerGain(Checks,Math.Abs(Gap),GapSecond);
            if(gain>0&&Distance>1e-12){
                double tilt=Math.Sign(Gap)*Life.Unit(gain/Distance);
                fixedWeight*=1+tilt;turnWeight*=1-tilt;
            }
            return (fixedWeight*world+turnWeight*relative)*(strength/(fixedWeight+turnWeight));
        }
        internal void Learn(PendingTurn trial,Vector finish,double relativeGain,double turnMass){
            if(Reflection==null)Reflection=new ReflectedFlow();
            Reflection.Learn(trial.Start,finish,trial.ReflectedHeading,trial.FixedHeading,trial.Candidate,Evidence,turnMass);
            if(Evidence>0){
                double gain=MotionTurn.Improvement(trial.FixedHeading,finish);
                double delta=gain-relativeGain;
                Advantage=Keep*Advantage+gain;Second=Keep*Second+gain*gain;
                Distance=Keep*Distance+(trial.Candidate-trial.FixedHeading).LengthSquared;
                Gap=Keep*Gap+delta;GapSecond=Keep*GapSecond+delta*delta;
            }
            X=Keep*X+finish.X;Y=Keep*Y+finish.Y;
            Evidence=Keep*Evidence+1;
        }
        internal bool Valid(MotionTurn turn){
            double n=Checks,relative=Advantage-Gap;
            // The older relative prediction can include an unpaired prefix.
            double extra=Math.Max(0,(turn.Evidence-Evidence)/Keep),prefix=turn.Advantage-relative;
            if(!(Evidence>=1&&Evidence<=turn.Evidence+1e-8&&X*X+Y*Y<=Evidence*Evidence+1e-8&&
                (n>0||X*X+Y*Y>=1-1e-8)&&MotionTurn.ValidSupport(n,Advantage,Second)&&
                relative>=-3*n-1e-8&&relative<=n+1e-8&&GapSecond>=0&&GapSecond<=16*n+1e-8&&
                Distance>=0&&Distance<=4*n+1e-8&&GapSecond<=16*Distance+1e-8&&
                prefix>=-3*extra-1e-8&&prefix<=extra+1e-8&&
                Gap*Gap<=n*GapSecond+1e-8&&(n>0||Gap==0&&GapSecond==0&&Distance==0)))return false;
            var axis=turn.Axis;
            if(Reflection!=null){
                if(!Reflection.Valid(Evidence))return false;
                if(axis!=null&&axis.Reflection!=null&&!TurnAxis.Compatible(
                    new Vector(Reflection.Cosine,Reflection.Sine),Reflection.Evidence,
                    new Vector(axis.Reflection.Cosine,axis.Reflection.Sine),axis.Reflection.Evidence))return false;
            }
            return axis==null||TurnAxis.Compatible(new Vector(X,Y),Evidence,new Vector(axis.X,axis.Y),axis.Evidence);
        }
    }

    // The dot and signed cross products encode angular change in the
    // frame of the initial flow. Absolute headings need not repeat.
    public sealed class MotionTurn
    {
        [XmlAttribute] public int Kind;
        [XmlAttribute] public double Evidence,Cosine,Sine,Advantage,Second,Gain;
        public TurnAxis Axis;
        public FinishHeading Finish;
        const double Keep=MotionMemory.Keep;
        // The first complete pair supplies a basis but cannot test one.
        double Checks {get{return (Evidence-1)/Keep;}}
        internal Vector Candidate(Vector start){
            return new Vector(Cosine*start.X-Sine*start.Y,Sine*start.X+Cosine*start.Y)/(1+Evidence);
        }
        internal double Confidence {get{return Support(Checks,Advantage,Second);}}
        internal static double Support(double n,double advantage,double second){
            return Life.Unit(LowerGain(n,advantage,second)/(1+n));
        }
        internal static double LowerGain(double n,double advantage,double second){
            if(n<=0)return 0;
            // For n = 1 + k + ... + k^(m-1), sum the squared weights.
            double squares=n*(2-(1-Keep)*n)/(1+Keep);
            return OutcomeCalibration.PairedAdvantage(n,squares,advantage,second);
        }
        internal static double Improvement(Vector estimate,Vector observed){
            // Squared error saved against a directionless prediction.
            return 2*(estimate*observed)-estimate.LengthSquared;
        }
        internal void Learn(PendingTurn trial,Vector observed){
            if(Axis==null)Axis=new TurnAxis();
            Axis.Learn(trial,observed);
            double gap=Improvement(trial.Candidate,observed);
            if(Finish==null)Finish=new FinishHeading();
            Finish.Learn(trial,observed,gap,Evidence);
            if(Evidence>0){
                Advantage=Keep*Advantage+gap;Second=Keep*Second+gap*gap;
                Gain=Keep*Gain+Improvement(trial.Prediction,observed);
            }
            Cosine=Keep*Cosine+trial.Start*observed;
            Sine=Keep*Sine+Vector.CrossProduct(trial.Start,observed);
            Evidence=Keep*Evidence+1;
        }
        internal static bool ValidSupport(double n,double advantage,double second){
            return advantage>=-3*n-1e-8&&advantage<=n+1e-8&&second>=0&&second<=9*n+1e-8&&
                advantage*advantage<=n*second+1e-8&&(n>0||advantage==0&&second==0);
        }
        internal bool Valid(double mass){
            double n=Checks;
            return Evidence>=1&&Evidence<=mass+1e-8&&Cosine*Cosine+Sine*Sine<=Evidence*Evidence+1e-8&&
                ValidSupport(n,Advantage,Second)&&Gain>=-3*n-1e-8&&Gain<=n+1e-8&&(n>0||Gain==0)&&
                (Axis==null||Axis.Valid(this))&&(Finish==null||Finish.Valid(this));
        }
    }

    // Held only by the confirmed visual track. Score the next scheduled
    // sample, or drop it if the object is missing, ambiguous or too late.
    internal sealed class PendingTurn
    {
        internal readonly Vector Start,Candidate,FixedHeading,Prediction;
        internal readonly Vector FixedAxis,RelativeAxis,AxisPrediction;
        internal readonly Vector ReflectedHeading,ReflectedAxis;
        readonly DateTime sampled;
        readonly double encounter;
        readonly int kind;
        bool closed;
        internal PendingTurn(int kind,double encounter,DateTime sampled,double angle,MotionTurn prior){
            this.kind=kind;this.encounter=encounter;this.sampled=sampled;
            Start=new Vector(Math.Cos(angle),Math.Sin(angle));
            if(prior!=null){
                Candidate=prior.Candidate(Start);
                var finish=prior.Finish;
                if(finish==null)Prediction=prior.Confidence*Candidate;
                else{
                    FixedHeading=finish.Candidate;
                    Prediction=finish.Combine(FixedHeading,Candidate,prior.Confidence);
                    if(finish.Reflection!=null){
                        ReflectedHeading=finish.Reflection.Candidate(Start);
                        Prediction=finish.Reflection.Combine(Prediction,ReflectedHeading);
                    }
                }
                var axis=prior.Axis;
                if(axis!=null){
                    // Freeze the competing expectations before observing
                    // the later flow. One ignores the initial orientation.
                    Vector v=MotionForecast.DoubleAngle(Start);
                    FixedAxis=new Vector(axis.X,axis.Y)/(1+axis.Evidence);
                    RelativeAxis=new Vector(axis.Cosine*v.X-axis.Sine*v.Y,axis.Sine*v.X+axis.Cosine*v.Y)/(1+axis.Evidence);
                    AxisPrediction=axis.Combine(FixedAxis,RelativeAxis);
                    if(axis.Reflection!=null){
                        ReflectedAxis=axis.Reflection.Candidate(v);
                        AxisPrediction=axis.Reflection.Combine(AxisPrediction,ReflectedAxis);
                    }
                }
            }
        }
        internal static bool ClearView(RoomItem item){
            return item.Twins==null&&!item.Clipped&&item.VisibleExtent.HasValue&&!item.AppearanceDeferred;
        }
        internal bool Finished(VisualLearning memory,RoomItem item,DateTime at){
            if(closed)return true;
            // Same capture clock as RoomVision.Offer. A busy dispatcher
            // can vary delivery latency by more than a simulation tick.
            double elapsed=(at-sampled).TotalSeconds;
            if(elapsed>=RoomVision.SamplePeriod){
                closed=true;
                if(elapsed<=2&&memory.Last[kind]==encounter&&item.Class==kind&&
                    item.MotionDirection.HasValue&&Math.Abs(item.MotionDirection.Value)<=Math.PI){
                    double angle=item.MotionDirection.Value;
                    var fit=memory.Turns.Find(t=>t.Kind==kind);
                    if(fit==null){fit=new MotionTurn{Kind=kind};memory.Turns.Add(fit);}
                    fit.Learn(this,new Vector(Math.Cos(angle),Math.Sin(angle)));
                }
            }
            return closed;
        }
    }

    public sealed partial class VisualLearning
    {
        public List<MotionTurn> Turns=new List<MotionTurn>();
        public bool ShouldSerializeTurns(){return Turns.Count>0;}
        internal PendingTurn AnticipateTurn(int kind,DateTime at,double angle){
            return new PendingTurn(kind,Last[kind],at,angle,Turns.Find(t=>t.Kind==kind));
        }
        bool ValidTurns(){
            if(Turns==null||Turns.Count>79)return false;
            var seen=new HashSet<int>();
            foreach(var fit in Turns){
                if(fit==null||fit.Kind<1||fit.Kind>=80||!seen.Add(fit.Kind))return false;
                double mass=0;
                for(int d=0;d<8;d++)mass+=Directions[8*fit.Kind+d];
                if(!fit.Valid(mass))return false;
            }
            return true;
        }
    }
}
