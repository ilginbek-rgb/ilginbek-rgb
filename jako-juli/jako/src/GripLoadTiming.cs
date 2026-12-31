using System;
using System.Xml.Serialization;

namespace Tunek
{
    // At a fixed flexion of the leading foot, does pressure already
    // transferred to the trailing foot predict the remaining delay?
    // Keep moments of complete examples only. No raw pad samples persist.
    public sealed class GripLoadTiming
    {
        [XmlAttribute] public long Pairs;
        [XmlAttribute] public double Share,Delay,ShareVariance,DelayVariance,Covariance;
        public PairedForecastScore Gain=new PairedForecastScore();
        const int Warm=8;
        internal double Forecast(double x){
            double dx=x-Share;
            if(Pairs<Warm||ShareVariance<1e-5||dx*dx>6.25*ShareVariance)return 0;
            double predicted=Delay+Covariance*dx/ShareVariance;
            return predicted>0&&predicted<=1.5?predicted:0;
        }
        internal void Learn(GripInterval.Trial trial,double observed){
            if(!trial.Share.HasValue)return;
            double x=trial.Share.Value;
            int sign=Math.Sign(Covariance);
            // Both the chosen time-only reference and the alternative were
            // available before either closure or its confirmation. Missing
            // pressure is not an example of a lightly loaded foot.
            if(trial.ByPressure>0&&trial.Reference>0){
                double baseline=Math.Abs(observed-trial.Reference);
                double error=Math.Abs(observed-trial.ByPressure);
                Gain.Record((baseline-error)/1.5);
            }else if(Gain.Checks>0){
                Gain.Record(null);
                if(Gain.Checks<1e-10)Gain=new PairedForecastScore();
            }
            double rate=1.0/(1+Math.Min(23,Pairs)),keep=1-rate;
            double dx=x-Share,dy=observed-Delay;
            ShareVariance=keep*(ShareVariance+rate*dx*dx);
            DelayVariance=keep*(DelayVariance+rate*dy*dy);
            Covariance=keep*(Covariance+rate*dx*dy);
            Share+=rate*dx;Delay+=rate*dy;
            if(Pairs<long.MaxValue)Pairs++;
            if(sign!=Math.Sign(Covariance))Gain=new PairedForecastScore();
        }
        internal bool Valid(long landings){
            return Pairs>0&&Pairs<=landings&&Share>0&&Share<1&&Delay>0&&Delay<=1.5&&
                ShareVariance>=0&&ShareVariance<=Share*(1-Share)+1e-10&&
                DelayVariance>=0&&DelayVariance<=Delay*(1.5-Delay)+1e-10&&
                Covariance*Covariance<=ShareVariance*DelayVariance+1e-12&&
                Covariance>=-Math.Min(Share*Delay,(1-Share)*(1.5-Delay))-1e-10&&
                Covariance<=Math.Min(Share*(1.5-Delay),(1-Share)*Delay)+1e-10&&
                Gain!=null&&Gain.ValidScore(Math.Min(20,Math.Max(0,Pairs-Warm)))&&
                (Pairs>Warm||Gain.Checks==0)&&Gain.GapSecond<=Gain.Checks+1e-10&&
                Gain.WeightSquares<=Gain.Checks*Gain.Checks+1e-10;
        }
    }
}
