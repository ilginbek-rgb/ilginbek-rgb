using System;
using System.Windows;

namespace Tunek
{
    // The last free view and first aligned view only bound the instant of
    // alignment. Estimate a finer time from the approach *before* that event.
    // Test a smooth stop and a deceleration inferred from the last few
    // distances against constant speed on a separate free observation.
    internal struct BrakingSense
    {
        double duration,speed,curvature,priorCurvature;
        Vector origin,step,velocity,bend,miss;
        bool projected,consistent;

        // Work in the projection of the feet, relative to the target.
        // Scalar-only samples can describe a straight radial approach.
        internal void Segment(double from,double to,double dt,Vector? motion=null,Vector? offset=null){
            projected=motion.HasValue&&offset.HasValue&&dt>0&&from>to;
            double current=dt>0&&from>to?(motion.HasValue?motion.Value.Length:from-to)/dt:0;
            priorCurvature=curvature;
            curvature=duration>0&&current>0&&speed>current?(speed-current)/(duration+dt):0;
            if(projected){
                step=motion.Value;origin=offset.Value;
                var v=step/dt;
                bool consecutive=speed>0&&Vector.Multiply(v,velocity)>0;
                // Chord velocity is measured at the interval midpoint.
                // Its divided difference gives the quadratic coefficient
                // (half the acceleration), even at unequal intervals.
                var next=consecutive?(v-velocity)/(duration+dt):new Vector();
                miss=next-bend;
                consistent=consecutive&&miss.LengthSquared<.25*next.LengthSquared;
                velocity=v;bend=next;
            }else velocity=bend=new Vector();
            duration=dt;speed=current;
        }
        double Radial(double start,double from,double threshold,double straight){
            if(!(from>threshold&&curvature>0&&Math.Abs(curvature-priorCurvature)<.5*curvature&&
                 speed>curvature*duration))return straight;
            double linear=(from-threshold)/speed;
            // If approach and travel differ substantially, the direction
            // of deceleration is unknown. Keep the geometric intersection.
            if(!(linear<duration&&Math.Abs(start+linear-straight)<=.01*duration))return straight;
            double distance=speed*(straight-start),v=speed+curvature*duration;
            double time=2*distance/(v+Math.Sqrt(Math.Max(0,v*v-4*curvature*distance)));
            return time>0&&time<duration?start+time:straight;
        }
        internal double Crossing(double start,double from,double threshold,double straight){
            // If direction is unreliable, keep the speed-only estimate
            // when it is supported, otherwise use the observed chord.
            double fallback=Radial(start,from,threshold,straight);
            if(!projected||!consistent||!(from>threshold&&straight>start&&straight<start+duration))return fallback;
            // Only refine a crossing supported by this same chord.
            var crossing=origin+((straight-start)/duration)*step;
            if(Math.Abs(crossing.Length-threshold)>.01*step.Length)return fallback;
            // Require a twofold reduction in velocity prediction error
            // both overall and along the normal at this crossing. The
            // turn must also beat any supported speed-only prediction.
            if(Math.Abs(Vector.Multiply(miss,crossing))>=.5*Math.Abs(Vector.Multiply(bend,crossing)))return fallback;
            if(fallback!=straight){
                var tangent=-priorCurvature*velocity/speed;
                if(Math.Abs(Vector.Multiply(miss,crossing))>=Math.Abs(Vector.Multiply(bend-tangent,crossing)))return fallback;
            }
            var curve=bend*(duration*duration);
            var end=origin+step;
            // Each tangent is between these two. If they agree in
            // direction and both point inward even at the last position,
            // radius decreases throughout and the crossing is unique.
            var first=step-curve;var last=step+curve;
            double square=threshold*threshold;
            if(!(origin.LengthSquared>square&&end.LengthSquared<square&&
                Vector.Multiply(first,last)>0&&Vector.Multiply(end,first)<=0&&Vector.Multiply(end,last)<=0))return fallback;
            double low=0,high=1;
            for(int i=0;i<38;i++){
                double fraction=.5*(low+high);
                var at=origin+fraction*(step+(fraction-1)*curve);
                if(at.LengthSquared>square)low=fraction;else high=fraction;
            }
            return start+.5*(low+high)*duration;
        }

        BrakeDistances recent;
        internal void Free(double elapsed,double radius){recent.Free(elapsed,radius);}
        internal double Alignment(double free,double aligned,double radius){
            return recent.Alignment(free,aligned,radius);
        }
    }

