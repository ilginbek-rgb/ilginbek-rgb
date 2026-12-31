using System;

namespace Tunek
{
    // At the same flexion landmark, does pressure add information to speed
    // AND speed to pressure? Keep the three fits on the same examples.
    // Early = elapsed closing time / horizon, Middle = trailing load share,
    // Fraction = remaining time / horizon. No motor phase or target is read.
    public sealed class GripCoordination
    {
        const double Horizon=1.5;
        const int Warm=8;
        public ArcMoments Moments;
        public PairedForecastScore Gain=new PairedForecastScore();
        internal struct Trial
        {
            internal double Joint,SpeedOnly,PressureOnly;
            internal bool Trusted;
        }
        bool Independent(){
            double a=Moments.EarlyVariance,b=Moments.MiddleVariance,c=Moments.Between;
            // Exclude constant and nearly redundant channels. The shared
            // estimator also rejects points outside the learned ellipse.
            return a>1e-6&&b>1e-5&&a*b-c*c>.04*a*b;
        }
        internal Trial Predict(double closing,double pressure){
            if(Moments.Mass<Warm||!Independent())return default(Trial);
            double x=closing/Horizon, y=pressure;
            double together=Moments.EstimateFraction(x,y);
            if(!(together>0&&together+x<=1))return default(Trial);
            return new Trial{
                Joint=together*Horizon,Trusted=Gain.Useful,
                SpeedOnly=Horizon*(Moments.Fraction+(x-Moments.Early)*Moments.EarlyEffect/Moments.EarlyVariance),
                PressureOnly=Horizon*(Moments.Fraction+(y-Moments.Middle)*Moments.MiddleEffect/Moments.MiddleVariance)
            };
        }
        internal void Learn(GripInterval.Trial trial,double closing,double observed){
            var pair=trial.Pair;
            if(pair.Joint>0&&trial.Single>0){
                // Score the forecast made before completion. It must beat
                // even the better one-channel error on this particular grip.
                double loss=Math.Abs(trial.Single-observed);
                loss=Math.Min(loss,Math.Abs(pair.SpeedOnly-observed));
                loss=Math.Min(loss,Math.Abs(pair.PressureOnly-observed));
                loss=Math.Min(loss,Math.Abs(Moments.Fraction*Horizon-observed));
                Gain.Record((loss-Math.Abs(pair.Joint-observed))/Horizon);
            }else if(Gain.Checks>0){
                Gain.Record(null);
                if(Gain.Checks<1e-10)Gain=new PairedForecastScore();
            }
            Moments.Learn(closing/Horizon,trial.Share.Value,observed/Horizon,1);
            if(!Independent()&&Gain.Checks>0)Gain=new PairedForecastScore();
        }
        internal bool Valid(long count){
            double a=Moments.Early,b=Moments.Middle,c=Moments.Fraction;
            double spread=Moments.EarlyVariance+Moments.FractionVariance+2*Moments.EarlyEffect;
            return Moments.Valid()&&Moments.Mass<=count&&Moments.Mass==Math.Floor(Moments.Mass)&&
                a>0&&b>0&&b<1&&a+c<=1+1e-10&&spread>=-1e-10&&spread<=(a+c)*(1-a-c)+1e-10&&
                Moments.EarlyEffect>=-a*c-1e-10&&Moments.Between>=-a*b-1e-10&&
                Moments.MiddleEffect>=-b*c-1e-10&&Moments.Between+Moments.MiddleEffect<=
                    Math.Min((1-b)*(a+c),b*(1-a-c))+1e-10&&
                Gain!=null&&Gain.ValidScore(Moments.Mass<24?Math.Max(0,Moments.Mass-Warm):20)&&
                (Gain.Checks==0||Moments.Mass>Warm&&Independent())&&
                Gain.GapSecond<=Gain.Checks+1e-10&&Gain.WeightSquares<=Gain.Checks*Gain.Checks+1e-10;
        }
    }
}
