using System;
using System.Linq;
using System.Windows;
using System.Xml.Serialization;

namespace Tunek
{
    // Each band can learn its own relation between distance and time.
    // Confidence comes from later, disjoint pairs of measured flights.
    public sealed class DistanceTiming
    {
        [XmlAttribute] public double Mass,SpanMean,TimeMean,SpanVariance,TimeVariance,Covariance;
        [XmlAttribute] public double Checks,Squares,Advantage,Second,Loss;
        const double SpanResolution=1e-4;
        // One unfinished contrast stays in this sensory session only.
        bool pending;
        double firstX,firstY,firstWeight,frozenSlope;
        static double Position(double span,int band){return span/(span+(1<<band));}
        double Support(double d){
            if(Mass<2||SpanVariance<SpanResolution*SpanResolution)return 0;
            return Life.Unit(3-Math.Abs(d)/Math.Sqrt(SpanVariance));
        }
        double Local(double d){return Life.Unit(TimeMean+Covariance*d/SpanVariance);}
        internal double Estimate(double span,int band,double fallback){
            double d=Position(span,band)-SpanMean,near=Support(d);
            if(near==0)return fallback;
            double gain=OutcomeCalibration.PairedAdvantage(Checks,Squares,Advantage,Second);
            if(gain<=0)return fallback;
            double trust=near*gain/(gain+Loss+1e-8*Checks);
            return fallback+trust*(16*Local(d)-fallback);
        }
        internal void Learn(double span,int band,double duration,double added){
            double x=Position(span,band),y=duration/16;
            double dx=x-SpanMean,dy=y-TimeMean;
            double mass=Mass+added,rate=added/mass,keep=1-rate;
            // Keep the slope frozen before either outcome. A return trip of
            // the same length cannot test a difference in distance.
            if(pending&&Math.Abs(x-firstX)>SpanResolution&&added>1e-12){
                double observed=y-firstY;
                double change=Math.Max(-1,Math.Min(1,frozenSlope*(x-firstX)));
                double error=observed-change;
                // The old band mean implies zero difference. Use the same
                // scale for both errors, with a one-second squared floor.
                double scale=observed*observed+error*error+1.0/256;
                double gap=(observed*observed-error*error)/scale;
                double w=Math.Min(firstWeight,Math.Min(1,added))/12,fade=1-w;
                Checks=fade*Checks+w;Squares=fade*fade*Squares+w*w;
                Advantage=fade*Advantage+w*gap;Second=fade*Second+w*gap*gap;
                Loss=fade*Loss+w*error*error/scale;
                pending=false;
            }else if(!pending&&Mass>=2&&SpanVariance>=SpanResolution*SpanResolution&&added>1e-12){
                firstX=x;firstY=y;firstWeight=Math.Min(1,added);
                frozenSlope=Covariance/SpanVariance;pending=true;
            }
            // Only after testing the prediction can this sample update it.
            SpanVariance=keep*(SpanVariance+rate*dx*dx);TimeVariance=keep*(TimeVariance+rate*dy*dy);
            Covariance=keep*(Covariance+rate*dx*dy);
            SpanMean+=rate*dx;TimeMean+=rate*dy;
            Mass=Math.Min(8,mass);
        }
        internal bool Valid(){
            return Mass>0&&Mass<=8&&SpanMean>=0&&SpanMean<=1&&TimeMean>=0&&TimeMean<=1&&
                SpanVariance>=0&&SpanVariance<=SpanMean*(1-SpanMean)+1e-10&&TimeVariance>=0&&TimeVariance<=TimeMean*(1-TimeMean)+1e-10&&
                Covariance*Covariance<=SpanVariance*TimeVariance+1e-10&&Checks>=0&&Checks<=1+1e-10&&
                Squares>=0&&Squares<=Checks*Checks+1e-10&&(Checks==0?Squares==0:Squares>0)&&
                Second>=0&&Second<=Checks+1e-10&&Advantage*Advantage<=Checks*Second+1e-10&&
                Loss>=0&&Loss<=Checks+1e-10&&Advantage+Loss>=-1e-10&&
                Advantage+2*Loss<=Checks+1e-10;
        }
    }

