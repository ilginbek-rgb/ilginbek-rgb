using System;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        // Learn from disjoint increments: reading 2 minus 1 predicts
        // reading 5 minus 4. A single noisy endpoint cannot enter both.
        internal struct TrendForecast {
            internal double Level,Common,Local,Combined,CommonWeight,LocalWeight;
            internal bool Comparable;
            internal double LevelError,CombinedError;
            internal double OrderDeparture;
            internal RetentionForecast? Retention;
        }
        internal struct TrendReading {
            internal double FirstChange,LastChange;
            internal TrendForecast? Before;
            internal Forecast? Signal;
            internal PeakForecast? Peak;
        }

        // Separate level trends per sensory channel. Pool only within-
        // channel residuals, never the gap between two channel means.
        struct CourseChanges {
            double mass,squares,x,d,y,xx,xd,xy,dd,dy;
            internal void Add(double level,double first,double last,double w,double keep=Keep){
                mass=keep*mass+w;squares=keep*keep*squares+w*w;
                xx*=keep;xd*=keep;xy*=keep;dd*=keep;dy*=keep;
                if(w==0)return;
                double r=w/mass,u=level-x,v=first-d;
                x+=r*u;d+=r*v;y+=r*(last-y);
                xx+=w*u*(level-x);xd+=w*u*(first-d);xy+=w*u*(last-y);
                dd+=w*v*(first-d);dy+=w*v*(last-y);
            }
            internal bool Residuals(double level,double first,out double baseline,out double delta,
                                    out double power,out double cross){
                baseline=y;delta=first-d;power=dd;cross=dy;
                if(!Ready(mass,squares))return false;
                if(xx>1e-20*mass){
                    double offset=(level-x)/xx;
                    baseline+=offset*xy;delta-=offset*xd;
                    power-=xd*xd/xx;cross-=xd*xy/xx;
                }
                // With a deterministic first change there is no separate
                // slope to estimate. Absolute floor is in squared units.
                return power>1e-20*mass+1e-10*dd;
            }
        }

        // Two corrections to the level forecast. Fit their nonnegative
        // weights from older errors subject to a+b<=1. Test the interior
        // and each edge. The small ridge scales with prediction energy.
        struct TrendScores {
            double mass,squares,uu,uv,vv,ur,vr,baseError,combinedError;
            internal void Add(TrendForecast? before,double observed,double weight){
                var p=before.GetValueOrDefault();double w=before.HasValue?weight:0;
                double u=p.Common-p.Level,v=p.Local-p.Level,r=observed-p.Level,e=observed-p.Combined;
                mass=Keep*mass+w;squares=Keep*Keep*squares+w*w;
                uu=Keep*uu+w*u*u;uv=Keep*uv+w*u*v;vv=Keep*vv+w*v*v;
                ur=Keep*ur+w*u*r;vr=Keep*vr+w*v*r;
                baseError=Keep*baseError+w*r*r;combinedError=Keep*combinedError+w*e*e;
            }
            void Mix(ref TrendForecast p,double a,double b){
                p.CommonWeight=a;p.LocalWeight=b;
                p.Combined=(1-(a+b))*p.Level+a*p.Common+b*p.Local;
            }
            internal void Apply(ref TrendForecast p){
                p.Combined=p.Level;
                if(!Ready(mass,squares))return;
                p.Comparable=true;
                p.LevelError=Math.Sqrt(baseError/mass);
                p.CombinedError=Math.Sqrt(combinedError/mass);
                double ridge=1e-6*(uu+vv);
                if(ridge<=1e-28*mass)return;
                double x=uu+ridge,y=vv+ridge,det=x*y-uv*uv;
                double a=(ur*y-vr*uv)/det,b=(vr*x-ur*uv)/det;
                if(a>=0&&b>=0&&a+b<=1){Mix(ref p,a,b);return;}
                a=Life.Unit(ur/x);b=Life.Unit(vr/y);
                double gainA=a*(2*ur-a*x),gainB=b*(2*vr-b*y);
                double t=Life.Unit((ur-vr+y-uv)/(x+y-2*uv));
                double edge=2*(t*ur+(1-t)*vr)-t*t*x-2*t*(1-t)*uv-(1-t)*(1-t)*y;
                if(edge>Math.Max(gainA,gainB))Mix(ref p,t,1-t);
                else if(gainA>gainB)Mix(ref p,a,0);
                else Mix(ref p,0,b);
            }
        }

        readonly CourseChanges[] changes=new CourseChanges[SensoryCircuit.Channels];
        readonly TrendScores[] trendScores=new TrendScores[SensoryCircuit.Channels];
        double firstChange,fourth;
        internal TrendForecast? PendingTrend {get;private set;}
        internal TrendReading? Trend {get;private set;}

        static double BoundChange(double y){return Math.Max(-1,Math.Min(1,y));}
        TrendForecast? PredictTrend(){
            double baseline,delta,power,cross;
            if(!changes[cue].Residuals(initial,firstChange,out baseline,out delta,out power,out cross))return null;
            double pooled=power,total=cross;
            for(int i=0;i<changes.Length;i++)if(i!=cue){
                double level,innovation,p,c;
                if(!changes[i].Residuals(initial,firstChange,out level,out innovation,out p,out c))continue;
                pooled+=p;total+=c;
            }
            if(pooled==power)return null;
            var result=new TrendForecast{Level=BoundChange(baseline),
                Common=BoundChange(baseline+delta*(total/pooled)),
                Local=BoundChange(baseline+delta*(cross/power))};
            trendScores[cue].Apply(ref result);
            if(result.Comparable)result.Retention=retention[cue].Predict(initial,firstChange,result);
            return result;
        }
        void CompleteTrend(){
            double finalChange=last-fourth;
            Trend=new TrendReading{FirstChange=firstChange,LastChange=finalChange,Before=PendingTrend,
                Signal=PendingSignal,Peak=PendingPeak};
            ConfirmSignal(finalChange);
            for(int i=0;i<changes.Length;i++){
                double w=i==cue?weight:0;
                trendScores[i].Add(i==cue?PendingTrend:null,finalChange,w);
                retention[i].Add(i==cue?PendingTrend:null,initial,firstChange,finalChange,w);
                changes[i].Add(initial,firstChange,finalChange,w);
            }
        }
        void ResetTrend(){
            Trend=null;
            Array.Clear(changes,0,changes.Length);Array.Clear(trendScores,0,trendScores.Length);
            Array.Clear(retention,0,retention.Length);
        }
    }
}
