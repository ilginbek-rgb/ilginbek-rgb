using System;
using System.Linq;

namespace Tunek
{
    internal static class VisualClock
    {
        internal const double CaptureSlackLimit=5e-7;
        const double TwoRelativeUnits=4.440892098500626e-16;
        // Capture time is reconstructed by subtracting delivery lag from
        // the age clock. Around a power of two, (t + lag) - lag can land
        // on the next representable value. Allow two relative rounding
        // units, capped at half a microsecond. Never relax frame ordering,
        // the device clock, or the exclusive limit on delivery lag.
        internal static double RoundingAllowance(double stamp){
            return Math.Min(CaptureSlackLimit,Math.Max(8,Math.Abs(stamp))*TwoRelativeUnits);
        }
        internal static bool By(double at,double end){
            return at<=end||at-end<=RoundingAllowance(end);
        }
    }

    // Statistics of independent object appearances, including appearances without a later outcome.
    public sealed partial class VisualLearning
    {
        internal LocalLearning Worker;
        public System.Collections.Generic.List<NeuralCue> Associations=new System.Collections.Generic.List<NeuralCue>();
        public bool ShouldSerializeAssociations(){return Associations.Count>0;}
        internal CueTrial BeginCue(Bird bird,int kind){
            if(Worker==null||!Worker.Ready||kind<=0||kind>=80)return null;
            var cue=Associations.FirstOrDefault(c=>c.Class==kind);
            if(cue==null){cue=new NeuralCue{Class=kind};Associations.Add(cue);}
            return new CueTrial(Worker,cue,bird);
        }
        // Current-session visual input and activity must never enter the XML save.
        internal readonly SpatialVision Spatial=new SpatialVision();
        internal readonly SupportRecall Support=new SupportRecall();
        public FormMemory Forms=new FormMemory();
        public ObjectContinuity Continuity=new ObjectContinuity();
        public bool ShouldSerializeContinuity(){return Continuity.Classes.Count>0||Continuity.Outlines.Count>0||
            Continuity.Colours.Count>0||Continuity.Supports.Count>0||Continuity.Areas.Count>0;}
        // Eight overlapping direction channels per object class. No trajectory,
        // frame, face or location is serialized. Old saves start with no evidence.
        public double[] Directions=new double[80*8];
        public double[] Encounters=new double[80],Last=Enumerable.Repeat(-10000.0,80).ToArray();
        public double[] Trials=new double[80],Consequences=new double[80*3];
        internal bool Appear(int kind,double now)
        {
            // Compare the earliest independent capture with the new
            // capture, never with the time its processing completed.
            if(!(now>=0&&now<=1e12)||!VisualClock.By(Last[kind]+25,now))return false;
            Encounters[kind]=Math.Min(10000,Encounters[kind]+1);
            Last[kind]=now;return true;
        }
        internal void Outcome(int kind,int outcome,double credit)
        {
            Trials[kind]=.88*Trials[kind]+1;
            for(int j=0;j<3;j++)Consequences[kind*3+j]=.88*Consequences[kind*3+j]+(j==outcome?credit:0);
        }
        internal double Interest(Bird bird,int kind,double age,CueTrial trial=null)
        {
            double curiosity=(.18+.82*bird.ExploreNeed)*bird.Curiosity;
            double novelty=curiosity/(1+.43*Encounters[kind]);
            double confidence=Trials[kind]/(Trials[kind]+2);
            double anticipated=0;
            if(Trials[kind]>=2.55){
                double[] needs={bird.Hunger,bird.Thirst,bird.ExploreNeed*.75};
                for(int j=0;j<3;j++){
                    double learned=Consequences[kind*3+j]/(1+Trials[kind]);
                    // Modulate an existing association, never create a new stimulus.
                    double boost=trial==null?0:.12*trial.Estimate(j);
                    anticipated=Math.Max(anticipated,needs[j]*learned*(1+boost));
                }
            }
            return Life.Unit((novelty+.95*anticipated*confidence)*Math.Exp(-Math.Max(0,age-1)/18));
        }
        public bool Valid(double now)
        {
            if(Associations==null||Associations.Count>79||
                Associations.Any(c=>c==null||c.Class<1||c.Class>=80||!NeuralCue.Valid(c.V1))||
                Associations.Select(c=>c.Class).Distinct().Count()!=Associations.Count)return false;
            if(Forms==null||!Forms.Valid(now)||Continuity==null||!Continuity.Valid())return false;
            if(Directions==null||Directions.Length!=640||Directions.Any(v=>!(v>=0&&v<=10.00001)))return false;
            if(Encounters==null||Encounters.Length!=80||Last==null||Last.Length!=80||Trials==null||Trials.Length!=80||Consequences==null||Consequences.Length!=240)return false;
            for(int i=0;i<80;i++){
                double total=0;for(int j=0;j<8;j++)total+=Directions[i*8+j];
                if(total>Math.Min(i==0?0:Encounters[i],10)+.00001)return false;
                if(!(Encounters[i]>=0&&Encounters[i]<=10000&&Last[i]>=-10000&&Last[i]<=now&&Trials[i]>=0&&Trials[i]<9))return false;
                for(int j=0;j<3;j++)if(!(Consequences[i*3+j]>=0&&Consequences[i*3+j]<=Trials[i]+.00001))return false;
            }
            return ValidMotion();
        }
    }
}
