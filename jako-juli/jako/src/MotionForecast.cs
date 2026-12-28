using System;
using System.Collections.Generic;
using System.Windows;
using System.Xml.Serialization;

namespace Tunek
{
    // Fit a non-negative scale to earlier, out-of-sample vectors. A class
    // with an unreliable heading can still have a predictable line of motion.
    public sealed class MotionFit
    {
        [XmlAttribute] public double Agreement,Energy,Gain;
        internal double Scale {get{return Life.Unit(Agreement/(1+Energy));}}
        internal void Score(MotionCue cue,Vector measured){
            // The target has unit length. Gain is the reduction in squared
            // error relative to a zero vector (no directional preference).
            var forecast=cue.Predicted;
            Gain=MotionMemory.Keep*Gain+2*(forecast*measured)-forecast.LengthSquared;
            Agreement=MotionMemory.Keep*Agreement+cue.Basis*measured;
            Energy=MotionMemory.Keep*Energy+cue.Basis.LengthSquared;
        }
        internal bool Valid(double evidence){
            return Energy>=0&&Energy<=evidence+1e-8&&Agreement*Agreement<=Energy*evidence+1e-8&&
                Gain>=-3*evidence-1e-8&&Gain<=evidence+1e-8;
        }
    }

    public sealed class MotionMemory
    {
        internal const double Keep=.9;
        [XmlAttribute] public int Kind;
        [XmlAttribute] public double Evidence;
        public MotionFit Heading=new MotionFit(),Axis=new MotionFit();
        internal void Score(MotionForecast prior,double angle){
            var unit=new Vector(Math.Cos(angle),Math.Sin(angle));
            Heading.Score(prior.Heading,unit);
            Axis.Score(prior.Axis,MotionForecast.DoubleAngle(unit));
            Evidence=Keep*Evidence+1;
        }
        internal bool Valid(double mass){
            // The first observation cannot be its own prediction target.
            return Evidence>=1&&1+Keep*Evidence<=mass+1e-7&&Heading!=null&&Axis!=null&&
                Heading.Valid(Evidence)&&Axis.Valid(Evidence);
        }
    }

    internal struct MotionCue
    {
        internal readonly Vector Basis,Predicted;
        internal MotionCue(Vector resultant,double mass,MotionFit fit){
            Basis=resultant/(1+mass);
            Predicted=fit==null?new Vector():fit.Scale*Basis;
        }
    }

    // Frozen for one confirmed appearance, before the first usable local
    // flow. Neither the camera sample nor this ticket enters a saved bird.
    internal sealed class MotionForecast
    {
        internal readonly int Kind;
        internal readonly double At,Mass;
        internal readonly MotionCue Heading,Axis;
        internal bool Used;
        internal static Vector DoubleAngle(Vector v){
            return new Vector(v.X*v.X-v.Y*v.Y,2*v.X*v.Y);
        }
        internal MotionForecast(int kind,double at,double[] channels,MotionMemory fit){
            Kind=kind;At=at;
            var heading=new Vector();var axis=new Vector();
            for(int i=0;i<8;i++){
                double weight=channels[8*kind+i];
                if(weight==0)continue;
                double a=i*Math.PI/4;
                var unit=new Vector(Math.Cos(a),Math.Sin(a));
                Mass+=weight;
                heading+=weight*unit;
                // Double each angle before summing. Opposite headings then
                // cancel in the first moment and reinforce in the second.
                axis+=weight*DoubleAngle(unit);
            }
            Heading=new MotionCue(heading,Mass,fit==null?null:fit.Heading);
            Axis=new MotionCue(axis,Mass,fit==null?null:fit.Axis);
        }
    }

    public sealed partial class VisualLearning
    {
        public List<MotionMemory> MotionFits=new List<MotionMemory>();
        public bool ShouldSerializeMotionFits(){return MotionFits.Count>0;}
        internal MotionForecast ExpectMotion(int kind){
            return new MotionForecast(kind,Last[kind],Directions,MotionFits.Find(f=>f.Kind==kind));
        }
        internal bool ObserveDirection(MotionForecast prior,double radians){
            if(prior==null||prior.Used||!(Math.Abs(radians)<=Math.PI))return false;
            int kind=prior.Kind;
            if(kind<=0||kind>=80||prior.At<0||prior.At!=Last[kind])return false;
            prior.Used=true;
            if(prior.Mass>0){
                var fit=MotionFits.Find(f=>f.Kind==kind);
                if(fit==null){fit=new MotionMemory{Kind=kind};MotionFits.Add(fit);}
                fit.Score(prior,radians);
            }
            double angle=(radians+2*Math.PI)*4/Math.PI;
            int lo=(int)angle;double mix=angle-lo;
            for(int i=0;i<8;i++)Directions[8*kind+i]*=MotionMemory.Keep;
            Directions[8*kind+(lo%8)]+=1-mix;
            Directions[8*kind+((lo+1)%8)]+=mix;
            return true;
        }
        bool ValidMotion(){
            if(MotionFits==null||MotionFits.Count>79)return false;
            var seen=new HashSet<int>();
            foreach(var fit in MotionFits){
                if(fit==null||fit.Kind<=0||fit.Kind>=80||!seen.Add(fit.Kind))return false;
                double mass=0;
                for(int j=0;j<8;j++)mass+=Directions[8*fit.Kind+j];
                if(!fit.Valid(mass))return false;
            }
            return ValidTurns();
        }
    }
}
