using System;

namespace Tunek
{
    // Perched muscle tone has its own integration clock and never draws from
    // the stream used for deliberation. No list of poses or timed destinations.
    internal sealed class PerchControl
    {
        sealed class Axis
        {
            double membrane,adaptation,position,velocity;
            internal void Reset(){membrane=adaptation=position=velocity=0;}
            internal double Position {get{return position;}}
            internal void Step(double noise,double gain,double fixation){
                membrane+=.01*(-1.65*membrane-.7*adaptation)+.27*noise;
                adaptation+=.01*(membrane-adaptation)/1.7;
                // A dead band prevents small opposing inputs from continuously
                // displacing a stable joint. Proprioceptive error limits drift.
                double input=gain*(membrane-adaptation*.3)-.42*position;
                double threshold=.46+.24*fixation;
                double recruitment=Math.Sign(input)*Math.Max(0,Math.Abs(input)-threshold);
                velocity+=.01*(11*recruitment-7*velocity);
                position+=.01*velocity;
            }
        }
        readonly Axis yaw=new Axis(),nod=new Axis(),load=new Axis();
        readonly RestingBalance rest=new RestingBalance();
        uint rng;
        double breath,last=Double.NaN,remainder;
        string id;
        double Fluctuation(){
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            return (rng>>8)/8388608.0-1;
        }
        internal void Apply(Bird b,BirdMotion m,double now,double fixation,double arousal,double tone){
            if(id!=b.Id||Double.IsNaN(last)||now<last||now-last>1){
                id=b.Id;rng=2166136261;
                foreach(char c in id)rng=unchecked((rng^c)*16777619u);
                rng^=unchecked((uint)(now*100));if(rng==0)rng=1;
                last=now;remainder=0;breath=0;yaw.Reset();nod.Reset();load.Reset();rest.Clear();
            }
            double dt=now-last;last=now;
            if(b.Moving||b.Action==Act.Taranıyor||b.Action==Act.Yiyor||b.Action==Act.Iciyor){
                rest.Clear();return;
            }
            if(rest.Apply(b,m,now,dt,arousal))return;
            double readiness=Life.Unit(.24+.39*b.ExploreNeed+.19*b.Stress+.45*arousal-.21*b.Fatigue);
            double gain=(.55+.8*readiness)*(1-.68*fixation);
            remainder+=dt;
            while(remainder>=.01-1e-10){
                remainder-=.01;
                yaw.Step(Fluctuation(),gain,fixation);nod.Step(Fluctuation(),gain,fixation);
                load.Step(Fluctuation(),.61+.18*readiness,0);
                breath+=.01*(1.88+.85*readiness+.28*arousal-.16*tone+.12*Math.Tanh(load.Position));
                if(breath>Math.PI*2)breath-=Math.PI*2;
            }
            double inhale=Math.Sin(breath),weight=Math.Tanh(load.Position);
            double support=.5+.14*weight;
            m.Feet[0].Load=support;m.Feet[1].Load=1-support;
            m.Lean+=2.1*weight;m.Pitch+=1.65*weight+.58*inhale;
            m.HeadTurn+=22*Math.Tanh(yaw.Position);
            m.HeadTilt+=12*Math.Tanh(nod.Position);
            m.HeadReach+=.016*Math.Tanh(nod.Position)-.008*weight;
            m.Tail-=2.8*weight+.6*inhale;
            m.FeatherLift+=.0028*(1+inhale)+.004*(1+tone)*arousal;
        }
    }
}