    // Time to cover a perceived span. Overlapping inputs represent distance in units of
    // the same pair of landmarks on Jako's branch, independent of screen, side and DPI.
    public sealed partial class FlightTiming
    {
        public double[] Seconds=new double[4],Evidence=new double[4];
        public DistanceTiming[] Detail;
        public MidflightTiming Midflight;
        public TouchdownTiming Touchdown;
        static double Band(double span){return Math.Max(0,Math.Min(3,Math.Log(span,2)));}
        internal double Estimate(double span,double prior){
            if(!(span>0)||!SensoryTrace.Finite(span))return prior;
            double band=Band(span),sum=0,confidence=0;
            for(int i=0;i<4;i++){
                double weight=Math.Max(0,1-Math.Abs(i-band))*Evidence[i];
                if(weight<=0)continue;
                double seconds=Detail==null||Detail[i]==null?Seconds[i]:Detail[i].Estimate(span,i,Seconds[i]);
                sum+=weight*seconds;confidence+=weight;
            }
            return (prior+sum)/(1+confidence);
        }
        internal void Learn(double span,double seconds,double rate,PaceTrial forecast=default(PaceTrial),
                            MidflightTrial progress=default(MidflightTrial)){
            if(!(span>0&&seconds>0&&seconds<=16&&rate>0)||!SensoryTrace.Finite(span)||!SensoryTrace.Finite(rate))return;
            if(progress.Confirmed(seconds)){
                if(Midflight==null)Midflight=new MidflightTiming();
                Midflight.Learn(progress,seconds,rate);
            }
            RecordPace(forecast,seconds,rate);
            double band=Band(span);
            for(int i=0;i<4;i++){
                double input=Math.Max(0,1-Math.Abs(i-band));
                double added=input*rate;
                if(added<=0)continue;
                // Legacy records contain only means. They remain the fallback
                // until actual distance/time pairs validate a finer estimate.
                if(Detail==null)Detail=new DistanceTiming[4];
                if(Detail[i]==null)Detail[i]=new DistanceTiming();
                Detail[i].Learn(span,i,seconds,added);
                double mass=Math.Min(8,Evidence[i])+added;
                Seconds[i]+=(seconds-Seconds[i])*(added/mass);
                Evidence[i]=Math.Min(8,mass);
            }
        }
        internal bool Valid(){return Seconds!=null&&Seconds.Length==4&&Seconds.All(t=>t>=0&&t<=16)
            &&Evidence!=null&&Evidence.Length==4&&Evidence.All(x=>x>=0&&x<=8)&&ValidPace()
            &&(Midflight==null||Midflight.Valid()&&Evidence.Any(x=>x>0))
            &&(Touchdown==null||Touchdown.Valid()&&Pace.Count>0)
            &&(Detail==null||Detail.Length==4&&Enumerable.Range(0,4).All(i=>Detail[i]==null||
                Detail[i].Valid()&&Detail[i].Mass<=Evidence[i]+1e-10));}
    }

