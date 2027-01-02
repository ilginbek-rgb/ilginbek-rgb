using System;

namespace Tunek
{
    // Detached sensitivity analysis for a skin relay. The default value
    // leaves the original unit threshold intact. One millisecond per step.
    internal struct RelayThreshold
    {
        readonly double gain,offset;
        internal RelayThreshold(double gain,bool steadyControl){
            if(!(gain>=0&&gain<1))throw new ArgumentOutOfRangeException("gain");
            this.gain=steadyControl?0:gain;
            // Under constant subthreshold drive, voltage V and its mean A
            // approach I. I = 1 + gain * I gives the asymptotic boundary.
            offset=steadyControl?gain/(1-gain):0;
        }
        internal bool Original {get{return gain==0&&offset==0;}}

        const double h=PlantarAfferents.Step/PlantarAfferents.MembraneSeconds;
        static readonly double r=Math.Exp(-h),carry=h*r,feed=1-r-carry;
        internal bool Step(ref PlantarAfferents.Cell cell,double input,ref double mean){
            if(gain==0)return cell.StepCurrent(input,1+offset);
            // Integrate the voltage and its running mean with equal time
            // constants over the held drive. Reset voltage only at the end
            // of a firing tick. During refractory ticks voltage stays zero.
            mean=r*mean+(cell.Remaining>0?0:carry*cell.Voltage+feed*input);
            return cell.StepCurrent(input,1+gain*mean);
        }
    }
}
