using System;

namespace Tunek
{
    // One instance per context. Choose a fraction of the extra prediction
    // using earlier squared errors, with a unit penalty around one half.
    // Only the two accumulated products survive a completed observation.
    internal struct ForecastCalibration
    {
        double cross,square;
        internal double Share {
            get{return Math.Max(0,Math.Min(1,(.5+cross)/(1+square)));}
        }
        internal double Predict(double basic,double extra){
            return basic+Share*(extra-basic);
        }
        internal bool Learn(double basic,double extra,double actual,double unit){
            if(!(unit>0)||!SensoryTrace.Finite(unit))throw new ArgumentOutOfRangeException("unit");
            double difference=(extra-basic)/unit;
            if(Math.Abs(difference)<=1e-12)return false;
            double x=cross+difference*((actual-basic)/unit);
            double z=square+difference*difference;
            if(!SensoryTrace.Finite(x)||!SensoryTrace.Finite(z))return false;
            cross=x;square=z;
            return true;
        }
    }
}
