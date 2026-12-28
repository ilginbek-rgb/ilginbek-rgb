using System;
using System.Linq;

namespace Tunek
{
    // Independent excitatory and inhibitory terminals on leaky motor neurons.
    // Superposition of Poisson trains lets us draw just the next arriving spike.
    // Only its receiving membrane is advanced. At threshold the axon fires and
    // lateral inhibition closes this motor recruitment window.
    public sealed class MotorPool
    {
        const double Rest=.52, Tau=.032, PulseSize=.19, BackgroundHz=13, InputHz=240;
        public double[] Voltage,Adaptation;
        public double LastTime=-1;
        double[] excitation,inhibition,arrivals,nextExc,nextInh,excHz,shunt;
        uint[] excSeed,inhSeed;
        bool[] available;
        internal int Fired {get;private set;}
        public MotorPool():this(10){}
        internal MotorPool(int cells){
            Voltage=Enumerable.Repeat(Rest,cells).ToArray();Adaptation=new double[cells];Fired=-1;
        }
        internal void Open(double now){
            int n=Voltage.Length;
            if(excitation==null||excitation.Length!=n){
                excitation=new double[n];inhibition=new double[n];arrivals=new double[n];
                nextExc=new double[n];nextInh=new double[n];excHz=new double[n];shunt=new double[n];
                excSeed=new uint[n];inhSeed=new uint[n];available=new bool[n];
            }
            double gap=Math.Max(0,now-LastTime);
            double retain=Math.Exp(-gap/Tau),recover=Math.Exp(-gap/12);
            for(int i=0;i<n;i++){
                Voltage[i]=Rest+(Voltage[i]-Rest)*retain;
                Adaptation[i]*=recover;
                arrivals[i]=excitation[i]=inhibition[i]=0;available[i]=false;
            }
            LastTime=now;Fired=-1;
        }
        internal void Enable(int cell){available[cell]=true;}
        internal static MotorPool Alternatives(Bird bird,int count){
            var pool=new MotorPool(count);pool.Open(bird.Time);
            for(int i=0;i<count;i++)pool.Enable(i);
            return pool;
        }
        internal void Project(int cell,double activity,double synapse=1){
            double current=activity*synapse;
            if(current>0)excitation[cell]+=current;
            if(current<0)inhibition[cell]-=current;
        }
        // Between arrivals the membrane relaxes towards Rest. Inhibitory
        // conductance shunts excitation, even when both trains have equal rates.
        internal bool Receive(int cell,double at,bool excitatory){
            double v=Rest+(Voltage[cell]-Rest)*Math.Exp(-(at-arrivals[cell])/Tau);
            arrivals[cell]=at;
            Voltage[cell]=excitatory?v+PulseSize:v*shunt[cell];
            return Voltage[cell]>=1+Adaptation[cell];
        }
        static double Interval(ref uint seed,double hz){
            seed=unchecked(seed*1664525u+1013904223u);
            return -Math.Log((seed+.5)/4294967296.0)/hz;
        }
        static uint Stream(Bird bird){
            Life.Roll(bird);
            uint x=(uint)bird.Seed;
            x=unchecked((x^(x>>16))*0x85ebca6bu);
            x=unchecked((x^(x>>13))*0xc2b2ae35u);
            return x^(x>>16);
        }
        void InhibitUntil(int cell,double time){
            while(nextInh[cell]<time){
                Receive(cell,nextInh[cell],false);
                nextInh[cell]+=Interval(ref inhSeed[cell],InputHz);
            }
        }
        internal int Recruit(Bird bird){
            for(int i=0;i<Voltage.Length;i++){
                nextExc[i]=nextInh[i]=double.PositiveInfinity;
                if(!available[i])continue;
                // Private spike trains preserve the noise at unaffected cells
                // in matched interventions on one synapse.
                excSeed[i]=Stream(bird);inhSeed[i]=Stream(bird);
                excHz[i]=BackgroundHz+InputHz*excitation[i];
                nextExc[i]=Interval(ref excSeed[i],excHz[i]);
                shunt[i]=Math.Exp(-inhibition[i]);
                if(inhibition[i]>0)nextInh[i]=Interval(ref inhSeed[i],InputHz);
            }
            while(true){
                int cell=-1;double time=1; // One body sample. Silence is a valid result.
                for(int i=0;i<nextExc.Length;i++)if(nextExc[i]<time){time=nextExc[i];cell=i;}
                if(cell<0){
                    for(int i=0;i<Voltage.Length;i++){
                        InhibitUntil(i,time);
                        Voltage[i]=Rest+(Voltage[i]-Rest)*Math.Exp(-(time-arrivals[i])/Tau);
                    }
                    return -1;
                }
                InhibitUntil(cell,time);
                if(!Receive(cell,time,true)){
                    nextExc[cell]+=Interval(ref excSeed[cell],excHz[cell]);
                    continue;
                }
                for(int i=0;i<Voltage.Length;i++){
                    InhibitUntil(i,time);
                    Voltage[i]=.6*(Rest+(Voltage[i]-Rest)*Math.Exp(-(time-arrivals[i])/Tau));
                }
                Voltage[cell]=0;Adaptation[cell]+=.15*(1-Adaptation[cell]);Fired=cell;
                return cell;
            }
        }
        internal bool Valid(int cells){
            return Voltage!=null&&Voltage.Length==cells&&Voltage.All(v=>v>=0&&v<=2)&&
                Adaptation!=null&&Adaptation.Length==cells&&Adaptation.All(v=>v>=0&&v<=1)&&LastTime>=-1&&LastTime<=1e12;
        }
    }