    // A transient motor trace. Observations sample the displayed ground projection,
    // after physical constraints. Neither the requested velocity nor a wing tip is a measurement.
    internal sealed class FlightTimingTrace
    {
        internal const double FineSampleGap=.18;
        readonly Point target;
        readonly PaceTrial forecast;
        readonly TouchdownTrial touchdown;
        bool? lastAlignment;
        MidflightTrial progress;
        readonly double span,start,distance,pixelError;
        double last,crossing=-1;
        bool usable;
        Point actual;
        // A projected landmark can lose precision when subtracting a
        // distant screen origin. Bound the rounding of the coordinates,
        // difference and norm, both in pixels and relative to this flight.
        internal static double ProjectionError(Point a,Point b,double length){
            double x=Math.Max(Math.Abs(a.X),Math.Abs(b.X)),y=Math.Max(Math.Abs(a.Y),Math.Abs(b.Y));
            double error=8*2.220446049250313e-16*Math.Max(length,Math.Max(x,y));
            return Math.Min(error,Math.Min(1e-8,1e-10*length));
        }
        // Both clocks must classify an endpoint on the same side of each
        // gate. Keep the actual vectors for chord and curvature estimates.
        double Radius(double pixels){
            if(Math.Abs(pixels-.05*distance)<=pixelError)return .05;
            if(Math.Abs(pixels-.10*distance)<=pixelError)return .10;
            if(Math.Abs(pixels-.20*distance)<=pixelError)return .20;
            if(Math.Abs(pixels-.35*distance)<=pixelError)return .35;
            return pixels/distance;
        }
        internal FlightTimingTrace(Point from,Point to,double scale,double now,FlightTiming memory=null,int cue=0,bool exploring=false){
            actual=from;target=to;distance=(to-from).Length;start=last=now;
            pixelError=ProjectionError(from,to,distance);
            span=scale>0?distance/scale:0;
            usable=scale>0&&distance>.1*scale+pixelError&&SensoryTrace.Finite(distance)&&SensoryTrace.Finite(now);
            if(usable&&memory!=null){
                forecast=memory.BeforeFlight(span,cue);
                if(forecast.Cue>0){
                    progress=new MidflightTrial(from,to,memory.RoomEstimate(span,cue,exploring),memory.Midflight);
                    if(distance>40+pixelError)touchdown=new TouchdownTrial(memory.Touchdown);
                }
            }
        }
        internal double? Remaining(double now){
            if(!usable||crossing>=0||!(now>=last)||!CameraTimeline.WithinGap(now,last,.4))return null;
            var time=progress.Revised;
            return time>now-start?time-(now-start):null;
        }
        internal double? TouchdownRemaining(double now){
            if(!usable||touchdown==null||!(now>=last)||!CameraTimeline.WithinGap(now,last,FineSampleGap))return null;
            return touchdown.Remaining(now-start);
        }
        double? Entry(Vector before,Vector step,double radius,bool endsInside){
            double inward=-Vector.Multiply(before,step);
            if(!(inward>0))return null;
            double lateral=Vector.CrossProduct(before,step);
            // At a tangent the discriminant subtracts nearly equal squares.
            // Test perpendicular distance instead. A line touching beyond
            // this measured segment is not evidence of an earlier arrival.
            double length=step.Length;
            if(Math.Abs(Math.Abs(lateral)-radius*length)<=pixelError*length){
                double closest=inward/step.LengthSquared;
                return endsInside||closest<=1?(double?)Life.Unit(closest):null;
            }
            double discriminant=radius*radius*step.LengthSquared-lateral*lateral;
            if(!(endsInside||discriminant>=0))return null;
            double outside=before.LengthSquared-radius*radius;
            double fraction=outside/(inward+Math.Sqrt(Math.Max(0,discriminant)));
            return endsInside||fraction<=1?(double?)Life.Unit(fraction):null;
        }
        internal void Observe(Point position,Point currentTarget,double now,bool? aligned=null){
            ObserveSample(position,currentTarget,now,aligned,0);
        }
        void ObserveSample(Point position,Point currentTarget,double now,bool? aligned,double goalError){
            if(!usable)return;
            if(!SensoryTrace.Finite(now)||now<last||!CameraTimeline.WithinGap(now,last,.40)||
                !((currentTarget-target).Length<=1.5+goalError)||!SensoryTrace.Finite(position.X)||!SensoryTrace.Finite(position.Y)){
                usable=false;return;
            }
            var step=position-actual;
            if(now==last){
                if(step.LengthSquared>1e-14)usable=false;
                if(touchdown!=null&&((currentTarget-target).Length>1e-6||
                    lastAlignment.HasValue&&lastAlignment!=aligned))touchdown.Invalidate();
                return;
            }
            // The interval is measured relative to takeoff, but its precision
            // comes from the original clock. Only boundary comparisons get
            // a rounding allowance. Never widen ordering or rescale the motion.
            progress.Observe(actual,position,last-start,now-start,now);
            var before=actual-target;double remaining=(position-target).Length;
            double prior=Radius(before.Length),current=Radius(remaining);
            if(current>.10){
                if(crossing>=0)progress.Interrupt();
                crossing=-1;
            }
            else if(crossing<0&&prior>.05){
                // Both samples can lie outside the near circle even when the
                // segment passes through it. Keep the first entry until the
                // measured position leaves the wider recovery radius.
                var fraction=Entry(before,step,.05*distance,current<=.05);
                if(fraction.HasValue)crossing=(last-start)+fraction.Value*(now-last);
            }
            if(touchdown!=null){
                lastAlignment=aligned;
                if(!aligned.HasValue||(currentTarget-target).Length>1e-6||aligned.Value&&remaining>2+pixelError)touchdown.Invalidate();
                else{
                    double? outer=null;
                    if(prior>.20&&current<=.20)
                        outer=(last-start)+Entry(before,step,.20*distance,true)*(now-last);
                    touchdown.Observe(prior,current,last-start,now-start,crossing,
                        aligned.Value,before/distance,step/distance,outer,now);
                }
            }
            last=now;actual=position;
        }
        // The last outside interval supplies two velocities. Freeze them
        // before the next report. The later clock selects the comparison
        // time, but the new positions cannot refit either velocity.
        internal struct OutsideMotion {
            internal readonly double Seconds;
            internal readonly Vector AnchorRate,GoalRate;
            internal OutsideMotion(Vector anchor,Vector goal,double dt){
                Seconds=dt;AnchorRate=anchor/dt;GoalRate=goal/dt;
            }
        }
        internal struct ApproachResidual {
            internal readonly double PriorSeconds,ExpectedGap,ObservedGap,UnitGridBound;
            internal readonly Vector Anchor,Goal;
            internal Vector Relative {get{return Anchor-Goal;}}
            internal ApproachResidual(OutsideMotion prior,Vector before,Vector after,Vector anchor,Vector goal,double dt){
                PriorSeconds=prior.Seconds;
                // Conditional on rounding each position to the nearest
                // pixel. Errors enter one coordinate with coefficients
                // r, -(1+r), 1. This bound is per tracked point and axis.
                UnitGridBound=1+dt/prior.Seconds;
                Anchor=anchor-prior.AnchorRate*dt;
                Goal=goal-prior.GoalRate*dt;
                ExpectedGap=(before+(prior.GoalRate-prior.AnchorRate)*dt).Length;
                ObservedGap=after.Length;
            }
            internal bool Valid {
                get{
                    return SensoryTrace.Finite(UnitGridBound)&&SensoryTrace.Finite(Anchor.LengthSquared)&&
                        SensoryTrace.Finite(Goal.LengthSquared)&&
                        SensoryTrace.Finite(Relative.LengthSquared)&&SensoryTrace.Finite(ExpectedGap)&&
                        SensoryTrace.Finite(ObservedGap);
                }
            }
        }

