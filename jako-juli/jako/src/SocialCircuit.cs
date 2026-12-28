using System;
using System.Linq;

namespace Tunek
{
    // Recurrent sensory population with two independently learned action-outcome readouts.
    // The short-lived activity and eligibility belong to the observed encounter, not the save.
    public sealed class SocialCircuit
    {
        internal const int Cells=20,Inputs=18,Approach=0,Call=1;
        public bool Initialized;
        public double[] Sensory=new double[Cells*Inputs],Recurrent=new double[Cells*Cells],Outcomes=new double[2*Cells];
        public int[] Experience=new int[2];
        public int Observations;
        public double Valence,Arousal,Updated;
        static double Bound(double value,double limit){return Math.Max(-limit,Math.Min(limit,value));}
        static double Draw(ref uint seed){seed=unchecked(seed*1664525u+1013904223u);return seed/4294967296.0;}
        void Initialize(string identity){
            uint seed=2166136261;
            foreach(char c in identity)seed=unchecked((seed^c)*16777619u);
            for(int i=0;i<Sensory.Length;i++)Sensory[i]=(Draw(ref seed)-.5)*.95;
            for(int i=0;i<Recurrent.Length;i++)if(Draw(ref seed)<.26)Recurrent[i]=(Draw(ref seed)-.5)*.38;
            Initialized=true;
        }
        internal double Mood(double now){return Valence*Math.Exp(-Math.Max(0,now-Updated)/150);}
        internal double Alertness(double now){return Arousal*Math.Exp(-Math.Max(0,now-Updated)/55);}
        internal double[] Observe(Bird bird,PeerTrack peer,double familiarity,double voice,double[] previous,double modulation=0)
        {
            if(!Initialized)Initialize(bird.Id);
            var colors=peer.Sight.Colors;
            double light=colors==null?0:colors[2]+colors[3],chroma=colors==null?0:1-colors.Take(4).Sum();
            var input=new[]{1.0,peer.Movement[0],peer.Movement[1],peer.Movement[2],peer.Movement[3],peer.Movement[4],peer.Movement[5],peer.Motion,
                light,chroma,familiarity,voice,bird.Social,bird.Stress,bird.Fatigue,Math.Max(bird.Hunger,bird.Thirst),Mood(bird.Time),Alertness(bird.Time)};
            var active=new double[Cells];
            for(int j=0;j<Cells;j++){
                int si=j*Inputs,ri=j*Cells;double sum=0;
                for(int k=0;k<Inputs;k++)sum+=Sensory[si+k]*input[k];
                if(previous!=null)for(int k=0;k<Cells;k++)sum+=Recurrent[ri+k]*previous[k];
                active[j]=Math.Tanh((1+modulation)*sum);
            }
            // A redisplayed pose can still contribute to ongoing activity.
            // It supplies no independent sample for synaptic plasticity.
            if(!peer.SampleAt.HasValue)return active;
            // Oja-style local plasticity. Normalization and sparse recurrent connections keep activity bounded.
            Observations=Math.Min(1000000,Observations+1);
            double rate=.0018*bird.Traits.LearningRate/Math.Sqrt(1+Observations/256.0);
            for(int j=0;j<Cells;j++){
                double firing=active[j];int si=j*Inputs,ri=j*Cells;
                for(int k=0;k<Inputs;k++)Sensory[si+k]=Bound(Sensory[si+k]+rate*firing*(input[k]-firing*Sensory[si+k]),.85);
                if(previous!=null)for(int k=0;k<Cells;k++)if(Recurrent[ri+k]!=0)
                    Recurrent[ri+k]=Bound(Recurrent[ri+k]+.30*rate*firing*(previous[k]-firing*Recurrent[ri+k]),.20);
            }
            return active;
        }
        internal double Predict(int action,double[] activity,PlumageMemory peer,double recognition){
            if(activity==null)return 0;
            double sum=peer==null?0:peer.ActionSynapses[action]*recognition;
            for(int j=0;j<Cells;j++)sum+=Outcomes[action*Cells+j]*activity[j];
            return Math.Tanh(sum);
        }
        internal void Learn(Bird bird,int action,double[] trace,PlumageMemory peer,double recognition,double predicted,double outcome){
            if(trace==null)return;
            double error=Bound(outcome,1)-predicted,norm=.25+trace.Sum(x=>x*x)+recognition*recognition;
            double correction=.36*bird.Traits.LearningRate*error/norm;
            if(peer!=null)peer.ActionSynapses[action]=Bound(peer.ActionSynapses[action]+correction*recognition,1.5);
            for(int j=0;j<Cells;j++){
                int i=action*Cells+j;
                Outcomes[i]=Bound(Outcomes[i]+correction*trace[j],1.5);
            }
            Experience[action]=Math.Min(1000000,Experience[action]+1);
            Valence=Bound(.78*Mood(bird.Time)+.22*error,1);
            Arousal=Life.Unit(.68*Alertness(bird.Time)+.32*Math.Abs(error));
            Updated=bird.Time;
        }
        internal bool Valid(){
            return Sensory!=null&&Sensory.Length==Cells*Inputs&&Sensory.All(x=>Math.Abs(x)<=.85)
                &&Recurrent!=null&&Recurrent.Length==Cells*Cells&&Recurrent.All(x=>Math.Abs(x)<=.20)
                &&Outcomes!=null&&Outcomes.Length==2*Cells&&Outcomes.All(x=>Math.Abs(x)<=1.5)
                &&Experience!=null&&Experience.Length==2&&Experience.All(x=>x>=0&&x<=1000000)
                &&Observations>=0&&Observations<=1000000&&Math.Abs(Valence)<=1&&Arousal>=0&&Arousal<=1&&Updated>=0&&Updated<=1e12;
        }
    }
}
