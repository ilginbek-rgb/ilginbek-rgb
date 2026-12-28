using System;

namespace Tunek
{
    // Recent signed errors of one timing path. These statistics never
    // supply observations to the path on the other side of the window.
    public sealed class TimingRevision
    {
        const int Count=SensoryCircuit.Channels;
        public double[] Drift=new double[Count];
        public double Mass,Energy,Self,Stability;

        internal void Observe(double[] prior,int target,double rate){
            double step=Math.Min(.5,3*rate),keep=1-step;
            double power=0,unexpected=0;
            for(int i=0;i<Count;i++){
                double error=(i==target?1:0)-prior[i];
                double miss=error-Drift[i];
                power+=error*error;
                unexpected+=miss*miss;
                Drift[i]+=step*miss;
            }
            // A balanced, independent two-way outcome has squared error
            // at least 1/2 in expectation. Track predictability more slowly
            // than the direction of the recent error.
            Stability+=.5*rate*(1-2*unexpected-Stability);
            Mass+=step*(1-Mass);
            Energy+=step*(power-Energy);
            Self=keep*keep*Self+step*step*power;
        }

        internal void Quiet(double rate){
            // Silence ages the trace but supplies no destination error.
            double keep=1-Math.Min(.5,3*rate);
            for(int i=0;i<Count;i++)Drift[i]*=keep;
            Mass*=keep;Energy*=keep;Self*=keep*keep;
            Stability*=1-.5*rate;
        }

        internal double Confidence {
            get {
                if(Stability<=0)return 0;
                // Remove the diagonal from both sums. One unexpected
                // observation cannot corroborate itself. Only use alignment
                // in excess of the remaining disagreement between errors.
                double pairs=Mass*Energy-Self;
                if(pairs<=1e-14)return 0;
                double power=0;
                foreach(double x in Drift)power+=x*x;
                double aligned=power-Self;
                return Stability*Life.Unit(2*aligned/pairs-1);
            }
        }

        internal void Adjust(double[] forecast,double proximity){
            double gain=proximity*Confidence;
            if(gain<=0)return;
            // Reweight only destinations already supported in that latency
            // band. Neither the early/late split nor quiet mass can change.
            for(int offset=0;offset<2*Count;offset+=Count){
                double total=0,adjusted=0;
                for(int i=0;i<Count;i++){
                    double p=forecast[offset+i];
                    total+=p;adjusted+=p*(1+Drift[i]);
                }
                if(adjusted<=0)continue;
                for(int i=0;i<Count;i++){
                    double p=forecast[offset+i];
                    double candidate=total*(p*(1+Drift[i])/adjusted);
                    forecast[offset+i]+=gain*(candidate-p);
                }
            }
        }

        internal bool Valid(int trials,double support){
            // Each residual is a difference of probability distributions.
            // Its squared norm is at most 2, the squared change at most 8.
            if(trials<2||Drift==null||Drift.Length!=Count||
                !(Mass>=0&&Mass<=1&&Mass<=3*support+1e-10&&Mass<=.5*(trials-1)+1e-10&&
                Energy>=0&&Energy<=2*Mass+1e-10&&Self>=0&&Self<=.5*Energy+1e-10&&
                Self<=Mass*Energy+1e-10&&Energy*Energy<=2*(trials-1)*Self+1e-10&&
                Stability>=-15&&Stability<=1&&
                Stability<=.175*(trials-1)+1e-10))return false;
            double sum=0,power=0,absolute=0;
            foreach(double x in Drift){
                if(!(Math.Abs(x)<=1))return false;
                sum+=x;power+=x*x;absolute+=Math.Abs(x);
            }
            return Math.Abs(sum)<=1e-10&&absolute<=2*Mass+1e-10&&power<=Mass*Energy+1e-10&&
                (trials>2||Math.Abs(Self-Mass*Energy)<=1e-10&&Math.Abs(power-Self)<=1e-10);
        }
    }
}
