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

        internal bool Valid(){
            if(Cue<0||Cue>=SensoryCircuit.Channels||Events<=0||Events>1000000000||!(Evidence>0&&Evidence<=1)||
                !(WeightSquares>0&&WeightSquares<=Evidence*Evidence+1e-10&&
                    WeightSquares*Events+1e-10>=Evidence*Evidence&&WeightSquares<=.35*Evidence+1e-10)||
                Second==null||Second.Length!=BodyOutcomes.Size||
                Easing==null||Rising==null||Scores==null||Easing.Length!=BodyOutcomes.Size||
                Rising.Length!=BodyOutcomes.Size||Scores.Length!=BodyOutcomes.Size)return false;
            for(int i=0;i<BodyOutcomes.Size;i++){
                double magnitude=Easing[i]+Rising[i];
                if(!(Easing[i]>=0&&Rising[i]>=0&&magnitude<=Evidence+1e-10&&
                    Second[i]>=0&&Second[i]<=magnitude+1e-10&&magnitude*magnitude<=Evidence*Second[i]+1e-10))return false;
                var s=Scores[i];
                if(s!=null&&(!s.ValidScore(Math.Min(20,Events-1))||s.GapSecond>s.Checks+1e-10||
                    s.WeightSquares>s.Checks*s.Checks+1e-10))return false;
            }
            return true;
        }
    }

    // Only the trace of the current episode keeps a frozen prediction.
    internal sealed class BodyPrediction
    {
        internal int Cue,Trusted;
        internal readonly double[] Specific=new double[BodyOutcomes.Size],Other=new double[BodyOutcomes.Size];
    }

    public sealed class BodyOutcomes
    {
        internal const int Size=7;
        [XmlElement("Path")] public List<BodyPath> Paths=new List<BodyPath>();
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
            for(int i=0;i<Size;i++){
                prediction.Other[i]/=support;
                prediction.Specific[i]=(path.Easing[i]-path.Rising[i])/path.Evidence;
                var score=path.Scores[i];
                double own=Uncertainty(path.Evidence,path.WeightSquares,path.Second[i],prediction.Specific[i]);
                double rest=Uncertainty(support,squares,second[i],prediction.Other[i]);
                if(score!=null&&score.Useful&&Math.Abs(prediction.Specific[i])>2*Math.Sqrt(own)+1e-8&&
                    Math.Abs(prediction.Specific[i]-prediction.Other[i])>2*Math.Sqrt(own+rest)+1e-8)
                    prediction.Trusted|=1<<i;
            }
            return prediction;
        }
        static bool Measured(double[] values){
            if(values==null||values.Length!=Size)return false;
            foreach(double x in values)if(!(x>=0&&x<=1))return false;
            return true;
        }
        internal static void Record(AffectiveMemory memory,int cue,BodyPrediction trial,
            double[] before,double[] after,double rate){
            if(cue<0||cue>=SensoryCircuit.Channels||!(rate>0&&rate<=.35)||
                !Measured(before)||!Measured(after))return;
            if(memory.Body==null)memory.Body=new BodyOutcomes();
            var paths=memory.Body.Paths;
            var path=paths.Find(p=>p.Cue==cue);
            if(path==null){path=new BodyPath{Cue=cue};paths.Add(path);}
            for(int i=0;i<Size;i++){
                double value=(before[i]-after[i])*(before[i]+after[i]);
                if(trial!=null&&trial.Cue==cue&&path.Events>0){
                    // Outperform both a no-change prediction and the pooled
                    // forecast of all other cues on the SAME later outcome.
                    double specific=value-trial.Specific[i],other=value-trial.Other[i];
                    if(path.Scores[i]==null)path.Scores[i]=new PairedForecastScore();
                    path.Scores[i].Record((Math.Min(value*value,other*other)-specific*specific)/4);
                }
                path.Easing[i]+=rate*(Math.Max(0,value)-path.Easing[i]);
                path.Rising[i]+=rate*(Math.Max(0,-value)-path.Rising[i]);
                path.Second[i]+=rate*(value*value-path.Second[i]);
            }
            path.Evidence+=rate*(1-path.Evidence);
            path.WeightSquares=(1-rate)*(1-rate)*path.WeightSquares+rate*rate;
            path.Events=Math.Min(1000000000,path.Events+1);
        }
        internal bool Valid(int episodes){
            if(Paths==null||Paths.Count==0||Paths.Count>SensoryCircuit.Channels)return false;
            int seen=0;long sum=0;
            foreach(var p in Paths){
                if(p==null||!p.Valid()||(seen&(1<<p.Cue))!=0)return false;
                seen|=1<<p.Cue;sum+=p.Events;
            }
            return Math.Min(sum,1000000000L)<=episodes;
        }
    }
}