        // The two displayed endpoints bound an interval. A new report
        // can move the landing point while the bird stays still. Do not
        // infer a trajectory between reports or count a target shift as
        // a change in the bird's own velocity.
        internal struct NearChange {
            internal readonly double From,To,Anchor,Goal,Closing;
            internal readonly ApproachResidual? Residual;
            internal NearChange(double from,double to,Vector before,Vector after,Vector anchor,Vector goal,double dt,
                OutsideMotion? prior){
                From=from;To=to;
                double a=before.Length,b=after.Length;
                // Difference of squared distances divided by a+b. This
                // symmetric split works even when the approach turns.
                Vector projection=(before+after)/(a+b);
                Anchor=Vector.Multiply(projection,anchor)/dt;
                Goal=-Vector.Multiply(projection,goal)/dt;
                Closing=(a-b)/dt;
                Residual=null;
                if(prior.HasValue){
                    var miss=new ApproachResidual(prior.Value,before,after,anchor,goal,dt);
                    if(miss.Valid)Residual=miss;
                }
            }
        }

        // Both measurements are read-only. Neither enters timing memory,
        // a reach estimate or a motor command.
        internal sealed class MovingSupport {
            readonly FlightTimingTrace trace;
            readonly string session;
            Point lastTarget;
            NearChange? relative;
            OutsideMotion? prior;
            bool shifted,hasPose;
            internal MovingSupport(Point from,Point to,double scale,double now,string session){
                this.session=session;lastTarget=to;
                trace=new FlightTimingTrace(from,to,scale,now);
            }
            internal void Observe(Point position,Point currentTarget,double now,string currentSession){
                if(!trace.usable)return;
                if(String.IsNullOrEmpty(session)||currentSession!=session||
                    (hasPose&&now==trace.last&&!((currentTarget-lastTarget).Length<=1e-6))){
                    trace.usable=false;return;
                }
                double last=trace.last;
                Point anchor=trace.actual;
                // Compare against takeoff, never the latest packet. Motion
                // after entry cannot explain an earlier approach.
                if(trace.crossing<0&&(currentTarget-trace.target).Length>1e-6)shifted=true;
                // A rotated 1.5 px displacement can round just outside the
                // circle at a distant origin. Use the bounded projection
                // error only in this observer, never for flight planning.
                trace.ObserveSample(position,currentTarget,now,null,trace.pixelError);
                if(!trace.usable||hasPose&&now==last)return;
                var before=lastTarget-anchor;
                var after=currentTarget-position;
                // The radius stays fixed at 5% of the takeoff distance.
                // Require a sampled entry and continued proximity up to
                // landing. A coarse jump can retain the original clock only.
                bool outside=trace.Radius(after.Length)>.05;
                bool fine=CameraTimeline.WithinGap(now,last,FineSampleGap);
                bool approach=hasPose&&trace.Radius(before.Length)>.05&&now-last>SensoryTrace.TimeTolerance;
                if(outside||!fine)relative=null;
                else if(approach){
                    var change=new NearChange(last-trace.start,now-trace.start,before,after,
                        position-anchor,currentTarget-lastTarget,now-last,prior);
                    if(change.To>change.From&&change.Closing>0&&SensoryTrace.Finite(change.Closing)&&
                        SensoryTrace.Finite(change.Anchor)&&SensoryTrace.Finite(change.Goal))relative=change;
                }
                // Require two consecutive outside reports. A departure
                // from the circle cannot seed a prediction for re-entry.
                prior=null;
                if(outside&&fine&&approach)
                    prior=new OutsideMotion(position-anchor,currentTarget-lastTarget,now-last);
                hasPose=true;lastTarget=currentTarget;
            }
            internal double? TakeNear(Point finalTarget,double now,string currentSession,out NearChange? measured){
                bool ok=shifted&&trace.crossing>0&&trace.CanFinish(now)&&currentSession==session&&
                    (finalTarget-trace.target).Length<=1.5+trace.pixelError&&(finalTarget-lastTarget).Length<=1e-6&&
                    (trace.actual-finalTarget).Length<=2+trace.pixelError;
                measured=ok&&CameraTimeline.WithinGap(now,trace.last,FineSampleGap)&&
                    trace.Radius((finalTarget-trace.actual).Length)<=.05?relative:null;
                trace.usable=false;
                return ok?(double?)trace.crossing:null;
            }
        }
        bool CanFinish(double now){
            return usable&&now>=last&&CameraTimeline.WithinGap(now,last,.40)&&
                (actual-target).Length<=Math.Max(2,distance*.02)+pixelError;
        }
        internal void Finish(FlightTiming memory,double now,double rate){
            if(CanFinish(now)){
                // Duration to the near circle and delay from there to foot
                // alignment share a single boundary. Keep the geometric
                // crossing when the finer landing observation was interrupted.
                double? near=touchdown!=null&&CameraTimeline.WithinGap(now,last,FineSampleGap)?touchdown.ConfirmedNear:null;
                memory.Learn(span,near??crossing,rate,forecast,progress);
                if(near.HasValue)touchdown.Finish(memory,rate);
            }
            usable=false;
        }
    }
}
