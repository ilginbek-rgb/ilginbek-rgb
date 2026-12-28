using System;
using System.Windows;

namespace Tunek
{
    // A speed change can split a monotone stroke into different short
    // passes depending on which end came first. Estimate its speed from
    // the whole resolved movement at rest. No frame or position buffer.
    internal struct StrokeVelocity
    {
        Vector chord;
        double pixel,first,last;
        double weight,t1,t2,t3,t4,t5,t6,xt,xt2,xt3,xx;
        int count;
        bool invalid;

        internal void Add(TouchSense point,double now,double dt){
            if(invalid)return;
            Vector step=point.Step;
            double mid=now-.5*dt;
            if(!(dt>0&&point.Pixel>0)||point.ScaleChanged||count>0&&mid<=last||
                !StrokeInterval.Follows(chord,step,point.Pixel+1e-10)){
                invalid=true;return;
            }
            // Count crossed grid lines, not redraws. On a monotone path
            // their sum is additive even for a diagonal pixel staircase.
            double w=Math.Abs(step.X)+Math.Abs(step.Y);
            if(w==0)return;
            if(count==0)first=mid;
            last=mid;pixel=point.Pixel;count++;chord+=step;
            double t=mid-first,x=weight+.5*w;
            weight+=w;
            t1+=w*t;t2+=w*t*t;t3+=w*t*t*t;t4+=w*t*t*t*t;
            xt+=w*t*x;xt2+=w*t*t*x;
            double fifth=w*t*t*t*t*t;
            t5+=fifth;t6+=fifth*t;xt3+=w*t*t*t*x;xx+=w*x*x;
        }

        internal bool Rest(double still){
            // Variable speed may invalidate StrokeInterval's straight,
            // constant-speed fit before the pointer comes to rest.
            return !invalid&&count>=3&&still>0&&StrokeInterval.Paused(chord,pixel,last-first,still);
        }

        internal double Refine(double prior,double length,double still,double? localRate=null){
            if(count<5||!Rest(still))return prior;
            // Fit x = offset + v*u + q*u², u = t - weighted mean(t).
            // mean(x) = weight/2 exactly. The weighted mean derivative
            // is v in either time direction. q changes sign on reversal.
            double m=t1/weight;
            double a=t2-weight*m*m;
            double b=t3-m*(3*t2-2*weight*m*m);
            double c=t4-m*(4*t3-m*(6*t2-3*weight*m*m))-a*a/weight;
            double d=xt-.5*t1*weight;
            double e=xt2-2*m*xt+.5*weight*(weight*m*m-a);
            double det=a*c-b*b;
            if(!(a>0&&c>0&&det>1e-8*a*c))return prior;
            double v=(d*c-e*b)/det,q=(e*a-d*b)/det;
            if(!(v>0))return prior;
            // A parabola departs from its secant by |q|*span²/4 at
            // the midpoint. Discount changes smaller than one pixel.
            double span=last-first;
            double share=Life.Unit(.25*Math.Abs(q)*span*span/pixel);
            double scale=chord.Length/(weight*CursorPass.FullSpeed);
            double speed=v*scale;
            // Apply the receptor ceiling to the fast portion only.
            // Squared speed varies linearly with displacement under
            // constant acceleration. Integrate the excess above 1.
            double center=speed*speed+4*q*q*scale*scale*a/weight;
            double half=2*Math.Abs(q)*weight*scale*scale;
            double low=Math.Max(0,center-half),high=center+half;
            if(low>=1)speed=1;
            else if(high>1){
                double top=Math.Sqrt(high);
                speed-=(top-1)*(top-1)*(2*top+1)/(3*(high-low));
            }
            if(!(speed>0&&SensoryTrace.Finite(speed)&&SensoryTrace.Finite(share)))return prior;
            double estimate=prior+share*(length*Life.Unit(speed)-prior);
            if(count<8)return estimate;

            // A stroke that accelerates and then slows can have almost zero
            // net acceleration. Project the cubic term off the two existing
            // terms, so only variation they could not explain gets a vote.
            double fourth=c+a*a/weight;
            double fifth=t5-m*(5*t4-m*(10*t3-m*(10*t2-4*m*m*weight)))-a*b/weight;
            double sixth=t6-m*(6*t5-m*(15*t4-m*(20*t3-m*(15*t2-5*m*m*weight))))-b*b/weight;
            double cross=xt3-3*m*(xt2-m*xt)-.5*weight*(b+m*m*m*weight);
            double linear=(fourth*c-fifth*b)/det,square=(fifth*a-fourth*b)/det;
            double power=sixth-linear*fourth-square*fifth;
            if(!(power>1e-8*sixth&&sixth>0))return estimate;
            double cubic=(cross-linear*d-square*e)/power;
            double gain=cubic*cubic*power;
            double residual=Math.Max(0,xx-.25*weight*weight*weight-v*d-q*e-gain);
            // A pair of rounded coordinates has a nominal combined
            // variance of 2 * pixel²/12. Discount a fit within that noise.
            double noise=weight*pixel*pixel;
            // The extra term must also explain more than half of what
            // the acceleration model missed.
            double floor=Math.Max(noise/6,residual);
            double influence=Life.Unit((gain-floor)/(noise+residual));
            if(influence>0){
                v-=cubic*linear;q-=cubic*square;
                double mean=scale*(.5*weight-(q*a+cubic*b)/weight);
                double uncertainty=scale*Math.Sqrt(pixel*pixel+residual/weight);
                double rate=IntegratedRate(-m,span-m,v*scale,2*q*scale,3*cubic*scale,mean,scale*weight,uncertainty);
                if(rate>0&&SensoryTrace.Finite(rate))
                    estimate+=influence*(length*Life.Unit(rate)-estimate);
            }
            // A single cubic cannot describe successive changes in pace.
            // Trust local, individually saturated measurements only to the
            // extent that the remaining error exceeds pixel uncertainty.
            if(!localRate.HasValue||!(residual>noise/6)||!SensoryTrace.Finite(residual))return estimate;
            double local=localRate.Value;
            if(!(local>=0&&local<=1))return estimate;
            return estimate+(1-noise/(6*residual))*(length*local-estimate);
        }

