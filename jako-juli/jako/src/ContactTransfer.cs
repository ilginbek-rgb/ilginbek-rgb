using System;

namespace Tunek
{
    // Alternative forecast for a single site, independent of speed. All
    // comparisons use the same outcome, before either predictor learns it.
    public sealed class ContactTransfer
    {
        public double Mass,Mean,Speed,LastSpeed,Spread;
        public double Evidence,Squares,RegionalLoss,SharedLoss,GapSecond;

        internal double Influence {
            get {
                if(Spread<=0||RegionalLoss<=0)return 0;
                double gain=OutcomeCalibration.PairedAdvantage(Evidence,Squares,RegionalLoss-SharedLoss,GapSecond);
                if(gain<=0)return 0;
                // PairedAdvantage needs more than two effective comparisons.
                // Fade in continuously above that boundary. Twice the speed
                // standard deviation is at most one on the unit interval.
                double confidence=1-2*Squares/(Evidence*Evidence);
                return Life.Unit(2*Math.Sqrt(Spread)*confidence*gain/(RegionalLoss+SharedLoss));
            }
        }
        internal void Observe(double speed,double value,double regional,double rate){
            if(Mass>0){
                double a=(regional-value)*(regional-value);
                double b=(Mean-value)*(Mean-value);
                // Another outcome at the same speed updates the common mean
                // but cannot validate transfer. One switch between two long
                // runs contributes just one comparison.
                double weight=rate*Math.Abs(speed-LastSpeed);
                Evidence+=weight*(1-Evidence);
                Squares=(1-weight)*(1-weight)*Squares+weight*weight;
                RegionalLoss+=weight*(a-RegionalLoss);
                SharedLoss+=weight*(b-SharedLoss);
                GapSecond+=weight*((a-b)*(a-b)-GapSecond);
            }
            // Weighted central moment. Equal speeds give exactly zero spread
            // regardless of the number of observations.
            Mass+=rate*(1-Mass);
            double fraction=rate/Mass,delta=speed-Speed;
            Spread=(1-fraction)*(Spread+fraction*delta*delta);
            Speed+=fraction*delta;LastSpeed=speed;
            Mean+=fraction*(value-Mean);
        }
        internal bool Valid(int episodes){
            return episodes>0&&Mass>0&&Mass<=1&&Math.Abs(Mean)<=1&&Speed>=0&&Speed<=1&&
                LastSpeed>=0&&LastSpeed<=1&&Spread>=0&&Spread<=Speed*(1-Speed)+1e-10&&
                Evidence>=0&&Evidence<=1&&Evidence<=Mass+1e-10&&Squares>=0&&Squares<=Evidence*Evidence+1e-10&&
                RegionalLoss>=0&&RegionalLoss<=4*Evidence+1e-10&&SharedLoss>=0&&SharedLoss<=4*Evidence+1e-10&&
                GapSecond>=0&&GapSecond<=16*Evidence+1e-10&&
                (RegionalLoss-SharedLoss)*(RegionalLoss-SharedLoss)<=Evidence*GapSecond+1e-10&&
                (Evidence>0||Squares==0&&RegionalLoss==0&&SharedLoss==0&&GapSecond==0)&&
                (episodes>1||Evidence==0&&Spread==0&&Speed==LastSpeed);
        }
    }

    // Frozen once per read, even when both endpoint and middle populations
    // contribute. A site with no local support cannot acquire an estimate here.
    internal struct SpeedForecast
    {
        readonly double influence,mean;
        internal SpeedForecast(ContactTransfer history){
            influence=history==null?0:history.Influence;
            mean=history==null?0:history.Mean;
        }
        internal double Adjust(double forecast,double support){
            return forecast+support*influence*(mean-forecast);
        }
    }
}
