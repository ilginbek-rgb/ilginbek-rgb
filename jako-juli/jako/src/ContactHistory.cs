using System;

namespace Tunek
{
    // Two time scales per speed band. Only modulate learning after an
    // encounter. Neither trace supplies a target or writes a prediction.
    public sealed class ContactHistory
    {
        public double[] Mean=new double[3],Mass=new double[3],Spread=new double[3],Concentration=new double[3];
        public double[] RecentMean=new double[3],RecentMass=new double[3];
        public double[] SlowLoss=new double[3],RecentLoss=new double[3];

        double Regulate(int band,double step,double gain){
            // Only dispersed, well sampled outcomes warrant discounting a
            // new correction. Constant nonzero outcomes have zero spread.
            double evidence=Mass[band]-Concentration[band];
            if(evidence<=0||RecentMass[band]<=0||Spread[band]<=0)return gain;
            double ratio=Spread[band]/(Spread[band]+Mean[band]*Mean[band]);
            double uncertainty=evidence*RecentMass[band]*ratio*ratio;

            // Compare paired misses on the same scale in either direction.
            // A tie retains the slow rate. If the recent forecast is worse,
            // discount it further. If better, approach the recovery limit.
            double total=SlowLoss[band]+RecentLoss[band];
            double skill=total>0?(SlowLoss[band]-RecentLoss[band])/total:0;
            double neutral=.25*step,limit=Math.Min(.5,3*step);
            double calibrated=neutral+skill*(skill>0?limit-neutral:neutral);
            return gain+uncertainty*(calibrated-gain);
        }

        internal double Learn(int band,double active,double value,double residual,double step,double gain){
            double exposure=step*active;
            if(.25*exposure<=0)return gain;
            // Freeze the comparison before scoring this encounter. Both
            // predictors must have seen a previous outcome, also after
            // restoring a save that contains only the slow distribution.
            gain=Regulate(band,step,gain);
            double recentError=value-RecentMean[band];
            double rate=3*exposure; // <= .96, twelve times the slow rate
            if(RecentMass[band]>0){
                double slowError=value-Mean[band];
                // At most two adjacent bands share a completed encounter.
                // Score the forecasts relative to the strongest activation:
                // a 50/50 split should not double the comparison time.
                // Only loss decay changes. Exposure and both means still
                // use each band's own share. comparison <= rate <= .96.
                double comparison=.5*rate/Math.Max(active,1-active);
                SlowLoss[band]+=comparison*(slowError*slowError-SlowLoss[band]);
                RecentLoss[band]+=comparison*(recentError*recentError-RecentLoss[band]);
            }
            RecentMass[band]+=rate*(1-RecentMass[band]);
            RecentMean[band]+=rate/RecentMass[band]*recentError;
            return Update(band,active,value,residual,step,gain);
        }

        internal double Update(int band,double active,double value,double residual,double step,double gain){
            double rate=.25*(step*active);
            if(rate<=0)return gain;

            // Compare the current squared miss with the expected squared
            // distance to an earlier outcome (bias squared + variance).
            // Concentration is the sum of squared normalized sample weights.
            // Even a perfectly matching single observation has no influence.
            double delta=value-Mean[band],miss=residual*residual;
            double distance=delta*delta+Spread[band];
            double mass=Mass[band],concentration=Concentration[band];
            if(miss>distance&&mass>concentration){
                double confidence=1-concentration/mass;
                double trust=confidence*(miss-distance)/(miss+distance);
                // Recovery can only add to the regulated gain.
                double limit=Math.Min(.5,3*step);
                gain+=trust*Math.Max(0,limit-gain);
            }

            // Only now admit this outcome to the slower distribution.
            Mass[band]+=rate*(1-mass);
            double fraction=rate/Mass[band],keep=1-fraction;
            Concentration[band]=keep*keep*concentration+fraction*fraction;
            Spread[band]=keep*(Spread[band]+fraction*delta*delta);
            Mean[band]+=fraction*delta;
            return gain;
        }

        internal bool Valid(int episodes,double slow,double middle,double fast){
            if(episodes<=0||Mean==null||Mass==null||Spread==null||Concentration==null||
                Mean.Length!=3||Mass.Length!=3||Spread.Length!=3||Concentration.Length!=3||
                RecentMean==null||RecentMass==null||SlowLoss==null||RecentLoss==null||
                RecentMean.Length!=3||RecentMass.Length!=3||SlowLoss.Length!=3||RecentLoss.Length!=3)return false;
            for(int i=0;i<3;i++){
                double m=Mass[i],mu=Mean[i],v=Spread[i],q=Concentration[i];
                double r=RecentMass[i];
                if(r==0){
                    if(RecentMean[i]!=0||SlowLoss[i]!=0||RecentLoss[i]!=0)return false;
                }else if(!(m>0&&r>0&&r<=1&&r<=12*m+1e-10&&Math.Abs(RecentMean[i])<=1&&
                    SlowLoss[i]>=0&&SlowLoss[i]<=4*r+1e-10&&
                    RecentLoss[i]>=0&&RecentLoss[i]<=4*r+1e-10))return false;
                if(episodes==1&&(SlowLoss[i]!=0||RecentLoss[i]!=0))return false;
                double exposure=i==0?slow:i==1?middle:fast;
                if(m==0){
                    if(mu!=0||v!=0||q!=0)return false;
                    continue;
                }
                // At most one sample per episode. Outcomes lie in [-1,1],
                // so their variance is bounded by both the second moment
                // and half the expected squared distance between two draws.
                if(!(m>0&&m<=1&&exposure>0&&m<=exposure+1e-10&&m<=.08*episodes+1e-10&&
                    Math.Abs(mu)<=1&&q>0&&q<=1&&q+1e-10>=1.0/episodes&&
                    v>=0&&v<=1-mu*mu+1e-10&&v<=2*(1-q)+1e-10))return false;
            }
            return true;
        }
    }
}