        // Express distance in seconds at the receptor ceiling. The
        // normalized speed is p + r*t + s*t² about the weighted mean.
        static double IntegratedRate(double start,double end,double p,double r,double s,
            double mean,double distance,double uncertainty){
            double left=p+start*(r+s*start),right=p+end*(r+s*end);
            if(!(p>0)||s==0)return double.NaN;
            double vertex=-r/(2*s);
            if(s>0&&vertex>start&&vertex<end&&p+.5*r*vertex<0)return double.NaN;
            // A rounded slow endpoint can put the fitted zero just inside
            // the interval. Discard that tail only within the positional
            // uncertainty. A resolved reversal invalidates the fit.
            if(left<0||right<0){
                if(s>=0)return double.NaN;
                double radius=Math.Sqrt(vertex*vertex-p/s);
                double lo=Math.Max(start,vertex-radius),hi=Math.Min(end,vertex+radius);
                if(-Distance(start,lo,p,r,s)>uncertainty||-Distance(hi,end,p,r,s)>uncertainty)return double.NaN;
                start=lo;end=hi;
                left=Math.Max(0,left);right=Math.Max(0,right);
            }
            // The first and last measurements are crossing midpoints.
            // Account for the remaining distance at the measured boundary
            // rates instead of extrapolating the curve past the data.
            double before=Math.Max(0,mean+Distance(0,start,p,r,s));
            double after=Math.Max(0,distance-mean-Distance(0,end,p,r,s));
            double travel=before+Distance(start,end,p,r,s)+after;
            double missing=Deficit(start,end,p,r,s,vertex)+
                before*Math.Max(0,1-left)+after*Math.Max(0,1-right);
            return 1-missing/travel;
        }
        static double Distance(double start,double end,double p,double r,double s){
            return (end-start)*(p+.5*r*(start+end)+s*(start*start+start*end+end*end)/3);
        }
        // Integrate the shortfall below the receptor ceiling against
        // displacement. Between crossings (1-speed)*speed is quartic.
        static double Deficit(double start,double end,double p,double r,double s,double vertex){
            double radius2=(1-p-.5*r*vertex)/s;
            if(radius2<=0)return s>0?0:Area(start,end,p,r,s);
            double radius=Math.Sqrt(radius2),a=vertex-radius,b=vertex+radius;
            if(s>0)return Area(Math.Max(start,a),Math.Min(end,b),p,r,s);
            return Area(start,Math.Min(end,a),p,r,s)+Area(Math.Max(start,b),end,p,r,s);
        }
        static double Area(double start,double end,double p,double r,double s){
            if(end<=start)return 0;
            double middle=.5*(end+start),step=.5*(end-start)*Math.Sqrt(.6),sum=0;
            for(int i=-1;i<=1;i++){
                double t=middle+i*step,speed=p+t*(r+s*t);
                sum+=(i==0?8:5)*speed*(1-speed);
            }
            return (end-start)*sum/18;
        }
    }
}