    public sealed class WakingCircuit
    {
        internal const int Drives=8,Actions=10;
        public MotorPool Motors=new MotorPool();
        public double[] Afferents=new double[Actions*Drives];
        public double OrientingTrace;
        public double FamiliarGrip=-1;
        internal void SenseExploration(Bird bird){
            if(bird.Action==Act.Uyuyor)return;
            // Efferent action labels carry no sensory reward. A newly reached
            // foothold changes proprioception until the slow receptor adapts.
            double displacement=0;
            if(!bird.Moving&&bird.Room.CanReachHome){
                double grip=bird.Mind.Travel.From(bird.Station);
                if(FamiliarGrip<0)FamiliarGrip=grip;
                displacement=Math.Abs(grip-FamiliarGrip);
                FamiliarGrip+=(grip-FamiliarGrip)*(1-Math.Exp(-1.0/24));
            }else if(!bird.Room.CanReachHome)FamiliarGrip=-1;
            double input=Life.Unit(displacement+bird.Attention.Salience(bird.ObservationTime));
            double need=bird.ExploreNeed;
            bird.ExploreNeed=Life.Unit(need+(1-need)/1800-need*input/35);
        }
        internal static bool Sustained(Act action){
            return action==Act.Bakiniyor||action==Act.Dinleniyor||action==Act.Oynuyor||
                action==Act.Izliyor||action==Act.Yiyor||action==Act.Iciyor;
        }
        internal bool Reorient(Bird bird){
            // A slow synaptic trace opens another motor recruitment window.
            // Changes since the last discharge arrive during the ongoing act.
            var before=bird.Mind.Before;
            double change=Math.Abs(bird.Hunger-before[0])+Math.Abs(bird.Thirst-before[1])+
                Math.Abs(bird.Fatigue-before[2])+Math.Abs(bird.ExploreNeed-before[6]);
            double wake=bird.Mind.Sleep.WakeCell.RateHz/30;
            OrientingTrace=OrientingTrace*Math.Exp(-1.0/16)+
                (wake+change+bird.Attention.Alert(bird.Time))*Life.Roll(bird)*.16;
            if(OrientingTrace<1)return false;
            OrientingTrace=0;return true;
        }
        public WakingCircuit(){
            // Innate sensor-to-effector anatomy. The same synapse strength
            // is used throughout. Learning adds synapses to these projections.
            Wire(Intent.Eat,0);Wire(Intent.Drink,1);Wire(Intent.Rest,2);
            Wire(Intent.Meet,4);Wire(Intent.Call,4);Wire(Intent.Preen,5);
            Wire(Intent.Look,6);Wire(Intent.Play,6);Wire(Intent.Imitate,7);
        }
        void Wire(Intent motor,int receptor){Afferents[(int)motor*Drives+receptor]=1;}
        internal void BodyInput(Brain brain,int cell,double[] receptors,double[] forecast){
            double retention=Math.Exp(-brain.BoutSeconds[cell]/20);
            for(int k=0;k<Drives;k++){
                int link=cell*Drives+k;
                double activity=receptors[k]*receptors[k];
                Motors.Project(cell,activity,Afferents[link]);
                // A phasic signal from the learned circuit has its own sign.
                // Inhibition must reach the membrane even on a quiet tonic input.
                Motors.Project(cell,forecast[k]*(1-receptors[k]),Afferents[link]);
                if(brain.Experience[cell]>0){
                    // A long action postpones the feedback that reinforced
                    // this synapse. Use its observed latency and consequence.
                    Motors.Project(cell,activity,Math.Tanh(6*brain.Effects[link])*retention);
                    Motors.Project(cell,(activity+brain.Recurrent[k]*brain.Recurrent[k])*.5,
                        brain.ContextWeights[link]);
                }
            }
        }
        internal bool Valid(){
            return (FamiliarGrip==-1||(FamiliarGrip>=0&&FamiliarGrip<=1))&&OrientingTrace>=0&&OrientingTrace<1&&Motors!=null&&Motors.Valid(Actions)&&Afferents!=null&&Afferents.Length==Actions*Drives&&
                Afferents.All(v=>Math.Abs(v)<=2);
        }
    }
}
