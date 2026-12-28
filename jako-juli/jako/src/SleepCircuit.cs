using System;
using System.Xml.Serialization;

namespace Tunek
{
    // A leaky integrate-and-fire cell. Currents are expressed in units of the
    // threshold voltage above rest. Solve exactly between spikes while the
    // presynaptic current is held fixed over one body sample (one second).
    public sealed class SleepNeuron
    {
        const double MembraneSeconds=.025,RefractorySeconds=.004;
        public double Voltage,Refractory,RateHz;
        public int Spikes;

        internal void Integrate(double current)
        {
            double elapsed=1-Refractory;
            Refractory=0;Spikes=0;
            double first=current>1?MembraneSeconds*Math.Log((current-Voltage)/(current-1)):double.PositiveInfinity;
            if(first<=elapsed){
                double after=elapsed-first;
                double period=RefractorySeconds+MembraneSeconds*Math.Log(current/(current-1));
                int more=(int)Math.Floor(after/period);
                Spikes=1+more;
                double since=after-more*period;
                Refractory=Math.Max(0,RefractorySeconds-since);
                elapsed=Math.Max(0,since-RefractorySeconds);
                Voltage=0;
            }
            Voltage=current+(Voltage-current)*Math.Exp(-elapsed/MembraneSeconds);
            RateHz+=(1-Math.Exp(-.5))*(Spikes-RateHz);
        }

        internal bool Valid(){
            return Voltage>=-10&&Voltage<=1&&Refractory>=0&&Refractory<=RefractorySeconds&&
                RateHz>=0&&RateHz<=251&&Spikes>=0&&Spikes<=251;
        }
    }

    public sealed class SleepCircuit
    {
        const double Cycle=2*Math.PI;
        public SleepNeuron SleepCell=new SleepNeuron(),WakeCell=new SleepNeuron();
        public double Pressure=.45,Phase;
        public double SleepToWake=.018,WakeToSleep=.018;
        public bool Started;
        [XmlIgnore] public bool SleepDominant {get{return SleepCell.RateHz>WakeCell.RateHz;}}

        internal void Tick(Bird b,bool away)
        {
            if(!Started){Phase=Cycle*((b.Hour+22.5)%24)/24;Started=true;}
            double light=away?0:b.Brightness-.5;
            // Endogenous oscillator with weak phase correction from available
            // room luminance. Missing imagery has zero photic input.
            Phase=(Phase+Cycle/86400*(1+.12*light*Math.Sin(Phase)))%Cycle;
            double night=Math.Cos(Phase);
            double thirst=b.Thirst,hunger=b.Hunger;
            double bodilyArousal=thirst*thirst*thirst*thirst+hunger*hunger*hunger*hunger+.5*b.Stress*b.Stress;
            double salience=away?0:b.Attention.Alert(b.Time);
            double wake=1.36-.33*night+.30*light+bodilyArousal+.75*salience+(b.Moving?.25:0);
            StepCells(.74+.97*Pressure+.45*night,wake);
        }

        internal void StepCells(double sleepCurrent,double wakeCurrent)
        {
            double priorWake=WakeCell.RateHz,priorSleep=SleepCell.RateHz;
            SleepCell.Integrate(sleepCurrent-WakeToSleep*priorWake);
            WakeCell.Integrate(wakeCurrent-SleepToWake*priorSleep);
            // Wake firing accumulates a slow homeostatic load. Sleep firing
            // dissipates it; quiet posture itself changes neither current.
            Pressure+=WakeCell.RateHz/30*(1-Pressure)/(16*3600)-SleepCell.RateHz/30*Pressure/(5*3600);
        }

        internal bool Valid(){
            return Pressure>=0&&Pressure<=1&&Phase>=0&&Phase<Cycle&&SleepCell!=null&&SleepCell.Valid()&&
                WakeCell!=null&&WakeCell.Valid()&&SleepToWake>=0&&SleepToWake<=.03&&WakeToSleep>=0&&WakeToSleep<=.03;
        }
    }
}
