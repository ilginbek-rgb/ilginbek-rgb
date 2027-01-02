using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        internal struct RetentionForecast {
            internal double Recent,Prediction,LevelShare,LongShare,RecentShare;
            internal bool Comparable;
            internal double LevelError,LongError,PredictionError;
        }

        // Separate state per channel. Only the channel that made all
        // three forecasts can receive new comparative evidence.
        readonly RetentionFit[] retention=new RetentionFit[SensoryCircuit.Channels];
        struct RetentionFit {
            CourseChanges recent;
            double level,slow,fast;
            double mass,squares,levelLoss,longLoss,predictionLoss;

            internal RetentionForecast? Predict(double initial,double first,TrendForecast prior){
                double baseline,delta,power,cross;
                if(!recent.Residuals(initial,first,out baseline,out delta,out power,out cross))return null;
                double estimate=BoundChange(baseline+delta*(cross/power));
                double a=level,b=slow,c=fast;
                if(a+b+c==0)a=b=c=1.0/3;
                var r=new RetentionForecast{Recent=estimate,LevelShare=a,LongShare=b,RecentShare=c,
                    Prediction=BoundChange(a*prior.Level+b*prior.Combined+c*estimate)};
                if(Ready(mass,squares)){
                    r.Comparable=true;
                    r.LevelError=Math.Sqrt(levelLoss/mass);
                    r.LongError=Math.Sqrt(longLoss/mass);
                    r.PredictionError=Math.Sqrt(predictionLoss/mass);
                }
                return r;
            }

            // Bound each pairwise comparison. A large miss can still
            // influence the regressions, but has a limited vote here.
            static double Advantage(double a,double b){
                return a+b<=1e-28?0:(b-a)/(a+b);
            }
            static double Loss(double value,double prediction){
                double d=value-prediction;
                return d*d;
            }
            // Every complete encounter moves the shares a little toward
            // equal weights. An absent channel receives no evidence.
            void Retain(double a,double b,double c){
                double total=a+b+c;
                if(total==0)return;
                double prior=(1-Keep)/3,k=Keep/total;
                level=a*k+prior;slow=b*k+prior;fast=c*k+prior;
            }
            internal void Add(TrendForecast? before,double initial,double first,double last,double w){
                // Other channels age the history but cannot supply a
                // new observation or take credit for this forecast.
                recent.Add(initial,first,last,w,w>0 ? .80 : Keep);
                mass*=Keep;squares*=Keep*Keep;
                levelLoss*=Keep;longLoss*=Keep;predictionLoss*=Keep;
                if(!before.HasValue||!before.Value.Retention.HasValue){
                    Retain(level,slow,fast);
                    return;
                }
                var p=before.Value;var r=p.Retention.Value;
                double x=Loss(last,p.Level),y=Loss(last,p.Combined),z=Loss(last,r.Recent);
                mass+=w;squares+=w*w;
                levelLoss+=w*x;longLoss+=w*y;predictionLoss+=w*Loss(last,r.Prediction);
                double xy=Advantage(x,y),xz=Advantage(x,z),yz=Advantage(y,z);
                double a=r.LevelShare*Math.Exp(w*(xy+xz));
                double b=r.LongShare*Math.Exp(w*(yz-xy));
                double c=r.RecentShare*Math.Exp(w*(-xz-yz));
                Retain(a,b,c);
            }
        }
    }
}