    // Two independent windows. Alignment keeps consecutive free readings.
    // The prospective estimate needs a wide baseline even at high frame rates.
    internal struct BrakeDistances
    {
        struct Sample
        {
            internal double At,Radius;
        }
        const double Near=.05+1e-9,Resolution=1e-10;
        Sample prior,a,b,c,d;
        internal void Free(double elapsed,double radius){
            if(!(elapsed>d.At&&radius>0&&radius<=.35)){
                prior=a=b=c=d=new Sample();
                return;
            }
            prior=a;a=b;b=c;c=d;d=new Sample{At=elapsed,Radius=radius};
        }
        // Find a power of distance with constant slope over a,b,c. The
        // difference of slopes is convex and has at most one positive root.
        // Exclude the zero root, nearly constant speed and very flat tails.
        double SlopeGap(double power){
            return (Math.Pow(a.Radius/b.Radius,power)-1)/(b.At-a.At)
                  +(Math.Pow(c.Radius/b.Radius,power)-1)/(c.At-b.At);
        }
        double FittedPower(bool forecast=false){
            // A measured power exactly on a boundary can round either way.
            double slack=forecast?1e-9:0;
            double low=1/3.5-slack,high=1/1.25+slack;
            if(a.At<=0||!forecast&&a.Radius>Near||a.Radius<=b.Radius||SlopeGap(low)>0||SlopeGap(high)<0)return 0;
            for(int i=0;i<36;i++){
                double mid=(low+high)/2;
                if(SlopeGap(mid)>0)high=mid;else low=mid;
            }
            return (low+high)/2;
        }
        bool EarlierSlopeFits(double power,double tolerance=.01){
            // The fitted power used a,b,c. An isolated error at d can
            // accidentally favour it. Require independent support on
            // the other side of the fitted measurements too.
            if(!(power>0&&prior.At>0&&prior.Radius>a.Radius))return false;
            double x=Math.Pow(a.Radius,power),y=Math.Pow(b.Radius,power);
            double predicted=x+(x-y)*(a.At-prior.At)/(b.At-a.At);
            return Math.Abs(Math.Pow(predicted,1/power)-prior.Radius)<tolerance*(prior.Radius-a.Radius);
        }
        void Check(double power,ref double error,ref double time){
            if(power<=0)return;
            double x=Math.Pow(b.Radius,power),y=Math.Pow(c.Radius,power),z=Math.Pow(d.Radius,power);
            double first=(x-y)/(c.At-b.At),second=(y-z)/(d.At-c.At);
            if(!(first>0&&second>0&&Math.Abs(second-first)<.12*first))return;
            // d was used neither to fit the power nor to predict d from b,c.
            double predicted=y-first*(d.At-c.At);
            double miss=Math.Abs(Math.Sign(predicted)*Math.Pow(Math.Abs(predicted),1/power)-d.Radius);
            if(miss>=error)return;
            error=miss;time=d.At+z/second;
        }
        // A fitted root on the first aligned frame can round just past
        // it. Keep the bracket open at the free end and closed at the
        // aligned end, even after allowing for solver roundoff.
        static double InBracket(double time,double free,double aligned){
            if(!(aligned>free&&time>free&&time-aligned<=1e-10))return 0;
            return Math.Min(time,aligned);
        }
        const double ForecastTolerance=.002;
        Sample firstView;
        internal void Approach(double time,double radius){
            // Leave a sixth of the outer-to-near band between readings.
            // Keep the first view for checking the fit over a longer span.
            if(radius>.35)return;
            if(firstView.At==0)firstView=new Sample{At=time,Radius=radius};
            if(radius<=Near||radius>=.075&&(d.At==0||d.Radius-radius>=.025))Free(time,radius);
        }
        bool Decreasing(){
            return prior.At>0&&prior.Radius>a.Radius&&a.Radius>b.Radius&&b.Radius>c.Radius&&c.Radius>d.Radius;
        }
        // Called once, at entry. Neither the final free observation nor the
        // first aligned observation is available here. Test the simpler
        // constant-power model first. A locally convincing cubic fit can
        // otherwise give a badly biased time on a different braking curve.
        internal double Forecast(double outer){
            if(!(outer>0&&firstView.At<=outer&&outer<d.At&&d.Radius<=Near&&d.Radius>Resolution&&Decreasing()))return 0;
            double limit=ForecastTolerance*(c.Radius-d.Radius);
            double power=FittedPower(true),error=limit,time=0;
            if(EarlierSlopeFits(power,ForecastTolerance)){
                Check(power,ref error,ref time);
                if(time>d.At&&time<=16&&time-d.At<3*(d.At-outer)){
                    double early=d.Radius*Math.Pow((time-outer)/(time-d.At),1/power);
                    double initial=d.Radius*Math.Pow((time-firstView.At)/(time-d.At),1/power);
                    if(Math.Abs(early-.20)<.002&&Math.Abs(initial-firstView.Radius)<limit)return time;
                }
            }
            return SmoothStop(16,limit,outer);
        }
        // Only free measurements establish the shape. In retrospect
        // there is also a hard upper bound from the first aligned frame.
        double SmoothStop(double upper,double limit,double outer=0){
            if(!Decreasing())return 0;
            double ab=b.At-a.At,bc=c.At-b.At,cd=d.At-c.At,pa=a.At-prior.At;
            double shortest=Math.Min(Math.Min(ab,bc),Math.Min(cd,pa));
            double longest=Math.Max(Math.Max(ab,bc),Math.Max(cd,pa));
            if(shortest<=0||longest>4*shortest)return 0;
            if(outer==0){
                double stop=StationaryPoint(upper,limit,pa,ab,bc,cd);
                if(stop>0)return stop;
            }

            // If acceleration also falls to zero, the distance can vanish
            // cubically. A quadratic fit to its cube root lets the braking
            // rate change without imposing a fixed flight duration.
            const double third=1.0/3;
            double x=Math.Pow(a.Radius,third),y=Math.Pow(b.Radius,third),z=Math.Pow(c.Radius,third);
            double left=(x-y)/ab,right=(y-z)/bc;
            double bend=(right-left)/(ab+bc),speed=right+bc*bend;
            if(!(speed>0&&speed>2*(bc+ab+pa)*bend))return 0;
            // Neither endpoint participated in the fit. Check both in
            // transformed units so even a tiny last distance can veto it.
            double early=x+pa*(left-bend*(pa+ab)),first=Math.Pow(prior.Radius,third);
            double tolerance=outer>0?ForecastTolerance:.01;
            if(Math.Abs(early-first)>=tolerance*(first-x))return 0;
            double next=z-cd*(speed+cd*bend),last=Math.Pow(d.Radius,third);
            if(Math.Abs(next-last)>=tolerance*(z-last)||Math.Abs(next*next*next-d.Radius)>=limit)return 0;
            double disc=speed*speed+4*bend*z;
            if(!(disc>0))return 0;
            double time=InBracket(c.At+2*z/(speed+Math.Sqrt(disc)),d.At,upper);
            if(outer>0){
                // Without a contact bracket, don't extrapolate a flattening
                // root, or farther than three observed closing intervals.
                double t=outer-c.At,y0=z-t*(speed+t*bend);
                if(!(bend>=0&&speed+2*t*bend>0&&Math.Abs(y0*y0*y0-.20)<.002&&time-d.At<3*(d.At-outer)))return 0;
                double dt=firstView.At-c.At,r=z-dt*(speed+dt*bend);
                if(!(speed+2*dt*bend>0&&Math.Abs(r*r*r-firstView.Radius)<.01*firstView.Radius))return 0;
            }
            return time;
        }
        // Fit varying deceleration from four free distances. Predict both
        // the next free reading and the first stationary point without it.
        double StationaryPoint(double aligned,double limit,double pa,double ab,double bc,double cd){
            double first=(a.Radius-prior.Radius)/pa;
            double next=(b.Radius-a.Radius)/ab;
            double last=(c.Radius-b.Radius)/bc;
            if(!(first<next&&next<last))return 0;
            // Newton differences, translated to the time of c.
            double bend=(last-next)/(ab+bc);
            double cubic=(bend-(next-first)/(pa+ab))/(pa+ab+bc);
            double quadratic=bend+cubic*(ab+2*bc);
            double slope=last+bc*(bend+cubic*(ab+bc));
            double square=quadratic*quadratic-3*cubic*slope;
            if(!(slope<0&&quadratic>0&&square>0&&quadratic>=3*cubic*(pa+ab+bc)))return 0;
            double stop=-slope/(quadratic+Math.Sqrt(square));
            double time=InBracket(c.At+stop,d.At,aligned);
            if(time==0||stop>pa+ab+bc)return 0;
            double predicted=c.Radius+cd*(slope+cd*(quadratic+cd*cubic));
            double minimum=c.Radius+stop*(slope+stop*(quadratic+stop*cubic));
            // Reject a good-looking extrapolation that misses the target
            // or fails to improve the held-out prediction substantially.
            double miss=Math.Max(Math.Abs(predicted-d.Radius),Math.Abs(minimum));
            return miss<limit?time:0;
        }
        internal double Alignment(double free,double aligned,double radius){
            double midpoint=.5*(free+aligned);
            if(free!=d.At||!(radius>=0&&radius<=Resolution)||b.At<=0||d.Radius>Near||c.Radius<=Resolution||
                !(b.Radius>c.Radius&&c.Radius>d.Radius))return midpoint;
            double v=(b.Radius-c.Radius)/(c.At-b.At),w=(c.Radius-d.Radius)/(d.At-c.At);
            if(w>=v)return midpoint;
            double error=.5*(v-w)*(d.At-c.At),time=0;
            // A positive but unresolved final distance may only check a
            // prediction made without it. Never fit a slope through it.
            if(d.Radius<=Resolution){
                double held=SmoothStop(aligned,Math.Min(.25*error,.01*(c.Radius-d.Radius)));
                return held>0?held:midpoint;
            }
            if(b.Radius<=Near)Check(.5,ref error,ref time); // Constant deceleration to rest.
            bool simple=time>0;
            if(!simple)Check(FittedPower(),ref error,ref time);
            if(error>1e-12){
                // A changing rate can look locally quadratic. To replace
                // a fit require fourfold improvement and a miss below one
                // percent of the most recent measured change.
                double limit=Math.Min(.25*error,.01*(c.Radius-d.Radius));
                if(simple){
                    double miss=limit,alternative=0,power=FittedPower();
                    if(EarlierSlopeFits(power))Check(power,ref miss,ref alternative);
                    if(InBracket(alternative,free,aligned)>0){time=alternative;limit=.25*miss;}
                }
                double stop=SmoothStop(aligned,limit);
                if(stop>0)return stop;
            }
            time=InBracket(time,free,aligned);
            return time>0?time:midpoint;
        }
    }
}
